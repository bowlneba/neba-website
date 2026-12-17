using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;

namespace Neba.Api.Features.TaxReporting.ListYearlyEarnings;

internal sealed class ListYearlyEarningsSummary
    : Summary<ListYearlyEarningsEndpoint>
{
    public ListYearlyEarningsSummary()
    {
        Summary = "Lists a year's earners.";
        Description = "Returns one page of bowlers with earnings in the year, highest total first, filtered to all, at or over the threshold, at or over with no SSN on file, or left out, and optionally to one TIN status. Requires the Tax.ViewReadiness permission.";

        ExampleRequest = new ListYearlyEarningsRequest { Year = 2026, Filter = YearlyEarningsFilterValues.All, Page = 1, PageSize = 25 };

        Response(200, "The page of earners.",
            contentType: MediaTypeNames.Application.Json,
            example: new PaginationResponse<YearlyEarningsListItemResponse>
            {
                Items =
                [
                    new YearlyEarningsListItemResponse
                    {
                        BowlerId = "01000000000000000000000001",
                        BowlerName = "Sample, Pat",
                        Total = 2250m,
                        TournamentPrizeMoney = 1500m,
                        SeriesPayouts = 750m,
                        IsAtOrOverThreshold = true,
                        HasSsnOnFile = true,
                        LeftOutReasons = [],
                        IsEighteenOrUnder = false,
                        TinStatus = TinStatusValues.Unverified
                    }
                ],
                TotalItems = 1,
                PageNumber = 1,
                PageSize = 25
            });
        Response(400, "The year, filter, TIN status, page or page size is invalid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}