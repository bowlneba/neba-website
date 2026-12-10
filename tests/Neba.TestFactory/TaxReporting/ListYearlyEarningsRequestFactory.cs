using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;

namespace Neba.TestFactory.TaxReporting;

internal static class ListYearlyEarningsRequestFactory
{
    // Filter is the domain type here and its Name on the request; tests set request.Filter to a raw string for bad input.
    public static ListYearlyEarningsRequest Create(int? year = null, YearlyEarningsFilter? filter = null, int? page = null, int? pageSize = null)
        => new()
        {
            Year = year ?? ListYearlyEarningsQueryFactory.ValidYear,
            Filter = (filter ?? YearlyEarningsFilter.All).Name,
            Page = page ?? ListYearlyEarningsQueryFactory.ValidPage,
            PageSize = pageSize ?? ListYearlyEarningsQueryFactory.ValidPageSize
        };
}
