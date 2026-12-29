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
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Legacy.Bowlers;

// Mirrors the single-file shape of the production source (Legacy/Bowlers/NewBowler.cs) so the
// whole test suite for this backdoor action is removed alongside it at sunset with no leftover
// test files to hunt down.

[UnitTest]
[Component("Legacy")]
public sealed class NewBowlerRequestValidatorTests
{
    private readonly NewBowlerRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed when BowlerId is greater than zero")]
    public void Validate_ShouldSucceed_WhenBowlerIdIsGreaterThanZero()
    {
        // Arrange
        var request = new NewBowlerRequest(1);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should fail when BowlerId is not greater than zero")]
    [InlineData(0, TestDisplayName = "Zero")]
    [InlineData(-1, TestDisplayName = "Negative")]
    public void Validate_ShouldFail_WhenBowlerIdIsNotGreaterThanZero(int bowlerId)
    {
        // Arrange
        var request = new NewBowlerRequest(bowlerId);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(NewBowlerRequest.BowlerId));
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class NewBowlerEndpointTests : IAsyncLifetime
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
        builder.Services.AddScoped<IValidator<NewBowlerRequest>, NewBowlerRequestValidator>();
        // UpdateBowlerRequest's and NewTournamentRequest's validators are also required here:
        // MapLegacyGroup() below maps every endpoint in the /legacy group (not just this one), and
        // ASP.NET Core builds route metadata for the whole group on the first request to any of its
        // endpoints - an unregistered IValidator<T> for a sibling endpoint throws at that point, not
        // just when that sibling is called.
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
        builder.Services.AddScoped<IValidator<NewHallOfFameInductionRequest>, NewHallOfFameInductionRequestValidator>();
        builder.Services.AddScoped<IValidator<CompleteSeasonRequest>, CompleteSeasonRequestValidator>();
        builder.Services.AddSingleton(Options.Create(new LegacySettings { ApiKey = ValidApiKey }));

        _app = builder.Build();

        // Route through the real /legacy group (LegacyApiKeyFilter + MapLegacyEndpoints), not
        // MapNewBowler() directly, so this test actually exercises the filter that protects the
        // route as deployed, and the relative path registered in NewBowler.cs.
        _app.MapLegacyGroup();

        await _app.StartAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync(TestContext.Current.CancellationToken);
        await _app.DisposeAsync();
    }

    [Fact(DisplayName = "POST /legacy/bowlers/new returns 401 and does not enqueue a job when the X-Api-Key header is missing")]
    public async Task Post_ShouldReturn401AndNotEnqueue_WhenApiKeyHeaderIsMissing()
    {
        // Arrange
        using var client = _app.GetTestClient();

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/bowlers/new",
            new NewBowlerRequest(42),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "POST /legacy/bowlers/new returns 401 and does not enqueue a job when the X-Api-Key header is wrong")]
    public async Task Post_ShouldReturn401AndNotEnqueue_WhenApiKeyHeaderIsWrong()
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "wrong-key");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/bowlers/new",
            new NewBowlerRequest(42),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "POST /legacy/bowlers/new returns 400 and does not enqueue a job when BowlerId is invalid")]
    public async Task Post_ShouldReturn400AndNotEnqueue_WhenBowlerIdIsInvalid()
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/bowlers/new",
            new NewBowlerRequest(0),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "POST /legacy/bowlers/new returns 202 and enqueues a NewBowlerSyncJob with the request's BowlerId")]
    public async Task Post_ShouldReturn202AndEnqueueSyncJob_WhenApiKeyAndBowlerIdAreValid()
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
            "/legacy/bowlers/new",
            new NewBowlerRequest(42),
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        capturedJob.ShouldNotBeNull();
        capturedJob.Type.ShouldBe(typeof(NewBowlerSyncJob));
        capturedJob.Method.Name.ShouldBe(nameof(NewBowlerSyncJob.SyncAsync));
        capturedJob.Args[0].ShouldBe(42);
    }
}

