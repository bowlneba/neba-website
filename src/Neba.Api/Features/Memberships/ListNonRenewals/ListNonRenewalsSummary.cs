using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Memberships.ListNonRenewals;

namespace Neba.Api.Features.Memberships.ListNonRenewals;

internal sealed class ListNonRenewalsSummary
    : Summary<ListNonRenewalsEndpoint>
{
    public ListNonRenewalsSummary()
    {
        Summary = "Lists members who have not renewed.";
        Description = "Returns the living members of the year before who hold no yearly membership for the year and bowled 3 or more tournaments in the year before's season, most tournaments first. Requires the Memberships.View permission.";

        Response(200, "One page of bowlers.",
            contentType: MediaTypeNames.Application.Json,
            example: new PaginationResponse<NonRenewalResponse>
            {
                Items = [new NonRenewalResponse { BowlerId = "01JSTX1234567890ABCDEFGHJK", BowlerName = "Pell, Marcus", Tournaments = 7 }],
                TotalItems = 1,
                PageNumber = 1,
                PageSize = 25
            });
        Response(400, "The year, page or page size is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Memberships.View permission.");
    }
}
