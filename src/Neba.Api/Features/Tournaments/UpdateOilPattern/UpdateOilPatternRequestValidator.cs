using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;
using Neba.Api.Validation;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed class UpdateOilPatternRequestValidator : Validator<UpdateOilPatternRequest>
{
    public UpdateOilPatternRequestValidator()
    {
        RuleFor(r => r.OilPatternId)
            .NotEmpty().WithErrorCode("UpdateOilPatternRequest.IdRequired").WithMessage("Oil pattern ID is required.")
            .MustParseAsUlid().WithErrorCode("UpdateOilPatternRequest.IdInvalidLength").WithMessage("Oil pattern ID must be a 26-character ULID.");

        RuleFor(r => r.OilPattern)
            .NotNull().WithErrorCode("UpdateOilPatternRequest.OilPatternRequired").WithMessage("Oil pattern is required.")
            .SetValidator(new OilPatternInputValidator());
    }
}