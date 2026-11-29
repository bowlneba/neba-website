using ErrorOr;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.Api.Uploads;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Series.EditSeries;

internal sealed class EditSeriesCommandHandler(
        AppDbContext appDbContext,
        SeriesAdvancement advancement,
        IPermissionDenialReader permissionDenialReader,
        IBackgroundJobScheduler backgroundJobScheduler,
        IFusionCache cache,
        TimeProvider timeProvider)
    : ICommandHandler<EditSeriesCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(EditSeriesCommand command, CancellationToken cancellationToken)
    {
        StoredFile? previousLogo = null;
        StoredFile? logo = null;

        // Under the advancement lock: a new points tournament recalculates the point list in the same save.
        var result = await advancement.RunEditAsync(
            command.SeriesId,
            async (series, readFacts) =>
            {
                // Same rule as EditTournament: a stored denial of the logo permission blocks changing the logo here too.
                var logoChanged = !StoredFileClaim.IsSameFile(command.Logo, series.Logo);
                if (logoChanged && await permissionDenialReader.IsDeniedAsync(
                        command.CallerUserId, Contracts.Security.Permissions.EditSeriesLogo, cancellationToken))
                {
                    return SeriesErrors.LogoChangeDenied;
                }

                var logoClaim = await StoredFileClaim.EnsureClaimableAsync(
                    appDbContext, command.Logo, series.Logo, SeriesErrors.LogoNotUploaded, cancellationToken);
                if (logoClaim.IsError)
                {
                    return logoClaim.Errors;
                }

                var finaleCenter = await SeriesFinaleChecks.EnsureBowlingCenterUsableAsync(
                    appDbContext, command.Finale, series.Finale?.BowlingCenterId, cancellationToken);
                if (finaleCenter.IsError)
                {
                    return finaleCenter.Errors;
                }

                // Submitted and stored Stages: a removed Stage's tournament decides the cancelled-removal rule on a locked
                // Series. The points tournament need not be a Stage.
                var tournaments = await StageTournamentFactsReader.ReadAsync(
                    appDbContext,
                    [.. command.Stages.Select(s => s.TournamentId)
                        .Concat(series.Stages.Select(s => s.TournamentId))
                        .Concat(command.PointsListTournamentId is { } points ? [points] : [])
                        .Distinct()],
                    command.SeriesId,
                    cancellationToken);

                var renamed = series.Rename(command.Name);
                var replaced = series.ReplaceConfiguration(command.Stages, command.Finale, tournaments);

                List<Error> errors = [.. renamed.ErrorsOrEmptyList, .. replaced.ErrorsOrEmptyList];
                if (errors.Count > 0)
                {
                    return errors;
                }

                // After the Stages are in place, so the choice is checked against them.
                var pointsList = series.SetPointsListTournament(
                    command.PointsListTournamentId,
                    tournaments,
                    command.ConfirmResetPointsList ? OfficialReset.Confirmed : OfficialReset.Refuse);
                if (pointsList.IsError)
                {
                    return pointsList.Errors;
                }

                var advanced = pointsList.Value
                    ? series.RecalculatePointsList(await readFacts(), timeProvider.GetUtcNow())
                    : AdvanceResult.None with { PayoutOnly = true }; // nothing computed, so nothing to log

                // Snapshot before ChangeLogo: the property is replaced in place.
                previousLogo = series.Logo;
                logo = StoredFileClaim.Resolve(command.Logo, previousLogo);
                series.ChangeLogo(logo); // allowed while locked

                await PendingUploadCleaner.RemoveClaimedAsync(appDbContext, logo, cancellationToken);

                // An edit always saves, whether or not advancement changed anything.
                return advanced with { Changed = true };
            },
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        await cache.RemoveByTagAsync(CacheDescriptors.Tournaments.Tag, token: cancellationToken);

        StoredFileCleanup.ScheduleDeleteOfReplaced(backgroundJobScheduler, previousLogo, logo);

        return Result.Updated;
    }
}