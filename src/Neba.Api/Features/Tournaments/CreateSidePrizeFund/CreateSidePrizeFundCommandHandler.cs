using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.CreateSidePrizeFund;

internal sealed class CreateSidePrizeFundCommandHandler(
    AppDbContext appDbContext,
    IKeyedLockProvider locks,
    IFusionCache cache)
    : ICommandHandler<CreateSidePrizeFundCommand, SidePrizeFundId>
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<SidePrizeFundId>> HandleAsync(CreateSidePrizeFundCommand command, CancellationToken cancellationToken)
    {
        using var held = await locks.TryAcquireAsync(
            SidePrizeFundLock.Key(command.TournamentId), LockWait, cancellationToken);
        if (held is null)
        {
            return SidePrizeFundErrors.Busy;
        }

        // The eviction needs the season, and a new fund needs the type.
        var tournament = await appDbContext.Tournaments
            .Where(t => t.Id == command.TournamentId)
            .Select(t => new { t.SeasonId, t.TournamentType })
            .SingleOrDefaultAsync(cancellationToken);
        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(command.TournamentId);
        }

        var sponsorIds = command.Fund.Contributions.Select(c => c.SponsorId).Distinct().ToList();
        if (await appDbContext.Sponsors.CountAsync(s => sponsorIds.Contains(s.Id), cancellationToken) != sponsorIds.Count)
        {
            return SidePrizeFundErrors.SponsorNotFound;
        }

        // "Youth Fund" and "youth fund" are one name. The tournament's lock keeps two saves from racing.
        var name = LikePattern.Exactly(command.Fund.Name.Trim());
        if (await appDbContext.SidePrizeFunds.AnyAsync(
                f => f.TournamentId == command.TournamentId
                    && EF.Functions.ILike(f.Name, name, LikePattern.EscapeCharacter),
                cancellationToken))
        {
            return SidePrizeFundErrors.DuplicateName;
        }

        var fund = SidePrizeFund.Create(command.TournamentId, tournament.TournamentType, command.Fund);
        if (fund.IsError)
        {
            return fund.Errors;
        }

        appDbContext.SidePrizeFunds.Add(fund.Value);
        await appDbContext.SaveChangesAsync(cancellationToken);
        await SidePrizeFundCacheEviction.EvictAsync(cache, command.TournamentId, tournament.SeasonId, cashChanged: false);

        return fund.Value.Id;
    }
}