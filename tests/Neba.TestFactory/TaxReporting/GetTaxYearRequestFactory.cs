using Neba.Api.Features.TaxReporting.GetTaxYear;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxYearRequestFactory
{
    public static GetTaxYearRequest Create(int? year = null)
        => new() { Year = year ?? GetTaxYearQueryFactory.ValidYear };
}
