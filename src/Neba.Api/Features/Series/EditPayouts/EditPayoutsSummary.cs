using FastEndpoints;

using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.EditPayouts;

namespace Neba.Api.Features.Series.EditPayouts;

internal sealed class EditPayoutsSummary : Summary<EditPayoutsEndpoint>
{
    public EditPayoutsSummary()
    {
        Summary = "Corrects saved payouts.";
        Description = "Changes the amounts of saved payouts, for example to split a tie. A position left out keeps its amount; no position, payee, Official mark or prize amount changes. Requires the Series.ManagePayouts permission.";

        ExampleRequest = new EditPayoutsRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIJ",
            Payouts = new EditPayoutsInput
            {
                Version = 3,
                Amounts = [new SeriesPayoutAmountInput { Position = 7, Amount = 175m }],
            },
        };

        Response(204, "The payouts were corrected (or nothing changed).");
        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.ManagePayouts.");
        Response(404, "Series not found.");
        Response(409, "The Version is stale, advancement is running, or a position has no saved payout (listed as Series.PrizeFund[n]).");
        Response(422, "A row breaks a payout rule.");
    }
}
