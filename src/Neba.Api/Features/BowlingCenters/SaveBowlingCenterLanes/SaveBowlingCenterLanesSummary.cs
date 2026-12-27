using FastEndpoints;

using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterLanes;

internal sealed class SaveBowlingCenterLanesSummary
    : Summary<SaveBowlingCenterLanesEndpoint>
{
    public SaveBowlingCenterLanesSummary()
    {
        Summary = "Saves a bowling center's lanes.";
        Description = "Replaces every lane range of the center. Requires the BowlingCenters.EditLanes permission.";

        ExampleRequest = new SaveBowlingCenterLanesRequest
        {
            CertificationNumber = "12345",
            Lanes = new SaveBowlingCenterLanesInput
            {
                Version = 1,
                Ranges =
                [
                    new LaneRangeInput { StartLane = 1, EndLane = 22, PinFallType = "FF" },
                    new LaneRangeInput { StartLane = 27, EndLane = 60, PinFallType = "FF" }
                ]
            }
        };

        Response(204, "Lanes saved.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the BowlingCenters.EditLanes permission.");
        Response(404, "No such center.");
        Response(409, "The center changed since it was opened.");
        Response(422, "The ranges break a lane rule.");
    }
}
