using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Pay for work entered by staff, the 1099-NEC amount. Pay never adds to prizes.</summary>
internal sealed class PayAmountSource(AppDbContext appDbContext, SsnOnFile ssnOnFile, YearlyEarningsReader earnings)
    : ITaxFormAmountSource
{
    public TaxForm Form => TaxForm.Nec1099;

    public async Task<IReadOnlyList<TaxFormAmount>> ListReportableAsync(int year, CancellationToken ct)
        => (await ListAtOrOverAsync(year, ct)).Reportable;

    public async Task<AtOrOverAmounts> ListAtOrOverAsync(int year, CancellationToken ct)
    {
        // The same threshold row as the 1099-MISC. No row: nobody is at or over it, as PrizeAmountSource.
        var threshold = await earnings.ReadThresholdAsync(year, ct);

        if (threshold is null)
        {
            return new AtOrOverAmounts([], []);
        }

        // About ten rows a year, so the threshold and left-out rules run in C#, from their domain types.
        var atOrOver = (await ReadRowsAsync(year, null, ct))
            .Where(row => threshold.IsMetBy(row.Amount))
            .ToList();

        return new AtOrOverAmounts(
            ToAmounts(atOrOver.Where(row => !IsLeftOut(row))),
            ToAmounts(atOrOver.Where(IsLeftOut)));
    }

    public async Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
        int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
        => (await ReadRowsAsync(year, bowlerIds, ct))
            .ToDictionary(row => row.BowlerId, row => new YearlyEarningsTotal(0m, 0m, row.Amount));

    private static bool IsLeftOut(PayRow row)
        => LeftOutRules.IsLeftOut(row.IsDeceased, row.Country);

    private static IReadOnlyList<TaxFormAmount> ToAmounts(IEnumerable<PayRow> rows)
        => [.. rows.Select(row => new TaxFormAmount(
            row.BowlerId, row.Name, new YearlyEarningsTotal(0m, 0m, row.Amount), row.HasSsnOnFile))];

    private async Task<List<PayRow>> ReadRowsAsync(int year, IReadOnlyCollection<BowlerId>? bowlerIds, CancellationToken ct)
    {
        var pay = appDbContext.Set<TaxPayAmount>().AsNoTracking()
            .Where(amount => amount.TaxYear == year);

        if (bowlerIds is not null)
        {
            var ids = bowlerIds.ToList();
            pay = pay.Where(amount => ids.Contains(amount.BowlerId));
        }

        var ssnBowlerIds = ssnOnFile.BowlerIds;

        // (TaxYear, BowlerId) is unique, so one row per bowler.
        return await pay
            .Join(
                appDbContext.Bowlers.AsNoTracking(),
                amount => amount.BowlerId,
                bowler => bowler.Id,
                (amount, bowler) => new PayRow
                {
                    BowlerId = bowler.Id,
                    Name = bowler.Name,
                    Amount = amount.Amount,
                    HasSsnOnFile = ssnBowlerIds.Contains(bowler.Id),
                    IsDeceased = bowler.IsDeceased,
                    Country = bowler.Address != null ? bowler.Address.Country : null,
                })
            .ToListAsync(ct);
    }

    // Query-only shape, a member-init type so EF can project into it (as YearlyEarningsReader's).
    private sealed record PayRow
    {
        public required BowlerId BowlerId { get; init; }
        public required Name Name { get; init; }
        public required decimal Amount { get; init; }
        public required bool HasSsnOnFile { get; init; }
        public required bool IsDeceased { get; init; }
        public required Country? Country { get; init; }
    }
}
