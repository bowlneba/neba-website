using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesSummary
    : Summary<ListBowlerAddressesEndpoint>
{
    public ListBowlerAddressesSummary()
    {
        Summary = "Lists bowlers by address state.";
        Description = "Returns one page of living bowlers, filtered by address state and searched by name. Requires the Bowlers.ViewAddresses permission.";

        ExampleRequest = new ListBowlerAddressesRequest { Filter = BowlerAddressFilterValues.Unverified, Search = "sample", Page = 1, PageSize = 25 };

        Response(200, "The page of bowlers.",
            contentType: MediaTypeNames.Application.Json,
            example: new PaginationResponse<BowlerAddressListItemResponse>
            {
                Items =
                [
                    new BowlerAddressListItemResponse
                    {
                        BowlerId = "01000000000000000000000001",
                        BowlerName = "Sample, Pat",
                        UsbcId = "1234-56789",
                        City = "Springfield",
                        Region = "MA",
                        IsNotSent = false
                    }
                ],
                TotalItems = 1,
                PageNumber = 1,
                PageSize = 25
            });
        Response(400, "The filter, search, page or page size is invalid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.ViewAddresses permission.");
    }
}