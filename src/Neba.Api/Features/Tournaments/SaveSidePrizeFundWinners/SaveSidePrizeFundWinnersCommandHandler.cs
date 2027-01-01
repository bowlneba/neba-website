using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.SaveSidePrizeFundWinners;

internal sealed class SaveSidePrizeFundWinnersCommandHandler(
    AppDbContext appDbContext,
    SidePrizeFundReader reader,
    IKeyedLockProvider locks,
    IFusionCache cache)
    : ICommandHandler<SaveSidePrizeFundWinnersCommand, Updated>
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<Updated>> HandleAsync(SaveSidePrizeFundWinnersCommand command, CancellationToken cancellationToken)
    {
        using var held = await locks.TryAcquireAsync(
            SidePrizeFundLock.Key(command.TournamentId), LockWait, cancellationToken);
        if (held is null)
        {
            return SidePrizeFundErrors.Busy;
        }

        // The eviction needs the season.
        var seasonId = await appDbContext.Tournaments
            .Where(t => t.Id == command.TournamentId)
            .Select(t => (SeasonId?)t.SeasonId)
            .SingleOrDefaultAsync(cancellationToken);
        if (seasonId is null)
        {
            return TournamentErrors.TournamentNotFound(command.TournamentId);
        }

        var facts = await reader.ReadFactsAsync(command.TournamentId, cancellationToken);
        if (facts.IsError)
        {
            return facts.Errors;
        }

        var fund = await appDbContext.SidePrizeFunds
            .Include(f => f.Winners)
            .SingleOrDefaultAsync(f => f.Id == command.FundId && f.TournamentId == command.TournamentId, cancellationToken);
        if (fund is null)
        {
            return SidePrizeFundErrors.NotFound;
        }

        var replaced = fund.ReplaceWinners(command.Winners, facts.Value);
        if (replaced.IsError)
        {
            return replaced.Errors;
        }

        // Read before the save clears it.
        var cashChanged = fund.DomainEvents.Count > 0;
        await appDbContext.SaveChangesAsync(cancellationToken);
        await SidePrizeFundCacheEviction.EvictAsync(cache, command.TournamentId, seasonId.Value, cashChanged);

        return Result.Updated;
    }
}
