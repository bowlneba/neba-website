using FastEndpoints;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordSummary
    : Summary<GetBowlingCenterRecordEndpoint>
{
    public GetBowlingCenterRecordSummary()
    {
        Summary = "Gets one bowling center for staff.";
        Description = "Returns a bowling center, open or not. Requires the BowlingCenters.ViewCenters permission.";

        Response(200, "The center.");
        Response(400, "The certification number is missing or too long.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the BowlingCenters.ViewCenters permission.");
        Response(404, "No such center.");
    }
}
