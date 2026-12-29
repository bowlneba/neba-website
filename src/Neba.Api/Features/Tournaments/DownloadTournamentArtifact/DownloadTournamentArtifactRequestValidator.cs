using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.DownloadTournamentArtifact;

internal sealed class DownloadTournamentArtifactRequestValidator
    : Validator<DownloadTournamentArtifactRequest>
{
    public DownloadTournamentArtifactRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "DownloadTournamentArtifactRequest.TournamentId");
        RuleFor(r => r.ArtifactId).IsUlid("Artifact ID", "DownloadTournamentArtifactRequest.ArtifactId");
    }
}
