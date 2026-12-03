using FastEndpoints;

namespace Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

internal sealed class GetBowlerAddressCountsSummary
    : Summary<GetBowlerAddressCountsEndpoint>
{
    public GetBowlerAddressCountsSummary()
    {
        Summary = "Counts bowlers by address state.";
        Description = "Returns how many living bowlers each address filter holds. Requires the Bowlers.ViewAddresses permission.";

        Response(200, "The counts, zero where a filter holds nobody.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.ViewAddresses permission.");
    }
}
