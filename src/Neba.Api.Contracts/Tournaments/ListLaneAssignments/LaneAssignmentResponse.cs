namespace Neba.Api.Contracts.Tournaments.ListLaneAssignments;

/// <summary>Where one bowler starts. Holds nothing else about the bowler: anyone can read it.</summary>
public sealed record LaneAssignmentResponse
{
    /// <summary>The lane number.</summary>
    public required int LaneNumber { get; init; }

    /// <summary>The spot, one or two capital letters. Used once on a pair of lanes.</summary>
    public required string SpotLetter { get; init; }

    /// <summary>The bowler's display name.</summary>
    public required string BowlerName { get; init; }
}
