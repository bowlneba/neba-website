using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;
using Neba.TestFactory.Tournaments;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class YearlyEarningsReaderSourcesTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const int Year = 2026;

    private static readonly PageQuery Everything = new() { Page = 1, PageSize = 100 };

    private Season _season = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _season = TaxReportingSeed.WideSeason();
        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(_season);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private static Bowler UsBowler(bool isDeceased = false)
        => BowlerFactory.Create(address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates), isDeceased: isDeceased);

    private async Task SaveBowlersAsync(params Bowler[] bowlers)
    {
        await using var db = fixture.CreateDbContext();
        db.Bowlers.AddRange(bowlers);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<Tournament> SaveTournamentAsync(
        string name, DateOnly endDate, TournamentStatus status, params (Bowler Bowler, decimal Prize)[] results)
    {
        var tournament = TournamentFactory.Create(
            name: name,
            startDate: endDate,
            endDate: endDate,
            seasonId: _season.Id,
            status: TournamentStatus.Completed,
            results: [.. results.Select((r, i) => TournamentResultFactory.Create(bowlerId: r.Bowler.Id, place: i + 1, prizeMoney: r.Prize))]);

        await using var db = fixture.CreateDbContext();
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        if (status != TournamentStatus.Completed)
        {
            await db.Database.ExecuteSqlRawAsync(
                "UPDATE app.tournaments SET status = {0} WHERE domain_id = {1}",
                [status.Value, tournament.Id.ToString()],
                TestContext.Current.CancellationToken);
        }

        return tournament;
    }

    private Task<PagedResult<YearlyEarningsRow>> ListAllAsync(int year, TaxReportingThreshold? threshold, YearlyEarningsFilter? filter = null)
    {
        var db = fixture.CreateDbContext();
        return new YearlyEarningsReader(db, new SsnOnFile(db))
            .ListAsync(year, threshold, filter ?? YearlyEarningsFilter.All, null, Everything, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "ListAsync should order by total, highest first, then by bowler id")]
    public async Task ListAsync_ShouldOrderByTotalThenBowlerId()
    {
        // Arrange
        Bowler[] bowlers = [UsBowler(), UsBowler(), UsBowler()];
        await SaveBowlersAsync(bowlers);
        await SaveTournamentAsync("Order Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed,
            (bowlers[0], 500m), (bowlers[1], 900m), (bowlers[2], 500m));

        // Act
        var page = await ListAllAsync(Year, threshold: null);

        // Assert
        var tied = new[] { bowlers[0].Id, bowlers[2].Id }.Order().ToList();
        page.Items.Select(row => row.BowlerId).ShouldBe([bowlers[1].Id, .. tied]);
    }

    [Fact(DisplayName = "ListAsync should report TotalItems for the whole filter, not the page")]
    public async Task ListAsync_ShouldReportTotalItemsForWholeFilter()
    {
        // Arrange
        Bowler[] bowlers = [UsBowler(), UsBowler(), UsBowler()];
        await SaveBowlersAsync(bowlers);
        await SaveTournamentAsync("Paging Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed,
            (bowlers[0], 300m), (bowlers[1], 200m), (bowlers[2], 100m));
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var page = await reader.ListAsync(Year, null, YearlyEarningsFilter.All, null, new PageQuery { Page = 2, PageSize = 2 }, TestContext.Current.CancellationToken);

        // Assert
        page.TotalItems.ShouldBe(3);
        page.Items.ShouldHaveSingleItem().BowlerId.ShouldBe(bowlers[2].Id);
    }

    [Fact(DisplayName = "ListAsync should count a tournament in the year of its end date")]
    public async Task ListAsync_ShouldCountTournamentInYearOfEndDate()
    {
        // Arrange
        var bowler = UsBowler();
        await SaveBowlersAsync(bowler);
        await SaveTournamentAsync("New Year's Eve Open", new DateOnly(2026, 12, 31), TournamentStatus.Completed, (bowler, 100m));
        await SaveTournamentAsync("New Year's Day Open", new DateOnly(2027, 1, 1), TournamentStatus.Completed, (bowler, 40m));

        // Act
        var in2026 = await ListAllAsync(2026, null);
        var in2027 = await ListAllAsync(2027, null);

        // Assert
        in2026.Items.ShouldHaveSingleItem().Earnings.TournamentPrizeMoney.ShouldBe(100m);
        in2027.Items.ShouldHaveSingleItem().Earnings.TournamentPrizeMoney.ShouldBe(40m);
    }

    [Fact(DisplayName = "A scholarship prize should count as zero, keep its bowler listed and stay in their sources")]
    public async Task Reader_ShouldExcludeScholarshipPrize()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            dateOfBirth: new DateOnly(2010, 3, 1),
            address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates));
        await SaveBowlersAsync(bowler);
        var tournament = await SaveTournamentAsync("Youth Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed, (bowler, 2_100m));
        await SaveTournamentAsync("Cash Open", new DateOnly(2026, 6, 7), TournamentStatus.Completed, (bowler, 50m));
        await using (var setup = fixture.CreateDbContext())
        {
            var stored = await setup.Tournaments
                .Include(t => t.Results)
                .SingleAsync(t => t.Id == tournament.Id, TestContext.Current.CancellationToken);
            stored.SetResultScholarship(bowler.Id, true, bowler.DateOfBirth).IsError.ShouldBeFalse();
            await setup.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));
        var threshold = await reader.ReadThresholdAsync(Year, TestContext.Current.CancellationToken);

        // Act
        var page = await ListAllAsync(Year, threshold);
        var atOrOver = await reader.ListAtOrOverAsync(Year, threshold, TestContext.Current.CancellationToken);
        var sources = await reader.ReadBowlerAsync(Year, bowler.Id, TestContext.Current.CancellationToken);

        // Assert
        var row = page.Items.ShouldHaveSingleItem();
        row.Earnings.TournamentPrizeMoney.ShouldBe(50m);
        row.IsAtOrOverThreshold.ShouldBeFalse();
        atOrOver.ShouldBeEmpty();
        var found = sources.ShouldNotBeNull();
        found.CanTakeScholarship.ShouldBeTrue();
        found.Tournaments.Select(t => (t.Amount, t.IsScholarship)).ShouldBe([(2_100m, true), (50m, false)]);
    }

    [Theory(DisplayName = "ListAsync should flag a bowler who is 18 or under on December 31 of the year")]
    [InlineData(2008, 1, 1, true, TestDisplayName = "Turned 18 during the year")]
    [InlineData(2007, 12, 31, false, TestDisplayName = "Turned 19 on December 31")]
    public async Task ListAsync_ShouldFlagEighteenOrUnder(int born, int month, int day, bool expected)
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            dateOfBirth: new DateOnly(born, month, day),
            address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates));
        await SaveBowlersAsync(bowler);
        await SaveTournamentAsync("Age Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed, (bowler, 100m));

        // Act
        var page = await ListAllAsync(Year, threshold: null);

        // Assert
        page.Items.ShouldHaveSingleItem().IsEighteenOrUnder.ShouldBe(expected);
    }

    [Theory(DisplayName = "ListAsync should count only Completed and Truncated tournaments")]
    [InlineData("Completed", true, TestDisplayName = "Completed")]
    [InlineData("Truncated", true, TestDisplayName = "Truncated")]
    [InlineData("Scheduled", false, TestDisplayName = "Scheduled")]
    [InlineData("Cancelled", false, TestDisplayName = "Cancelled")]
    public async Task ListAsync_ShouldCountOnlyCompletedAndTruncated(string statusName, bool counts)
    {
        // Arrange
        var bowler = UsBowler();
        await SaveBowlersAsync(bowler);
        await SaveTournamentAsync("Status Open", new DateOnly(2026, 5, 3), TournamentStatus.FromName(statusName), (bowler, 250m));

        // Act
        var page = await ListAllAsync(Year, null);

        // Assert
        page.Items.Count.ShouldBe(counts ? 1 : 0);
        TournamentEarningsRules.Counts(TournamentStatus.FromName(statusName)).ShouldBe(counts);
    }

    [Fact(DisplayName = "ListAsync should leave zero amounts out of the totals")]
    public async Task ListAsync_ShouldDropZeroAmounts()
    {
        // Arrange
        Bowler[] bowlers = [UsBowler(), UsBowler()];
        await SaveBowlersAsync(bowlers);
        await SaveTournamentAsync("Zero Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed, (bowlers[0], 100m), (bowlers[1], 0m));

        // Act
        var page = await ListAllAsync(Year, null);

        // Assert
        page.Items.ShouldHaveSingleItem().BowlerId.ShouldBe(bowlers[0].Id);
    }

    [Fact(DisplayName = "ListAsync should leave a bowler with only a zero Series payout out")]
    public async Task ListAsync_ShouldDropZeroSeriesPayouts()
    {
        // Arrange
        Bowler[] bowlers = [UsBowler(), UsBowler()];
        await SaveBowlersAsync(bowlers);
        await TaxReportingSeed.SeedSeriesAsync(
            fixture, _season, "Zero Series", new DateOnly(2026, 9, 5), null, 4, cancelPlacement: false,
            [(1, bowlers[0].Id, 100m), (2, bowlers[1].Id, 0m)], TestContext.Current.CancellationToken);

        // Act
        var page = await ListAllAsync(Year, null);

        // Assert
        page.Items.ShouldHaveSingleItem().BowlerId.ShouldBe(bowlers[0].Id);
    }

    [Fact(DisplayName = "ListAsync should treat everyone as under the threshold when the year has none")]
    public async Task ListAsync_ShouldTreatEveryoneAsUnder_WhenNoThreshold()
    {
        // Arrange
        var bowler = UsBowler();
        await SaveBowlersAsync(bowler);
        await SaveTournamentAsync("No Threshold Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed, (bowler, 9_999m));

        // Act
        var all = await ListAllAsync(Year, null);
        var atOrOver = await ListAllAsync(Year, null, YearlyEarningsFilter.AtOrOver);

        // Assert
        all.Items.ShouldHaveSingleItem().IsAtOrOverThreshold.ShouldBeFalse();
        atOrOver.Items.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ListAsync should mark HasSsnOnFile from bowler_ssns")]
    public async Task ListAsync_ShouldMarkHasSsnOnFile()
    {
        // Arrange
        Bowler[] bowlers = [UsBowler(), UsBowler()];
        await SaveBowlersAsync(bowlers);
        await SaveTournamentAsync("Ssn Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed, (bowlers[0], 300m), (bowlers[1], 200m));
        await using (var db = fixture.CreateDbContext())
        {
            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowlers[0].Id, "923456781"));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Act
        var page = await ListAllAsync(Year, null);

        // Assert
        page.Items.Single(row => row.BowlerId == bowlers[0].Id).HasSsnOnFile.ShouldBeTrue();
        page.Items.Single(row => row.BowlerId == bowlers[1].Id).HasSsnOnFile.ShouldBeFalse();
    }

    [Fact(DisplayName = "ListAsync should date Placement payouts by the Placement tournament's end date and Finale payouts by the Finale date, across December and January")]
    public async Task ListAsync_ShouldDateSeriesPayoutsByStep()
    {
        // Arrange - positions 1 to 4 are the Finale's (4 finalists); 5 and 6 come from the Placement Round.
        Bowler[] bowlers = [UsBowler(), UsBowler()];
        await SaveBowlersAsync(bowlers);
        await TaxReportingSeed.SeedSeriesAsync(
            fixture, _season, "December Series", new DateOnly(2026, 12, 13), new DateOnly(2027, 1, 9), 4, cancelPlacement: false,
            [(1, bowlers[0].Id, 800m), (5, bowlers[1].Id, 120m)], TestContext.Current.CancellationToken);

        // Act
        var in2026 = await ListAllAsync(2026, null);
        var in2027 = await ListAllAsync(2027, null);

        // Assert
        in2026.Items.ShouldHaveSingleItem().BowlerId.ShouldBe(bowlers[1].Id);
        in2026.Items.Single().Earnings.SeriesPayouts.ShouldBe(120m);
        in2027.Items.ShouldHaveSingleItem().BowlerId.ShouldBe(bowlers[0].Id);
        in2027.Items.Single().Earnings.SeriesPayouts.ShouldBe(800m);
    }

    [Theory(DisplayName = "ListAsync should place a Series with no Placement Round in its Finale year, else its latest stage's year")]
    [InlineData(true, "2027-01-09", 2027, TestDisplayName = "Cancelled Placement with a Finale: the Finale's year")]
    [InlineData(true, null, 2026, TestDisplayName = "Cancelled Placement, no Finale: the latest stage's year")]
    [InlineData(false, "2027-01-09", 2027, TestDisplayName = "No Placement Round with a Finale: the Finale's year")]
    [InlineData(false, null, 2026, TestDisplayName = "No Placement Round, no Finale: the latest stage's year")]
    public async Task ListAsync_ShouldPlaceSeriesWithoutUsablePlacement(bool cancel, string? finale, int expectedYear)
    {
        // Arrange
        var bowler = UsBowler();
        await SaveBowlersAsync(bowler);
        var seeded = await TaxReportingSeed.SeedSeriesAsync(
            fixture, _season, "Unusable Series", new DateOnly(2026, 11, 8), finale is null ? null : DateOnly.Parse(finale, System.Globalization.CultureInfo.InvariantCulture),
            4, cancelPlacement: cancel, [(1, bowler.Id, 300m)], TestContext.Current.CancellationToken);
        if (!cancel)
        {
            await TaxReportingSeed.RemovePlacementRoundAsync(fixture, seeded, TestContext.Current.CancellationToken);
        }

        // Act
        var inExpected = await ListAllAsync(expectedYear, null);
        var inOther = await ListAllAsync(expectedYear == 2026 ? 2027 : 2026, null);

        // Assert
        inExpected.Items.ShouldHaveSingleItem().Earnings.SeriesPayouts.ShouldBe(300m);
        inOther.Items.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The SQL payout year should equal the year of SeriesPayoutSettlement.PayoutDate on every date path")]
    public async Task PayoutSql_ShouldMatchSeriesPayoutSettlement()
    {
        // Arrange - one Series for each path: a Finale finalist, a Placement payout, a Cancelled Placement, no Finale, no Placement Round.
        var ct = TestContext.Current.CancellationToken;
        Bowler[] bowlers = [UsBowler(), UsBowler(), UsBowler(), UsBowler(), UsBowler()];
        await SaveBowlersAsync(bowlers);
        var finale = await TaxReportingSeed.SeedSeriesAsync(fixture, _season, "A Finale Series", new DateOnly(2026, 12, 13), new DateOnly(2027, 1, 9), 4, false,
            [(1, bowlers[0].Id, 100m), (6, bowlers[1].Id, 100m)], ct);
        var noFinale = await TaxReportingSeed.SeedSeriesAsync(fixture, _season, "B No Finale Series", new DateOnly(2026, 9, 5), null, 4, false,
            [(1, bowlers[2].Id, 100m)], ct);
        var cancelled = await TaxReportingSeed.SeedSeriesAsync(fixture, _season, "C Cancelled Series", new DateOnly(2026, 11, 8), new DateOnly(2027, 2, 6), 4, true,
            [(2, bowlers[3].Id, 100m)], ct);
        var noPlacement = await TaxReportingSeed.SeedSeriesAsync(fixture, _season, "D No Placement Series", new DateOnly(2026, 10, 3), new DateOnly(2027, 3, 6), 4, false,
            [(1, bowlers[4].Id, 100m)], ct);
        await TaxReportingSeed.RemovePlacementRoundAsync(fixture, noPlacement, ct);

        await using var db = fixture.CreateDbContext();
        var rows = await SeriesPayoutDating
            .Rows(db.Series.AsNoTracking(), db.Tournaments.AsNoTracking())
            .ToListAsync(ct);

        // Act - the dates the reader's SQL gives each payout, year by year.
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));
        var sqlYearByBowler = new Dictionary<BowlerId, int>();
        foreach (var year in new[] { 2026, 2027 })
        {
            var page = await reader.ListAsync(year, null, YearlyEarningsFilter.All, null, Everything, ct);
            foreach (var row in page.Items)
            {
                sqlYearByBowler[row.BowlerId] = year;
            }
        }

        // Assert
        var payouts = new (SeriesAggregate Series, int Position, BowlerId Bowler)[]
        {
            (finale.Series, 1, bowlers[0].Id), (finale.Series, 6, bowlers[1].Id),
            (noFinale.Series, 1, bowlers[2].Id), (cancelled.Series, 2, bowlers[3].Id),
            (noPlacement.Series, 1, bowlers[4].Id)
        };
        foreach (var (series, position, bowler) in payouts)
        {
            var row = rows.Single(r => r.SeriesId == series.Id);
            var facts = SeriesPayoutDating.ToFacts(row, [1, 2, 3, 4, 5, 6, 7, 8]);
            SeriesPayoutSettlement.PayoutDate(facts, position)!.Value.Year.ShouldBe(sqlYearByBowler[bowler]);
        }
    }

    [Fact(DisplayName = "SummarizeAsync should return the earner, at-or-over, without-SSN and left-out counts and the total")]
    public async Task SummarizeAsync_ShouldCountEveryGroup()
    {
        // Arrange - A over with an SSN, B over without, C under, D deceased and over.
        Bowler[] bowlers = [UsBowler(), UsBowler(), UsBowler(), UsBowler(isDeceased: true)];
        await SaveBowlersAsync(bowlers);
        await SaveTournamentAsync("Summary Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed,
            (bowlers[0], 3_000m), (bowlers[1], 2_000m), (bowlers[2], 1_999.99m), (bowlers[3], 2_500m));
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowlers[0].Id, "923456781"));
            await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var summary = await reader.SummarizeAsync(Year, TaxReportingThresholdFactory.Create(taxYear: Year, amount: 2_000m), TestContext.Current.CancellationToken);

        // Assert
        summary.EarnerCount.ShouldBe(4);
        summary.AtOrOverCount.ShouldBe(2);
        summary.AtOrOverWithoutSsnCount.ShouldBe(1);
        summary.LeftOutCount.ShouldBe(1);
        summary.TotalEarnings.ShouldBe(9_499.99m);
    }

    [Fact(DisplayName = "SummarizeAsync should return zeros for a year with no earnings")]
    public async Task SummarizeAsync_ShouldReturnZeros_WhenNobodyEarned()
    {
        // Arrange
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var summary = await reader.SummarizeAsync(2031, threshold: null, TestContext.Current.CancellationToken);

        // Assert
        summary.ShouldBe(YearlyEarningsOverview.None);
    }

    [Fact(DisplayName = "ReadBowlerAsync should return null for an unknown bowler")]
    public async Task ReadBowlerAsync_ShouldReturnNull_WhenBowlerUnknown()
    {
        // Arrange
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var result = await reader.ReadBowlerAsync(Year, BowlerId.New(), TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "ReadBowlerAsync should return empty lists for a known bowler with no earnings in the year")]
    public async Task ReadBowlerAsync_ShouldReturnEmptyLists_WhenNoEarnings()
    {
        // Arrange
        var bowler = UsBowler();
        await SaveBowlersAsync(bowler);
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var result = await reader.ReadBowlerAsync(Year, bowler.Id, TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        result.Tournaments.ShouldBeEmpty();
        result.SeriesPayouts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ReadBowlerAsync should list each tournament and Series payout with its date, place or position and amount")]
    public async Task ReadBowlerAsync_ShouldListEachSource()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        Bowler[] bowlers = [UsBowler(), UsBowler()];
        await SaveBowlersAsync(bowlers);
        var late = await SaveTournamentAsync("Late Open", new DateOnly(2026, 9, 6), TournamentStatus.Completed, (bowlers[1], 10m), (bowlers[0], 400m));
        var early = await SaveTournamentAsync("Early Open", new DateOnly(2026, 3, 1), TournamentStatus.Completed, (bowlers[0], 250m));
        await TaxReportingSeed.SeedSeriesAsync(
            fixture, _season, "Reader Series", new DateOnly(2026, 10, 4), null, 4, false, [(1, bowlers[0].Id, 150m)], ct);
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var result = await reader.ReadBowlerAsync(Year, bowlers[0].Id, ct);

        // Assert
        result.ShouldNotBeNull();
        result.Tournaments.Select(t => (t.TournamentId, t.EndDate, t.Place, t.Amount)).ShouldBe(
        [
            (early.Id, new DateOnly(2026, 3, 1), 1, 250m),
            (late.Id, new DateOnly(2026, 9, 6), 2, 400m)
        ]);
        var payout = result.SeriesPayouts.ShouldHaveSingleItem();
        payout.SeriesName.ShouldBe("Reader Series");
        payout.PayoutDate.ShouldBe(new DateOnly(2026, 10, 4));
        payout.Position.ShouldBe(1);
        payout.Amount.ShouldBe(150m);
    }

    [Fact(DisplayName = "ListYearsAsync should list 2026 onward with a tournament or Finale, plus the current year, and leave out 2025")]
    public async Task ListYearsAsync_ShouldListYearsFromFirstListedYear()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = UsBowler();
        await SaveBowlersAsync(bowler);
        await SaveTournamentAsync("Old Open", new DateOnly(2025, 6, 7), TournamentStatus.Completed, (bowler, 10m));
        await SaveTournamentAsync("Current Open", new DateOnly(2026, 6, 7), TournamentStatus.Completed, (bowler, 10m));
        await TaxReportingSeed.SeedSeriesAsync(fixture, _season, "Finale Series", new DateOnly(2026, 12, 13), new DateOnly(2027, 1, 9), 4, false, [], ct);
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var years = await reader.ListYearsAsync(currentYear: 2028, ct);

        // Assert
        years.Select(y => y.Year).ShouldBe([2028, 2027, 2026]);
        years.Single(y => y.Year == 2026).ThresholdAmount.ShouldBe(2_000m);
        years.Single(y => y.Year == 2027).ThresholdAmount.ShouldBeNull();
    }

    [Theory(DisplayName = "ReadThresholdAsync should return the seeded amount, or null for an unseeded year")]
    [InlineData(2026, 2000, TestDisplayName = "2026 is seeded at 2000")]
    [InlineData(2024, null, TestDisplayName = "2024 has no row")]
    public async Task ReadThresholdAsync_ShouldReturnSeededAmountOrNull(int year, int? expected)
    {
        // Arrange
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var threshold = await reader.ReadThresholdAsync(year, TestContext.Current.CancellationToken);

        // Assert
        threshold?.Amount.ShouldBe((decimal)expected!.Value);
        (threshold is null).ShouldBe(expected is null);
    }

    private async Task SaveSidePrizesAsync(Tournament tournament, params SidePrizeDefinition[] prizes)
    {
        var list = TournamentPrizeListFactory.CreateSaved(
            prizes, tournament.Id, highSideCutTotal: prizes.Any(p => p.Kind == SidePrizeKind.HighSideCut) ? 50m : null);
        await using var db = fixture.CreateDbContext();
        db.Add(list);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "ListAsync should add high side cut cash, and nothing for a ball or the high qualifier")]
    public async Task ListAsync_ShouldCountOnlySidePrizesThatCount()
    {
        // Arrange
        var bowler = UsBowler();
        await SaveBowlersAsync(bowler);
        var tournament = await SaveTournamentAsync(
            "Side Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed, (bowler, 300m));
        await SaveSidePrizesAsync(tournament,
            SidePrizeDefinitionFactory.Create(bowlerId: bowler.Id),
            SidePrizeDefinitionFactory.HighSideCut(bowler.Id),
            SidePrizeDefinitionFactory.Ball(bowler.Id));

        // Act
        var page = await ListAllAsync(Year, threshold: null);

        // Assert
        page.Items.ShouldHaveSingleItem().Earnings.TournamentPrizeMoney.ShouldBe(350m);
    }

    [Theory(DisplayName = "Side prize cash should follow the tournament's year and status")]
    [InlineData(2026, "Completed", 1, TestDisplayName = "2026, Completed")]
    [InlineData(2027, "Completed", 0, TestDisplayName = "2027, Completed")]
    [InlineData(2026, "Cancelled", 0, TestDisplayName = "2026, Cancelled")]
    public async Task ListAsync_ShouldFollowYearAndStatus(int year, string status, int earners)
    {
        // Arrange
        var bowler = UsBowler();
        await SaveBowlersAsync(bowler);
        var tournament = await SaveTournamentAsync(
            "Side Open", new DateOnly(2026, 5, 3), TournamentStatus.FromName(status));
        await SaveSidePrizesAsync(tournament, SidePrizeDefinitionFactory.HighSideCut(bowler.Id));

        // Act
        var page = await ListAllAsync(year, threshold: null);

        // Assert
        page.Items.Count.ShouldBe(earners);
    }

    [Fact(DisplayName = "A scholarship side prize should count as zero, keep its bowler listed and show in their sources")]
    public async Task ReadBowlerAsync_ShouldListScholarshipSidePrize()
    {
        // Arrange
        var bowler = BowlerFactory.Create(dateOfBirth: new DateOnly(2012, 1, 1));
        await SaveBowlersAsync(bowler);
        var tournament = await SaveTournamentAsync("Youth Side Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed);
        var list = TournamentPrizeListFactory.Create(tournament.Id);
        list.ReplaceSidePrizes(
            [SidePrizeDefinitionFactory.HighSideCut(bowler.Id, isScholarship: true)],
            50m,
            SidePrizeFactsFactory.Create(
                bowlerIds: new HashSet<BowlerId> { bowler.Id },
                datesOfBirth: new Dictionary<BowlerId, DateOnly?> { [bowler.Id] = bowler.DateOfBirth }),
            TournamentPrizeListFactory.ValidSavedAtUtc).IsError.ShouldBeFalse();
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Add(list);
            await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var page = await ListAllAsync(Year, threshold: null);
        var earnings = await new YearlyEarningsReader(db, new SsnOnFile(db))
            .ReadBowlerAsync(Year, bowler.Id, TestContext.Current.CancellationToken);

        // Assert
        page.Items.ShouldHaveSingleItem().Earnings.TournamentPrizeMoney.ShouldBe(0m);
        var prize = earnings!.SidePrizes.ShouldHaveSingleItem();
        prize.Amount.ShouldBe(50m);
        prize.IsScholarship.ShouldBeTrue();
        prize.Kind.ShouldBe(SidePrizeKind.HighSideCut);
    }

    private async Task SaveSideFundAsync(
        Tournament tournament, Bowler bowler, decimal amount, bool isScholarship = false, string name = "Youth Prize Fund")
    {
        var fund = SidePrizeFundFactory.Create(tournament.Id, name, nebaMoney: amount);
        var facts = SidePrizeFundFactsFactory.Create(bowlers: new Dictionary<BowlerId, SidePrizeFundBowler>
        {
            [bowler.Id] = SidePrizeFundBowlerFactory.Create()
        });
        fund.ReplaceWinners(
            [SidePrizeFundWinnerDefinitionFactory.Create(bowler.Id, amount: amount, isScholarship: isScholarship)], facts)
            .IsError.ShouldBeFalse();

        await using var db = fixture.CreateDbContext();
        db.SidePrizeFunds.Add(fund);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "One bowler's result prize, side prize, fund prize and Series payout should all add up")]
    public async Task ListAsync_ShouldAddFundMoneyToTheOtherSources()
    {
        // Arrange
        var bowler = UsBowler();
        await SaveBowlersAsync(bowler);
        var tournament = await SaveTournamentAsync(
            "Fund Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed, (bowler, 300m));
        await SaveSidePrizesAsync(tournament, SidePrizeDefinitionFactory.HighSideCut(bowler.Id));
        // Above what a result or side prize column can hold.
        await SaveSideFundAsync(tournament, bowler, 12_000.50m);
        await TaxReportingSeed.SeedSeriesAsync(
            fixture, _season, "Fund Series", new DateOnly(2026, 9, 5), null, 4, cancelPlacement: false,
            [(1, bowler.Id, 400m)], TestContext.Current.CancellationToken);

        // Act
        var page = await ListAllAsync(Year, threshold: null);

        // Assert
        var row = page.Items.ShouldHaveSingleItem();
        row.Earnings.TournamentPrizeMoney.ShouldBe(12_350.50m);
        row.Earnings.SeriesPayouts.ShouldBe(400m);
    }

    [Theory(DisplayName = "Side fund cash should follow the tournament's year and status")]
    [InlineData(2026, "Completed", 1, TestDisplayName = "2026, Completed")]
    [InlineData(2027, "Completed", 0, TestDisplayName = "2027, Completed")]
    [InlineData(2026, "Cancelled", 0, TestDisplayName = "2026, Cancelled")]
    public async Task ListAsync_ShouldFollowYearAndStatus_ForSideFunds(int year, string status, int earners)
    {
        // Arrange
        var bowler = UsBowler();
        await SaveBowlersAsync(bowler);
        var tournament = await SaveTournamentAsync(
            "Fund Open", new DateOnly(2026, 5, 3), TournamentStatus.FromName(status));
        await SaveSideFundAsync(tournament, bowler, 100m);

        // Act
        var page = await ListAllAsync(year, threshold: null);

        // Assert
        page.Items.Count.ShouldBe(earners);
    }

    [Fact(DisplayName = "A scholarship fund win should count as zero, keep its bowler listed and show in their sources")]
    public async Task ReadBowlerAsync_ShouldListScholarshipFundWin()
    {
        // Arrange
        var bowler = BowlerFactory.Create(dateOfBirth: new DateOnly(2012, 1, 1));
        await SaveBowlersAsync(bowler);
        var tournament = await SaveTournamentAsync("Youth Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed);
        await SaveSideFundAsync(tournament, bowler, 80m, isScholarship: true);
        await using var db = fixture.CreateDbContext();

        // Act
        var page = await ListAllAsync(Year, threshold: null);
        var earnings = await new YearlyEarningsReader(db, new SsnOnFile(db))
            .ReadBowlerAsync(Year, bowler.Id, TestContext.Current.CancellationToken);

        // Assert
        page.Items.ShouldHaveSingleItem().Earnings.TournamentPrizeMoney.ShouldBe(0m);
        var win = earnings!.SideFunds.ShouldHaveSingleItem();
        win.FundName.ShouldBe("Youth Prize Fund");
        win.Amount.ShouldBe(80m);
        win.IsScholarship.ShouldBeTrue();
    }
}