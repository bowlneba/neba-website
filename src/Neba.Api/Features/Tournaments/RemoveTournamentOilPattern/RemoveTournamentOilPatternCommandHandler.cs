using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.RemoveTournamentOilPattern;

internal sealed class RemoveTournamentOilPatternCommandHandler(
    AppDbContext appDbContext,
    IFusionCache cache,
    IKeyedLockProvider keyedLocks,
    ILogger<RemoveTournamentOilPatternCommandHandler> logger)
    : ICommandHandler<RemoveTournamentOilPatternCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(RemoveTournamentOilPatternCommand command, CancellationToken cancellationToken)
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

        // Saving an unchanged tournament writes nothing, so a repeat call needs no branch of its own.
        tournament.RemoveOilPattern();

        await appDbContext.SaveChangesAsync(cancellationToken);

        // The change is saved, so a dropped request must not skip what follows.
        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.Id}", token: CancellationToken.None);
        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.SeasonId}", token: CancellationToken.None);

        logger.LogOilPatternRemoved(tournament.Id);

        return Result.Deleted;
    }
}

internal static partial class RemoveTournamentOilPatternLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern removed from tournament {TournamentId}.")]
    public static partial void LogOilPatternRemoved(this ILogger<RemoveTournamentOilPatternCommandHandler> logger, TournamentId tournamentId);
}