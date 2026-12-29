namespace Neba.Api.Contracts.Tournaments.TournamentArtifacts;

/// <summary>The new artifact.</summary>
public sealed record AddedTournamentArtifactResponse
{
    /// <summary>The artifact's ID.</summary>
    public required string Id { get; init; }
}
