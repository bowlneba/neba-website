namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>What differs between two lists. The API sends no bowler ID, so a move is one row gone and one new.</summary>
internal sealed record LaneChanges
{
    public static LaneChanges None { get; } = new()
    {
        Added = new HashSet<(string SquadId, LaneRowViewModel Row)>(),
        Removed = new HashSet<(string SquadId, LaneRowViewModel Row)>()
    };

    /// <summary>Rows that are new, by squad.</summary>
    public required IReadOnlySet<(string SquadId, LaneRowViewModel Row)> Added { get; init; }

    /// <summary>Rows that are gone, by squad.</summary>
    public required IReadOnlySet<(string SquadId, LaneRowViewModel Row)> Removed { get; init; }

    public static LaneChanges Between(LaneAssignmentsViewModel before, LaneAssignmentsViewModel after)
    {
        var old = Rows(before);
        var current = Rows(after);

        return new LaneChanges
        {
            Added = current.Except(old).ToHashSet(),
            Removed = old.Except(current).ToHashSet()
        };
    }

    /// <summary>"Updated: lanes 5-6 and 9-10", from the changes the visitor can see; null when there are none.</summary>
    public string? Describe(Func<string, LaneRowViewModel, bool> isVisible)
        => DescribePairs(Added.Concat(Removed)
            .Where(change => isVisible(change.SquadId, change.Row))
            .Select(change => change.Row.PairStart));

    /// <summary>The same text for pairs given by their first lane, in any order.</summary>
    internal static string? DescribePairs(IEnumerable<int> firstLanes)
    {
        var pairs = firstLanes.Distinct().Order().Select(LaneRowViewModel.PairLabel).ToList();

        return pairs.Count switch
        {
            0 => null,
            1 => "Updated: lanes " + pairs[0],
            2 => "Updated: lanes " + pairs[0] + " and " + pairs[1],
            3 => "Updated: lanes " + pairs[0] + ", " + pairs[1] + " and " + pairs[2],
            _ => "Updated: " + pairs.Count.ToString(DisplayCulture.English) + " pairs of lanes"
        };
    }

    private static HashSet<(string SquadId, LaneRowViewModel Row)> Rows(LaneAssignmentsViewModel lanes)
        => [.. lanes.Squads.SelectMany(squad => squad.Rows.Select(row => (squad.Id, row)))];
}