using System.Net.Mime;

using FastEndpoints;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.PrintSquadScores;

internal sealed class PrintSquadScoresSummary
    : Summary<PrintSquadScoresEndpoint>
{
    public PrintSquadScoresSummary()
    {
        Summary = "Gets one squad's printable score sheet.";
        Description = "For staff. Returns a PDF of the squad's scores with its squad cut and the tournament's name and logo.";

        ExampleRequest = new PrintSquadScoresRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            SquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y"
        };

        Response<byte[]>(200, "The score sheet, a PDF.", contentType: MediaTypeNames.Application.Pdf);
        Response<ProblemDetails>(400, "An ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not view scores.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament or squad was not found, or the squad has no scores to print.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
