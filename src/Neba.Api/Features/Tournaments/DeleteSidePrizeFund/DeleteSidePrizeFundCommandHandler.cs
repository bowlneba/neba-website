using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.DeleteSidePrizeFund;

internal sealed class DeleteSidePrizeFundCommandHandler(
    AppDbContext appDbContext,
    IKeyedLockProvider locks,
    IFusionCache cache,
    IDomainEventPublisher domainEventPublisher)
    : ICommandHandler<DeleteSidePrizeFundCommand, Deleted>
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<Deleted>> HandleAsync(DeleteSidePrizeFundCommand command, CancellationToken cancellationToken)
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

        // Every child is loaded, so the audit log records each row that goes.
        var fund = await appDbContext.SidePrizeFunds
            .Include(f => f.Contributions)
            .Include(f => f.Places)
            .Include(f => f.Winners)
            .AsSplitQuery()
            .SingleOrDefaultAsync(f => f.Id == command.FundId && f.TournamentId == command.TournamentId, cancellationToken);
        if (fund is null)
        {
            return Result.Deleted;
        }

        fund.PrepareRemoval();
        var cashChanged = fund.DomainEvents.Count > 0;

        appDbContext.SidePrizeFunds.Remove(fund);
        await appDbContext.SaveChangesAsync(cancellationToken);

        // A removed entity leaves the change tracker before the save interceptor looks, so publish here.
        domainEventPublisher.PublishAndClear(fund);

        await SidePrizeFundCacheEviction.EvictAsync(cache, command.TournamentId, seasonId.Value, cashChanged);

        return Result.Deleted;
    }
}