using FastEndpoints;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternSummary : Summary<DeleteOilPatternEndpoint>
{
    public DeleteOilPatternSummary()
    {
        Summary = "Deletes an oil pattern.";
        Description = "Deletes a pattern no tournament uses. Requires the OilPatterns.Delete permission.";

        Response(204, "Deleted, or no pattern had this ID.");
        Response(400, "The ID is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the OilPatterns.Delete permission.");
        Response(409, "Tournaments use the pattern, or it changed during the delete.");
    }
}
