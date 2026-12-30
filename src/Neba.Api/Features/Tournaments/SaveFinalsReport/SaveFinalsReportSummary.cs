using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.TournamentReports;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.SaveFinalsReport;

internal sealed class SaveFinalsReportSummary
    : Summary<SaveFinalsReportEndpoint>
{
    public SaveFinalsReportSummary()
    {
        Summary = "Makes or remakes a finals report's public copy.";
        Description = "For staff. Saves the cut sheet or the match play bracket of a finished tournament as a public "
            + "file. Remaking a copy keeps its artifact ID.";

        ExampleRequest = new SaveFinalsReportRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            Report = "cut-sheet"
        };

        Response<SavedReportResponse>(200, "The saved copy.");
        Response<ProblemDetails>(400, "The ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not print finals reports.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found, or the report has no saved copy.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The tournament is not finished or the report is not final; the detail says why.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
