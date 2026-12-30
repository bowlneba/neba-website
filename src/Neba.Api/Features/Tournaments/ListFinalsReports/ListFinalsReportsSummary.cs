using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Tournaments.TournamentReports;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.ListFinalsReports;

internal sealed class ListFinalsReportsSummary
    : Summary<ListFinalsReportsEndpoint>
{
    public ListFinalsReportsSummary()
    {
        Summary = "Lists a tournament's finals reports.";
        Description = "For staff. Says which reports can print, why one cannot, and what public copy is saved.";

        ExampleRequest = new ListFinalsReportsRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

        Response<CollectionResponse<TournamentReportResponse>>(200, "Cut sheet, bracket and finals recap sheet.");
        Response<ProblemDetails>(400, "The ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not print finals reports.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
