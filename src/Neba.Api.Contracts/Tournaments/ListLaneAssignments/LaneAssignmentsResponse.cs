namespace Neba.Api.Contracts.Tournaments.ListLaneAssignments;

/// <summary>A tournament's lane assignments, by squad.</summary>
public sealed record LaneAssignmentsResponse
{
    /// <summary>Whether the tournament is over. Its lane assignments are then no longer given out.</summary>
    /// <example>false</example>
    public required bool HasEnded { get; init; }

    /// <summary>The squads in the order they bowl; empty once the tournament is over.</summary>
    /// <example>[{"squadId":"01JZ8K3M4N5P6Q7R8S9T0V1W2Y","startsAt":"2027-01-09T09:00:00-05:00","bowlers":[{"laneNumber":5,"spotLetter":"A","bowlerName":"Jane Smith"}]}]</example>
    public required IReadOnlyCollection<SquadLaneAssignmentsResponse> Squads { get; init; }
}