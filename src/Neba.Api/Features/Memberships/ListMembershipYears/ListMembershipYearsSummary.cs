using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Memberships.ListMembershipYears;

namespace Neba.Api.Features.Memberships.ListMembershipYears;

internal sealed class ListMembershipYearsSummary
    : Summary<ListMembershipYearsEndpoint>
{
    public ListMembershipYearsSummary()
    {
        Summary = "Lists membership years.";
        Description = "Returns the years from the first yearly membership through the current Eastern year (next year from 1 November), newest first. Requires the Memberships.View permission.";

        Response(200, "The years.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<MembershipYearResponse>
            {
                Items = [new MembershipYearResponse { Year = 2026, IsCurrent = true, HasSeasonStatistics = true }]
            });
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Memberships.View permission.");
    }
}
