using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetTaxYear;

internal sealed class GetTaxYearRequest
{
    [BindFrom("year")]
    public int Year { get; set; }
}
