using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.TurnOffTwoFactor;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed class TurnOffTwoFactorSummary : Summary<TurnOffTwoFactorEndpoint>
{
    public TurnOffTwoFactorSummary()
    {
        Summary = "Turns two-factor sign-in off.";
        Description = "Checks the password and a code or recovery code, deletes the authenticator key and recovery codes, ends other sessions and returns a new token pair. Emails the account.";

#pragma warning disable S2068, S6418
        ExampleRequest = new TurnOffTwoFactorRequest
        {
            Proof = new TurnOffTwoFactorInput { Password = "correct-horse-1", Code = "123456", IsRecoveryCode = false }
        };
#pragma warning restore S2068, S6418

        Response(200, "Turned off. Replace the stored tokens.",
            contentType: MediaTypeNames.Application.Json,
            example: new TurnOffTwoFactorResponse
            {
#pragma warning disable S6418
                AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
                RefreshToken = "abc123...",
#pragma warning restore S6418
                ExpiresAt = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
                UserId = "01JXXXXXXXXXXXXXXXXXXXXXXXXX",
                Email = "director@bowlneba.com"
            });

        Response(204, "Two-factor sign-in was already off. Nothing changed.");
        Response(400, "Validation failed (missing or over-long field).");
        Response(401, "No valid bearer token provided.");
        Response(409, "The account is temporarily locked.");
        Response(422, "The password or the code is incorrect.");
    }
}