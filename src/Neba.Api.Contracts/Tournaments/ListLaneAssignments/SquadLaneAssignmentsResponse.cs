namespace Neba.Api.Contracts.Tournaments.ListLaneAssignments;

/// <summary>One squad and the bowlers who have a lane in it.</summary>
public sealed record SquadLaneAssignmentsResponse
{
    /// <summary>The squad's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2Y</example>
    public required string SquadId { get; init; }

    /// <summary>When the squad starts, with the offset of Eastern time on that day.</summary>
    /// <example>2027-01-09T09:00:00-05:00</example>
    public required DateTimeOffset StartsAt { get; init; }

    /// <summary>The bowlers in lane then spot order. A bowler with no lane is left out.</summary>
    /// <example>[{"laneNumber":5,"spotLetter":"A","bowlerName":"Jane Smith"}]</example>
    public required IReadOnlyCollection<LaneAssignmentResponse> Bowlers { get; init; }
}