using FastEndpoints;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressSummary
    : Summary<GetBowlerAddressEndpoint>
{
    public GetBowlerAddressSummary()
    {
        Summary = "Gets a bowler's address.";
        Description = "Returns one living bowler's address and send state. Requires the Bowlers.ViewAddresses permission.";

        Response(200, "The address.");
        Response(400, "The bowler ID is not a ULID.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.ViewAddresses permission.");
        Response(404, "No such bowler.");
    }
}
