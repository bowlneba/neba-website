using FastEndpoints;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressSummary
    : Summary<ResendBowlerAddressEndpoint>
{
    public ResendBowlerAddressSummary()
    {
        Summary = "Sends a bowler's address to the management software again.";
        Description = "Queues a failed or stale send again. Requires the Bowlers.VerifyAddresses permission.";

        ExampleRequest = new ResendBowlerAddressRequest { BowlerId = "01000000000000000000000001" };

        Response(202, "Send queued.");
        Response(400, "The bowler ID is not a ULID.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.VerifyAddresses permission.");
        Response(404, "No such bowler.");
        Response(409, "The address cannot be sent again now, or the bowler just changed.");
    }
}