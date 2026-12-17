using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.TaxReporting;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class YearlyEarningsReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const int Year = 2026;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    // A, B, C living US bowlers; D deceased. A and D have an SSN on file.
    private async Task<Dictionary<string, BowlerId>> SeedFourBowlersAsync(CancellationToken ct)
    {
        var us = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var bowlers = new Dictionary<string, Bowler>
        {
            ["A"] = BowlerFactory.Create(address: us),
            ["B"] = BowlerFactory.Create(address: us),
            ["C"] = BowlerFactory.Create(address: us),
            ["D"] = BowlerFactory.Create(address: us, isDeceased: true)
        };
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2026, 6, 6),
            endDate: new DateOnly(2026, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Completed,
            results:
            [
                TournamentResultFactory.Create(bowlerId: bowlers["D"].Id, place: 1, prizeMoney: 3_000m),
                TournamentResultFactory.Create(bowlerId: bowlers["A"].Id, place: 2, prizeMoney: 2_500m),
                TournamentResultFactory.Create(bowlerId: bowlers["B"].Id, place: 3, prizeMoney: 2_000m),
                TournamentResultFactory.Create(bowlerId: bowlers["C"].Id, place: 4, prizeMoney: 1_999.99m)
            ]);

        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        db.Bowlers.AddRange(bowlers.Values);
        db.Set<BowlerSsn>().AddRange(
            BowlerSsnFactory.Create(bowlers["A"].Id, "923456781"),
            BowlerSsnFactory.Create(bowlers["D"].Id, "923456782"));
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync(ct);

        return bowlers.ToDictionary(pair => pair.Key, pair => pair.Value.Id);
    }

    [Fact(DisplayName = "The prize source should list bowlers at or over the threshold and not left out")]
    public async Task ListReportableAsync_ShouldReturnAtOrOver()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var ids = await SeedFourBowlersAsync(ct);
        await using var db = fixture.CreateDbContext();
        var source = new PrizeAmountSource(new YearlyEarningsReader(db, new SsnOnFile(db)));

        // Act
        var amounts = await source.ListReportableAsync(2026, ct);

        // Assert
        amounts.Select(amount => (amount.BowlerId, amount.Amount, amount.HasSsnOnFile)).ShouldBe(
            [(ids["A"], 2_500m, true), (ids["B"], 2_000m, false)], ignoreOrder: true);
    }

    [Fact(DisplayName = "The prize source should split those at or over the threshold into reportable and left out")]
    public async Task ListAtOrOverAsync_ShouldSplitReportableAndLeftOut()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var ids = await SeedFourBowlersAsync(ct);
        await using var db = fixture.CreateDbContext();
        var source = new PrizeAmountSource(new YearlyEarningsReader(db, new SsnOnFile(db)));

        // Act
        var amounts = await source.ListAtOrOverAsync(2026, ct);

        // Assert
        amounts.Reportable.Select(amount => amount.BowlerId).ShouldBe([ids["A"], ids["B"]], ignoreOrder: true);
        amounts.LeftOut.Select(amount => (amount.BowlerId, amount.Amount)).ShouldBe([(ids["D"], 3_000m)]);
    }

    [Theory(DisplayName = "ListAsync should return the rows whose TIN label is the one asked for")]
    [InlineData("noSsn", "B,C", TestDisplayName = "No SSN")]
    [InlineData("unverified", "D", TestDisplayName = "Unverified")]
    [InlineData("failed", "A", TestDisplayName = "Failed")]
    [InlineData("verified", "", TestDisplayName = "Verified")]
    public async Task ListAsync_ShouldFilterByTinStatus(string tinStatus, string expectedLabels)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var ids = await SeedFourBowlersAsync(ct);
        await using (var seed = fixture.CreateDbContext())
        {
            seed.BowlerTaxProfiles.Add(BowlerTaxProfileFactory.CreateFailed(ids["A"]));
            await seed.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        ArgumentNullException.ThrowIfNull(expectedLabels);
        var page = await reader.ListAsync(
            2026, await reader.ReadThresholdAsync(2026, ct), YearlyEarningsFilter.All, tinStatus,
            new PageQuery { Page = 1, PageSize = 10 }, ct);

        // Assert
        var expected = expectedLabels.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(label => ids[label]).ToList();
        page.Items.Select(row => row.BowlerId).ShouldBe(expected);
        page.TotalItems.ShouldBe(expected.Count);
    }

    [Theory(DisplayName = "ListAsync should return the bowlers each filter selects, highest total first")]
    [InlineData("all", "D,A,B,C", TestDisplayName = "All with earnings includes the left-out bowler")]
    [InlineData("atOrOver", "A,B", TestDisplayName = "At or over: exactly the threshold counts; left out excluded")]
    [InlineData("atOrOverNoSsn", "B", TestDisplayName = "At or over with no SSN")]
    [InlineData("leftOut", "D", TestDisplayName = "Left out")]
    public async Task ListAsync_ShouldApplyFilter(string filterName, string expectedLabels)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(expectedLabels);
        var ct = TestContext.Current.CancellationToken;
        var ids = await SeedFourBowlersAsync(ct);
        var threshold = TaxReportingThresholdFactory.Create(taxYear: Year, amount: 2_000m);
        var filter = YearlyEarningsFilter.FromName(filterName);
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var page = await reader.ListAsync(
            Year, threshold, filter, null, new PageQuery { Page = 1, PageSize = 25 }, ct);

        // Assert
        var expected = expectedLabels.Split(',').Select(label => ids[label]).ToList();
        page.Items.Select(row => row.BowlerId).ShouldBe(expected);
        page.TotalItems.ShouldBe(expected.Count);
    }

    [Fact(DisplayName = "ListAsync should send a COUNT and then one page command that totals in SQL with UNION ALL, GROUP BY and LIMIT")]
    public async Task ListAsync_ShouldTotalInSql()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedFourBowlersAsync(ct);
        var threshold = TaxReportingThresholdFactory.Create(taxYear: Year, amount: 2_000m);
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var page = await reader.ListAsync(
            Year, threshold, YearlyEarningsFilter.All, null, new PageQuery { Page = 1, PageSize = 2 }, ct);

        // Assert
        page.Items.Count.ShouldBe(2);
        page.TotalItems.ShouldBe(4);
        capture.Commands.Count.ShouldBe(2);
        var pageCommand = capture.Commands.Where(sql => sql.Contains("LIMIT", StringComparison.OrdinalIgnoreCase)).ShouldHaveSingleItem();
        pageCommand.ShouldContain("UNION ALL", Case.Insensitive);
        pageCommand.ShouldContain("GROUP BY", Case.Insensitive);
    }

    [Fact(DisplayName = "SummarizeAsync should send one grouped command")]
    public async Task SummarizeAsync_ShouldSendOneGroupedCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedFourBowlersAsync(ct);
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var summary = await reader.SummarizeAsync(Year, TaxReportingThresholdFactory.Create(taxYear: Year, amount: 2_000m), ct);

        // Assert
        summary.EarnerCount.ShouldBe(4);
        capture.Commands.ShouldHaveSingleItem().ShouldContain("GROUP BY", Case.Insensitive);
    }
}