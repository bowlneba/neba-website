using FastEndpoints;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed class LookUpAddressSummary
    : Summary<LookUpAddressEndpoint>
{
    public LookUpAddressSummary()
    {
        Summary = "Looks an address up.";
        Description = "Returns possible map matches. Requires Bowlers.VerifyAddresses or BowlingCenters.VerifyAddress.";

        Response(200, "The matches, or isAvailable false when the map service cannot answer.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user holds neither address verify permission.");
    }
}
