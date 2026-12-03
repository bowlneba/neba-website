using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordRequestValidator
    : Validator<GetBowlingCenterRecordRequest>
{
    public GetBowlingCenterRecordRequestValidator()
    {
        // Letters are allowed: centers without a known number carry a placeholder starting with x.
        RuleFor(r => r.CertificationNumber)
            .NotEmpty()
            .WithErrorCode("GetBowlingCenterRecordRequest.CertificationNumberRequired")
            .WithMessage("Certification number is required.")
            .MaximumLength(6)
            .WithErrorCode("GetBowlingCenterRecordRequest.CertificationNumberTooLong")
            .WithMessage("Certification number must be 6 characters or fewer.");
    }
}
