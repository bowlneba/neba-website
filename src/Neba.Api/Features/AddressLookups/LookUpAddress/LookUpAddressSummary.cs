using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed class LookUpAddressSummary
    : Summary<LookUpAddressEndpoint>
{
    public LookUpAddressSummary()
    {
        Summary = "Looks an address up.";
        Description = "Returns possible map matches. Requires Bowlers.VerifyAddresses or BowlingCenters.VerifyAddress.";

        ExampleRequest = new LookUpAddressRequest
        {
            Street = "100 Example Street",
            City = "Springfield",
            Region = "MA",
            PostalCode = "01103",
            Country = "US"
        };

        Response(200, "The matches, or isAvailable false when the map service cannot answer.",
            contentType: MediaTypeNames.Application.Json,
            example: new LookUpAddressResponse
            {
                IsAvailable = true,
                Matches =
                [
                    new AddressMatchResponse
                    {
                        FormattedAddress = "100 Example Street, Springfield, MA 01103",
                        Street = "100 Example Street",
                        City = "Springfield",
                        Region = "MA",
                        PostalCode = "01103",
                        Country = "US",
                        Latitude = 42.1015,
                        Longitude = -72.5898,
                        Confidence = "High",
                        IsPartial = false,
                        CanBeSelected = true,
                        MatchToken = "example-match-token"
                    }
                ]
            });
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user holds neither address verify permission.");
    }
}