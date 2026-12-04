using Microsoft.AspNetCore.Identity;

using Neba.Api.Security.Domain;

namespace Neba.TestFactory.Security;

/// <summary>What the user would hold after turning two-factor sign-in on.</summary>
public sealed record TwoFactorEnrollment(string SharedKey, IReadOnlyList<string> RecoveryCodes);

/// <summary>
/// Turns two-factor sign-in on through <see cref="UserManager{TUser}"/>, without the setup endpoints.
/// The container behind the manager must register the two-factor store and secrets.
/// </summary>
public static class TwoFactorUserSeeder
{
    public const int RecoveryCodeCount = 10;

    /// <summary>Creates a confirmed user with two-factor sign-in on.</summary>
    public static async Task<(ApplicationUser User, TwoFactorEnrollment Enrollment)> SeedAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser? user = null,
        string? password = null)
    {
        ArgumentNullException.ThrowIfNull(userManager);

        var seeded = user ?? ApplicationUserFactory.Create(emailConfirmed: true);
        EnsureSucceeded(await userManager.CreateAsync(seeded, password ?? LoginRequestFactory.ValidPassword));

        return (seeded, await EnableAsync(userManager, seeded));
    }

    /// <summary>Turns two-factor sign-in on for a stored user. Renews the security stamp.</summary>
    public static async Task<TwoFactorEnrollment> EnableAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(userManager);
        ArgumentNullException.ThrowIfNull(user);

        EnsureSucceeded(await userManager.ResetAuthenticatorKeyAsync(user));

        var sharedKey = await userManager.GetAuthenticatorKeyAsync(user)
            ?? throw new InvalidOperationException("The new authenticator key could not be read.");

        EnsureSucceeded(await userManager.SetTwoFactorEnabledAsync(user, enabled: true));

        var codes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount)
            ?? throw new InvalidOperationException("Recovery codes could not be created.");

        return new TwoFactorEnrollment(sharedKey, [.. codes]);
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Seeding a two-factor user failed: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }
    }
}