[UnitTest]
[Component("Legacy")]
public sealed class LegacyBowlerExtensionsTests
{
    [Fact(DisplayName = "CreateFromLegacy should return a Bowler with the mapped fields when the name is valid")]
    public void CreateFromLegacy_ShouldReturnBowlerWithMappedFields_WhenNameIsValid()
    {
        // Arrange

        // Act
        var result = Bowler.CreateFromLegacy(
            "David",
            "Smith",
            middleName: "M",
            suffix: NameSuffix.Jr,
            legacyId: 123,
            gender: Gender.Male,
            dateOfBirth: new DateOnly(1990, 1, 1));

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Name.FirstName.ShouldBe("David");
        result.Value.Name.LastName.ShouldBe("Smith");
        result.Value.Name.MiddleName.ShouldBe("M");
        result.Value.Name.Suffix.ShouldBe(NameSuffix.Jr);
        result.Value.Name.Nickname.ShouldBeNull();
        result.Value.LegacyId.ShouldBe(123);
        result.Value.Gender.ShouldBe(Gender.Male);
        result.Value.DateOfBirth.ShouldBe(new DateOnly(1990, 1, 1));
    }

    [Fact(DisplayName = "CreateFromLegacy should return a Bowler with the nickname mapped when a nickname is provided")]
    public void CreateFromLegacy_ShouldReturnBowlerWithNicknameMapped_WhenNicknameIsProvided()
    {
        // Arrange

        // Act
        var result = Bowler.CreateFromLegacy(
            "William",
            "Smith",
            nickname: "Bill");

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Name.Nickname.ShouldBe("Bill");
    }

