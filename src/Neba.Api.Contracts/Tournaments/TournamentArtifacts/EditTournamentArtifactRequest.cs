namespace Neba.Api.Contracts.Tournaments.TournamentArtifacts;

/// <summary>Changes a tournament artifact.</summary>
public sealed record EditTournamentArtifactRequest
{
    /// <summary>The tournament, from the route.</summary>
    public required string TournamentId { get; init; }

    /// <summary>The artifact, from the route.</summary>
    public required string ArtifactId { get; init; }

    /// <summary>What staff say about the file.</summary>
    public required TournamentArtifactInput Artifact { get; init; }
}
