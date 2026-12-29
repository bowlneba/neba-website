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
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.HallOfFame.Domain;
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
using Neba.TestFactory.HallOfFame;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Storage;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Legacy.HallOfFame;

// Mirrors the single-file shape of the production source (Legacy/HallOfFame/HallOfFameTests.cs) so the
// whole test suite for this backdoor action is removed alongside it at sunset with no leftover
// test files to hunt down.

[UnitTest]
[Component("Legacy")]
public sealed class NewHallOfFameInductionRequestValidatorTests
{
    private readonly NewHallOfFameInductionRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed when HallOfFameIds is non-empty and every id is greater than zero")]
    public void Validate_ShouldSucceed_WhenHallOfFameIdsIsNonEmptyAndEveryIdIsGreaterThanZero()
    {
        // Arrange
        var request = new NewHallOfFameInductionRequest([1, 2, 3]);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should fail when HallOfFameIds is empty")]
    public void Validate_ShouldFail_WhenHallOfFameIdsIsEmpty()
    {
        // Arrange
        var request = new NewHallOfFameInductionRequest([]);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(NewHallOfFameInductionRequest.HallOfFameIds));
    }

    [Theory(DisplayName = "Validate should fail when any HallOfFameIds entry is not greater than zero")]
    [InlineData(0, TestDisplayName = "Zero")]
    [InlineData(-1, TestDisplayName = "Negative")]
    public void Validate_ShouldFail_WhenAnyHallOfFameIdsEntryIsNotGreaterThanZero(int invalidId)
    {
        // Arrange
        var request = new NewHallOfFameInductionRequest([1, invalidId]);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class NewHallOfFameInductionEndpointTests : IAsyncLifetime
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
        builder.Services.AddScoped<IValidator<NewHallOfFameInductionRequest>, NewHallOfFameInductionRequestValidator>();
        // NewBowlerRequest's/UpdateBowlerRequest's/NewTournamentRequest's validators are also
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
        builder.Services.AddScoped<IValidator<NewTournamentRequest>, NewTournamentRequestValidator>();
        builder.Services.AddScoped<IValidator<SyncSquadScoresRequest>, SyncSquadScoresRequestValidator>();
        builder.Services.AddScoped<IValidator<SyncMatchPlayRequest>, SyncMatchPlayRequestValidator>();
        builder.Services.AddScoped<IValidator<CompleteTournamentRequest>, CompleteTournamentRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateTournamentStatsRequest>, UpdateTournamentStatsRequestValidator>();
        builder.Services.AddScoped<IValidator<CompleteSeasonRequest>, CompleteSeasonRequestValidator>();
        builder.Services.AddSingleton(Options.Create(new LegacySettings { ApiKey = ValidApiKey }));

        _app = builder.Build();

        // Route through the real /legacy group (LegacyApiKeyFilter + MapLegacyEndpoints), not
        // MapNewHallOfFameInduction() directly, so this test actually exercises the filter that
        // protects the route as deployed, and the relative path registered in HallOfFameTests.cs.
        _app.MapLegacyGroup();

        await _app.StartAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync(TestContext.Current.CancellationToken);
        await _app.DisposeAsync();
    }

    [Fact(DisplayName = "POST /legacy/hall-of-fame/new returns 401 and does not enqueue a job when the X-Api-Key header is missing")]
    public async Task Post_ShouldReturn401AndNotEnqueue_WhenApiKeyHeaderIsMissing()
    {
        // Arrange
        using var client = _app.GetTestClient();

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/hall-of-fame/new",
            new NewHallOfFameInductionRequest([42]),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "POST /legacy/hall-of-fame/new returns 401 and does not enqueue a job when the X-Api-Key header is wrong")]
    public async Task Post_ShouldReturn401AndNotEnqueue_WhenApiKeyHeaderIsWrong()
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "wrong-key");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/hall-of-fame/new",
            new NewHallOfFameInductionRequest([42]),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "POST /legacy/hall-of-fame/new returns 400 and does not enqueue a job when HallOfFameIds is empty")]
    public async Task Post_ShouldReturn400AndNotEnqueue_WhenHallOfFameIdsIsEmpty()
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/hall-of-fame/new",
            new NewHallOfFameInductionRequest([]),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "POST /legacy/hall-of-fame/new returns 202 and enqueues a NewHallOfFameInductionSyncJob with the request's HallOfFameIds")]
    public async Task Post_ShouldReturn202AndEnqueueSyncJob_WhenApiKeyAndHallOfFameIdsAreValid()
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
            "/legacy/hall-of-fame/new",
            new NewHallOfFameInductionRequest([101, 102]),
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        capturedJob.ShouldNotBeNull();
        capturedJob.Type.ShouldBe(typeof(NewHallOfFameInductionSyncJob));
        capturedJob.Method.Name.ShouldBe(nameof(NewHallOfFameInductionSyncJob.SyncAsync));
        capturedJob.Args[0].ShouldBe((IReadOnlyCollection<int>)[101, 102]);
    }
}

