using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Neba.Api.Contracts.Security;

namespace Neba.Api.Security;

internal static class CallerClaimsExtensions
{
    extension(ClaimsPrincipal principal)
    {
        /// <summary>The caller's user ID from the JWT, or null when missing or not a ULID.</summary>
        public Ulid? CallerUserId
            => Ulid.TryParse(
                principal.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? principal.FindFirstValue(ClaimTypes.NameIdentifier),
                out var id)
                ? id
                : null;

        /// <summary>The permission values on the caller's JWT.</summary>
        public IReadOnlyCollection<string> CallerPermissions()
            => [.. principal.FindAll(Permissions.ClaimType).Select(claim => claim.Value)];

        /// <summary>The authentication methods on the caller's JWT. Empty when it carries none.</summary>
        public IReadOnlyCollection<string> CallerAuthenticationMethods()
            => principal.SessionAuthenticationMethodValues();

        /// <summary>When the caller's session last accepted a two-factor code, or null.</summary>
        public DateTimeOffset? CallerCodeAcceptedAt()
            => principal.TwoFactorCodeAcceptedAt;

        /// <summary>The name to record against a staff action: the caller's email, or "unknown".</summary>
        public string CallerDisplayName
            => principal.FindFirstValue(JwtRegisteredClaimNames.Email) ?? principal.FindFirstValue(ClaimTypes.Email) ?? "unknown";
    }
}