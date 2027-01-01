using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EvictOilPatternRevealCache;
using Neba.Api.Messaging;
using Neba.Api.Security.Infrastructure.Authorization;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.EditTournament;

internal sealed class EditTournamentCommandHandler(
        AppDbContext appDbContext,
        IFusionCache cache,
        IBackgroundJobScheduler backgroundJobScheduler,
        IKeyedLockProvider locks,
        TimeProvider timeProvider,
        IPermissionDenialReader permissionDenialReader,
        ILogger<EditTournamentCommandHandler> logger)
    : ICommandHandler<EditTournamentCommand, EditTournamentResult>
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<EditTournamentResult>> HandleAsync(EditTournamentCommand command, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .Include(t => t.OilPatterns)
            .Include(t => t.SideCuts)
            .AsSplitQuery()
            .SingleOrDefaultAsync(t => t.Id == command.TournamentId, cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(command.TournamentId);
        }

        // A denial is read only when the logo changes, so an edit that leaves it alone skips the lookup.
        if (!TournamentLogoClaim.IsSameFile(command.Logo, tournament.Logo)
            && await permissionDenialReader.IsDeniedAsync(
                command.CallerUserId, Contracts.Security.Permissions.EditTournamentLogo, cancellationToken))
        {
            return TournamentErrors.LogoChangeDenied;
        }

        var logoClaim = await TournamentLogoClaim.EnsureClaimableAsync(
            appDbContext, command.Logo, tournament.Logo, cancellationToken);

        if (logoClaim.IsError)
        {
            return logoClaim.Errors;
        }

        var seasonResult = await TournamentSeasonResolver.ResolveAsync(
            appDbContext, command.StartDate, command.EndDate, command.BowlingCenterId, cancellationToken);

        if (seasonResult.IsError)
        {
            return seasonResult.Errors;
        }

        var previousTournament = await PreviousTournamentResolver.ResolveAsync(
            appDbContext, command.PreviousTournamentId, tournament.Id, cancellationToken);

        if (previousTournament.IsError)
        {
            return previousTournament.Errors;
        }

        var season = seasonResult.Value;

        var oldPreviousTournamentId = tournament.PreviousTournamentId;
        var previousSeasonId = tournament.SeasonId;
        var previousStatsEligible = tournament.StatsEligible;
        var previousChampionDetails = (tournament.Name, tournament.EndDate, tournament.TournamentType);

        // Must snapshot before Update() — Logo is mutated in place, so reading it after the call
        // would return the new value, not the one being replaced (see EditSponsorCommandHandler).
        var previousLogo = tournament.Logo;
        var previousType = tournament.TournamentType;

        var updateResult = tournament.Update(
            name: command.Name,
            tournamentType: command.TournamentType,
            startDate: command.StartDate,
            endDate: command.EndDate,
            seasonId: season.Id,
            statsEligible: command.StatsEligible,
            entryFee: command.EntryFee,
            nebaAddedMoney: command.NebaAddedMoney,
            bowlingCenterId: command.BowlingCenterId,
            externalRegistrationUrl: command.ExternalRegistrationUrl,
            logo: TournamentLogoClaim.Resolve(command.Logo, previousLogo),
            patternLengthCategory: command.KeepPatternCategories ? tournament.PatternLengthCategory : command.PatternLengthCategory,
            patternRatioCategory: command.KeepPatternCategories ? tournament.PatternRatioCategory : command.PatternRatioCategory,
            previousTournament: previousTournament.Value);

        if (updateResult.IsError)
        {
            return updateResult.Errors;
        }

        // Side prize funds are for singles only. The lock is held through the save, so none can be added meanwhile.
        var isTeamEvent = tournament.TournamentType.TeamSize > 1;
        using var fundLock = isTeamEvent
            ? await locks.TryAcquireAsync(SidePrizeFundLock.Key(tournament.Id), LockWait, cancellationToken)
            : null;

        if (isTeamEvent)
        {
            var noFunds = await EnsureNoSidePrizeFundsAsync(fundLock, tournament.Id, cancellationToken);

            if (noFunds.IsError)
            {
                return noFunds.Errors;
            }
        }

        var sideCutChange = SideCutTypeChange.Unchanged;
        if (tournament.TournamentType != previousType)
        {
            var definedSideCuts = await appDbContext.SideCuts.ToListAsync(cancellationToken);
            sideCutChange = tournament.FollowTypeChange(previousType, definedSideCuts);
        }

        await TournamentPendingUploadCleaner.RemoveClaimedAsync(appDbContext, command.Logo, cancellationToken);

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintException ex) when (PreviousTournamentResolver.IsPreviousTournamentViolation(ex))
        {
            // Another request took the same previous tournament between the resolver's check and this save.
            logger.LogPreviousTournamentAlreadyUsed(ex, command.PreviousTournamentId!.Value);
            return TournamentErrors.PreviousTournamentAlreadyUsed(command.PreviousTournamentId.Value);
        }

        await EvictCachesAsync(
            new TournamentEdit(
                tournament.Id,
                previousSeasonId,
                season.Id,
                oldPreviousTournamentId,
                tournament.PreviousTournamentId,
                previousStatsEligible != tournament.StatsEligible,
                previousChampionDetails != (tournament.Name, tournament.EndDate, tournament.TournamentType)),
            cancellationToken);

        ScheduleBackgroundJobs(command, previousLogo, tournament, previousSeasonId);

        return new EditTournamentResult { SideCutsDeleted = sideCutChange == SideCutTypeChange.Deleted };
    }

    private async Task<ErrorOr<Success>> EnsureNoSidePrizeFundsAsync(
        IDisposable? fundLock, TournamentId tournamentId, CancellationToken cancellationToken)
    {
        return fundLock switch
        {
            null => SidePrizeFundErrors.Busy,
            _ when await appDbContext.SidePrizeFunds.AnyAsync(fund => fund.TournamentId == tournamentId, cancellationToken)
                => SidePrizeFundErrors.SinglesOnly,
            _ => Result.Success
        };
    }

    private sealed record TournamentEdit(
        TournamentId TournamentId,
        SeasonId PreviousSeasonId,
        SeasonId CurrentSeasonId,
        TournamentId? OldPreviousTournamentId,
        TournamentId? NewPreviousTournamentId,
        bool StatsEligibleChanged,
        bool ChampionDetailsChanged);

    private async Task EvictCachesAsync(TournamentEdit edit, CancellationToken cancellationToken)
    {
        var (tournamentId, previousSeasonId, currentSeasonId, oldPreviousTournamentId, newPreviousTournamentId,
            statsEligibleChanged, championDetailsChanged) = edit;

        await cache.RemoveByTagAsync($"neba:tournaments:{tournamentId}", token: cancellationToken);
        await cache.RemoveByTagAsync($"neba:tournaments:{previousSeasonId}", token: cancellationToken);

        // A Series shows its Stage tournaments' names, dates and types, and the next Stage for its list.
        await cache.RemoveByTagAsync(CacheDescriptors.Series.Tag, token: cancellationToken);

        // The sponsor page lists each sponsored tournament's name and dates.
        await cache.RemoveByTagAsync(CacheDescriptors.Sponsors.SponsorshipsTag, token: cancellationToken);

        // The next tournament shows this one's name, season and winners as its defending champions, and a
        // truncated tournament passes its own previous winners on, so any edit can change what they show.
        await TournamentSuccessorCacheEviction.EvictAsync(appDbContext, cache, tournamentId, cancellationToken);

        // A season list tells which tournaments already have a next tournament, so a moved link stales the
        // season lists of both the old and the new previous tournament.
        if (oldPreviousTournamentId != newPreviousTournamentId)
        {
            await TournamentSuccessorCacheEviction.EvictPredecessorSeasonsAsync(
                appDbContext, cache, [oldPreviousTournamentId, newPreviousTournamentId], cancellationToken);
        }

        if (currentSeasonId != previousSeasonId)
        {
            await cache.RemoveByTagAsync($"neba:tournaments:{currentSeasonId}", token: cancellationToken);

            // The tournament's results count in a different season now, so every eligible list can change.
            await cache.RemoveByTagAsync(CacheDescriptors.Tournaments.EligibleBowlersTag, token: cancellationToken);
        }

        // The champions list and each bowler's titles project the tournament's name, end date and type.
        if (championDetailsChanged)
        {
            await cache.RemoveByTagAsync("neba:tournaments:champions", token: cancellationToken);
            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: cancellationToken);
        }

        // Season stat minimums count stats-eligible tournaments, so flipping eligibility or moving a
        // tournament between seasons makes the cached season stats stale.
        if (statsEligibleChanged || currentSeasonId != previousSeasonId)
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Stats.SeasonTag(previousSeasonId), token: cancellationToken);

            if (currentSeasonId != previousSeasonId)
            {
                await cache.RemoveByTagAsync(CacheDescriptors.Stats.SeasonTag(currentSeasonId), token: cancellationToken);
            }
        }
    }

    private void ScheduleBackgroundJobs(
        EditTournamentCommand command, StoredFile? previousLogo, Tournament tournament, SeasonId previousSeasonId)
    {
        TournamentLogoCleanup.ScheduleDeleteOfReplacedLogo(backgroundJobScheduler, previousLogo, command.Logo);

        var now = timeProvider.GetUtcNow();

        // Setting the pattern scheduled the eviction, and Edit cannot move the reveal. Only a new season needs
        // another, because the job names the season whose list it evicts.
        if (tournament.SeasonId != previousSeasonId
            && tournament.OilPatternRevealDateTime is { } revealAt && revealAt > now)
        {
            backgroundJobScheduler.Schedule(
                new EvictOilPatternRevealCacheJob { TournamentId = tournament.Id, SeasonId = tournament.SeasonId },
                revealAt);
        }
    }
}

internal static partial class EditTournamentCommandHandlerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Tournament not edited: another tournament already follows previous tournament {PreviousTournamentId}.")]
    public static partial void LogPreviousTournamentAlreadyUsed(this ILogger<EditTournamentCommandHandler> logger, Exception exception, TournamentId previousTournamentId);
}