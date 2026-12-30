using System.Diagnostics.CodeAnalysis;

using Hangfire;
using Hangfire.Common;
using Hangfire.States;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Tournaments.Complete;
using Neba.Api.Legacy.Tournaments.Stats;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Legacy.Tournaments.Complete;

// This job's whole job is "complete, then chain" - covered separately from the endpoint test
// (which only proves CompleteTournamentSyncJob gets enqueued) and from SyncTournamentResultsJob
// (which does the actual results work once chained here). Uses a real SQL Server database (via
// LegacySqlServerFixture) for the entry-count query CompleteTournament now runs before freezing
// TitleEligible - same rationale as SyncTournamentResultsJobTests.
[IntegrationTest]
[Component("Legacy")]
public sealed class CompleteTournamentSyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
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
    private readonly List<IDomainEvent> _published = [];

    // Ownership (and disposal) of the connection belongs to LegacySqlServerFixture via _legacyDatabase.
    private SqlConnection _legacyConnection => _legacyDatabase.Connection;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var services = new ServiceCollection();
        services.AddFusionCache().WithDefaultEntryOptions(options => options.Duration = TimeSpan.FromHours(1));
        _serviceProvider = services.BuildServiceProvider();

        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(CompleteTournamentSyncJobTests), CreateSchemaAsync);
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
            CREATE TABLE Stats_QualifyingStats (
                Id int PRIMARY KEY,
                SquadId int NOT NULL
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

    private async Task InsertEntryAsync(int legacyBowlerId, int legacyTournamentId, int squadId)
    {
        var statsId = _nextStatsId++;

        await using var insertStats = _legacyConnection.CreateCommand();
        insertStats.CommandText = "INSERT INTO Stats (Id, BowlerId, TournamentId) VALUES (@Id, @BowlerId, @TournamentId)";
        insertStats.Parameters.AddWithValue("@Id", statsId);
        insertStats.Parameters.AddWithValue("@BowlerId", legacyBowlerId);
        insertStats.Parameters.AddWithValue("@TournamentId", legacyTournamentId);
        await insertStats.ExecuteNonQueryAsync();

        await using var insertQualifying = _legacyConnection.CreateCommand();
        insertQualifying.CommandText = "INSERT INTO Stats_QualifyingStats (Id, SquadId) VALUES (@Id, @SquadId)";
        insertQualifying.Parameters.AddWithValue("@Id", statsId);
        insertQualifying.Parameters.AddWithValue("@SquadId", squadId);
        await insertQualifying.ExecuteNonQueryAsync();
    }

    private async Task InsertEntriesAsync(int legacyTournamentId, int entryCount)
    {
        for (var i = 0; i < entryCount; i++)
        {
            await InsertEntryAsync(legacyBowlerId: 1000 + i, legacyTournamentId, squadId: 1);
        }
    }

    private async Task<Tournament> CreateTournamentAsync(int legacyTournamentId, TournamentType? tournamentType, CancellationToken ct)
    {
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);

        var tournament = TournamentFactory.Create(tournamentType: tournamentType, legacyId: legacyTournamentId, seasonId: season.Id);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        return tournament;
    }

    private CompleteTournamentSyncJob CreateJob(
        IBackgroundJobClient jobs,
        Mock<IManualInterventionNotifier>? manualInterventionNotifier = null,
        FakeLogger<CompleteTournamentSyncJob>? logger = null)
    {
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        publisher.Setup(p => p.Publish(It.IsAny<IDomainEvent>())).Callback<IDomainEvent>(_published.Add);

        return new(
            _dbContext,
            _legacyConnection,
            jobs,
            publisher.Object,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            (manualInterventionNotifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            logger ?? new FakeLogger<CompleteTournamentSyncJob>());
    }

    private static (Mock<IBackgroundJobClient> Mock, Func<IReadOnlyList<(Job Job, IState State)>> CapturedJobs) CreateJobsMock()
    {
        var captured = new List<(Job Job, IState State)>();
        var mock = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        mock.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, state) => captured.Add((job, state)))
            .Returns("job-1");

        return (mock, () => captured);
    }

    [Fact(DisplayName = "SyncAsync should complete the tournament, save, enqueue SyncTournamentResultsJob, and schedule GenerateSeasonStatsJob ten minutes out when the tournament is found and not yet finalized")]
    public async Task SyncAsync_ShouldCompleteSaveAndChain_WhenTournamentFoundAndNotFinalized()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(legacyTournamentId: 42, TournamentType.Singles, ct);
        await InsertEntriesAsync(legacyTournamentId: 42, entryCount: TournamentType.Singles.MinimumEntries);
        var (jobsMock, capturedJobs) = CreateJobsMock();
        var job = CreateJob(jobsMock.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var tournament = await _dbContext.Tournaments.SingleAsync(t => t.LegacyId == 42, ct);
        tournament.Status.ShouldBe(TournamentStatus.Completed);
        tournament.TitleEligible.ShouldBeTrue();

        var chained = capturedJobs();
        chained.Count.ShouldBe(2);

        var resultsJob = chained.Single(c => c.Job.Type == typeof(SyncTournamentResultsJob));
        resultsJob.Job.Method.Name.ShouldBe(nameof(SyncTournamentResultsJob.SyncAsync));
        resultsJob.Job.Args[0].ShouldBe(42);
        resultsJob.State.ShouldBeOfType<EnqueuedState>();

        var statsJob = chained.Single(c => c.Job.Type == typeof(GenerateSeasonStatsJob));
        statsJob.Job.Method.Name.ShouldBe(nameof(GenerateSeasonStatsJob.SyncAsync));
        statsJob.Job.Args[0].ShouldBe(42);
        var scheduledState = statsJob.State.ShouldBeOfType<ScheduledState>();
        scheduledState.EnqueueAt.ShouldBeGreaterThan(DateTime.UtcNow.AddMinutes(9));
    }

    [Fact(DisplayName = "SyncAsync should ask for the finals reports each time the tournament is completed")]
    public async Task SyncAsync_ShouldPublishFinalsReportsOutdated_EveryTimeCompleted()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await CreateTournamentAsync(legacyTournamentId: 42, TournamentType.Singles, ct);
        await InsertEntriesAsync(legacyTournamentId: 42, entryCount: TournamentType.Singles.MinimumEntries);
        var (jobsMock, _) = CreateJobsMock();
        var job = CreateJob(jobsMock.Object);

        // Act
        await job.SyncAsync(42, ct);
        await job.SyncAsync(42, ct);

        // Assert
        _published.ShouldBe([
            new FinalsReportsOutdated { TournamentId = tournament.Id },
            new FinalsReportsOutdated { TournamentId = tournament.Id }]);
    }

    [Fact(DisplayName = "SyncAsync should not ask for the finals reports of a cancelled tournament")]
    public async Task SyncAsync_ShouldPublishNothing_WhenCancelled()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(legacyTournamentId: 42, TournamentType.Singles, ct);
        var tournament = await _dbContext.Tournaments.SingleAsync(t => t.LegacyId == 42, ct);
        tournament.CancelTournament().IsError.ShouldBeFalse();
        await _dbContext.SaveChangesAsync(ct);
        var (jobsMock, _) = CreateJobsMock();

        // Act
        await CreateJob(jobsMock.Object).SyncAsync(42, ct);

        // Assert
        _published.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should set TitleEligible false when entries fall short of the tournament type's MinimumEntries")]
    public async Task SyncAsync_ShouldSetTitleEligibleFalse_WhenEntriesFallShortOfMinimum()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(legacyTournamentId: 42, TournamentType.Singles, ct);
        await InsertEntriesAsync(legacyTournamentId: 42, entryCount: TournamentType.Singles.MinimumEntries - 1);
        var (jobsMock, _) = CreateJobsMock();
        var job = CreateJob(jobsMock.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var tournament = await _dbContext.Tournaments.SingleAsync(t => t.LegacyId == 42, ct);
        tournament.Status.ShouldBe(TournamentStatus.Completed);
        tournament.TitleEligible.ShouldBeFalse();
    }

    [Fact(DisplayName = "SyncAsync should divide the distinct bowler/squad entry pair count by team size for multi-bowler formats")]
    public async Task SyncAsync_ShouldDivideEntryPairCountByTeamSize_ForMultiBowlerFormats()
    {
        // Arrange - Doubles (TeamSize 2, MinimumEntries 25): 50 distinct bowler/squad pairs = 25 entries.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(legacyTournamentId: 42, TournamentType.Doubles, ct);
        await InsertEntriesAsync(legacyTournamentId: 42, entryCount: TournamentType.Doubles.MinimumEntries * TournamentType.Doubles.TeamSize);
        var (jobsMock, _) = CreateJobsMock();
        var job = CreateJob(jobsMock.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var tournament = await _dbContext.Tournaments.SingleAsync(t => t.LegacyId == 42, ct);
        tournament.TitleEligible.ShouldBeTrue();
    }

    [Fact(DisplayName = "SyncAsync should evict the tournament and season list cache tags when the tournament is completed for the first time")]
    public async Task SyncAsync_ShouldEvictTournamentAndSeasonListCacheTags_WhenTournamentCompletedForTheFirstTime()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await CreateTournamentAsync(legacyTournamentId: 42, TournamentType.Singles, ct);
        await InsertEntriesAsync(legacyTournamentId: 42, entryCount: TournamentType.Singles.MinimumEntries);
        var (jobsMock, _) = CreateJobsMock();

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string tournamentCacheKey = "complete-tournament-cache-test";
        const string seasonListCacheKey = "complete-tournament-season-list-cache-test";
        await cache.GetOrSetAsync(tournamentCacheKey, _ => Task.FromResult("stale-cached-value"), tags: [$"neba:tournaments:{tournament.Id}"], token: ct);
        await cache.GetOrSetAsync(seasonListCacheKey, _ => Task.FromResult("stale-cached-value"), tags: [$"neba:tournaments:{tournament.SeasonId}"], token: ct);

        var job = CreateJob(jobsMock.Object);

        // Act
        await job.SyncAsync(42, ct);

        // Assert - a stale cached value would be returned by GetOrSetAsync instead of invoking the factory.
        var tournamentValueAfterSync = await cache.GetOrSetAsync(tournamentCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        tournamentValueAfterSync.ShouldBe("fresh-value");
        var seasonListValueAfterSync = await cache.GetOrSetAsync(seasonListCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        seasonListValueAfterSync.ShouldBe("fresh-value");
    }

    [Fact(DisplayName = "SyncAsync should still chain SyncTournamentResultsJob and GenerateSeasonStatsJob when the tournament was already finalized")]
    public async Task SyncAsync_ShouldStillChain_WhenTournamentAlreadyFinalized()
    {
        // Arrange - idempotent re-fire: AlreadyFinalized is informational, not fatal.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(legacyTournamentId: 42, TournamentType.Singles, ct);

        // CreateTournamentAsync clears the change tracker before returning, so its result is
        // detached - reload before completing, or the completion never gets tracked/persisted.
        var tracked = await _dbContext.Tournaments.SingleAsync(t => t.LegacyId == 42, ct);
        tracked.CompleteTournament(entryCount: 100);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        var (jobsMock, capturedJobs) = CreateJobsMock();
        var fakeLogger = new FakeLogger<CompleteTournamentSyncJob>();
        var job = CreateJob(jobsMock.Object, logger: fakeLogger);

        // Act
        await job.SyncAsync(42, ct);

        // Assert
        var chained = capturedJobs();
        chained.ShouldContain(c => c.Job.Type == typeof(SyncTournamentResultsJob));
        chained.ShouldContain(c => c.Job.Type == typeof(GenerateSeasonStatsJob));
        fakeLogger.Collector.GetSnapshot().ShouldContain(r => r.Level == LogLevel.Information);
    }

    [Fact(DisplayName = "SyncAsync should not chain SyncTournamentResultsJob and should send a manual-intervention alert when no tournament is linked")]
    public async Task SyncAsync_ShouldNotChainAndShouldSendAlert_WhenTournamentNotFound()
    {
        // Arrange - Strict jobs mock with no setup: any Create call would throw, proving the chain does not fire.
        var ct = TestContext.Current.CancellationToken;
        var jobsMock = new Mock<IBackgroundJobClient>(MockBehavior.Strict);

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        DiscordAlert? postedAlert = null;
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlert = alert)
            .Returns(Task.CompletedTask);

        var job = CreateJob(jobsMock.Object, manualInterventionNotifier);

        // Act
        await job.SyncAsync(999, ct);

        // Assert - Strict mock with no Create setup already proves the chain didn't fire (see Arrange comment).
        // The captured alert's content below already proves NotifyAsync was called.
        postedAlert.ShouldNotBeNull();
        postedAlert.Severity.ShouldBe(DiscordAlertSeverity.Critical);
        postedAlert.Metadata.ShouldNotBeNull();
        postedAlert.Metadata["LegacyTournamentId"].ShouldBe("999");
        postedAlert.Metadata.ShouldNotContainKey("EmailSent");
    }
}