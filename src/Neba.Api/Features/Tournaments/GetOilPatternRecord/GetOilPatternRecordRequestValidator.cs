using FastEndpoints;

using FluentValidation;

using Neba.Api.Validation;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordRequestValidator : Validator<GetOilPatternRecordRequest>
{
    public GetOilPatternRecordRequestValidator()
    {
        RuleFor(r => r.OilPatternId)
            .NotEmpty().WithErrorCode("GetOilPatternRecordRequest.IdRequired").WithMessage("Oil pattern ID is required.")
            .MustParseAsUlid().WithErrorCode("GetOilPatternRecordRequest.IdInvalidLength").WithMessage("Oil pattern ID must be a 26-character ULID.");
    }
}