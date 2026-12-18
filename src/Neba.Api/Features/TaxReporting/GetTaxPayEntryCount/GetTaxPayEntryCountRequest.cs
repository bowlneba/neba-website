using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;

internal sealed class GetTaxPayEntryCountRequest
{
    [BindFrom("year")]
    public int Year { get; set; }
}
