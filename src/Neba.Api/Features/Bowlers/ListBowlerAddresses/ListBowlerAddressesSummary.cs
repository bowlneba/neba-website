using FastEndpoints;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesSummary
    : Summary<ListBowlerAddressesEndpoint>
{
    public ListBowlerAddressesSummary()
    {
        Summary = "Lists bowlers by address state.";
        Description = "Returns one page of living bowlers, filtered by address state and searched by name. Requires the Bowlers.ViewAddresses permission.";

        Response(200, "The page of bowlers.");
        Response(400, "The filter, search, page or page size is invalid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.ViewAddresses permission.");
    }
}
