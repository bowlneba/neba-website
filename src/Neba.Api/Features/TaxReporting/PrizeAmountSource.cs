using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Tournament prize money and Series payouts, the 1099-MISC amounts.</summary>
internal sealed class PrizeAmountSource(YearlyEarningsReader reader)
    : ITaxFormAmountSource
{
    public TaxForm Form => TaxForm.Misc1099;

    public async Task<IReadOnlyList<TaxFormAmount>> ListReportableAsync(int year, CancellationToken ct)
        => await reader.ListAtOrOverAsync(year, await reader.ReadThresholdAsync(year, ct), ct);

    public async Task<AtOrOverAmounts> ListAtOrOverAsync(int year, CancellationToken ct)
        => await reader.ListAllAtOrOverAsync(year, await reader.ReadThresholdAsync(year, ct), ct);

    public Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
        int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
        => reader.ReadTotalsAsync(year, bowlerIds, ct);
}