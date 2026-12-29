using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.Api.Features.Tournaments.AddTournamentArtifact;

internal sealed class AddTournamentArtifactRequestValidator
    : Validator<AddTournamentArtifactRequest>
{
    public AddTournamentArtifactRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "AddTournamentArtifactRequest.TournamentId");

        RuleFor(r => r.Artifact)
            .NotNull().WithErrorCode("AddTournamentArtifactRequest.ArtifactRequired").WithMessage("Artifact is required.")
            .SetValidator(new TournamentArtifactInputValidator());

        RuleFor(r => r.File)
            .NotNull().WithErrorCode("AddTournamentArtifactRequest.FileRequired").WithMessage("File is required.");
    }
}
