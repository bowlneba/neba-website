using Microsoft.AspNetCore.Identity;

using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor;

/// <summary>Turns two-factor sign-in off and deletes everything stored for it.</summary>
internal sealed class TwoFactorRemover(UserManager<ApplicationUser> userManager)
{
    public async Task RemoveAsync(ApplicationUser user)
    {
        // Renews the security stamp, but leaves the key and the codes behind.
        (await userManager.SetTwoFactorEnabledAsync(user, enabled: false)).EnsureSucceeded("turn two-factor off");

        await RemoveTokenAsync(user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.AuthenticatorKeyName);
        await RemoveTokenAsync(user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.RecoveryCodesName);
        await RemoveTokenAsync(user, TwoFactorTokens.LoginProvider, TwoFactorTokens.UsedCodesName);
    }

    private async Task RemoveTokenAsync(ApplicationUser user, string loginProvider, string name)
        => (await userManager.RemoveAuthenticationTokenAsync(user, loginProvider, name))
            .EnsureSucceeded($"remove the {name} token");
}