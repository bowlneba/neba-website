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
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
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

namespace Neba.Api.Tests.Legacy.Tournaments;

// TEMPORARY: remove when registrations move to the website.
// One file, deleted with the production files it covers.

[IntegrationTest]
[Component("Legacy")]
public sealed class SyncPaidEntryCountEndpointTests : IAsyncLifetime
{
    private const string ValidApiKey = "test-legacy-api-key";
    private const string Path = "/legacy/tournaments/entry-count/sync";

    private readonly Mock<IBackgroundJobClient> _jobs = new(MockBehavior.Strict);
    private WebApplication _app = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(_jobs.Object);
        // The whole /legacy group builds its route metadata at the first request, so every validator is needed.
        builder.Services.AddScoped<IValidator<SyncSquadScoresRequest>, SyncSquadScoresRequestValidator>();
        builder.Services.AddScoped<IValidator<CompleteTournamentRequest>, CompleteTournamentRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateTournamentStatsRequest>, UpdateTournamentStatsRequestValidator>();
        builder.Services.AddScoped<IValidator<NewBowlerRequest>, NewBowlerRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateBowlerRequest>, UpdateBowlerRequestValidator>();
        builder.Services.AddScoped<IValidator<NewBowlerMembershipRequest>, NewBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateBowlerMembershipRequest>, UpdateBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<DeleteBowlerMembershipRequest>, DeleteBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<NewRegistrationRequest>, NewRegistrationRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateRegistrationRequest>, UpdateRegistrationRequestValidator>();
        builder.Services.AddScoped<IValidator<DeleteRegistrationRequest>, DeleteRegistrationRequestValidator>();
        builder.Services.AddScoped<IValidator<NewTournamentRequest>, NewTournamentRequestValidator>();
        builder.Services.AddScoped<IValidator<NewHallOfFameInductionRequest>, NewHallOfFameInductionRequestValidator>();
        builder.Services.AddScoped<IValidator<CompleteSeasonRequest>, CompleteSeasonRequestValidator>();
        builder.Services.AddSingleton(Options.Create(new LegacySettings { ApiKey = ValidApiKey }));

        _app = builder.Build();
        _app.MapLegacyGroup();

