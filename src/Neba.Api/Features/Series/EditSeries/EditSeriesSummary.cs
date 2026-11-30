using FastEndpoints;

namespace Neba.Api.Features.Series.EditSeries;

internal sealed class EditSeriesSummary : Summary<EditSeriesEndpoint>
{
    public EditSeriesSummary()
    {
        Summary = "Saves a Series.";
        Description = "Replaces a Series' name, logo, ordered tournaments, Finale and points tournament in one save. The season cannot change. While the Series is locked only the name, logo, the Finale's date, start time and center, and the points tournament can change. The points tournament changes until the first Survivor tournament (with none, the Placement tournament) is Official; a change recalculates the Bowler of the Year point list before the response, and needs ConfirmResetPointsList when the list is Official. Requires the Series.EditSeries permission.";

        Response(204, "The Series was saved.");
        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.EditSeries, or is denied Series.EditSeriesLogo and changed the logo.");
        Response(404, "Series not found.");
        Response(409, "The Series is locked, a tournament is already in another Series, advancement is running, the points tournament can no longer change, or the change needs ConfirmResetPointsList. Also returned when Placement match play cannot be read.");
        Response(422, "A tournament, the Finale or the points tournament breaks a Series rule. Each error names the tournament or field.");
    }
}