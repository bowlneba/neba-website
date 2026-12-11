using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Security.VerifyTwoFactorCode;

namespace Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;

internal sealed class VerifyTwoFactorCodeRequestValidator : Validator<VerifyTwoFactorCodeRequest>
{
    public VerifyTwoFactorCodeRequestValidator()
    {
        RuleFor(r => r.Verification)
            .NotNull()
            .WithErrorCode("VerifyTwoFactorCodeRequest.VerificationRequired")
            .WithMessage("Verification is required.");

        When(r => r.Verification is not null, () =>
            RuleFor(r => r.Verification.Code).MustBeCode("VerifyTwoFactorCodeRequest"));
    }
}
