using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;

namespace Neba.TestFactory.TaxReporting;

internal static class ListYearlyEarningsQueryFactory
{
    public const int ValidYear = 2026;
    public const int ValidPage = 1;
    public const int ValidPageSize = 25;

    public static ListYearlyEarningsQuery Create(int? year = null, YearlyEarningsFilter? filter = null, int? page = null, int? pageSize = null)
        => new()
        {
            Year = year ?? ValidYear,
            Filter = filter ?? YearlyEarningsFilter.All,
            Page = page ?? ValidPage,
            PageSize = pageSize ?? ValidPageSize
        };
}
