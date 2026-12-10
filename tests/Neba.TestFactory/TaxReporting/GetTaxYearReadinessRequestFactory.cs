using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxYearReadinessRequestFactory
{
    public static GetTaxYearReadinessRequest Create(int? year = null)
        => new() { Year = year ?? GetTaxYearReadinessQueryFactory.ValidYear };
}
