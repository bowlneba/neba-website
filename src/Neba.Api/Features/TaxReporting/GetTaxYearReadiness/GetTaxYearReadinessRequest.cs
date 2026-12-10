using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

internal sealed class GetTaxYearReadinessRequest
{
    [BindFrom("year")]
    public int Year { get; set; }
}
