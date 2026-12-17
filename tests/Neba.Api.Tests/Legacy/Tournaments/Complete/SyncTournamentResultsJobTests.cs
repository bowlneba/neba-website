using System.Diagnostics.CodeAnalysis;

using Dapper;

using Hangfire;
using Hangfire.Common;
using Hangfire.States;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Discord;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Tournaments.Complete;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Legacy.Tournaments.Complete;

// Exercises SyncTournamentResultsJob end to end against real Dapper queries (a real SQL Server
// schema standing in for neba-fwk's Stats/Stats_ResultsStats/Stats_QualifyingStats/Teams/
// TeamMember/SquadTeams tables, matching neba-fwk's actual engine) and a real AppDbContext - this
// is what proves the raw SQL joins return the rows TournamentPlaceCalculator (covered in isolation
// elsewhere) expects, and covers the idempotency contract this backdoor action requires.
[IntegrationTest]
[Component("Legacy")]
[Collection(nameof(LegacyDatabasesTestScope))]
public sealed class SyncTournamentResultsJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    // Owned by LegacySqlServerFixture, not this class - it's one persistent database reused across
    // this class's tests and disposed once by the fixture at the end of the run, not per test.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;
    private ServiceProvider _serviceProvider = null!;
    private int _nextStatsId = 1;
    private int _nextSquadTeamsId = 1;

    // Ownership (and disposal) of the connection belongs to LegacySqlServerFixture via _legacyDatabase.
    private SqlConnection _legacyConnection => _legacyDatabase.Connection;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var services = new ServiceCollection();
        services.AddFusionCache().WithDefaultEntryOptions(options => options.Duration = TimeSpan.FromHours(1));
        _serviceProvider = services.BuildServiceProvider();

        // Same rationale as SyncSquadScoresSyncJobTests: real SQL Server (Testcontainers.MsSql),
        // matching neba-fwk's actual engine. One database for this test class, created once on the
        // shared container (see LegacySqlServerFixture) and reused across its tests; Respawn resets
        // the data before each test.
        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(SyncTournamentResultsJobTests), CreateSchemaAsync);
        await _legacyDatabase.ResetAsync();
    }

    private static async Task CreateSchemaAsync(SqlConnection connection)
    {
        await using var createStats = connection.CreateCommand();
        createStats.CommandText = """
            CREATE TABLE Stats (
                Id int PRIMARY KEY,
                BowlerId int NOT NULL,
                TournamentId int NOT NULL
            );
            CREATE TABLE Stats_ResultsStats (
                Id int PRIMARY KEY,
                Place int NULL,
                Payout numeric NOT NULL,
                Points int NOT NULL
            );
            CREATE TABLE Stats_QualifyingStats (
                Id int PRIMARY KEY,
                SquadId int NOT NULL,
                Score int NOT NULL,
                Games int NOT NULL,
                HighGame int NOT NULL
            );
            CREATE TABLE Teams (
                Id int PRIMARY KEY,
                TeamTournamentId int NOT NULL,
                Forfeit bit NOT NULL
            );
            CREATE TABLE TeamMember (
                Teams_Id int NOT NULL,
                Bowlers_Id int NOT NULL
            );
            CREATE TABLE SquadTeams (
                Id int PRIMARY KEY,
                TeamSquadId int NOT NULL,
                TeamId int NOT NULL,
                HighGame int NOT NULL
            );
            """;
        await createStats.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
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

    private async Task InsertResultsStatsAsync(int statsId, int? place, decimal payout, int points)
    {
        await using var insert = _legacyConnection.CreateCommand();
        insert.CommandText = "INSERT INTO Stats_ResultsStats (Id, Place, Payout, Points) VALUES (@Id, @Place, @Payout, @Points)";
        insert.Parameters.AddWithValue("@Id", statsId);
        insert.Parameters.AddWithValue("@Place", place.HasValue ? place.Value : DBNull.Value);
        insert.Parameters.AddWithValue("@Payout", payout);
        insert.Parameters.AddWithValue("@Points", points);
        await insert.ExecuteNonQueryAsync();
    }

    private async Task UpdateResultsStatsAsync(int statsId, int? place, decimal payout, int points)
    {
        await using var update = _legacyConnection.CreateCommand();
        update.CommandText = "UPDATE Stats_ResultsStats SET Place = @Place, Payout = @Payout, Points = @Points WHERE Id = @Id";
        update.Parameters.AddWithValue("@Id", statsId);
        update.Parameters.AddWithValue("@Place", place.HasValue ? place.Value : DBNull.Value);
        update.Parameters.AddWithValue("@Payout", payout);
        update.Parameters.AddWithValue("@Points", points);
        await update.ExecuteNonQueryAsync();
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

    private async Task InsertTeamAsync(int teamId, int legacyTournamentId, bool forfeit)
    {
        await using var insert = _legacyConnection.CreateCommand();
        insert.CommandText = "INSERT INTO Teams (Id, TeamTournamentId, Forfeit) VALUES (@Id, @TeamTournamentId, @Forfeit)";
        insert.Parameters.AddWithValue("@Id", teamId);
        insert.Parameters.AddWithValue("@TeamTournamentId", legacyTournamentId);
        insert.Parameters.AddWithValue("@Forfeit", forfeit);
        await insert.ExecuteNonQueryAsync();
    }

    private async Task InsertTeamMemberAsync(int teamId, int legacyBowlerId)
    {
        await using var insert = _legacyConnection.CreateCommand();
        insert.CommandText = "INSERT INTO TeamMember (Teams_Id, Bowlers_Id) VALUES (@TeamId, @BowlerId)";
        insert.Parameters.AddWithValue("@TeamId", teamId);
        insert.Parameters.AddWithValue("@BowlerId", legacyBowlerId);
        await insert.ExecuteNonQueryAsync();
    }

    private async Task InsertSquadTeamAsync(int teamId, int squadId, int highGame)
    {
        await using var insert = _legacyConnection.CreateCommand();
        insert.CommandText = "INSERT INTO SquadTeams (Id, TeamSquadId, TeamId, HighGame) VALUES (@Id, @SquadId, @TeamId, @HighGame)";
        insert.Parameters.AddWithValue("@Id", _nextSquadTeamsId++);
        insert.Parameters.AddWithValue("@SquadId", squadId);
        insert.Parameters.AddWithValue("@TeamId", teamId);
        insert.Parameters.AddWithValue("@HighGame", highGame);
        await insert.ExecuteNonQueryAsync();
    }

    private async Task<Tournament> CreateTournamentAsync(int legacyTournamentId, TournamentType? tournamentType, bool complete, CancellationToken ct, bool? statsEligible = null)
    {
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var tournament = TournamentFactory.Create(tournamentType: tournamentType, statsEligible: statsEligible, legacyId: legacyTournamentId, seasonId: season.Id);
        if (complete)
        {
            tournament.CompleteTournament(entryCount: 100);
        }

        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        return tournament;
    }

    private async Task<Bowler> CreateBowlerAsync(int legacyBowlerId, CancellationToken ct)
    {
        var bowler = BowlerFactory.Create(legacyId: legacyBowlerId);
        await _dbContext.Bowlers.AddAsync(bowler, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        return bowler;
    }

    // The publisher is a seam here; the event tests assert what it receives.
    private static IDomainEventPublisher CreatePublisher()
    {
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        publisher.Setup(p => p.Publish(It.IsAny<IDomainEvent>()));
        publisher.Setup(p => p.PublishAndClear(It.IsAny<IAggregateRoot>()));

        return publisher.Object;
    }

    // Records the events each PublishAndClear call saw. The mock does not clear them, so the copy is taken at call time.
    private static Mock<IDomainEventPublisher> CreateRecordingPublisher(
        List<(IAggregateRoot Aggregate, IReadOnlyList<IDomainEvent> Events)> calls)
    {
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        publisher
            .Setup(p => p.PublishAndClear(It.IsAny<IAggregateRoot>()))
            .Callback<IAggregateRoot>(aggregate => calls.Add((aggregate, [.. aggregate.DomainEvents])));

        return publisher;
    }

    private static Mock<IBackgroundJobClient> CreateRecordingJobClient(List<Job> createdJobs)
    {
        var client = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        client
            .Setup(c => c.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, _) => createdJobs.Add(job))
            .Returns("job-1");

        return client;
    }

    private async Task CreateTournamentWithStatusAsync(int legacyTournamentId, TournamentStatus status, CancellationToken ct)
    {
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);
        var tournament = TournamentFactory.Create(legacyId: legacyTournamentId, seasonId: season.Id, status: status);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();
    }

    private SyncTournamentResultsJob CreateJob(
        Mock<IManualInterventionNotifier>? manualInterventionNotifier = null,
        FakeLogger<SyncTournamentResultsJob>? logger = null,
        IDomainEventPublisher? publisher = null,
        AppDbContext? db = null,
        TimeProvider? timeProvider = null) =>
        new(
            db ?? _dbContext,
            _legacyConnection,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            publisher ?? CreatePublisher(),
            (manualInterventionNotifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            timeProvider ?? new FakeTimeProvider(SyncNow),
            logger ?? new FakeLogger<SyncTournamentResultsJob>());

    private static readonly DateTimeOffset SyncNow = new(2026, 11, 2, 15, 0, 0, TimeSpan.Zero);

    private Task<Tournament> ReloadTournamentAsync(int legacyTournamentId, CancellationToken ct) =>
        _dbContext.Tournaments
            .Include(t => t.Results)
            .Include(t => t.SkippedResults)
            .SingleAsync(t => t.LegacyId == legacyTournamentId, ct);

    // For syncs that post an unmapped or duplicate-row alert; the alert content has its own tests.
    private static Mock<IManualInterventionNotifier> AcceptingNotifier()
    {
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return notifier;
    }

    [Fact(DisplayName = "SyncAsync should log a warning and make no changes when the legacy tournament is not synced")]
    public async Task SyncAsync_ShouldLogWarningAndMakeNoChanges_WhenTournamentNotSynced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var fakeLogger = new FakeLogger<SyncTournamentResultsJob>();
        var job = CreateJob(logger: fakeLogger);

        // Act - Strict notifier mock: any NotifyAsync call without a setup would throw.
        await job.SyncAsync(999, ct);

        // Assert
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("999");
    }

    [Fact(DisplayName = "SyncAsync should record a singles result for an already-placed bowler and fill a missing place from qualifying stats")]
    public async Task SyncAsync_ShouldRecordAlreadyPlacedAndFillMissingSinglesPlace()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var placedBowler = await CreateBowlerAsync(100, ct);
        var cutBowler = await CreateBowlerAsync(200, ct);

        var placedStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(placedStatsId, place: 1, payout: 500m, points: 100);
        await InsertQualifyingStatsAsync(placedStatsId, squadId: 1, score: 1400, games: 6, highGame: 250);

        var cutStatsId = await InsertStatsAsync(200, 42);
        await InsertResultsStatsAsync(cutStatsId, place: null, payout: 0m, points: 50);
        await InsertQualifyingStatsAsync(cutStatsId, squadId: 1, score: 1100, games: 6, highGame: 200);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var tournament = await ReloadTournamentAsync(42, ct);
        var placedResult = tournament.Results.Single(r => r.BowlerId == placedBowler.Id);
        placedResult.Place.ShouldBe(1);
        placedResult.PrizeMoney.ShouldBe(500m);
        placedResult.Points.ShouldBe(100);

        var cutResult = tournament.Results.Single(r => r.BowlerId == cutBowler.Id);
        cutResult.Place.ShouldBe(2);
        cutResult.PrizeMoney.ShouldBe(0m);
        cutResult.Points.ShouldBe(50);
    }

    [Fact(DisplayName = "SyncAsync should start a youth bowler's new result as scholarship and keep a later unmark")]
    public async Task SyncAsync_ShouldMarkYouthResultOnce()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var youth = BowlerFactory.Create(legacyId: 100, dateOfBirth: new DateOnly(2015, 1, 1));
        await using (var db = fixture.CreateDbContext())
        {
            db.Bowlers.Add(youth);
            await db.SaveChangesAsync(ct);
        }

        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);

        // Act: a fresh context for each step, so nothing is read from an earlier step's tracked copy.
        await SyncAsync();
        var first = await ReadMarkAsync();

        await using (var db = fixture.CreateDbContext())
        {
            var stored = await db.Tournaments.Include(t => t.Results).SingleAsync(t => t.LegacyId == 42, ct);
            stored.SetResultScholarship(youth.Id, false, youth.DateOfBirth);
            await db.SaveChangesAsync(ct);
        }

        await SyncAsync();

        // Assert
        first.ShouldBeTrue();
        (await ReadMarkAsync()).ShouldBeFalse();

        async Task SyncAsync()
        {
            await using var db = fixture.CreateDbContext();
            await CreateJob(db: db).SyncAsync(42, ct);
        }

        async Task<bool> ReadMarkAsync()
        {
            await using var db = fixture.CreateDbContext();
            var stored = await db.Tournaments.Include(t => t.Results).SingleAsync(t => t.LegacyId == 42, ct);
            return stored.Results.Single().IsScholarship;
        }
    }

    [Fact(DisplayName = "SyncAsync should evict the tournament, champions and Hall of Fame points cache tags after saving")]
    public async Task SyncAsync_ShouldEvictTournamentAndChampionsCacheTags_AfterSaving()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);

        var placedStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(placedStatsId, place: 1, payout: 500m, points: 100);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string tournamentCacheKey = "results-tournament-cache-test";
        const string championsCacheKey = "results-champions-cache-test";
        await cache.GetOrSetAsync(tournamentCacheKey, _ => Task.FromResult("stale-cached-value"), tags: [$"neba:tournaments:{tournament.Id}"], token: ct);
        await cache.GetOrSetAsync(championsCacheKey, _ => Task.FromResult("stale-cached-value"), tags: ["neba:tournaments:champions"], token: ct);
        const string pointsCacheKey = "results-points-cache-test";
        await cache.GetOrSetAsync(pointsCacheKey, _ => Task.FromResult("stale-cached-value"), tags: ["neba:hall-of-fame:points"], token: ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert - a stale cached value would be returned by GetOrSetAsync instead of invoking the factory.
        var tournamentValueAfterSync = await cache.GetOrSetAsync(tournamentCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        tournamentValueAfterSync.ShouldBe("fresh-value");
        var championsValueAfterSync = await cache.GetOrSetAsync(championsCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        championsValueAfterSync.ShouldBe("fresh-value");
        var pointsValueAfterSync = await cache.GetOrSetAsync(pointsCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        pointsValueAfterSync.ShouldBe("fresh-value");
    }

    [Fact(DisplayName = "SyncAsync should evict the cached titles of each winner, and only the winners")]
    public async Task SyncAsync_ShouldEvictWinnersTitlesCache_AndNotOtherBowlers()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var winner = await CreateBowlerAsync(100, ct);
        var runnerUp = await CreateBowlerAsync(200, ct);

        var winnerStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(winnerStatsId, place: 1, payout: 500m, points: 100);
        var runnerUpStatsId = await InsertStatsAsync(200, 42);
        await InsertResultsStatsAsync(runnerUpStatsId, place: 2, payout: 300m, points: 80);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var winnerTitles = CacheDescriptors.Bowlers.Titles(winner.Id);
        var runnerUpTitles = CacheDescriptors.Bowlers.Titles(runnerUp.Id);
        await cache.GetOrSetAsync(winnerTitles.Key, _ => Task.FromResult("stale-cached-value"), tags: winnerTitles.Tags, token: ct);
        await cache.GetOrSetAsync(runnerUpTitles.Key, _ => Task.FromResult("stale-cached-value"), tags: runnerUpTitles.Tags, token: ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        (await cache.GetOrSetAsync(winnerTitles.Key, _ => Task.FromResult("fresh-value"), token: ct)).ShouldBe("fresh-value");
        (await cache.GetOrSetAsync(runnerUpTitles.Key, _ => Task.FromResult("fresh-value"), token: ct)).ShouldBe("stale-cached-value");
    }

    [Theory(DisplayName = "SyncAsync should evict the cached titles of a former winner")]
    [InlineData(false, TestDisplayName = "when a re-sync moves them to second place")]
    [InlineData(true, TestDisplayName = "when a re-sync skips them")]
    public async Task SyncAsync_ShouldEvictFormerWinnersTitlesCache(bool skipped)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var formerWinner = await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);
        await CreateJob().SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();

        if (skipped)
        {
            // A second row makes the bowler a duplicate, which removes the stored result.
            var secondStatsId = await InsertStatsAsync(100, 42);
            await InsertResultsStatsAsync(secondStatsId, place: 2, payout: 300m, points: 90);
        }
        else
        {
            await UpdateResultsStatsAsync(statsId, place: 2, payout: 300m, points: 90);
        }

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var titles = CacheDescriptors.Bowlers.Titles(formerWinner.Id);
        await cache.GetOrSetAsync(titles.Key, _ => Task.FromResult("stale-cached-value"), tags: titles.Tags, token: ct);

        // Act
        await CreateJob(manualInterventionNotifier: AcceptingNotifier()).SyncAsync(42, ct);

        // Assert
        (await cache.GetOrSetAsync(titles.Key, _ => Task.FromResult("fresh-value"), token: ct)).ShouldBe("fresh-value");
    }

    [Fact(DisplayName = "SyncAsync should restore a skipped bowler's scholarship mark once the Software row is fixed")]
    public async Task SyncAsync_ShouldRestoreScholarshipMark_AfterSkip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);
        await CreateJob().SyncAsync(42, ct);
        // No birth date, so only a kept mark can bring this back as true.
        await _dbContext.Database.ExecuteSqlRawAsync("UPDATE app.tournament_results SET is_scholarship = true", ct);
        _dbContext.ChangeTracker.Clear();

        var secondStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(secondStatsId, place: 2, payout: 300m, points: 90);
        await CreateJob(manualInterventionNotifier: AcceptingNotifier()).SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
