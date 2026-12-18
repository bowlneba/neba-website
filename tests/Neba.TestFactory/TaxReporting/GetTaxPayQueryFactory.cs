using Neba.Api.Features.TaxReporting.GetTaxPay;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxPayQueryFactory
{
    public const int ValidYear = 2026;

    public static GetTaxPayQuery Create(int? year = null)
        => new() { Year = year ?? ValidYear };
}
