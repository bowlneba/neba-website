namespace Neba.Api.Contracts.Tournaments.SetTournamentSideCuts;

/// <summary>Replaces a tournament's side cuts.</summary>
public sealed record SetTournamentSideCutsRequest
{
    /// <summary>The tournament's ID.</summary>
    /// <example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string Id { get; init; }

    /// <summary>The whole set. An empty list removes every side cut.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<SetTournamentSideCutInput> SideCuts { get; init; }
}
