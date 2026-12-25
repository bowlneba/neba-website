using System.Diagnostics.CodeAnalysis;

using Hangfire.Common;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Registrations;
using Neba.Api.Legacy.Sync;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Legacy.Sync;

[IntegrationTest]
[Component("Legacy")]
public sealed class RegistrationWeeklySyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private const int OpenSquad = 500;
    private const int CompletedSquad = 600;
    private const int CompletedSinglesSquad = 700;

    private static readonly DateTime Since = new(2026, 10, 11, 0, 0, 0, DateTimeKind.Unspecified);
    private static readonly DateTime Recent = new(2026, 10, 15, 0, 0, 0, DateTimeKind.Unspecified);
    private static readonly DateTime Old = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly List<Job> _queued = [];
    private readonly List<DiscordAlert> _alerts = [];
    private readonly FakeLogger<RegistrationWeeklySyncJob> _logger = new();
    private readonly Dictionary<int, SquadId> _squads = [];
    private readonly Dictionary<int, BowlerId> _bowlers = [];

    // Ownership stays with LegacySqlServerFixture, which disposes it with the class.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it with the class.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;

    private SqlConnection LegacyConnection => _legacyDatabase.Connection;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(RegistrationWeeklySyncJobTests), CreateSchemaAsync);
        await _legacyDatabase.ResetAsync();

        await ExecuteLegacyAsync("""
            INSERT INTO Tournaments (Id, Completed) VALUES (1, 0), (2, 1);
            INSERT INTO Squads_SinglesSquad (Id, TournamentId) VALUES (500, 1);
            INSERT INTO Squads_TeamSquad (Id, TournamentId) VALUES (600, 2);
            INSERT INTO Squads_SinglesSquad (Id, TournamentId) VALUES (700, 2);
            """);

        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(
            seasonId: season.Id,
            squads:
            [
                SquadFactory.Create(legacyId: OpenSquad),
                SquadFactory.Create(
                    bowlingDateTime: SquadFactory.ValidBowlingDateTime.AddHours(4), legacyId: CompletedSquad),
                SquadFactory.Create(
                    bowlingDateTime: SquadFactory.ValidBowlingDateTime.AddHours(8), legacyId: CompletedSinglesSquad)
            ]);
        _dbContext.Add(season);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        foreach (var squad in tournament.Squads)
        {
            _squads[squad.LegacyId!.Value] = squad.Id;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    [Fact(DisplayName = "SyncAsync should queue updates for changed and missing check-ins and a delete for an extra one")]
    public async Task SyncAsync_ShouldQueueChangedMissingAndExtra()
    {
        // Arrange
        await SeedRegistrationAsync(checkInId: 1, bowlerId: 1);
        await SeedRegistrationAsync(checkInId: 2, bowlerId: 2);
        await SeedRegistrationAsync(checkInId: 3, bowlerId: 3);
        await InsertCheckInAsync(1, bowlerId: 1, updated: Recent);
        await InsertCheckInAsync(2, bowlerId: 2);
        await InsertCheckInAsync(4, bowlerId: 4);

        // Act
        await RunAsync();

        // Assert
        Queued().ShouldBe(
            [(nameof(RegistrationSyncJob.UpsertAsync), 1), (nameof(RegistrationSyncJob.UpsertAsync), 4), (nameof(RegistrationSyncJob.DeleteAsync), 3)]);
        _alerts.ShouldBeEmpty();
        ShouldHaveLogged(LogLevel.Information, "3 check-ins in the Software, 3 on the website; 1 changed, 1 missing, 0 with no squad here, 1 extra");
    }

    [Theory(DisplayName = "An extra registration is deleted unless it is unpaid in a completed tournament")]
    [InlineData(CompletedSquad, false, false, TestDisplayName = "Unpaid, completed: kept")]
    [InlineData(CompletedSquad, true, true, TestDisplayName = "Paid, completed: deleted")]
    [InlineData(OpenSquad, false, true, TestDisplayName = "Unpaid, open: deleted")]
    [InlineData(CompletedSinglesSquad, false, false, TestDisplayName = "Unpaid, completed singles: kept")]
    public async Task SyncAsync_ShouldKeepUnpaidInCompletedTournament(int squad, bool paid, bool deleted)
    {
        // Arrange
        await SeedRegistrationAsync(
            checkInId: 1, bowlerId: 1, squad: squad,
            status: paid ? RegistrationStatus.Paid : RegistrationStatus.Reserved);
        await InsertCheckInAsync(2, bowlerId: 2);
        await SeedRegistrationAsync(checkInId: 2, bowlerId: 2);

        // Act
        await RunAsync();

        // Assert
        Queued().ShouldBe(deleted ? [(nameof(RegistrationSyncJob.DeleteAsync), 1)] : []);
    }

    [Fact(DisplayName = "A known duplicate check-in should not be queued")]
    public async Task SyncAsync_ShouldNotQueueKnownDuplicate()
    {
        // Arrange
        await SeedRegistrationAsync(checkInId: 1, bowlerId: 1);
        await InsertCheckInAsync(1, bowlerId: 1);
        await InsertCheckInAsync(2, bowlerId: 1);

        // Act
        await RunAsync();

        // Assert
        Queued().ShouldBeEmpty();
    }

    [Theory(DisplayName = "A duplicate check-in is queued only when it is paid and the website's registration is not")]
    [InlineData(false, true, true, TestDisplayName = "Paid duplicate of an unpaid registration: queued")]
    [InlineData(false, false, false, TestDisplayName = "Unpaid duplicate of an unpaid registration: left")]
    [InlineData(true, true, false, TestDisplayName = "Paid duplicate of a paid registration: left")]
    public async Task SyncAsync_ShouldQueuePaidDuplicate_OnlyWhenRegistrationIsUnpaid(bool held, bool duplicate, bool queued)
    {
        // Arrange
        await SeedRegistrationAsync(
            checkInId: 1, bowlerId: 1, status: held ? RegistrationStatus.Paid : RegistrationStatus.Reserved);
        await InsertCheckInAsync(1, bowlerId: 1, paid: held);
        await InsertCheckInAsync(2, bowlerId: 1, paid: duplicate);

        // Act
        await RunAsync();

        // Assert
        Queued().ShouldBe(queued ? [(nameof(RegistrationSyncJob.UpsertAsync), 2)] : []);
    }

    [Fact(DisplayName = "A check-in moved to another bowler should be queued even with an old timestamp")]
    public async Task SyncAsync_ShouldQueueMovedCheckIn()
    {
        // Arrange
        await SeedRegistrationAsync(checkInId: 1, bowlerId: 1);
        await InsertCheckInAsync(1, bowlerId: 2);

        // Act
        await RunAsync();

        // Assert
        Queued().ShouldBe([(nameof(RegistrationSyncJob.UpsertAsync), 1)]);
    }

    [Fact(DisplayName = "Check-ins with no squad on the website are not queued, and only recent ones alert")]
    public async Task SyncAsync_ShouldAlertOnlyRecentCheckInsWithNoSquad()
    {
        // Arrange
        await InsertCheckInAsync(1, bowlerId: 1, squad: 999, updated: Recent);
        await InsertCheckInAsync(2, bowlerId: 2, squad: 999);

        // Act
        await RunAsync();

        // Assert
        Queued().ShouldBeEmpty();
        _alerts.ShouldHaveSingleItem().Metadata!["Count"].ShouldBe("1");
    }

    [Fact(DisplayName = "A registration made on the website should never be deleted")]
    public async Task SyncAsync_ShouldKeepWebsiteRegistration()
    {
        // Arrange
        await SeedRegistrationAsync(checkInId: 1, bowlerId: 1);
        await _dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE app.registrations SET legacy_id = NULL", TestContext.Current.CancellationToken);
        await InsertCheckInAsync(2, bowlerId: 2);

        // Act
        await RunAsync();

        // Assert
        Queued().ShouldBe([(nameof(RegistrationSyncJob.UpsertAsync), 2)]);
    }

    [Fact(DisplayName = "Exactly the delete limit should be deleted")]
    public async Task SyncAsync_ShouldDelete_AtTheDeleteLimit()
    {
        // Arrange
        for (var i = 1; i <= RegistrationWeeklySyncJob.MaxDeletesPerRun; i++)
        {
            await SeedRegistrationAsync(checkInId: i, bowlerId: i);
        }

        await InsertCheckInAsync(100, bowlerId: 100);

        // Act
        await RunAsync();

        // Assert
        Queued().Count(job => job.Method == nameof(RegistrationSyncJob.DeleteAsync))
            .ShouldBe(RegistrationWeeklySyncJob.MaxDeletesPerRun);
        _alerts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Exactly the missing limit should be queued")]
    public async Task SyncAsync_ShouldQueue_AtTheMissingLimit()
    {
        // Arrange
        await InsertNumberedCheckInsAsync(RegistrationWeeklySyncJob.MaxMissingPerRun);

        // Act
        await RunAsync();

        // Assert
        Queued().Count().ShouldBe(RegistrationWeeklySyncJob.MaxMissingPerRun);
        _alerts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "More than the missing limit should alert and queue none of them")]
    public async Task SyncAsync_ShouldAlert_WhenTooManyAreMissing()
    {
        // Arrange
        await InsertNumberedCheckInsAsync(RegistrationWeeklySyncJob.MaxMissingPerRun + 1);

        // Act
        await RunAsync();

        // Assert
        Queued().ShouldBeEmpty();
        _alerts.ShouldHaveSingleItem().Metadata!["Count"].ShouldBe("501");
        ShouldHaveLogged(LogLevel.Error, "missing from the website");
    }

    [Fact(DisplayName = "More than the delete limit should alert and delete none of them")]
    public async Task SyncAsync_ShouldAlert_WhenTooManyAreExtra()
    {
        // Arrange
        for (var i = 1; i <= RegistrationWeeklySyncJob.MaxDeletesPerRun + 1; i++)
        {
            await SeedRegistrationAsync(checkInId: i, bowlerId: i);
        }

        await InsertCheckInAsync(100, bowlerId: 100);

        // Act
        await RunAsync();

        // Assert - the missing one is still queued.
        Queued().ShouldBe([(nameof(RegistrationSyncJob.UpsertAsync), 100)]);
        _alerts.ShouldHaveSingleItem().Metadata!["Count"].ShouldBe("11");
        ShouldHaveLogged(LogLevel.Error, "no longer in the Software");
    }

    [Fact(DisplayName = "A failed alert should not stop the jobs being queued")]
    public async Task SyncAsync_ShouldQueueJobs_WhenAlertFails()
    {
        // Arrange
        await InsertCheckInAsync(id: 1, bowlerId: 1);
        await InsertCheckInAsync(id: 2, bowlerId: 2, squad: 999, updated: Recent);

        // Act
        var run = () => RunAsync(alertFails: true);

        // Assert
        await run.ShouldThrowAsync<HttpRequestException>();
        Queued().ShouldHaveSingleItem().Id.ShouldBe(1);
    }

    [Fact(DisplayName = "An empty Software should alert and queue nothing")]
    public async Task SyncAsync_ShouldAlert_WhenTheSoftwareIsEmpty()
    {
        // Arrange
        await SeedRegistrationAsync(checkInId: 1, bowlerId: 1);

        // Act
        await RunAsync();

        // Assert
        Queued().ShouldBeEmpty();
        _alerts.ShouldHaveSingleItem();
        ShouldHaveLogged(LogLevel.Error, "returned no check-ins");
    }

    private void ShouldHaveLogged(LogLevel level, string text)
        => _logger.Collector.GetSnapshot()
            .ShouldContain(record => record.Level == level && record.Message.Contains(text, StringComparison.Ordinal));

    private IEnumerable<(string Method, int Id)> Queued()
        => _queued.Select(job => (job.Method.Name, (int)job.Args[0]));

    private Task RunAsync(bool alertFails = false)
    {
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => _alerts.Add(alert))
            .Returns(alertFails ? Task.FromException(new HttpRequestException("Webhook down")) : Task.CompletedTask);

        var job = new RegistrationWeeklySyncJob(
            _dbContext,
            LegacyConnection,
            LegacyJobClientMocks.Accepting(_queued).Object,
            notifier.Object,
            _logger);

        return job.SyncAsync(Since, TestContext.Current.CancellationToken);
    }

    private async Task SeedRegistrationAsync(
        int checkInId, int bowlerId, int squad = OpenSquad, RegistrationStatus? status = null)
    {
        if (!_bowlers.TryGetValue(bowlerId, out var websiteBowlerId))
        {
            var bowler = BowlerFactory.Create(legacyId: bowlerId);
            _dbContext.Add(bowler);
            websiteBowlerId = _bowlers[bowlerId] = bowler.Id;
        }

        _dbContext.Add(RegistrationFactory.Create(
            _squads[squad], websiteBowlerId, status: status, legacyId: checkInId));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private Task InsertNumberedCheckInsAsync(int count)
        => ExecuteLegacyAsync($"""
            INSERT INTO CheckIns (Id, BowlerId, SquadId, Paid, Audit_UpdatedTimestamp)
            SELECT TOP ({count}) n, n, 500, 1, '2026-09-01'
            FROM (SELECT ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) numbers
            """);

    private Task InsertCheckInAsync(
        int id, int bowlerId, int squad = OpenSquad, DateTime? updated = null, bool paid = true)
        => ExecuteLegacyAsync($"""
            INSERT INTO CheckIns (Id, BowlerId, SquadId, Paid, Audit_UpdatedTimestamp)
            VALUES ({id}, {bowlerId}, {squad}, {(paid ? 1 : 0)}, '{updated ?? Old:yyyy-MM-dd}')
            """);

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities",
        Justification = "Test SQL built from constants.")]
    private async Task ExecuteLegacyAsync(string sql)
    {
        await using var command = LegacyConnection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task CreateSchemaAsync(SqlConnection connection)
    {
        await using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE Tournaments (Id int PRIMARY KEY, Completed bit NOT NULL);
            CREATE TABLE Squads_SinglesSquad (Id int PRIMARY KEY, TournamentId int NOT NULL);
            CREATE TABLE Squads_TeamSquad (Id int PRIMARY KEY, TournamentId int NOT NULL);
            CREATE TABLE CheckIns (
                Id int PRIMARY KEY,
                BowlerId int NOT NULL,
                SquadId int NOT NULL,
                Paid bit NOT NULL,
                Audit_UpdatedTimestamp datetime NOT NULL
            );
            """;
        await create.ExecuteNonQueryAsync();
    }
}