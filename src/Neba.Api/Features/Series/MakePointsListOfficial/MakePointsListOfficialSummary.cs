using FastEndpoints;

using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.MakePointsListOfficial;

namespace Neba.Api.Features.Series.MakePointsListOfficial;

internal sealed class MakePointsListOfficialSummary : Summary<MakePointsListOfficialEndpoint>
{
    public MakePointsListOfficialSummary()
    {
        Summary = "Marks the Bowler of the Year point list Official.";
        Description = "Settles a Computed point list so the public page shows it, and lets the Survivor and Placement tournaments become Official. The list must not be stale and every Qualifying tournament must be Official. Marking an Official list again does nothing. Requires the Series.MakeStageOfficial permission.";

        ExampleRequest = new MakePointsListOfficialRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIJ",
            Official = new PointsListVersionInput { Version = 3 },
        };

        Response(204, "The point list is Official.");
        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.MakeStageOfficial.");
        Response(404, "Series not found.");
        Response(409, "The Version is stale, advancement is running, or the point list is not ready (not computed, stale, or a Qualifying tournament is not Official).");
    }
}