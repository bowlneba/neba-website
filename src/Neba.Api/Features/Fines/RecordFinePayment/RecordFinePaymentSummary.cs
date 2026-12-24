using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.RecordFinePayment;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.RecordFinePayment;

internal sealed class RecordFinePaymentSummary
    : Summary<RecordFinePaymentEndpoint>
{
    public RecordFinePaymentSummary()
    {
        Summary = "Marks a fine paid in full.";
        Description = "Records the day, and the tournament and squad when it was paid at one. Requires the Fines.RecordPayment permission.";

        ExampleRequest = new RecordFinePaymentRequest { FineId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", Version = 731, Payment = new FinePaymentInput { PaidOn = new DateOnly(2027, 1, 9), TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" } };

        Response(204, "The fine is paid.");
        Response<ProblemDetails>(400, "A value is missing or malformed.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.RecordPayment permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The fine was not found.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The fine is paid or waived, the tournament is cancelled or not started, or someone else changed it.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "The date, tournament or squad cannot be used.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}