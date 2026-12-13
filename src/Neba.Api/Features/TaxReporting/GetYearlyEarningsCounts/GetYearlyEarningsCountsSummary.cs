using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;

namespace Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

internal sealed class GetYearlyEarningsCountsSummary
    : Summary<GetYearlyEarningsCountsEndpoint>
{
    public GetYearlyEarningsCountsSummary()
    {
        Summary = "Counts a year's earners.";
        Description = "Returns how many bowlers earned, how many are at or over the threshold, how many of those have no SSN on file, how many are left out, and how many a TIN check of all unverified bowlers would send. Numbers only. Requires the Tax.ViewReadiness permission.";

        ExampleRequest = new GetYearlyEarningsCountsRequest { Year = 2026 };

        Response(200, "The counts.",
            contentType: MediaTypeNames.Application.Json,
            example: new YearlyEarningsCountsResponse
            {
                Year = 2026,
                EarnerCount = 214,
                AtOrOverCount = 18,
                AtOrOverWithoutSsnCount = 3,
                LeftOutCount = 2,
                TinCheckableCount = 12
            });
        Response(400, "The year is not between 2000 and 2100.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}