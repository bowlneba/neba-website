using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting.GetBowlerYearlyEarnings;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class GetBowlerYearlyEarningsQueryHandlerTests(AppDbContextFixture fixture)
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

    [Fact(DisplayName = "HandleAsync should return TaxReporting.Bowler.NotFound for an unknown bowler")]
    public async Task HandleAsync_ShouldReturnNotFound_ForUnknownBowler()
    {
        // Arrange
        await using var db = fixture.CreateDbContext();
        var handler = new GetBowlerYearlyEarningsQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)));

        // Act
        var result = await handler.HandleAsync(
            new GetBowlerYearlyEarningsQuery { Year = 2026, BowlerId = BowlerId.New() }, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TaxReporting.Bowler.NotFound");
    }

    [Fact(DisplayName = "HandleAsync should return empty lists for a known bowler with no earnings")]
    public async Task HandleAsync_ShouldReturnEmptyLists_ForBowlerWithNoEarnings()
    {
        // Arrange
        var bowler = BowlerFactory.Create(address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates));
        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new GetBowlerYearlyEarningsQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)));

        // Act
        var result = await handler.HandleAsync(
            new GetBowlerYearlyEarningsQuery { Year = 2026, BowlerId = bowler.Id }, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.BowlerId.ShouldBe(bowler.Id);
        result.Value.Year.ShouldBe(2026);
        result.Value.Tournaments.ShouldBeEmpty();
        result.Value.SeriesPayouts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should map each tournament prize and Series payout")]
    public async Task HandleAsync_ShouldMapEachTournamentPrizeAndSeriesPayout()
    {
        // Arrange
        var (over, _) = await SeedTwoEarnersAsync();
        var season = TaxReportingSeed.WideSeason();
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Seasons.Add(season);
            await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var series = await TaxReportingSeed.SeedSeriesAsync(
            fixture, season, "Paying Series", new DateOnly(2026, 9, 5), null, 4, cancelPlacement: false,
            [(3, over.Id, 400m)], TestContext.Current.CancellationToken);
        await using var db = fixture.CreateDbContext();
        var handler = new GetBowlerYearlyEarningsQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)));

        // Act
        var result = await handler.HandleAsync(
            new GetBowlerYearlyEarningsQuery { Year = 2026, BowlerId = over.Id }, TestContext.Current.CancellationToken);

        // Assert
        var prize = result.Value.Tournaments.ShouldHaveSingleItem();
        prize.Amount.ShouldBe(2_500m);
        prize.Place.ShouldBe(1);
        prize.EndDate.ShouldBe(new DateOnly(2026, 6, 7));
        await using var check = fixture.CreateDbContext();
        var tournament = await check.Tournaments.SingleAsync(t => t.Id == prize.TournamentId, TestContext.Current.CancellationToken);
        prize.TournamentName.ShouldBe(tournament.Name);
        result.Value.Name.ShouldBe(over.Name);
        var payout = result.Value.SeriesPayouts.ShouldHaveSingleItem();
        payout.SeriesId.ShouldBe(series.Series.Id);
        payout.SeriesName.ShouldBe("Paying Series");
        payout.PayoutDate.ShouldBe(new DateOnly(2026, 9, 5));
        payout.Position.ShouldBe(3);
        payout.Amount.ShouldBe(400m);
    }

    [Fact(DisplayName = "HandleAsync should map each side prize fund win")]
    public async Task HandleAsync_ShouldMapSideFundWins()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (over, _) = await SeedTwoEarnersAsync();
        await using (var seed = fixture.CreateDbContext())
        {
            var tournamentId = await seed.Tournaments.Select(t => t.Id).SingleAsync(ct);
            var fund = SidePrizeFundFactory.Create(tournamentId);
            fund.ReplaceWinners(
                [SidePrizeFundWinnerDefinitionFactory.Create(over.Id, amount: 100m)],
                SidePrizeFundFactsFactory.Create(bowlers: new Dictionary<BowlerId, SidePrizeFundBowler>
                {
                    [over.Id] = SidePrizeFundBowlerFactory.Create()
                })).IsError.ShouldBeFalse();
            seed.SidePrizeFunds.Add(fund);
            await seed.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();
        var handler = new GetBowlerYearlyEarningsQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)));

        // Act
        var result = await handler.HandleAsync(
            new GetBowlerYearlyEarningsQuery { Year = 2026, BowlerId = over.Id }, ct);

        // Assert
        var win = result.Value.SideFundEarnings.ShouldHaveSingleItem();
        win.FundName.ShouldBe("Youth Prize Fund");
        win.Amount.ShouldBe(100m);
        win.EndDate.ShouldBe(new DateOnly(2026, 6, 7));
        win.IsScholarship.ShouldBeFalse();
    }
}