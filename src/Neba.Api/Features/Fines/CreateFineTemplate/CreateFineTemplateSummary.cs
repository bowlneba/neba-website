using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.CreateFineTemplate;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.CreateFineTemplate;

internal sealed class CreateFineTemplateSummary
    : Summary<CreateFineTemplateEndpoint>
{
    public CreateFineTemplateSummary()
    {
        Summary = "Adds a fine to the list.";
        Description = "Two fines cannot share a name, ignoring case. Requires the FineTemplates.Create permission.";

        ExampleRequest = new CreateFineTemplateRequest { FineTemplate = new FineTemplateInput { Name = "Improper shirt", Description = "A shirt with no name.", DefaultAmount = 10m } };

        Response<CreatedFineTemplateResponse>(201, "The fine was added.",
            contentType: MediaTypeNames.Application.Json,
            example: new CreatedFineTemplateResponse { Id = "01MAJNHX00GSTKNDXGQV1KTCZM" });
        Response<ProblemDetails>(400, "A value is missing or out of range.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the FineTemplates.Create permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The list already has a fine with this name.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "A value breaks a rule.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
