namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Tournament prize money and Series payouts, the 1099-MISC amounts.
/// </summary>
internal sealed class PrizeAmountSource(YearlyEarningsReader reader)
    : ITaxFormAmountSource
{
    public async Task<IReadOnlyList<TaxFormAmount>> ListReportableAsync(int year, CancellationToken ct)
        => await reader.ListAtOrOverAsync(year, await reader.ReadThresholdAsync(year, ct), ct);
}
