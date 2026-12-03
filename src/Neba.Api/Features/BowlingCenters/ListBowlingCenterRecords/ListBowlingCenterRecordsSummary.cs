using FastEndpoints;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsSummary
    : Summary<ListBowlingCenterRecordsEndpoint>
{
    public ListBowlingCenterRecordsSummary()
    {
        Summary = "Lists every bowling center for staff.";
        Description = "Returns one page of bowling centers, closed ones included, searched by name. Requires the BowlingCenters.ViewCenters permission.";

        Response(200, "The page of centers.");
        Response(400, "The search, page or page size is invalid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the BowlingCenters.ViewCenters permission.");
    }
}
