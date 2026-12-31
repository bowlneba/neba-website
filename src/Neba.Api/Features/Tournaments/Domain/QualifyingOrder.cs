using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A bowler's best finished squad.</summary>
internal sealed record QualifyingPerformance(Ulid Id, int Total, int[] Games, int NameIndex, SquadId SquadId);

/// <summary>The seeding order: total, high game, next highest games, name.</summary>
internal static class QualifyingOrder
{
    public static readonly Comparer<QualifyingPerformance> Comparer =
        System.Collections.Generic.Comparer<QualifyingPerformance>.Create((x, y) =>
        {
            var byTotal = y.Total.CompareTo(x.Total);
            if (byTotal != 0)
            {
                return byTotal;
            }

            var byGames = y.Games.AsSpan().SequenceCompareTo(x.Games.AsSpan());
            return byGames != 0 ? byGames : x.NameIndex.CompareTo(y.NameIndex);
        });

    public static bool IsScored(SquadStandings standings)
        => standings.Finished.Count > 0 && !standings.IsPartlyImported;

    public static IReadOnlyList<QualifyingPerformance> Rank(
        IEnumerable<SquadStandings> squads, IReadOnlyDictionary<Ulid, int> nameIndex)
    {
        Dictionary<Ulid, QualifyingPerformance> best = [];

        foreach (var squad in squads.Where(IsScored))
        {
            foreach (var standing in squad.Finished)
            {
                var performance = new QualifyingPerformance(
                    standing.CompetitorId,
                    standing.Total,
                    [.. standing.Games.Select(g => g.Score).OrderDescending()],
                    nameIndex[standing.CompetitorId],
                    squad.SquadId);

                if (!best.TryGetValue(performance.Id, out var other) || Comparer.Compare(performance, other) < 0)
                {
                    best[performance.Id] = performance;
                }
            }
        }

        return [.. best.Values.Order(Comparer)];
    }
}
