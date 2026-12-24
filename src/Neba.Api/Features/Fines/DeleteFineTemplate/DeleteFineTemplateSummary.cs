using System.Net.Mime;

using FastEndpoints;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.DeleteFineTemplate;

internal sealed class DeleteFineTemplateSummary
    : Summary<DeleteFineTemplateEndpoint>
{
    public DeleteFineTemplateSummary()
    {
        Summary = "Deletes a fine from the list.";
        Description = "Deletes a fine no bowler was ever given. Requires the FineTemplates.Delete permission.";

        ExampleRequest = new DeleteFineTemplateRequest { FineTemplateId = "01MAJNHX00GSTKNDXGQV1KTCZM" };

        Response(204, "Deleted, or no fine had this ID.");
        Response<ProblemDetails>(400, "The ID is not well formed.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the FineTemplates.Delete permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The fine has been given, or it changed during the delete.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
