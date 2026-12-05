using System.Globalization;
using System.Text.Json;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Encryption;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security;

/// <summary>
/// Identity's authenticator code check, plus a refusal of any code it has already accepted.
/// </summary>
/// <remarks>
/// <see cref="ValidateAsync"/> saves the user. Callers hold the user row lock and load the user after taking it.
/// </remarks>
internal sealed class SingleUseAuthenticatorTokenProvider(
    IHasher<AuthenticatorSecrets> hasher,
    TimeProvider timeProvider)
    : AuthenticatorTokenProvider<ApplicationUser>
{
    // Longer than the time Identity accepts one code (five steps of 30 seconds).
    private static readonly TimeSpan UsedCodeRetention = TimeSpan.FromMinutes(5);

    // The base reads the key, which would call Key Vault at the password step. The stored row is enough.
    public override async Task<bool> CanGenerateTwoFactorTokenAsync(UserManager<ApplicationUser> manager, ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(manager);

        return await manager.GetAuthenticationTokenAsync(
            user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.AuthenticatorKeyName) is not null;
    }

    public override async Task<bool> ValidateAsync(
        string purpose, string token, UserManager<ApplicationUser> manager, ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(user);

        if (!await base.ValidateAsync(purpose, token, manager, user))
        {
            return false;
        }

        // Parsed as the base parses it: " 012345" and "12345" are one code, so they must give one hash.
        var number = int.Parse(token, NumberStyles.Integer, CultureInfo.CurrentCulture);
        var hash = hasher.Hash(string.Create(CultureInfo.InvariantCulture, $"{user.Id}:totp:{number}")).Value;

        var now = timeProvider.GetUtcNow();
        var recent = (await ReadUsedCodesAsync(manager, user))
            .Where(used => now - used.AcceptedAt < UsedCodeRetention)
            .ToList();

        if (recent.Exists(used => string.Equals(used.Hash, hash, StringComparison.Ordinal)))
        {
            return false;
        }

        recent.Add(new UsedCode(hash, now));

        // Fails when another request saved this user first, so two requests cannot both use the code.
        var saved = await manager.SetAuthenticationTokenAsync(
            user, TwoFactorTokens.LoginProvider, TwoFactorTokens.UsedCodesName, JsonSerializer.Serialize(recent));

        return saved.Succeeded;
    }

    private static async Task<IReadOnlyList<UsedCode>> ReadUsedCodesAsync(
        UserManager<ApplicationUser> manager, ApplicationUser user)
    {
        var json = await manager.GetAuthenticationTokenAsync(
            user, TwoFactorTokens.LoginProvider, TwoFactorTokens.UsedCodesName);

        // A value that cannot be read throws: treating it as empty would let a used code in again.
        return json is null ? [] : JsonSerializer.Deserialize<List<UsedCode>>(json) ?? [];
    }

    private sealed record UsedCode(string Hash, DateTimeOffset AcceptedAt);
}