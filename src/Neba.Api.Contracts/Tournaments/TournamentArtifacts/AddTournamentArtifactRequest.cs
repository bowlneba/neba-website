namespace Neba.Api.Contracts.Tournaments.TournamentArtifacts;

/// <summary>Adds a staged file to a tournament.</summary>
public sealed record AddTournamentArtifactRequest
{
    /// <summary>The tournament, from the route.</summary>
    public required string TournamentId { get; init; }

    /// <summary>What staff say about the file.</summary>
    public required TournamentArtifactInput Artifact { get; init; }

    /// <summary>The staged file.</summary>
    public required TournamentArtifactFile File { get; init; }
}
