using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Tournaments.ListSquads;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.ListSquads;

internal sealed class ListSquadsSummary
    : Summary<ListSquadsEndpoint>
{
    public ListSquadsSummary()
    {
        Summary = "Lists a tournament's squads.";
        Description = "Returns every squad's ID and start time in the order they bowl, whatever the tournament's status.";

        ExampleRequest = new ListSquadsRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

        Response<CollectionResponse<SquadResponse>>(200, "The squads in the order they bowl.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<SquadResponse>
            {
                Items =
                [
                    new SquadResponse
                    {
                        SquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y",
                        StartsAt = new DateTimeOffset(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5))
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
