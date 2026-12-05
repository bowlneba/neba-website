using FastEndpoints;

using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed class ReplaceRecoveryCodesRequestValidator : Validator<ReplaceRecoveryCodesRequest>
{
    public ReplaceRecoveryCodesRequestValidator()
    {
        RuleFor(r => r.Password).MustBePassword("ReplaceRecoveryCodesRequest");

        RuleFor(r => r.Code).MustBeCode("ReplaceRecoveryCodesRequest");
    }
}