    [Fact(DisplayName = "CreateFromLegacy should return an error when the first name is blank")]
    public void CreateFromLegacy_ShouldReturnError_WhenFirstNameIsBlank()
    {
        // Arrange

        // Act
        var result = Bowler.CreateFromLegacy(string.Empty, "Smith");

        // Assert
        result.IsError.ShouldBeTrue();
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class NewBowlerSyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    // Owned by LegacySqlServerFixture, not this class - it's one persistent database reused across
    // this class's tests and disposed once by the fixture at the end of the run, not per test.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it with the class.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;

    // Ownership (and disposal) of the connection belongs to LegacySqlServerFixture via _legacyDatabase.
    private SqlConnection _legacyConnection => _legacyDatabase.Connection;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        // Real SQL Server (Testcontainers.MsSql), matching neba-fwk's actual engine. One database
        // for this test class, created once on the shared container (see LegacySqlServerFixture)
        // and reused across its tests; Respawn resets the data before each test.
        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(NewBowlerSyncJobTests), CreateSchemaAsync);
        await _legacyDatabase.ResetAsync();
    }

    private static async Task CreateSchemaAsync(SqlConnection connection)
    {
        await using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE Bowlers (
                Id int PRIMARY KEY,
                FirstName nvarchar(100) NOT NULL,
                MiddleInitial nvarchar(10) NULL,
                LastName nvarchar(100) NOT NULL,
                Suffix nvarchar(10) NULL,
                Gender int NOT NULL,
                DateOfBirth datetime NULL,
                UsbcId nvarchar(20) NULL,
                MailingAddress_Street nvarchar(50) NOT NULL DEFAULT '',
                MailingAddress_City nvarchar(50) NOT NULL DEFAULT '',
                MailingAddress_State nvarchar(2) NOT NULL DEFAULT '',
                MailingAddress_Zip nvarchar(9) NOT NULL DEFAULT '',
                Email nvarchar(50) NOT NULL DEFAULT '',
                Deceased bit NOT NULL DEFAULT 0
            )
            """;
        await create.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private async Task InsertLegacyBowlerAsync(
        int id,
        string firstName = "David",
        string? middleInitial = null,
        string lastName = "Smith",
        string? suffix = null,
        int gender = 0,
        DateTime? dateOfBirth = null,
        string? usbcId = null,
        string street = "",
        string city = "",
        string state = "",
        string zip = "",
        string email = "",
        bool deceased = false)
    {
        await using var insert = _legacyConnection.CreateCommand();
        insert.CommandText = """
            INSERT INTO Bowlers (Id, FirstName, MiddleInitial, LastName, Suffix, Gender, DateOfBirth, UsbcId,
                MailingAddress_Street, MailingAddress_City, MailingAddress_State, MailingAddress_Zip, Email, Deceased)
            VALUES (@Id, @FirstName, @MiddleInitial, @LastName, @Suffix, @Gender, @DateOfBirth, @UsbcId,
                @Street, @City, @State, @Zip, @Email, @Deceased)
            """;
        insert.Parameters.AddWithValue("@Street", street);
        insert.Parameters.AddWithValue("@City", city);
        insert.Parameters.AddWithValue("@State", state);
        insert.Parameters.AddWithValue("@Zip", zip);
        insert.Parameters.AddWithValue("@Email", email);
        insert.Parameters.AddWithValue("@Deceased", deceased);
        insert.Parameters.AddWithValue("@Id", id);
        insert.Parameters.AddWithValue("@FirstName", firstName);
        insert.Parameters.AddWithValue("@MiddleInitial", (object?)middleInitial ?? DBNull.Value);
        insert.Parameters.AddWithValue("@LastName", lastName);
        insert.Parameters.AddWithValue("@Suffix", (object?)suffix ?? DBNull.Value);
        insert.Parameters.AddWithValue("@Gender", gender);
        insert.Parameters.AddWithValue("@DateOfBirth", dateOfBirth is null ? DBNull.Value : dateOfBirth.Value);
        insert.Parameters.AddWithValue("@UsbcId", (object?)usbcId ?? DBNull.Value);
        await insert.ExecuteNonQueryAsync();
    }

    private NewBowlerSyncJob CreateJob(
        FakeLogger<NewBowlerSyncJob>? logger = null,
        Mock<IManualInterventionNotifier>? notifier = null,
        AppDbContext? dbContext = null,
        Mock<IBackgroundJobClient>? jobs = null) =>
        new(
            dbContext ?? _dbContext,
            _legacyConnection,
            (jobs ?? LegacyJobClientMocks.Accepting()).Object,
            (notifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            logger ?? new FakeLogger<NewBowlerSyncJob>());

    [Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob with the legacy id only after the bowler is saved")]
    public async Task SyncAsync_ShouldQueueSsnJobAfterSave_WhenBowlerIsCreated()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1);
        var savedAtQueueTime = new List<bool>();
        var queued = new List<Job>();
        var jobs = LegacyJobClientMocks.Accepting(queued, _ =>
        {
            using var check = fixture.CreateDbContext();
            savedAtQueueTime.Add(check.Set<Bowler>().Any(b => b.LegacyId == 1));
        });

        // Act
        await CreateJob(jobs: jobs).SyncAsync(1, ct);

        // Assert
        var ssnJob = queued.ShouldHaveSingleItem();
        ssnJob.Type.ShouldBe(typeof(BowlerSsnSyncJob));
        ssnJob.Method.Name.ShouldBe(nameof(BowlerSsnSyncJob.SyncAsync));
        ssnJob.Args[0].ShouldBe(1);
        savedAtQueueTime.ShouldBe([true]);
    }

    [Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob when the bowler was already synced")]
    public async Task SyncAsync_ShouldQueueSsnJob_WhenAlreadySynced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _dbContext.Set<Bowler>().Add(BowlerFactory.Create(legacyId: 1));
        await _dbContext.SaveChangesAsync(ct);
        await InsertLegacyBowlerAsync(1);
        var queued = new List<Job>();

        // Act
        await CreateJob(jobs: LegacyJobClientMocks.Accepting(queued)).SyncAsync(1, ct);

        // Assert
        var ssnJob = queued.ShouldHaveSingleItem();
        ssnJob.Type.ShouldBe(typeof(BowlerSsnSyncJob));
        ssnJob.Args[0].ShouldBe(1);
    }

    [Fact(DisplayName = "SyncAsync should not queue the SSN job when the legacy id is not found")]
    public async Task SyncAsync_ShouldNotQueue_WhenRowMissing()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);

        // Act
        await CreateJob(jobs: jobs).SyncAsync(999, ct);

        // Assert
        jobs.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should not queue the SSN job when the bowler cannot be created")]
    public async Task SyncAsync_ShouldNotQueue_WhenNameIsInvalid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, firstName: string.Empty);
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);

        // Act
        await CreateJob(jobs: jobs).SyncAsync(1, ct);

        // Assert
        jobs.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should not queue the SSN job when the bowler save throws")]
    public async Task SyncAsync_ShouldNotQueue_WhenSaveThrows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1);
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        await using var failing = fixture.CreateDbContext(new ThrowingSaveInterceptor());
        var job = CreateJob(dbContext: failing, jobs: jobs);

        // Act
        var act = () => job.SyncAsync(1, ct);

        // Assert
        await act.ShouldThrowAsync<DbUpdateException>();
        jobs.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should never name bowler_ssns in its SQL")]
    public async Task SyncAsync_ShouldNotNameSsnTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var other = BowlerFactory.Create(legacyId: 900);
        _dbContext.Set<Bowler>().Add(other);
        _dbContext.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(other.Id));
        await _dbContext.SaveChangesAsync(ct);
        await InsertLegacyBowlerAsync(1);
        var capture = new SqlCaptureInterceptor();
        await using var context = fixture.CreateDbContext(capture);

        // Act
        await CreateJob(dbContext: context).SyncAsync(1, ct);

        // Assert
        capture.Commands.ShouldNotBeEmpty();
        capture.AnyCommandNames("bowler_ssns").ShouldBeFalse();
    }

    [Fact(DisplayName = "SyncAsync should not create a bowler and should log a warning when the legacy id is not found")]
    public async Task SyncAsync_ShouldNotCreateBowlerAndShouldLogWarning_WhenLegacyIdIsNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var fakeLogger = new FakeLogger<NewBowlerSyncJob>();
        var job = CreateJob(fakeLogger);

        // Act
        await job.SyncAsync(999, ct);

        // Assert
        (await _dbContext.Set<Bowler>().AnyAsync(ct)).ShouldBeFalse();
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("999");
    }

    private static Mock<IManualInterventionNotifier> CapturingNotifier(List<DiscordAlert> alerts)
    {
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => alerts.Add(alert))
            .Returns(Task.CompletedTask);

        return notifier;
    }

    private static string AlertText(DiscordAlert alert)
        => alert.Title + " " + alert.Body + " " + string.Join(" ", alert.Metadata!.Values);

    [Fact(DisplayName = "SyncAsync should save the address, email and saved text from the legacy row")]
    public async Task SyncAsync_ShouldSaveAddressEmailAndText_FromLegacyRow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, street: "123 Main St", city: "Hartford", state: "CT", zip: "06103", email: "test@domain.com");
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Address.ShouldNotBeNull();
        bowler.Address.Street.ShouldBe("123 Main St");
        bowler.Address.City.ShouldBe("Hartford");
        bowler.Address.Region.ShouldBe("CT");
        bowler.Address.PostalCode.ShouldBe("06103");
        bowler.Address.Coordinates.ShouldBeNull();
        bowler.EmailAddress!.Value.ShouldBe("test@domain.com");
        bowler.LegacyAddressText.ShouldBe("123 MAIN ST, HARTFORD, CT 06103");
        bowler.IsDeceased.ShouldBeFalse();
    }

    [Fact(DisplayName = "SyncAsync should extract a quoted nickname from the legacy first name")]
    public async Task SyncAsync_ShouldExtractQuotedNickname_FromLegacyFirstName()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, firstName: "William \"Bill\"");
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Name.FirstName.ShouldBe("William");
        bowler.Name.Nickname.ShouldBe("Bill");
    }

    [Fact(DisplayName = "SyncAsync should create a deceased row as deceased with a region-only address, no email and its birth date")]
    public async Task SyncAsync_ShouldCreateDeceasedBowler_FromDeceasedRow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(
            1,
            dateOfBirth: new DateTime(1950, 3, 4, 0, 0, 0, DateTimeKind.Unspecified),
            state: "MA",
            email: "gone@domain.com",
            deceased: true);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.IsDeceased.ShouldBeTrue();
        bowler.EmailAddress.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBeNull();
        bowler.Address.ShouldNotBeNull();
        bowler.Address.Region.ShouldBe("MA");
        bowler.Address.Street.ShouldBeEmpty();
        bowler.DateOfBirth.ShouldBe(new DateOnly(1950, 3, 4));
    }

    [Fact(DisplayName = "SyncAsync should create the bowler and alert with the legacy bowler id when the address cannot be read")]
    public async Task SyncAsync_ShouldCreateBowlerAndAlert_WhenAddressCannotBeRead()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(7, street: "123 Main St", city: "Hartford", state: "XX", zip: "06103");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(7, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 7, ct);
        bowler.Address.ShouldBeNull();
        var alert = alerts.ShouldHaveSingleItem();
        alert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        alert.Body.ShouldBe(LegacyContactAlerts.Body);
        alert.Metadata!["AddressUnreadable"].ShouldBe("7");
    }

    [Fact(DisplayName = "SyncAsync should send the alert before saving, so a failed alert saves no bowler")]
    public async Task SyncAsync_ShouldSaveNothing_WhenAlertFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(7, email: "not an email");
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("discord down"));
        var job = CreateJob(notifier: notifier);

        // Act
        Task act() => job.SyncAsync(7, ct);

        // Assert
        await Should.ThrowAsync<InvalidOperationException>(act);
        (await _dbContext.Set<Bowler>().AnyAsync(ct)).ShouldBeFalse();
    }

    [Fact(DisplayName = "SyncAsync should create the bowler and alert when the email is invalid")]
    public async Task SyncAsync_ShouldCreateBowlerAndAlert_WhenEmailIsInvalid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(7, email: "not an email");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(7, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 7, ct);
        bowler.EmailAddress.ShouldBeNull();
        alerts.ShouldHaveSingleItem().Metadata!["EmailInvalid"].ShouldBe("7");
    }

    [Fact(DisplayName = "SyncAsync should create the bowler without an address, save the stand-in text and alert")]
    public async Task SyncAsync_ShouldCreateBowlerWithoutAddressAndAlert_WhenRowIsStandIn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(7, street: "10 Rue Main", city: "Granby", state: "CT", zip: "99999");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(7, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 7, ct);
        bowler.Address.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBe("10 RUE MAIN, GRANBY, CT 99999");
        alerts.ShouldHaveSingleItem().Metadata!["StandInWithoutAddress"].ShouldBe("7");
    }

    [Fact(DisplayName = "SyncAsync should leave an already synced bowler's address untouched and send no alert")]
    public async Task SyncAsync_ShouldLeaveAddressUntouched_WhenBowlerIsAlreadySynced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var existing = BowlerFactory.Create(
            legacyId: 1,
            address: AddressFactory.CreateUsAddress(),
            legacyAddressText: "KEPT");
        await _dbContext.Set<Bowler>().AddAsync(existing, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();
        await InsertLegacyBowlerAsync(1, street: "9 Other St", city: "Boston", state: "MA", zip: "02108");
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().AsNoTracking().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Address.ShouldBe(existing.Address);
        bowler.LegacyAddressText.ShouldBe("KEPT");
    }

    [Fact(DisplayName = "SyncAsync should name only legacy bowler ids and reasons in the alert and log")]
    public async Task SyncAsync_ShouldNameOnlyIdsAndReasons_InAlertAndLog()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(7, street: "123 Secret Lane", city: "Hiddenville", state: "XX", zip: "06103", email: "private person@x");
        var alerts = new List<DiscordAlert>();
        var logger = new FakeLogger<NewBowlerSyncJob>();
        var job = CreateJob(logger, CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(7, ct);

        // Assert
        var text = AlertText(alerts.ShouldHaveSingleItem());
        text.ShouldNotContain("Secret", Case.Insensitive);
        text.ShouldNotContain("Hiddenville", Case.Insensitive);
        text.ShouldNotContain("06103");
        text.ShouldNotContain("private", Case.Insensitive);
        foreach (var record in logger.Collector.GetSnapshot())
        {
            record.Message.ShouldNotContain("Secret", Case.Insensitive);
            record.Message.ShouldNotContain("Hiddenville", Case.Insensitive);
            record.Message.ShouldNotContain("private", Case.Insensitive);
        }
    }

    [Fact(DisplayName = "SyncAsync should persist a bowler mapped from the legacy row when the legacy id is found")]
    public async Task SyncAsync_ShouldPersistMappedBowler_WhenLegacyIdIsFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(
            1,
            firstName: "David",
            middleInitial: "M",
            lastName: "Smith",
            suffix: "Jr",
            gender: 0,
            dateOfBirth: new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Name.FirstName.ShouldBe("David");
        bowler.Name.MiddleName.ShouldBe("M");
        bowler.Name.LastName.ShouldBe("Smith");
        bowler.Name.Suffix.ShouldBe(NameSuffix.Jr);
        bowler.Gender.ShouldBe(Gender.Male);
        bowler.DateOfBirth.ShouldBe(new DateOnly(1990, 1, 1));
    }

    [Theory(DisplayName = "SyncAsync should store the trimmed legacy UsbcId, or null when it is blank")]
    [InlineData("4821-09317", "4821-09317", TestDisplayName = "Present")]
    [InlineData("  4821-09317  ", "4821-09317", TestDisplayName = "Padded")]
    [InlineData("   ", null, TestDisplayName = "Whitespace")]
    [InlineData(null, null, TestDisplayName = "Null")]
    public async Task SyncAsync_ShouldMapUsbcId_FromLegacyUsbcIdColumn(string? legacyUsbcId, string? expectedUsbcId)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, usbcId: legacyUsbcId);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.UsbcId.ShouldBe(expectedUsbcId);
    }

    [Theory(DisplayName = "SyncAsync should map the legacy Gender column to the right Gender")]
    [InlineData(0, "Male")]
    [InlineData(1, "Female")]
    [InlineData(-1, null)]
    [InlineData(2, null)]
    public async Task SyncAsync_ShouldMapGender_FromLegacyGenderColumn(int legacyGender, string? expectedGenderName)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, gender: legacyGender);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Gender?.Name.ShouldBe(expectedGenderName);
    }

    [Fact(DisplayName = "SyncAsync should leave DateOfBirth null when the legacy row has no date of birth")]
    public async Task SyncAsync_ShouldLeaveDateOfBirthNull_WhenLegacyRowHasNoDateOfBirth()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, dateOfBirth: null);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.DateOfBirth.ShouldBeNull();
    }

    [Theory(DisplayName = "SyncAsync should map a recognized legacy suffix regardless of trailing period or case")]
    [InlineData("Jr", "Jr")]
    [InlineData("Jr.", "Jr")]
    [InlineData("JR.", "Jr")]
    [InlineData("II", "II")]
    public async Task SyncAsync_ShouldMapRecognizedSuffix_RegardlessOfTrailingPeriodOrCase(string legacySuffix, string expectedSuffixName)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, suffix: legacySuffix);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Name.Suffix.ShouldNotBeNull();
        bowler.Name.Suffix.Name.ShouldBe(expectedSuffixName);
    }

    [Theory(DisplayName = "SyncAsync should leave the suffix null when the legacy suffix is blank")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SyncAsync_ShouldLeaveSuffixNull_WhenLegacySuffixIsBlank(string? legacySuffix)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, suffix: legacySuffix);
        var fakeLogger = new FakeLogger<NewBowlerSyncJob>();
        var job = CreateJob(fakeLogger);

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Name.Suffix.ShouldBeNull();
        fakeLogger.Collector.GetSnapshot().ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should leave the suffix null and log a warning when the legacy suffix is unrecognized")]
    public async Task SyncAsync_ShouldLeaveSuffixNullAndLogWarning_WhenLegacySuffixIsUnrecognized()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, suffix: "Esq");
        var fakeLogger = new FakeLogger<NewBowlerSyncJob>();
        var job = CreateJob(fakeLogger);

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Name.Suffix.ShouldBeNull();
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("Esq");
    }

    [Fact(DisplayName = "SyncAsync should not create a bowler and should log an error when the mapped name is invalid")]
    public async Task SyncAsync_ShouldNotCreateBowlerAndShouldLogError_WhenMappedNameIsInvalid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, firstName: string.Empty);
        var fakeLogger = new FakeLogger<NewBowlerSyncJob>();
        var job = CreateJob(fakeLogger);

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        (await _dbContext.Set<Bowler>().AnyAsync(ct)).ShouldBeFalse();
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Error);
    }

    [Fact(DisplayName = "SyncAsync should be a no-op and should log information when the legacy id was already synced")]
    public async Task SyncAsync_ShouldBeNoOpAndLogInformation_WhenLegacyIdWasAlreadySynced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var existing = BowlerFactory.Create(name: NameFactory.Create(firstName: "Original", lastName: "Bowler"), legacyId: 1);
        await _dbContext.Set<Bowler>().AddAsync(existing, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        await InsertLegacyBowlerAsync(1, firstName: "Changed", lastName: "Name");
        var fakeLogger = new FakeLogger<NewBowlerSyncJob>();
        var job = CreateJob(fakeLogger);

        // Act
        await job.SyncAsync(1, ct);

        // Assert - strictly create-only: a repeat call for the same LegacyId is a no-op, never an update.
        var bowlers = await _dbContext.Set<Bowler>().Where(b => b.LegacyId == 1).ToListAsync(ct);
        bowlers.ShouldHaveSingleItem();
        bowlers[0].Name.FirstName.ShouldBe("Original");
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
    }
}