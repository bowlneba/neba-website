using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

// A tie that a roll-off settles: a total held by someone who advanced and someone who did not.
// Covers head-to-head, two-game and eliminator matches.
internal static class MatchTie
{
    public static HashSet<BowlerId> Find(IReadOnlyList<MatchCompetitorDefinition> competitors)
        => competitors
            .Where(c => !c.Forfeited && c.Scores.Count > 0)
            .GroupBy(c => c.Scores.Sum(s => s.Score))
            .Where(total => total.Any(c => c.Won) && total.Any(c => !c.Won))
            .SelectMany(total => total.Select(c => c.BowlerId))
            .ToHashSet();
}

// A Hangfire job argument, so it holds only primitives and typed ids.
// An array: Hangfire would write the type name of a collection-expression list into the job and could not read it back.
internal sealed record TiedMatch(int? BracketSide, short Round, BowlerId[] BowlerIds);
