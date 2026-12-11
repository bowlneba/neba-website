using Neba.Api.Contracts.Security.VerifyTwoFactorCode;

namespace Neba.TestFactory.Security;

public static class VerifyTwoFactorCodeResponseFactory
{
    public const string ValidAccessToken = LoginResponseFactory.ValidAccessToken;
    public const string ValidRefreshToken = LoginResponseFactory.ValidRefreshToken;
    public static readonly DateTimeOffset ValidExpiresAt = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public const string ValidUserId = LoginResponseFactory.ValidUserId;
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    public static VerifyTwoFactorCodeResponse Create(
        string? accessToken = null,
        string? refreshToken = null,
        DateTimeOffset? expiresAt = null,
        string? userId = null,
        string? email = null)
        => new()
        {
            AccessToken = accessToken ?? ValidAccessToken,
            RefreshToken = refreshToken ?? ValidRefreshToken,
            ExpiresAt = expiresAt ?? ValidExpiresAt,
            UserId = userId ?? ValidUserId,
            Email = email ?? ValidEmail,
        };
}
