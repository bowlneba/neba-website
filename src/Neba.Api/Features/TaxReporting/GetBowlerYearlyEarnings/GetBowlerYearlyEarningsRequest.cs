using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

internal sealed class GetBowlerYearlyEarningsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }

    [BindFrom("bowlerId")]
    public string BowlerId { get; set; } = string.Empty;
}
