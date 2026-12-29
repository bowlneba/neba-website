using FastEndpoints;

namespace Neba.Api.Features.Tournaments.DownloadTournamentArtifact;

internal sealed class DownloadTournamentArtifactRequest
{
    [BindFrom("tournamentId")]
    public string TournamentId { get; set; } = string.Empty;

    [BindFrom("artifactId")]
    public string ArtifactId { get; set; } = string.Empty;
}
