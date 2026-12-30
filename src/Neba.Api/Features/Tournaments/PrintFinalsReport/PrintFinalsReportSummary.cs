using System.Net.Mime;

using FastEndpoints;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.PrintFinalsReport;

internal sealed class PrintFinalsReportSummary
    : Summary<PrintFinalsReportEndpoint>
{
    public PrintFinalsReportSummary()
    {
        Summary = "Gets one of a tournament's finals reports.";
        Description = "For staff. Returns a PDF of the cut sheet, the match play bracket or one round of finals recap "
            + "sheets, made from the data as it is now.";

        ExampleRequest = new PrintFinalsReportRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            Report = "finals-recap-sheet",
            Round = 32,
            IncludeUndetermined = false
        };

        Response<byte[]>(200, "The report, a PDF.", contentType: MediaTypeNames.Application.Pdf);
        Response<ProblemDetails>(400, "The ID is not a 26-character ULID, or the round is not from 2 to 64.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not print finals reports.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found, or there is no such report.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The report cannot print yet or at all; the detail says why.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
