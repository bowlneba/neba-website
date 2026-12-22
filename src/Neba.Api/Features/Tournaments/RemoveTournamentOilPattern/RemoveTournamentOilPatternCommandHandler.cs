using ErrorOr;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.RemoveTournamentOilPattern;

internal sealed class RemoveTournamentOilPatternCommandHandler(
    AppDbContext appDbContext,
    IFusionCache cache,
    ILogger<RemoveTournamentOilPatternCommandHandler> logger)
    : ICommandHandler<RemoveTournamentOilPatternCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(RemoveTournamentOilPatternCommand command, CancellationToken cancellationToken)
    {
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

        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.Id}", token: cancellationToken);
        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.SeasonId}", token: cancellationToken);

        logger.LogOilPatternRemoved(tournament.Id);

        return Result.Deleted;
    }
}

internal static partial class RemoveTournamentOilPatternLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern removed from tournament {TournamentId}.")]
    public static partial void LogOilPatternRemoved(this ILogger<RemoveTournamentOilPatternCommandHandler> logger, TournamentId tournamentId);
}
