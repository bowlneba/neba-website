using ErrorOr;

namespace Neba.Api.Security.TwoFactor;

internal static class TwoFactorErrors
{
    public static Error InvalidChallenge
        => Error.Unauthorized("TwoFactor.InvalidChallenge", "Your sign-in has expired. Enter your email and password again.");

    // Conflict, not Validation: the same payload succeeds once the lockout ends.
    public static Error LockedOut
        => Error.Conflict("TwoFactor.LockedOut", "Too many incorrect attempts. Try again in a few minutes.");

    public static Error AlreadyOn
        => Error.Conflict("TwoFactor.AlreadyOn", "Two-factor sign-in is already on.");

    public static Error NoPendingKey
        => Error.Conflict("TwoFactor.NoPendingKey", "Start turning two-factor sign-in on before entering a code.");

    public static Error NotOn
        => Error.Conflict("TwoFactor.NotOn", "Two-factor sign-in is not on.");

    public static Error IncorrectCode
        => Error.Validation("TwoFactor.IncorrectCode", "That code is incorrect or has already been used.");

    public static Error IncorrectPassword
        => Error.Validation("TwoFactor.IncorrectPassword", "Password is incorrect.");

    public static Error UserNotFound
        => Error.NotFound("TwoFactor.UserNotFound", "No user was found.");
}