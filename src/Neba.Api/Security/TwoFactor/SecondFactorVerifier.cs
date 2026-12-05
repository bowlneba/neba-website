using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor;

/// <summary>
/// Checks a password, an authenticator app code or a recovery code. Every wrong one counts toward lockout.
/// </summary>
internal sealed class SecondFactorVerifier(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager)
{
    public async Task<ErrorOr<Success>> VerifyPasswordAsync(ApplicationUser user, string password)
    {
        var check = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);

        return check switch
        {
            { IsLockedOut: true } => TwoFactorErrors.LockedOut,
            { Succeeded: true } => Result.Success,
            _ => TwoFactorErrors.IncorrectPassword
        };
    }

    public async Task<ErrorOr<Success>> VerifyCodeAsync(ApplicationUser user, string code, bool isRecoveryCode)
    {
        if (await userManager.IsLockedOutAsync(user))
        {
            return TwoFactorErrors.LockedOut;
        }

        // People type codes with the spaces and hyphens they were shown.
        var normalized = code.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);

        // Nothing left (a code of only hyphens) is a wrong code like any other: Identity throws on an empty one.
        var accepted = normalized.Length > 0 && await IsAcceptedAsync(user, normalized, isRecoveryCode);

        if (accepted)
        {
            return Result.Success;
        }

        (await userManager.AccessFailedAsync(user)).EnsureSucceeded("count a failed code");

        return await userManager.IsLockedOutAsync(user)
            ? TwoFactorErrors.LockedOut
            : TwoFactorErrors.IncorrectCode;
    }

    private async Task<bool> IsAcceptedAsync(ApplicationUser user, string code, bool isRecoveryCode)
        => isRecoveryCode
            ? (await userManager.RedeemTwoFactorRecoveryCodeAsync(user, code)).Succeeded
            : await userManager.VerifyTwoFactorTokenAsync(
                user, userManager.Options.Tokens.AuthenticatorTokenProvider, code);
}