using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.CreateSidePrizeFund;

internal sealed class CreateSidePrizeFundCommandHandler(
    AppDbContext appDbContext,
    SidePrizeFundReader reader,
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

        var fund = SidePrizeFund.Create(command.TournamentId, facts.Value.TournamentType, command.Fund);
        if (fund.IsError)
        {
            return fund.Errors;
        }

        appDbContext.SidePrizeFunds.Add(fund.Value);
        await appDbContext.SaveChangesAsync(cancellationToken);
        await SidePrizeFundCacheEviction.EvictAsync(cache, command.TournamentId, seasonId.Value, cashChanged: false);

        return fund.Value.Id;
    }
}