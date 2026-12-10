using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;

namespace Neba.Api.Features.TaxReporting.ListTaxYears;

internal sealed class ListTaxYearsSummary
    : Summary<ListTaxYearsEndpoint>
{
    public ListTaxYearsSummary()
    {
        Summary = "Lists tax years.";
        Description = "Returns the years from 2026 with a tournament or a Finale, plus the current Eastern year, newest first, each with its 1099 threshold. Requires the Tax.ViewReadiness permission.";

        Response(200, "The years.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<TaxYearResponse>
            {
                Items = [new TaxYearResponse { Year = 2026, ThresholdAmount = 2000m, IsCurrent = true }]
            });
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}
