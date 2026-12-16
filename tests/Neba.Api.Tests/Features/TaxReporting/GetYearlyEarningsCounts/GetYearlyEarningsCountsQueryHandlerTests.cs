using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting.GetYearlyEarningsCounts;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class GetYearlyEarningsCountsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    // Five earners: three at or over (one with no SSN) and two deceased, so every count differs.
    private async Task SeedEarnersAsync()
    {
        var us = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        Bowler[] bowlers =
        [
            BowlerFactory.Create(address: us),
            BowlerFactory.Create(address: us),
            BowlerFactory.Create(address: us),
            BowlerFactory.Create(address: us, isDeceased: true),
            BowlerFactory.Create(address: us, isDeceased: true)
        ];
        decimal[] prizes = [2_500m, 2_400m, 2_300m, 100m, 50m];
        var season = TaxReportingSeed.WideSeason();
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2026, 6, 6),
            endDate: new DateOnly(2026, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Completed,
            results: [.. bowlers.Select((bowler, i) => TournamentResultFactory.Create(bowlerId: bowler.Id, place: i + 1, prizeMoney: prizes[i]))]);

        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        db.Bowlers.AddRange(bowlers);
        db.Tournaments.Add(tournament);
        db.Set<BowlerSsn>().AddRange(
            BowlerSsnFactory.Create(bowlers[0].Id, "923456781"),
            BowlerSsnFactory.Create(bowlers[1].Id, "923456782"));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "HandleAsync should return the earner, at-or-over, without-SSN and left-out counts")]
    public async Task HandleAsync_ShouldReturnEveryCount()
    {
        // Arrange
        await SeedEarnersAsync();
        await using var db = fixture.CreateDbContext();
        var handler = new GetYearlyEarningsCountsQueryHandler(
            new YearlyEarningsReader(db, new SsnOnFile(db)),
            new TinCheckCandidates(
                [new PrizeAmountSource(new YearlyEarningsReader(db, new SsnOnFile(db)))], db, TimeProvider.System));

        // Act
        var dto = await handler.HandleAsync(new GetYearlyEarningsCountsQuery { Year = 2026 }, TestContext.Current.CancellationToken);

        // Assert
        dto.Year.ShouldBe(2026);
        dto.EarnerCount.ShouldBe(5);
        dto.AtOrOverCount.ShouldBe(3);
        dto.AtOrOverWithoutSsnCount.ShouldBe(1);
        dto.LeftOutCount.ShouldBe(2);
        dto.TinCheckableCount.ShouldBe(2);
    }
}