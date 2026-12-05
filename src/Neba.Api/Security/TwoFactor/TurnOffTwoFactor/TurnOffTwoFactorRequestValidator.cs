using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Security.TurnOffTwoFactor;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed class TurnOffTwoFactorRequestValidator : Validator<TurnOffTwoFactorRequest>
{
    public TurnOffTwoFactorRequestValidator()
    {
        RuleFor(r => r.Proof)
            .NotNull()
            .WithErrorCode("TurnOffTwoFactorRequest.ProofRequired")
            .WithMessage("Proof is required.");

        When(r => r.Proof is not null, () =>
        {
            RuleFor(r => r.Proof.Password).MustBePassword("TurnOffTwoFactorRequest");

            RuleFor(r => r.Proof.Code).MustBeCode("TurnOffTwoFactorRequest");
        });
    }
}