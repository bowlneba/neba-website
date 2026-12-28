namespace Neba.Api.Features.Tournaments.Domain.SquadCuts;

/// <summary>What stands out in one bowler's row. Games are game numbers, starting at 1.</summary>
internal sealed record ScoreMarks(int? OverUnder, IReadOnlyList<int> HighGames, IReadOnlyList<int> BigBlockGames);

/// <summary>Works out each bowler's over/under, high games and blocks of 800 in one squad.</summary>
internal static class SquadScoreMarks
{
    private const int Par = 200;
    private const int BlockLength = 3;
    private const int BigBlock = 800;

    public static IReadOnlyDictionary<Ulid, ScoreMarks> For(SquadStandings squad)
    {
        ArgumentNullException.ThrowIfNull(squad);

        var all = squad.Finished.Concat(squad.DidNotFinish).ToList();

        // A bowler who did not finish can still have the squad's high game.
        var high = all.SelectMany(s => s.Games)
            .GroupBy(g => g.GameNumber)
            .ToDictionary(g => g.Key, g => g.Max(x => x.Score));

        return all.ToDictionary(s => s.CompetitorId, s => new ScoreMarks(
            s.Games.Count == 0 ? null : s.Total - (Par * s.Games.Count),
            [.. s.Games.Where(g => g.Score == high[g.GameNumber]).Select(g => g.GameNumber)],
            [
                // Games 1-3, 4-6 and so on: only a full block counts.
                .. s.Games.GroupBy(g => (g.GameNumber - 1) / BlockLength)
                    .Where(block => block.Count() == BlockLength && block.Sum(g => g.Score) >= BigBlock)
                    .SelectMany(block => block.Select(g => g.GameNumber))
            ]));
    }
}