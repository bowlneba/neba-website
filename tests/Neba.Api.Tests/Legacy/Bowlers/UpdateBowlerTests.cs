using System.Data.Common;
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
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Legacy;
using Neba.Api.Legacy.BowlerMemberships;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.HallOfFame;
using Neba.Api.Legacy.Registrations;
using Neba.Api.Legacy.Seasons.Complete;
using Neba.Api.Legacy.Tournaments;
using Neba.Api.Legacy.Tournaments.Complete;
using Neba.Api.Legacy.Tournaments.Stats;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Legacy;

using Neba.TestFactory.TaxReporting;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Legacy.Bowlers;

// Mirrors the single-file shape of the production source (Legacy/Bowlers/UpdateBowler.cs) so the
// whole test suite for this backdoor action is removed alongside it at sunset with no leftover
// test files to hunt down.

[UnitTest]
[Component("Legacy")]
public sealed class BowlerApplyLegacyUpdateTests
{
    private static readonly DateTime Unspecified1990 = new(1990, 6, 15, 0, 0, 0, DateTimeKind.Unspecified);

    [Fact(DisplayName = "ApplyLegacyUpdate should update Name, Gender and DateOfBirth when the name is valid")]
    public void ApplyLegacyUpdate_ShouldUpdateNameGenderAndDateOfBirth_WhenNameIsValid()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "Original", lastName: "Bowler"),
            gender: Gender.Male,
            dateOfBirth: new DateOnly(1980, 1, 1));
        var row = LegacyBowlerRowFactory.Create(
            firstName: "David \"Dave\"", middleInitial: "M", lastName: "Smith", suffix: "Jr", gender: 1, dateOfBirth: Unspecified1990);

        // Act
        var result = bowler.ApplyLegacyUpdate(row, profile: null, default, NullLogger.Instance);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Changed.ShouldBeTrue();
        bowler.Name.FirstName.ShouldBe("David");
        bowler.Name.LastName.ShouldBe("Smith");
        bowler.Name.MiddleName.ShouldBe("M");
        bowler.Name.Suffix.ShouldBe(NameSuffix.Jr);
        bowler.Name.Nickname.ShouldBe("Dave");
        bowler.Gender.ShouldBe(Gender.Female);
        bowler.DateOfBirth.ShouldBe(new DateOnly(1990, 6, 15));
    }

    [Fact(DisplayName = "ApplyLegacyUpdate should set UsbcId, and keep it when none is provided")]
    public void ApplyLegacyUpdate_ShouldSetUsbcId_WhenProvided()
    {
        // Arrange
        var bowler = BowlerFactory.Create(usbcId: "1111-11111");

        // Act
        bowler.ApplyLegacyUpdate(LegacyBowlerRowFactory.Create(usbcId: "4821-09317"), profile: null, default, NullLogger.Instance);
        var usbcIdAfterSet = bowler.UsbcId;
        bowler.ApplyLegacyUpdate(LegacyBowlerRowFactory.Create(), profile: null, default, NullLogger.Instance);

        // Assert
        usbcIdAfterSet.ShouldBe("4821-09317");
        bowler.UsbcId.ShouldBe("4821-09317");
    }

    [Fact(DisplayName = "ApplyLegacyUpdate should set Gender and DateOfBirth to null when not provided")]
    public void ApplyLegacyUpdate_ShouldSetGenderAndDateOfBirthToNull_WhenNotProvided()
    {
        // Arrange
        var bowler = BowlerFactory.Create(gender: Gender.Male, dateOfBirth: new DateOnly(1980, 1, 1));
        var row = LegacyBowlerRowFactory.Create(gender: 2, dateOfBirth: null);

        // Act
        bowler.ApplyLegacyUpdate(row, profile: null, default, NullLogger.Instance);

        // Assert
        bowler.Gender.ShouldBeNull();
        bowler.DateOfBirth.ShouldBeNull();
    }

    [Fact(DisplayName = "ApplyLegacyUpdate should keep the website nickname when the first name has no quoted nickname")]
    public void ApplyLegacyUpdate_ShouldKeepNickname_WhenFirstNameHasNoQuotedNickname()
    {
        // Arrange
        var bowler = BowlerFactory.Create(name: NameFactory.Create(firstName: "David", lastName: "Smith", nickname: "Dave"));
        var row = LegacyBowlerRowFactory.Create(firstName: "David", lastName: "Smith");

        // Act
        bowler.ApplyLegacyUpdate(row, profile: null, default, NullLogger.Instance);

        // Assert
        bowler.Name.Nickname.ShouldBe("Dave");
    }

    [Fact(DisplayName = "ApplyLegacyUpdate should keep a legal name the website holds before verification")]
    public void ApplyLegacyUpdate_ShouldKeepName_WhenNameHeld()
    {
        // Arrange
        var bowler = BowlerFactory.Create(name: NameFactory.Create(firstName: "Joseph", lastName: "Smith", nickname: "Joe"));
        var profile = BowlerTaxProfileFactory.CreateNameHeld(bowler.Id);
        var row = LegacyBowlerRowFactory.Create(firstName: "Joe", lastName: "Smith");

        // Act
        bowler.ApplyLegacyUpdate(row, profile, BowlerTaxProfileFactory.ValidAt, NullLogger.Instance);

        // Assert
        bowler.Name.FirstName.ShouldBe("Joseph");
        bowler.Name.Nickname.ShouldBe("Joe");
        profile.Differences.ShouldHaveSingleItem().Field.ShouldBe(OwnedField.FirstName);
    }

    [Fact(DisplayName = "ApplyLegacyUpdate should keep a deceased bowler's date of birth when none is provided")]
    public void ApplyLegacyUpdate_ShouldKeepDateOfBirth_WhenBowlerIsDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(dateOfBirth: new DateOnly(1950, 3, 4), isDeceased: true);
        var row = LegacyBowlerRowFactory.Create(dateOfBirth: null);

        // Act
        bowler.ApplyLegacyUpdate(row, profile: null, default, NullLogger.Instance);

        // Assert
        bowler.DateOfBirth.ShouldBe(new DateOnly(1950, 3, 4));
    }

    [Fact(DisplayName = "ApplyLegacyUpdate should keep the date of birth when the row brings the mark and no birth date")]
    public void ApplyLegacyUpdate_ShouldKeepDateOfBirth_WhenRowBringsTheMark()
    {
        // Arrange
        var bowler = BowlerFactory.Create(dateOfBirth: new DateOnly(1950, 3, 4));
        var row = LegacyBowlerRowFactory.Create(dateOfBirth: null, deceased: true);

        // Act
        bowler.ApplyLegacyUpdate(row, profile: null, default, NullLogger.Instance);

        // Assert
        bowler.IsDeceased.ShouldBeTrue();
        bowler.DateOfBirth.ShouldBe(new DateOnly(1950, 3, 4));
    }

    [Fact(DisplayName = "ApplyLegacyUpdate should replace a deceased bowler's date of birth when one is provided")]
    public void ApplyLegacyUpdate_ShouldReplaceDateOfBirth_WhenOneIsProvided()
    {
        // Arrange
        var bowler = BowlerFactory.Create(dateOfBirth: new DateOnly(1950, 3, 4), isDeceased: true);
        var row = LegacyBowlerRowFactory.Create(dateOfBirth: Unspecified1990);

        // Act
        bowler.ApplyLegacyUpdate(row, profile: null, default, NullLogger.Instance);

        // Assert
        bowler.DateOfBirth.ShouldBe(new DateOnly(1990, 6, 15));
    }

    [Fact(DisplayName = "ApplyLegacyUpdate should still clear a living bowler's date of birth when none is provided")]
    public void ApplyLegacyUpdate_ShouldClearDateOfBirth_WhenBowlerIsLiving()
    {
        // Arrange
        var bowler = BowlerFactory.Create(dateOfBirth: new DateOnly(1980, 1, 1));
        var row = LegacyBowlerRowFactory.Create(dateOfBirth: null);

        // Act
        bowler.ApplyLegacyUpdate(row, profile: null, default, NullLogger.Instance);

        // Assert
        bowler.DateOfBirth.ShouldBeNull();
    }

    [Fact(DisplayName = "ApplyLegacyUpdate should return Changed false when nothing differs")]
    public void ApplyLegacyUpdate_ShouldReturnChangedFalse_WhenNothingDiffers()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "David", lastName: "Smith"),
            gender: Gender.Male,
            dateOfBirth: new DateOnly(1990, 6, 15),
            emailAddress: EmailAddressFactory.Create());
        var row = LegacyBowlerRowFactory.Create(
            firstName: "David", lastName: "Smith", gender: 0, dateOfBirth: Unspecified1990,
            street: string.Empty, city: string.Empty, state: string.Empty, zip: string.Empty);

        // Act
        var result = bowler.ApplyLegacyUpdate(row, profile: null, default, NullLogger.Instance);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Changed.ShouldBeFalse();
    }

    [Fact(DisplayName = "ApplyLegacyUpdate should apply nothing and return the error when the name is invalid")]
    public void ApplyLegacyUpdate_ShouldApplyNothing_WhenNameIsInvalid()
    {
        // Arrange
        var bowler = BowlerFactory.Create(gender: Gender.Male, dateOfBirth: new DateOnly(1980, 1, 1));
        var original = bowler.Name;
        var row = LegacyBowlerRowFactory.Create(firstName: " ", gender: 1, dateOfBirth: Unspecified1990, deceased: true);

        // Act
        var result = bowler.ApplyLegacyUpdate(row, profile: null, default, NullLogger.Instance);

        // Assert
        result.IsError.ShouldBeTrue();
        bowler.Name.ShouldBe(original);
        bowler.Gender.ShouldBe(Gender.Male);
        bowler.DateOfBirth.ShouldBe(new DateOnly(1980, 1, 1));
        bowler.IsDeceased.ShouldBeFalse();
    }
}

