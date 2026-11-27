using FastEndpoints;

using Neba.Api.Contracts.Series.EditPrizeFund;

namespace Neba.Api.Features.Series.EditPrizeFund;

internal sealed class EditPrizeFundSummary : Summary<EditPrizeFundEndpoint>
{
    public EditPrizeFundSummary()
    {
        Summary = "Saves a Series' prize fund.";
        Description = "Replaces the whole prize fund; a position left out is not set. Saved payouts never change; correct those with EditPayouts. Requires the Series.ManagePayouts permission.";

        ExampleRequest = new EditPrizeFundRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIJ",
            PrizeFund = new EditPrizeFundInput
            {
                Version = 3,
                Amounts = [new SeriesPrizeInput { Position = 1, Amount = 500m }],
            },
        };

        Response(204, "The prize fund was saved (or nothing changed).");
        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.ManagePayouts.");
        Response(404, "Series not found.");
        Response(409, "The Version is stale or advancement is running.");
        Response(422, "A row breaks a payout rule.");
    }
}
