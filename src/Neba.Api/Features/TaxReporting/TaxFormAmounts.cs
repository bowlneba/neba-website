using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxFormAmounts
{
    extension(IEnumerable<ITaxFormAmountSource> sources)
    {
        /// <summary>One row per reportable bowler, amounts from every source added.</summary>
        public async Task<IReadOnlyDictionary<BowlerId, TaxFormAmount>> ReadReportableAsync(int year, CancellationToken ct)
        {
            List<TaxFormAmount> all = [];

            // One at a time: the sources share a database context.
            foreach (var source in sources)
            {
                all.AddRange(await source.ListReportableAsync(year, ct));
            }

            return all.GroupBy(amount => amount.BowlerId)
                .ToDictionary(group => group.Key, group => group.First() with { Amount = group.Sum(amount => amount.Amount) });
        }
    }
}