[UnitTest]
[Component("Legacy")]
public sealed class UpdateBowlerRequestValidatorTests
{
    private readonly UpdateBowlerRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed when BowlerId is greater than zero")]
    public void Validate_ShouldSucceed_WhenBowlerIdIsGreaterThanZero()
    {
        // Arrange
        var request = new UpdateBowlerRequest(1);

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
        var request = new UpdateBowlerRequest(bowlerId);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(UpdateBowlerRequest.BowlerId));
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class UpdateBowlerEndpointTests : IAsyncLifetime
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
        builder.Services.AddScoped<IValidator<UpdateBowlerRequest>, UpdateBowlerRequestValidator>();
        builder.Services.AddScoped<IValidator<NewBowlerMembershipRequest>, NewBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateBowlerMembershipRequest>, UpdateBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<DeleteBowlerMembershipRequest>, DeleteBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<NewRegistrationRequest>, NewRegistrationRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateRegistrationRequest>, UpdateRegistrationRequestValidator>();
        builder.Services.AddScoped<IValidator<DeleteRegistrationRequest>, DeleteRegistrationRequestValidator>();
        // NewBowlerRequest's and NewTournamentRequest's validators are also required here:
        // MapLegacyGroup() below maps every endpoint in the /legacy group (not just this one), and
        // ASP.NET Core builds route metadata for the whole group on the first request to any of its
        // endpoints - an unregistered IValidator<T> for a sibling endpoint throws at that point, not
        // just when that sibling is called.
        builder.Services.AddScoped<IValidator<NewBowlerRequest>, NewBowlerRequestValidator>();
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
        // MapUpdateBowler() directly, so this test actually exercises the filter that protects the
        // route as deployed, and the relative path registered in UpdateBowler.cs.
        _app.MapLegacyGroup();

