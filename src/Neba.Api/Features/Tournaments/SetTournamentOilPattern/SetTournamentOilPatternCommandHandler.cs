using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments.AnnounceOilPatternToDiscord;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EvictOilPatternRevealCache;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.SetTournamentOilPattern;

internal sealed class SetTournamentOilPatternCommandHandler(
    AppDbContext appDbContext,
    IFusionCache cache,
    IKeyedLockProvider keyedLocks,
    IBackgroundJobScheduler backgroundJobScheduler,
    TimeProvider timeProvider,
    IOptions<OilPatternAnnouncementSettings> announcementSettings,
    ILogger<SetTournamentOilPatternCommandHandler> logger)
    : ICommandHandler<SetTournamentOilPatternCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(SetTournamentOilPatternCommand command, CancellationToken cancellationToken)
    {
        using var held = await keyedLocks.TryAcquireAsync(
            OilPatternLock.Key(command.TournamentId), OilPatternLock.RequestWait, cancellationToken);

        if (held is null)
        {
            return TournamentErrors.OilPatternBusy;
        }

        var tournament = await appDbContext.Tournaments
            .Include(t => t.OilPatterns)
            .SingleOrDefaultAsync(t => t.Id == command.TournamentId, cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(command.TournamentId);
        }

        if (!await appDbContext.OilPatterns.AnyAsync(p => p.Id == command.OilPatternId, cancellationToken))
        {
            return TournamentErrors.OilPatternNotFound(command.OilPatternId);
        }

        var previousRevealDateTime = tournament.OilPatternRevealDateTime;

        var result = tournament.SetOilPattern(command.OilPatternId, command.RevealDateTime);

        if (result.IsError)
        {
            return result.Errors;
        }

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (ReferenceConstraintException exception)
        {
            // The pattern was deleted after the check above.
            logger.LogOilPatternGoneDuringSet(exception, tournament.Id, command.OilPatternId);
            return TournamentErrors.OilPatternNotFound(command.OilPatternId);
        }

        // The change is saved, so a dropped request must not skip what follows.
        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.Id}", token: CancellationToken.None);
        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.SeasonId}", token: CancellationToken.None);

        var now = timeProvider.GetUtcNow();

        if (tournament.OilPatternRevealDateTime is { } revealAt && revealAt > now)
        {
            backgroundJobScheduler.Schedule(
                new EvictOilPatternRevealCacheJob { TournamentId = tournament.Id, SeasonId = tournament.SeasonId },
                revealAt);
        }

        backgroundJobScheduler.ScheduleOilPatternAnnouncement(
            tournament, now, announcementSettings.Value.Delay, previousRevealDateTime);

        logger.LogOilPatternSet(tournament.Id, command.OilPatternId);

        return Result.Updated;
    }
}

internal static partial class SetTournamentOilPatternLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern {OilPatternId} set on tournament {TournamentId}.")]
    public static partial void LogOilPatternSet(this ILogger<SetTournamentOilPatternCommandHandler> logger, TournamentId tournamentId, OilPatternId oilPatternId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern {OilPatternId} was deleted while being set on tournament {TournamentId}.")]
    public static partial void LogOilPatternGoneDuringSet(
        this ILogger<SetTournamentOilPatternCommandHandler> logger, Exception exception, TournamentId tournamentId, OilPatternId oilPatternId);
}