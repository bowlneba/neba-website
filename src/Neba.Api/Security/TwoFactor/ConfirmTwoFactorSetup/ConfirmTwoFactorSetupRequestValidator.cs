using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed class ConfirmTwoFactorSetupRequestValidator : Validator<ConfirmTwoFactorSetupRequest>
{
    public ConfirmTwoFactorSetupRequestValidator()
    {
        RuleFor(r => r.Confirmation)
            .NotNull()
            .WithErrorCode("ConfirmTwoFactorSetupRequest.ConfirmationRequired")
            .WithMessage("Confirmation is required.");

        When(r => r.Confirmation is not null, () =>
        {
            RuleFor(r => r.Confirmation.Code).MustBeCode("ConfirmTwoFactorSetupRequest");
        });
    }
}