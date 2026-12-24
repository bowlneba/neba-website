using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.UpdateFineTemplate;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.UpdateFineTemplate;

internal sealed class UpdateFineTemplateSummary
    : Summary<UpdateFineTemplateEndpoint>
{
    public UpdateFineTemplateSummary()
    {
        Summary = "Changes a fine in the list.";
        Description = "Renames it, changes the default amount, retires it or brings it back. Fines already given keep their name and amount. Requires the FineTemplates.Edit permission.";

        ExampleRequest = new UpdateFineTemplateRequest { FineTemplateId = "01MAJNHX00GSTKNDXGQV1KTCZM", Version = 731, FineTemplate = new FineTemplateInput { Name = "Improper shirt", Description = "A shirt with no name.", DefaultAmount = 10m }, IsRetired = false };

        Response(204, "Saved.");
        Response<ProblemDetails>(400, "A value is missing or out of range.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the FineTemplates.Edit permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The fine was not found.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The name is taken, or someone else changed the fine.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "A value breaks a rule.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
