using Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxPayEntryCountRequestFactory
{
    public static GetTaxPayEntryCountRequest Create(int? year = null)
        => new() { Year = year ?? GetTaxPayEntryCountQueryFactory.ValidYear };
}