[UnitTest]
[Component("Legacy")]
public sealed class LegacyHallOfFameInductionExtensionsTests
{
    [Fact(DisplayName = "CreateFromLegacy should return an induction with the mapped fields and a single category")]
    public void CreateFromLegacy_ShouldReturnInductionWithMappedFieldsAndSingleCategory()
    {
        // Arrange
        var bowlerId = BowlerId.New();

        // Act
        var result = HallOfFameInduction.CreateFromLegacy(bowlerId, 2025, HallOfFameCategory.SuperiorPerformance);

        // Assert
        result.BowlerId.ShouldBe(bowlerId);
        result.Year.ShouldBe(2025);
        result.Categories.ShouldBe([HallOfFameCategory.SuperiorPerformance]);
    }

    [Fact(DisplayName = "ApplyLegacyCategory should add a category that is not already present")]
    public void ApplyLegacyCategory_ShouldAddCategory_WhenNotAlreadyPresent()
    {
        // Arrange
        var induction = HallOfFameInductionFactory.Create(categories: [HallOfFameCategory.SuperiorPerformance]);

        // Act
        induction.ApplyLegacyCategory(HallOfFameCategory.MeritoriousService);

        // Assert
        induction.Categories.ShouldBe([HallOfFameCategory.SuperiorPerformance, HallOfFameCategory.MeritoriousService], ignoreOrder: true);
    }

