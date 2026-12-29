using Neba.Api.Features.Tournaments.DeleteTournamentArtifact;

namespace Neba.TestFactory.Tournaments;

internal static class DeleteTournamentArtifactRequestFactory
{
    public static DeleteTournamentArtifactRequest Create(
        string? tournamentId = null,
        string? artifactId = null)
        => new()
        {
            TournamentId = tournamentId ?? TournamentArtifactIds.ValidTournamentId,
            ArtifactId = artifactId ?? TournamentArtifactIds.ValidArtifactId
        };
}
