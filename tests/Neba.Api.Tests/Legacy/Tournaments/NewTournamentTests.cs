using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Json;

using FluentValidation;

using Hangfire;
using Hangfire.Common;
using Hangfire.States;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy;
using Neba.Api.Legacy.BowlerMemberships;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.HallOfFame;
using Neba.Api.Legacy.Registrations;
using Neba.Api.Legacy.Seasons.Complete;
using Neba.Api.Legacy.Tournaments;
using Neba.Api.Legacy.Tournaments.Complete;
using Neba.Api.Legacy.Tournaments.Stats;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Legacy.Tournaments;

// Mirrors the single-file shape of the production source (Legacy/Tournaments/NewTournament.cs) so
// the whole test suite for this backdoor action is removed alongside it at sunset with no leftover
// test files to hunt down.

[UnitTest]
[Component("Legacy")]
public sealed class NewTournamentRequestValidatorTests
{
    private readonly NewTournamentRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed when TournamentId is greater than zero")]
    public void Validate_ShouldSucceed_WhenTournamentIdIsGreaterThanZero()
    {
        // Arrange
        var request = new NewTournamentRequest(1);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should fail when TournamentId is not greater than zero")]
    [InlineData(0, TestDisplayName = "Zero")]
    [InlineData(-1, TestDisplayName = "Negative")]
    public void Validate_ShouldFail_WhenTournamentIdIsNotGreaterThanZero(int tournamentId)
    {
        // Arrange
        var request = new NewTournamentRequest(tournamentId);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(NewTournamentRequest.TournamentId));
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class NewTournamentEndpointTests : IAsyncLifetime
{
    private const string ValidApiKey = "test-legacy-api-key";

    private WebApplication _app = null!;
    private Mock<IBackgroundJobClient> _jobsMock = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();

        _jobsMock = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        builder.Services.AddSingleton(_jobsMock.Object);
        builder.Services.AddScoped<IValidator<NewTournamentRequest>, NewTournamentRequestValidator>();
        // NewBowlerRequest's/UpdateBowlerRequest's/SyncSquadScoresRequest's validators are also
        // required here: MapLegacyGroup() below maps every endpoint in the /legacy group (not just
        // this one), and ASP.NET Core builds route metadata for the whole group on the first request
        // to any of its endpoints - an unregistered IValidator<T> for a sibling endpoint throws at
        // that point, not just when that sibling is called.
        builder.Services.AddScoped<IValidator<NewBowlerRequest>, NewBowlerRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateBowlerRequest>, UpdateBowlerRequestValidator>();
        builder.Services.AddScoped<IValidator<NewBowlerMembershipRequest>, NewBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateBowlerMembershipRequest>, UpdateBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<DeleteBowlerMembershipRequest>, DeleteBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<NewRegistrationRequest>, NewRegistrationRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateRegistrationRequest>, UpdateRegistrationRequestValidator>();
        builder.Services.AddScoped<IValidator<DeleteRegistrationRequest>, DeleteRegistrationRequestValidator>();
        builder.Services.AddScoped<IValidator<SyncSquadScoresRequest>, SyncSquadScoresRequestValidator>();
        builder.Services.AddScoped<IValidator<SyncMatchPlayRequest>, SyncMatchPlayRequestValidator>();
        builder.Services.AddScoped<IValidator<CompleteTournamentRequest>, CompleteTournamentRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateTournamentStatsRequest>, UpdateTournamentStatsRequestValidator>();
        builder.Services.AddScoped<IValidator<NewHallOfFameInductionRequest>, NewHallOfFameInductionRequestValidator>();
        builder.Services.AddScoped<IValidator<CompleteSeasonRequest>, CompleteSeasonRequestValidator>();
        builder.Services.AddSingleton(Options.Create(new LegacySettings { ApiKey = ValidApiKey }));

        _app = builder.Build();

        // Route through the real /legacy group (LegacyApiKeyFilter + MapLegacyEndpoints), not
        // MapNewTournament() directly, so this test actually exercises the filter that protects the
        // route as deployed, and the relative path registered in NewTournament.cs.
        _app.MapLegacyGroup();

        await _app.StartAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync(TestContext.Current.CancellationToken);
        await _app.DisposeAsync();
    }

    [Fact(DisplayName = "POST /legacy/tournaments/new returns 401 and does not enqueue a job when the X-Api-Key header is missing")]
    public async Task Post_ShouldReturn401AndNotEnqueue_WhenApiKeyHeaderIsMissing()
    {
        // Arrange
        using var client = _app.GetTestClient();

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/tournaments/new",
            new NewTournamentRequest(42),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "POST /legacy/tournaments/new returns 401 and does not enqueue a job when the X-Api-Key header is wrong")]
    public async Task Post_ShouldReturn401AndNotEnqueue_WhenApiKeyHeaderIsWrong()
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "wrong-key");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/tournaments/new",
            new NewTournamentRequest(42),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "POST /legacy/tournaments/new returns 400 and does not enqueue a job when TournamentId is invalid")]
    public async Task Post_ShouldReturn400AndNotEnqueue_WhenTournamentIdIsInvalid()
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/tournaments/new",
            new NewTournamentRequest(0),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "POST /legacy/tournaments/new returns 202 and enqueues a NewTournamentSyncJob with the request's TournamentId")]
    public async Task Post_ShouldReturn202AndEnqueueSyncJob_WhenApiKeyAndTournamentIdAreValid()
    {
        // Arrange
        Job? capturedJob = null;
        _jobsMock
            .Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, _) => capturedJob = job)
            .Returns("job-1");

        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/tournaments/new",
            new NewTournamentRequest(42),
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        capturedJob.ShouldNotBeNull();
        capturedJob.Type.ShouldBe(typeof(NewTournamentSyncJob));
        capturedJob.Method.Name.ShouldBe(nameof(NewTournamentSyncJob.SyncAsync));
        capturedJob.Args[0].ShouldBe(42);
    }
}

