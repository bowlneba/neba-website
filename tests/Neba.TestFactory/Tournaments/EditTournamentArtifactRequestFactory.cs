using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.TestFactory.Tournaments;

public static class EditTournamentArtifactRequestFactory
{
    public static EditTournamentArtifactRequest Create(
        string? tournamentId = null,
        string? artifactId = null,
        TournamentArtifactInput? artifact = null)
        => new()
        {
            TournamentId = tournamentId ?? TournamentArtifactIds.ValidTournamentId,
            ArtifactId = artifactId ?? TournamentArtifactIds.ValidArtifactId,
            Artifact = artifact ?? TournamentArtifactInputFactory.Create()
        };
}
