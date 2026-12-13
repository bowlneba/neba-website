using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.TaxReporting.VerifyTinManually;

namespace Neba.Api.Features.TaxReporting.VerifyTinManually;

internal sealed class VerifyTinManuallyRequestValidator
    : Validator<VerifyTinManuallyRequest>
{
    public VerifyTinManuallyRequestValidator()
    {
        RuleFor(r => r.BowlerId).IsTinBowlerId("VerifyTinManuallyRequest");

        RuleFor(r => r.Verification)
            .NotNull()
            .WithErrorCode("VerifyTinManuallyRequest.VerificationRequired")
            .WithMessage("Verification is required.");

        When(r => r.Verification is not null, () =>
        {
            RuleFor(r => r.Verification.Reason).IsTinReason("VerifyTinManuallyRequest");
        });
    }
}
