using System.Diagnostics.CodeAnalysis;
using System.Globalization;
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
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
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
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Legacy;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

using Match = Neba.Api.Features.Tournaments.Domain.Match;

namespace Neba.Api.Tests.Legacy.Tournaments;

// Mirrors the single-file shape of the production source (Legacy/Tournaments/SyncMatchPlay.cs), so
// these tests are removed with it at sunset.

[UnitTest]
[Component("Legacy")]
public sealed class SyncMatchPlayRequestValidatorTests
{
    private readonly SyncMatchPlayRequestValidator _validator = new();

    [Theory(DisplayName = "Validate should fail when TournamentId is not positive")]
    [InlineData(0, TestDisplayName = "Zero")]
    [InlineData(-1, TestDisplayName = "Negative")]
    public void Validate_ShouldFail_WhenTournamentIdIsNotPositive(int tournamentId)
    {
        // Arrange
        var request = new SyncMatchPlayRequest(tournamentId);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldContain(e => e.PropertyName == nameof(SyncMatchPlayRequest.TournamentId));
    }
}

[IntegrationTest]
[Component("Legacy")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
public sealed class SyncMatchPlayEndpointTests : IAsyncLifetime
{
    private const string ValidApiKey = "test-legacy-api-key";
    private const string Route = "/legacy/tournaments/match-play/sync";

    private WebApplication _app = null!;
    private Mock<IBackgroundJobClient> _jobsMock = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();

        _jobsMock = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        builder.Services.AddSingleton(_jobsMock.Object);
        // MapLegacyGroup maps the whole group, so every sibling validator is needed too.
        builder.Services.AddScoped<IValidator<SyncMatchPlayRequest>, SyncMatchPlayRequestValidator>();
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
        // Stopped, never disposed: disposing can break FastEndpoints' static service resolver for later tests.
        await _app.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "POST match play sync returns 202 and queues the job")]
    public async Task SyncMatchPlay_ShouldReturnAccepted_AndEnqueueJob()
    {
        // Arrange
        Job? queued = null;
        _jobsMock.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, _) => queued = job)
            .Returns("job-1");
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);

        // Act
        using var response = await client.PostAsJsonAsync(Route, new SyncMatchPlayRequest(42), TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        queued.ShouldNotBeNull();
        queued.Type.ShouldBe(typeof(SyncMatchPlaySyncJob));
        queued.Args[0].ShouldBe(42);
        queued.Args[1].ShouldBe(false);
    }

    [Fact(DisplayName = "POST match play sync returns 400 and queues nothing for a tournament id of 0")]
    public async Task SyncMatchPlay_ShouldReturnBadRequest_WhenTournamentIdIsNotPositive()
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);

        // Act
        using var response = await client.PostAsJsonAsync(Route, new SyncMatchPlayRequest(0), TestContext.Current.CancellationToken);

        // Assert - strict mock: queuing would throw.
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class SyncMatchPlaySyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private const int LegacyTournamentId = 500;
    private const int Masters = 6;

    private readonly FailOnNthSaveInterceptor _failingSaves = new();
    private readonly LargestSaveInterceptor _saveSizes = new();
    private readonly RunOnNextSaveInterceptor _duringSave = new();
    private readonly Mock<IBackgroundJobClient> _jobs = new(MockBehavior.Strict);
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly List<DiscordAlert> _alerts = [];
    private readonly Mock<IDomainEventPublisher> _publisher = new(MockBehavior.Strict);
    private readonly List<IDomainEvent> _published = [];
    private readonly FakeLogger<SyncMatchPlaySyncJob> _logger = new();
    private AppDbContext _dbContext = null!;

    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it with the class.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;
    private ServiceProvider _serviceProvider = null!;

    public async ValueTask InitializeAsync()
    {
        _dbContext = fixture.CreateRetryingDbContext(_failingSaves, _saveSizes, _duringSave);
        await fixture.ResetAsync();

        var services = new ServiceCollection();
        services.AddFusionCache();
        _serviceProvider = services.BuildServiceProvider();

        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(SyncMatchPlaySyncJobTests), CreateSchemaAsync);
        await _legacyDatabase.ResetAsync();

        _notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);
        _publisher.Setup(p => p.Publish(It.IsAny<IDomainEvent>())).Callback<IDomainEvent>(_published.Add);
    }

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    [Fact(DisplayName = "A sync saves finalists, matches and game scores")]
    public async Task SyncAsync_ShouldSaveFinalistsAndMatches()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(FourBowlerRows(), ct);

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        var saved = await ReadAsync(ct);
        saved.Finalists.Count.ShouldBe(4);
        saved.Finalists.Select(f => f.Seed).Order().ShouldBe([1, 2, 3, 4]);
        saved.Matches.Count.ShouldBe(3);
        saved.Matches.SelectMany(m => m.Competitors).Sum(c => c.Scores.Count).ShouldBe(6);
    }

    [Fact(DisplayName = "A Masters final reads back as Final, whose stored value is 0")]
    public async Task SyncAsync_ShouldReloadFinalSideAsFinal_NotNull()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(LegacyMatchPlaySamples.Masters2023(), ct, type: Masters);
        SetUpSchedule(); // Losers round 6 is a tie on 213.

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        var saved = await ReadAsync(ct);
        saved.Matches.Count.ShouldBe(31);
        saved.Matches.Count(m => m.BracketSide == MatchBracketSide.Final).ShouldBe(1);
        saved.Matches.ShouldAllBe(m => m.BracketSide != null);
        _saveSizes.Largest.ShouldBeLessThanOrEqualTo(50);
    }

    [Fact(DisplayName = "A second sync gives the same result and keeps finalist ids")]
    public async Task SyncAsync_ShouldGiveSameResultAndKeepFinalistIds_WhenRunTwice()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(FourBowlerRows(), ct);
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        var first = Describe(await ReadAsync(ct));

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        Describe(await ReadAsync(ct)).ShouldBe(first);
    }

    [Fact(DisplayName = "An entered tie breaker score survives a second sync")]
    public async Task SyncAsync_ShouldKeepTieBreakerScore_WhenRunTwice()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(TiedFinalRows(), ct);
        SetUpSchedule();
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        await _dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE app.match_competitors SET tie_breaker_score = CASE WHEN won THEN 30 ELSE 25 END", ct);

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        var competitors = (await ReadAsync(ct)).Matches.Single().Competitors;
        competitors.Single(c => c.Won).TieBreakerScore.ShouldBe(30);
        competitors.Single(c => !c.Won).TieBreakerScore.ShouldBe(25);
    }

    [Fact(DisplayName = "A tie schedules one notice, and a second sync schedules none")]
    public async Task SyncAsync_ShouldScheduleOneNotice_WhenTieIsNew()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(TiedFinalRows(), ct);
        var scheduled = SetUpSchedule();

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        var (job, state) = scheduled.ShouldHaveSingleItem();
        job.Type.ShouldBe(typeof(NotifyTiedMatchJob));
        job.Args[0].ShouldBe(LegacyTournamentId);
        job.Args[1].ShouldBeOfType<TiedMatch>().BowlerIds.Length.ShouldBe(2);
        state.ShouldBeOfType<ScheduledState>().EnqueueAt.ShouldBeGreaterThan(DateTime.UtcNow.AddMinutes(14));
    }

    [Fact(DisplayName = "A tie score typed in while a sync is writing is kept")]
    public async Task SyncAsync_ShouldKeepTieBreakerScore_WhenTypedDuringSync()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(TiedFinalRows(), ct);
        SetUpSchedule();
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        _duringSave.Action = async () =>
        {
            await using var other = fixture.CreateDbContext();
            await other.Database.ExecuteSqlRawAsync(
                "UPDATE app.match_competitors SET tie_breaker_score = CASE WHEN won THEN 30 ELSE 25 END", ct);
        };

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        var competitors = (await ReadAsync(ct)).Matches.Single().Competitors;
        competitors.Single(c => c.Won).TieBreakerScore.ShouldBe(30);
        competitors.Single(c => !c.Won).TieBreakerScore.ShouldBe(25);
    }

    [Fact(DisplayName = "A tie notice is scheduled even when publishing fails")]
    public async Task SyncAsync_ShouldScheduleNotice_WhenPublishThrows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(TiedFinalRows(), ct);
        var scheduled = SetUpSchedule();
        _publisher.Setup(p => p.Publish(It.IsAny<IDomainEvent>())).Throws<InvalidOperationException>();

        // Act
        await Should.ThrowAsync<InvalidOperationException>(() => CreateJob().SyncAsync(LegacyTournamentId, false, ct));

        // Assert
        scheduled.ShouldHaveSingleItem().Job.Type.ShouldBe(typeof(NotifyTiedMatchJob));
    }

    [Fact(DisplayName = "A tie in a tournament before 2026 schedules nothing")]
    public async Task SyncAsync_ShouldScheduleNothing_WhenTiedTournamentIsBefore2026()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(TiedFinalRows(), ct, end: new DateTime(2025, 10, 4, 0, 0, 0, DateTimeKind.Unspecified));

        // Act - strict job mock: scheduling would throw.
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        (await ReadAsync(ct)).Matches.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Seeds that swap places are saved")]
    public async Task SyncAsync_ShouldSwapSeeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await SeedAsync(FourBowlerRows(), ct);
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        var ids = (await ReadAsync(ct)).Finalists.ToDictionary(f => f.BowlerId, f => f.Id);

        // Bowler 4 is pasted first now, so seeds 1 and 4 change hands.
        await _legacyDatabase.ResetAsync();
        await InsertTournamentAsync(LegacyTournamentId);
        await InsertRowsAsync(LegacyTournamentId,
            [Row(1, 4, 4, 180, false), Row(2, 1, 4, 220, true), Row(3, 2, 4, 220, true), Row(4, 3, 4, 180, false),
             Row(5, 1, 2, 220, true), Row(6, 2, 2, 180, false)]);

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        var saved = await ReadAsync(ct);
        saved.Finalists.Single(f => f.BowlerId == bowlers[4]).Seed.ShouldBe(1);
        saved.Finalists.Single(f => f.BowlerId == bowlers[1]).Seed.ShouldBe(4);
        saved.Finalists.ToDictionary(f => f.BowlerId, f => f.Id).ShouldBe(ids, ignoreOrder: true);
    }

    [Fact(DisplayName = "A field of 64 saves in batches of 50 rows or fewer")]
    public async Task SyncAsync_ShouldSave64FieldInBatches()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var rows = new List<LegacyMatchPlayRow>();
        foreach (var round in BracketLayout.Rounds(64))
        {
            foreach (var pair in BracketLayout.SeedOrder(round).Chunk(2))
            {
                rows.Add(Row(rows.Count + 1, pair.Min(), round, 220, true));
                rows.Add(Row(rows.Count + 1, pair.Max(), round, 180, false));
            }
        }

        await SeedAsync(rows, ct);

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        var saved = await ReadAsync(ct);
        saved.Finalists.Count.ShouldBe(64);
        saved.Matches.Count.ShouldBe(63);
        _saveSizes.Largest.ShouldBeLessThanOrEqualTo(50);
    }

    [Fact(DisplayName = "A failed save leaves the earlier match play as it was")]
    public async Task SyncAsync_ShouldRollBack_WhenASaveFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(FourBowlerRows(), ct);
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        var before = Describe(await ReadAsync(ct));
        _failingSaves.FailOnCall(2, new InvalidOperationException("boom"));

        // Act
        await Should.ThrowAsync<InvalidOperationException>(() => CreateJob().SyncAsync(LegacyTournamentId, false, ct));

        // Assert
        _failingSaves.Disarm();
        Describe(await ReadAsync(ct)).ShouldBe(before);
    }

    [Fact(DisplayName = "No rows in the Software clears matches and finalists")]
    public async Task SyncAsync_ShouldClear_WhenSoftwareHasNoRows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(FourBowlerRows(), ct);
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        await _legacyDatabase.ResetAsync();
        await InsertTournamentAsync(LegacyTournamentId);

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        var saved = await ReadAsync(ct);
        saved.Finalists.ShouldBeEmpty();
        saved.Matches.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Team tournaments and years before 2026 are skipped")]
    [InlineData(2, 2026, TestDisplayName = "Team")]
    [InlineData(null, 2025, TestDisplayName = "2025")]
    public async Task SyncAsync_ShouldSkip_WhenTeamOrBefore2026(int? teamSize, int year)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(FourBowlerRows(), ct, end: new DateTime(year, 10, 4, 0, 0, 0, DateTimeKind.Unspecified), teamSize: teamSize);

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        (await ReadAsync(ct)).Matches.ShouldBeEmpty();
        _alerts.ShouldBeEmpty();
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain("is not synced");
    }

    [Fact(DisplayName = "A half-entered opening round keeps the saved match play and tells nobody")]
    public async Task SyncAsync_ShouldKeepData_WhenStillBeingEntered()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(FourBowlerRows(), ct);
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        var before = Describe(await ReadAsync(ct));
        await _legacyDatabase.ResetAsync();
        await InsertTournamentAsync(LegacyTournamentId);
        await InsertRowsAsync(LegacyTournamentId, [.. FourBowlerRows().Take(3)]);

        // Act - strict job mock: scheduling a second look would throw.
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        Describe(await ReadAsync(ct)).ShouldBe(before);
        _alerts.ShouldBeEmpty();
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain("still being entered");
    }

    [Fact(DisplayName = "A save that fails once for a passing reason is run again and saves once")]
    public async Task SyncAsync_ShouldSaveOnce_WhenATransientFailureIsRetried()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(FourBowlerRows(), ct);
        _failingSaves.FailOnCall(2, new TimeoutException("passing"));

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        var saved = await ReadAsync(ct);
        saved.Finalists.Count.ShouldBe(4);
        saved.Matches.Count.ShouldBe(3);
        saved.Matches.Sum(m => m.Competitors.Count).ShouldBe(6);
    }

    [Fact(DisplayName = "A round robin changes nothing and sends one Info alert")]
    public async Task SyncAsync_ShouldAlertOnceForRoundRobin()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync([Row(1, 1, 999, 200, true)], ct);
        var job = CreateJob();

        // Act
        await job.SyncAsync(LegacyTournamentId, false, ct);
        await job.SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        _alerts.ShouldHaveSingleItem().Severity.ShouldBe(DiscordAlertSeverity.Info);
    }

    [Fact(DisplayName = "A first failed check schedules another look and alerts nobody")]
    public async Task SyncAsync_ShouldScheduleRecheck_WhenCheckFailsFirstTime()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync([Row(1, 1, 2, 180, true), Row(2, 2, 2, 190, false)], ct);
        Job? queued = null;
        ScheduledState? state = null;
        _jobs.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, s) => (queued, state) = (job, (ScheduledState)s))
            .Returns("job-1");

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        queued.ShouldNotBeNull();
        queued.Args[1].ShouldBe(true);
        state.ShouldNotBeNull();
        state.EnqueueAt.ShouldBeGreaterThan(DateTime.UtcNow.AddMinutes(14));
        _alerts.ShouldBeEmpty();
        (await ReadAsync(ct)).Matches.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed second look alerts once")]
    public async Task SyncAsync_ShouldAlertOnce_WhenRecheckFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync([Row(1, 1, 2, 180, true), Row(2, 2, 2, 190, false)], ct);
        var job = CreateJob();

        // Act
        await job.SyncAsync(LegacyTournamentId, true, ct);
        await job.SyncAsync(LegacyTournamentId, true, ct);

        // Assert
        var alert = _alerts.ShouldHaveSingleItem();
        _logger.Collector.GetSnapshot().ShouldAllBe(r => r.Level == LogLevel.Warning && r.Message.Contains("LowerScoreWon"));
        _logger.Collector.Count.ShouldBe(2);
        alert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        alert.Metadata.ShouldNotBeNull()["LegacyTournamentId"].ShouldBe("500");
        alert.Metadata["Round"].ShouldBe("2");
    }

    [Theory(DisplayName = "A bowler or tournament the website does not have is reported")]
    [InlineData(true, TestDisplayName = "Bowler")]
    [InlineData(false, TestDisplayName = "Tournament")]
    public async Task SyncAsync_ShouldAlert_WhenBowlerOrTournamentNotLinked(bool bowlerMissing)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        if (bowlerMissing)
        {
            await SeedAsync([Row(1, 1, 2, 220, true)], ct);
            await InsertRowsAsync(LegacyTournamentId, [Row(2, 999, 2, 180, false)]);
        }
        else
        {
            await InsertTournamentAsync(LegacyTournamentId);
            await InsertRowsAsync(LegacyTournamentId, [Row(1, 1, 2, 220, true)]);
        }

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, true, ct);

        // Assert
        var alert = _alerts.ShouldHaveSingleItem();
        if (bowlerMissing)
        {
            alert.Metadata.ShouldNotBeNull()["LegacyBowlerIds"].ShouldBe("999");
        }
        else
        {
            alert.Body.ShouldContain(LegacyMatchPlayErrors.NotLinked.Description);
        }
    }

    [Fact(DisplayName = "A change that would drop a forfeit reason keeps the old match play")]
    public async Task SyncAsync_ShouldKeepData_WhenForfeitReasonWouldBeDropped()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync([Row(1, 1, 2, 220, true), Row(2, 2, 2, 1, false)], ct);
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        await _dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE app.match_competitors SET forfeit_reason = 'Left early' WHERE forfeited", ct);

        await _legacyDatabase.ResetAsync();
        await InsertTournamentAsync(LegacyTournamentId);

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, true, ct);

        // Assert
        _alerts.ShouldHaveSingleItem();
        (await ReadAsync(ct)).Matches.Single().Competitors.Single(c => c.Forfeited).ForfeitReason.ShouldBe("Left early");
    }

    [Fact(DisplayName = "A saved sync publishes each match play event once with the tournament id")]
    public async Task SyncAsync_ShouldPublishMatchPlayReplaced_WhenSaved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(FourBowlerRows(), ct);

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        var tournamentId = (await ReadAsync(ct)).Id;
        _published.Count.ShouldBe(2);
        _published.OfType<MatchPlayReplaced>().ShouldHaveSingleItem().TournamentId.ShouldBe(tournamentId);
        _published.OfType<PlacementMatchPlayReplaced>().ShouldHaveSingleItem().TournamentId.ShouldBe(tournamentId);
    }

    [Fact(DisplayName = "A sync of a completed tournament also asks for its finals reports")]
    public async Task SyncAsync_ShouldPublishFinalsReportsOutdated_WhenCompleted()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(FourBowlerRows(), ct);
        var tournament = await _dbContext.Tournaments.SingleAsync(t => t.LegacyId == LegacyTournamentId, ct);
        tournament.CompleteTournament(entryCount: 100).IsError.ShouldBeFalse();
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);

        // Assert
        _published.OfType<FinalsReportsOutdated>().ShouldHaveSingleItem().TournamentId.ShouldBe(tournament.Id);
    }

    [Fact(DisplayName = "A sync that keeps the old match play publishes nothing")]
    public async Task SyncAsync_ShouldNotPublish_WhenForfeitReasonWouldBeDropped()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync([Row(1, 1, 2, 220, true), Row(2, 2, 2, 1, false)], ct);
        await CreateJob().SyncAsync(LegacyTournamentId, false, ct);
        await _dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE app.match_competitors SET forfeit_reason = 'Left early' WHERE forfeited", ct);
        await _legacyDatabase.ResetAsync();
        await InsertTournamentAsync(LegacyTournamentId);
        _published.Clear();

        // Act
        await CreateJob().SyncAsync(LegacyTournamentId, true, ct);

        // Assert
        _published.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A sync that cannot get the lock throws, so Hangfire retries")]
    public async Task SyncAsync_ShouldThrow_WhenLockIsHeld()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(p => p.TryAcquireAsync("match-play:500", TimeSpan.FromMinutes(1), ct))
            .ReturnsAsync((IDisposable?)null);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() => CreateJob(locks).SyncAsync(LegacyTournamentId, false, ct));
    }

    private SyncMatchPlaySyncJob CreateJob(Mock<IKeyedLockProvider>? locks = null)
    {
        if (locks is null)
        {
            var handle = new Mock<IDisposable>(MockBehavior.Strict);
            handle.Setup(h => h.Dispose());
            locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
            locks.Setup(p => p.TryAcquireAsync("match-play:500", TimeSpan.FromMinutes(1), It.IsAny<CancellationToken>()))
                .ReturnsAsync(handle.Object);
        }

        return new SyncMatchPlaySyncJob(
            _dbContext,
            _legacyDatabase.Connection,
            locks.Object,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            _jobs.Object,
            _publisher.Object,
            _notifier.Object,
            _logger);
    }

    // Seeds 1 and 4 meet, then 2 and 3; 1 beats 2 in the final. A bowler's Software id is their seed.
    private static List<LegacyMatchPlayRow> FourBowlerRows() =>
    [
        Row(1, 1, 4, 220, true), Row(2, 4, 4, 180, false), Row(3, 2, 4, 220, true), Row(4, 3, 4, 180, false),
        Row(5, 1, 2, 220, true), Row(6, 2, 2, 180, false),
    ];

    private static List<LegacyMatchPlayRow> TiedFinalRows() => [Row(1, 1, 2, 210, true), Row(2, 2, 2, 210, false)];

    private List<(Job Job, IState State)> SetUpSchedule()
    {
        var scheduled = new List<(Job, IState)>();
        _jobs.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, state) => scheduled.Add((job, state)))
            .Returns("job-1");

        return scheduled;
    }

    private static LegacyMatchPlayRow Row(int id, int bowlerId, int round, int score, bool winner)
        => LegacyMatchPlayRowFactory.Create(id: id, bowlerId: bowlerId, round: round, score: score, winner: winner);

    private async Task<Dictionary<int, BowlerId>> SeedAsync(
        IReadOnlyList<LegacyMatchPlayRow> rows, CancellationToken ct, int type = 0, DateTime? end = null, int? teamSize = null)
    {
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.Tournaments.AddAsync(
            TournamentFactory.Create(legacyId: LegacyTournamentId, seasonId: season.Id), ct);

        var legacyIds = rows.Select(r => r.BowlerId).Distinct().ToList();
        var bowlers = BowlerFactory.Bogus(legacyIds.Count).ToList();
        var added = new Dictionary<int, BowlerId>();
        foreach (var (legacyId, template) in legacyIds.Zip(bowlers))
        {
            var bowler = BowlerFactory.Create(name: template.Name, legacyId: legacyId);
            added[legacyId] = bowler.Id;
            await _dbContext.Bowlers.AddAsync(bowler, ct);
        }

        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();
        _saveSizes.Reset();

        await InsertTournamentAsync(LegacyTournamentId, type, end, teamSize);
        await InsertRowsAsync(LegacyTournamentId, rows);

        return added;
    }

    private async Task<Tournament> ReadAsync(CancellationToken ct)
    {
        _dbContext.ChangeTracker.Clear();

        return await _dbContext.Tournaments.AsNoTracking()
            .Include(t => t.Finalists)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            .SingleOrDefaultAsync(t => t.LegacyId == LegacyTournamentId, ct)
            ?? TournamentFactory.Create();
    }

    // Everything a sync writes, except match ids, which change each time.
    private static List<string> Describe(Tournament tournament)
    {
        var bowlers = tournament.Finalists.ToDictionary(f => f.Id, f => f.BowlerId);

        return
        [
            .. tournament.Finalists.Select(f => $"F {f.Id} {f.BowlerId} {f.Seed?.ToString(CultureInfo.InvariantCulture)}").Order(StringComparer.Ordinal),
            .. tournament.Matches.Select((Match m) => $"M {m.Round}/{m.MatchNumber} " + string.Join(",", m.Competitors
                .Select(c => $"{bowlers[c.TournamentFinalistId]}:{c.Won}:{string.Join('+', c.Scores.OrderBy(s => s.GameNumber).Select(s => s.Score))}")
                .Order(StringComparer.Ordinal))).Order(StringComparer.Ordinal),
        ];
    }

    private static async Task CreateSchemaAsync(SqlConnection connection)
    {
        await using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE Tournaments (Id int PRIMARY KEY, [End] datetime NOT NULL);
            CREATE TABLE Tournaments_SinglesTournament (Id int PRIMARY KEY, TournamentType int NOT NULL, FinalsFormat int NOT NULL);
            CREATE TABLE Tournaments_TeamTournament (Id int PRIMARY KEY, TeamSize int NOT NULL);
            CREATE TABLE Stats (Id int PRIMARY KEY, TournamentId int NOT NULL, BowlerId int NOT NULL);
            CREATE TABLE Stats_MatchPlayStats (
                Id int PRIMARY KEY, Round int NOT NULL, Score int NOT NULL, Games int NOT NULL,
                HighGame int NOT NULL, Winner bit NOT NULL)
            """;
        await create.ExecuteNonQueryAsync();
    }

    private async Task InsertTournamentAsync(int id, int type = 0, DateTime? end = null, int? teamSize = null)
    {
        await using var insert = _legacyDatabase.Connection.CreateCommand();
        insert.CommandText = """
            INSERT INTO Tournaments (Id, [End]) VALUES (@Id, @End);
            INSERT INTO Tournaments_SinglesTournament (Id, TournamentType, FinalsFormat)
                SELECT @Id, @Type, 0 WHERE @TeamSize IS NULL;
            INSERT INTO Tournaments_TeamTournament (Id, TeamSize)
                SELECT @Id, @TeamSize WHERE @TeamSize IS NOT NULL
            """;
        insert.Parameters.AddWithValue("@Id", id);
        insert.Parameters.AddWithValue("@End", end ?? LegacyMatchPlayHeaderRowFactory.ValidEnd);
        insert.Parameters.AddWithValue("@Type", type);
        insert.Parameters.Add(new SqlParameter("@TeamSize", System.Data.SqlDbType.Int)
        {
            Value = teamSize ?? (object)DBNull.Value
        });
        await insert.ExecuteNonQueryAsync();
    }

    private async Task InsertRowsAsync(int tournamentId, IReadOnlyList<LegacyMatchPlayRow> rows)
    {
        foreach (var row in rows)
        {
            await using var insert = _legacyDatabase.Connection.CreateCommand();
            insert.CommandText = """
                INSERT INTO Stats (Id, TournamentId, BowlerId) VALUES (@Id, @TournamentId, @BowlerId);
                INSERT INTO Stats_MatchPlayStats (Id, Round, Score, Games, HighGame, Winner)
                    VALUES (@Id, @Round, @Score, @Games, @HighGame, @Winner)
                """;
            insert.Parameters.AddWithValue("@Id", row.Id);
            insert.Parameters.AddWithValue("@TournamentId", tournamentId);
            insert.Parameters.AddWithValue("@BowlerId", row.BowlerId);
            insert.Parameters.AddWithValue("@Round", row.Round);
            insert.Parameters.AddWithValue("@Score", row.Score);
            insert.Parameters.AddWithValue("@Games", row.Games);
            insert.Parameters.AddWithValue("@HighGame", row.HighGame);
            insert.Parameters.AddWithValue("@Winner", row.Winner);
            await insert.ExecuteNonQueryAsync();
        }
    }

    private sealed class LargestSaveInterceptor : SaveChangesInterceptor
    {
        public int Largest { get; private set; }

        public void Reset() => Largest = 0;

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var changed = eventData.Context!.ChangeTracker.Entries()
                .Count(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
            Largest = Math.Max(Largest, changed);

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    // Runs the action once, after the job has read its rows and before the save writes them.
    private sealed class RunOnNextSaveInterceptor : SaveChangesInterceptor
    {
        public Func<Task>? Action { get; set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Action is { } action)
            {
                Action = null;
                await action();
            }

            return result;
        }
    }
}