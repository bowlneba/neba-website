namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Suggests a fund's winners from the tournament's final standing.</summary>
internal static class SidePrizeFundSuggester
{
    public static IReadOnlyList<SidePrizeFundWinnerDefinition> Suggest(SidePrizeFund fund, SidePrizeFundFacts facts)
    {
        var amounts = fund.Places.ToDictionary(p => p.Place, p => p.Amount);
        var winners = new List<SidePrizeFundWinnerDefinition>();
        var next = 1;

        var ties = facts.Bowlers
            .Where(b => fund.IsEligible(b.Value.Gender, b.Value.DateOfBirth, facts.StartDate, facts.EndDate) == true)
            .GroupBy(b => b.Value.ResultPlace)
            .OrderBy(g => g.Key);

        foreach (var tie in ties)
        {
            var money = Enumerable.Range(next, tie.Count()).Sum(place => amounts.GetValueOrDefault(place));
            if (money == 0)
            {
                break;
            }

            // Only a split rounds, so a sole winner of a place with cents is paid exactly that.
            var share = tie.Count() == 1 ? money : TournamentPrizeList.Share(money, tie.Count());
            winners.AddRange(tie.Select(b => new SidePrizeFundWinnerDefinition(
                b.Key, next, share, b.Value.DateOfBirth is { } born && born.AddYears(18) > facts.EndDate)));
            next += tie.Count();
        }

        return winners;
    }
}
