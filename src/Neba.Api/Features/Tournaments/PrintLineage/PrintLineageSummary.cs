using System.Net.Mime;

using FastEndpoints;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.PrintLineage;

internal sealed class PrintLineageSummary
    : Summary<PrintLineageEndpoint>
{
    public PrintLineageSummary()
    {
        Summary = "Prints a tournament's lineage statement.";
        Description = "For staff. A PDF of the live figures, marked Estimate while any is projected. Nothing is stored.";

        ExampleRequest = new PrintLineageRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", IncludeSquads = true };

        Response<byte[]>(200, "The PDF.", contentType: MediaTypeNames.Application.Pdf);
        Response<ProblemDetails>(400, "The ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage lineage.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The tournament was cancelled.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(500, "The statement could not be made.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
