using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Security.ResetTwoFactor;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed class ResetTwoFactorRequestValidator : Validator<ResetTwoFactorRequest>
{
    public ResetTwoFactorRequestValidator()
    {
        RuleFor(r => r.UserId)
            .Must(id => Ulid.TryParse(id, out _))
            .WithErrorCode("ResetTwoFactorRequest.UserIdInvalid")
            .WithMessage("UserId must be a valid ULID.");
    }
}