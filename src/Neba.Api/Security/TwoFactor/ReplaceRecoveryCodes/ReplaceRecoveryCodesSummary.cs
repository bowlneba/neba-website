using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed class ReplaceRecoveryCodesSummary : Summary<ReplaceRecoveryCodesEndpoint>
{
    public ReplaceRecoveryCodesSummary()
    {
        Summary = "Replaces the recovery codes.";
        Description = "Checks the password and a code or recovery code, replaces every recovery code, ends other sessions and returns a new token pair that keeps the session sign-in methods. Emails the account.";

#pragma warning disable S2068, S6418
        ExampleRequest = new ReplaceRecoveryCodesRequest
        {
            Proof = new ReplaceRecoveryCodesInput { Password = "correct-horse-1", Code = "123456", IsRecoveryCode = false }
        };
#pragma warning restore S2068, S6418

        Response(200, "New codes. Replace the stored tokens.",
            contentType: MediaTypeNames.Application.Json,
            example: new ReplaceRecoveryCodesResponse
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

        Response(400, "Validation failed (missing or over-long field).");
        Response(401, "No valid bearer token provided.");
        Response(409, "Two-factor sign-in is not on, or the account is temporarily locked.");
        Response(422, "The password or the code is incorrect.");
    }
}