        await _app.StartAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync(TestContext.Current.CancellationToken);
        await _app.DisposeAsync();
    }

    private async Task<HttpStatusCode> PostAsync(int tournamentId, string? apiKey)
    {
        using var client = _app.GetTestClient();

        if (apiKey is not null)
        {
            client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
        }

        using var response = await client.PostAsJsonAsync(
            Path, new CompleteTournamentRequest(tournamentId), TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    [Theory(DisplayName = "A request without a good key or id should be refused and enqueue nothing")]
    [InlineData(42, null, HttpStatusCode.Unauthorized, TestDisplayName = "No key")]
    [InlineData(42, "wrong", HttpStatusCode.Unauthorized, TestDisplayName = "Wrong key")]
    [InlineData(0, ValidApiKey, HttpStatusCode.BadRequest, TestDisplayName = "Bad id")]
    public async Task Post_ShouldRefuse(int tournamentId, string? apiKey, HttpStatusCode expected)
    {
        // Arrange

        // Act
        var status = await PostAsync(tournamentId, apiKey);

        // Assert (the strict mock would throw on an enqueue)
        status.ShouldBe(expected);
    }

    [Fact(DisplayName = "A good request should answer 202 and enqueue the job")]
    public async Task Post_ShouldEnqueue()
    {
        // Arrange
        Job? captured = null;
        _jobs.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, _) => captured = job)
            .Returns("job-1");

        // Act
        var status = await PostAsync(42, ValidApiKey);

        // Assert
        status.ShouldBe(HttpStatusCode.Accepted);
        var job = captured.ShouldNotBeNull();
        job.Type.ShouldBe(typeof(SyncPaidEntryCountJob));
        job.Args[0].ShouldBe(42);
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class SyncPaidEntryCountJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private const int TournamentId = 42;
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it with the class.")]
    private LegacySqlServerDatabase _legacy = null!;

    private readonly FakeLogger<SyncPaidEntryCountJob> _logger = new();
    private int _nextCheckIn = 1;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _legacy = await legacyFixture.GetOrCreateDatabaseAsync(nameof(SyncPaidEntryCountJobTests), CreateSchemaAsync);
        await _legacy.ResetAsync();
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private static async Task CreateSchemaAsync(SqlConnection connection)
    {
        await using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE Squads (Id int PRIMARY KEY);
            CREATE TABLE Squads_SinglesSquad (Id int PRIMARY KEY, TournamentId int NOT NULL);
            CREATE TABLE Squads_TeamSquad (Id int PRIMARY KEY, TournamentId int NOT NULL);
            CREATE TABLE CheckIns (Id int PRIMARY KEY, BowlerId int NOT NULL, SquadId int NOT NULL, Paid bit NOT NULL);
            """;
        await create.ExecuteNonQueryAsync();
    }

    private async Task SquadAsync(int squadId, int tournamentId = TournamentId)
    {
        await using var command = _legacy.Connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Squads (Id) VALUES (@SquadId);
            INSERT INTO Squads_TeamSquad (Id, TournamentId) VALUES (@SquadId, @TournamentId);
            """;
        command.Parameters.AddWithValue("@SquadId", squadId);
        command.Parameters.AddWithValue("@TournamentId", tournamentId);
        await command.ExecuteNonQueryAsync();
    }

    private async Task CheckInAsync(int squadId, int bowlerId, bool paid = true)
    {
        await using var command = _legacy.Connection.CreateCommand();
        command.CommandText = "INSERT INTO CheckIns (Id, BowlerId, SquadId, Paid) VALUES (@Id, @BowlerId, @SquadId, @Paid)";
        command.Parameters.AddWithValue("@Id", _nextCheckIn++);
        command.Parameters.AddWithValue("@BowlerId", bowlerId);
        command.Parameters.AddWithValue("@SquadId", squadId);
        command.Parameters.AddWithValue("@Paid", paid);
        await command.ExecuteNonQueryAsync();
    }

    private async Task SeedTournamentAsync(
        TournamentType? type = null, TournamentStatus? status = null, int? storedCount = null)
    {
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(
            tournamentType: type ?? TournamentType.Baker,
            legacyId: TournamentId,
            seasonId: season.Id,
            status: status ?? TournamentStatus.Completed,
            paidEntryCount: storedCount);

        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task SyncAsync()
    {
        await using var db = fixture.CreateDbContext();

        await new SyncPaidEntryCountJob(db, _legacy.Connection, new FakeTimeProvider(Now), _logger)
            .SyncAsync(TournamentId, TestContext.Current.CancellationToken);
    }

    private async Task<(int? Count, DateTimeOffset? CopiedAt)> ReadAsync()
    {
        await using var db = fixture.CreateDbContext();
        var tournament = await db.Tournaments.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);

        return (tournament.PaidEntryCount, tournament.PaidEntryCountCopiedAtUtc);
    }

    [Theory(DisplayName = "SyncAsync should count each paid check-in row on the Baker's squads, with the copy time")]
    [InlineData(nameof(TournamentStatus.Completed), TestDisplayName = "Completed")]
    [InlineData(nameof(TournamentStatus.Truncated), TestDisplayName = "Truncated")]
    public async Task SyncAsync_ShouldStorePaidCount(string status)
    {
        // Arrange
        await SeedTournamentAsync(status: TournamentStatus.FromName(status));
        await SquadAsync(1);
        await SquadAsync(2);
        await SquadAsync(3, tournamentId: 99);
        await CheckInAsync(1, bowlerId: 1);
        await CheckInAsync(1, bowlerId: 1);
        await CheckInAsync(1, bowlerId: 2, paid: false);
        await CheckInAsync(2, bowlerId: 1);
        await CheckInAsync(3, bowlerId: 3);

        // Act
        await SyncAsync();

        // Assert
        (await ReadAsync()).ShouldBe((3, Now));
        _logger.Collector.LatestRecord.Message.ShouldBe($"Recorded 3 paid entries for legacy tournament {TournamentId}.");
    }

    [Fact(DisplayName = "SyncAsync should store 0 when no paid check-in exists")]
    public async Task SyncAsync_ShouldStoreZero()
    {
        // Arrange
        await SeedTournamentAsync();

        // Act
        await SyncAsync();

        // Assert
        (await ReadAsync()).Count.ShouldBe(0);
    }

    [Fact(DisplayName = "SyncAsync should overwrite the count after a late check-in")]
    public async Task SyncAsync_ShouldOverwrite()
    {
        // Arrange
        await SeedTournamentAsync();
        await SquadAsync(1);
        await CheckInAsync(1, bowlerId: 1);
        await SyncAsync();
        await CheckInAsync(1, bowlerId: 2);

        // Act
        await SyncAsync();

        // Assert
        (await ReadAsync()).Count.ShouldBe(2);
    }

    [Theory(DisplayName = "SyncAsync should store nothing for a non-Baker or a Baker not yet bowled")]
    [InlineData(false, TestDisplayName = "Not a Baker")]
    [InlineData(true, TestDisplayName = "Scheduled Baker")]
    public async Task SyncAsync_ShouldSkip(bool baker)
    {
        // Arrange
        await SeedTournamentAsync(
            type: baker ? TournamentType.Baker : TournamentType.Singles,
            status: baker ? TournamentStatus.Scheduled : TournamentStatus.Completed);
        await SquadAsync(1);
        await CheckInAsync(1, bowlerId: 1);

        // Act
        await SyncAsync();

        // Assert
        (await ReadAsync()).Count.ShouldBeNull();
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level
            .ShouldBe(baker ? LogLevel.Warning : LogLevel.Information);
    }

    [Fact(DisplayName = "SyncAsync should log a warning when no tournament has the legacy id")]
    public async Task SyncAsync_ShouldWarn_WhenNotFound()
    {
        // Arrange

        // Act
        await SyncAsync();

        // Assert
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    [Fact(DisplayName = "SyncAsync should throw and keep the old count when the legacy query fails")]
    public async Task SyncAsync_ShouldThrow_WhenLegacyQueryFails()
    {
        // Arrange
        await SeedTournamentAsync(storedCount: 7);
        await using var broken = new SqlConnection(
            new SqlConnectionStringBuilder(_legacy.Connection.ConnectionString) { InitialCatalog = "master" }.ConnectionString);
        await using var db = fixture.CreateDbContext();
        var job = new SyncPaidEntryCountJob(db, broken, new FakeTimeProvider(Now), _logger);

        // Act
        var sync = () => job.SyncAsync(TournamentId, TestContext.Current.CancellationToken);

        // Assert
        await sync.ShouldThrowAsync<SqlException>();
        (await ReadAsync()).Count.ShouldBe(7);
    }
}