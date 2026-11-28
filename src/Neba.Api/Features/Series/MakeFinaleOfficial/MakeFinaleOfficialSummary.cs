using FastEndpoints;

using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.MakeFinaleOfficial;

namespace Neba.Api.Features.Series.MakeFinaleOfficial;

internal sealed class MakeFinaleOfficialSummary : Summary<MakeFinaleOfficialEndpoint>
{
    public MakeFinaleOfficialSummary()
    {
        Summary = "Marks the Finale Official.";
        Description = "Saves a payout for each finalist position from the prize fund and makes the finishing order public. Refused while the Placement tournament is stale, before an order is entered, or when a position it pays has no prize amount. Amounts may override the prize fund, which also requires the Series.ManagePayouts permission. Marking an Official Finale again does nothing, and is refused when the amounts differ from what was paid. Requires the Series.MakeStageOfficial permission.";

        ExampleRequest = new MakeFinaleOfficialRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIJ",
            Official = new MakeFinaleOfficialInput
            {
                Version = 3,
                Amounts = [new SeriesPayoutAmountInput { Position = 1, Amount = 1000m }],
            },
        };

        Response(204, "Saved (or nothing changed).");
        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.MakeStageOfficial, or sent amounts without Series.ManagePayouts.");
        Response(404, "Series not found.");
        Response(409, "The Version is stale, advancement is running, the Placement tournament is not Official or is stale, no order is entered, a position has no prize amount (listed as Series.PrizeFund[n]), or the Finale was already marked with different amounts.");
        Response(422, "The Series has no Finale, or an amount breaks a payout rule or names a position this mark does not pay.");
    }
}
