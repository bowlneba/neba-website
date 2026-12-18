using Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxPayEntryCountQueryFactory
{
    public const int ValidYear = 2026;

    public static GetTaxPayEntryCountQuery Create(int? year = null)
        => new() { Year = year ?? ValidYear };
}
