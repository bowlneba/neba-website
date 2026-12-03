using FastEndpoints;

using Neba.Api.Contracts.Series.ReplaceFinalist;

namespace Neba.Api.Features.Series.ReplaceFinalist;

internal sealed class ReplaceFinalistSummary : Summary<ReplaceFinalistEndpoint>
{
    public ReplaceFinalistSummary()
    {
        Summary = "Replaces a finalist.";
        Description = "Swaps a finalist with a bowler below the cut: the two trade Series Position and finalist status, a saved payout moves with its position, and an entered Finale order clears. Needs a Finale, an Official Placement tournament and a Finale not yet Official. Swapping the same two back undoes it, unless the replaced bowler cannot be chosen. Requires the Series.ManageFinale permission.";

        ExampleRequest = new ReplaceFinalistRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIJ",
            Replacement = new ReplaceFinalistInput
            {
                Version = 3,
                OutgoingBowlerId = "01JSTX1234567890ABCDEFGHIK",
                IncomingBowlerId = "01JSTX1234567890ABCDEFGHIL",
            },
        };

        Response(204, "Saved (or nothing changed).");
        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.ManageFinale.");
        Response(404, "Series not found.");
        Response(409, "The Series has no Finale, the Version is stale, advancement is running, the Placement tournament is not Official, the Finale is Official, or the two bowlers are not a finalist and a non-finalist.");
        Response(422, "A bowler has no Series Position, or the incoming bowler cannot be chosen (Series.Bowler.NotSelectable).");
    }
}