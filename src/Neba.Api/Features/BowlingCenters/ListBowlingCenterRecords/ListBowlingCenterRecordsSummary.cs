using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Contracts;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsSummary
    : Summary<ListBowlingCenterRecordsEndpoint>
{
    public ListBowlingCenterRecordsSummary()
    {
        Summary = "Lists every bowling center for staff.";
        Description = "Returns one page of bowling centers, closed ones included, searched by name. Requires the BowlingCenters.ViewCenters permission.";

        ExampleRequest = new ListBowlingCenterRecordsRequest { Search = "example", Page = 1, PageSize = 25 };

        Response(200, "The page of centers.",
            contentType: MediaTypeNames.Application.Json,
            example: new PaginationResponse<BowlingCenterRecordSummaryResponse>
            {
                Items =
                [
                    new BowlingCenterRecordSummaryResponse
                    {
                        CertificationNumber = "12345",
                        Name = "Example Lanes",
                        City = "Springfield",
                        Region = "MA",
                        Status = "Open"
                    }
                ],
                TotalItems = 1,
                PageNumber = 1,
                PageSize = 25
            });
        Response(400, "The search, page or page size is invalid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the BowlingCenters.ViewCenters permission.");
    }
}