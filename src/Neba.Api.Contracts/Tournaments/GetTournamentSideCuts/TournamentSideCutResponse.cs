namespace Neba.Api.Contracts.Tournaments.GetTournamentSideCuts;

/// <summary>A side cut one tournament has.</summary>
public sealed record TournamentSideCutResponse
{
    /// <summary>The side cut's ID.</summary>
    /// <example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string SideCutId { get; init; }

    /// <summary>The side cut's name, given even when it is no longer active.</summary>
    /// <example>Senior</example>
    public required string Name { get; init; }

    /// <summary>A bowler belongs to the side cut with the lowest number they fit.</summary>
    /// <example>1</example>
    public required int Priority { get; init; }

    /// <summary>One spot for this many entries.</summary>
    /// <example>7</example>
    public required int Ratio { get; init; }
}