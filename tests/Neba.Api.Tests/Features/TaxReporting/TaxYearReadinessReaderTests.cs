using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxYearReadinessReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const int Year = 2026;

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

    private async Task SaveAsync(params Tournament[] tournaments)
    {
        await using var db = fixture.CreateDbContext();
        db.Tournaments.AddRange(tournaments);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<TaxYearReadiness> ReadAsync(int year)
    {
        await using var db = fixture.CreateDbContext();
        return await new TaxYearReadinessReader(db, [new PrizeAmountSource(new YearlyEarningsReader(db, new SsnOnFile(db)))]).ReadAsync(year, TestContext.Current.CancellationToken);
    }

    private Tournament TournamentEndingOn(string name, DateOnly endDate, TournamentStatus status, DateTimeOffset? recordedAt = null)
        => TournamentFactory.Create(
            name: name,
            startDate: endDate,
            endDate: endDate,
            seasonId: _season.Id,
            status: status,
            resultsRecordedAt: recordedAt);

    [Fact(DisplayName = "ReadAsync should report each tournament fact kind from seeded data")]
    public async Task ReadAsync_ShouldReportEachTournamentFactKind()
    {
        // Arrange
        await SaveAsync(
            TournamentEndingOn("Upcoming Open", new DateOnly(2026, 11, 7), TournamentStatus.Scheduled),
            TournamentEndingOn("Unrecorded Open", new DateOnly(2026, 5, 3), TournamentStatus.Completed),
            TournamentEndingOn("Recorded Open", new DateOnly(2026, 6, 7), TournamentStatus.Completed, new DateTimeOffset(2026, 6, 8, 0, 0, 0, TimeSpan.Zero)));

        // Act
        var readiness = await ReadAsync(Year);

        // Assert
        readiness.Checks.Count.ShouldBe(2);
        readiness.Checks[0].Kind.ShouldBe(ReadinessCheckKind.TournamentNotFinished);
        readiness.Checks[0].SubjectName.ShouldBe("Upcoming Open");
        readiness.Checks[1].Kind.ShouldBe(ReadinessCheckKind.ResultsNotRecorded);
        readiness.Checks[1].SubjectName.ShouldBe("Unrecorded Open");
        readiness.IsReady.ShouldBeFalse();
    }

    [Fact(DisplayName = "ReadAsync should report a Series without a Placement Round")]
    public async Task ReadAsync_ShouldReportSeriesWithoutPlacement()
    {
        // Arrange
        await TaxReportingSeed.SeedSeriesAsync(
            fixture, _season, "Cancelled Series",
            placementEnd: new DateOnly(2026, 3, 1), finaleDate: new DateOnly(2026, 9, 1), finalistCount: 8,
            cancelPlacement: true, payouts: [], TestContext.Current.CancellationToken);

        // Act
        var readiness = await ReadAsync(Year);

        // Assert
        readiness.Checks.ShouldContain(check => check.Kind == ReadinessCheckKind.SeriesWithoutPlacement
            && check.SubjectName == "Cancelled Series");
    }

    [Fact(DisplayName = "ReadAsync should report only the year's tournaments' skipped rows")]
    public async Task ReadAsync_ShouldReportOnlyTheYearsSkippedRows()
    {
        // Arrange
        var recorded = new DateTimeOffset(2026, 6, 8, 0, 0, 0, TimeSpan.Zero);
        var inYear = TournamentFactory.Create(
            name: "In Year Open", startDate: new DateOnly(2026, 6, 7), endDate: new DateOnly(2026, 6, 7),
            seasonId: _season.Id, status: TournamentStatus.Completed, resultsRecordedAt: recorded,
            skippedResults: [SkippedResultDefinitionFactory.Create(legacyBowlerId: 300_001)]);
        var otherYear = TournamentFactory.Create(
            name: "Other Year Open", startDate: new DateOnly(2027, 6, 7), endDate: new DateOnly(2027, 6, 7),
            seasonId: _season.Id, status: TournamentStatus.Completed, resultsRecordedAt: recorded,
            skippedResults: [SkippedResultDefinitionFactory.Create(legacyBowlerId: 300_002)]);
        await SaveAsync(inYear, otherYear);

        // Act
        var readiness = await ReadAsync(Year);

        // Assert
        var check = readiness.Checks.ShouldHaveSingleItem();
        check.Kind.ShouldBe(ReadinessCheckKind.SkippedResultRows);
        check.SubjectName.ShouldBe("In Year Open");
        check.Details.ShouldHaveSingleItem().LegacyBowlerId.ShouldBe(300_001);
    }

    [Fact(DisplayName = "ReadAsync should name a skipped row's bowler by legacy id and leave an unlinked row unnamed")]
    public async Task ReadAsync_ShouldNameSkippedRowsBowlerByLegacyId()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            legacyId: 300_010,
            address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates));
        await using (var db = fixture.CreateDbContext())
        {
            db.Bowlers.Add(bowler);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await SaveAsync(TournamentFactory.Create(
            name: "Skipping Open", startDate: new DateOnly(2026, 6, 7), endDate: new DateOnly(2026, 6, 7),
            seasonId: _season.Id, status: TournamentStatus.Completed,
            resultsRecordedAt: new DateTimeOffset(2026, 6, 8, 0, 0, 0, TimeSpan.Zero),
            skippedResults:
            [
                SkippedResultDefinitionFactory.Create(legacyBowlerId: 300_010),
                SkippedResultDefinitionFactory.Create(legacyBowlerId: 300_011),
            ]));

        // Act
        var readiness = await ReadAsync(Year);

        // Assert
        var details = readiness.Checks.ShouldHaveSingleItem().Details.OrderBy(detail => detail.LegacyBowlerId).ToList();
        details[0].BowlerId.ShouldBe(bowler.Id);
        details[0].BowlerName.ShouldBe(bowler.Name.ToListName());
        details[1].BowlerId.ShouldBeNull();
        details[1].BowlerName.ShouldBeNull();
    }

    [Fact(DisplayName = "ReadAsync should report NoThreshold for a year with no threshold row")]
    public async Task ReadAsync_ShouldReportNoThreshold_ForUnseededYear()
    {
        // Arrange - the migration seeds 2025 and 2026 only.
        const int unseededYear = 2024;

        // Act
        var readiness = await ReadAsync(unseededYear);

        // Assert
        readiness.Checks.ShouldHaveSingleItem().Kind.ShouldBe(ReadinessCheckKind.NoThreshold);
    }

    private Task<TaxReportingSeed.SeededSeries> SeedFinaleSeriesAsync()
        => TaxReportingSeed.SeedSeriesAsync(
            fixture, _season, "Finale Series",
            placementEnd: new DateOnly(2026, 3, 1), finaleDate: new DateOnly(2026, 9, 1), finalistCount: 4,
            cancelPlacement: false, payouts: [], TestContext.Current.CancellationToken);

    private async Task<List<(ReadinessCheckKind Kind, PayoutStep? Step)>> ReadSeriesChecksAsync()
    {
        var readiness = await ReadAsync(Year);

        // The seeded Placement tournament adds its own check; only the Series' checks matter here.
        return [.. readiness.Checks
            .Where(check => check.SubjectName == "Finale Series")
            .Select(check => (check.Kind, check.Details.Single().Step))];
    }

    [Theory(DisplayName = "ReadAsync should report the steps the prize fund pays that are not Official")]
    [InlineData(new[] { 1, 5 }, true, true, TestDisplayName = "Both steps pay")]
    [InlineData(new[] { 1, 2 }, false, true, TestDisplayName = "Only finalists are paid")]
    [InlineData(new[] { 5 }, true, false, TestDisplayName = "Only the Placement Round pays")]
    public async Task ReadAsync_ShouldReportUnsettledPayingSteps(int[] positions, bool placement, bool finale)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(positions);
        var seeded = await SeedFinaleSeriesAsync();
        await TaxReportingSeed.SetPrizeFundAsync(fixture, seeded, positions, TestContext.Current.CancellationToken);

        // Act
        var checks = await ReadSeriesChecksAsync();

        // Assert
        List<(ReadinessCheckKind Kind, PayoutStep? Step)> expected = [];
        if (placement)
        {
            expected.Add((ReadinessCheckKind.SeriesPayoutNotSettled, PayoutStep.Placement));
        }

        if (finale)
        {
            expected.Add((ReadinessCheckKind.SeriesPayoutNotSettled, PayoutStep.Finale));
        }

        checks.ShouldBe(expected, ignoreOrder: true);
    }

    [Theory(DisplayName = "ReadAsync should report nothing for settled steps, and a warning for a stale Official Placement Round")]
    [InlineData(false, TestDisplayName = "Settled")]
    [InlineData(true, TestDisplayName = "Settled but stale")]
    public async Task ReadAsync_ShouldReadOfficialAndStaleColumns(bool isStale)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seeded = await SeedFinaleSeriesAsync();
        await TaxReportingSeed.SetPrizeFundAsync(fixture, seeded, [1, 5], ct);
        await TaxReportingSeed.MakePlacementOfficialAsync(fixture, seeded, isStale, ct);
        await TaxReportingSeed.MakeFinaleOfficialAsync(fixture, seeded, ct);

        // Act
        var checks = await ReadSeriesChecksAsync();

        // Assert
        checks.ShouldBe(isStale ? [(ReadinessCheckKind.SeriesPlacementStale, PayoutStep.Placement)] : []);
    }

    [Fact(DisplayName = "ReadAsync should warn about each bowler at or over the threshold who is not verified")]
    public async Task ReadAsync_ShouldListUnverifiedBowlers()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var us = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        string[] labels = ["Verified", "Manual", "Pending", "Failed", "None", "Under"];
        var bowlers = labels.ToDictionary(label => label, label => BowlerFactory.Create(name: NameFactory.Create("Pat", label), address: us));
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2026, 6, 7), endDate: new DateOnly(2026, 6, 7), seasonId: _season.Id,
            status: TournamentStatus.Completed, resultsRecordedAt: new DateTimeOffset(2026, 6, 8, 0, 0, 0, TimeSpan.Zero),
            results: [.. labels.Select((label, index) => TournamentResultFactory.Create(
                bowlerId: bowlers[label].Id, place: index + 1, prizeMoney: label == "Under" ? 1m : 5_000m))]);
        await using (var db = fixture.CreateDbContext())
        {
            db.Bowlers.AddRange(bowlers.Values);
            db.Tournaments.Add(tournament);
            db.BowlerTaxProfiles.AddRange(
                BowlerTaxProfileFactory.CreateWebsiteOwned(bowlers["Verified"].Id, requestId: Guid.CreateVersion7()),
                BowlerTaxProfileFactory.CreateManuallyVerified(bowlers["Manual"].Id, requestId: Guid.CreateVersion7()),
                BowlerTaxProfileFactory.CreatePending(bowlers["Pending"].Id, requestId: Guid.CreateVersion7()),
                BowlerTaxProfileFactory.CreateFailed(bowlers["Failed"].Id, requestId: Guid.CreateVersion7()));
            await db.SaveChangesAsync(ct);
        }

        // Act
        var readiness = await ReadAsync(Year);

        // Assert
        readiness.Checks.Single(check => check.Kind == ReadinessCheckKind.TinNotVerified)
            .Details.Select(detail => detail.BowlerName)
            .ShouldBe(["Failed, Pat", "None, Pat", "Pending, Pat"]);
    }
}
