using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Series.GetPrizeFund;

namespace Neba.Api.Features.Series.GetPrizeFund;

internal sealed class GetPrizeFundSummary : Summary<GetPrizeFundEndpoint>
{
    public GetPrizeFundSummary()
    {
        Summary = "Gets a Series' prize fund and saved payouts.";
        Description = "Lists each Series Position that has a prize amount or a saved payout, with the Version to send on writes and the number of positions to offer. Requires the Series.ManagePayouts permission.";

        ExampleRequest = new GetPrizeFundRequest { SeriesId = "01JSTX1234567890ABCDEFGHIK" };

        Response(200, "The prize fund.",
            contentType: MediaTypeNames.Application.Json,
            example: new PrizeFundResponse
            {
                Version = 3,
                ExpectedPositionCount = 20,
                FinalistCount = 4,
                Positions =
                [
                    new PrizeFundRowResponse
                    {
                        Position = 5,
                        Amount = 200m,
                        Payout = new SavedPayoutResponse
                        {
                            BowlerId = "01JSTX1234567890ABCDEFGHIK",
                            BowlerName = "Dave Smith",
                            Amount = 175m,
                        },
                    },
                ],
            });

        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.ManagePayouts.");
        Response(404, "Series not found.");
    }
}