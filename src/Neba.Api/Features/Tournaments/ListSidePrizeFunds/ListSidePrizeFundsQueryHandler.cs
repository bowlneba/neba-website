using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListSidePrizeFunds;

internal sealed class ListSidePrizeFundsQueryHandler(AppDbContext appDbContext, SidePrizeFundReader reader)
    : IQueryHandler<ListSidePrizeFundsQuery, ErrorOr<SidePrizeFundsDto>>
{
    public async Task<ErrorOr<SidePrizeFundsDto>> HandleAsync(
        ListSidePrizeFundsQuery query, CancellationToken cancellationToken)
    {
        var read = await reader.ReadFactsAsync(query.TournamentId, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        var facts = read.Value;

        var funds = await appDbContext.SidePrizeFunds
            .AsNoTracking()
            .Include(f => f.Contributions).ThenInclude(c => c.Sponsor)
            .Include(f => f.Places)
            .Include(f => f.Winners)
            .AsSplitQuery()
            .Where(f => f.TournamentId == query.TournamentId)
            .ToListAsync(cancellationToken);

        // A saved winner may have lost their result since, so their name is read too.
        var bowlerIds = facts.Bowlers.Keys
            .Union(funds.SelectMany(f => f.Winners).Select(w => w.BowlerId))
            .ToList();
        var bowlers = await appDbContext.Bowlers
            .AsNoTracking()
            .Where(b => bowlerIds.Contains(b.Id))
            .Select(b => new { b.Id, b.Name })
            .ToListAsync(cancellationToken);
        var names = bowlers.ToDictionary(b => b.Id, b => b.Name.ToDisplayName());

        var canSaveWinners = facts.TournamentType.TeamSize == 1
            && TournamentPrizeList.IsOpen(facts.Status, facts.ResultsRecordedAt);

        return new SidePrizeFundsDto(
            canSaveWinners,
            facts.TournamentType.TeamSize,
            facts.StartDate,
            facts.EndDate,
            [.. funds.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .Select(f => ToDto(f, facts, names, canSaveWinners))]);
    }

    private static SidePrizeFundDto ToDto(
        SidePrizeFund fund, SidePrizeFundFacts facts, Dictionary<BowlerId, string> names, bool canSaveWinners)
    {
        var fits = facts.Bowlers
            .Select(b => (
                b.Key,
                Bowler: b.Value,
                Fits: fund.IsEligible(b.Value.Gender, b.Value.DateOfBirth, facts.StartDate, facts.EndDate)))
            .OrderBy(b => b.Bowler.ResultPlace)
            .ThenBy(b => names[b.Key], StringComparer.Ordinal)
            .ToList();

        var eligibleIds = fits.Where(b => b.Fits == true).Select(b => b.Key).ToHashSet();

        SidePrizeFundWinnerDto Winner(BowlerId id, int place, decimal amount, bool isScholarship)
            => new(id.ToString(), names[id], place, amount, isScholarship, eligibleIds.Contains(id));

        SidePrizeFundBowlerDto Bowler(BowlerId id, SidePrizeFundBowler bowler)
            => new(
                id.ToString(),
                names[id],
                bowler.ResultPlace,
                TournamentResult.AllowsScholarship(bowler.DateOfBirth, facts.EndDate.Year),
                bowler.DateOfBirth is { } born && born.AddYears(18) > facts.EndDate);

        return new SidePrizeFundDto(
            fund.Id.ToString(),
            fund.Name,
            fund.MinimumAge,
            fund.MaximumAge,
            fund.Gender?.Name,
            fund.NebaMoney,
            fund.Total,
            [.. fund.Contributions
                .OrderBy(c => c.Sponsor.Name, StringComparer.OrdinalIgnoreCase)
                .Select(c => new SidePrizeFundContributionDto(c.SponsorId.ToString(), c.Sponsor.Name, c.Amount))],
            [.. fund.Places.OrderBy(p => p.Place).Select(p => new SidePrizeFundPlaceDto(p.Place, p.Amount))],
            [.. fund.Winners
                .OrderBy(w => w.Place)
                .ThenBy(w => names[w.BowlerId], StringComparer.Ordinal)
                .Select(w => Winner(w.BowlerId, w.Place, w.Amount, w.IsScholarship))],
            canSaveWinners
                ? [.. SidePrizeFundSuggester.Suggest(fund, facts)
                    .OrderBy(w => w.Place)
                    .ThenBy(w => names[w.BowlerId], StringComparer.Ordinal)
                    .Select(w => Winner(w.BowlerId, w.Place, w.Amount, w.IsScholarship))]
                : [],
            [.. fits.Where(b => b.Fits == true).Select(b => Bowler(b.Key, b.Bowler))],
            [.. fits.Where(b => b.Fits is null).Select(b => Bowler(b.Key, b.Bowler))]);
    }
}
