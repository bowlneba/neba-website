using FastEndpoints;

namespace Neba.Api.Features.Series.RemovePointsListOverride;

internal sealed class RemovePointsListOverrideSummary : Summary<RemovePointsListOverrideEndpoint>
{
    public RemovePointsListOverrideSummary()
    {
        Summary = "Removes a point list override.";
        Description = "Removes an Add or Clear override from the Bowler of the Year point list and recomputes the Series before the response. Removing an override that is already gone succeeds without checking the Version. Pass the Version from the last GET as the version query value. Requires the Series.ManageAdvancement permission.";

        ExampleRequest = new RemovePointsListOverrideRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIK",
            OverrideId = "01JSTX1234567890ABCDEFGHIO",
            Version = 3,
        };

        Response(204, "The override was removed, or it was already gone.");
        Response(400, "The request is structurally invalid (including a missing version).");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.ManageAdvancement.");
        Response(404, "Series not found.");
        Response(409, "The Version is stale (checked only when the override exists), advancement is running, or the point list is not Computed or cannot be recalculated. Also returned when Placement match play cannot be read.");
    }
}