using FastEndpoints;

using Neba.Api.Contracts.Series.SetFinaleOrder;

namespace Neba.Api.Features.Series.SetFinaleOrder;

internal sealed class SetFinaleOrderSummary : Summary<SetFinaleOrderEndpoint>
{
    public SetFinaleOrderSummary()
    {
        Summary = "Saves the Finale finishing order.";
        Description = "Records the finishing order of exactly the current finalists, first place first. It is not public until the Finale is marked Official. Changing the order of an Official Finale needs ConfirmChangeOfficial; it clears the finalist payouts and returns the Finale to not Official. Requires the Series.ManageFinale permission.";

        ExampleRequest = new SetFinaleOrderRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIJ",
            FinishingOrder = new SetFinaleOrderInput
            {
                Version = 3,
                BowlerIds = ["01JSTX1234567890ABCDEFGHIK", "01JSTX1234567890ABCDEFGHIL"],
                ConfirmChangeOfficial = false,
            },
        };

        Response(204, "Saved (or nothing changed).");
        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.ManageFinale.");
        Response(404, "Series not found.");
        Response(409, "The Version is stale, advancement is running, the Placement tournament is not Official, the list is not the current finalists, or changing an Official order needs confirmation.");
        Response(422, "The Series has no Finale, or a bowler has no Series Position.");
    }
}
