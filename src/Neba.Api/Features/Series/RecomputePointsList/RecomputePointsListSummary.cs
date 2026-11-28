using FastEndpoints;
using Neba.Api.Contracts.Series.RecomputePointsList;
using Neba.Api.Contracts.Series.RecomputeSeriesAdvancement;

namespace Neba.Api.Features.Series.RecomputePointsList;

internal sealed class RecomputePointsListSummary : Summary<RecomputePointsListEndpoint>
{
    public RecomputePointsListSummary()
    {
        Summary = "Recomputes advancement from the Bowler of the Year point list.";
        Description = "Recomputes the point list and every later tournament from stored results and overrides, before the response. A recompute that reaches an Official point list or tournament needs ConfirmResetOfficial; it resets them to Computed and clears Stale. A confirmed reset of the Official Placement tournament also clears its saved payouts, finalist replacements and Finale order. Requires the Series.EditSeries permission.";

        ExampleRequest = new RecomputePointsListRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIJ",
            Recomputation = new RecomputeSeriesAdvancementInput { Version = 3, ConfirmResetOfficial = false },
        };

        Response(204, "The Series was recomputed (or nothing changed).");
        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.EditSeries.");
        Response(404, "Series not found.");
        Response(409, "The Version is stale, advancement is running, or an Official point list or tournament needs confirmation.");
        Response(422, "The Series has no Qualifying tournament, so it has no point list.");
    }
}
