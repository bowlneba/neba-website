using FastEndpoints;

using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

internal sealed class SaveBowlingCenterAddressSummary
    : Summary<SaveBowlingCenterAddressEndpoint>
{
    public SaveBowlingCenterAddressSummary()
    {
        Summary = "Saves a bowling center's address.";
        Description = "Saves a picked map match as the center's address. Requires the BowlingCenters.VerifyAddress permission.";

        ExampleRequest = new SaveBowlingCenterAddressRequest
        {
            CertificationNumber = "12345",
            Address = new SaveBowlingCenterAddressInput { Version = 1, MatchToken = "example-match-token" }
        };

        Response(204, "Address saved.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the BowlingCenters.VerifyAddress permission.");
        Response(404, "No such center.");
        Response(409, "The center changed since it was opened.");
        Response(422, "The match is no longer valid, or it is outside the United States.");
    }
}