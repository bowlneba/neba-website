using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.GetTaxProfileCounts;

namespace Neba.Api.Features.TaxReporting.GetTaxProfileCounts;

internal sealed class GetTaxProfileCountsSummary
    : Summary<GetTaxProfileCountsEndpoint>
{
    public GetTaxProfileCountsSummary()
    {
        Summary = "Counts bowlers that differ from the Software.";
        Description = "Returns how many bowlers have a legal name or SSN in the Software that differs from what the website holds. Requires the Tax.ViewReadiness permission.";

        Response(200, "The count.",
            contentType: MediaTypeNames.Application.Json,
            example: new TaxProfileCountsResponse { DiffersFromSoftwareCount = 2 });
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}
