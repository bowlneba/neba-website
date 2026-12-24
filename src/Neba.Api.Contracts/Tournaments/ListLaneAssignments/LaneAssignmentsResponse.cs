namespace Neba.Api.Contracts.Tournaments.ListLaneAssignments;

/// <summary>A tournament's lane assignments, by squad.</summary>
public sealed record LaneAssignmentsResponse
{
    /// <summary>Whether the tournament is over. Its lane assignments are then no longer given out.</summary>
    public required bool HasEnded { get; init; }

    /// <summary>The squads in the order they bowl; empty once the tournament is over.</summary>
    public required IReadOnlyCollection<SquadLaneAssignmentsResponse> Squads { get; init; }
}
