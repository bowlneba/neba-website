using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.StartTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed class StartTwoFactorSetupSummary : Summary<StartTwoFactorSetupEndpoint>
{
    public StartTwoFactorSetupSummary()
    {
        Summary = "Starts turning two-factor sign-in on.";
        Description = "Checks the password and creates a new pending authenticator key, replacing any earlier pending one. Two-factor sign-in stays off until a code from the key is confirmed.";

#pragma warning disable S2068, S6418
        ExampleRequest = new StartTwoFactorSetupRequest
        {
            Setup = new StartTwoFactorSetupInput { Password = "correct-horse-1" }
        };
#pragma warning restore S2068, S6418

        Response(200, "The pending key.",
            contentType: MediaTypeNames.Application.Json,
            example: new StartTwoFactorSetupResponse
            {
#pragma warning disable S6418
                SharedKey = "JBSWY3DPEHPK3PXP",
#pragma warning restore S6418
#pragma warning disable S1075
                AuthenticatorUri = new Uri("otpauth://totp/BowlNEBA:director%40bowlneba.com?secret=JBSWY3DPEHPK3PXP&issuer=BowlNEBA&digits=6")
#pragma warning restore S1075
            });

        Response(400, "Validation failed (missing or over-long password).");
        Response(401, "No valid bearer token provided.");
        Response(409, "Two-factor sign-in is already on, or the account is temporarily locked.");
        Response(422, "The password is incorrect.");
    }
}