using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.OilPatterns.CreateOilPattern;

namespace Neba.Api.Features.Tournaments.CreateOilPattern;

internal sealed class CreateOilPatternRequestValidator
    : Validator<CreateOilPatternRequest>
{
    public CreateOilPatternRequestValidator()
    {
        RuleFor(r => r.OilPattern)
            .NotNull().WithErrorCode("CreateOilPatternRequest.OilPatternRequired").WithMessage("Oil pattern is required.")
            .SetValidator(new OilPatternInputValidator());
    }
}