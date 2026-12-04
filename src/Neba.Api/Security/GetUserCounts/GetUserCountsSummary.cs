using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.GetUserCounts;

namespace Neba.Api.Security.GetUserCounts;

internal sealed class GetUserCountsSummary : Summary<GetUserCountsEndpoint>
{
    public GetUserCountsSummary()
    {
        Summary = "Counts user accounts that are waiting.";
        Description = "Returns how many accounts have an invitation that was not accepted. Requires the System.GetUsers permission.";

        Response(200, "The counts, zero where nothing waits.",
            contentType: MediaTypeNames.Application.Json,
            example: new UserCountsResponse { InvitationsPending = 2 });
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the System.GetUsers permission.");
    }
}
