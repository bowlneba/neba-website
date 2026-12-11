using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Memberships.GetFirstSeasonCounts;

namespace Neba.Api.Features.Memberships.GetFirstSeasonCounts;

internal sealed class GetFirstSeasonCountsSummary
    : Summary<GetFirstSeasonCountsEndpoint>
{
    public GetFirstSeasonCountsSummary()
    {
        Summary = "Counts a membership year's new members.";
        Description = "Returns how many bowlers hold a New Member membership for the year, and how many of them bowled 2 or more tournaments in its season. Requires the Memberships.View permission.";

        Response(200, "The counts.",
            contentType: MediaTypeNames.Application.Json,
            example: new FirstSeasonCountsResponse { NewMembers = 84, BowledTwoOrMore = 51 });
        Response(400, "The year is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Memberships.View permission.");
    }
}
