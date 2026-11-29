using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Series.GetSeriesAdvancers;

namespace Neba.Api.Features.Series.GetSeriesAdvancers;

internal sealed class GetSeriesAdvancersSummary : Summary<GetSeriesAdvancersEndpoint>
{
    public GetSeriesAdvancersSummary()
    {
        Summary = "Gets the bowlers who advanced out of each tournament of a Series.";
        Description = "Public. Returns names, saved payout amounts and the Series Champion, and the prize fund not yet paid, with no status, override or version data. A Qualifying or Survivor tournament appears once it is Official, and so does the Bowler of the Year point list, as its own object. A Placement tournament appears once Official and lists every position, marking the finalists when the Series has a Finale. Until the Finale is Official, finalists come first by name with no position, tournament place or amount, and there is no Champion; once it is, positions follow the finishing order. The prize fund lists every saved amount until the Placement tournament is Official, then the Finale positions only, and nothing once the Finale is Official (or the Placement tournament, when the Series has no Finale).";

        ExampleRequest = new GetSeriesAdvancersRequest { SeriesId = "01JSTX1234567890ABCDEFGHIK" };

        Response(200, "The settled tournaments and who advanced out of them. A tournament shows once it is Official.",
            contentType: MediaTypeNames.Application.Json,
            example: new SeriesAdvancersResponse
            {
                Stages =
                [
                    new StageAdvancersResponse
                    {
                        StageId = "01JSTX1234567890ABCDEFGHIL",
                        Order = 1,
                        Kind = "Qualifying",
                        Advancers =
                        [
                            new AdvancerResponse
                            {
                                BowlerId = "01JSTX1234567890ABCDEFGHIN",
                                BowlerName = "Dave Smith",
                                Place = 1,
                                Advanced = true,
                            },
                        ],
                    },
                ],
                PointsList = new SeriesPointsListResponse
                {
                    AsOf = new DateOnly(2025, 6, 28),
                    Bowlers = [new PointsListBowlerResponse { BowlerId = "01JSTX1234567890ABCDEFGHIP", BowlerName = "Pat Jones", Points = 412 }],
                },
                PrizeFund =
                [
                    new SeriesPrizeResponse { Position = 1, Amount = 1000m },
                    new SeriesPrizeResponse { Position = 2, Amount = 500m },
                ],
            });

        Response(400, "The request is structurally invalid.");
        Response(404, "Series not found.");
    }
}