        await _app.StartAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync(TestContext.Current.CancellationToken);
        await _app.DisposeAsync();
    }

    [Fact(DisplayName = "POST /legacy/bowlers/update returns 401 and does not enqueue a job when the X-Api-Key header is missing")]
    public async Task Post_ShouldReturn401AndNotEnqueue_WhenApiKeyHeaderIsMissing()
    {
        // Arrange
        using var client = _app.GetTestClient();

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/bowlers/update",
            new UpdateBowlerRequest(42),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "POST /legacy/bowlers/update returns 401 and does not enqueue a job when the X-Api-Key header is wrong")]
    public async Task Post_ShouldReturn401AndNotEnqueue_WhenApiKeyHeaderIsWrong()
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "wrong-key");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/bowlers/update",
            new UpdateBowlerRequest(42),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "POST /legacy/bowlers/update returns 400 and does not enqueue a job when BowlerId is invalid")]
    public async Task Post_ShouldReturn400AndNotEnqueue_WhenBowlerIdIsInvalid()
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);

        // Act
        using var response = await client.PostAsJsonAsync(
            "/legacy/bowlers/update",
            new UpdateBowlerRequest(0),
            TestContext.Current.CancellationToken);

        // Assert - Strict mock: any Create call without a setup would throw, proving no job was enqueued.
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "POST /legacy/bowlers/update returns 202 and enqueues an UpdateBowlerSyncJob with the request's BowlerId")]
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
            "/legacy/bowlers/update",
            new UpdateBowlerRequest(42),
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        capturedJob.ShouldNotBeNull();
        capturedJob.Type.ShouldBe(typeof(UpdateBowlerSyncJob));
        capturedJob.Method.Name.ShouldBe(nameof(UpdateBowlerSyncJob.SyncAsync));
        capturedJob.Args[0].ShouldBe(42);
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class UpdateBowlerSyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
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

        // See NewBowlerSyncJobTests for the full rationale on running against a real SQL Server
        // database (LegacySqlServerFixture) for the real MSSQL neba-fwk database.
        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(UpdateBowlerSyncJobTests), CreateSchemaAsync);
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
        await _serviceProvider.DisposeAsync();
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

    private async Task<Bowler> SeedExistingBowlerAsync(
        int legacyId,
        Name? name = null,
        Gender? gender = null,
        DateOnly? dateOfBirth = null,
        string? usbcId = null,
        Address? address = null,
        EmailAddress? emailAddress = null,
        string? legacyAddressText = null,
        bool isDeceased = false)
    {
        var bowler = BowlerFactory.Create(
            name: name, legacyId: legacyId, gender: gender, dateOfBirth: dateOfBirth, usbcId: usbcId,
            address: address, emailAddress: emailAddress, legacyAddressText: legacyAddressText, isDeceased: isDeceased);
        await _dbContext.Set<Bowler>().AddAsync(bowler, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _dbContext.ChangeTracker.Clear();
        return bowler;
    }

    private UpdateBowlerSyncJob CreateJob(
        FakeLogger<UpdateBowlerSyncJob>? logger = null,
        Mock<IManualInterventionNotifier>? notifier = null,
        AppDbContext? dbContext = null,
        Mock<IBackgroundJobClient>? jobs = null) =>
        new(
            dbContext ?? _dbContext,
            _legacyConnection,
            (jobs ?? LegacyJobClientMocks.Accepting()).Object,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            (notifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            logger ?? new FakeLogger<UpdateBowlerSyncJob>(),
            TinTestServices.Profiles(dbContext ?? _dbContext),
            TinTestServices.Alerts(dbContext ?? _dbContext),
            TimeProvider.System);

    [Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob after saving a changed bowler")]
    public async Task SyncAsync_ShouldQueueSsnJobAfterSave_WhenBowlerChanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, name: NameFactory.Create(lastName: "Jones"));
        await InsertLegacyBowlerAsync(1, lastName: "Smith");
        var lastNameAtQueueTime = new List<string>();
        var queued = new List<Job>();
        var jobs = LegacyJobClientMocks.Accepting(queued, _ =>
        {
            using var check = fixture.CreateDbContext();
            lastNameAtQueueTime.Add(check.Set<Bowler>().AsNoTracking().Single(b => b.LegacyId == 1).Name.LastName);
        });

        // Act
        await CreateJob(jobs: jobs).SyncAsync(1, ct);

        // Assert
        var ssnJob = queued.ShouldHaveSingleItem();
        ssnJob.Type.ShouldBe(typeof(BowlerSsnSyncJob));
        ssnJob.Args[0].ShouldBe(1);
        lastNameAtQueueTime.ShouldBe(["Smith"]);
    }

    [Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob when nothing on the bowler changed, since only the SSN may have")]
    public async Task SyncAsync_ShouldQueueSsnJob_WhenUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1);
        await InsertLegacyBowlerAsync(1);
        await CreateJob().SyncAsync(1, ct); // The first run brings the bowler level with the Software.
        _dbContext.ChangeTracker.Clear();
        var queued = new List<Job>();

        // Act
        await CreateJob(jobs: LegacyJobClientMocks.Accepting(queued)).SyncAsync(1, ct);

        // Assert
        queued.ShouldHaveSingleItem().Type.ShouldBe(typeof(BowlerSsnSyncJob));
    }

    [Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob after creating a bowler the website did not have")]
    public async Task SyncAsync_ShouldQueueSsnJob_WhenFallbackCreates()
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
        queued.ShouldHaveSingleItem().Type.ShouldBe(typeof(BowlerSsnSyncJob));
        savedAtQueueTime.ShouldBe([true]);
    }

    [Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob when the legacy name is rejected but the website has the bowler")]
    public async Task SyncAsync_ShouldQueueSsnJob_WhenNameRejected()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1);
        await InsertLegacyBowlerAsync(1, firstName: string.Empty);
        var queued = new List<Job>();

        // Act
        await CreateJob(jobs: LegacyJobClientMocks.Accepting(queued)).SyncAsync(1, ct);

        // Assert
        queued.ShouldHaveSingleItem().Type.ShouldBe(typeof(BowlerSsnSyncJob));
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

    [Fact(DisplayName = "SyncAsync should not queue the SSN job when the save throws")]
    public async Task SyncAsync_ShouldNotQueue_WhenSaveThrows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, name: NameFactory.Create(lastName: "Jones"));
        await InsertLegacyBowlerAsync(1, lastName: "Smith");
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        await using var failing = fixture.CreateDbContext(new ThrowingSaveInterceptor());
        var job = CreateJob(dbContext: failing, jobs: jobs);

        // Act
        var act = () => job.SyncAsync(1, ct);

        // Assert
        await act.ShouldThrowAsync<DbUpdateException>();
        jobs.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should not persist anything and should log a warning when the legacy id is not found")]
    public async Task SyncAsync_ShouldNotPersistAnythingAndShouldLogWarning_WhenLegacyIdIsNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var fakeLogger = new FakeLogger<UpdateBowlerSyncJob>();
        var job = CreateJob(fakeLogger);

        // Act
        await job.SyncAsync(999, ct);

        // Assert
        (await _dbContext.Set<Bowler>().AnyAsync(ct)).ShouldBeFalse();
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("999");
    }

    [Fact(DisplayName = "SyncAsync should update the existing bowler's mapped fields when the legacy id already has a website record")]
    public async Task SyncAsync_ShouldUpdateExistingBowlersMappedFields_WhenLegacyIdAlreadyHasWebsiteRecord()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(
            1,
            name: NameFactory.Create(firstName: "Original", lastName: "Bowler"),
            gender: Gender.Male,
            dateOfBirth: new DateOnly(1980, 1, 1));

        await InsertLegacyBowlerAsync(
            1,
            firstName: "David",
            middleInitial: "M",
            lastName: "Smith",
            suffix: "Jr",
            gender: 1,
            dateOfBirth: new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowlers = await _dbContext.Set<Bowler>().Where(b => b.LegacyId == 1).ToListAsync(ct);
        bowlers.ShouldHaveSingleItem();
        var bowler = bowlers[0];
        bowler.Name.FirstName.ShouldBe("David");
        bowler.Name.MiddleName.ShouldBe("M");
        bowler.Name.LastName.ShouldBe("Smith");
        bowler.Name.Suffix.ShouldBe(NameSuffix.Jr);
        bowler.Gender.ShouldBe(Gender.Female);
        bowler.DateOfBirth.ShouldBe(new DateOnly(1990, 1, 1));
    }

    [Fact(DisplayName = "SyncAsync should update the existing bowler's UsbcId from the legacy row")]
    public async Task SyncAsync_ShouldUpdateUsbcId_WhenLegacyRowHasOne()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, usbcId: "1111-11111");
        await InsertLegacyBowlerAsync(1, usbcId: " 4821-09317 ");
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.UsbcId.ShouldBe("4821-09317");
    }

    [Theory(DisplayName = "SyncAsync should keep the website UsbcId when the legacy value is blank")]
    [InlineData(null, TestDisplayName = "Null")]
    [InlineData("   ", TestDisplayName = "Whitespace")]
    public async Task SyncAsync_ShouldKeepUsbcId_WhenLegacyValueIsBlank(string? legacyUsbcId)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, usbcId: "1111-11111");
        await InsertLegacyBowlerAsync(1, usbcId: legacyUsbcId);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(ct);
        bowler.UsbcId.ShouldBe("1111-11111");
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

    private const string SavedText = "123 MAIN ST, HARTFORD, CT 06103";

    private Task<Bowler> ReloadAsync(int legacyId)
    {
        _dbContext.ChangeTracker.Clear();
        return _dbContext.Set<Bowler>().AsNoTracking().SingleAsync(b => b.LegacyId == legacyId, TestContext.Current.CancellationToken);
    }

    private static Address WebsiteAddress(bool coordinates = true)
        => AddressFactory.CreateUsAddress(
            street: "123 Main St", city: "Hartford", postalCode: "06103",
            coordinates: coordinates ? AddressFactory.ValidCoordinates : null);

    [Fact(DisplayName = "SyncAsync should keep the website nickname when the legacy first name has no quoted nickname")]
    public async Task SyncAsync_ShouldKeepNickname_WhenLegacyFirstNameHasNoQuotedNickname()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, name: NameFactory.Create(firstName: "William", lastName: "Smith", nickname: "Bill"));
        await InsertLegacyBowlerAsync(1, firstName: "William", lastName: "Smythe");
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await ReloadAsync(1);
        bowler.Name.LastName.ShouldBe("Smythe");
        bowler.Name.Nickname.ShouldBe("Bill");
    }

    [Fact(DisplayName = "SyncAsync should save the address, email and saved text from the legacy row")]
    public async Task SyncAsync_ShouldSaveAddressEmailAndText()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1);
        await InsertLegacyBowlerAsync(1, street: "123 Main St", city: "Hartford", state: "CT", zip: "06103", email: "test@domain.com");
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await ReloadAsync(1);
        bowler.Address!.Street.ShouldBe("123 Main St");
        bowler.EmailAddress!.Value.ShouldBe("test@domain.com");
        bowler.LegacyAddressText.ShouldBe(SavedText);
    }

    [Fact(DisplayName = "SyncAsync should keep the website address and email and send no alert when the legacy values are blank")]
    public async Task SyncAsync_ShouldKeepContactAndSendNoAlert_WhenLegacyValuesAreBlank()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, address: WebsiteAddress(), emailAddress: EmailAddressFactory.Create(), legacyAddressText: SavedText);
        await InsertLegacyBowlerAsync(1);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await ReloadAsync(1);
        bowler.Address.ShouldNotBeNull();
        bowler.EmailAddress.ShouldNotBeNull();
        bowler.LegacyAddressText.ShouldBe(SavedText);
    }

    [Fact(DisplayName = "SyncAsync should throw when the bowler changes before the save, and save cleanly on the rerun")]
    public async Task SyncAsync_ShouldThrowThenSave_WhenBowlerChangesBeforeSave()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seeded = await SeedExistingBowlerAsync(1);
        await InsertLegacyBowlerAsync(1, lastName: "Changed");
        var interceptor = ConflictInjectingInterceptor.ForBowler(fixture.ConnectionString, seeded.Id);
        await using var context = fixture.CreateDbContext(interceptor);
        var job = CreateJob(dbContext: context);

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => job.SyncAsync(1, ct));
        context.ChangeTracker.Clear();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        interceptor.Injected.ShouldBe(1);
        (await ReloadAsync(1)).Name.LastName.ShouldBe("Changed");
    }

    [Fact(DisplayName = "SyncAsync should not undo an address send that lands while it starts")]
    public async Task SyncAsync_ShouldKeepSentAddress_WhenSendLandsWhileSyncStarts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        const string sentText = "456 ELM ST, HARTFORD, CT 06103";
        var sent = AddressFactory.CreateUsAddress(
            street: "456 Elm St", city: "Hartford", postalCode: "06103", coordinates: AddressFactory.ValidCoordinates);
        await SeedExistingBowlerAsync(1, address: sent, legacyAddressText: SavedText);
        await InsertLegacyBowlerAsync(1, street: "123 Main St", city: "Hartford", state: "CT", zip: "06103");

        var send = new BeforeFirstReadInterceptor(async token =>
        {
            await using var write = _legacyConnection.CreateCommand();
            write.CommandText = "UPDATE Bowlers SET MailingAddress_Street = '456 Elm St' WHERE Id = 1";
            await write.ExecuteNonQueryAsync(token);

            await using var other = fixture.CreateDbContext();
            var current = await other.Bowlers.SingleAsync(bowler => bowler.LegacyId == 1, token);
            current.RecordSoftwareAddressWritten(sentText, replacedText: null, stillCurrent: true);
            await other.SaveChangesAsync(token);
        });
        await using var context = fixture.CreateDbContext(send);

        // Act: the strict notifier allows no alert.
        await CreateJob(dbContext: context).SyncAsync(1, ct);

        // Assert
        var bowler = await ReloadAsync(1);
        bowler.Address.ShouldBe(sent);
        bowler.LegacyAddressText.ShouldBe(sentText);
        bowler.SoftwarePreviousAddressText.ShouldBe(SavedText);
    }

    // Runs once, just before the context under test first reads from the website's database.
    [Fact(DisplayName = "SyncAsync should never name bowler_ssns in its SQL")]
    public async Task SyncAsync_ShouldNotNameSsnTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var existing = BowlerFactory.Create(legacyId: 1);
        _dbContext.Set<Bowler>().Add(existing);
        _dbContext.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(existing.Id));
        await _dbContext.SaveChangesAsync(ct);
        await InsertLegacyBowlerAsync(1, lastName: "Changed");
        var capture = new SqlCaptureInterceptor();
        await using var context = fixture.CreateDbContext(capture);

        // Act
        await CreateJob(dbContext: context).SyncAsync(1, ct);

        // Assert
        capture.Commands.ShouldNotBeEmpty();
        capture.AnyCommandNames("bowler_ssns").ShouldBeFalse();
    }

    private sealed class BeforeFirstReadInterceptor(Func<CancellationToken, Task> interfere) : DbCommandInterceptor
    {
        private bool _hasRun;

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (!_hasRun)
            {
                _hasRun = true;
                await interfere(cancellationToken);
            }

            return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    [Fact(DisplayName = "SyncAsync should replace a changed address, clear its coordinates and evict the bowlers cache tag")]
    public async Task SyncAsync_ShouldReplaceChangedAddressAndEvictCache()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, address: WebsiteAddress(), legacyAddressText: SavedText);
        await InsertLegacyBowlerAsync(1, street: "456 Elm St", city: "Hartford", state: "CT", zip: "06103");
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("update-contact-bowlers", _ => Task.FromResult("stale"), tags: ["neba:bowlers"], token: ct);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await ReloadAsync(1);
        bowler.Address!.Street.ShouldBe("456 Elm St");
        bowler.Address.Coordinates.ShouldBeNull();
        (await cache.GetOrSetAsync("update-contact-bowlers", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "SyncAsync should keep the address and coordinates when the legacy address is the same written differently")]
    public async Task SyncAsync_ShouldKeepAddressAndCoordinates_WhenAddressIsTheSameWrittenDifferently()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, address: WebsiteAddress(), legacyAddressText: SavedText);
        await InsertLegacyBowlerAsync(1, street: " 123  MAIN ST ", city: "hartford", state: "ct", zip: "06103");
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await ReloadAsync(1);
        bowler.Address!.Street.ShouldBe("123 Main St");
        bowler.Address.Coordinates.ShouldNotBeNull();
    }

    [Fact(DisplayName = "SyncAsync should keep the website address and alert with the legacy bowler id when a stand-in address changed")]
    public async Task SyncAsync_ShouldAlert_WhenStandInAddressChanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(7, address: WebsiteAddress(), legacyAddressText: "OLD TEXT");
        await InsertLegacyBowlerAsync(7, street: "10 Rue Main", city: "Granby", state: "CT", zip: "99999");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(7, ct);

        // Assert
        alerts.ShouldHaveSingleItem().Metadata!["StandInChanged"].ShouldBe("7");
        var bowler = await ReloadAsync(7);
        bowler.Address!.Street.ShouldBe("123 Main St");
        bowler.LegacyAddressText.ShouldBe("10 RUE MAIN, GRANBY, CT 99999");
    }

    [Fact(DisplayName = "SyncAsync should alert when a stand-in row has no website address")]
    public async Task SyncAsync_ShouldAlert_WhenStandInRowHasNoWebsiteAddress()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(7);
        await InsertLegacyBowlerAsync(7, street: "10 Rue Main", city: "Granby", state: "CT", zip: "99999");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(7, ct);

        // Assert
        alerts.ShouldHaveSingleItem().Metadata!["StandInWithoutAddress"].ShouldBe("7");
        (await ReloadAsync(7)).Address.ShouldBeNull();
    }

    [Fact(DisplayName = "SyncAsync should save the name, gender and birth date and alert when the address cannot be read")]
    public async Task SyncAsync_ShouldSaveRestAndAlert_WhenAddressCannotBeRead()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(7, address: WebsiteAddress(), legacyAddressText: SavedText);
        await InsertLegacyBowlerAsync(
            7, lastName: "Smythe", gender: 1, dateOfBirth: new DateTime(1990, 6, 15, 0, 0, 0, DateTimeKind.Unspecified),
            street: "1 A St", city: "B", state: "XX", zip: "06103");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(7, ct);

        // Assert
        alerts.ShouldHaveSingleItem().Metadata!["AddressUnreadable"].ShouldBe("7");
        var bowler = await ReloadAsync(7);
        bowler.Name.LastName.ShouldBe("Smythe");
        bowler.Gender.ShouldBe(Gender.Female);
        bowler.DateOfBirth.ShouldBe(new DateOnly(1990, 6, 15));
        bowler.Address!.Street.ShouldBe("123 Main St");
    }

    [Fact(DisplayName = "SyncAsync should save the rest and alert when the email is invalid")]
    public async Task SyncAsync_ShouldSaveRestAndAlert_WhenEmailIsInvalid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(7, emailAddress: EmailAddressFactory.Create("keep@domain.com"));
        await InsertLegacyBowlerAsync(7, lastName: "Smythe", email: "not an email");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(7, ct);

        // Assert
        alerts.ShouldHaveSingleItem().Metadata!["EmailInvalid"].ShouldBe("7");
        var bowler = await ReloadAsync(7);
        bowler.Name.LastName.ShouldBe("Smythe");
        bowler.EmailAddress!.Value.ShouldBe("keep@domain.com");
    }

    [Fact(DisplayName = "SyncAsync should send the alert before saving")]
    public async Task SyncAsync_ShouldSendAlertBeforeSaving()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(7, name: NameFactory.Create(firstName: "David", lastName: "Smith"));
        await InsertLegacyBowlerAsync(7, lastName: "Smythe", street: "1 A St", city: "B", state: "XX", zip: "06103");
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("discord down"));
        var job = CreateJob(notifier: notifier);

        // Act
        Task act() => job.SyncAsync(7, ct);

        // Assert
        await Should.ThrowAsync<InvalidOperationException>(act);
        (await ReloadAsync(7)).Name.LastName.ShouldBe("Smith");
    }

    [Fact(DisplayName = "SyncAsync should mark a bowler deceased: clear the email, keep only the region and drop the coordinates")]
    public async Task SyncAsync_ShouldMarkBowlerDeceased()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, address: WebsiteAddress(), emailAddress: EmailAddressFactory.Create(), legacyAddressText: SavedText);
        await InsertLegacyBowlerAsync(1, state: "CT", deceased: true);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await ReloadAsync(1);
        bowler.IsDeceased.ShouldBeTrue();
        bowler.EmailAddress.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBeNull();
        bowler.Address!.Region.ShouldBe("CT");
        bowler.Address.Street.ShouldBeEmpty();
        bowler.Address.Coordinates.ShouldBeNull();
    }

    [Fact(DisplayName = "SyncAsync should keep the birth date when a deceased row has none")]
    public async Task SyncAsync_ShouldKeepBirthDate_WhenDeceasedRowHasNone()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, dateOfBirth: new DateOnly(1950, 3, 4));
        await InsertLegacyBowlerAsync(1, dateOfBirth: null, state: "CT", deceased: true);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        (await ReloadAsync(1)).DateOfBirth.ShouldBe(new DateOnly(1950, 3, 4));
    }

    [Fact(DisplayName = "SyncAsync should keep a bowler deceased when the legacy row is not marked")]
    public async Task SyncAsync_ShouldKeepBowlerDeceased_WhenRowIsNotMarked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, isDeceased: true);
        await InsertLegacyBowlerAsync(1, deceased: false);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        (await ReloadAsync(1)).IsDeceased.ShouldBeTrue();
    }

    [Fact(DisplayName = "SyncAsync should give a deceased bowler with no website address a region-only address from the legacy state")]
    public async Task SyncAsync_ShouldGiveRegionOnlyAddress_WhenDeceasedBowlerHasNone()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, isDeceased: true);
        await InsertLegacyBowlerAsync(1, state: "MA", deceased: true);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await ReloadAsync(1);
        bowler.Address!.Region.ShouldBe("MA");
        bowler.Address.Street.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SyncAsync should name only legacy bowler ids and reasons in the alert and log")]
    public async Task SyncAsync_ShouldNameOnlyIdsAndReasons_InAlertAndLog()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(7);
        await InsertLegacyBowlerAsync(
            7, street: "123 Secret Lane", city: "Hiddenville", state: "XX", zip: "06103", email: "private person@x");
        var alerts = new List<DiscordAlert>();
        var logger = new FakeLogger<UpdateBowlerSyncJob>();
        var job = CreateJob(logger, CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(7, ct);

        // Assert
        var alert = alerts.ShouldHaveSingleItem();
        var text = alert.Title + " " + alert.Body + " " + string.Join(" ", alert.Metadata!.Values);
        text.ShouldNotContain("Secret", Case.Insensitive);
        text.ShouldNotContain("Hiddenville", Case.Insensitive);
        text.ShouldNotContain("06103");
        text.ShouldNotContain("private", Case.Insensitive);
        logger.Collector.GetSnapshot().ShouldContain(record =>
            record.Level == LogLevel.Warning
            && record.Message.Contains("Legacy bowler 7", StringComparison.Ordinal)
            && record.Message.Contains("AddressUnreadable", StringComparison.Ordinal));
        logger.Collector.GetSnapshot().ShouldAllBe(record =>
            !record.Message.Contains("Secret", StringComparison.OrdinalIgnoreCase)
            && !record.Message.Contains("Hiddenville", StringComparison.OrdinalIgnoreCase)
            && !record.Message.Contains("private", StringComparison.OrdinalIgnoreCase));
    }


    [Fact(DisplayName = "SyncAsync should apply the address, email and mark when it falls back to create")]
    public async Task SyncAsync_ShouldApplyContactAndMark_WhenFallingBackToCreate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, street: "123 Main St", city: "Hartford", state: "CT", zip: "06103", email: "test@domain.com");
        await InsertLegacyBowlerAsync(2, state: "MA", email: "gone@domain.com", deceased: true);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);
        await job.SyncAsync(2, ct);

        // Assert
        var living = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        living.Address!.Street.ShouldBe("123 Main St");
        living.EmailAddress!.Value.ShouldBe("test@domain.com");
        living.LegacyAddressText.ShouldBe("123 MAIN ST, HARTFORD, CT 06103");
        var deceased = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 2, ct);
        deceased.IsDeceased.ShouldBeTrue();
        deceased.EmailAddress.ShouldBeNull();
        deceased.Address!.Region.ShouldBe("MA");
    }

    [Fact(DisplayName = "SyncAsync should alert on a contact problem when it falls back to create")]
    public async Task SyncAsync_ShouldAlert_WhenContactProblemOnFallbackToCreate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(7, street: "123 Secret Lane", city: "Hiddenville", state: "XX", zip: "06103");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(7, ct);

        // Assert
        var alert = alerts.ShouldHaveSingleItem();
        alert.Metadata!["AddressUnreadable"].ShouldBe("7");
        string.Join(" ", alert.Title, alert.Body, string.Join(" ", alert.Metadata.Values)).ShouldNotContain("Secret", Case.Insensitive);
        (await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 7, ct)).Address.ShouldBeNull();
    }

    [Fact(DisplayName = "SyncAsync should send the alert before saving when it falls back to create")]
    public async Task SyncAsync_ShouldAlertBeforeSaving_WhenFallingBackToCreate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(7, street: "1 A St", city: "B", state: "XX", zip: "06103");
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

    [Fact(DisplayName = "SyncAsync should store the legacy UsbcId when it falls back to create")]
    public async Task SyncAsync_ShouldStoreUsbcId_WhenFallingBackToCreate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, usbcId: "4821-09317");
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.UsbcId.ShouldBe("4821-09317");
    }

    [Fact(DisplayName = "SyncAsync should extract a quoted nickname from the legacy first name when updating an existing bowler")]
    public async Task SyncAsync_ShouldExtractQuotedNickname_WhenUpdatingExistingBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1);
        await InsertLegacyBowlerAsync(1, firstName: "William \"Bill\"");
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Name.FirstName.ShouldBe("William");
        bowler.Name.Nickname.ShouldBe("Bill");
    }

    [Theory(DisplayName = "SyncAsync should map the legacy Gender column to the right Gender when updating an existing bowler")]
    [InlineData(0, "Male")]
    [InlineData(1, "Female")]
    [InlineData(-1, null)]
    [InlineData(2, null)]
    public async Task SyncAsync_ShouldMapGender_FromLegacyGenderColumn_WhenUpdatingExistingBowler(int legacyGender, string? expectedGenderName)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, gender: Gender.Male, dateOfBirth: new DateOnly(1980, 1, 1));
        await InsertLegacyBowlerAsync(1, gender: legacyGender);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Gender?.Name.ShouldBe(expectedGenderName);
    }

    [Fact(DisplayName = "SyncAsync should set DateOfBirth to null when the legacy row has no date of birth")]
    public async Task SyncAsync_ShouldSetDateOfBirthToNull_WhenLegacyRowHasNoDateOfBirth()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, dateOfBirth: new DateOnly(1980, 1, 1));
        await InsertLegacyBowlerAsync(1, dateOfBirth: null);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.DateOfBirth.ShouldBeNull();
    }

    [Theory(DisplayName = "SyncAsync should map a recognized legacy suffix regardless of trailing period or case when updating an existing bowler")]
    [InlineData("Jr", "Jr")]
    [InlineData("Jr.", "Jr")]
    [InlineData("JR.", "Jr")]
    [InlineData("II", "II")]
    public async Task SyncAsync_ShouldMapRecognizedSuffix_RegardlessOfTrailingPeriodOrCase_WhenUpdatingExistingBowler(string legacySuffix, string expectedSuffixName)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1);
        await InsertLegacyBowlerAsync(1, suffix: legacySuffix);
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Name.Suffix.ShouldNotBeNull();
        bowler.Name.Suffix.Name.ShouldBe(expectedSuffixName);
    }

    [Fact(DisplayName = "SyncAsync should leave the suffix null and log a warning when the legacy suffix is unrecognized during an update")]
    public async Task SyncAsync_ShouldLeaveSuffixNullAndLogWarning_WhenLegacySuffixIsUnrecognizedDuringUpdate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1);
        await InsertLegacyBowlerAsync(1, suffix: "Esq");
        var fakeLogger = new FakeLogger<UpdateBowlerSyncJob>();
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

    [Fact(DisplayName = "SyncAsync should not persist the update and should log an error when the mapped name is invalid")]
    public async Task SyncAsync_ShouldNotPersistUpdateAndShouldLogError_WhenMappedNameIsInvalid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, name: NameFactory.Create(firstName: "Original", lastName: "Bowler"));
        await InsertLegacyBowlerAsync(1, firstName: string.Empty);
        var fakeLogger = new FakeLogger<UpdateBowlerSyncJob>();
        var job = CreateJob(fakeLogger);

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.Name.FirstName.ShouldBe("Original");
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Error);
    }

    [Fact(DisplayName = "SyncAsync should create a bowler and log information when the legacy id has no existing website record")]
    public async Task SyncAsync_ShouldCreateBowlerAndLogInformation_WhenLegacyIdHasNoExistingWebsiteRecord()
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
        var fakeLogger = new FakeLogger<UpdateBowlerSyncJob>();
        var job = CreateJob(fakeLogger);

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
        var record = fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
    }

    [Fact(DisplayName = "SyncAsync should evict the bowlers cache tag after updating an existing bowler")]
    public async Task SyncAsync_ShouldEvictBowlersCacheTag_AfterUpdatingExistingBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1);
        await InsertLegacyBowlerAsync(1, firstName: "David");

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string cacheKey = "bowlers-cache-test";
        await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("stale-cached-value"), tags: ["neba:bowlers"], token: ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert - a stale cached value would be returned by GetOrSetAsync instead of invoking the factory.
        var valueAfterSync = await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        valueAfterSync.ShouldBe("fresh-value");
    }

    [Fact(DisplayName = "SyncAsync should write nothing but still evict when the row matches the website")]
    public async Task SyncAsync_ShouldWriteNothingButEvict_WhenRowMatches()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(
            1,
            name: NameFactory.Create(firstName: "David", lastName: "Smith"),
            gender: Gender.Male,
            dateOfBirth: new DateOnly(1990, 6, 15));
        await InsertLegacyBowlerAsync(1, dateOfBirth: new DateTime(1990, 6, 15, 0, 0, 0, DateTimeKind.Unspecified));

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string cacheKey = "bowlers-cache-test-unchanged";
        await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("cached"), tags: ["neba:bowlers"], token: ct);

        var saves = 0;
        _dbContext.SavingChanges += (_, _) => saves++;
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        saves.ShouldBe(0);
        (await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "SyncAsync should save the deceased mark alone and rethrow when the database rejects the row")]
    public async Task SyncAsync_ShouldSaveMarkAloneAndRethrow_WhenDatabaseRejectsRow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, emailAddress: EmailAddressFactory.Create());
        await SeedExistingBowlerAsync(2, usbcId: "4821-09317");
        await InsertLegacyBowlerAsync(1, usbcId: "4821-09317", deceased: true);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string cacheKey = "bowlers-cache-test-rejected";
        await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("stale"), tags: ["neba:bowlers"], token: ct);
        var job = CreateJob();

        // Act
        var act = () => job.SyncAsync(1, ct);

        // Assert
        await act.ShouldThrowAsync<DbUpdateException>();
        var bowler = await ReloadAsync(1);
        bowler.IsDeceased.ShouldBeTrue();
        bowler.EmailAddress.ShouldBeNull();
        bowler.UsbcId.ShouldBeNull();
        (await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "SyncAsync should still mark a bowler deceased when the legacy name is invalid")]
    public async Task SyncAsync_ShouldMarkBowlerDeceased_WhenNameIsInvalid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(
            1,
            name: NameFactory.Create(firstName: "Original", lastName: "Bowler"),
            emailAddress: EmailAddressFactory.Create());
        await InsertLegacyBowlerAsync(1, firstName: string.Empty, deceased: true);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string cacheKey = "bowlers-cache-test-mark";
        await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("stale"), tags: ["neba:bowlers"], token: ct);

        var fakeLogger = new FakeLogger<UpdateBowlerSyncJob>();
        var job = CreateJob(fakeLogger);

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        var bowler = await ReloadAsync(1);
        bowler.IsDeceased.ShouldBeTrue();
        bowler.EmailAddress.ShouldBeNull();
        bowler.Name.FirstName.ShouldBe("Original");
        fakeLogger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Error);
        (await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "SyncAsync should evict the bowlers cache tag when falling back to create")]
    public async Task SyncAsync_ShouldEvictBowlersCacheTag_WhenFallingBackToCreate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, firstName: "David");

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string cacheKey = "bowlers-cache-test-create";
        await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("stale-cached-value"), tags: ["neba:bowlers"], token: ct);

        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert - a stale cached value would be returned by GetOrSetAsync instead of invoking the factory.
        var valueAfterSync = await cache.GetOrSetAsync(cacheKey, _ => Task.FromResult("fresh-value"), token: ct);
        valueAfterSync.ShouldBe("fresh-value");
    }

    [Fact(DisplayName = "SyncAsync should not create a bowler and should log an error when falling back to create with an invalid mapped name")]
    public async Task SyncAsync_ShouldNotCreateBowlerAndShouldLogError_WhenFallingBackToCreateWithInvalidMappedName()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, firstName: string.Empty);
        var fakeLogger = new FakeLogger<UpdateBowlerSyncJob>();
        var job = CreateJob(fakeLogger);

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        (await _dbContext.Set<Bowler>().AnyAsync(ct)).ShouldBeFalse();
        var records = fakeLogger.Collector.GetSnapshot();
        records.Count.ShouldBe(2);
        records.ShouldContain(r => r.Level == LogLevel.Information);
        records.ShouldContain(r => r.Level == LogLevel.Error);
    }

    [Fact(DisplayName = "SyncAsync should keep an unsent verified address when the Software text is unchanged")]
    public async Task SyncAsync_ShouldKeepUnsentVerifiedAddress_WhenSoftwareTextIsUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var verified = AddressFactory.CreateUsAddress(street: "9 New St", coordinates: AddressFactory.ValidCoordinates);
        await SeedExistingBowlerAsync(1, address: verified, legacyAddressText: SavedText);
        await InsertLegacyBowlerAsync(1, street: "123 Main St", city: "Hartford", state: "CT", zip: "06103");
        var job = CreateJob();

        // Act
        await job.SyncAsync(1, ct);

        // Assert
        (await ReloadAsync(1)).Address.ShouldBe(verified);
    }
}