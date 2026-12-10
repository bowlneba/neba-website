using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

internal sealed class GetYearlyEarningsCountsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }
}
