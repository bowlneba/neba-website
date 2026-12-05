using FastEndpoints;

using Neba.Api.Contracts.Security.TurnOffTwoFactor;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed class TurnOffTwoFactorRequestValidator : Validator<TurnOffTwoFactorRequest>
{
    public TurnOffTwoFactorRequestValidator()
    {
        RuleFor(r => r.Password).MustBePassword("TurnOffTwoFactorRequest");

        RuleFor(r => r.Code).MustBeCode("TurnOffTwoFactorRequest");
    }
}