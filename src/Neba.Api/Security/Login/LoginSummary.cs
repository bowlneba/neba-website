using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.Login;

namespace Neba.Api.Security.Login;

internal sealed class LoginSummary : Summary<LoginEndpoint>
{
    public LoginSummary()
    {
        Summary = "Authenticates a user and returns tokens.";
        Description = "Validates email and password. Returns a signed JWT access token (15 min) and an opaque refresh token (7 days). For a user with two-factor sign-in it returns the user ID and a challenge instead, to send to POST /security/login/two-factor within five minutes. Always returns 401 for wrong password, unknown email and a locked account to avoid user enumeration.";

#pragma warning disable S1075
        Response(200, "Signed in, or a two-factor challenge (userId and twoFactorChallenge only).",
            contentType: MediaTypeNames.Application.Json,
            example: new LoginResponse
            {
#pragma warning disable S6418
                AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
#pragma warning restore S6418
                RefreshToken = "abc123...",
                ExpiresAt = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
                UserId = "01JXXXXXXXXXXXXXXXXXXXXXXXXX",
                Email = "admin@bowlneba.com",
            });
#pragma warning restore S1075

        Response(400, "Validation failed (missing email, missing password, or invalid email format).");
        Response(401, "Invalid email or password.");
    }
}