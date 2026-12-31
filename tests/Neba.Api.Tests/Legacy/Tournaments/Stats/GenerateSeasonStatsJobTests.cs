using System.Diagnostics.CodeAnalysis;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Stats;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Stats.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Tournaments.Stats;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Stats;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Legacy.Tournaments.Stats;

// Exercises GenerateSeasonStatsJob end to end against real Dapper queries (a real SQL Server schema
// standing in for neba-fwk's Tournaments/Stats/Bowlers/Credits/Cups tables, matching
// neba-fwk's actual engine) and a real AppDbContext - proves the raw SQL joins return the rows
// BowlerSeasonStatsCalculator (covered in isolation elsewhere) expects, and covers the
// delete-then-regenerate idempotency contract this backdoor action requires. Mirrors
// SyncTournamentResultsJobTests's shape.
[IntegrationTest]
[Component("Legacy")]
public sealed class GenerateSeasonStatsJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    // Owned by LegacySqlServerFixture, not this class - it's one persistent database reused across
    // this class's tests and disposed once by the fixture at the end of the run, not per test.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it with the class.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;
    private ServiceProvider _serviceProvider = null!;
    private int _nextStatsId = 1;

    // Ownership (and disposal) of the connection belongs to LegacySqlServerFixture via _legacyDatabase.
    private SqlConnection _legacyConnection => _legacyDatabase.Connection;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var services = new ServiceCollection();
        services.AddFusionCache().WithDefaultEntryOptions(options => options.Duration = TimeSpan.FromHours(1));
        _serviceProvider = services.BuildServiceProvider();

        // One database for this test class, created once on the shared container (see
        // LegacySqlServerFixture) and reused across its tests; Respawn resets the data before each.
        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(GenerateSeasonStatsJobTests), CreateSchemaAsync);
        await _legacyDatabase.ResetAsync();
    }

    private static async Task CreateSchemaAsync(SqlConnection connection)
    {
        await using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE Stats (
                Id int PRIMARY KEY,
                BowlerId int NOT NULL,
                TournamentId int NOT NULL
            );
            CREATE TABLE Stats_QualifyingStats (
                Id int PRIMARY KEY,
                SquadId int NOT NULL,
                Score int NOT NULL,
                Games int NOT NULL,
                HighGame int NOT NULL
            );
            CREATE TABLE Stats_MatchPlayStats (
                Id int PRIMARY KEY,
                Score int NOT NULL,
                Games int NOT NULL,
                HighGame int NOT NULL,
                Winner bit NOT NULL,
                Round int NOT NULL
            );
            CREATE TABLE Credits (
                Id int PRIMARY KEY,
                Amount numeric NOT NULL,
                IssuedDate datetime NOT NULL
            );
            CREATE TABLE Credits_BowlerCredit (
                Id int PRIMARY KEY,
                BowlerId int NOT NULL,
                Taxable smallint NOT NULL
            );
            CREATE TABLE Cups (
                Id int PRIMARY KEY,
                [End] datetime NOT NULL
            );
            CREATE TABLE CupResults (
                Id int PRIMARY KEY,
                CupId int NOT NULL,
                BowlerId int NOT NULL,
                Payout numeric NOT NULL
            );
            """;
        await create.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    // The publisher is a seam here; the event tests assert what it receives.
    private static IDomainEventPublisher CreatePublisher()
    {
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        publisher.Setup(p => p.Publish(It.IsAny<IDomainEvent>()));
        publisher.Setup(p => p.PublishAndClear(It.IsAny<IAggregateRoot>()));

        return publisher.Object;
    }

    private static IKeyedLockProvider Locks()
    {
        var handle = new Mock<IDisposable>(MockBehavior.Strict);
        handle.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(handle.Object);

        return locks.Object;
    }

    private GenerateSeasonStatsJob CreateJob(
        Mock<IManualInterventionNotifier>? manualInterventionNotifier = null,
        FakeLogger<GenerateSeasonStatsJob>? logger = null,
        FakeLogger<SeasonStatsRegenerator>? regeneratorLogger = null,
        IDomainEventPublisher? publisher = null,
        AppDbContext? db = null,
        IKeyedLockProvider? locks = null)
    {
        var context = db ?? _dbContext;
        var notifier = (manualInterventionNotifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object;
        var source = new LegacyStatsSource(context, _legacyConnection);

        var regenerator = new SeasonStatsRegenerator(
            context,
            new SeasonStatsBuilder(context, source),
            locks ?? Locks(),
            _serviceProvider.GetRequiredService<IFusionCache>(),
            publisher ?? CreatePublisher(),
            notifier,
            regeneratorLogger ?? new FakeLogger<SeasonStatsRegenerator>());

        return new GenerateSeasonStatsJob(context, regenerator, notifier, logger ?? new FakeLogger<GenerateSeasonStatsJob>());
    }

    private async Task<(Season Season, Tournament Tournament)> CreateSeasonAndTournamentAsync(
        int legacyTournamentId, DateOnly seasonStart, DateOnly seasonEnd, CancellationToken ct)
    {
        var season = SeasonFactory.Create(startDate: seasonStart, endDate: seasonEnd);
        await _dbContext.Seasons.AddAsync(season, ct);

        var day = seasonStart.AddMonths(2);
        var tournament = TournamentFactory.Create(startDate: day, endDate: day, legacyId: legacyTournamentId, seasonId: season.Id);
        tournament.AddSquad(new DateTimeOffset(day, new TimeOnly(15, 0), TimeSpan.Zero)).IsError.ShouldBeFalse();
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        // Deliberately not clearing the ChangeTracker here: several tests call tournament.AddResult(...)
        // directly on this returned, still-tracked instance later. Clearing would detach it, and
        // AddResult's mutation would never reach SaveChangesAsync.
        return (season, tournament);
    }

    // One completed 2026 tournament (legacy id 42) with a result and squad scores for bowler 100. The caller adds
    // the bowler's memberships; an optional second bowler exists on the website with no stats.
    private async Task<(Season Season, Bowler Bowler)> ArrangeSingleBowlerSeasonAsync(
        Action<Bowler> addMemberships, CancellationToken ct, int? otherBowlerLegacyId = null, bool withScores = true)
    {
        var (season, tournament) = await CreateSeasonAndTournamentAsync(
            legacyTournamentId: 42, seasonStart: new DateOnly(2026, 1, 1), seasonEnd: new DateOnly(2026, 12, 31), ct);
        var bowler = await CreateBowlerAsync(legacyBowlerId: 100, ct);

        if (otherBowlerLegacyId is not null)
        {
            await CreateBowlerAsync(otherBowlerLegacyId.Value, ct);
        }

        addMemberships(bowler);

        tournament.CompleteTournament(entryCount: 100);
        tournament.AddResult(bowler.Id, place: 1, prizeMoney: 500m, points: 100);
        if (withScores)
        {
            await AddSquadScoresAsync(tournament, bowler.Id, ct);
        }

        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        return (season, bowler);
    }

    // Six games on the website, the best a 220.
    private async Task AddSquadScoresAsync(Tournament tournament, BowlerId bowlerId, CancellationToken ct)
    {
        var squadId = tournament.Squads.Single().Id;
        for (short game = 1; game <= 6; game++)
        {
            await _dbContext.SquadScores.AddAsync(
                SquadScoreFactory.Create(squadId, bowlerId, game, game == 1 ? 220 : 196), ct);
        }
    }

    private async Task<Bowler> CreateBowlerAsync(int legacyBowlerId, CancellationToken ct)
    {
        var bowler = BowlerFactory.Create(legacyId: legacyBowlerId);
        await _dbContext.Bowlers.AddAsync(bowler, ct);
        await _dbContext.SaveChangesAsync(ct);

        return bowler;
    }

    private async Task<int> InsertStatsAsync(int legacyBowlerId, int legacyTournamentId)
    {
        var statsId = _nextStatsId++;
        await using var insert = _legacyConnection.CreateCommand();
        insert.CommandText = "INSERT INTO Stats (Id, BowlerId, TournamentId) VALUES (@Id, @BowlerId, @TournamentId)";
        insert.Parameters.AddWithValue("@Id", statsId);
        insert.Parameters.AddWithValue("@BowlerId", legacyBowlerId);
        insert.Parameters.AddWithValue("@TournamentId", legacyTournamentId);
        await insert.ExecuteNonQueryAsync();
        return statsId;
    }

    private async Task InsertRoundRobinAsync(int legacyBowlerId, int legacyTournamentId)
    {
        var statsId = await InsertStatsAsync(legacyBowlerId, legacyTournamentId);
        await ExecuteLegacyAsync(
            $"INSERT INTO Stats_MatchPlayStats (Id, Score, Games, HighGame, Winner, Round) VALUES ({statsId}, 900, 5, 230, 0, 999)");
    }

    private async Task InsertQualifyingStatsAsync(int statsId, int squadId, int score, int games, int highGame)
    {
        await using var insert = _legacyConnection.CreateCommand();
        insert.CommandText = "INSERT INTO Stats_QualifyingStats (Id, SquadId, Score, Games, HighGame) VALUES (@Id, @SquadId, @Score, @Games, @HighGame)";
        insert.Parameters.AddWithValue("@Id", statsId);
        insert.Parameters.AddWithValue("@SquadId", squadId);
        insert.Parameters.AddWithValue("@Score", score);
        insert.Parameters.AddWithValue("@Games", games);
        insert.Parameters.AddWithValue("@HighGame", highGame);
        await insert.ExecuteNonQueryAsync();
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Test data written in this file.")]
    private async Task ExecuteLegacyAsync(string sql)
    {
        await using var command = _legacyConnection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private Task<SoftwareStats> ReadSoftwareAsync(Season season, IReadOnlyCollection<BowlerId> websiteBowlers)
        => new LegacyStatsSource(_dbContext, _legacyConnection)
            .ReadAsync(season, websiteBowlers, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "ReadAsync should map match play, credit and Cup rows, giving an unlinked bowler one id")]
    public async Task ReadAsync_ShouldMapSoftwareRows()
    {
        // Arrange - bowler 100 is not on the website; bowler 101 is, with no stats rows.
        var ct = TestContext.Current.CancellationToken;
        var (season, tournament) = await CreateSeasonAndTournamentAsync(
            legacyTournamentId: 42, seasonStart: new DateOnly(2026, 1, 1), seasonEnd: new DateOnly(2026, 12, 31), ct);
        var linked = await CreateBowlerAsync(101, ct);
        var bracket = await InsertStatsAsync(100, 42);
        await InsertRoundRobinAsync(100, 42);
        await ExecuteLegacyAsync(
            $"""
            INSERT INTO Stats_MatchPlayStats (Id, Score, Games, HighGame, Winner, Round) VALUES ({bracket}, 400, 2, 210, 1, 2);
            INSERT INTO Credits (Id, Amount, IssuedDate) VALUES (1, 25, '2026-04-01');
            INSERT INTO Credits_BowlerCredit (Id, BowlerId, Taxable) VALUES (1, 101, 1);
            INSERT INTO Cups (Id, [End]) VALUES (1, '2026-06-01');
            INSERT INTO CupResults (Id, CupId, BowlerId, Payout) VALUES (1, 1, 101, 100);
            """);

        // Act
        var stats = await ReadSoftwareAsync(season, [linked.Id]);

        // Assert
        var unlinked = stats.UnmappedBowlers.ShouldHaveSingleItem();
        unlinked.Value.ShouldBe(100);
        stats.MatchPlay.Count.ShouldBe(2);
        stats.MatchPlay.ShouldAllBe(m => m.Row.BowlerId == unlinked.Key && m.Row.TournamentId == tournament.Id);
        stats.MatchPlay.Single(m => m.IsRoundRobin).Row.Score.ShouldBe(900);
        stats.MatchPlay.Single(m => !m.IsRoundRobin).Row.Winner.ShouldBeTrue();
        stats.Credits.ShouldHaveSingleItem().ShouldBe(CreditRowFactory.Create(linked.Id, 25m));
        stats.CupResults.ShouldHaveSingleItem().ShouldBe(CupResultRowFactory.Create(linked.Id, 100m, new DateOnly(2026, 6, 1)));
    }

    private Task<Tournament> ReloadTournamentAsync(int legacyTournamentId, CancellationToken ct) =>
        _dbContext.Set<Tournament>().SingleAsync(t => t.LegacyId == legacyTournamentId, ct);

    [Fact(DisplayName = "SyncAsync should log a warning and post a Critical alert when the legacy tournament has no linked website tournament")]
    public async Task SyncAsync_ShouldLogWarningAndPostAlert_WhenTournamentNotSynced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var fakeLogger = new FakeLogger<GenerateSeasonStatsJob>();
        DiscordAlert? postedAlert = null;
        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlert = alert)
            .Returns(Task.CompletedTask);
        var job = CreateJob(manualInterventionNotifier, fakeLogger);

        // Act
        await job.SyncAsync(999, ct);

        // Assert
        fakeLogger.Collector.GetSnapshot().ShouldContain(r => r.Level == LogLevel.Warning && r.Message.Contains("999", StringComparison.Ordinal));
        postedAlert.ShouldNotBeNull();
        postedAlert.Severity.ShouldBe(DiscordAlertSeverity.Critical);
        postedAlert.Metadata.ShouldNotBeNull();
        postedAlert.Metadata["LegacyTournamentId"].ShouldBe("999");
    }

    [Fact(DisplayName = "SyncAsync should regenerate a BowlerSeasonStats row from the website's results and squad scores")]
    public async Task SyncAsync_ShouldRegenerateBowlerSeasonStats_FromWebsiteRecords()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, bowler) = await ArrangeSingleBowlerSeasonAsync(_ => { }, ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var row = await _dbContext.BowlerSeasonStats.SingleAsync(s => s.SeasonId == season.Id && s.BowlerId == bowler.Id, ct);
        row.EligibleTournaments.ShouldBe(1);
        row.TotalTournaments.ShouldBe(1);
        row.BowlerOfTheYearPoints.ShouldBe(100);
        row.TournamentWinnings.ShouldBe(500m);
        row.QualifyingHighGame.ShouldBe(220);
    }

    [Fact(DisplayName = "SyncAsync should mark a bowler a member and rookie from the website's own memberships")]
    public async Task SyncAsync_ShouldMarkMemberAndRookie_FromWebsiteMemberships()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, bowler) = await ArrangeSingleBowlerSeasonAsync(held => held.AddLegacyMembership(
                legacyId: 1, MembershipType.New, cost: 25m, startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31)), ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var row = await _dbContext.BowlerSeasonStats.SingleAsync(s => s.SeasonId == season.Id && s.BowlerId == bowler.Id, ct);
        row.IsMember.ShouldBeTrue();
        row.IsRookie.ShouldBeTrue();
    }

    [Fact(DisplayName = "SyncAsync should mark a bowler a member but not a rookie when the website membership is a renewal")]
    public async Task SyncAsync_ShouldMarkMemberNotRookie_WhenMembershipIsRenewal()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, bowler) = await ArrangeSingleBowlerSeasonAsync(
            held => held.AddLegacyMembership(
                legacyId: 1, MembershipType.Renewal, cost: 25m, startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31)),
            ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var row = await _dbContext.BowlerSeasonStats.SingleAsync(s => s.SeasonId == season.Id && s.BowlerId == bowler.Id, ct);
        row.IsMember.ShouldBeTrue();
        row.IsRookie.ShouldBeFalse();
    }

    [Fact(DisplayName = "SyncAsync should not mark a bowler a member when the website membership ended before the season end")]
    public async Task SyncAsync_ShouldNotMarkMember_WhenMembershipEndedInPriorSeason()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, bowler) = await ArrangeSingleBowlerSeasonAsync(
            held => held.AddLegacyMembership(
                legacyId: 1, MembershipType.New, cost: 25m, startDate: new DateOnly(2025, 1, 1), endDate: new DateOnly(2025, 12, 31)),
            ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var row = await _dbContext.BowlerSeasonStats.SingleAsync(s => s.SeasonId == season.Id && s.BowlerId == bowler.Id, ct);
        row.IsMember.ShouldBeFalse();
        row.IsRookie.ShouldBeFalse();
    }

    [Fact(DisplayName = "SyncAsync should ignore the memberships of a bowler who has no stats in the season")]
    public async Task SyncAsync_ShouldIgnoreOtherBowlersMemberships_WhenTheyHaveNoStats()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, bowler) = await ArrangeSingleBowlerSeasonAsync(_ => { }, ct, otherBowlerLegacyId: 200);
        var other = await _dbContext.Bowlers.SingleAsync(b => b.LegacyId == 200, ct);
        other.AddLegacyMembership(
            legacyId: 2, MembershipType.New, cost: 25m, startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31))
            .IsError.ShouldBeFalse();
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var rows = await _dbContext.BowlerSeasonStats.Where(s => s.SeasonId == season.Id).ToListAsync(ct);
        var row = rows.ShouldHaveSingleItem();
        row.BowlerId.ShouldBe(bowler.Id);
        row.IsMember.ShouldBeFalse();
    }

    [Fact(DisplayName = "SyncAsync should delete stale rows and converge to the same result when run twice for the same tournament")]
    public async Task SyncAsync_ShouldDeleteStaleRowsAndConverge_WhenRunTwice()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, bowler) = await ArrangeSingleBowlerSeasonAsync(_ => { }, ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        await job.SyncAsync(42, ct);

        // Assert - exactly one row survives per (season, bowler), not a duplicate from the second run.
        var rows = await _dbContext.BowlerSeasonStats.Where(s => s.SeasonId == season.Id).ToListAsync(ct);
        var row = rows.ShouldHaveSingleItem();
        row.BowlerId.ShouldBe(bowler.Id);
        row.BowlerOfTheYearPoints.ShouldBe(100);
    }

    [Fact(DisplayName = "SyncAsync should remove the stored row of a bowler who has no stats in the season")]
    public async Task SyncAsync_ShouldRemoveStaleBowlerRow_WhenBowlerHasNoStats()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, bowler) = await ArrangeSingleBowlerSeasonAsync(_ => { }, ct, otherBowlerLegacyId: 200);
        var other = await _dbContext.Bowlers.SingleAsync(b => b.LegacyId == 200, ct);
        await _dbContext.BowlerSeasonStats.AddAsync(
            BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: other.Id), ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var rows = await _dbContext.BowlerSeasonStats.Where(s => s.SeasonId == season.Id).ToListAsync(ct);
        rows.ShouldHaveSingleItem().BowlerId.ShouldBe(bowler.Id);
    }

    [Fact(DisplayName = "SyncAsync should evict the season stats cache tag after saving")]
    public async Task SyncAsync_ShouldEvictSeasonStatsCacheTag_AfterSaving()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, _) = await ArrangeSingleBowlerSeasonAsync(_ => { }, ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var cacheKey = $"season-stats-cache-test:{season.Id}";
        await cache.GetOrSetAsync(
            cacheKey,
            _ => Task.FromResult("stale-cached-value"),
            tags: [$"neba:stats:seasons:{season.Id}"],
            token: ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert - a stale cached value would be returned by GetOrSetAsync instead of invoking the factory.
        var valueAfterSync = await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        valueAfterSync.ShouldBe("fresh-value");
    }

    [Fact(DisplayName = "SyncAsync should log a warning and post a Warning alert for a legacy bowler with no matching website bowler")]
    public async Task SyncAsync_ShouldLogWarningAndPostAlert_ForUnmappedLegacyBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (_, tournament) = await CreateSeasonAndTournamentAsync(
            legacyTournamentId: 42, seasonStart: new DateOnly(2026, 1, 1), seasonEnd: new DateOnly(2026, 12, 31), ct);
        tournament.CompleteTournament(entryCount: 100).IsError.ShouldBeFalse();
        await _dbContext.SaveChangesAsync(ct);
        // No CreateBowlerAsync call - legacy bowler 999 has no website match.

        await InsertRoundRobinAsync(999, 42);

        var fakeLogger = new FakeLogger<SeasonStatsRegenerator>();
        DiscordAlert? postedAlert = null;
        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlert = alert)
            .Returns(Task.CompletedTask);
        var job = CreateJob(manualInterventionNotifier, regeneratorLogger: fakeLogger);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        fakeLogger.Collector.GetSnapshot().ShouldContain(r => r.Level == LogLevel.Warning && r.Message.Contains("999", StringComparison.Ordinal));
        postedAlert.ShouldNotBeNull();
        postedAlert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        postedAlert.Metadata.ShouldNotBeNull();
        postedAlert.Metadata.ShouldContainKey("SeasonId");
        postedAlert.Metadata["UnmappedBowlerCount"].ShouldBe("1");
        postedAlert.Metadata["LegacyBowlerIds"].ShouldBe("999");
    }

    [Fact(DisplayName = "SyncAsync should only read legacy stats for the target season's tournaments")]
    public async Task SyncAsync_ShouldOnlyReadStatsForTheSeasonsTournaments()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, bowler) = await ArrangeSingleBowlerSeasonAsync(_ => { }, ct, otherBowlerLegacyId: 200);
        await CreateSeasonAndTournamentAsync(
            legacyTournamentId: 43, seasonStart: new DateOnly(2025, 1, 1), seasonEnd: new DateOnly(2025, 12, 31), ct);
        await InsertRoundRobinAsync(200, 43);
        _dbContext.ChangeTracker.Clear();

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var rows = await _dbContext.BowlerSeasonStats.Where(s => s.SeasonId == season.Id).ToListAsync(ct);
        rows.ShouldHaveSingleItem().BowlerId.ShouldBe(bowler.Id);
    }

    // ── SeasonStatsGenerated ──────────────────────────────────────────────────

    [Fact(DisplayName = "SyncAsync should publish one SeasonStatsGenerated with the season id after the save and the cache eviction")]
    public async Task SyncAsync_ShouldPublishSeasonStatsGenerated_AfterSaveAndCacheEviction()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, _) = await ArrangeSingleBowlerSeasonAsync(_ => { }, ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var cacheKey = $"season-stats-event-order:{season.Id}";
        await cache.GetOrSetAsync(
            cacheKey,
            _ => Task.FromResult("stale-cached-value"),
            tags: [CacheDescriptors.Stats.SeasonTag(season.Id)],
            token: ct);

        var published = new List<IDomainEvent>();
        var cacheEntryPresentAtPublish = new List<bool>();
        var savedRowCountAtPublish = new List<int>();
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        publisher
            .Setup(p => p.Publish(It.IsAny<IDomainEvent>()))
            .Callback<IDomainEvent>(domainEvent =>
            {
                published.Add(domainEvent);
                cacheEntryPresentAtPublish.Add(cache.TryGet<string>(cacheKey).HasValue);
                using var verifyDb = fixture.CreateDbContext();
                savedRowCountAtPublish.Add(verifyDb.BowlerSeasonStats.Count(s => s.SeasonId == season.Id));
            });
        var job = CreateJob(publisher: publisher.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        published.ShouldHaveSingleItem().ShouldBeOfType<SeasonStatsGenerated>().SeasonId.ShouldBe(season.Id);
        savedRowCountAtPublish.ShouldHaveSingleItem().ShouldBe(1);
        cacheEntryPresentAtPublish.ShouldHaveSingleItem().ShouldBeFalse();
    }

    [Fact(DisplayName = "SyncAsync should publish SeasonStatsGenerated on every regeneration, including a repeat")]
    public async Task SyncAsync_ShouldPublishSeasonStatsGenerated_OnEveryRegeneration()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, _) = await ArrangeSingleBowlerSeasonAsync(_ => { }, ct);
        var published = new List<IDomainEvent>();
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        publisher
            .Setup(p => p.Publish(It.IsAny<IDomainEvent>()))
            .Callback<IDomainEvent>(published.Add);
        var job = CreateJob(publisher: publisher.Object);

        // Act
        await job.SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        await job.SyncAsync(42, ct);

        // Assert
        published.Count.ShouldBe(2);
        published.ShouldAllBe(e => e is SeasonStatsGenerated);
        published.Cast<SeasonStatsGenerated>().ShouldAllBe(e => e.SeasonId == season.Id);
    }

    [Fact(DisplayName = "SyncAsync should not publish SeasonStatsGenerated when the legacy tournament has no linked website tournament")]
    public async Task SyncAsync_ShouldNotPublishSeasonStatsGenerated_WhenTournamentNotLinked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        var job = CreateJob(manualInterventionNotifier, publisher: publisher.Object);

        // Act
        await job.SyncAsync(999, ct);

        // Assert
        publisher.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "SyncAsync should not publish SeasonStatsGenerated when SaveChangesAsync throws")]
    public async Task SyncAsync_ShouldNotPublishSeasonStatsGenerated_WhenSaveChangesThrows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await ArrangeSingleBowlerSeasonAsync(_ => { }, ct);
        var saveInterceptor = new FailOnNthSaveInterceptor();
        saveInterceptor.FailOnCall(1, new InvalidOperationException("boom"));
        await using var failingDb = fixture.CreateDbContext(saveInterceptor);
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        var job = CreateJob(publisher: publisher.Object, db: failingDb);

        // Act
        await Should.ThrowAsync<InvalidOperationException>(() => job.SyncAsync(42, ct));

        // Assert
        publisher.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "SyncAsync should still publish SeasonStatsGenerated once when some bowlers are unmapped")]
    public async Task SyncAsync_ShouldStillPublishSeasonStatsGenerated_WhenSomeBowlersAreUnmapped()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, _) = await CreateSeasonAndTournamentAsync(
            legacyTournamentId: 42, seasonStart: new DateOnly(2026, 1, 1), seasonEnd: new DateOnly(2026, 12, 31), ct);
        await InsertRoundRobinAsync(999, 42);

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var published = new List<IDomainEvent>();
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        publisher
            .Setup(p => p.Publish(It.IsAny<IDomainEvent>()))
            .Callback<IDomainEvent>(published.Add);
        var job = CreateJob(manualInterventionNotifier, publisher: publisher.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        published.ShouldHaveSingleItem().ShouldBeOfType<SeasonStatsGenerated>().SeasonId.ShouldBe(season.Id);
    }

    // ── Seasons before 2026 and concurrent runs ───────────────────────────────

    [Fact(DisplayName = "SyncAsync should alert and keep the stored stats for a season before 2026")]
    public async Task SyncAsync_ShouldRefuse_WhenSeasonIsBefore2026()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (season, _) = await CreateSeasonAndTournamentAsync(
            legacyTournamentId: 42, seasonStart: new DateOnly(2025, 1, 1), seasonEnd: new DateOnly(2025, 12, 31), ct);
        var bowler = await CreateBowlerAsync(legacyBowlerId: 100, ct);
        await _dbContext.BowlerSeasonStats.AddAsync(
            BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler.Id), ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        DiscordAlert? postedAlert = null;
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlert = alert)
            .Returns(Task.CompletedTask);
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        var job = CreateJob(notifier, publisher: publisher.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        postedAlert.ShouldNotBeNull().Severity.ShouldBe(DiscordAlertSeverity.Critical);
        postedAlert.Body.ShouldContain("before 2026");
        (await _dbContext.BowlerSeasonStats.CountAsync(s => s.SeasonId == season.Id, ct)).ShouldBe(1);
        publisher.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "SyncAsync should throw, so Hangfire retries, when another run holds the season")]
    public async Task SyncAsync_ShouldThrow_WhenSeasonIsLocked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await ArrangeSingleBowlerSeasonAsync(_ => { }, ct);
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IDisposable?)null);
        var job = CreateJob(locks: locks.Object);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() => job.SyncAsync(42, ct));
    }

    [Fact(DisplayName = "SyncAsync should alert and keep the stored stats when website data is missing")]
    public async Task SyncAsync_ShouldKeepStoredStats_WhenWebsiteDataIsMissing()
    {
        // Arrange - the bowler has a website result and no website squad score.
        var ct = TestContext.Current.CancellationToken;
        var (season, bowler) = await ArrangeSingleBowlerSeasonAsync(_ => { }, ct, withScores: false);
        await _dbContext.BowlerSeasonStats.AddAsync(
            BowlerSeasonStatsFactory.Create(seasonId: season.Id, bowlerId: bowler.Id, totalGames: 77), ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        DiscordAlert? postedAlert = null;
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlert = alert)
            .Returns(Task.CompletedTask);
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        var job = CreateJob(notifier, publisher: publisher.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        postedAlert.ShouldNotBeNull().Body.ShouldContain("no squad score");
        var row = await _dbContext.BowlerSeasonStats.AsNoTracking().SingleAsync(s => s.SeasonId == season.Id, ct);
        row.TotalGames.ShouldBe(77);
        publisher.VerifyNoOtherCalls();
    }
}