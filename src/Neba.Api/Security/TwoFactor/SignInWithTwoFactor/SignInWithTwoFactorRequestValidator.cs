using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Security.SignInWithTwoFactor;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed class SignInWithTwoFactorRequestValidator : Validator<SignInWithTwoFactorRequest>
{
    // A data protection token for this purpose is a few hundred characters.
    private const int ChallengeMaxLength = 2048;

    public SignInWithTwoFactorRequestValidator()
    {
        RuleFor(r => r.UserId)
            .Must(id => Ulid.TryParse(id, out _))
            .WithErrorCode("SignInWithTwoFactorRequest.UserIdInvalid")
            .WithMessage("UserId must be a valid ULID.");

        RuleFor(r => r.Challenge)
            .NotEmpty()
            .WithErrorCode("SignInWithTwoFactorRequest.ChallengeRequired")
            .WithMessage("Challenge is required.")
            .MaximumLength(ChallengeMaxLength)
            .WithErrorCode("SignInWithTwoFactorRequest.ChallengeTooLong")
            .WithMessage($"Challenge must be {ChallengeMaxLength} characters or fewer.");

        RuleFor(r => r.Code).MustBeCode("SignInWithTwoFactorRequest");
    }
}