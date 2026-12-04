using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

using Neba.Website.Server.Services;

namespace Neba.Website.Server.Account.Session;

internal static class SessionTokenReader
{
    /// <summary>
    /// The signed-in person's newest access token, or null. Once filled, the circuit's cache holds it; inside a circuit
    /// the <see cref="HttpContext"/> cookie is the one from when the connection opened.
    /// </summary>
    public static async Task<string?> ReadCurrentAccessTokenAsync(SessionTokenCache cache, HttpContext? httpContext)
    {
        if (cache.IsSeeded)
            return cache.AccessToken;

        return httpContext is not null
            ? await httpContext.GetTokenAsync(CookieAuthenticationDefaults.AuthenticationScheme, SecurityClaimsBuilder.AccessTokenName)
            : null;
    }

    /// <summary>
    /// Reads the tokens from the auth cookie on <paramref name="httpContext"/>, or null when the
    /// request isn't signed in.
    /// </summary>
    public static async Task<SessionTokens?> ReadAsync(HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return null;

        var accessToken = await httpContext.GetTokenAsync(CookieAuthenticationDefaults.AuthenticationScheme, SecurityClaimsBuilder.AccessTokenName);
        var refreshToken = await httpContext.GetTokenAsync(CookieAuthenticationDefaults.AuthenticationScheme, SecurityClaimsBuilder.RefreshTokenName);

        if (accessToken is null || refreshToken is null)
            return null;

        var email = httpContext.User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        return new SessionTokens(userId, email, accessToken, refreshToken);
    }
}