using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.Api.Features.Tournaments.EditTournamentArtifact;

internal sealed class EditTournamentArtifactRequestValidator
    : Validator<EditTournamentArtifactRequest>
{
    public EditTournamentArtifactRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "EditTournamentArtifactRequest.TournamentId");
        RuleFor(r => r.ArtifactId).IsUlid("Artifact ID", "EditTournamentArtifactRequest.ArtifactId");

        RuleFor(r => r.Artifact)
            .NotNull().WithErrorCode("EditTournamentArtifactRequest.ArtifactRequired").WithMessage("Artifact is required.")
            .SetValidator(new TournamentArtifactInputValidator());
    }
}
