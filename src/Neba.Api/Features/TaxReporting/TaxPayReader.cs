using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>What GetTaxPay shows for one year, plus the two small reads the pay handlers need. Never cached.</summary>
internal sealed class TaxPayReader(AppDbContext appDbContext)
{
    /// <summary>The year's pay rows, highest amount first, each with its bowler's live 1099-NEC return state.</summary>
    public async Task<IReadOnlyList<TaxPayRow>> ListAsync(int year, CancellationToken cancellationToken)
    {
        var amounts = await appDbContext.TaxPayAmounts.AsNoTracking()
            .Where(pay => pay.TaxYear == year)
            .Join(
                appDbContext.Bowlers.AsNoTracking(),
                pay => pay.BowlerId,
                bowler => bowler.Id,
                (pay, bowler) => new AmountRow
                {
                    BowlerId = pay.BowlerId,
                    Name = bowler.Name,
                    IsDeceased = bowler.IsDeceased,
                    Amount = pay.Amount,
                    EntryCountWhenSet = pay.EntryCountWhenSet,
                    EnteredByName = pay.EnteredByName,
                    EnteredAtUtc = pay.EnteredAtUtc,
                    Version = pay.Version,
                })
            .ToListAsync(cancellationToken);

        if (amounts.Count == 0)
        {
            return [];
        }

        var bowlerIds = amounts.ConvertAll(row => row.BowlerId);

        // At most one live NEC return per bowler and year (the unique index has a live filter). Copies TaxReturnStatus.IsLive:
        // not Rejected and not Discarded.
        var returns = await appDbContext.TaxReturns.AsNoTracking()
            .Where(taxReturn => taxReturn.Form == TaxForm.Nec1099
                && taxReturn.TaxYear == year
                && bowlerIds.Contains(taxReturn.BowlerId)
                && taxReturn.Status != TaxReturnStatus.Rejected
                && taxReturn.Status != TaxReturnStatus.Discarded)
            .Select(taxReturn => new { taxReturn.BowlerId, taxReturn.Status, taxReturn.EarningsChangedAtUtc })
            .ToDictionaryAsync(taxReturn => taxReturn.BowlerId, cancellationToken);

        return [.. amounts
            .OrderByDescending(row => row.Amount)
            .ThenBy(row => row.BowlerId)
            .Select(row =>
            {
                var found = returns.GetValueOrDefault(row.BowlerId);

                return new TaxPayRow(
                    row.BowlerId, row.Name, row.IsDeceased, row.Amount, row.EntryCountWhenSet,
                    row.EnteredByName, row.EnteredAtUtc, row.Version, found?.Status,
                    // Copies TaxReturn.NeedsCorrection: sent, and earnings changed since.
                    found is { Status.IsSent: true, EarningsChangedAtUtc: not null });
            })];
    }

    /// <summary>The completion mark, or null when the year is in progress.</summary>
    public Task<TaxPayYear?> ReadYearAsync(int year, CancellationToken cancellationToken)
        => appDbContext.TaxPayYears.AsNoTracking()
            .SingleOrDefaultAsync(payYear => payYear.TaxYear == year, cancellationToken);

    /// <summary>The entry count stored with each amount of the year. The marked rule runs in C#, so there is no SQL copy of it.</summary>
    public async Task<IReadOnlyList<int>> ListEntryCountsWhenSetAsync(int year, CancellationToken cancellationToken)
        => await appDbContext.TaxPayAmounts.AsNoTracking()
            .Where(pay => pay.TaxYear == year)
            .Select(pay => pay.EntryCountWhenSet)
            .ToListAsync(cancellationToken);

    /// <summary>Whether a sent return of this form exists for the bowler and year.</summary>
    public async Task<bool> HasSentReturnAsync(TaxForm form, int year, BowlerId bowlerId, CancellationToken cancellationToken)
    {
        // Status.IsSent is a C# rule, so read the status and decide in memory (one row at most).
        var status = await appDbContext.TaxReturns.AsNoTracking()
            .Where(taxReturn => taxReturn.Form == form && taxReturn.TaxYear == year && taxReturn.BowlerId == bowlerId
                && taxReturn.Status != TaxReturnStatus.Rejected && taxReturn.Status != TaxReturnStatus.Discarded)
            .Select(taxReturn => taxReturn.Status)
            .SingleOrDefaultAsync(cancellationToken);

        return status is { IsSent: true };
    }

    private sealed record AmountRow
    {
        public required BowlerId BowlerId { get; init; }
        public required Name Name { get; init; }
        public required bool IsDeceased { get; init; }
        public required decimal Amount { get; init; }
        public required int EntryCountWhenSet { get; init; }
        public required string EnteredByName { get; init; }
        public required DateTimeOffset EnteredAtUtc { get; init; }
        public required uint Version { get; init; }
    }
}

/// <summary>One pay row for the page. The handler formats Name with ToListName and computes the marked flag from TaxPayCountRules.</summary>
internal sealed record TaxPayRow(
    BowlerId BowlerId,
    Name Name,
    bool IsDeceased,
    decimal Amount,
    int EntryCountWhenSet,
    string EnteredByName,
    DateTimeOffset EnteredAtUtc,
    uint Version,
    TaxReturnStatus? NecStatus,
    bool NeedsCorrection);
