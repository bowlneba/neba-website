using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EditTournament;
using Neba.Api.Messaging;
using Neba.Api.Uploads;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.DeleteTournament;

internal sealed class DeleteTournamentCommandHandler(
        AppDbContext appDbContext,
        IBackgroundJobScheduler backgroundJobScheduler,
        IKeyedLockProvider locks,
        IFusionCache cache)
    : ICommandHandler<DeleteTournamentCommand, Deleted>
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<Deleted>> HandleAsync(DeleteTournamentCommand command, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .SingleOrDefaultAsync(t => t.Id == command.TournamentId, cancellationToken);

        if (tournament is null)
        {
            return Result.Deleted;
        }

        // A Series Stage, or a Series' points date, references the tournament with a foreign key, so deleting it would fail as a 500.
        var seriesName = await appDbContext.Series
            .Where(series => series.PointsListTournamentId == command.TournamentId
                || series.Stages.Any(stage => stage.TournamentId == command.TournamentId))
            .Select(series => series.Name)
            .FirstOrDefaultAsync(cancellationToken);

        if (seriesName is not null)
        {
            return TournamentErrors.IsSeriesStage(command.TournamentId, seriesName);
        }

        if (await HasHistoricalRecordsAsync(tournament, cancellationToken))
        {
            return TournamentErrors.HasHistoricalRecords(command.TournamentId);
        }

        // A fine references the tournament with a foreign key, so deleting it would fail as a 500.
        if (await appDbContext.BowlerFines.AnyAsync(
                fine => fine.GivenTournamentId == command.TournamentId || fine.PaidTournamentId == command.TournamentId,
                cancellationToken))
        {
            return TournamentErrors.HasFines(command.TournamentId);
        }

        // Held through the save, so winners cannot be saved between the check below and the delete.
        using var fundLock = await locks.TryAcquireAsync(
            SidePrizeFundLock.Key(command.TournamentId), LockWait, cancellationToken);
        if (fundLock is null)
        {
            return SidePrizeFundErrors.Busy;
        }

        // Side prize funds cascade away, and season winnings and earnings count what their winners were paid.
        if (await appDbContext.SidePrizeFunds.AnyAsync(
                fund => fund.TournamentId == command.TournamentId && fund.Winners.Any(), cancellationToken))
        {
            return TournamentErrors.HasSideFundWinners(command.TournamentId);
        }

        // Registrations cascade away with the squads, and the 1099 entry count reads the paid ones.
        if (await HasPaidRegistrationsAsync(command.TournamentId, cancellationToken))
        {
            return TournamentErrors.HasPaidRegistrations(command.TournamentId);
        }

        var seasonId = tournament.SeasonId;
        var previousTournamentId = tournament.PreviousTournamentId;
        var logo = tournament.Logo;

        // Found before the delete: the database clears each successor's link to this tournament, and the walk needs it.
        var successors = await TournamentSuccessorCacheEviction.FindAsync(appDbContext, tournament.Id, cancellationToken);

        var artifacts = await appDbContext.TournamentArtifacts
            .Where(a => a.TournamentId == command.TournamentId)
            .ToListAsync(cancellationToken);

        appDbContext.TournamentArtifacts.RemoveRange(artifacts);

        appDbContext.Tournaments.Remove(tournament);
        await appDbContext.SaveChangesAsync(cancellationToken);

        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.Id}", token: cancellationToken);
        await cache.RemoveByTagAsync($"neba:tournaments:{seasonId}", token: cancellationToken);
        await cache.RemoveByTagAsync(CacheDescriptors.Sponsors.SponsorshipsTag, token: cancellationToken);

        // Deleting a finalized tournament removes its results, which other Invitationals' eligible lists counted.
        await cache.RemoveByTagAsync(CacheDescriptors.Tournaments.EligibleBowlersTag, token: cancellationToken);
        await TournamentSuccessorCacheEviction.EvictAsync(cache, successors, cancellationToken);

        // The predecessor's season list showed this tournament as its next tournament. The predecessor row stays.
        await TournamentSuccessorCacheEviction.EvictPredecessorSeasonsAsync(
            appDbContext, cache, [previousTournamentId], cancellationToken);

        if (logo is not null)
        {
            backgroundJobScheduler.Enqueue(new DeleteTournamentFilesJob
            {
                Files = [new TournamentFileReference { Container = logo.Container, Path = logo.Path }]
            });
        }

        if (artifacts.Count > 0)
        {
            backgroundJobScheduler.Enqueue(new DeleteStoredFilesJob
            {
                Files = [.. artifacts.Select(a => new BlobReference { Container = a.File.Container, Path = a.File.Path })]
            });
        }

        return Result.Deleted;
    }

    private Task<bool> HasPaidRegistrationsAsync(TournamentId tournamentId, CancellationToken cancellationToken)
        => appDbContext.Tournaments
            .Where(tournament => tournament.Id == tournamentId)
            .SelectMany(tournament => tournament.Squads)
            .AnyAsync(
                squad => appDbContext.Registrations.Any(
                    registration => registration.SquadId == squad.Id && registration.Status == RegistrationStatus.Paid),
                cancellationToken);

    private async Task<bool> HasHistoricalRecordsAsync(
        Tournament tournament, CancellationToken cancellationToken)
    {
        var tournamentDbId = appDbContext.Entry(tournament)
            .Property<int>(ShadowIdConfiguration.DefaultPropertyName).CurrentValue;

        return await appDbContext.HistoricalTournamentChampions
                .AnyAsync(c => c.TournamentId == tournamentDbId, cancellationToken)
            || await appDbContext.HistoricalTournamentEntries
                .AnyAsync(e => e.TournamentId == tournamentDbId, cancellationToken)
            || await appDbContext.HistoricalTournamentResults
                .AnyAsync(r => r.TournamentId == tournamentDbId, cancellationToken)
            || await appDbContext.HistoricalMatchPlayResults
                .AnyAsync(r => r.TournamentId == tournamentDbId, cancellationToken)
            || await appDbContext.Tournaments
                .AnyAsync(t => t.Id == tournament.Id && t.Finalists.Any(), cancellationToken);
    }
}