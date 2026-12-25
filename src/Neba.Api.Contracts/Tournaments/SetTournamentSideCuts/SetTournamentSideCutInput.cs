namespace Neba.Api.Contracts.Tournaments.SetTournamentSideCuts;

/// <summary>One side cut to set on a tournament.</summary>
public sealed record SetTournamentSideCutInput
{
    /// <summary>The side cut's ID.</summary>
    /// <example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string SideCutId { get; init; }

    /// <summary>From 1 to 100. Side cuts with the same number are combined.</summary>
    /// <example>1</example>
    public required int Priority { get; init; }

    /// <summary>One spot for this many entries, from 1 to 100.</summary>
    /// <example>7</example>
    public required int Ratio { get; init; }
}
