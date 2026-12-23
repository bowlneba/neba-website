using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxPayEntryCountReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<IReadOnlyList<TaxPayTournamentFacts>> ReadAsync(int year, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await new TaxPayEntryCountReader(db).ReadAsync(year, ct);
    }

    [Theory(DisplayName = "ReadAsync should count each bowler in each squad as one entry, whatever the game rows")]
    [InlineData(1, TestDisplayName = "One game")]
    [InlineData(6, TestDisplayName = "Six games")]
    public async Task ReadAsync_ShouldCountBowlerSquadPairs(int games)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var bowlers = await TaxPaySeed.SeedBowlersAsync(fixture, 3, ct);
        await TaxPaySeed.SeedTournamentAsync(fixture, season, EndDate, ct,
            squads: [bowlers, [bowlers[0]]], type: TournamentType.Trios, games: games);

        // Act
        var facts = await ReadAsync(2026, ct);

        // Assert
        var line = facts.ShouldHaveSingleItem();
        line.Entries.ShouldBe(4);
        line.Source.ShouldBe(TaxPayEntrySource.Registrations);
        TaxPayCountRules.Gap(line).ShouldBeNull();
    }

    [Theory(DisplayName = "ReadAsync should count only Completed and Truncated tournaments and leave out Cancelled ones")]
    [InlineData("Scheduled", 0, TestDisplayName = "Scheduled shows with no entries")]
    [InlineData("Completed", 2, TestDisplayName = "Completed")]
    [InlineData("Truncated", 2, TestDisplayName = "Truncated")]
    [InlineData("Cancelled", null, TestDisplayName = "Cancelled has no line")]
    public async Task ReadAsync_ShouldFollowStatus(string status, int? expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var bowlers = await TaxPaySeed.SeedBowlersAsync(fixture, 2, ct);
        var tournamentStatus = TournamentStatus.FromName(status);
        await TaxPaySeed.SeedTournamentAsync(fixture, season, EndDate, ct, squads: [bowlers], status: tournamentStatus);

        // Act
        var facts = await ReadAsync(2026, ct);

        // Assert
        facts.Select(line => (int?)line.Entries).SingleOrDefault().ShouldBe(expected);
        facts.Count.ShouldBe(expected is null ? 0 : 1);
        // Pins the SQL status filter to the C# rule.
        facts.Any(line => line.Entries > 0).ShouldBe(TournamentEarningsRules.Counts(tournamentStatus));
    }

    [Fact(DisplayName = "ReadAsync should report the gap of a Scheduled tournament and of one without results")]
    public async Task ReadAsync_ShouldCarryWhatTheGapRulesNeed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        await TaxPaySeed.SeedTournamentAsync(fixture, season, new DateOnly(2026, 3, 1), ct, status: TournamentStatus.Scheduled);
        await TaxPaySeed.SeedTournamentAsync(fixture, season, new DateOnly(2026, 4, 1), ct, resultsRecorded: false);

        // Act
        var facts = await ReadAsync(2026, ct);

        // Assert
        facts.Select(TaxPayCountRules.Gap).ShouldBe([TaxPayCountGap.Unfinished, TaxPayCountGap.NoResults]);
    }

    [Theory(DisplayName = "ReadAsync should place a tournament in the year of its end date")]
    [InlineData(2025, 12, 31, 2025, TestDisplayName = "Ends December 31")]
    [InlineData(2026, 1, 1, 2026, TestDisplayName = "Starts the year before, ends January 1")]
    public async Task ReadAsync_ShouldUseEndDate(int year, int month, int day, int expectedYear)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var end = new DateOnly(year, month, day);
        await TaxPaySeed.SeedTournamentAsync(fixture, season, end, ct, startDate: new DateOnly(2025, 12, 30));

        // Act
        var inExpected = await ReadAsync(expectedYear, ct);
        var inOther = await ReadAsync(expectedYear == 2025 ? 2026 : 2025, ct);

        // Assert
        inExpected.ShouldHaveSingleItem();
        inOther.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ReadAsync should count only paid registrations")]
    public async Task ReadAsync_ShouldCountOnlyPaidRegistrations()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var bowlers = await TaxPaySeed.SeedBowlersAsync(fixture, 4, ct);
        var tournament = await TaxPaySeed.SeedTournamentAsync(fixture, season, EndDate, ct,
            squads: [[bowlers[0], bowlers[1]]]);
        await using (var db = fixture.CreateDbContext())
        {
            db.Registrations.Add(RegistrationFactory.Create(
                tournament.Squads.Single().Id, bowlers[2], status: RegistrationStatus.Reserved, legacyId: 100_000));
            // Paid with no score: the count comes from registrations, not from scores.
            db.Registrations.Add(RegistrationFactory.Create(
                tournament.Squads.Single().Id, bowlers[3], legacyId: 100_001));
            await db.SaveChangesAsync(ct);
        }

        // Act
        var facts = await ReadAsync(2026, ct);

        // Assert
        facts.ShouldHaveSingleItem().Entries.ShouldBe(3);
    }

    [Theory(DisplayName = "ReadAsync should count every paid bowler, never dividing by team size")]
    [InlineData("Baker", 100, TestDisplayName = "Twenty Baker teams")]
    [InlineData("Doubles", 2, TestDisplayName = "One doubles team")]
    public async Task ReadAsync_ShouldCountPaidBowlers(string type, int bowlerCount)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var bowlers = await TaxPaySeed.SeedBowlersAsync(fixture, bowlerCount, ct);
        await TaxPaySeed.SeedTournamentAsync(fixture, season, EndDate, ct,
            squads: [bowlers], type: TournamentType.FromName(type));

        // Act
        var facts = await ReadAsync(2026, ct);

        // Assert
        facts.ShouldHaveSingleItem().Entries.ShouldBe(bowlerCount);
    }

    [Fact(DisplayName = "ReadAsync should order by end date and send two commands")]
    public async Task ReadAsync_ShouldOrderByEndDateWithTwoCommands()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        await TaxPaySeed.SeedTournamentAsync(fixture, season, new DateOnly(2026, 9, 1), ct, name: "Later");
        await TaxPaySeed.SeedTournamentAsync(fixture, season, new DateOnly(2026, 2, 1), ct, name: "Earlier");
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);

        // Act
        var facts = await new TaxPayEntryCountReader(db).ReadAsync(2026, ct);

        // Assert
        facts.Select(line => line.Name).ShouldBe(["Earlier", "Later"]);
        capture.Commands.Count.ShouldBe(2);
    }

    private static readonly DateOnly EndDate = new(2026, 6, 14);
}