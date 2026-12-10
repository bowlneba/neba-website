using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

namespace Neba.TestFactory.TaxReporting;

internal static class GetYearlyEarningsCountsRequestFactory
{
    public static GetYearlyEarningsCountsRequest Create(int? year = null)
        => new() { Year = year ?? GetYearlyEarningsCountsQueryFactory.ValidYear };
}
