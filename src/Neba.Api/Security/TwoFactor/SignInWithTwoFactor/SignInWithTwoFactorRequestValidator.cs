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
        RuleFor(r => r.SignIn)
            .NotNull()
            .WithErrorCode("SignInWithTwoFactorRequest.SignInRequired")
            .WithMessage("SignIn is required.");

        When(r => r.SignIn is not null, () =>
        {
            RuleFor(r => r.SignIn.UserId).MustBeUlid("SignInWithTwoFactorRequest");

            RuleFor(r => r.SignIn.Challenge)
                .NotEmpty()
                .WithErrorCode("SignInWithTwoFactorRequest.ChallengeRequired")
                .WithMessage("Challenge is required.")
                .MaximumLength(ChallengeMaxLength)
                .WithErrorCode("SignInWithTwoFactorRequest.ChallengeTooLong")
                .WithMessage($"Challenge must be {ChallengeMaxLength} characters or fewer.");

            RuleFor(r => r.SignIn.Code).MustBeCode("SignInWithTwoFactorRequest");
        });
    }
}