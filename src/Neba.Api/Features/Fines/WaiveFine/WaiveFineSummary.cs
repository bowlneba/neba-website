using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.WaiveFine;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.WaiveFine;

internal sealed class WaiveFineSummary
    : Summary<WaiveFineEndpoint>
{
    public WaiveFineSummary()
    {
        Summary = "Waives an unpaid fine.";
        Description = "Records why the bowler was let off. Requires the Fines.Waive permission.";

        ExampleRequest = new WaiveFineRequest { FineId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", Version = 731, Waiver = new FineWaiverInput { Reason = "First time." } };

        Response(204, "The fine was waived.");
        Response<ProblemDetails>(400, "A value is missing or malformed.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.Waive permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The fine was not found.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The fine is paid or waived, or someone else changed it.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "The reason cannot be used.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}