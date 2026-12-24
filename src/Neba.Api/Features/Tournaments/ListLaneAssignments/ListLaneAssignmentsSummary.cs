using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.ListLaneAssignments;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed class ListLaneAssignmentsSummary
    : Summary<ListLaneAssignmentsEndpoint>
{
    public ListLaneAssignmentsSummary()
    {
        Summary = "Lists a tournament's lane assignments by squad.";
        Description = "Returns every squad in the order they bowl, each with its bowlers that have a lane, by lane then spot. "
            + "Once the tournament is Completed, Truncated or Cancelled it returns no squads. "
            + "Only the display name, lane and spot return. Whether a bowler has paid never does.";

        ExampleRequest = new ListLaneAssignmentsRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

        Response<LaneAssignmentsResponse>(200, "The squads and their lanes, or no squads when the tournament is over.",
            contentType: MediaTypeNames.Application.Json,
            example: new LaneAssignmentsResponse
            {
                HasEnded = false,
                Squads =
                [
                    new SquadLaneAssignmentsResponse
                    {
                        SquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y",
                        StartsAt = new DateTimeOffset(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5)),
                        Bowlers =
                        [
                            new LaneAssignmentResponse { LaneNumber = 1, SpotLetter = "A", BowlerName = "Jane Smith" },
                            new LaneAssignmentResponse { LaneNumber = 2, SpotLetter = "C", BowlerName = "Sam Jones" }
                        ]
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