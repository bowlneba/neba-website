using FluentValidation;

namespace Neba.Api.Security.TwoFactor;

/// <summary>Shape rules shared by the two-factor request validators.</summary>
internal static class TwoFactorRequestRules
{
    // Room for an app code or a recovery code typed with spaces.
    internal const int CodeMaxLength = 32;
    internal const int PasswordMaxLength = 1024;

    extension<T>(IRuleBuilder<T, string> rule)
    {
        public IRuleBuilderOptions<T, string> MustBeUlid(string errorCodePrefix)
            => rule
                .Must(id => Ulid.TryParse(id, out _))
                .WithErrorCode($"{errorCodePrefix}.UserIdInvalid")
                .WithMessage("UserId must be a valid ULID.");

        public IRuleBuilderOptions<T, string> MustBeCode(string errorCodePrefix)
            => rule
                .NotEmpty()
                .WithErrorCode($"{errorCodePrefix}.CodeRequired")
                .WithMessage("Code is required.")
                .MaximumLength(CodeMaxLength)
                .WithErrorCode($"{errorCodePrefix}.CodeTooLong")
                .WithMessage($"Code must be {CodeMaxLength} characters or fewer.");

        public IRuleBuilderOptions<T, string> MustBePassword(string errorCodePrefix)
            => rule
                .NotEmpty()
                .WithErrorCode($"{errorCodePrefix}.PasswordRequired")
                .WithMessage("Password is required.")
                .MaximumLength(PasswordMaxLength)
                .WithErrorCode($"{errorCodePrefix}.PasswordTooLong")
                .WithMessage($"Password must be {PasswordMaxLength} characters or fewer.");
    }
}