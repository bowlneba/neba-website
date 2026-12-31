using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

internal sealed record SuggestionResult(BowlerId BowlerId, int Place, decimal PrizeMoney);

internal sealed record SideCutCandidate(BowlerId BowlerId, int Total, string SideCutName);

internal sealed record SuggestionInput(
    TournamentType TournamentType,
    IReadOnlyList<QualifyingPerformance> Order,
    IReadOnlyList<SuggestionResult> Results,
    IReadOnlySet<BowlerId> FinalistIds,
    IReadOnlySet<BowlerId> SideCutOnlyIds,               // empty where there is no finals cut
    IReadOnlyDictionary<BowlerId, string> SideCutNames,  // bowlers in a side cut
    bool TitleEligible,
    IReadOnlySet<BowlerId> CashTitleIds,                 // first place with an earlier title
    decimal? TitleCashAmount,
    IReadOnlyCollection<SidePrizeDefinition>? Saved);

internal sealed record SidePrizeSuggestions(
    IReadOnlyList<SidePrizeDefinition> Prizes, IReadOnlyList<SideCutCandidate> Candidates);

/// <summary>Suggests side prizes from what the scores and results show. Staff decide.</summary>
internal static class SidePrizeSuggester
{
    public static SidePrizeSuggestions Suggest(SuggestionInput input, IReadOnlySet<BowlerId> minors)
    {
        List<SidePrizeDefinition> prizes = [];

        if (input.TitleEligible)
        {
            prizes.AddRange(input.CashTitleIds.OrderBy(id => id.ToString()).Select(id => new SidePrizeDefinition(
                SidePrizeKind.TitleEntryCash, null, id, input.TitleCashAmount,
                input.TournamentType.TeamSize > 1 && minors.Contains(id))));
        }

        if (input.TournamentType.TeamSize > 1)
        {
            return new(prizes, []);
        }

        var order = input.Order;
        var highQualifier = order.Count > 0 ? new BowlerId(order[0].Id.ToString()) : (BowlerId?)null;

        // The high qualifier's cash sits inside their recorded money and is not place money.
        var highQualifierAmount = input.Saved?.FirstOrDefault(d => d.Kind == SidePrizeKind.HighQualifier)?.Amount
            ?? TournamentSidePrize.DefaultHighQualifierAmount;
        var cashed = input.Results
            .Where(r => r.PrizeMoney - (r.BowlerId == highQualifier ? highQualifierAmount : 0m) > 0)
            .Select(r => r.BowlerId)
            .ToHashSet();

        var outOfMoney = order
            .Select(p => (Id: new BowlerId(p.Id.ToString()), p.Total))
            .Where(p => !cashed.Contains(p.Id) && !input.FinalistIds.Contains(p.Id))
            .ToList();

        if (highQualifier is { } top)
        {
            prizes.Add(new(SidePrizeKind.HighQualifier, null, top, TournamentSidePrize.DefaultHighQualifierAmount, false));
        }

        // Someone in only through a side cut who missed roll call does not get the ball.
        var firstOut = outOfMoney
            .Where(p => !input.SideCutOnlyIds.Contains(p.Id))
            .Select(p => (BowlerId?)p.Id)
            .FirstOrDefault();

        if (firstOut is { } out1)
        {
            prizes.Add(new(SidePrizeKind.Ball, BallPrizeReason.FirstOut, out1, null, false));
        }

        var candidates = outOfMoney
            .Where(p => input.SideCutNames.ContainsKey(p.Id))
            .Select(p => new SideCutCandidate(p.Id, p.Total, input.SideCutNames[p.Id]))
            .ToList();

        // What staff saved as first out outranks the suggestion.
        var ballWinners = input.Saved?.Where(d => d.BallReason == BallPrizeReason.FirstOut)
            .Select(d => d.BowlerId).ToHashSet()
            ?? (firstOut is { } f ? [f] : []);

        var eligible = candidates.Where(c => !ballWinners.Contains(c.BowlerId)).ToList();
        if (eligible.Count > 0)
        {
            var best = eligible.Max(c => c.Total);
            prizes.AddRange(eligible.Where(c => c.Total == best).Select(c => new SidePrizeDefinition(
                SidePrizeKind.HighSideCut, null, c.BowlerId, null, minors.Contains(c.BowlerId))));
        }

        return new(prizes, candidates);
    }
}
