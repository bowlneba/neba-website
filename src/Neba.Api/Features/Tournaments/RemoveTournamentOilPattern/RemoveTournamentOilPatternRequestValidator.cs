using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.RemoveTournamentOilPattern;

internal sealed class RemoveTournamentOilPatternRequestValidator
    : Validator<RemoveTournamentOilPatternRequest>
{
    public RemoveTournamentOilPatternRequestValidator()
    {
        RuleFor(r => r.Id)
            .NotEmpty().WithErrorCode("RemoveTournamentOilPatternRequest.IdRequired").WithMessage("Id is required.")
            .Length(26).WithErrorCode("RemoveTournamentOilPatternRequest.IdInvalidLength").WithMessage("Id must be a 26-character ULID.");
    }
}