using System.Globalization;
using System.Security.Claims;

namespace Neba.Api.Contracts.Security;

/// <summary>
/// Extension methods for <see cref="ClaimsPrincipal"/> to check for permissions.
/// </summary>
public static class ClaimsPrincipalPermissionExtensions
{
    // The last second of year 9999, the most DateTimeOffset holds.
    private const long MaxUnixSeconds = 253_402_300_799;

    extension(ClaimsPrincipal user)
    {
        /// <summary>
        /// Checks if the user has any of the specified permissions.
        /// </summary>
        /// <param name="permissions">The permissions to check.</param>
        /// <returns>True if the user has any of the specified permissions; otherwise, false.</returns>
        public bool HasAnyPermission(IReadOnlyCollection<Permissions> permissions)
            => permissions.Any(permission => user.HasClaim(Permissions.ClaimType, permission.Value));

        /// <summary>
        /// The session's authentication methods, from either the token's own claim type or the one the bearer
        /// scheme renames it to. Empty when the principal carries none.
        /// </summary>
        public IReadOnlyList<string> SessionAuthenticationMethodValues()
            => [.. user.Claims
                .Where(claim => claim.Type is AuthenticationMethods.ClaimType or AuthenticationMethods.MappedClaimType)
                .Select(claim => claim.Value)];

        /// <summary>Whether the current session signed in with two factors.</summary>
        public bool SignedInWithTwoFactor
            => user.SessionAuthenticationMethodValues().Contains(AuthenticationMethods.MultiFactor, StringComparer.Ordinal);

        /// <summary>
        /// When the session last accepted a two-factor code, from the <c>two_factor_at</c> claim. Null when the
        /// claim is missing or unreadable. The API's gate decides whether it is recent; nothing else should.
        /// </summary>
        public DateTimeOffset? TwoFactorCodeAcceptedAt
            => long.TryParse(
                   user.FindFirst(AuthenticationMethods.CodeAcceptedAtClaimType)?.Value,
                   NumberStyles.None,
                   CultureInfo.InvariantCulture,
                   out var seconds)
               && seconds is >= 0 and <= MaxUnixSeconds
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : null;
    }
}