using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Tournaments.SetTournamentOilPattern;

namespace Neba.Api.Features.Tournaments.SetTournamentOilPattern;

internal sealed class SetTournamentOilPatternRequestValidator
    : Validator<SetTournamentOilPatternRequest>
{
    public SetTournamentOilPatternRequestValidator()
    {
        RuleFor(r => r.Id)
            .NotEmpty().WithErrorCode("SetTournamentOilPatternRequest.IdRequired").WithMessage("Tournament ID is required.")
            .Length(26).WithErrorCode("SetTournamentOilPatternRequest.IdInvalidLength").WithMessage("Tournament ID must be a 26-character ULID.");

        RuleFor(r => r.Pattern)
            .NotNull().WithErrorCode("SetTournamentOilPatternRequest.PatternRequired").WithMessage("Pattern is required.");

        RuleFor(r => r.Pattern.OilPatternId)
            .NotEmpty().WithErrorCode("SetTournamentOilPatternRequest.OilPatternIdRequired").WithMessage("Oil pattern ID is required.")
            .Length(26).WithErrorCode("SetTournamentOilPatternRequest.OilPatternIdInvalidLength").WithMessage("Oil pattern ID must be a 26-character ULID.")
            .When(r => r.Pattern is not null);
    }
}