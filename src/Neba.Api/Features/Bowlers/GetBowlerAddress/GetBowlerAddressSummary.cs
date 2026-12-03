using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Bowlers.GetBowlerAddress;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressSummary
    : Summary<GetBowlerAddressEndpoint>
{
    public GetBowlerAddressSummary()
    {
        Summary = "Gets a bowler's address.";
        Description = "Returns one living bowler's address and send state. Requires the Bowlers.ViewAddresses permission.";

        ExampleRequest = new GetBowlerAddressRequest { BowlerId = "01000000000000000000000001" };

        Response(200, "The address.",
            contentType: MediaTypeNames.Application.Json,
            example: new BowlerAddressResponse
            {
                BowlerId = "01000000000000000000000001",
                BowlerName = "Sample, Pat",
                UsbcId = "1234-56789",
                Street = "100 Example Street",
                City = "Springfield",
                Region = "MA",
                Country = "US",
                PostalCode = "01103",
                CannotBeVerified = false,
                IsNotSent = false,
                CanRetrySend = false,
                IsInSoftware = true,
                Version = 1
            });
        Response(400, "The bowler ID is not a ULID.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.ViewAddresses permission.");
        Response(404, "No such bowler.");
    }
}