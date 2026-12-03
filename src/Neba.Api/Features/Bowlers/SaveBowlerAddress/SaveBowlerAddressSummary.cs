using FastEndpoints;

using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

internal sealed class SaveBowlerAddressSummary
    : Summary<SaveBowlerAddressEndpoint>
{
    public SaveBowlerAddressSummary()
    {
        Summary = "Saves a bowler's address.";
        Description = "Saves a picked map match (verified) or the address as typed (unverified). A verified US address is queued for the management software. Requires the Bowlers.VerifyAddresses permission.";

        ExampleRequest = new SaveBowlerAddressRequest
        {
            BowlerId = "01000000000000000000000001",
            Address = new SaveBowlerAddressInput { Version = 1, MatchToken = "example-match-token" }
        };

        Response(204, "Address saved.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.VerifyAddresses permission.");
        Response(404, "No such bowler.");
        Response(409, "The bowler changed since it was opened.");
        Response(422, "The match is no longer valid, or the address failed a domain rule.");
    }
}