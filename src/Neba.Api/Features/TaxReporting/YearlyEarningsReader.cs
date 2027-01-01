using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Per-bowler earnings for a tax year, summed in SQL: tournament prize money, side prizes that count as earnings, side
/// prize fund money and Series payouts, each counted only when above zero. Scholarship money counts as zero, so its bowler stays listed and
/// the mark can be undone. Read fresh on every request; never cached.
/// </summary>
internal sealed class YearlyEarningsReader(AppDbContext appDbContext, SsnOnFile ssnOnFile)
{
    /// <summary>The year's threshold, or null when none is seeded.</summary>
    public Task<TaxReportingThreshold?> ReadThresholdAsync(int year, CancellationToken cancellationToken)
        => appDbContext.Set<TaxReportingThreshold>()
            .AsNoTracking()
            .SingleOrDefaultAsync(threshold => threshold.TaxYear == year, cancellationToken);

    /// <summary>Years with a tournament end date or a Finale date, passed through TaxYear.ListedYears, each with its threshold.</summary>
    public async Task<IReadOnlyList<TaxYearListing>> ListYearsAsync(int currentYear, CancellationToken cancellationToken)
    {
        var tournamentYears = appDbContext.Tournaments.AsNoTracking()
            .Select(tournament => tournament.EndDate.Year);

        var finaleYears = appDbContext.Series.AsNoTracking()
            .Where(series => series.Finale != null)
            .Select(series => series.Finale!.Date.Year);

        // Only trims rows; TaxYear.ListedYears applies the rule.
        var yearsWithEvents = await tournamentYears
            .Union(finaleYears)
            .Where(year => year >= TaxYear.FirstListedYear)
            .ToListAsync(cancellationToken);

        var thresholds = await appDbContext.Set<TaxReportingThreshold>()
            .AsNoTracking()
            .ToDictionaryAsync(threshold => threshold.TaxYear, threshold => threshold.Amount, cancellationToken);

        return [.. TaxYear.ListedYears(yearsWithEvents, currentYear)
            .Select(year => new TaxYearListing(
                year, thresholds.TryGetValue(year, out var amount) ? amount : (decimal?)null))];
    }

    /// <summary>One page, total desc then bowler id. Two commands: the count, then the page.</summary>
    public async Task<PagedResult<YearlyEarningsRow>> ListAsync(
        int year,
        TaxReportingThreshold? threshold,
        YearlyEarningsFilter filter,
        string? tinStatus,
        IPaginationQuery page,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(page);

        var matching = WithTinStatus(Matching(Classify(year, threshold), filter), tinStatus);

        var totalItems = await matching.CountAsync(cancellationToken);

        var states = await matching
            .OrderByDescending(state => state.Total)
            // Unique tie-break, so equal totals never move between pages.
            .ThenBy(state => state.BowlerId)
            .ApplyPagination(page)
            .ToListAsync(cancellationToken);

        return new PagedResult<YearlyEarningsRow>(
            [.. states.Select(state => new YearlyEarningsRow
            {
                BowlerId = state.BowlerId,
                Name = state.Name,
                Earnings = new YearlyEarningsTotal(state.TournamentPrizeMoney, state.SeriesPayouts),
                IsAtOrOverThreshold = state.IsAtOrOverThreshold,
                HasSsnOnFile = state.HasSsnOnFile,
                LeftOutReasons = LeftOutRules.ReasonsFor(state.IsDeceased, state.Country),
                IsEighteenOrUnder = state.IsEighteenOrUnder,
            })],
            totalItems);
    }

    /// <summary>Every bowler at or over the threshold and not left out.</summary>
    public async Task<IReadOnlyList<TaxFormAmount>> ListAtOrOverAsync(
        int year, TaxReportingThreshold? threshold, CancellationToken cancellationToken)
        => ToAmounts(await Matching(Classify(year, threshold), YearlyEarningsFilter.AtOrOver).ToListAsync(cancellationToken));

    /// <summary>Every bowler at or over the threshold, reportable and left out, from one query.</summary>
    public async Task<AtOrOverAmounts> ListAllAtOrOverAsync(
        int year, TaxReportingThreshold? threshold, CancellationToken cancellationToken)
    {
        var states = await Classify(year, threshold)
            .Where(state => state.IsAtOrOverThreshold)
            .ToListAsync(cancellationToken);

        return new AtOrOverAmounts(
            ToAmounts(states.Where(state => !state.IsLeftOut)),
            ToAmounts(states.Where(state => state.IsLeftOut)));
    }

