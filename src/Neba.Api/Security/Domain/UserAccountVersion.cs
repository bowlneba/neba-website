using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Neba.Api.Security.Domain;

/// <summary>
/// The version of a user account as an editor sees it. Built only from what the editor shows or changes, so
/// signing in, signing out or mistyping a password does not make an open edit out of date.
/// </summary>
internal static class UserAccountVersion
{
    public static string Compute(bool emailConfirmed, IEnumerable<string> roles, UserPermissionOverrides overrides)
    {
        var state = JsonSerializer.SerializeToUtf8Bytes(new
        {
            emailConfirmed,
            roles = roles.Order(StringComparer.Ordinal),
            added = overrides.Added.Order(StringComparer.Ordinal),
            removed = overrides.Removed.Order(StringComparer.Ordinal)
        });

        return Convert.ToHexString(SHA256.HashData(state));
    }
}
