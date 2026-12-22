using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed class UpdateOilPatternSummary : Summary<UpdateOilPatternEndpoint>
{
    public UpdateOilPatternSummary()
    {
        Summary = "Updates an oil pattern.";
        Description = "Changes a pattern, including one in use. The Kegel ID is checked when it or the name changes. Requires the OilPatterns.Edit permission.";

        Response(200, "Saved.", contentType: MediaTypeNames.Application.Json,
            example: new UpdatedOilPatternResponse { Warnings = [] });
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the OilPatterns.Edit permission.");
        Response(404, "No such pattern.");
        Response(409, "The pattern changed since it was opened, or the Kegel ID is taken.");
        Response(422, "A value breaks a domain rule, or the Kegel ID does not open a pattern.");
    }
}
