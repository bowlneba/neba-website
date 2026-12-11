using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.VerifyTwoFactorCode;

namespace Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;

internal sealed class VerifyTwoFactorCodeSummary : Summary<VerifyTwoFactorCodeEndpoint>
{
    public VerifyTwoFactorCodeSummary()
    {
        Summary = "Takes a two-factor code and starts a session that counts as a recent code.";
        Description = "Takes an authenticator app code or a recovery code from a signed-in user and returns a new token pair whose code time is now. A gated action needs a code from the last 15 minutes. Wrong codes count toward the same lockout as wrong passwords. A recovery code works once and emails the account.";

#pragma warning disable S2068, S6418
        ExampleRequest = new VerifyTwoFactorCodeRequest
        {
            Verification = new VerifyTwoFactorCodeInput
            {
                Code = "123456",
                IsRecoveryCode = false
            }
        };
#pragma warning restore S2068, S6418

        Response<VerifyTwoFactorCodeResponse>(200, "The code was accepted. Use the new tokens from now on.",
            contentType: MediaTypeNames.Application.Json,
            example: new VerifyTwoFactorCodeResponse
            {
#pragma warning disable S6418
                AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
                RefreshToken = "abc123...",
#pragma warning restore S6418
                ExpiresAt = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
                UserId = "01JXXXXXXXXXXXXXXXXXXXXXXXXX",
                Email = "director@bowlneba.com"
            });

        Response(400, "Validation failed (missing or over-long code).");
        Response(401, "The caller is not signed in.");
        Response(409, "Two-factor sign-in is off, or too many incorrect attempts; the account is temporarily locked.");
        Response(422, "The code is incorrect or already used.");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(429, "Too many tries from this user.", "application/problem+json");
    }
}
