using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxYearReadinessQueryFactory
{
    public const int ValidYear = 2026;

    public static GetTaxYearReadinessQuery Create(int? year = null)
        => new() { Year = year ?? ValidYear };
}
