using FastEndpoints;

namespace Neba.Api.Features.Tournaments.DeleteTournamentArtifact;

internal sealed class DeleteTournamentArtifactRequest
{
    [BindFrom("tournamentId")]
    public string TournamentId { get; set; } = string.Empty;

    [BindFrom("artifactId")]
    public string ArtifactId { get; set; } = string.Empty;
}
