using Neba.Api.Features.Tournaments.DownloadTournamentArtifact;

namespace Neba.TestFactory.Tournaments;

internal static class DownloadTournamentArtifactRequestFactory
{
    public static DownloadTournamentArtifactRequest Create(
        string? tournamentId = null,
        string? artifactId = null)
        => new()
        {
            TournamentId = tournamentId ?? TournamentArtifactIds.ValidTournamentId,
            ArtifactId = artifactId ?? TournamentArtifactIds.ValidArtifactId
        };
}
