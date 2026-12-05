using ErrorOr;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal static class ResetTwoFactorErrors
{
    public static Error OwnAccount
        => Error.Forbidden("ResetTwoFactor.OwnAccount", "You can't reset your own two-factor sign-in.");

    public static Error AdminOnly
        => Error.Forbidden("ResetTwoFactor.AdminOnly", "Only an Admin can reset an Admin's two-factor sign-in.");
}