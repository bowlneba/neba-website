using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.ListSquadScores;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.ListSquadScores;

internal sealed class ListSquadScoresSummary
    : Summary<ListSquadScoresEndpoint>
{
    public ListSquadScoresSummary()
    {
        Summary = "Lists a tournament's squad scores and squad cuts.";
        Description = "Returns every squad in the order they bowl, each with its bowlers in standings order and its squad cut. "
            + "A tournament type that shows no squad scores, or a Cancelled tournament, returns no squads. "
            + "Only names, side cuts and scores return, never age or birth date. A paid bowler with no scores counts as an entry but is not listed.";

        ExampleRequest = new ListSquadScoresRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

        Response<SquadScoresResponse>(200, "The squads and their scores, or no squads when the tournament shows none.",
            contentType: MediaTypeNames.Application.Json,
            example: new SquadScoresResponse
            {
                Squads =
                [
                    new SquadStandingsResponse
                    {
                        SquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y",
                        StartsAt = new DateTimeOffset(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5)),
                        GamesPerSquad = 5,
                        Entries = 8,
                        Spots = 1,
                        Advancing = 2,
                        CutScore = 1100,
                        IsPartlyImported = false,
                        RowsAboveCut = 1,
                        Finished =
                        [
                            new SquadScoreRowResponse
                            {
                                BowlerName = "Jane Smith",
                                SideCutAbbreviation = "W",
                                SideCutName = "Women",
                                SideCutColor = "#FFC0CB",
                                Games = [220, 230, 210, 225, 215],
                                Total = 1100,
                                Advances = true,
                                AdvancedInSquadId = null,
                                OverUnder = 100,
                                HighGames = [1, 3],
                                BigBlockGames = []
                            },
                            new SquadScoreRowResponse
                            {
                                BowlerName = "Sam Jones",
                                SideCutAbbreviation = null,
                                SideCutName = null,
                                SideCutColor = null,
                                Games = [200, 250, 190, 240, 220],
                                Total = 1100,
                                Advances = true,
                                AdvancedInSquadId = null,
                                OverUnder = 100,
                                HighGames = [2, 4, 5],
                                BigBlockGames = []
                            }
                        ],
                        DidNotFinish = []
                    }
                ]
            });

        Response<ProblemDetails>(400, "The tournament ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(429, "Too many requests from this address.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}