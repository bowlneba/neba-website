using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.GiveFine;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.GiveFine;

internal sealed class GiveFineSummary
    : Summary<GiveFineEndpoint>
{
    public GiveFineSummary()
    {
        Summary = "Gives a bowler a fine.";
        Description = "The tournament must have started and not be cancelled. Requires the Fines.Give permission.";

        ExampleRequest = new GiveFineRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", BowlerId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", Fine = new BowlerFineInput { FineTemplateId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", Amount = 10m, Note = "No name tag." } };

        Response<GivenFineResponse>(201, "The fine was given.",
            contentType: MediaTypeNames.Application.Json,
            example: new GivenFineResponse { Id = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" });
        Response<ProblemDetails>(400, "A value is missing or malformed.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.Give permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The fine is retired, or the tournament is cancelled or has not started.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "The bowler, squad, amount or fine cannot be used.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
