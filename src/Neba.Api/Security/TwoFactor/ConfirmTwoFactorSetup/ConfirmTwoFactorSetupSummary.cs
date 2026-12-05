using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed class ConfirmTwoFactorSetupSummary : Summary<ConfirmTwoFactorSetupEndpoint>
{
    public ConfirmTwoFactorSetupSummary()
    {
        Summary = "Turns two-factor sign-in on.";
        Description = "Checks a code from the pending key, turns two-factor sign-in on, ends other sessions and returns recovery codes once with a new token pair. The new pair is not a two-factor session: sign in again for that. Emails the account.";

#pragma warning disable S2068, S6418
        ExampleRequest = new ConfirmTwoFactorSetupRequest
        {
            Confirmation = new ConfirmTwoFactorSetupInput { Code = "123456" }
        };
#pragma warning restore S2068, S6418

        Response(200, "Two-factor sign-in is on. Replace the stored tokens.",
            contentType: MediaTypeNames.Application.Json,
            example: new ConfirmTwoFactorSetupResponse
            {
                RecoveryCodes = ["ABCDE-FGHIJ", "KLMNP-QRSTV"],
#pragma warning disable S6418
                AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
                RefreshToken = "abc123...",
#pragma warning restore S6418
                ExpiresAt = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
                UserId = "01JXXXXXXXXXXXXXXXXXXXXXXXXX",
                Email = "director@bowlneba.com"
            });

        Response(400, "Validation failed (missing or over-long code).");
        Response(401, "No valid bearer token provided.");
        Response(409, "Already on, no pending key, or the account is temporarily locked.");
        Response(422, "The code is incorrect or already used.");
    }
}