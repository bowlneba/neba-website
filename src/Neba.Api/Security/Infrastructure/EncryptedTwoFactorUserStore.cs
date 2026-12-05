using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.Infrastructure;

/// <summary>
/// Identity's user store, except that the authenticator key is stored encrypted and recovery codes are stored
/// hashed. Identity's own store keeps both in plain text.
/// </summary>
internal sealed class EncryptedTwoFactorUserStore(
    SecurityDbContext context,
    IEncryptor<AuthenticatorSecrets> encryptor,
    IHasher<AuthenticatorSecrets> hasher,
    IdentityErrorDescriber? describer = null)
    : UserStore<ApplicationUser, ApplicationRole, SecurityDbContext, Ulid>(context, describer)
{
    private const char RecoveryCodeSeparator = ';';

    public override async Task SetAuthenticatorKeyAsync(ApplicationUser user, string key, CancellationToken cancellationToken)
    {
        var encrypted = await encryptor.EncryptAsync(key, cancellationToken);

        await base.SetAuthenticatorKeyAsync(user, encrypted.Value, cancellationToken);
    }

    public override async Task<string?> GetAuthenticatorKeyAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var stored = await base.GetAuthenticatorKeyAsync(user, cancellationToken);

        return stored is null
            ? null
            : await encryptor.DecryptAsync(new Encrypted<AuthenticatorSecrets>(stored), cancellationToken);
    }

    public override Task ReplaceCodesAsync(ApplicationUser user, IEnumerable<string> recoveryCodes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(recoveryCodes);

        var hashes = recoveryCodes.Select(code => HashRecoveryCode(user, code)).ToList();

        return base.ReplaceCodesAsync(user, hashes, cancellationToken);
    }

    // Does not call base.RedeemCodeAsync: it writes the remaining codes through the ReplaceCodesAsync override
    // above, which would hash the hashes again.
    public override async Task<bool> RedeemCodeAsync(ApplicationUser user, string code, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentException.ThrowIfNullOrEmpty(code);

        var stored = await GetTokenAsync(
            user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.RecoveryCodesName, cancellationToken);

        var hashes = (stored ?? string.Empty)
            .Split(RecoveryCodeSeparator, StringSplitOptions.RemoveEmptyEntries)
            .ToList();

        if (!hashes.Remove(HashRecoveryCode(user, code)))
        {
            return false;
        }

        // Not saved here. UserManager saves this edit together with the user, guarded by ConcurrencyStamp.
        await base.ReplaceCodesAsync(user, hashes, cancellationToken);

        return true;
    }

    // The user ID is part of the input, so one user's hash matches nothing for another.
    private string HashRecoveryCode(ApplicationUser user, string code)
    {
        var normalized = string.Concat(code.Where(c => c != '-' && !char.IsWhiteSpace(c))).ToUpperInvariant();

        return hasher.Hash($"{user.Id}:recovery:{normalized}").Value;
    }
}