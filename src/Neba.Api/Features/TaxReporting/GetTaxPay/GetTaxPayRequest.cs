using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetTaxPay;

internal sealed class GetTaxPayRequest
{
    [BindFrom("year")]
    public int Year { get; set; }
}
