using FluentValidation;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

internal sealed class TournamentArtifactInputValidator
    : AbstractValidator<TournamentArtifactInput>
{
    public TournamentArtifactInputValidator()
    {
        RuleFor(input => input.Name)
            .NotEmpty().WithErrorCode("TournamentArtifactInput.NameRequired").WithMessage("A name is required.")
            .MaximumLength(TournamentArtifactLimits.MaxNameLength)
            .WithErrorCode("TournamentArtifactInput.NameInvalid")
            .WithMessage($"A name can have {TournamentArtifactLimits.MaxNameLength} characters at most.");

        RuleFor(input => input.Category)
            .Must(value => ArtifactCategory.TryFromValue(value, out _))
            .WithErrorCode("TournamentArtifactInput.CategoryInvalid")
            .WithMessage("Choose a category.");

        RuleFor(input => input.Audience)
            .Must(value => ArtifactAudience.TryFromValue(value, out _))
            .WithErrorCode("TournamentArtifactInput.AudienceInvalid")
            .WithMessage("Choose who can see the file.");

        RuleFor(input => input.SquadId)
            .Must(value => value is null || BowlerIdFormat.IsUlid(value))
            .WithErrorCode("TournamentArtifactInput.SquadIdInvalid")
            .WithMessage("Squad ID must be a 26-character ULID.");
    }
}
