using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Reads a tax year's readiness from the website's tables only.</summary>
internal sealed class TaxYearReadinessReader(AppDbContext appDbContext, IEnumerable<ITaxFormAmountSource> sources)
{
    public async Task<TaxYearReadiness> ReadAsync(int year, CancellationToken cancellationToken)
        => TaxYearReadiness.Evaluate(await ReadFactsAsync(year, cancellationToken));

    private async Task<TaxYearReadinessFacts> ReadFactsAsync(int year, CancellationToken cancellationToken)
    {
        var window = TaxYear.Window(year);
        var start = window.Start;
        var end = window.End;
        var tournaments = appDbContext.Tournaments.AsNoTracking();

        var hasThreshold = await appDbContext.Set<TaxReportingThreshold>()
            .AnyAsync(threshold => threshold.TaxYear == year, cancellationToken);

        // Copies TaxYearWindow.Contains. Any status; TaxYearReadiness decides what each status means.
        var tournamentsInYear = tournaments.Where(t => t.EndDate >= start && t.EndDate < end);

        var tournamentFacts = await tournamentsInYear
            .OrderBy(t => t.EndDate)
            .Select(t => new ReadinessTournamentFacts(t.Id, t.Name, t.EndDate, t.Status, t.ResultsRecordedAt != null))
            .ToListAsync(cancellationToken);

        // A superset; SeriesPayoutSettlement.Check dates each step.
        var seriesInYear = SeriesPayoutDating.InWindow(appDbContext.Series.AsNoTracking(), tournaments, window);

        var datingRows = await SeriesPayoutDating.Rows(seriesInYear, tournaments).ToListAsync(cancellationToken);

        List<SeriesPayoutFacts> seriesFacts = [];
        if (datingRows.Count > 0)
        {
            var seriesIds = datingRows.ConvertAll(row => row.SeriesId);

            var prizeFund = await appDbContext.Series.AsNoTracking()
                .Where(series => seriesIds.Contains(series.Id))
                .SelectMany(series => series.PrizeFund.Select(prize => new { series.Id, prize.Position }))
                .ToListAsync(cancellationToken);

            var positionsBySeries = prizeFund.ToLookup(prize => prize.Id, prize => prize.Position);

            seriesFacts = [.. datingRows.Select(row => SeriesPayoutDating.ToFacts(row, [.. positionsBySeries[row.SeriesId]]))];
        }

        var skippedRows = await tournamentsInYear
            .SelectMany(t => t.SkippedResults.Select(skipped => new
            {
                TournamentId = t.Id,
                TournamentName = t.Name,
                skipped.LegacyBowlerId,
                skipped.Reason,
                skipped.RowCount,
                skipped.SoftwarePrizeMoney,
            }))
            .ToListAsync(cancellationToken);

        var linkedBowlers = skippedRows.Count == 0
            ? new Dictionary<int, LinkedBowler>()
            : await ReadBowlersByLegacyIdAsync([.. skippedRows.Select(row => row.LegacyBowlerId).Distinct()], cancellationToken);

        return new TaxYearReadinessFacts
        {
            Year = year,
            HasThreshold = hasThreshold,
            Tournaments = tournamentFacts,
            Series = seriesFacts,
            SkippedResults = [.. skippedRows.Select(row => new SkippedResultFacts(
                row.TournamentId,
                row.TournamentName,
                row.LegacyBowlerId,
                linkedBowlers.GetValueOrDefault(row.LegacyBowlerId),
                row.Reason,
                row.RowCount,
                row.SoftwarePrizeMoney))],
            UnverifiedBowlers = await ReadUnverifiedAsync(year, cancellationToken),
        };
    }

    private async Task<IReadOnlyCollection<LinkedBowler>> ReadUnverifiedAsync(int year, CancellationToken cancellationToken)
    {
        var reportable = await sources.ReadReportableAsync(TaxForm.Misc1099, year, cancellationToken);

        if (reportable.Count == 0)
        {
            return [];
        }

        var ids = reportable.Keys.ToList();

        var verified = (await appDbContext.BowlerTaxProfiles.AsNoTracking()
                .Where(profile => ids.Contains(profile.BowlerId)
                    && (profile.Status == TinStatus.Verified || profile.Status == TinStatus.ManuallyVerified))
                .Select(profile => profile.BowlerId)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        return [.. reportable.Values
            .Where(amount => !verified.Contains(amount.BowlerId))
            .Select(amount => new LinkedBowler(amount.BowlerId, amount.Name.ToLegalName()))];
    }

    private async Task<IReadOnlyDictionary<int, LinkedBowler>> ReadBowlersByLegacyIdAsync(
        IReadOnlyCollection<int> legacyBowlerIds, CancellationToken cancellationToken)
    {
        var bowlers = await appDbContext.Bowlers.AsNoTracking()
            .Where(bowler => bowler.LegacyId != null && legacyBowlerIds.Contains(bowler.LegacyId.Value))
            .Select(bowler => new { LegacyId = bowler.LegacyId!.Value, bowler.Id, bowler.Name })
            .ToListAsync(cancellationToken);

        // ToLegalName runs in memory; it is not translatable.
        return bowlers.ToDictionary(
            bowler => bowler.LegacyId,
            bowler => new LinkedBowler(bowler.Id, bowler.Name.ToLegalName()));
    }
}