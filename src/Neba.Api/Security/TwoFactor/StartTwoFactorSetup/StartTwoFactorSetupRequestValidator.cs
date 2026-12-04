using FastEndpoints;

using Neba.Api.Contracts.Security.StartTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed class StartTwoFactorSetupRequestValidator : Validator<StartTwoFactorSetupRequest>
{
    public StartTwoFactorSetupRequestValidator()
    {
        RuleFor(r => r.Password).MustBePassword("StartTwoFactorSetupRequest");
    }
}