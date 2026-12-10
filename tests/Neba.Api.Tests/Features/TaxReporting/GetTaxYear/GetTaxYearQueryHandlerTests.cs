using Microsoft.Extensions.Time.Testing;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.GetTaxYear;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxYear;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class GetTaxYearQueryHandlerTests(AppDbContextFixture fixture)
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

    private static readonly FakeTimeProvider Now = new(new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero));

    [Fact(DisplayName = "HandleAsync should return the threshold, counts and total")]
    public async Task HandleAsync_ShouldReturnThresholdCountsAndTotal()
    {
        // Arrange
        await SeedTwoEarnersAsync();
        await using var db = fixture.CreateDbContext();
        var handler = new GetTaxYearQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)), Now);

        // Act
        var dto = await handler.HandleAsync(new GetTaxYearQuery { Year = 2026 }, TestContext.Current.CancellationToken);

        // Assert
        dto.Year.ShouldBe(2026);
        dto.ThresholdAmount.ShouldBe(2_000m);
        dto.IsCurrent.ShouldBeTrue();
        dto.EarnerCount.ShouldBe(2);
        dto.AtOrOverCount.ShouldBe(1);
        dto.AtOrOverWithoutSsnCount.ShouldBe(1);
        dto.LeftOutCount.ShouldBe(0);
        dto.TotalEarnings.ShouldBe(2_600m);
    }

    [Fact(DisplayName = "HandleAsync should return zeros and a null threshold for an unseeded year")]
    public async Task HandleAsync_ShouldReturnZerosForUnseededYear()
    {
        // Arrange
        await using var db = fixture.CreateDbContext();
        var handler = new GetTaxYearQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)), Now);

        // Act
        var dto = await handler.HandleAsync(new GetTaxYearQuery { Year = 2024 }, TestContext.Current.CancellationToken);

        // Assert
        dto.ThresholdAmount.ShouldBeNull();
        dto.IsCurrent.ShouldBeFalse();
        dto.EarnerCount.ShouldBe(0);
        dto.AtOrOverCount.ShouldBe(0);
        dto.AtOrOverWithoutSsnCount.ShouldBe(0);
        dto.LeftOutCount.ShouldBe(0);
        dto.TotalEarnings.ShouldBe(0m);
    }
}
