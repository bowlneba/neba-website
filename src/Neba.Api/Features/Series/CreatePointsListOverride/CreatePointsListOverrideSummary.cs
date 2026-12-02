using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.CreatePointsListOverride;

namespace Neba.Api.Features.Series.CreatePointsListOverride;

internal sealed class CreatePointsListOverrideSummary : Summary<CreatePointsListOverrideEndpoint>
{
    public CreatePointsListOverrideSummary()
    {
        Summary = "Adds a bowler to the Bowler of the Year point list or clears one.";
        Description = "Kind 1 (Add) puts a bowler who can be chosen and is not already in the field on the list, with their points; an added bowler takes a vacancy, and the list may exceed the vacancies. Kind 2 (Clear) removes a bowler the calculation put on the list and bars them from it, so the next bowler in points takes the spot. The list must be Computed. The Series recomputes before the response. Requires the Series.ManageAdvancement permission.";

        ExampleRequest = new CreatePointsListOverrideRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIJ",
            PointsListOverride = new CreatePointsListOverrideInput
            {
                Kind = OverrideKindValues.Add,
                BowlerId = "01JSTX1234567890ABCDEFGHIN",
                Points = 412,
                Reason = "From the printed point list.",
                Version = 3,
            },
        };

        Response<CreatedPointsListOverrideResponse>(201, "The override was saved and the Series recomputed.",
            contentType: MediaTypeNames.Application.Json,
            example: new CreatedPointsListOverrideResponse { OverrideId = "01JSTX1234567890ABCDEFGHIO", Version = 4 });

        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.ManageAdvancement.");
        Response(404, "Series not found.");
        Response(409, "The Version is stale, advancement is running, the point list is not Computed or cannot be recalculated, the bowler is already in the field, the bowler to clear is not on the list, or the bowler already has an override on the list. Also returned when Placement match play cannot be read.");
        Response(422, "The bowler does not exist, or the bowler to add cannot be chosen (Series.Bowler.NotSelectable).");
    }
}