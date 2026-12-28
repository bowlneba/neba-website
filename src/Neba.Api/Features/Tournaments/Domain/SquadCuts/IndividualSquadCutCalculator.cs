namespace Neba.Api.Features.Tournaments.Domain.SquadCuts;

internal sealed class IndividualSquadCutCalculator : ISquadCutCalculator
{
    public IReadOnlyList<SquadStandings> Calculate(
        IReadOnlyList<SquadField> squads, short? gamesPerSquad, decimal? cutRatio)
    {
        ArgumentNullException.ThrowIfNull(squads);

        var advanced = new Dictionary<Ulid, SquadId>();
        return [.. squads.Select(squad => Calculate(squad, gamesPerSquad, cutRatio, advanced))];
    }

    private static SquadStandings Calculate(
        SquadField squad, short? gamesPerSquad, decimal? cutRatio, Dictionary<Ulid, SquadId> advanced)
    {
        var scoredIds = squad.Scored.Select(c => c.CompetitorId).ToHashSet();
        var entries = scoredIds.Union(squad.PaidCompetitors).Count();

        if (scoredIds.Count == 0)
        {
            return new(squad.SquadId, entries, gamesPerSquad, null, null, null, [], []);
        }

        int needed = gamesPerSquad ?? squad.Scored.Max(c => c.Games.Count);

        // Scored bowlers first, then paid bowlers with no scores. Both sorts are stable.
        var field = squad.Scored
            .Concat(squad.PaidCompetitors.Where(id => !scoredIds.Contains(id)).Select(id => new CompetitorGames(id, [])))
            .OrderByDescending(c => Math.Min(c.Games.Count, needed))
            .ThenByDescending(c => c.Games.Sum(g => g.Score))
            .ThenByDescending(c => [.. c.Games.Select(g => g.Score).OrderDescending()], HighGamesComparer.Instance)
            .ToList();

        // Nobody has every game: the squad is not fully imported, so nobody is marked and there is no cut.
        if (!field.Exists(c => c.Games.Count >= needed))
        {
            return new(squad.SquadId, entries, needed, null, null, null, [.. field.Select(Unmarked)], []);
        }

        var finished = field.Where(c => c.Games.Count >= needed).ToList();
        IReadOnlyList<Standing> didNotFinish = [.. field.Where(c => c.Games.Count < needed).Select(Unmarked)];

        int? spots = cutRatio is { } ratio ? Math.Max((int)decimal.Floor(entries / ratio), 1) : null;
        // Each squad is cut on its own: a bowler who advanced earlier still takes a spot here.
        int? cutScore = spots is { } open
            ? finished[Math.Min(open, finished.Count) - 1].Games.Sum(g => g.Score)
            : null;

        IReadOnlyList<Standing> standings =
        [
            .. finished.Select(c =>
            {
                SquadId? earlier = advanced.TryGetValue(c.CompetitorId, out var found) ? found : null;
                var advances = cutScore is { } cut && c.Games.Sum(g => g.Score) >= cut;
                return new Standing(c.CompetitorId, c.Games, advances, earlier);
            })
        ];

        var advancing = standings.Where(s => s.Advances).Select(s => s.CompetitorId).ToList();
        // The note on a later list names the first squad the bowler advanced from.
        advancing.ForEach(id => advanced.TryAdd(id, squad.SquadId));

        return new(squad.SquadId, entries, needed, spots,
            spots is null ? null : advancing.Count, cutScore, standings, didNotFinish);

        static Standing Unmarked(CompetitorGames c) => new(c.CompetitorId, c.Games, false, null);
    }

    // Highest game first, then the next highest, and so on.
    private sealed class HighGamesComparer : IComparer<int[]>
    {
        public static readonly HighGamesComparer Instance = new();

        public int Compare(int[]? x, int[]? y)
            => x.AsSpan().SequenceCompareTo(y.AsSpan());
    }
}