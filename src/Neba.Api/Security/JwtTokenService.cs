using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

using Microsoft.IdentityModel.Tokens;

using Neba.Api.Contracts.Security;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security;

internal sealed class JwtTokenService(JwtSettings settings, TimeProvider timeProvider)
    : IJwtTokenService
{
    public TokenPair CreateTokenPair(
        ApplicationUser user,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<Permissions> permissions,
        IReadOnlyCollection<string> authenticationMethods,
        DateTimeOffset? twoFactorCodeAcceptedAt)
    {
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(settings.AccessTokenExpiryMinutes);

        List<Claim> claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email!),
            new Claim(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        ];

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        foreach (var permission in permissions)
        {
            claims.Add(new Claim(Permissions.ClaimType, permission.Value));
        }

        foreach (var method in authenticationMethods)
        {
            claims.Add(new Claim(AuthenticationMethods.ClaimType, method));
        }

        if (twoFactorCodeAcceptedAt is { } acceptedAt)
        {
            claims.Add(new Claim(
                AuthenticationMethods.CodeAcceptedAtClaimType,
                acceptedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer64));
        }

        if (user.UsbcId is not null)
        {
            claims.Add(new Claim("usbc_id", user.UsbcId));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        return new TokenPair
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = expiresAt
        };
    }
}