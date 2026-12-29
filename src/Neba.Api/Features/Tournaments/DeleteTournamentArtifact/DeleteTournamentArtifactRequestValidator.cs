using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.DeleteTournamentArtifact;

internal sealed class DeleteTournamentArtifactRequestValidator
    : Validator<DeleteTournamentArtifactRequest>
{
    public DeleteTournamentArtifactRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "DeleteTournamentArtifactRequest.TournamentId");
        RuleFor(r => r.ArtifactId).IsUlid("Artifact ID", "DeleteTournamentArtifactRequest.ArtifactId");
    }
}
