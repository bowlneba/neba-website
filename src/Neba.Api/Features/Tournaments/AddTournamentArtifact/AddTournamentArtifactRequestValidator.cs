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

        // "required" lets an explicit null through, and the handler reads these.
        When(r => r.File is not null, () =>
        {
            RuleFor(r => r.File.Container)
                .NotEmpty().WithErrorCode("AddTournamentArtifactRequest.ContainerRequired").WithMessage("Container is required.");

            RuleFor(r => r.File.Path)
                .NotEmpty().WithErrorCode("AddTournamentArtifactRequest.PathRequired").WithMessage("Path is required.");

            RuleFor(r => r.File.ContentType)
                .NotEmpty().WithErrorCode("AddTournamentArtifactRequest.ContentTypeRequired").WithMessage("Content type is required.");

            RuleFor(r => r.File.SizeInBytes)
                .InclusiveBetween(1, TournamentArtifactLimits.MaxFileBytes)
                .WithErrorCode("AddTournamentArtifactRequest.SizeOutOfRange").WithMessage("File size must be from 1 byte to 25 MB.");
        });
    }
}