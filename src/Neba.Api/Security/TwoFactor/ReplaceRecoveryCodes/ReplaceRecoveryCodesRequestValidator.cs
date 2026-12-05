using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed class ReplaceRecoveryCodesRequestValidator : Validator<ReplaceRecoveryCodesRequest>
{
    public ReplaceRecoveryCodesRequestValidator()
    {
        RuleFor(r => r.Proof)
            .NotNull()
            .WithErrorCode("ReplaceRecoveryCodesRequest.ProofRequired")
            .WithMessage("Proof is required.");

        When(r => r.Proof is not null, () =>
        {
            RuleFor(r => r.Proof.Password).MustBePassword("ReplaceRecoveryCodesRequest");

            RuleFor(r => r.Proof.Code).MustBeCode("ReplaceRecoveryCodesRequest");
        });
    }
}