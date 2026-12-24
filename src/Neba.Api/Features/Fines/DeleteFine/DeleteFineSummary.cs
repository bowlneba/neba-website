using System.Net.Mime;

using FastEndpoints;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.DeleteFine;

internal sealed class DeleteFineSummary
    : Summary<DeleteFineEndpoint>
{
    public DeleteFineSummary()
    {
        Summary = "Deletes an unpaid fine.";
        Description = "A fine already gone counts as deleted. Requires the Fines.Delete permission.";

        ExampleRequest = new DeleteFineRequest { FineId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", Version = 731 };

        Response(204, "The fine is gone.");
        Response<ProblemDetails>(400, "The fine ID or version is missing or malformed.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.Delete permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The fine is paid or waived, or someone else changed it.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
