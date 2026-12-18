using Neba.Api.Features.TaxReporting.GetTaxPay;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxPayRequestFactory
{
    public static GetTaxPayRequest Create(int? year = null)
        => new() { Year = year ?? GetTaxPayQueryFactory.ValidYear };
}