    /// <summary>These bowlers' totals, ignoring the threshold and left-out rules. A bowler with none is absent.</summary>
    public async Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
        int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken cancellationToken)
    {
        var ids = bowlerIds.ToList();

        var states = await Classify(year, threshold: null)
            .Where(state => ids.Contains(state.BowlerId))
            .ToListAsync(cancellationToken);

        return states.ToDictionary(
            state => state.BowlerId,
            state => new YearlyEarningsTotal(state.TournamentPrizeMoney, state.SeriesPayouts));
    }

    private static IReadOnlyList<TaxFormAmount> ToAmounts(IEnumerable<EarningsState> states)
        => [.. states.Select(state => new TaxFormAmount(
            state.BowlerId,
            state.Name,
            new YearlyEarningsTotal(state.TournamentPrizeMoney, state.SeriesPayouts),
            state.HasSsnOnFile))];

    /// <summary>One command. YearlyEarningsOverview.None when nobody earned.</summary>
    public async Task<YearlyEarningsOverview> SummarizeAsync(
        int year, TaxReportingThreshold? threshold, CancellationToken cancellationToken)
    {
        var counts = await Classify(year, threshold)
            .GroupBy(_ => 1)
            .Select(all => new
            {
                EarnerCount = all.Count(),
                AtOrOverCount = all.Count(state => state.IsAtOrOverThreshold && !state.IsLeftOut),
                AtOrOverWithoutSsnCount = all.Count(state => state.IsAtOrOverThreshold && !state.IsLeftOut && !state.HasSsnOnFile),
                LeftOutCount = all.Count(state => state.IsLeftOut),
                TotalEarnings = all.Sum(state => state.Total),
            })
            .SingleOrDefaultAsync(cancellationToken);

        return counts is null
            ? YearlyEarningsOverview.None
            : new YearlyEarningsOverview(
                counts.EarnerCount, counts.AtOrOverCount, counts.AtOrOverWithoutSsnCount, counts.LeftOutCount, counts.TotalEarnings);
    }

    /// <summary>Null for an unknown bowler; empty lists for a known bowler with no earnings. Lists sorted by date.</summary>
    public async Task<BowlerYearlyEarnings?> ReadBowlerAsync(int year, BowlerId bowlerId, CancellationToken cancellationToken)
    {
        var found = await appDbContext.Bowlers.AsNoTracking()
            .Where(bowler => bowler.Id == bowlerId)
            .Select(bowler => new { bowler.Name, bowler.DateOfBirth })
            .SingleOrDefaultAsync(cancellationToken);

        if (found is null)
        {
            return null;
        }

        var window = TaxYear.Window(year);

        var tournaments = await TournamentSources(window)
            .Where(source => source.BowlerId == bowlerId)
            .OrderBy(source => source.EndDate)
            .ThenBy(source => source.TournamentName)
            .ToListAsync(cancellationToken);

        var payouts = await PayoutSources(window)
            .Where(source => source.BowlerId == bowlerId)
            .OrderBy(source => source.PayoutDate)
            .ThenBy(source => source.SeriesName)
            .ToListAsync(cancellationToken);

        var sidePrizes = await SidePrizeSources(window)
            .Where(source => source.BowlerId == bowlerId)
            .OrderBy(source => source.EndDate)
            .ThenBy(source => source.TournamentName)
            .ThenBy(source => source.Kind)
            .ToListAsync(cancellationToken);

        var sideFunds = await SideFundSources(window)
            .Where(source => source.BowlerId == bowlerId)
            .OrderBy(source => source.EndDate)
            .ThenBy(source => source.TournamentName)
            .ThenBy(source => source.FundName)
            .ToListAsync(cancellationToken);

        return new BowlerYearlyEarnings
        {
            BowlerId = bowlerId,
            Name = found.Name,
            CanTakeScholarship = TournamentResult.AllowsScholarship(found.DateOfBirth, year),
            Tournaments = [.. tournaments.Select(source => new TournamentEarningRow(
                source.TournamentId, source.TournamentName, source.EndDate, source.Place, source.Amount, source.IsScholarship))],
            SidePrizes = [.. sidePrizes.Select(source => new SidePrizeEarningRow(
                source.TournamentId, source.TournamentName, source.EndDate, source.Kind, source.Amount, source.IsScholarship))],
            SideFunds = [.. sideFunds.Select(source => new SideFundEarningRow(
                source.TournamentId, source.TournamentName, source.EndDate, source.FundName, source.Amount, source.IsScholarship))],
            // PayoutSources keeps only dates inside the window, so none is null here.
            SeriesPayouts = [.. payouts.Select(source => new SeriesPayoutEarningRow(
                source.SeriesId, source.SeriesName, source.PayoutDate!.Value, source.Position, source.Amount))],
        };
    }

    private static IQueryable<EarningsState> Matching(IQueryable<EarningsState> states, YearlyEarningsFilter filter)
        => filter switch
        {
            _ when filter == YearlyEarningsFilter.AtOrOver
                => states.Where(state => state.IsAtOrOverThreshold && !state.IsLeftOut),
            _ when filter == YearlyEarningsFilter.AtOrOverNoSsn
                => states.Where(state => state.IsAtOrOverThreshold && !state.IsLeftOut && !state.HasSsnOnFile),
            _ when filter == YearlyEarningsFilter.LeftOut
                => states.Where(state => state.IsLeftOut),
            // All: every bowler with earnings, including one whose money is all scholarship, at a total of zero.
            _ => states,
        };

    // Gives the same answer as TinStatusLabel, in SQL.
    private IQueryable<EarningsState> WithTinStatus(IQueryable<EarningsState> states, string? tinStatus)
    {
        if (tinStatus is null)
        {
            return states;
        }

        var profiles = appDbContext.BowlerTaxProfiles;

        if (tinStatus == TinStatusValues.NoSsn)
        {
            return states.Where(state => !state.HasSsnOnFile
                && !profiles.Any(profile => profile.BowlerId == state.BowlerId && profile.Owner == NameOwner.Website));
        }

        var labelled = states.Where(state => state.HasSsnOnFile
            || profiles.Any(profile => profile.BowlerId == state.BowlerId && profile.Owner == NameOwner.Website));
        var status = TinStatus.FromName(tinStatus);

        // No profile row means Unverified.
        return status == TinStatus.Unverified
            ? labelled.Where(state => !profiles.Any(profile => profile.BowlerId == state.BowlerId && profile.Status != TinStatus.Unverified))
            : labelled.Where(state => profiles.Any(profile => profile.BowlerId == state.BowlerId && profile.Status == status));
    }

    // The one shared totals query: tournament, side prize, side fund and payout rows with UNION ALL, grouped by bowler, joined to bowlers.
    private IQueryable<EarningsState> Classify(int year, TaxReportingThreshold? threshold)
    {
        var window = TaxYear.Window(year);
        var hasThreshold = threshold is not null;
        var thresholdAmount = threshold?.Amount ?? 0m;
        var ssnBowlerIds = ssnOnFile.BowlerIds;

        // Born after this day means 18 or under on December 31 of the year.
        var adultBornBy = new DateOnly(year - 19, 12, 31);

        // Each part sets the other columns to a constant, so no column mixes numeric(6,2) and numeric(7,2).
        // That is why side fund money, which is numeric(7,2), has its own column until the sum.
        var parts = TournamentSources(window)
            .Select(source => new EarningsPart { BowlerId = source.BowlerId, TournamentPrizeMoney = source.IsScholarship ? 0m : source.Amount, SideFundMoney = 0m, SeriesPayouts = 0m })
            // Side prize money is tournament prize money to everything downstream.
            .Concat(SidePrizeSources(window)
                .Select(source => new EarningsPart { BowlerId = source.BowlerId, TournamentPrizeMoney = source.IsScholarship ? 0m : source.Amount, SideFundMoney = 0m, SeriesPayouts = 0m }))
            .Concat(SideFundSources(window)
                .Select(source => new EarningsPart { BowlerId = source.BowlerId, TournamentPrizeMoney = 0m, SideFundMoney = source.IsScholarship ? 0m : source.Amount, SeriesPayouts = 0m }))
            .Concat(PayoutSources(window)
                .Select(source => new EarningsPart { BowlerId = source.BowlerId, TournamentPrizeMoney = 0m, SideFundMoney = 0m, SeriesPayouts = source.Amount }));

        return parts
            .GroupBy(part => part.BowlerId)
            .Select(bowlerParts => new
            {
                BowlerId = bowlerParts.Key,
                TournamentPrizeMoney = bowlerParts.Sum(part => part.TournamentPrizeMoney) + bowlerParts.Sum(part => part.SideFundMoney),
                SeriesPayouts = bowlerParts.Sum(part => part.SeriesPayouts),
            })
            .Join(
                appDbContext.Bowlers.AsNoTracking(),
                total => total.BowlerId,
                bowler => bowler.Id,
                (total, bowler) => new
                {
                    total.BowlerId,
                    bowler.Name,
                    Country = bowler.Address != null ? bowler.Address.Country : null,
                    total.TournamentPrizeMoney,
                    total.SeriesPayouts,
                    // Copies YearlyEarningsTotal.Total.
                    Total = total.TournamentPrizeMoney + total.SeriesPayouts,
                    HasSsnOnFile = ssnBowlerIds.Contains(bowler.Id),
                    bowler.IsDeceased,
                    IsEighteenOrUnder = bowler.DateOfBirth != null && bowler.DateOfBirth > adultBornBy,
                    // Copies LeftOutRules (country not null and not US). No address is not left out. LeftOutRulesPinTests.
                    IsOutsideUnitedStates = bowler.Address != null && bowler.Address.Country != Country.UnitedStates,
                })
            .Select(row => new EarningsState
            {
                BowlerId = row.BowlerId,
                Name = row.Name,
                Country = row.Country,
                TournamentPrizeMoney = row.TournamentPrizeMoney,
                SeriesPayouts = row.SeriesPayouts,
                Total = row.Total,
                // Copies threshold?.IsMetBy(total) == true: total >= amount; no threshold row means everyone is under it.
                IsAtOrOverThreshold = hasThreshold && row.Total >= thresholdAmount,
                HasSsnOnFile = row.HasSsnOnFile,
                IsDeceased = row.IsDeceased,
                IsEighteenOrUnder = row.IsEighteenOrUnder,
                // Copies LeftOutRules.IsLeftOut.
                IsLeftOut = row.IsDeceased || row.IsOutsideUnitedStates,
            });
    }

    private IQueryable<TournamentSource> TournamentSources(TaxYearWindow window)
    {
        var start = window.Start;
        var end = window.End;

        return appDbContext.Tournaments.AsNoTracking()
            // Copies TournamentEarningsRules.Counts and TaxYearWindow.Contains.
            .Where(tournament =>
                (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
                && tournament.EndDate >= start
                && tournament.EndDate < end)
            .SelectMany(tournament => tournament.Results
                .Where(result => result.PrizeMoney > 0)
                .Select(result => new TournamentSource
                {
                    BowlerId = result.BowlerId,
                    TournamentId = tournament.Id,
                    TournamentName = tournament.Name,
                    EndDate = tournament.EndDate,
                    Place = result.Place,
                    Amount = result.PrizeMoney,
                    IsScholarship = result.IsScholarship,
                }));
    }

    private IQueryable<SidePrizeSource> SidePrizeSources(TaxYearWindow window)
    {
        var start = window.Start;
        var end = window.End;

        var prizes = appDbContext.TournamentPrizeLists.AsNoTracking()
            .SelectMany(list => list.SidePrizes
                // The domain decides what counts, so no kind or tournament type is read here.
                .Where(prize => prize.CountsAsEarnings && prize.Amount > 0)
                .Select(prize => new { list.TournamentId, prize.BowlerId, prize.Kind, prize.Amount, prize.IsScholarship }));

        // Copies TournamentEarningsRules.Counts and TaxYearWindow.Contains.
        var tournaments = appDbContext.Tournaments.AsNoTracking()
            .Where(tournament =>
                (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
                && tournament.EndDate >= start
                && tournament.EndDate < end);

        return prizes.Join(tournaments, prize => prize.TournamentId, tournament => tournament.Id,
            (prize, tournament) => new SidePrizeSource
            {
                BowlerId = prize.BowlerId,
                TournamentId = tournament.Id,
                TournamentName = tournament.Name,
                EndDate = tournament.EndDate,
                Kind = prize.Kind,
                Amount = prize.Amount!.Value,
                IsScholarship = prize.IsScholarship,
            });
    }

    private IQueryable<SideFundSource> SideFundSources(TaxYearWindow window)
    {
        var start = window.Start;
        var end = window.End;

        var wins = appDbContext.SidePrizeFunds.AsNoTracking()
            .SelectMany(fund => fund.Winners
                .Select(winner => new { fund.TournamentId, fund.Name, winner.BowlerId, winner.Amount, winner.IsScholarship }));

        // Copies TournamentEarningsRules.Counts and TaxYearWindow.Contains.
        var tournaments = appDbContext.Tournaments.AsNoTracking()
            .Where(tournament =>
                (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
                && tournament.EndDate >= start
                && tournament.EndDate < end);

        return wins.Join(tournaments, win => win.TournamentId, tournament => tournament.Id,
            (win, tournament) => new SideFundSource
            {
                BowlerId = win.BowlerId,
                TournamentId = tournament.Id,
                TournamentName = tournament.Name,
                EndDate = tournament.EndDate,
                FundName = win.Name,
                Amount = win.Amount,
                IsScholarship = win.IsScholarship,
            });
    }

    private IQueryable<PayoutSource> PayoutSources(TaxYearWindow window)
    {
        var start = window.Start;
        var end = window.End;

        var payouts = appDbContext.Series.AsNoTracking()
            .SelectMany(series => series.Payouts
                .Where(payout => payout.Amount > 0)
                .Select(payout => new { SeriesId = series.Id, payout.BowlerId, payout.Position, payout.Amount }));

        var tournaments = appDbContext.Tournaments.AsNoTracking();
        var dating = SeriesPayoutDating.Rows(
            SeriesPayoutDating.InWindow(appDbContext.Series.AsNoTracking(), tournaments, window), tournaments);

        return payouts
            .Join(dating, payout => payout.SeriesId, series => series.SeriesId, (payout, series) => new PayoutSource
            {
                BowlerId = payout.BowlerId,
                SeriesId = series.SeriesId,
                SeriesName = series.SeriesName,
                Position = payout.Position,
                Amount = payout.Amount,
                // Copies SeriesPayoutSettlement.PayoutDate. Unknown date (no Placement stage, or its tournament Cancelled):
                // FallbackDate = Finale date, else latest stage end date. Otherwise SeriesPayoutRules.SettledBy:
                // position <= FinalistCount is the Finale step (a null count compares false, as `?? 0` does).
                PayoutDate = !series.HasPlacementStage || series.PlacementTournamentCancelled
                    ? series.FinaleDate ?? series.LatestStageEndDate
                    : payout.Position <= series.FinalistCount
                        ? series.FinaleDate
                        : series.PlacementTournamentEndDate,
            })
            // Copies TaxYearWindow.Contains; a null date falls out.
            .Where(source => source.PayoutDate >= start && source.PayoutDate < end);
    }

    // Query-only shapes. Member-init types so EF can compose over them (as BowlerAddressState).
    private sealed record EarningsPart
    {
        public required BowlerId BowlerId { get; init; }
        public required decimal TournamentPrizeMoney { get; init; }
        public required decimal SideFundMoney { get; init; }
        public required decimal SeriesPayouts { get; init; }
    }

    private sealed record EarningsState
    {
        public required BowlerId BowlerId { get; init; }
        public required Name Name { get; init; }
        public required Country? Country { get; init; }
        public required decimal TournamentPrizeMoney { get; init; }
        public required decimal SeriesPayouts { get; init; }
        public required decimal Total { get; init; }
        public required bool IsAtOrOverThreshold { get; init; }
        public required bool HasSsnOnFile { get; init; }
        public required bool IsDeceased { get; init; }
        public required bool IsEighteenOrUnder { get; init; }
        public required bool IsLeftOut { get; init; }
    }

    private sealed record TournamentSource
    {
        public required BowlerId BowlerId { get; init; }
        public required TournamentId TournamentId { get; init; }
        public required string TournamentName { get; init; }
        public required DateOnly EndDate { get; init; }
        public required int Place { get; init; }
        public required decimal Amount { get; init; }
        public required bool IsScholarship { get; init; }
    }

    private sealed record SidePrizeSource
    {
        public required BowlerId BowlerId { get; init; }
        public required TournamentId TournamentId { get; init; }
        public required string TournamentName { get; init; }
        public required DateOnly EndDate { get; init; }
        public required SidePrizeKind Kind { get; init; }
        public required decimal Amount { get; init; }
        public required bool IsScholarship { get; init; }
    }

    private sealed record SideFundSource
    {
        public required BowlerId BowlerId { get; init; }
        public required TournamentId TournamentId { get; init; }
        public required string TournamentName { get; init; }
        public required DateOnly EndDate { get; init; }
        public required string FundName { get; init; }
        public required decimal Amount { get; init; }
        public required bool IsScholarship { get; init; }
    }

    private sealed record PayoutSource
    {
        public required BowlerId BowlerId { get; init; }
        public required SeriesId SeriesId { get; init; }
        public required string SeriesName { get; init; }
        public required int Position { get; init; }
        public required decimal Amount { get; init; }
        public required DateOnly? PayoutDate { get; init; }
    }
}