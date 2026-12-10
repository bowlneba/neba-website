using Neba.Api.Features.TaxReporting.GetTaxYear;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxYearQueryFactory
{
    public const int ValidYear = 2026;

    public static GetTaxYearQuery Create(int? year = null)
        => new() { Year = year ?? ValidYear };
}
