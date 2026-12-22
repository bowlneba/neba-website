using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternRequestValidator : Validator<DeleteOilPatternRequest>
{
    public DeleteOilPatternRequestValidator()
    {
        RuleFor(r => r.OilPatternId)
            .NotEmpty().WithErrorCode("DeleteOilPatternRequest.IdRequired").WithMessage("Oil pattern ID is required.")
            .Length(26).WithErrorCode("DeleteOilPatternRequest.IdInvalidLength").WithMessage("Oil pattern ID must be a 26-character ULID.");
    }
}
