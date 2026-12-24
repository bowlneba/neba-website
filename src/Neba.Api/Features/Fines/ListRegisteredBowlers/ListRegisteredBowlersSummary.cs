using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines.ListRegisteredBowlers;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.ListRegisteredBowlers;

internal sealed class ListRegisteredBowlersSummary
    : Summary<ListRegisteredBowlersEndpoint>
{
    public ListRegisteredBowlersSummary()
    {
        Summary = "Lists the bowlers registered at a tournament.";
        Description = "One row for each living bowler, reserved or paid. Requires the Fines.Give permission.";

        ExampleRequest = new ListRegisteredBowlersRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

        Response<CollectionResponse<RegisteredBowlerResponse>>(200, "Lists the bowlers registered at a tournament.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<RegisteredBowlerResponse>
            {
                Items =
                [
                    new RegisteredBowlerResponse { BowlerId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", BowlerName = "Doe, Jane", UsbcId = "1234-5678" }
                ]
            });
        Response<ProblemDetails>(400, "The tournament ID is not a 26-character ULID.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.Give permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
