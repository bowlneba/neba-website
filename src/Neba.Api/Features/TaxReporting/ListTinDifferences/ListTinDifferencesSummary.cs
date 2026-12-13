using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.ListTinDifferences;

namespace Neba.Api.Features.TaxReporting.ListTinDifferences;

internal sealed class ListTinDifferencesSummary
    : Summary<ListTinDifferencesEndpoint>
{
    public ListTinDifferencesSummary()
    {
        Summary = "Lists bowlers whose Software record differs.";
        Description = "Returns each bowler whose legal name or SSN in the Software differs from what the website holds, for every tax year. Requires the Tax.ViewReadiness permission.";

        Response(200, "The bowlers.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<TinDifferenceResponse>
            {
                Items =
                [
                    new TinDifferenceResponse
                    {
                        BowlerId = "01000000000000000000000001",
                        BowlerName = "Sample, Pat",
                        Status = TinStatusValues.Verified,
                        Fields = [OwnedFieldValues.LastName]
                    }
                ]
            });
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}
