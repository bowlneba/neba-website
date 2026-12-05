using FastEndpoints;

using Neba.Api.Contracts.Security.ResetTwoFactor;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed class ResetTwoFactorRequestValidator : Validator<ResetTwoFactorRequest>
{
    public ResetTwoFactorRequestValidator()
    {
        RuleFor(r => r.UserId).MustBeUlid("ResetTwoFactorRequest");
    }
}