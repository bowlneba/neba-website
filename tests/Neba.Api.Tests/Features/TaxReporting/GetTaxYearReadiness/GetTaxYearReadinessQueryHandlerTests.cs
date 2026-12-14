using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxYearReadiness;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class GetTaxYearReadinessQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "HandleAsync should map a skipped row's check and detail, including its Amount")]
    public async Task HandleAsync_ShouldMapSkippedRowCheck()
    {
        // Arrange
        var season = TaxReportingSeed.WideSeason();
        var tournament = TournamentFactory.Create(
            name: "Skipping Open",
            startDate: new DateOnly(2026, 6, 7),
            endDate: new DateOnly(2026, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Completed,
            resultsRecordedAt: new DateTimeOffset(2026, 6, 8, 0, 0, 0, TimeSpan.Zero),
            skippedResults: [SkippedResultDefinitionFactory.Create(legacyBowlerId: 300_001, softwarePrizeMoney: 250m)]);
        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new GetTaxYearReadinessQueryHandler(new TaxYearReadinessReader(db, [new PrizeAmountSource(new YearlyEarningsReader(db, new SsnOnFile(db)))]));

        // Act
        var dto = await handler.HandleAsync(new GetTaxYearReadinessQuery { Year = 2026 }, TestContext.Current.CancellationToken);

        // Assert
        dto.Year.ShouldBe(2026);
        dto.IsReady.ShouldBeFalse();
        var check = dto.Checks.ShouldHaveSingleItem();
        check.Kind.ShouldBe(ReadinessCheckKindValues.SkippedResultRows);
        check.IsWarning.ShouldBeFalse();
        check.Message.ShouldNotBeNullOrWhiteSpace();
        check.SubjectId.ShouldBe(tournament.Id.Value.ToString());
        check.SubjectName.ShouldBe("Skipping Open");
        var detail = check.Details.ShouldHaveSingleItem();
        detail.LegacyBowlerId.ShouldBe(300_001);
        detail.BowlerId.ShouldBeNull();
        detail.Reason.ShouldBe("UnmappedBowler");
        detail.RowCount.ShouldBe(1);
        detail.Amount.ShouldBe(250m);
    }

    [Fact(DisplayName = "HandleAsync should map a linked skipped bowler, and a stale Series' warning, step and date")]
    public async Task HandleAsync_ShouldMapBowlerStepDateAndWarning()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = TaxReportingSeed.WideSeason();
        var bowler = BowlerFactory.Create(
            legacyId: 300_020, address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates));
        var tournament = TournamentFactory.Create(
            name: "Linked Open",
            startDate: new DateOnly(2026, 6, 7),
            endDate: new DateOnly(2026, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Completed,
            resultsRecordedAt: new DateTimeOffset(2026, 6, 8, 0, 0, 0, TimeSpan.Zero),
            skippedResults: [SkippedResultDefinitionFactory.Create(legacyBowlerId: 300_020)]);
        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        db.Bowlers.Add(bowler);
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync(ct);
        var series = await TaxReportingSeed.SeedSeriesAsync(
            fixture, season, "Stale Series", new DateOnly(2026, 3, 1), null, 4, cancelPlacement: false, [], ct);
        await TaxReportingSeed.MakePlacementOfficialAsync(fixture, series, isStale: true, ct);
        var handler = new GetTaxYearReadinessQueryHandler(new TaxYearReadinessReader(db, [new PrizeAmountSource(new YearlyEarningsReader(db, new SsnOnFile(db)))]));

        // Act
        var dto = await handler.HandleAsync(new GetTaxYearReadinessQuery { Year = 2026 }, ct);

        // Assert
        var detail = dto.Checks.Single(check => check.Kind == ReadinessCheckKindValues.SkippedResultRows).Details.ShouldHaveSingleItem();
        detail.BowlerId.ShouldBe(bowler.Id);
        detail.BowlerName.ShouldBe(bowler.Name.ToLegalName());
        var stale = dto.Checks.Single(check => check.Kind == ReadinessCheckKindValues.SeriesPlacementStale);
        stale.IsWarning.ShouldBeTrue();
        var step = stale.Details.ShouldHaveSingleItem();
        step.Step.ShouldBe(PayoutStepValues.Placement);
        step.Date.ShouldBe(new DateOnly(2026, 3, 1));
    }
}