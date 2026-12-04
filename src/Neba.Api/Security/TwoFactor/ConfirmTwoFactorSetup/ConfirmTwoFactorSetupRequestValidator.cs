using FastEndpoints;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed class ConfirmTwoFactorSetupRequestValidator : Validator<ConfirmTwoFactorSetupRequest>
{
    public ConfirmTwoFactorSetupRequestValidator()
    {
        RuleFor(r => r.Code).MustBeCode("ConfirmTwoFactorSetupRequest");
    }
}