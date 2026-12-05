using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Security.StartTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed class StartTwoFactorSetupRequestValidator : Validator<StartTwoFactorSetupRequest>
{
    public StartTwoFactorSetupRequestValidator()
    {
        RuleFor(r => r.Setup)
            .NotNull()
            .WithErrorCode("StartTwoFactorSetupRequest.SetupRequired")
            .WithMessage("Setup is required.");

        When(r => r.Setup is not null, () =>
        {
            RuleFor(r => r.Setup.Password).MustBePassword("StartTwoFactorSetupRequest");
        });
    }
}