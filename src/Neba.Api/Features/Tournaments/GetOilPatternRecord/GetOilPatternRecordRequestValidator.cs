using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordRequestValidator : Validator<GetOilPatternRecordRequest>
{
    public GetOilPatternRecordRequestValidator()
    {
        RuleFor(r => r.OilPatternId)
            .NotEmpty().WithErrorCode("GetOilPatternRecordRequest.IdRequired").WithMessage("Oil pattern ID is required.")
            .Length(26).WithErrorCode("GetOilPatternRecordRequest.IdInvalidLength").WithMessage("Oil pattern ID must be a 26-character ULID.");
    }
}
