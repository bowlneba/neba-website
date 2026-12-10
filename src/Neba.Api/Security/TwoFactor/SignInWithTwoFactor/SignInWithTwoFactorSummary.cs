using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.SignInWithTwoFactor;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed class SignInWithTwoFactorSummary : Summary<SignInWithTwoFactorEndpoint>
{
    public SignInWithTwoFactorSummary()
    {
        Summary = "Completes a two-factor sign-in.";
        Description = "Takes the challenge from the login step and an authenticator app code or a recovery code. Wrong codes count toward the same lockout as wrong passwords. A recovery code works once and emails the account.";

#pragma warning disable S2068, S6418
        ExampleRequest = new SignInWithTwoFactorRequest
        {
            SignIn = new SignInWithTwoFactorInput
            {
                UserId = "01JXXXXXXXXXXXXXXXXXXXXXXX",
                Challenge = "CfDJ8...",
                Code = "123456",
                IsRecoveryCode = false
            }
        };
#pragma warning restore S2068, S6418

        Response(200, "Signed in.",
            contentType: MediaTypeNames.Application.Json,
            example: new SignInWithTwoFactorResponse
            {
#pragma warning disable S6418
                AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
                RefreshToken = "abc123...",
#pragma warning restore S6418
                ExpiresAt = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
                UserId = "01JXXXXXXXXXXXXXXXXXXXXXXXXX",
                Email = "director@bowlneba.com"
            });

        Response(400, "Validation failed (missing or over-long field, or malformed user ID).");
        Response(401, "The challenge is invalid, expired or already used. Start again with email and password.");
        Response(409, "Too many incorrect attempts; the account is temporarily locked.");
        Response(422, "The code is incorrect or already used.");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(429, "Too many requests from this address.", "application/problem+json");
    }
}