    [Fact(DisplayName = "ApplyLegacyCategory should be a no-op when the category is already present")]
    public void ApplyLegacyCategory_ShouldBeNoOp_WhenCategoryIsAlreadyPresent()
    {
        // Arrange
        var induction = HallOfFameInductionFactory.Create(categories: [HallOfFameCategory.SuperiorPerformance]);

        // Act
        induction.ApplyLegacyCategory(HallOfFameCategory.SuperiorPerformance);

        // Assert
        induction.Categories.ShouldBe([HallOfFameCategory.SuperiorPerformance]);
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class NewHallOfFameInductionSyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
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

        // Real SQL Server (Testcontainers.MsSql), matching neba-fwk's actual engine. One database
        // for this test class, created once on the shared container (see LegacySqlServerFixture)
        // and reused across its tests, Respawn resetting the data before each - this also means the
        // "IN (@Id0, @Id1, ...)" scalar-parameter workaround in NewHallOfFameInductionSyncJob.SyncAsync
        // (needed because Microsoft.Data.SqlClient, unlike Npgsql, has no native array parameter
        // support) is now exercised against the real provider it was written to accommodate, not
        // just against Postgres by coincidence.
        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(NewHallOfFameInductionSyncJobTests), CreateSchemaAsync);
        await _legacyDatabase.ResetAsync();
    }

    private static async Task CreateSchemaAsync(SqlConnection connection)
    {
        await using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE HallOfFame (
                Id int PRIMARY KEY,
                BowlerId int NOT NULL,
                Category int NOT NULL,
                Year int NOT NULL
            )
            """;
        await create.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private async Task InsertLegacyHallOfFameRowAsync(int id, int bowlerId, int category, int year)
    {
        await using var insert = _legacyConnection.CreateCommand();
        insert.CommandText = """
            INSERT INTO HallOfFame (Id, BowlerId, Category, Year)
            VALUES (@Id, @BowlerId, @Category, @Year)
            """;
        insert.Parameters.AddWithValue("@Id", id);
        insert.Parameters.AddWithValue("@BowlerId", bowlerId);
        insert.Parameters.AddWithValue("@Category", category);
        insert.Parameters.AddWithValue("@Year", year);
        await insert.ExecuteNonQueryAsync();
    }

    private async Task<Bowler> CreateSyncedBowlerAsync(int legacyBowlerId, CancellationToken ct)
    {
        var bowler = BowlerFactory.Create(legacyId: legacyBowlerId);
        await _dbContext.Bowlers.AddAsync(bowler, ct);
        await _dbContext.SaveChangesAsync(ct);
        return bowler;
    }

    private NewHallOfFameInductionSyncJob CreateJob(
        Mock<IManualInterventionNotifier>? manualInterventionNotifier = null,
        FakeLogger<NewHallOfFameInductionSyncJob>? logger = null) =>
        new(
            _dbContext,
            _legacyConnection,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            (manualInterventionNotifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            logger ?? new FakeLogger<NewHallOfFameInductionSyncJob>());

    [Fact(DisplayName = "SyncAsync should log a warning and make no changes when a legacy id is not found")]
    public async Task SyncAsync_ShouldLogWarningAndMakeNoChanges_WhenLegacyIdIsNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var fakeLogger = new FakeLogger<NewHallOfFameInductionSyncJob>();
        var job = CreateJob(logger: fakeLogger);

        // Act
        await job.SyncAsync([999], ct);

        // Assert - Strict email mock: any SendAsync call without a setup would throw.
        (await _dbContext.HallOfFameInductions.AnyAsync(ct)).ShouldBeFalse();
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("999");
    }

    [Fact(DisplayName = "SyncAsync should create an induction mapped from the legacy row when the bowler and category resolve")]
    public async Task SyncAsync_ShouldCreateMappedInduction_WhenBowlerAndCategoryResolve()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await CreateSyncedBowlerAsync(legacyBowlerId: 5, ct);
        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 5, category: 100, year: 2025);
        var job = CreateJob();

        // Act
        await job.SyncAsync([1], ct);

        // Assert
        var induction = await _dbContext.HallOfFameInductions.SingleAsync(i => i.BowlerId == bowler.Id, ct);
        induction.Year.ShouldBe(2025);
        induction.Categories.ShouldBe([HallOfFameCategory.SuperiorPerformance]);
    }

    [Fact(DisplayName = "SyncAsync should evict the inductions, champions and Hall of Fame points cache tags after saving")]
    public async Task SyncAsync_ShouldEvictInductionsAndChampionsCacheTags_AfterSaving()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateSyncedBowlerAsync(legacyBowlerId: 5, ct);
        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 5, category: 100, year: 2025);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string inductionsCacheKey = "hall-of-fame-inductions-cache-test";
        const string championsCacheKey = "champions-cache-test";
        await cache.GetOrSetAsync(inductionsCacheKey, _ => Task.FromResult("stale-cached-value"), tags: ["neba:hall-of-fame:inductions"], token: ct);
        await cache.GetOrSetAsync(championsCacheKey, _ => Task.FromResult("stale-cached-value"), tags: ["neba:tournaments:champions"], token: ct);
        const string pointsCacheKey = "points-cache-test";
        await cache.GetOrSetAsync(pointsCacheKey, _ => Task.FromResult("stale-cached-value"), tags: ["neba:hall-of-fame:points"], token: ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync([1], ct);

        // Assert - a stale cached value would be returned by GetOrSetAsync instead of invoking the factory.
        var inductionsValueAfterSync = await cache.GetOrSetAsync(inductionsCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        inductionsValueAfterSync.ShouldBe("fresh-value");
        var championsValueAfterSync = await cache.GetOrSetAsync(championsCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        championsValueAfterSync.ShouldBe("fresh-value");
        var pointsValueAfterSync = await cache.GetOrSetAsync(pointsCacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        pointsValueAfterSync.ShouldBe("fresh-value");
    }

    [Theory(DisplayName = "SyncAsync should map the legacy Category column to the right website categories")]
    [InlineData(100, "Superior Performance")]
    [InlineData(200, "Meritorious Service")]
    [InlineData(500, "Friend of NEBA")]
    public async Task SyncAsync_ShouldMapCategory_FromLegacyCategoryColumn(int legacyCategory, string expectedCategoryName)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await CreateSyncedBowlerAsync(legacyBowlerId: 5, ct);
        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 5, category: legacyCategory, year: 2025);
        var job = CreateJob();

        // Act
        await job.SyncAsync([1], ct);

        // Assert
        var induction = await _dbContext.HallOfFameInductions.SingleAsync(i => i.BowlerId == bowler.Id, ct);
        induction.Categories.ShouldHaveSingleItem().Name.ShouldBe(expectedCategoryName);
    }

    [Fact(DisplayName = "SyncAsync should map the legacy Combined category to both website categories on the same row")]
    public async Task SyncAsync_ShouldMapCombinedCategory_ToBothWebsiteCategories()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await CreateSyncedBowlerAsync(legacyBowlerId: 5, ct);
        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 5, category: 300, year: 2025);
        var job = CreateJob();

        // Act
        await job.SyncAsync([1], ct);

        // Assert
        var induction = await _dbContext.HallOfFameInductions.SingleAsync(i => i.BowlerId == bowler.Id, ct);
        induction.Categories.ShouldBe(
            [HallOfFameCategory.SuperiorPerformance, HallOfFameCategory.MeritoriousService],
            ignoreOrder: true);
    }

    [Fact(DisplayName = "SyncAsync should log a warning and create no induction when the legacy category is unmapped")]
    public async Task SyncAsync_ShouldLogWarningAndCreateNoInduction_WhenLegacyCategoryIsUnmapped()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateSyncedBowlerAsync(legacyBowlerId: 5, ct);
        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 5, category: 999, year: 2025);
        var fakeLogger = new FakeLogger<NewHallOfFameInductionSyncJob>();
        var job = CreateJob(logger: fakeLogger);

        // Act
        await job.SyncAsync([1], ct);

        // Assert
        (await _dbContext.HallOfFameInductions.AnyAsync(ct)).ShouldBeFalse();
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("999");
    }

    [Fact(DisplayName = "SyncAsync should post a manual-intervention alert and create no induction when the bowler cannot be resolved")]
    public async Task SyncAsync_ShouldPostAlertAndCreateNoInduction_WhenBowlerCannotBeResolved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 999, category: 100, year: 2025);

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        DiscordAlert? postedAlert = null;
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => postedAlert = alert)
            .Returns(Task.CompletedTask);

        var fakeLogger = new FakeLogger<NewHallOfFameInductionSyncJob>();
        var job = CreateJob(manualInterventionNotifier, fakeLogger);

        // Act
        await job.SyncAsync([1], ct);

        // Assert - Strict mock: the Setup above is the verification that NotifyAsync was called.
        (await _dbContext.HallOfFameInductions.AnyAsync(ct)).ShouldBeFalse();
        postedAlert.ShouldNotBeNull();
        postedAlert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        postedAlert.Metadata.ShouldNotBeNull();
        postedAlert.Metadata["LegacyHallOfFameId"].ShouldBe("1");
        postedAlert.Metadata["LegacyBowlerId"].ShouldBe("999");
        postedAlert.Metadata["Year"].ShouldBe("2025");

        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
    }

    [Fact(DisplayName = "SyncAsync should merge two legacy rows for the same bowler and year into one induction when synced in one call")]
    public async Task SyncAsync_ShouldMergeTwoRowsIntoOneInduction_WhenSameBowlerAndYearSyncedInOneCall()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await CreateSyncedBowlerAsync(legacyBowlerId: 5, ct);
        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 5, category: 100, year: 2025);
        await InsertLegacyHallOfFameRowAsync(2, bowlerId: 5, category: 200, year: 2025);
        var job = CreateJob();

        // Act
        await job.SyncAsync([1, 2], ct);

        // Assert
        var inductions = await _dbContext.HallOfFameInductions.Where(i => i.BowlerId == bowler.Id).ToListAsync(ct);
        inductions.ShouldHaveSingleItem();
        inductions[0].Categories.ShouldBe(
            [HallOfFameCategory.SuperiorPerformance, HallOfFameCategory.MeritoriousService],
            ignoreOrder: true);
    }

    [Fact(DisplayName = "SyncAsync should merge a second legacy row into the existing induction when synced across two separate calls")]
    public async Task SyncAsync_ShouldMergeSecondRowIntoExistingInduction_WhenSyncedAcrossTwoSeparateCalls()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await CreateSyncedBowlerAsync(legacyBowlerId: 5, ct);
        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 5, category: 100, year: 2025);
        var firstJob = CreateJob();
        await firstJob.SyncAsync([1], ct);
        _dbContext.ChangeTracker.Clear();

        await InsertLegacyHallOfFameRowAsync(2, bowlerId: 5, category: 200, year: 2025);
        var secondJob = CreateJob();

        // Act
        await secondJob.SyncAsync([2], ct);

        // Assert
        var inductions = await _dbContext.HallOfFameInductions.Where(i => i.BowlerId == bowler.Id).ToListAsync(ct);
        inductions.ShouldHaveSingleItem();
        inductions[0].Categories.ShouldBe(
            [HallOfFameCategory.SuperiorPerformance, HallOfFameCategory.MeritoriousService],
            ignoreOrder: true);
    }

    [Fact(DisplayName = "SyncAsync should leave the website photo and framing unchanged when a legacy row merges into the induction")]
    public async Task SyncAsync_ShouldLeavePhotoAndFramingUnchanged_WhenLegacyRowMergesIntoInductionWithPhoto()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await CreateSyncedBowlerAsync(legacyBowlerId: 5, ct);
        var photo = StoredFileFactory.Create(container: "bowlneba-public", path: "hall-of-fame/photo/website.png");
        var induction = HallOfFameInductionFactory.Create(
            year: 2025,
            bowlerId: bowler.Id,
            categories: [HallOfFameCategory.SuperiorPerformance],
            photo: photo,
            photoFocalX: 31,
            photoFocalY: 36,
            photoZoom: 175);
        await _dbContext.HallOfFameInductions.AddAsync(induction, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 5, category: 200, year: 2025);
        var job = CreateJob();

        // Act
        await job.SyncAsync([1], ct);

        // Assert - the sync adds the category and never writes the photo or its framing: the website owns them.
        _dbContext.ChangeTracker.Clear();
        var persisted = await _dbContext.HallOfFameInductions.SingleAsync(i => i.BowlerId == bowler.Id, ct);
        persisted.Categories.ShouldBe(
            [HallOfFameCategory.SuperiorPerformance, HallOfFameCategory.MeritoriousService],
            ignoreOrder: true);
        persisted.Photo.ShouldNotBeNull().Path.ShouldBe(photo.Path);
        persisted.PhotoFocalPoint.ShouldBe(PhotoFocalPointFactory.Create(31, 36, 175));
    }

    [Fact(DisplayName = "SyncAsync should be a no-op and should log information when the legacy row's category was already synced")]
    public async Task SyncAsync_ShouldBeNoOpAndLogInformation_WhenLegacyRowCategoryWasAlreadySynced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await CreateSyncedBowlerAsync(legacyBowlerId: 5, ct);
        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 5, category: 100, year: 2025);
        var firstJob = CreateJob();
        await firstJob.SyncAsync([1], ct);
        _dbContext.ChangeTracker.Clear();

        var fakeLogger = new FakeLogger<NewHallOfFameInductionSyncJob>();
        var secondJob = CreateJob(logger: fakeLogger);

        // Act
        await secondJob.SyncAsync([1], ct);

        // Assert - strictly merge-additive: a repeat call for the same legacy row's category is a no-op.
        var inductions = await _dbContext.HallOfFameInductions.Where(i => i.BowlerId == bowler.Id).ToListAsync(ct);
        inductions.ShouldHaveSingleItem();
        inductions[0].Categories.ShouldBe([HallOfFameCategory.SuperiorPerformance]);
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain("1");
    }

    [Fact(DisplayName = "SyncAsync should sync remaining rows when one row's bowler cannot be resolved")]
    public async Task SyncAsync_ShouldSyncRemainingRows_WhenOneRowBowlerCannotBeResolved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await CreateSyncedBowlerAsync(legacyBowlerId: 5, ct);
        await InsertLegacyHallOfFameRowAsync(1, bowlerId: 999, category: 100, year: 2025);
        await InsertLegacyHallOfFameRowAsync(2, bowlerId: 5, category: 200, year: 2025);

        var manualInterventionNotifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        manualInterventionNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var job = CreateJob(manualInterventionNotifier);

        // Act
        await job.SyncAsync([1, 2], ct);

        // Assert - Strict mock: the Setup above is the verification that NotifyAsync was called.
        var induction = await _dbContext.HallOfFameInductions.SingleAsync(i => i.BowlerId == bowler.Id, ct);
        induction.Categories.ShouldBe([HallOfFameCategory.MeritoriousService]);
    }
}