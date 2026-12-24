using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.EditFine;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.EditFine;

internal sealed class EditFineSummary
    : Summary<EditFineEndpoint>
{
    public EditFineSummary()
    {
        Summary = "Changes an unpaid fine.";
        Description = "Changes which fine it is, the amount, the squad and the note. Requires the Fines.Edit permission.";

        ExampleRequest = new EditFineRequest { FineId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", Version = 731, Fine = new BowlerFineInput { FineTemplateId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X", Amount = 10m, Note = "No name tag." } };

        Response(204, "The fine was changed.");
        Response<ProblemDetails>(400, "A value is missing or malformed.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.Edit permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The fine was not found.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The fine is paid or waived, is retired, or someone else changed it.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "The squad, amount or fine cannot be used.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
