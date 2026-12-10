using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

namespace Neba.TestFactory.TaxReporting;

internal static class GetYearlyEarningsCountsQueryFactory
{
    public const int ValidYear = 2026;

    public static GetYearlyEarningsCountsQuery Create(int? year = null)
        => new() { Year = year ?? ValidYear };
}
