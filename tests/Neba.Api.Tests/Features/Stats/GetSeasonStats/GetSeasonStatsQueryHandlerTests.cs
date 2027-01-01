using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Stats.GetSeasonStats;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Series;
using Neba.TestFactory.Stats;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Stats.GetSeasonStats;

[IntegrationTest]
[Component("Stats")]
public sealed class GetSeasonStatsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private ServiceProvider _serviceProvider = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        var services = new ServiceCollection();
        services.AddFusionCache()
            .WithDefaultEntryOptions(options => options.Duration = TimeSpan.FromHours(1));
        _serviceProvider = services.BuildServiceProvider();
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
        await _serviceProvider.DisposeAsync();
    }

    private GetSeasonStatsQueryHandler CreateHandler()
    {
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        return new GetSeasonStatsQueryHandler(
            _dbContext,
            new SeasonStatsCalculator(),
            new BowlerOfTheYearRaceCalculator(),
            cache);
    }

    [Fact(DisplayName = "HandleAsync returns SeasonHasNoStats when no BowlerSeasonStats exist")]
    public async Task HandleAsync_ShouldReturnSeasonHasNoStats_WhenNoBowlerSeasonStatsExist()
    {
        // Arrange
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(
            new GetSeasonStatsQuery { SeasonYear = null },
            TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Stats.SeasonHasNoStats");
    }

    [Fact(DisplayName = "HandleAsync returns stats for most recent season when no year specified")]
    public async Task HandleAsync_ShouldReturnStatsForMostRecentSeason_WhenNoYearSpecified()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);

        var season = SeasonFactory.Create(
            startDate: new DateOnly(2025, 1, 1),
            endDate: new DateOnly(2025, 12, 31));
        await _dbContext.Seasons.AddAsync(season, ct);

        var stats = BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler.Id);
        await _dbContext.BowlerSeasonStats.AddAsync(stats, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(
            new GetSeasonStatsQuery { SeasonYear = null }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Season.Id.ShouldBe(season.Id);
        result.Value.BowlerStats.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "HandleAsync returns stats for specified year when SeasonYear matches")]
    public async Task HandleAsync_ShouldReturnStatsForSpecifiedYear_WhenSeasonYearMatches()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);

        var season2024 = SeasonFactory.Create(
            startDate: new DateOnly(2024, 1, 1),
            endDate: new DateOnly(2024, 12, 31));
        var season2025 = SeasonFactory.Create(
            startDate: new DateOnly(2025, 1, 1),
            endDate: new DateOnly(2025, 12, 31));
        await _dbContext.Seasons.AddRangeAsync([season2024, season2025], ct);

        var stats2024 = BowlerSeasonStatsFactory.Create(seasonId: season2024.Id, bowlerId: bowler.Id);
        var stats2025 = BowlerSeasonStatsFactory.Create(seasonId: season2025.Id, bowlerId: bowler.Id);
        await _dbContext.BowlerSeasonStats.AddRangeAsync([stats2024, stats2025], ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(
            new GetSeasonStatsQuery { SeasonYear = 2024 }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Season.Id.ShouldBe(season2024.Id);
    }

    [Fact(DisplayName = "HandleAsync returns a single SeasonsWithStats entry when multiple bowlers exist for the same season")]
    public async Task HandleAsync_ShouldReturnSingleSeasonsWithStatsEntry_WhenMultipleBowlersExistForSameSeason()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler1 = BowlerFactory.Create();
        var bowler2 = BowlerFactory.Create();
        await _dbContext.Bowlers.AddRangeAsync([bowler1, bowler2], ct);

        var season = SeasonFactory.Create(
            startDate: new DateOnly(2025, 1, 1),
            endDate: new DateOnly(2025, 12, 31));
        await _dbContext.Seasons.AddAsync(season, ct);

        var stats1 = BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler1.Id);
        var stats2 = BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler2.Id);
        await _dbContext.BowlerSeasonStats.AddRangeAsync([stats1, stats2], ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(
            new GetSeasonStatsQuery { SeasonYear = null }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.SeasonsWithStats.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "HandleAsync returns SeasonHasNoStats when specified year has no stats")]
    public async Task HandleAsync_ShouldReturnSeasonHasNoStats_WhenSpecifiedYearHasNoStats()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);

        var season = SeasonFactory.Create(
            startDate: new DateOnly(2025, 1, 1),
            endDate: new DateOnly(2025, 12, 31));
        await _dbContext.Seasons.AddAsync(season, ct);

        var stats = BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler.Id);
        await _dbContext.BowlerSeasonStats.AddAsync(stats, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(
            new GetSeasonStatsQuery { SeasonYear = 2020 }, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Stats.SeasonHasNoStats");
    }

    [Fact(DisplayName = "HandleAsync includes BOY progression from TournamentResult when no HistoricalTournamentResult rows exist")]
    public async Task HandleAsync_ShouldIncludeBoyProgression_FromTournamentResultOnly()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);

        var season = SeasonFactory.Create(
            startDate: new DateOnly(2026, 1, 1),
            endDate: new DateOnly(2026, 12, 31));
        await _dbContext.Seasons.AddAsync(season, ct);

        var tournament = TournamentFactory.Create(statsEligible: true, seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        tournament.CompleteTournament(entryCount: 100);
        tournament.AddResult(bowler.Id, place: 1, prizeMoney: 500m, points: 100);
        await _dbContext.SaveChangesAsync(ct);

        var stats = BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler.Id);
        await _dbContext.BowlerSeasonStats.AddAsync(stats, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2026 }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var openSeries = result.Value.BowlerOfTheYearRaces[BowlerOfTheYearCategory.Open.Value];
        openSeries.ShouldHaveSingleItem();
        var series = openSeries.Single();
        series.BowlerId.ShouldBe(bowler.Id);
        series.Results.Single().CumulativePoints.ShouldBe(100);
    }

    [Fact(DisplayName = "HandleAsync unions HistoricalTournamentResult and TournamentResult rows for the same bowler in chronological order")]
    public async Task HandleAsync_ShouldUnionHistoricalAndCurrentResults_ForSameBowlerInChronologicalOrder()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);

        var season = SeasonFactory.Create(
            startDate: new DateOnly(2026, 1, 1),
            endDate: new DateOnly(2026, 12, 31));
        await _dbContext.Seasons.AddAsync(season, ct);

        var historicalTournament = TournamentFactory.Create(
            startDate: new DateOnly(2026, 1, 5), endDate: new DateOnly(2026, 1, 6),
statsEligible: true, seasonId: season.Id);
        var currentTournament = TournamentFactory.Create(
            startDate: new DateOnly(2026, 2, 5), endDate: new DateOnly(2026, 2, 6),
statsEligible: true, seasonId: season.Id);
        await _dbContext.Tournaments.AddRangeAsync([historicalTournament, currentTournament], ct);
        await _dbContext.SaveChangesAsync(ct);

        var historicalResult = HistoricalTournamentResultFactory.Create(
            bowler: bowler, tournament: historicalTournament, points: 100);
        await _dbContext.HistoricalTournamentResults.AddAsync(historicalResult, ct);
        await _dbContext.SaveChangesAsync(ct);

        currentTournament.CompleteTournament(entryCount: 100);
        currentTournament.AddResult(bowler.Id, place: 1, prizeMoney: 500m, points: 150);
        await _dbContext.SaveChangesAsync(ct);

        var stats = BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler.Id);
        await _dbContext.BowlerSeasonStats.AddAsync(stats, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2026 }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var openSeries = result.Value.BowlerOfTheYearRaces[BowlerOfTheYearCategory.Open.Value];
        openSeries.ShouldHaveSingleItem();
        var series = openSeries.Single();
        series.Results.Count.ShouldBe(2);
        series.Results.First().CumulativePoints.ShouldBe(100);
        series.Results.Last().CumulativePoints.ShouldBe(250);
    }

    [Fact(DisplayName = "HandleAsync still includes BOY progression from HistoricalTournamentResult alone")]
    public async Task HandleAsync_ShouldIncludeBoyProgression_FromHistoricalTournamentResultOnly()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);

        var season = SeasonFactory.Create(
            startDate: new DateOnly(2024, 1, 1),
            endDate: new DateOnly(2024, 12, 31));
        await _dbContext.Seasons.AddAsync(season, ct);

        var tournament = TournamentFactory.Create(statsEligible: true, seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var historicalResult = HistoricalTournamentResultFactory.Create(
            bowler: bowler, tournament: tournament, points: 100);
        await _dbContext.HistoricalTournamentResults.AddAsync(historicalResult, ct);

        var stats = BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler.Id);
        await _dbContext.BowlerSeasonStats.AddAsync(stats, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2024 }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var openSeries = result.Value.BowlerOfTheYearRaces[BowlerOfTheYearCategory.Open.Value];
        openSeries.ShouldHaveSingleItem();
        openSeries.Single().Results.Single().CumulativePoints.ShouldBe(100);
    }

    [Fact(DisplayName = "HandleAsync excludes incomplete and stat-ineligible tournaments when computing stat minimums")]
    public async Task HandleAsync_ShouldExcludeIncompleteAndStatIneligibleTournaments_WhenComputingStatMinimums()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);

        var season = SeasonFactory.Create(
            startDate: new DateOnly(2025, 1, 1),
            endDate: new DateOnly(2025, 12, 31));
        await _dbContext.Seasons.AddAsync(season, ct);

        var completedEligibleTournament = TournamentFactory.Create(statsEligible: true, seasonId: season.Id);
        var upcomingTournament = TournamentFactory.Create(statsEligible: true, seasonId: season.Id);
        var completedIneligibleTournament = TournamentFactory.Create(statsEligible: false, seasonId: season.Id);
        await _dbContext.Tournaments.AddRangeAsync(
            [completedEligibleTournament, upcomingTournament, completedIneligibleTournament], ct);
        await _dbContext.SaveChangesAsync(ct);

        completedEligibleTournament.CompleteTournament(entryCount: 100);
        completedIneligibleTournament.CompleteTournament(entryCount: 100);
        await _dbContext.SaveChangesAsync(ct);

        var stats = BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler.Id);
        await _dbContext.BowlerSeasonStats.AddAsync(stats, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2025 }, ct);

        // Assert - only the completed, stat-eligible tournament should count toward the minimums (1, not 3)
        result.IsError.ShouldBeFalse();
        result.Value.MinimumNumberOfGames.ShouldBe(5);
        result.Value.MinimumNumberOfTournaments.ShouldBe(1);
        result.Value.MinimumNumberOfEntries.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync serves a fresh result after the season's stats cache tag is removed")]
    public async Task HandleAsync_ShouldServeFreshResult_AfterSeasonStatsCacheTagRemoved()
    {
        // Arrange - this proves GenerateSeasonStatsJob's RemoveByTagAsync("neba:stats:seasons:{seasonId}")
        // call actually reaches the cache entry this handler serves from, not a separate cache stack.
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);

        var season = SeasonFactory.Create(
            startDate: new DateOnly(2025, 1, 1),
            endDate: new DateOnly(2025, 12, 31));
        await _dbContext.Seasons.AddAsync(season, ct);

        var stats = BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler.Id, bowlerOfTheYearPoints: 100);
        await _dbContext.BowlerSeasonStats.AddAsync(stats, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var firstResult = await handler.HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2025 }, ct);
        firstResult.IsError.ShouldBeFalse();
        firstResult.Value.BowlerStats.Single().BowlerOfTheYearPoints.ShouldBe(100);

        await _dbContext.BowlerSeasonStats
            .Where(s => s.SeasonId == season.Id && s.BowlerId == bowler.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.BowlerOfTheYearPoints, 999), ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();

        // Act
        await cache.RemoveByTagAsync($"neba:stats:seasons:{season.Id}", token: ct);
        var secondResult = await handler.HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2025 }, ct);

        // Assert
        secondResult.IsError.ShouldBeFalse();
        secondResult.Value.BowlerStats.Single().BowlerOfTheYearPoints.ShouldBe(999);
    }

    [Fact(DisplayName = "HandleAsync adds each bowler's saved Series payouts of the season to tournament winnings, and no other season's")]
    public async Task HandleAsync_ShouldAddSeriesPayoutsOfTheSeason_ToTournamentWinnings()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var paid = BowlerFactory.Create();
        var unpaid = BowlerFactory.Create();
        var season = SeasonFactory.Create(startDate: new DateOnly(2025, 1, 1), endDate: new DateOnly(2025, 12, 31));
        var otherSeason = SeasonFactory.Create(startDate: new DateOnly(2024, 1, 1), endDate: new DateOnly(2024, 12, 31));
        _dbContext.Bowlers.AddRange(paid, unpaid);
        _dbContext.Seasons.AddRange(season, otherSeason);
        _dbContext.BowlerSeasonStats.AddRange(
            BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: paid.Id, tournamentWinnings: 1000m),
            BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: unpaid.Id, tournamentWinnings: 200m));
        await _dbContext.SaveChangesAsync(ct);

        // Two Series in the season and one in another season.
        await AddSeriesWithPayoutAsync(season, "First", paid.Id, 175.50m, ct);
        await AddSeriesWithPayoutAsync(season, "Second", paid.Id, 25m, ct);
        await AddSeriesWithPayoutAsync(otherSeason, "Earlier", paid.Id, 900m, ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2025 }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var winnings = result.Value.BowlerStats.ToDictionary(stat => stat.BowlerId, stat => stat.TournamentWinnings);
        winnings[paid.Id].ShouldBe(1200.50m);
        winnings[unpaid.Id].ShouldBe(200m);
    }

    // Payouts are written only by marking a Stage Official, so this seeds the row directly.
    private async Task AddSeriesWithPayoutAsync(Season season, string name, BowlerId bowlerId, decimal amount, CancellationToken ct)
    {
        var tournament = TournamentFactory.Create(name: name, startDate: season.StartDate, endDate: season.StartDate, seasonId: season.Id);
        var series = SeriesFactory.CreateFor(season, [(tournament, StageKind.Placement, null, null, null)], name: name);
        _dbContext.Tournaments.Add(tournament);
        _dbContext.Series.Add(series);
        await _dbContext.SaveChangesAsync(ct);

        await _dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO app.series_payouts (series_id, position, bowler_id, amount)
            SELECT s.id, 1, {bowlerId.ToString()}, {amount} FROM app.series s WHERE s.domain_id = {series.Id.ToString()}
            """,
            ct);
    }

    [Fact(DisplayName = "Scholarship prize money should sum marked results of completed and truncated tournaments")]
    public async Task HandleAsync_ShouldSumScholarshipPrizeMoney()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = BowlerFactory.Bogus(2, 3111).ToList();
        var season = SeasonFactory.Create(
            startDate: new DateOnly(2025, 1, 1),
            endDate: new DateOnly(2025, 12, 31));
        var youth = new DateOnly(2010, 3, 1);

        Tournament With(TournamentStatus status)
        {
            var tournament = TournamentFactory.Create(
                startDate: new DateOnly(2025, 6, 6),
                endDate: new DateOnly(2025, 6, 7),
                seasonId: season.Id,
                status: status,
                results:
                [
                    TournamentResultFactory.Create(bowlerId: bowlers[0].Id, prizeMoney: 300m),
                    TournamentResultFactory.Create(bowlerId: bowlers[1].Id, prizeMoney: 1_000m),
                ]);
            tournament.SetResultScholarship(bowlers[0].Id, isScholarship: true, youth).IsError.ShouldBeFalse();

            return tournament;
        }

        await _dbContext.Bowlers.AddRangeAsync(bowlers, ct);
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.BowlerSeasonStats.AddAsync(
            BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowlers[0].Id), ct);
        await _dbContext.Tournaments.AddRangeAsync(
            [With(TournamentStatus.Completed), With(TournamentStatus.Truncated)], ct);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var result = await CreateHandler().HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2025 }, ct);

        // Assert
        result.Value.ScholarshipPrizeMoney.ShouldBe(600m);
    }

    [Fact(DisplayName = "Scholarship prize money should include SMART side prizes that count as earnings")]
    public async Task HandleAsync_ShouldIncludeSmartSidePrizes()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = BowlerFactory.Bogus(2, 3113).ToList();
        var season = SeasonFactory.Create(
            startDate: new DateOnly(2025, 1, 1),
            endDate: new DateOnly(2025, 12, 31));
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2025, 6, 6),
            endDate: new DateOnly(2025, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Completed);
        var list = TournamentPrizeListFactory.Create(tournament.Id);
        var facts = SidePrizeFactsFactory.Create(
            bowlerIds: bowlers.Select(bowler => bowler.Id).ToHashSet(),
            datesOfBirth: new Dictionary<BowlerId, DateOnly?> { [bowlers[0].Id] = new DateOnly(2012, 1, 1) });
        list.ReplaceSidePrizes(
            [
                SidePrizeDefinitionFactory.HighSideCut(bowlers[0].Id, isScholarship: true),
                SidePrizeDefinitionFactory.Create(bowlerId: bowlers[1].Id)
            ],
            50m, facts, TournamentPrizeListFactory.ValidSavedAtUtc).IsError.ShouldBeFalse();

        await _dbContext.Bowlers.AddRangeAsync(bowlers, ct);
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.BowlerSeasonStats.AddAsync(
            BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowlers[0].Id), ct);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        _dbContext.Add(list);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var result = await CreateHandler().HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2025 }, ct);

        // Assert
        result.Value.ScholarshipPrizeMoney.ShouldBe(50m);
    }

    [Fact(DisplayName = "Scholarship prize money should include SMART side fund wins")]
    public async Task HandleAsync_ShouldIncludeSmartSideFundWins()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = BowlerFactory.Bogus(2, 3117).ToList();
        var season = SeasonFactory.Create(
            startDate: new DateOnly(2025, 1, 1),
            endDate: new DateOnly(2025, 12, 31));
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2025, 6, 6),
            endDate: new DateOnly(2025, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Completed);
        var fund = SidePrizeFundFactory.Create(
            tournament.Id, places: SidePrizeFundPlaceDefinitionFactory.Paying(60m, 40m));
        var youth = SidePrizeFundBowlerFactory.Create();
        fund.ReplaceWinners(
            [
                SidePrizeFundWinnerDefinitionFactory.Create(bowlers[0].Id, 1, 60m, isScholarship: true),
                SidePrizeFundWinnerDefinitionFactory.Create(bowlers[1].Id, 2, 40m)
            ],
            SidePrizeFundFactsFactory.Create(
                bowlers: new Dictionary<BowlerId, SidePrizeFundBowler> { [bowlers[0].Id] = youth, [bowlers[1].Id] = youth }))
            .IsError.ShouldBeFalse();

        await _dbContext.Bowlers.AddRangeAsync(bowlers, ct);
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.BowlerSeasonStats.AddAsync(
            BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowlers[0].Id), ct);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        _dbContext.Add(fund);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var result = await CreateHandler().HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2025 }, ct);

        // Assert
        result.Value.ScholarshipPrizeMoney.ShouldBe(60m);
    }

    [Fact(DisplayName = "Scholarship prize money should leave out a cancelled tournament's side fund wins")]
    public async Task HandleAsync_ShouldLeaveOutCancelledSideFundWins()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = BowlerFactory.Bogus(2, 3117).ToList();
        var season = SeasonFactory.Create(
            startDate: new DateOnly(2025, 1, 1),
            endDate: new DateOnly(2025, 12, 31));
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2025, 6, 6),
            endDate: new DateOnly(2025, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Cancelled);
        var fund = SidePrizeFundFactory.Create(
            tournament.Id, places: SidePrizeFundPlaceDefinitionFactory.Paying(60m, 40m));
        var youth = SidePrizeFundBowlerFactory.Create();
        fund.ReplaceWinners(
            [
                SidePrizeFundWinnerDefinitionFactory.Create(bowlers[0].Id, 1, 60m, isScholarship: true),
                SidePrizeFundWinnerDefinitionFactory.Create(bowlers[1].Id, 2, 40m)
            ],
            SidePrizeFundFactsFactory.Create(
                bowlers: new Dictionary<BowlerId, SidePrizeFundBowler> { [bowlers[0].Id] = youth, [bowlers[1].Id] = youth }))
            .IsError.ShouldBeFalse();

        await _dbContext.Bowlers.AddRangeAsync(bowlers, ct);
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.BowlerSeasonStats.AddAsync(
            BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowlers[0].Id), ct);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        _dbContext.Add(fund);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var result = await CreateHandler().HandleAsync(new GetSeasonStatsQuery { SeasonYear = 2025 }, ct);

        // Assert
        result.Value.ScholarshipPrizeMoney.ShouldBe(0m);
    }
}