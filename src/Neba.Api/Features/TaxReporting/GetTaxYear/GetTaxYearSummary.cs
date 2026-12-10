using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.GetTaxYear;

namespace Neba.Api.Features.TaxReporting.GetTaxYear;

internal sealed class GetTaxYearSummary
    : Summary<GetTaxYearEndpoint>
{
    public GetTaxYearSummary()
    {
        Summary = "Gets a tax year.";
        Description = "Returns the year's 1099 threshold, whether it is the current Eastern year, the earner counts and the total earnings. A year with no data returns zeros and a null threshold. Requires the Tax.ViewReadiness permission.";

        ExampleRequest = new GetTaxYearRequest { Year = 2026 };

        Response(200, "The year.",
            contentType: MediaTypeNames.Application.Json,
            example: new TaxYearDetailResponse
            {
                Year = 2026,
                ThresholdAmount = 2000m,
                IsCurrent = true,
                EarnerCount = 214,
                AtOrOverCount = 18,
                AtOrOverWithoutSsnCount = 3,
                LeftOutCount = 2,
                TotalEarnings = 98450.00m
            });
        Response(400, "The year is not between 2000 and 2100.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}