#pragma warning disable DAP005
        await _legacyConnection.ExecuteAsync(
            "DELETE FROM Stats_ResultsStats WHERE Id = @Id", new { Id = secondStatsId });
        await _legacyConnection.ExecuteAsync("DELETE FROM Stats WHERE Id = @Id", new { Id = secondStatsId });
#pragma warning restore DAP005

        // Act
        await CreateJob().SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();

        // Assert
        (await ReloadTournamentAsync(42, ct)).Results.ShouldHaveSingleItem().IsScholarship.ShouldBeTrue();
    }

    [Fact(DisplayName = "SyncAsync should evict the cached reads of the next tournament, which show these winners as defenders")]
    public async Task SyncAsync_ShouldEvictSuccessorCache_AfterSaving()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);

        var successor = TournamentFactory.Create(
            tournamentType: TournamentType.Singles,
            startDate: tournament.EndDate.AddYears(1),
            endDate: tournament.EndDate.AddYears(1),
            seasonId: tournament.SeasonId,
            previousTournament: PreviousTournamentFactsFactory.Create(tournament.Id, TournamentType.Singles, tournament.EndDate));
        await _dbContext.Tournaments.AddAsync(successor, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        var placedStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(placedStatsId, place: 1, payout: 500m, points: 100);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("successor-detail", _ => Task.FromResult("stale-cached-value"), tags: [$"neba:tournaments:{successor.Id}"], token: ct);

        // Act
        await CreateJob().SyncAsync(42, ct);

        // Assert
        (await cache.GetOrSetAsync("successor-detail", _ => Task.FromResult("fresh-value"), token: ct)).ShouldBe("fresh-value");
    }

    [Theory(DisplayName = "SyncAsync should evict the season stats cache tag only when the tournament is stats eligible")]
    [InlineData(true, "fresh-value")]
    [InlineData(false, "stale-cached-value")]
    public async Task SyncAsync_ShouldEvictSeasonStatsCacheTag_OnlyWhenStatsEligible(bool statsEligible, string expectedValue)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct, statsEligible);
        await CreateBowlerAsync(100, ct);

        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string statsCacheKey = "results-season-stats-cache-test";
        await cache.GetOrSetAsync(statsCacheKey, _ => Task.FromResult("stale-cached-value"), tags: [$"neba:stats:seasons:{tournament.SeasonId}"], token: ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var valueAfterSync = await cache.GetOrSetAsync(statsCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        valueAfterSync.ShouldBe(expectedValue);
    }

    [Fact(DisplayName = "SyncAsync should place a non-advancing team roster together, excluding a forfeited roster")]
    public async Task SyncAsync_ShouldPlaceNonAdvancingRosterTogether_ExcludingForfeitedRoster()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Doubles, complete: true, ct);
        var advancedBowler = await CreateBowlerAsync(100, ct);
        var cutBowlerA = await CreateBowlerAsync(200, ct);
        var cutBowlerB = await CreateBowlerAsync(201, ct);
        var forfeitedBowler = await CreateBowlerAsync(300, ct);

        var advancedStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(advancedStatsId, place: 1, payout: 1000m, points: 200);

        var cutAStatsId = await InsertStatsAsync(200, 42);
        await InsertResultsStatsAsync(cutAStatsId, place: null, payout: 0m, points: 50);
        await InsertQualifyingStatsAsync(cutAStatsId, squadId: 1, score: 900, games: 6, highGame: 180);

        var cutBStatsId = await InsertStatsAsync(201, 42);
        await InsertResultsStatsAsync(cutBStatsId, place: null, payout: 0m, points: 50);
        await InsertQualifyingStatsAsync(cutBStatsId, squadId: 1, score: 850, games: 6, highGame: 170);

        var forfeitStatsId = await InsertStatsAsync(300, 42);
        await InsertResultsStatsAsync(forfeitStatsId, place: null, payout: 0m, points: 50);
        // Highest raw score of anyone missing a place - must still lose to the cut roster because it's forfeited.
        await InsertQualifyingStatsAsync(forfeitStatsId, squadId: 1, score: 9999, games: 6, highGame: 300);

        await InsertTeamAsync(teamId: 1000, legacyTournamentId: 42, forfeit: false);
        await InsertTeamMemberAsync(teamId: 1000, legacyBowlerId: 200);
        await InsertTeamMemberAsync(teamId: 1000, legacyBowlerId: 201);
        await InsertSquadTeamAsync(teamId: 1000, squadId: 1, highGame: 190);

        await InsertTeamAsync(teamId: 2000, legacyTournamentId: 42, forfeit: true);
        await InsertTeamMemberAsync(teamId: 2000, legacyBowlerId: 300);
        await InsertSquadTeamAsync(teamId: 2000, squadId: 1, highGame: 300);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.Results.Single(r => r.BowlerId == advancedBowler.Id).Place.ShouldBe(1);

        var cutAResult = tournament.Results.Single(r => r.BowlerId == cutBowlerA.Id);
        var cutBResult = tournament.Results.Single(r => r.BowlerId == cutBowlerB.Id);
        cutAResult.Place.ShouldBe(2);
        cutBResult.Place.ShouldBe(2);

        // The forfeited bowler's roster contributes no ranked entry - they land past the cut roster.
        tournament.Results.Single(r => r.BowlerId == forfeitedBowler.Id).Place.ShouldBe(3);
    }

    [Fact(DisplayName = "SyncAsync should reduce a roster's re-entry across two SquadTeams rows to its best composite entry")]
    public async Task SyncAsync_ShouldReduceRosterReentry_ToBestCompositeEntry()
    {
        // Arrange - roster {A,B} re-entered: squad 1 composite worse than squad 2 composite.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Doubles, complete: true, ct);
        var bowlerA = await CreateBowlerAsync(100, ct);
        var bowlerB = await CreateBowlerAsync(101, ct);
        var otherBowlerC = await CreateBowlerAsync(200, ct);
        var otherBowlerD = await CreateBowlerAsync(201, ct);

        var aStatsSquad1 = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(aStatsSquad1, place: null, payout: 0m, points: 50);
        await InsertQualifyingStatsAsync(aStatsSquad1, squadId: 1, score: 500, games: 3, highGame: 180);

        var aStatsSquad2 = await InsertStatsAsync(100, 42);
        await InsertQualifyingStatsAsync(aStatsSquad2, squadId: 2, score: 700, games: 3, highGame: 240);

        var bStatsSquad1 = await InsertStatsAsync(101, 42);
        await InsertResultsStatsAsync(bStatsSquad1, place: null, payout: 0m, points: 50);
        await InsertQualifyingStatsAsync(bStatsSquad1, squadId: 1, score: 480, games: 3, highGame: 170);

        var bStatsSquad2 = await InsertStatsAsync(101, 42);
        await InsertQualifyingStatsAsync(bStatsSquad2, squadId: 2, score: 650, games: 3, highGame: 230);

        // Lower-scoring competing roster so the winning squad's higher rank is observable.
        var cStats = await InsertStatsAsync(200, 42);
        await InsertResultsStatsAsync(cStats, place: null, payout: 0m, points: 50);
        await InsertQualifyingStatsAsync(cStats, squadId: 1, score: 100, games: 3, highGame: 60);
        var dStats = await InsertStatsAsync(201, 42);
        await InsertResultsStatsAsync(dStats, place: null, payout: 0m, points: 50);
        await InsertQualifyingStatsAsync(dStats, squadId: 1, score: 100, games: 3, highGame: 60);

        await InsertTeamAsync(teamId: 1000, legacyTournamentId: 42, forfeit: false);
        await InsertTeamMemberAsync(1000, 100);
        await InsertTeamMemberAsync(1000, 101);
        await InsertSquadTeamAsync(1000, squadId: 1, highGame: 185);
        await InsertSquadTeamAsync(1000, squadId: 2, highGame: 245); // this is the counting entry's HighGame

        await InsertTeamAsync(teamId: 2000, legacyTournamentId: 42, forfeit: false);
        await InsertTeamMemberAsync(2000, 200);
        await InsertTeamMemberAsync(2000, 201);
        await InsertSquadTeamAsync(2000, squadId: 1, highGame: 65);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert - roster {A,B}'s squad-2 composite (1350) outranks roster {C,D}'s (200)
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.Results.Single(r => r.BowlerId == bowlerA.Id).Place.ShouldBe(1);
        tournament.Results.Single(r => r.BowlerId == bowlerB.Id).Place.ShouldBe(1);
        tournament.Results.Single(r => r.BowlerId == otherBowlerC.Id).Place.ShouldBe(2);
        tournament.Results.Single(r => r.BowlerId == otherBowlerD.Id).Place.ShouldBe(2);
    }

    [Fact(DisplayName = "SyncAsync should skip an unmapped bowler, log a warning, and post a manual-intervention alert flagging the team-tournament caveat")]
    public async Task SyncAsync_ShouldSkipUnmappedBowlerAndPostTeamAwareAlert_WhenBowlerHasNoWebsiteMatch()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Doubles, complete: true, ct);

        var unmappedStatsId = await InsertStatsAsync(999, 42);
        await InsertResultsStatsAsync(unmappedStatsId, place: 1, payout: 500m, points: 100);

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        DiscordAlert? postedAlert = null;
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlert = alert)
            .Returns(Task.CompletedTask);

        var fakeLogger = new FakeLogger<SyncTournamentResultsJob>();
        var job = CreateJob(manualInterventionNotifier: manualInterventionNotifier, logger: fakeLogger);

        // Act
        await job.SyncAsync(42, ct);

        // Assert - the captured alert proves NotifyAsync was called.
        postedAlert.ShouldNotBeNull();
        postedAlert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        postedAlert.Body.ShouldContain("team", Case.Insensitive);
        postedAlert.Metadata.ShouldNotBeNull();
        postedAlert.Metadata["LegacyTournamentId"].ShouldBe("42");
        postedAlert.Metadata["TournamentFormat"].ShouldBe("Team");
        postedAlert.Metadata["UnsyncedBowlerCount"].ShouldBe("1");
        postedAlert.Metadata["LegacyBowlerIds"].ShouldBe("999");
        fakeLogger.Collector.GetSnapshot().ShouldContain(r => r.Level == LogLevel.Warning && r.Message.Contains("999", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "SyncAsync should skip a bowler with no Place and no qualifying stats, logging a warning")]
    public async Task SyncAsync_ShouldSkipUnplaceableBowler_WhenNoPlaceAndNoQualifyingStats()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);

        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: null, payout: 0m, points: 50); // no-show: no qualifying row at all

        var fakeLogger = new FakeLogger<SyncTournamentResultsJob>();
        var job = CreateJob(logger: fakeLogger);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.Results.ShouldBeEmpty();
        fakeLogger.Collector.GetSnapshot().ShouldContain(r => r.Level == LogLevel.Warning && r.Message.Contains("100", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "SyncAsync should log an error, post a manual-intervention alert, and skip a bowler with more than one Stats_ResultsStats row, without throwing")]
    public async Task SyncAsync_ShouldLogErrorAndSkip_WhenBowlerHasMultipleResultRows()
    {
        // Arrange - data anomaly: two Stats rows for the same bowler, each with its own ResultsStats row.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);

        var firstStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(firstStatsId, place: 1, payout: 500m, points: 100);
        var secondStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(secondStatsId, place: 2, payout: 300m, points: 90);

        var fakeLogger = new FakeLogger<SyncTournamentResultsJob>();

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        DiscordAlert? postedAlert = null;
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlert = alert)
            .Returns(Task.CompletedTask);

        var job = CreateJob(manualInterventionNotifier: manualInterventionNotifier, logger: fakeLogger);

        // Act & Assert
        await Should.NotThrowAsync(() => job.SyncAsync(42, ct));

        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.Results.ShouldBeEmpty();
        fakeLogger.Collector.GetSnapshot().ShouldContain(r => r.Level == LogLevel.Error && r.Message.Contains("100", StringComparison.Ordinal));

        // The captured alert's content below already proves NotifyAsync was called.
        postedAlert.ShouldNotBeNull();
        postedAlert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        postedAlert.Metadata.ShouldNotBeNull();
        postedAlert.Metadata["LegacyTournamentId"].ShouldBe("42");
        postedAlert.Metadata["DuplicateBowlerCount"].ShouldBe("1");
        postedAlert.Metadata["LegacyBowlerIds"].ShouldBe("100");
    }

    [Fact(DisplayName = "SyncAsync should post one alert listing every bowler with more than one Stats_ResultsStats row")]
    public async Task SyncAsync_ShouldPostSingleAlert_WhenSeveralBowlersHaveMultipleResultRows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        await CreateBowlerAsync(200, ct);

        foreach (var legacyBowlerId in new[] { 100, 200 })
        {
            var firstStatsId = await InsertStatsAsync(legacyBowlerId, 42);
            await InsertResultsStatsAsync(firstStatsId, place: 1, payout: 500m, points: 100);
            var secondStatsId = await InsertStatsAsync(legacyBowlerId, 42);
            await InsertResultsStatsAsync(secondStatsId, place: 2, payout: 300m, points: 90);
        }

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        var postedAlerts = new List<DiscordAlert>();
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlerts.Add(alert))
            .Returns(Task.CompletedTask);

        var job = CreateJob(manualInterventionNotifier: manualInterventionNotifier);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var alert = postedAlerts.ShouldHaveSingleItem();
        alert.Metadata.ShouldNotBeNull();
        alert.Metadata["DuplicateBowlerCount"].ShouldBe("2");
        alert.Metadata["LegacyBowlerIds"].ShouldBe("100, 200");
    }

    [Fact(DisplayName = "SyncAsync should save results for clean rows even when the duplicate-row alert fails to post")]
    public async Task SyncAsync_ShouldSaveCleanResults_WhenDuplicateAlertFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        await CreateBowlerAsync(200, ct);

        var cleanStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(cleanStatsId, place: 1, payout: 500m, points: 100);

        var firstStatsId = await InsertStatsAsync(200, 42);
        await InsertResultsStatsAsync(firstStatsId, place: 2, payout: 300m, points: 90);
        var secondStatsId = await InsertStatsAsync(200, 42);
        await InsertResultsStatsAsync(secondStatsId, place: 3, payout: 200m, points: 80);

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("webhook down"));

        var job = CreateJob(manualInterventionNotifier: manualInterventionNotifier);

        // Act
        await Should.ThrowAsync<InvalidOperationException>(() => job.SyncAsync(42, ct));

        // Assert
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.Results.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "SyncAsync should query only the rows for the requested legacy tournament id")]
    public async Task SyncAsync_ShouldQueryOnlyRowsForRequestedTournamentId()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateTournamentAsync(43, TournamentType.Singles, complete: true, ct);
        var bowler = await CreateBowlerAsync(100, ct);
        await CreateBowlerAsync(200, ct);

        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);

        var otherTournamentStatsId = await InsertStatsAsync(200, 43);
        await InsertResultsStatsAsync(otherTournamentStatsId, place: 1, payout: 500m, points: 100);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var tournament = await ReloadTournamentAsync(42, ct);
        var result = tournament.Results.ShouldHaveSingleItem();
        result.BowlerId.ShouldBe(bowler.Id);

        var otherTournament = await ReloadTournamentAsync(43, ct);
        otherTournament.Results.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should not duplicate results when run twice for the same legacy tournament id")]
    public async Task SyncAsync_ShouldNotDuplicateResults_WhenRunTwice()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var bowler = await CreateBowlerAsync(100, ct);

        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);

        var fakeLogger = new FakeLogger<SyncTournamentResultsJob>();
        var job = CreateJob(logger: fakeLogger);

        // Act
        await job.SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        await job.SyncAsync(42, ct);

        // Assert
        var tournament = await ReloadTournamentAsync(42, ct);
        var result = tournament.Results.ShouldHaveSingleItem();
        result.BowlerId.ShouldBe(bowler.Id);
    }

    [Fact(DisplayName = "SyncAsync should update an already-recorded result when the legacy points, place or prize money changed")]
    public async Task SyncAsync_ShouldUpdateExistingResult_WhenLegacyValuesChanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var bowler = await CreateBowlerAsync(100, ct);

        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);

        var job = CreateJob();
        await job.SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        var originalResultId = (await ReloadTournamentAsync(42, ct)).Results.Single().Id;
        _dbContext.ChangeTracker.Clear();

        await UpdateResultsStatsAsync(statsId, place: 2, payout: 250m, points: 60);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var tournament = await ReloadTournamentAsync(42, ct);
        var result = tournament.Results.ShouldHaveSingleItem();
        result.Id.ShouldBe(originalResultId);
        result.BowlerId.ShouldBe(bowler.Id);
        result.Place.ShouldBe(2);
        result.PrizeMoney.ShouldBe(250m);
        result.Points.ShouldBe(60);
    }

    [Fact(DisplayName = "SyncAsync should call PublishAndClear once with a tournament holding one TournamentResultsRecorded on the first sync")]
    public async Task SyncAsync_ShouldPublishResultsRecorded_OnFirstSync()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);

        var calls = new List<(IAggregateRoot Aggregate, IReadOnlyList<IDomainEvent> Events)>();
        var publisher = CreateRecordingPublisher(calls);
        var job = CreateJob(publisher: publisher.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var (aggregate, events) = calls.ShouldHaveSingleItem();
        var published = aggregate.ShouldBeOfType<Tournament>();
        published.LegacyId.ShouldBe(42);
        var domainEvent = events.ShouldHaveSingleItem().ShouldBeOfType<TournamentResultsRecorded>();
        domainEvent.TournamentId.ShouldBe(published.Id);
    }

    [Fact(DisplayName = "SyncAsync should still publish TournamentResultsRecorded on a re-sync that adds no rows")]
    public async Task SyncAsync_ShouldPublishResultsRecorded_WhenReSyncAddsNoRows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);
        await CreateJob().SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();

        var calls = new List<(IAggregateRoot Aggregate, IReadOnlyList<IDomainEvent> Events)>();
        var publisher = CreateRecordingPublisher(calls);
        var job = CreateJob(publisher: publisher.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var (aggregate, events) = calls.ShouldHaveSingleItem();
        var published = aggregate.ShouldBeOfType<Tournament>();
        published.Results.ShouldHaveSingleItem();
        events.ShouldHaveSingleItem().ShouldBeOfType<TournamentResultsRecorded>().TournamentId.ShouldBe(published.Id);
    }

    [Theory(DisplayName = "SyncAsync should log LogLegacyResultsNotMarkedRecorded with ids only and publish no results event when the tournament is Scheduled or Cancelled")]
    [InlineData("Scheduled")]
    [InlineData("Cancelled")]
    public async Task SyncAsync_ShouldLogNotMarkedRecordedAndPublishNoResultsEvent_WhenTournamentIsNotFinalized(string statusName)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentWithStatusAsync(42, TournamentStatus.FromName(statusName), ct);

        var calls = new List<(IAggregateRoot Aggregate, IReadOnlyList<IDomainEvent> Events)>();
        var publisher = CreateRecordingPublisher(calls);
        var fakeLogger = new FakeLogger<SyncTournamentResultsJob>();
        var job = CreateJob(logger: fakeLogger, publisher: publisher.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        // The skipped-rows replace is refused for the same reason, so it logs its error code too.
        var records = fakeLogger.Collector.GetSnapshot();
        var record = records.Single(r => r.Level == LogLevel.Warning);
        record.Message.ShouldBe(
            "Results synced for legacy tournament 42 but the tournament cannot signal them: "
            + TournamentErrors.TournamentNotFinalized.Description);
        records.ShouldAllBe(r => !r.Message.Contains(TournamentFactory.ValidName, StringComparison.Ordinal));
        records.Single(r => r.Level == LogLevel.Error).Message.ShouldBe(
            "Skipped result rows for legacy tournament 42 could not be recorded: Tournament.NotFinalized");
        calls.ShouldHaveSingleItem().Events.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should publish nothing, and save neither skipped rows nor ResultsRecordedAt, when SaveChangesAsync throws")]
    public async Task SyncAsync_ShouldPublishNothing_WhenSaveChangesThrows()
    {
        // Arrange - the unmapped row gives the save a skipped row to write; alerts go out after the save, so the
        // strict notifier needs no setup.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);
        var unmappedStatsId = await InsertStatsAsync(999, 42);
        await InsertResultsStatsAsync(unmappedStatsId, place: 2, payout: 300m, points: 90);

        var saveInterceptor = new FailOnNthSaveInterceptor();
        saveInterceptor.FailOnCall(1, new InvalidOperationException("boom"));
        await using var failingDb = fixture.CreateDbContext(saveInterceptor);
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        var job = CreateJob(publisher: publisher.Object, db: failingDb);

        // Act
        await Should.ThrowAsync<InvalidOperationException>(() => job.SyncAsync(42, ct));

        // Assert - one save: neither the skipped row nor the timestamp reached the database.
        publisher.VerifyNoOtherCalls();
        var saved = await ReloadTournamentAsync(42, ct);
        saved.SkippedResults.ShouldBeEmpty();
        saved.ResultsRecordedAt.ShouldBeNull();
        saved.Results.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should set ResultsRecordedAt to the clock's time and overwrite it on a later sync")]
    public async Task SyncAsync_ShouldSetAndOverwriteResultsRecordedAt()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);
        var clock = new FakeTimeProvider(SyncNow);
        var job = CreateJob(timeProvider: clock);

        // Act
        await job.SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        var first = (await ReloadTournamentAsync(42, ct)).ResultsRecordedAt;
        _dbContext.ChangeTracker.Clear();
        clock.Advance(TimeSpan.FromDays(3));
        await job.SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        var second = (await ReloadTournamentAsync(42, ct)).ResultsRecordedAt;

        // Assert
        first.ShouldBe(SyncNow);
        second.ShouldBe(SyncNow.AddDays(3));
    }

    [Fact(DisplayName = "SyncAsync should store an unmapped bowler as a skipped row with the Software's prize money")]
    public async Task SyncAsync_ShouldStoreSkippedRow_WhenBowlerUnmapped()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var statsId = await InsertStatsAsync(999, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);

        // Act
        await CreateJob(manualInterventionNotifier: AcceptingNotifier()).SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var skipped = (await ReloadTournamentAsync(42, ct)).SkippedResults.ShouldHaveSingleItem();
        skipped.LegacyBowlerId.ShouldBe(999);
        skipped.Reason.ShouldBe(SkippedResultReason.UnmappedBowler);
        skipped.RowCount.ShouldBe(1);
        skipped.SoftwarePrizeMoney.ShouldBe(500m);
        skipped.ErrorCode.ShouldBeNull();
    }

    [Fact(DisplayName = "SyncAsync should store a bowler with more than one result row as one skipped row with the summed money and the row count")]
    public async Task SyncAsync_ShouldStoreSummedSkippedRow_WhenBowlerHasDuplicateRows()
    {
        // Arrange - the test schema's Payout is numeric(18,0), so whole dollars only.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var firstStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(firstStatsId, place: 1, payout: 500m, points: 100);
        var secondStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(secondStatsId, place: 2, payout: 300m, points: 90);

        // Act
        await CreateJob(manualInterventionNotifier: AcceptingNotifier()).SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var skipped = (await ReloadTournamentAsync(42, ct)).SkippedResults.ShouldHaveSingleItem();
        skipped.LegacyBowlerId.ShouldBe(100);
        skipped.Reason.ShouldBe(SkippedResultReason.DuplicateRows);
        skipped.RowCount.ShouldBe(2);
        skipped.SoftwarePrizeMoney.ShouldBe(800m);
    }

    [Fact(DisplayName = "SyncAsync should store a bowler who cannot be placed as a skipped row")]
    public async Task SyncAsync_ShouldStoreSkippedRow_WhenBowlerCannotBePlaced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: null, payout: 0m, points: 50); // no qualifying row

        // Act
        await CreateJob().SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var skipped = (await ReloadTournamentAsync(42, ct)).SkippedResults.ShouldHaveSingleItem();
        skipped.LegacyBowlerId.ShouldBe(100);
        skipped.Reason.ShouldBe(SkippedResultReason.CannotBePlaced);
        skipped.RowCount.ShouldBe(1);
        skipped.SoftwarePrizeMoney.ShouldBe(0m);
    }

    [Fact(DisplayName = "SyncAsync should store a rejected row with the error code and never the description")]
    public async Task SyncAsync_ShouldStoreErrorCode_WhenResultRejected()
    {
        // Arrange - negative points fail TournamentResult validation.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 200m, points: -5);

        // Act
        await CreateJob().SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.Results.ShouldBeEmpty();
        var skipped = tournament.SkippedResults.ShouldHaveSingleItem();
        skipped.Reason.ShouldBe(SkippedResultReason.Rejected);
        skipped.ErrorCode.ShouldBe("TournamentResult.Points.Invalid");
        skipped.SoftwarePrizeMoney.ShouldBe(200m);
    }

    [Fact(DisplayName = "SyncAsync should drop a skipped row on a re-sync once the bowler is linked, and record the result")]
    public async Task SyncAsync_ShouldDropSkippedRow_WhenBowlerLinkedBeforeReSync()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var statsId = await InsertStatsAsync(999, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);
        await CreateJob(manualInterventionNotifier: AcceptingNotifier()).SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        var bowler = await CreateBowlerAsync(999, ct);

        // Act - strict notifier with no setup: nothing is unmapped now, so no alert.
        await CreateJob().SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.SkippedResults.ShouldBeEmpty();
        tournament.Results.ShouldHaveSingleItem().BowlerId.ShouldBe(bowler.Id);
    }

    [Fact(DisplayName = "SyncAsync should remove a stored result when a re-sync skips that bowler")]
    public async Task SyncAsync_ShouldRemoveOldResult_WhenBowlerNowSkipped()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var firstStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(firstStatsId, place: 1, payout: 500m, points: 100);
        await CreateJob().SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        var secondStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(secondStatsId, place: 2, payout: 300m, points: 90);

        // Act
        await CreateJob(manualInterventionNotifier: AcceptingNotifier()).SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.Results.ShouldBeEmpty();
        tournament.SkippedResults.ShouldHaveSingleItem().Reason.ShouldBe(SkippedResultReason.DuplicateRows);
    }

    [Fact(DisplayName = "SyncAsync should log the error code and still record the results when the skipped rows are refused")]
    public async Task SyncAsync_ShouldLogCodeAndStillRecord_WhenSkippedRowsRefused()
    {
        // Arrange - a negative Software payout fails SkippedTournamentResult's "software_prize_money >= 0" rule.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var statsId = await InsertStatsAsync(999, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: -100m, points: 100);
        var fakeLogger = new FakeLogger<SyncTournamentResultsJob>();

        // Act
        await CreateJob(manualInterventionNotifier: AcceptingNotifier(), logger: fakeLogger).SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.SkippedResults.ShouldBeEmpty();
        tournament.ResultsRecordedAt.ShouldBe(SyncNow);
        fakeLogger.Collector.GetSnapshot().ShouldContain(r =>
            r.Level == LogLevel.Error
            && r.Message == "Skipped result rows for legacy tournament 42 could not be recorded: SkippedTournamentResult.SoftwarePrizeMoney.Invalid");
    }

    [Fact(DisplayName = "SyncAsync with the real interceptor and publisher should enqueue exactly one TournamentResultsRecorded job on the first sync")]
    public async Task SyncAsync_ShouldEnqueueExactlyOneJob_WhenInterceptorAndExplicitPublishBothRun()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);

        var createdJobs = new List<Job>();
        var publisher = new DomainEventPublisher(CreateRecordingJobClient(createdJobs).Object);
        await using var interceptedDb = fixture.CreateDbContext(new DomainEventDispatcherInterceptor(publisher));
        var job = CreateJob(publisher: publisher, db: interceptedDb);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var enqueued = createdJobs.ShouldHaveSingleItem();
        enqueued.Type.ShouldBe(typeof(IDomainEventJob<TournamentResultsRecorded>));
    }

    [Fact(DisplayName = "SyncAsync with the real interceptor and publisher should enqueue exactly one job on a re-sync that adds no rows")]
    public async Task SyncAsync_ShouldEnqueueExactlyOneJob_WhenReSyncAddsNoRows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);
        await CreateJob().SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();

        var createdJobs = new List<Job>();
        var publisher = new DomainEventPublisher(CreateRecordingJobClient(createdJobs).Object);
        await using var interceptedDb = fixture.CreateDbContext(new DomainEventDispatcherInterceptor(publisher));
        var job = CreateJob(publisher: publisher, db: interceptedDb);

        // Act
        await job.SyncAsync(42, ct);

        // Assert - the explicit PublishAndClear covers the case where EF skips SavedChanges on a no-row save.
        var enqueued = createdJobs.ShouldHaveSingleItem();
        enqueued.Type.ShouldBe(typeof(IDomainEventJob<TournamentResultsRecorded>));
    }

    [Fact(DisplayName = "SyncAsync should evict the eligible-bowlers cache tag after saving")]
    public async Task SyncAsync_ShouldEvictEligibleBowlersCacheTag_WhenResultsAreSaved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string key = "eligible-bowlers-cache-test";
        await cache.GetOrSetAsync(key, _ => Task.FromResult("stale-cached-value"), tags: [CacheDescriptors.Tournaments.EligibleBowlersTag], token: ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        (await cache.GetOrSetAsync(key, _ => Task.FromResult("fresh-value"), token: ct)).ShouldBe("fresh-value");
    }
}