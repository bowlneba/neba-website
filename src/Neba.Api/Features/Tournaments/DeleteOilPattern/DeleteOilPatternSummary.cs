using FastEndpoints;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternSummary : Summary<DeleteOilPatternEndpoint>
{
    public DeleteOilPatternSummary()
    {
        Summary = "Deletes an oil pattern.";
        Description = "Deletes a pattern no tournament uses. Requires the OilPatterns.Delete permission.";

        ExampleRequest = new DeleteOilPatternRequest { OilPatternId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E" };

        Response(204, "Deleted, or no pattern had this ID.");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(400, "The ID is not well formed.", "application/problem+json");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(401, "No valid bearer token provided.", "application/problem+json");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(403, "Authenticated user does not have the OilPatterns.Delete permission.", "application/problem+json");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(409, "Tournaments use the pattern, or it changed during the delete.", "application/problem+json");
    }
}