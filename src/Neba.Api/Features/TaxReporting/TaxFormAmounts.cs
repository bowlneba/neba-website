using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxFormAmounts
{
    extension(IEnumerable<ITaxFormAmountSource> sources)
    {
        /// <summary>One row per reportable bowler, amounts from the sources of <paramref name="form"/> added.</summary>
        public async Task<IReadOnlyDictionary<BowlerId, TaxFormAmount>> ReadReportableAsync(
            TaxForm form, int year, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(form);
            List<TaxFormAmount> all = [];

            // One at a time: the sources share a database context.
            foreach (var source in sources.Where(source => source.Form == form))
            {
                all.AddRange(await source.ListReportableAsync(year, ct));
            }

            return Merge(all);
        }

        /// <summary>Reportable and left-out bowlers of one form, each one row, amounts from that form's sources added.</summary>
        public async Task<(IReadOnlyDictionary<BowlerId, TaxFormAmount> Reportable,
            IReadOnlyDictionary<BowlerId, TaxFormAmount> LeftOut)> ReadAtOrOverAsync(
            TaxForm form, int year, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(form);
            List<TaxFormAmount> reportable = [];
            List<TaxFormAmount> leftOut = [];

            foreach (var source in sources.Where(source => source.Form == form))
            {
                var amounts = await source.ListAtOrOverAsync(year, ct);
                reportable.AddRange(amounts.Reportable);
                leftOut.AddRange(amounts.LeftOut);
            }

            return (Merge(reportable), Merge(leftOut));
        }

        /// <summary>Every bowler asked for, with zero for one who earned nothing on this form.</summary>
        public async Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
            TaxForm form, int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(form);
            var totals = bowlerIds.Distinct().ToDictionary(id => id, _ => YearlyEarningsTotal.None);

            if (totals.Count == 0)
            {
                return totals;
            }

            foreach (var source in sources.Where(source => source.Form == form))
            {
                foreach (var (bowlerId, part) in await source.ReadTotalsAsync(year, bowlerIds, ct))
                {
                    totals[bowlerId] = Add(totals[bowlerId], part);
                }
            }

            return totals;
        }
    }

    private static Dictionary<BowlerId, TaxFormAmount> Merge(IEnumerable<TaxFormAmount> amounts)
        => amounts.GroupBy(amount => amount.BowlerId)
            .ToDictionary(
                group => group.Key,
                group => group.First() with
                {
                    Earnings = group.Select(amount => amount.Earnings).Aggregate(YearlyEarningsTotal.None, Add),
                });

    private static YearlyEarningsTotal Add(YearlyEarningsTotal left, YearlyEarningsTotal right)
        => new(left.TournamentPrizeMoney + right.TournamentPrizeMoney, left.SeriesPayouts + right.SeriesPayouts,
            left.Pay + right.Pay);
}