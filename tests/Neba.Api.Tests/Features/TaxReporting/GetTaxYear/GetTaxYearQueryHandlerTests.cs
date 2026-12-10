using Microsoft.Extensions.Time.Testing;

using Neba.Api.Features.Bowlers.Domain;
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

    private static readonly FakeTimeProvider Now = new(new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero));

    [Fact(DisplayName = "HandleAsync should return the threshold, counts and total")]
    public async Task HandleAsync_ShouldReturnThresholdCountsAndTotal()
    {
        // Arrange
        await SeedEarnersAsync();
        await using var db = fixture.CreateDbContext();
        var handler = new GetTaxYearQueryHandler(new YearlyEarningsReader(db, new SsnOnFile(db)), Now);

        // Act
        var dto = await handler.HandleAsync(new GetTaxYearQuery { Year = 2026 }, TestContext.Current.CancellationToken);

        // Assert
        dto.Year.ShouldBe(2026);
        dto.ThresholdAmount.ShouldBe(2_000m);
        dto.IsCurrent.ShouldBeTrue();
        dto.EarnerCount.ShouldBe(5);
        dto.AtOrOverCount.ShouldBe(3);
        dto.AtOrOverWithoutSsnCount.ShouldBe(1);
        dto.LeftOutCount.ShouldBe(2);
        dto.TotalEarnings.ShouldBe(7_350m);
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