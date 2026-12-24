using System.Net.Mime;

using FastEndpoints;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.UndoFinePayment;

internal sealed class UndoFinePaymentSummary
    : Summary<UndoFinePaymentEndpoint>
{
    public UndoFinePaymentSummary()
    {
        Summary = "Puts a paid fine back to unpaid.";
        Description = "Refused once the tournament it was paid at is complete. Requires the Fines.RecordPayment permission.";

        ExampleRequest = new UndoFinePaymentRequest { FineId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", Version = 731 };

        Response(204, "The fine is unpaid.");
        Response<ProblemDetails>(400, "The fine ID or version is missing or malformed.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.RecordPayment permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The fine was not found.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The fine is not paid, its tournament is complete, or someone else changed it.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
