using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting.ListYearlyEarnings;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class ListYearlyEarningsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task<(Bowler Over, Bowler Under)> SeedTwoEarnersAsync()
    {
        var us = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var over = BowlerFactory.Create(address: us);
        var under = BowlerFactory.Create(address: us);
        var season = TaxReportingSeed.WideSeason();
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2026, 6, 6),
            endDate: new DateOnly(2026, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Completed,
            results:
            [
                TournamentResultFactory.Create(bowlerId: over.Id, place: 1, prizeMoney: 2_500m),
                TournamentResultFactory.Create(bowlerId: under.Id, place: 2, prizeMoney: 100m)
            ]);

        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        db.Bowlers.AddRange(over, under);
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return (over, under);
    }

    [Fact(DisplayName = "HandleAsync should give each row its TIN status and difference flag")]
    public async Task HandleAsync_ShouldReturnTinStatus()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (over, under) = await SeedTwoEarnersAsync();
        await using (var seed = fixture.CreateDbContext())
        {
            var profile = BowlerTaxProfileFactory.CreateWebsiteOwned(over.Id);
            profile.RecordDifference(OwnedField.LastName, BowlerTaxProfileFactory.ValidAt);
            seed.BowlerTaxProfiles.Add(profile);
            await seed.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();
        var handler = new ListYearlyEarningsQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)), db);

        // Act
        var page = await handler.HandleAsync(
            new ListYearlyEarningsQuery { Year = 2026, Filter = YearlyEarningsFilter.All, Page = 1, PageSize = 10 }, ct);

        // Assert
        var first = page.Items.Single(item => item.BowlerId == over.Id);
        first.TinStatus.ShouldBe(TinStatusValues.Verified);
        first.DiffersFromSoftware.ShouldBeTrue();
        var second = page.Items.Single(item => item.BowlerId == under.Id);
        second.TinStatus.ShouldBe(TinStatusValues.NoSsn);
        second.DiffersFromSoftware.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should return the reader's page")]
    public async Task HandleAsync_ShouldReturnTheReadersPage()
    {
        // Arrange
        var (over, under) = await SeedTwoEarnersAsync();
        await using var db = fixture.CreateDbContext();
        var handler = new ListYearlyEarningsQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)), db);

        // Act
        var page = await handler.HandleAsync(
            new ListYearlyEarningsQuery { Year = 2026, Filter = YearlyEarningsFilter.All, Page = 1, PageSize = 10 },
            TestContext.Current.CancellationToken);

        // Assert
        page.TotalItems.ShouldBe(2);
        page.Items.Select(item => item.BowlerId).ShouldBe([over.Id, under.Id]);
        page.Items.First().Total.ShouldBe(2_500m);
        page.Items.First().TournamentPrizeMoney.ShouldBe(2_500m);
        page.Items.First().SeriesPayouts.ShouldBe(0m);
        page.Items.First().IsAtOrOverThreshold.ShouldBeTrue();
        page.Items.First().HasSsnOnFile.ShouldBeFalse();
        page.Items.First().LeftOutReasons.ShouldBeEmpty();
        page.Items.Last().IsAtOrOverThreshold.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should apply the filter and map the name and left-out reasons")]
    public async Task HandleAsync_ShouldApplyFilterAndMapReasons()
    {
        // Arrange
        await SeedTwoEarnersAsync();
        var ct = TestContext.Current.CancellationToken;
        var deceased = BowlerFactory.Create(
            address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates), isDeceased: true);
        var season = TaxReportingSeed.WideSeason();
        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        db.Bowlers.Add(deceased);
        db.Tournaments.Add(TournamentFactory.Create(
            startDate: new DateOnly(2026, 7, 4),
            endDate: new DateOnly(2026, 7, 4),
            seasonId: season.Id,
            status: TournamentStatus.Completed,
            results: [TournamentResultFactory.Create(bowlerId: deceased.Id, place: 1, prizeMoney: 50m)]));
        await db.SaveChangesAsync(ct);
        var handler = new ListYearlyEarningsQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)), db);

        // Act
        var page = await handler.HandleAsync(
            new ListYearlyEarningsQuery { Year = 2026, Filter = YearlyEarningsFilter.LeftOut, Page = 1, PageSize = 10 }, ct);

        // Assert
        var item = page.Items.ShouldHaveSingleItem();
        item.BowlerId.ShouldBe(deceased.Id);
        item.Name.ShouldBe(deceased.Name);
        item.LeftOutReasons.ShouldBe([LeftOutReasonValues.Deceased]);
    }
}