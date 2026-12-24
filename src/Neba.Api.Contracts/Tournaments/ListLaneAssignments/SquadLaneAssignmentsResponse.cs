namespace Neba.Api.Contracts.Tournaments.ListLaneAssignments;

/// <summary>One squad and the bowlers who have a lane in it.</summary>
public sealed record SquadLaneAssignmentsResponse
{
    /// <summary>The squad's ID.</summary>
    public required string SquadId { get; init; }

    /// <summary>When the squad starts, with the offset of Eastern time on that day.</summary>
    public required DateTimeOffset StartsAt { get; init; }

    /// <summary>The bowlers in lane then spot order. A bowler with no lane is left out.</summary>
    public required IReadOnlyCollection<LaneAssignmentResponse> Bowlers { get; init; }
}
