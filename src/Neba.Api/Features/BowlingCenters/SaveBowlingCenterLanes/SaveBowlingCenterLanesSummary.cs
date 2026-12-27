using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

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
        Response<ProblemDetails>(400, "The request is not well formed.", MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the BowlingCenters.EditLanes permission.", MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "No such center.", MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The center changed since it was opened.", MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "The ranges break a lane rule.", MediaTypeNames.Application.ProblemJson);
    }
}