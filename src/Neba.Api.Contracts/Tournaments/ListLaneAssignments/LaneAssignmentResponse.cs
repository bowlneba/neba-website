namespace Neba.Api.Contracts.Tournaments.ListLaneAssignments;

/// <summary>Where one bowler starts. Holds nothing else about the bowler: anyone can read it.</summary>
public sealed record LaneAssignmentResponse
{
    /// <summary>The lane number.</summary>
    /// <example>5</example>
    public required int LaneNumber { get; init; }

    /// <summary>
    /// The spot, one or two capital letters. Meant to be one bowler's on a pair of lanes, but two may hold it for a
    /// moment while assignments are being changed.
    /// </summary>
    /// <example>A</example>
    public required string SpotLetter { get; init; }

    /// <summary>The bowler's display name.</summary>
    /// <example>Jane Smith</example>
    public required string BowlerName { get; init; }
}