[UnitTest]
[Component("Legacy")]
public sealed class LegacyTournamentLinkExtensionsTests
{
    [Fact(DisplayName = "ApplyLegacyId should set the tournament's LegacyId")]
    public void ApplyLegacyId_ShouldSetLegacyId()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        tournament.ApplyLegacyId(123);

        // Assert
        tournament.LegacyId.ShouldBe(123);
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class NewTournamentSyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    // Owned by LegacySqlServerFixture, not this class - it's one persistent database reused across
    // this class's tests and disposed once by the fixture at the end of the run, not per test.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it with the class.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;
    private ServiceProvider _serviceProvider = null!;

    // Ownership (and disposal) of the connection belongs to LegacySqlServerFixture via _legacyDatabase.
    private SqlConnection _legacyConnection => _legacyDatabase.Connection;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var services = new ServiceCollection();
        services.AddFusionCache().WithDefaultEntryOptions(options => options.Duration = TimeSpan.FromHours(1));
        _serviceProvider = services.BuildServiceProvider();

        // Real SQL Server (Testcontainers.MsSql), matching neba-fwk's actual engine - not a Postgres
        // stand-in. One database for this test class, created once on the shared container (see
        // LegacySqlServerFixture) and reused across its tests - production's SQL text references
        // real, unprefixed table names, so per-connection temp tables aren't an option; Respawn
        // resets the data before each test instead.
        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(NewTournamentSyncJobTests), CreateSchemaAsync);
        await _legacyDatabase.ResetAsync();
    }

    private static async Task CreateSchemaAsync(SqlConnection connection)
    {
        await using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE Tournaments (
                Id int PRIMARY KEY,
                [End] datetime NOT NULL,
                GamesPerSquad int NOT NULL DEFAULT 0,
                CutRatio decimal(3,1) NOT NULL DEFAULT 0,
                FinalsRatio decimal(3,1) NOT NULL DEFAULT 0
            );
            CREATE TABLE Tournaments_SinglesTournament (
                Id int PRIMARY KEY,
                TournamentType int NOT NULL,
                FinalsFormat int NOT NULL DEFAULT 0
            );
            CREATE TABLE Tournaments_TeamTournament (
                Id int PRIMARY KEY,
                TeamSize int NOT NULL,
                OverUnder bit NULL
            );
            CREATE TABLE Squads (
                Id int PRIMARY KEY,
                BowlingDate datetime NOT NULL
            );
            CREATE TABLE Squads_SinglesSquad (
                Id int PRIMARY KEY,
                TournamentId int NOT NULL
            );
            CREATE TABLE Squads_TeamSquad (
                Id int PRIMARY KEY,
                TournamentId int NOT NULL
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

    private async Task InsertLegacySinglesTournamentAsync(int id, DateTime end, int singlesTournamentType)
    {
        await using var insertTournament = _legacyConnection.CreateCommand();
        insertTournament.CommandText = "INSERT INTO Tournaments (Id, [End]) VALUES (@Id, @End)";
        insertTournament.Parameters.AddWithValue("@Id", id);
        insertTournament.Parameters.AddWithValue("@End", end);
        await insertTournament.ExecuteNonQueryAsync();

        await using var insertSingles = _legacyConnection.CreateCommand();
        insertSingles.CommandText = "INSERT INTO Tournaments_SinglesTournament (Id, TournamentType) VALUES (@Id, @Type)";
        insertSingles.Parameters.AddWithValue("@Id", id);
        insertSingles.Parameters.AddWithValue("@Type", singlesTournamentType);
        await insertSingles.ExecuteNonQueryAsync();
    }

    private async Task InsertLegacyTeamTournamentAsync(int id, DateTime end, int teamSize, bool? overUnder)
    {
        await using var insertTournament = _legacyConnection.CreateCommand();
        insertTournament.CommandText = "INSERT INTO Tournaments (Id, [End]) VALUES (@Id, @End)";
        insertTournament.Parameters.AddWithValue("@Id", id);
        insertTournament.Parameters.AddWithValue("@End", end);
        await insertTournament.ExecuteNonQueryAsync();

        await using var insertTeam = _legacyConnection.CreateCommand();
        insertTeam.CommandText = "INSERT INTO Tournaments_TeamTournament (Id, TeamSize, OverUnder) VALUES (@Id, @TeamSize, @OverUnder)";
        insertTeam.Parameters.AddWithValue("@Id", id);
        insertTeam.Parameters.AddWithValue("@TeamSize", teamSize);
        insertTeam.Parameters.AddWithValue("@OverUnder", overUnder.HasValue ? overUnder.Value : DBNull.Value);
        await insertTeam.ExecuteNonQueryAsync();
    }

    private async Task InsertLegacySinglesSquadAsync(int squadId, int legacyTournamentId, DateTime bowlingDate)
    {
        await using var insertSquad = _legacyConnection.CreateCommand();
        insertSquad.CommandText = "INSERT INTO Squads (Id, BowlingDate) VALUES (@Id, @BowlingDate)";
        insertSquad.Parameters.AddWithValue("@Id", squadId);
        insertSquad.Parameters.AddWithValue("@BowlingDate", bowlingDate);
        await insertSquad.ExecuteNonQueryAsync();

        await using var insertSinglesSquad = _legacyConnection.CreateCommand();
        insertSinglesSquad.CommandText = "INSERT INTO Squads_SinglesSquad (Id, TournamentId) VALUES (@Id, @TournamentId)";
        insertSinglesSquad.Parameters.AddWithValue("@Id", squadId);
        insertSinglesSquad.Parameters.AddWithValue("@TournamentId", legacyTournamentId);
        await insertSinglesSquad.ExecuteNonQueryAsync();
    }

    private async Task SetLegacySquadSettingsAsync(int id, int gamesPerSquad, decimal cutRatio)
    {
        await using var update = _legacyConnection.CreateCommand();
        update.CommandText = "UPDATE Tournaments SET GamesPerSquad = @Games, CutRatio = @Ratio WHERE Id = @Id";
        update.Parameters.AddWithValue("@Id", id);
        update.Parameters.AddWithValue("@Games", gamesPerSquad);
        update.Parameters.AddWithValue("@Ratio", cutRatio);
        await update.ExecuteNonQueryAsync();
    }

    private async Task SetLegacyFinalsSettingsAsync(int id, decimal finalsRatio, int finalsFormat)
    {
        await using var update = _legacyConnection.CreateCommand();
        update.CommandText = "UPDATE Tournaments SET FinalsRatio = @Ratio WHERE Id = @Id; "
            + "UPDATE Tournaments_SinglesTournament SET FinalsFormat = @Format WHERE Id = @Id";
        update.Parameters.AddWithValue("@Id", id);
        update.Parameters.AddWithValue("@Ratio", finalsRatio);
        update.Parameters.AddWithValue("@Format", finalsFormat);
        await update.ExecuteNonQueryAsync();
    }

    private async Task<SeasonId> CreateSeasonAsync(CancellationToken ct)
    {
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.SaveChangesAsync(ct);
        return season.Id;
    }

    private async Task<Tournament> CreateUnlinkedTournamentAsync(SeasonId seasonId, TournamentType tournamentType, DateOnly endDate, CancellationToken ct)
    {
        var tournament = TournamentFactory.Create(tournamentType: tournamentType, startDate: endDate, endDate: endDate, seasonId: seasonId);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        return tournament;
    }

    private NewTournamentSyncJob CreateJob(Mock<IManualInterventionNotifier>? manualInterventionNotifier = null, FakeLogger<NewTournamentSyncJob>? logger = null) =>
        new(
            _dbContext,
            _legacyConnection,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            (manualInterventionNotifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            logger ?? new FakeLogger<NewTournamentSyncJob>());

    [Theory(DisplayName = "SyncAsync should copy the squad settings when it links a tournament")]
    [InlineData(5, 7.5, (short)5, 7.5, TestDisplayName = "both recorded")]
    [InlineData(0, 0, null, null, TestDisplayName = "0 is stored as null")]
    public async Task SyncAsync_ShouldCopySquadSettings_WhenLinking(
        int legacyGames, double legacyRatio, short? expectedGames, double? expectedRatio)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seasonId = await CreateSeasonAsync(ct);
        var endDate = new DateOnly(2026, 3, 7);
        var tournament = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), 0);
        await SetLegacySquadSettingsAsync(1, legacyGames, (decimal)legacyRatio);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var saved = await _dbContext.Tournaments.SingleAsync(t => t.Id == tournament.Id, ct);
        saved.GamesPerSquad.ShouldBe(expectedGames);
        saved.SquadCutRatio.ShouldBe((decimal?)expectedRatio);
    }

    [Theory(DisplayName = "SyncAsync should copy the finals settings when it links a tournament")]
    [InlineData(5, 0, 5.0, "Bracket", TestDisplayName = "bracket")]
    [InlineData(4.5, 1, 4.5, "Eliminator", TestDisplayName = "eliminator")]
    [InlineData(0, 0, null, "Bracket", TestDisplayName = "a 0 ratio is stored as null")]
    public async Task SyncAsync_ShouldCopyFinalsSettings_WhenLinking(
        double legacyRatio, int legacyFormat, double? expectedRatio, string expectedFormat)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seasonId = await CreateSeasonAsync(ct);
        var endDate = new DateOnly(2026, 3, 7);
        var tournament = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), 0);
        await SetLegacyFinalsSettingsAsync(1, (decimal)legacyRatio, legacyFormat);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var saved = await _dbContext.Tournaments.SingleAsync(t => t.Id == tournament.Id, ct);
        saved.FinalsRatio.ShouldBe((decimal?)expectedRatio);
        saved.FinalsFormat.ShouldBe(FinalsFormat.FromName(expectedFormat));
    }

    [Fact(DisplayName = "SyncAsync should copy the squad settings again for an already linked tournament")]
    public async Task SyncAsync_ShouldCopySquadSettings_WhenAlreadyLinked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seasonId = await CreateSeasonAsync(ct);
        var tournament = TournamentFactory.Create(legacyId: 1, seasonId: seasonId);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();
        await InsertLegacySinglesTournamentAsync(1, new DateTime(2026, 3, 7, 0, 0, 0, DateTimeKind.Unspecified), 0);
        await SetLegacySquadSettingsAsync(1, 6, 8m);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var saved = await _dbContext.Tournaments.SingleAsync(t => t.Id == tournament.Id, ct);
        saved.GamesPerSquad.ShouldBe((short)6);
        saved.SquadCutRatio.ShouldBe(8m);
    }

    [Fact(DisplayName = "SyncAsync should be a no-op and should log information when the legacy id was already synced")]
    public async Task SyncAsync_ShouldBeNoOpAndLogInformation_WhenLegacyIdWasAlreadySynced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seasonId = await CreateSeasonAsync(ct);
        var tournament = TournamentFactory.Create(legacyId: 1, seasonId: seasonId);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        var fakeLogger = new FakeLogger<NewTournamentSyncJob>();
        var job = CreateJob(logger: fakeLogger);

        // Act
        await job.SyncAsync(1, ct);

        // Assert - Strict notifier mock: any NotifyAsync call without a setup would throw.
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain("1");
    }

    [Fact(DisplayName = "SyncAsync should evict the tournament's own cache tag when the legacy id was already synced")]
    public async Task SyncAsync_ShouldEvictTournamentCacheTag_WhenLegacyIdWasAlreadySynced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seasonId = await CreateSeasonAsync(ct);
        var tournament = TournamentFactory.Create(legacyId: 1, seasonId: seasonId);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string cacheKey = "already-linked-tournament-cache-test";
        await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("stale-cached-value"), tags: [$"neba:tournaments:{tournament.Id}"], token: ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert - a stale cached value would be returned by GetOrSetAsync instead of invoking the factory.
        var valueAfterSync = await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        valueAfterSync.ShouldBe("fresh-value");
    }

    [Fact(DisplayName = "SyncAsync should log a warning and make no changes when the legacy tournament is not found")]
    public async Task SyncAsync_ShouldLogWarningAndMakeNoChanges_WhenLegacyTournamentIsNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var fakeLogger = new FakeLogger<NewTournamentSyncJob>();
        var job = CreateJob(logger: fakeLogger);

        // Act
        await job.SyncAsync(999, ct);

        // Assert - Strict notifier mock: any NotifyAsync call without a setup would throw.
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("999");
    }

    [Fact(DisplayName = "SyncAsync should link the only candidate tournament sharing the legacy end date")]
    public async Task SyncAsync_ShouldLinkOnlyCandidate_WhenExactlyOneTournamentSharesTheEndDate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var tournament = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), singlesTournamentType: 0);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var linked = await _dbContext.Tournaments.SingleAsync(t => t.Id == tournament.Id, ct);
        linked.LegacyId.ShouldBe(1);
    }

    [Fact(DisplayName = "SyncAsync should evict the season's tournament list and the tournament's own cache tag when linking for the first time")]
    public async Task SyncAsync_ShouldEvictSeasonListAndTournamentCacheTags_WhenLinkingForTheFirstTime()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var tournament = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), singlesTournamentType: 0);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string seasonListCacheKey = "tournament-season-list-cache-test";
        const string tournamentCacheKey = "tournament-detail-cache-test";
        await cache.GetOrSetAsync(seasonListCacheKey, _ => Task.FromResult("stale-cached-value"), tags: [$"neba:tournaments:{seasonId}"], token: ct);
        await cache.GetOrSetAsync(tournamentCacheKey, _ => Task.FromResult("stale-cached-value"), tags: [$"neba:tournaments:{tournament.Id}"], token: ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert - a stale cached value would be returned by GetOrSetAsync instead of invoking the factory.
        var seasonListValueAfterSync = await cache.GetOrSetAsync(seasonListCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        seasonListValueAfterSync.ShouldBe("fresh-value");
        var tournamentValueAfterSync = await cache.GetOrSetAsync(tournamentCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        tournamentValueAfterSync.ShouldBe("fresh-value");
    }

    private async Task<SideCut[]> CreateSideCutsAsync(CancellationToken ct)
    {
        SideCut[] sideCuts = [SideCutFactory.Women(), SideCutFactory.SuperSenior(), SideCutFactory.Senior()];
        await _dbContext.SideCuts.AddRangeAsync(sideCuts, ct);
        await _dbContext.SaveChangesAsync(ct);
        return sideCuts;
    }

    private async Task<List<(SideCutId, int, int)>> SavedSideCutsAsync(TournamentId id, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        var rows = await db.Tournaments.AsNoTracking()
            .Where(t => t.Id == id)
            .SelectMany(t => t.SideCuts)
            .OrderBy(s => s.Priority)
            .ToListAsync(ct);
        return [.. rows.Select(s => (s.SideCutId, s.Priority, s.Ratio))];
    }

    [Fact(DisplayName = "SyncAsync should give a newly linked tournament its starting side cuts, and a re-send should change nothing")]
    public async Task SyncAsync_ShouldSetStartingSideCuts_OnlyOnFirstLink()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var sideCuts = await CreateSideCutsAsync(ct);
        var tournament = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), singlesTournamentType: 0);

        // Act
        await CreateJob().SyncAsync(1, ct);
        var afterLink = await SavedSideCutsAsync(tournament.Id, ct);

        // Staff untick every side cut, then the Software sends the tournament again.
        _ = tournament.SetSideCuts([]);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();
        await CreateJob().SyncAsync(1, ct);

        // Assert
        afterLink.ShouldBe([(sideCuts[0].Id, 1, 7), (sideCuts[1].Id, 2, 7), (sideCuts[2].Id, 3, 7)]);
        (await SavedSideCutsAsync(tournament.Id, ct)).ShouldBeEmpty();
    }

    [Theory(DisplayName = "SyncAsync should keep side cuts already set and skip a finished tournament")]
    [InlineData(false, 1, TestDisplayName = "Already has one")]
    [InlineData(true, 0, TestDisplayName = "Finished")]
    public async Task SyncAsync_ShouldNotSetStartingSideCuts(bool finished, int expectedCount)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var sideCuts = await CreateSideCutsAsync(ct);
        var tournament = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        if (finished)
        {
            _ = tournament.CancelTournament();
        }
        else
        {
            _ = tournament.SetSideCuts([new(sideCuts[2].Id, 1, 4)]);
        }

        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), singlesTournamentType: 0);

        // Act
        await CreateJob().SyncAsync(1, ct);

        // Assert
        var saved = await SavedSideCutsAsync(tournament.Id, ct);
        saved.Count.ShouldBe(expectedCount);
        saved.ShouldAllBe(s => s.Item3 == 4);
    }

    [Fact(DisplayName = "SyncAsync should warn and set the rest when a starting side cut is missing")]
    public async Task SyncAsync_ShouldWarn_WhenAStartingSideCutIsMissing()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var women = SideCutFactory.Women();
        await _dbContext.SideCuts.AddAsync(women, ct);
        var tournament = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), singlesTournamentType: 0);
        var logger = new FakeLogger<NewTournamentSyncJob>();

        // Act
        await CreateJob(logger: logger).SyncAsync(1, ct);

        // Assert
        logger.Collector.GetSnapshot().ShouldContain(r => r.Level == LogLevel.Warning && r.Message.Contains("side cut"));
        (await SavedSideCutsAsync(tournament.Id, ct)).ShouldBe([(women.Id, 1, 7)]);
    }

    [Fact(DisplayName = "SyncAsync should sync the tournament's squads when linking for the first time")]
    public async Task SyncAsync_ShouldSyncSquads_WhenLinkingTournamentForTheFirstTime()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var tournament = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), singlesTournamentType: 0);
        // 1:00 PM Eastern on Oct 5 2025 (EDT, -04:00) == 5:00 PM UTC.
        await InsertLegacySinglesSquadAsync(101, legacyTournamentId: 1, bowlingDate: new DateTime(2025, 10, 5, 13, 0, 0, DateTimeKind.Unspecified));
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var linked = await _dbContext.Tournaments.Include(t => t.Squads).SingleAsync(t => t.Id == tournament.Id, ct);
        var squad = linked.Squads.ShouldHaveSingleItem();
        squad.LegacyId.ShouldBe(101);
        squad.BowlingDateTimeUtc.ShouldBe(new DateTimeOffset(2025, 10, 5, 17, 0, 0, TimeSpan.Zero));
    }

    [Fact(DisplayName = "SyncAsync should sync an 8 PM Eastern squad on the tournament's last day")]
    public async Task SyncAsync_ShouldSyncSquad_WhenSquadBowlsOnTheLastDayEvening()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var tournament = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), singlesTournamentType: 0);
        // 8:00 PM Eastern on Oct 5 2025 (EDT, -04:00) == midnight UTC on Oct 6.
        await InsertLegacySinglesSquadAsync(101, legacyTournamentId: 1, bowlingDate: new DateTime(2025, 10, 5, 20, 0, 0, DateTimeKind.Unspecified));
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var linked = await _dbContext.Tournaments.Include(t => t.Squads).SingleAsync(t => t.Id == tournament.Id, ct);
        var squad = linked.Squads.ShouldHaveSingleItem();
        squad.BowlingDateTimeUtc.ShouldBe(new DateTimeOffset(2025, 10, 6, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact(DisplayName = "SyncAsync should raise exactly one TournamentSquadsChanged when it adds several squads")]
    public async Task SyncAsync_ShouldRaiseOneSquadsChanged_WhenSeveralSquadsAreAdded()
    {
        // Arrange - the tournament stays tracked so the job loads this same instance and its events stay visible.
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var tournament = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), singlesTournamentType: 0);
        await InsertLegacySinglesSquadAsync(101, legacyTournamentId: 1, bowlingDate: new DateTime(2025, 10, 5, 13, 0, 0, DateTimeKind.Unspecified));
        await InsertLegacySinglesSquadAsync(102, legacyTournamentId: 1, bowlingDate: new DateTime(2025, 10, 5, 15, 0, 0, DateTimeKind.Unspecified));
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        tournament.Squads.Count.ShouldBe(2);
        var domainEvent = tournament.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<TournamentSquadsChanged>();
        domainEvent.TournamentId.ShouldBe(tournament.Id);
    }

    [Fact(DisplayName = "SyncAsync should sync new squads without duplicating already-synced ones when the legacy id was already synced")]
    public async Task SyncAsync_ShouldSyncNewSquadsWithoutDuplicating_WhenLegacyIdWasAlreadySynced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seasonId = await CreateSeasonAsync(ct);
        var existingSquad = SquadFactory.Create(
            bowlingDateTime: new DateTimeOffset(2025, 10, 5, 17, 0, 0, TimeSpan.Zero),
            legacyId: 101);
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2025, 10, 5),
            endDate: new DateOnly(2025, 10, 5),
            legacyId: 1,
            seasonId: seasonId,
            squads: [existingSquad]);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        // Squad 101 is already synced (should be skipped); squad 102 is new (should be added).
        // 1:00 PM and 3:00 PM Eastern on Oct 5 2025 (EDT, -04:00) == 5:00 PM and 7:00 PM UTC.
        await InsertLegacySinglesSquadAsync(101, legacyTournamentId: 1, bowlingDate: new DateTime(2025, 10, 5, 13, 0, 0, DateTimeKind.Unspecified));
        await InsertLegacySinglesSquadAsync(102, legacyTournamentId: 1, bowlingDate: new DateTime(2025, 10, 5, 15, 0, 0, DateTimeKind.Unspecified));
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var linked = await _dbContext.Tournaments.Include(t => t.Squads).SingleAsync(t => t.Id == tournament.Id, ct);
        linked.Squads.Count.ShouldBe(2);
        linked.Squads.ShouldContain(s => s.LegacyId == 101);
        linked.Squads.ShouldContain(s => s.LegacyId == 102 && s.BowlingDateTimeUtc == new DateTimeOffset(2025, 10, 5, 19, 0, 0, TimeSpan.Zero));
    }

    [Fact(DisplayName = "SyncAsync should log a warning and leave the tournament's squads unchanged when a legacy squad's date is outside the tournament's range")]
    public async Task SyncAsync_ShouldLogWarningAndMakeNoSquadChanges_WhenLegacySquadDateIsOutOfRange()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seasonId = await CreateSeasonAsync(ct);
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2025, 10, 5),
            endDate: new DateOnly(2025, 10, 5),
            legacyId: 1,
            seasonId: seasonId);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        // Two days after the tournament's only date - well outside the valid range regardless of offset.
        await InsertLegacySinglesSquadAsync(201, legacyTournamentId: 1, bowlingDate: new DateTime(2025, 10, 7, 13, 0, 0, DateTimeKind.Unspecified));
        var fakeLogger = new FakeLogger<NewTournamentSyncJob>();
        var job = CreateJob(logger: fakeLogger);

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var linked = await _dbContext.Tournaments.Include(t => t.Squads).SingleAsync(t => t.Id == tournament.Id, ct);
        linked.Squads.ShouldBeEmpty();

        // The already-linked branch also logs an info entry; the squad sync failure logs its own warning alongside it.
        var record = fakeLogger.Collector.GetSnapshot().Single(r => r.Level == LogLevel.Warning);
        record.Message.ShouldContain("201");
        record.Message.ShouldContain("1");
    }

    [Fact(DisplayName = "SyncAsync should narrow candidates to the team tournament when the legacy row is a team tournament")]
    public async Task SyncAsync_ShouldNarrowToTeamCandidate_WhenLegacyRowIsTeamTournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        var doubles = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Doubles, endDate, ct);
        await InsertLegacyTeamTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), teamSize: 2, overUnder: false);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var linked = await _dbContext.Tournaments.SingleAsync(t => t.Id == doubles.Id, ct);
        linked.LegacyId.ShouldBe(1);
        var singles = await _dbContext.Tournaments.SingleAsync(t => t.TournamentType == TournamentType.Singles, ct);
        singles.LegacyId.ShouldBeNull();
    }

    [Theory(DisplayName = "SyncAsync should link the team candidate matching the legacy team shape")]
    [InlineData(2, false, "Doubles")]
    [InlineData(2, true, "Over/Under 50 Doubles")]
    [InlineData(3, false, "Trios")]
    [InlineData(5, false, "Baker")]
    public async Task SyncAsync_ShouldLinkTeamCandidateMatchingLegacyTeamShape_WhenMultipleTeamCandidatesShareTheEndDate(
        int teamSize, bool? overUnder, string expectedTournamentTypeName)
    {
        // Arrange - no IsBaker column exists on the legacy side; Baker must be derived from team size 5,
        // the same way Doubles (2) and Trios (3) are already derived.
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var doubles = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Doubles, endDate, ct);
        var trios = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Trios, endDate, ct);
        var baker = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Baker, endDate, ct);
        var overUnderDoubles = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.OverUnderFiftyDoubles, endDate, ct);
        await InsertLegacyTeamTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), teamSize, overUnder);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var expectedTournamentType = TournamentType.FromName(expectedTournamentTypeName);
        var linked = await _dbContext.Tournaments.SingleAsync(t => t.LegacyId == 1, ct);
        linked.TournamentType.ShouldBe(expectedTournamentType);

        foreach (var unlinked in new[] { doubles, trios, baker, overUnderDoubles }.Where(t => t.TournamentType != expectedTournamentType))
        {
            var candidate = await _dbContext.Tournaments.SingleAsync(t => t.Id == unlinked.Id, ct);
            candidate.LegacyId.ShouldBeNull();
        }
    }

    [Theory(DisplayName = "SyncAsync should link the singles candidate matching the legacy singles type")]
    [InlineData(0, "Singles")]
    [InlineData(1, "Non-Champions")]
    [InlineData(2, "Senior")]
    [InlineData(3, "Women")]
    [InlineData(4, "Tournament of Champions")]
    [InlineData(5, "Invitational")]
    [InlineData(6, "Masters")]
    [InlineData(7, "Youth")]
    [InlineData(8, "Senior / Women")]
    public async Task SyncAsync_ShouldLinkSinglesCandidateMatchingLegacySinglesType_WhenMultipleSinglesCandidatesShareTheEndDate(
        int legacySinglesType, string expectedTournamentTypeName)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        TournamentType[] singlesTypes =
        [
            TournamentType.Singles, TournamentType.NonChampions, TournamentType.Senior, TournamentType.Women,
            TournamentType.TournamentOfChampions, TournamentType.Invitational, TournamentType.Masters,
            TournamentType.Youth, TournamentType.SeniorAndWomen
        ];
        foreach (var type in singlesTypes)
        {
            await CreateUnlinkedTournamentAsync(seasonId, type, endDate, ct);
        }
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), legacySinglesType);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var expectedTournamentType = TournamentType.FromName(expectedTournamentTypeName);
        var linked = await _dbContext.Tournaments.SingleAsync(t => t.LegacyId == 1, ct);
        linked.TournamentType.ShouldBe(expectedTournamentType);
    }

    [Fact(DisplayName = "SyncAsync should post a manual-intervention alert and leave tournaments unlinked when no tournament shares the legacy end date")]
    public async Task SyncAsync_ShouldPostAlertAndLeaveUnlinked_WhenNoTournamentSharesTheEndDate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), singlesTournamentType: 0);

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        DiscordAlert? postedAlert = null;
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlert = alert)
            .Returns(Task.CompletedTask);

        var fakeLogger = new FakeLogger<NewTournamentSyncJob>();
        var job = CreateJob(manualInterventionNotifier, fakeLogger);

        // Act
        await job.SyncAsync(1, ct);

        // Assert - Strict mock: the Setup above is the verification that NotifyAsync was called.
        postedAlert.ShouldNotBeNull();
        postedAlert.Severity.ShouldBe(DiscordAlertSeverity.Critical);
        postedAlert.Metadata.ShouldNotBeNull();
        postedAlert.Metadata["LegacyTournamentId"].ShouldBe("1");
        postedAlert.Metadata["EndDate"].ShouldBe("2025-10-05");
        postedAlert.Metadata["CandidateCount"].ShouldBe("0");
        postedAlert.Body.ShouldContain("Then set its side cuts on the Side Cuts page in the Tournament Portal.");

        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
    }

    [Fact(DisplayName = "SyncAsync should post a manual-intervention alert and leave tournaments unlinked when the legacy team size has no website equivalent")]
    public async Task SyncAsync_ShouldPostAlertAndLeaveUnlinked_WhenLegacyTeamSizeHasNoWebsiteEquivalent()
    {
        // Arrange - team size 4 is not a recognized website team format; per MapLegacyTournamentType's
        // contract, an unmapped shape skips the exact-type narrowing step rather than eliminating every
        // remaining candidate, so both team candidates below stay ambiguous.
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var doubles = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Doubles, endDate, ct);
        var trios = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Trios, endDate, ct);
        await InsertLegacyTeamTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), teamSize: 4, overUnder: null);

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var job = CreateJob(manualInterventionNotifier);

        // Act
        await job.SyncAsync(1, ct);

        // Assert - Strict mock: the Setup above is the verification that NotifyAsync was called.
        var unchangedDoubles = await _dbContext.Tournaments.SingleAsync(t => t.Id == doubles.Id, ct);
        var unchangedTrios = await _dbContext.Tournaments.SingleAsync(t => t.Id == trios.Id, ct);
        unchangedDoubles.LegacyId.ShouldBeNull();
        unchangedTrios.LegacyId.ShouldBeNull();
    }

    [Fact(DisplayName = "SyncAsync should post a manual-intervention alert and leave tournaments unlinked when multiple candidates share the same exact type")]
    public async Task SyncAsync_ShouldPostAlertAndLeaveUnlinked_WhenMultipleCandidatesShareTheSameExactType()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var endDate = new DateOnly(2025, 10, 5);
        var seasonId = await CreateSeasonAsync(ct);
        var first = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        var second = await CreateUnlinkedTournamentAsync(seasonId, TournamentType.Singles, endDate, ct);
        await InsertLegacySinglesTournamentAsync(1, endDate.ToDateTime(TimeOnly.MinValue), singlesTournamentType: 0);

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        DiscordAlert? postedAlert = null;
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlert = alert)
            .Returns(Task.CompletedTask);
        var job = CreateJob(manualInterventionNotifier);

        // Act
        await job.SyncAsync(1, ct);

        // Assert - Strict mock: the Setup above is the verification that NotifyAsync was called.
        postedAlert.ShouldNotBeNull();
        postedAlert.Severity.ShouldBe(DiscordAlertSeverity.Critical);
        postedAlert.Metadata.ShouldNotBeNull();
        postedAlert.Metadata["CandidateCount"].ShouldBe("2");
        var unchangedFirst = await _dbContext.Tournaments.SingleAsync(t => t.Id == first.Id, ct);
        var unchangedSecond = await _dbContext.Tournaments.SingleAsync(t => t.Id == second.Id, ct);
        unchangedFirst.LegacyId.ShouldBeNull();
        unchangedSecond.LegacyId.ShouldBeNull();
    }
}