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

    private async Task SeedTwoEarnersAsync()
    {
        var us = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var over = BowlerFactory.Create(address: us);
        var under = BowlerFactory.Create(address: us);
        var season = TaxReportingSeed.WideSeason();
        var tournament = TournamentFactory.Create(
            seasonId: season.Id,
            startDate: new DateOnly(2026, 6, 6),
            endDate: new DateOnly(2026, 6, 7),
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
    }

    [Fact(DisplayName = "HandleAsync should return the same counts as GetTaxYear")]
    public async Task HandleAsync_ShouldReturnTheSameCountsAsGetTaxYear()
    {
        // Arrange
        await SeedTwoEarnersAsync();
        await using var db = fixture.CreateDbContext();
        var handler = new GetYearlyEarningsCountsQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)));

        // Act
        var dto = await handler.HandleAsync(new GetYearlyEarningsCountsQuery { Year = 2026 }, TestContext.Current.CancellationToken);

        // Assert
        dto.Year.ShouldBe(2026);
        dto.EarnerCount.ShouldBe(2);
        dto.AtOrOverCount.ShouldBe(1);
        dto.AtOrOverWithoutSsnCount.ShouldBe(1);
        dto.LeftOutCount.ShouldBe(0);
    }
}
