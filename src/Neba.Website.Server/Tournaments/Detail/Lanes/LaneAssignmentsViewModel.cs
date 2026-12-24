namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>A tournament's lane assignments.</summary>
public sealed record LaneAssignmentsViewModel
{
    /// <summary>Whether the tournament is over. The section is then not shown.</summary>
    public required bool HasEnded { get; init; }

    /// <summary>The squads in the order they bowl.</summary>
    public required IReadOnlyList<LaneSquadViewModel> Squads { get; init; }

    /// <summary>Whether any bowler has a lane.</summary>
    public bool HasLanes => Squads.Any(squad => squad.Rows.Count > 0);
}
