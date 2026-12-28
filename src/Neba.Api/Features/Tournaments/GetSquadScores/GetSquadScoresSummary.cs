using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.GetSquadScores;
using Neba.Api.Contracts.Tournaments.ListSquadScores;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.GetSquadScores;

internal sealed class GetSquadScoresSummary
    : Summary<GetSquadScoresEndpoint>
{
    public GetSquadScoresSummary()
    {
        Summary = "Gets one squad's scores and squad cut.";
        Description = "For staff. Returns the squad's bowlers in standings order with its squad cut, whether or not the "
            + "public may see them. A tournament type that shows no squad scores, or a Cancelled tournament, returns no standings.";

        ExampleRequest = new GetSquadScoresRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            SquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y"
        };

        Response<GetSquadScoresResponse>(200, "The squad's standings, or none when the tournament shows no squad scores.",
            contentType: MediaTypeNames.Application.Json,
            example: new GetSquadScoresResponse
            {
                Standings = new SquadStandingsResponse
                {
                    SquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y",
                    StartsAt = new DateTimeOffset(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5)),
                    GamesPerSquad = 5,
                    Entries = 8,
                    Spots = 1,
                    Advancing = 1,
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
                            HighGames = [1, 2, 3, 4, 5],
                            BigBlockGames = []
                        }
                    ],
                    DidNotFinish = []
                }
            });

        Response<ProblemDetails>(400, "An ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not view scores.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament or squad was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}