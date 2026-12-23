using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

using Hangfire;
using Hangfire.Common;
using Hangfire.States;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Legacy;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.Sync;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Legacy.Sync;

// Mirrors the file shape of the production source (Legacy/Sync/) so the whole test suite for the
// weekly sync is removed alongside it at sunset. There is no request, validator or route, so the
// endpoint, auth and validator layers of the usual backdoor test plan do not apply.

[UnitTest]
[Component("Legacy")]
public sealed class WeeklyLegacySyncScheduleTests
{
    [Fact(DisplayName = "WeeklyLegacySync should run Mondays at 8 AM")]
    public void Cron_ShouldBeMondayAtEightAm()
    {
        // Arrange / Act / Assert
        WeeklyLegacySync.Cron.ShouldBe("0 8 * * 1");
    }

    [Fact(DisplayName = "WeeklyLegacySync should look back 8 days")]
    public void LookbackDays_ShouldBeEight()
    {
        // Arrange / Act / Assert
        WeeklyLegacySync.LookbackDays.ShouldBe(8);
    }

    [Fact(DisplayName = "LegacyTimeZones.Eastern should be an Eastern zone that observes daylight saving")]
    public void Eastern_ShouldBeEasternZone()
    {
        // Arrange
        var winter = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        var summer = new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);

        // Act
        var winterOffset = LegacyTimeZones.Eastern.GetUtcOffset(winter);
        var summerOffset = LegacyTimeZones.Eastern.GetUtcOffset(summer);

        // Assert
        winterOffset.ShouldBe(TimeSpan.FromHours(-5));
        summerOffset.ShouldBe(TimeSpan.FromHours(-4));
    }
}

[UnitTest]
[Component("Legacy")]
public sealed class WeeklyLegacySyncJobTests
{
    [Fact(DisplayName = "RunAsync should enqueue one job per registered table, each with the same since value")]
    public async Task RunAsync_ShouldEnqueueOneJobPerTable_WithSameSince()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 10, 19, 12, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);
        var captured = new List<Job>();
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        jobs
            .Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, _) => captured.Add(job))
            .Returns("job-1");

        var job = new WeeklyLegacySyncJob(jobs.Object, clock, new FakeLogger<WeeklyLegacySyncJob>());

        // Act
        await job.RunAsync();

        // Assert
        captured.Count.ShouldBe(WeeklyLegacySync.Tables.Count);
        var bowlerJob = captured.Single(c => c.Type == typeof(BowlerWeeklySyncJob));
        bowlerJob.Method.Name.ShouldBe(nameof(BowlerWeeklySyncJob.SyncAsync));
        bowlerJob.Args[0].ShouldBe(now.UtcDateTime.AddDays(-8));
    }

    [Fact(DisplayName = "RunAsync should schedule the SSN step 30 minutes later with the same since value")]
    public async Task RunAsync_ShouldScheduleSsnStep()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 10, 19, 12, 0, 0, TimeSpan.Zero);
        var captured = new List<(Job Job, IState State)>();
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        jobs
            .Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((queued, state) => captured.Add((queued, state)))
            .Returns("job-1");
        var job = new WeeklyLegacySyncJob(jobs.Object, new FakeTimeProvider(now), new FakeLogger<WeeklyLegacySyncJob>());

        // Act
        await job.RunAsync();

        // Assert
        var ssnStep = captured.Single(c => c.Job.Type == typeof(BowlerSsnWeeklySyncJob));
        ssnStep.Job.Method.Name.ShouldBe(nameof(BowlerSsnWeeklySyncJob.SyncAsync));
        ssnStep.Job.Args[0].ShouldBe(now.UtcDateTime.AddDays(-8));
        var delay = ssnStep.State.ShouldBeOfType<ScheduledState>().EnqueueAt - DateTime.UtcNow;
        delay.ShouldBeGreaterThan(TimeSpan.FromMinutes(29));
        delay.ShouldBeLessThanOrEqualTo(BowlerSsnWeeklySyncJob.StartDelay);
        BowlerSsnWeeklySyncJob.StartDelay.ShouldBe(TimeSpan.FromMinutes(30));
    }

    [Fact(DisplayName = "RunAsync should schedule the registration step 45 minutes later with the same since value")]
    public async Task RunAsync_ShouldScheduleRegistrationStep()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 10, 19, 12, 0, 0, TimeSpan.Zero);
        var captured = new List<(Job Job, IState State)>();
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        jobs
            .Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((queued, state) => captured.Add((queued, state)))
            .Returns("job-1");
        var job = new WeeklyLegacySyncJob(jobs.Object, new FakeTimeProvider(now), new FakeLogger<WeeklyLegacySyncJob>());

        // Act
        await job.RunAsync();

        // Assert
        var step = captured.Single(c => c.Job.Type == typeof(RegistrationWeeklySyncJob));
        step.Job.Method.Name.ShouldBe(nameof(RegistrationWeeklySyncJob.SyncAsync));
        step.Job.Args[0].ShouldBe(now.UtcDateTime.AddDays(-8));
        var delay = step.State.ShouldBeOfType<ScheduledState>().EnqueueAt - DateTime.UtcNow;
        delay.ShouldBeGreaterThan(TimeSpan.FromMinutes(44));
        delay.ShouldBeLessThanOrEqualTo(RegistrationWeeklySyncJob.StartDelay);
        RegistrationWeeklySyncJob.StartDelay.ShouldBe(TimeSpan.FromMinutes(45));
    }

    [Fact(DisplayName = "RunAsync should log the failure and not throw when a table cannot be enqueued")]
    public async Task RunAsync_ShouldLogAndNotThrow_WhenEnqueueFails()
    {
        // Arrange
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        jobs
            .Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Throws(new InvalidOperationException("storage unavailable"));
        var logger = new FakeLogger<WeeklyLegacySyncJob>();
        var job = new WeeklyLegacySyncJob(jobs.Object, new FakeTimeProvider(), logger);

        // Act
        await job.RunAsync();

        // Assert
        logger.Collector.GetSnapshot().ShouldContain(record =>
            record.Level == LogLevel.Error && record.Exception is InvalidOperationException);
    }

    [Fact(DisplayName = "RunAsync should log how many tables it is syncing")]
    public async Task RunAsync_ShouldLogTableCount()
    {
        // Arrange
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        jobs
            .Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Returns("job-1");
        var logger = new FakeLogger<WeeklyLegacySyncJob>();
        var job = new WeeklyLegacySyncJob(jobs.Object, new FakeTimeProvider(), logger);

        // Act
        await job.RunAsync();

        // Assert
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
    }
}

[IntegrationTest]
[Component("Legacy")]
public sealed class BowlerWeeklySyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private static readonly DateTime Since = new(2026, 10, 11, 8, 0, 0, DateTimeKind.Unspecified);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    // Ownership stays with LegacySqlServerFixture, which disposes it with the class.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it with the class.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;
    private ServiceProvider _serviceProvider = null!;

    private SqlConnection _legacyConnection => _legacyDatabase.Connection;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var services = new ServiceCollection();
        services.AddFusionCache().WithDefaultEntryOptions(options => options.Duration = TimeSpan.FromHours(1));
        _serviceProvider = services.BuildServiceProvider();

        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(BowlerWeeklySyncJobTests), CreateSchemaAsync);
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
                Deceased bit NOT NULL DEFAULT 0,
                Audit_UpdatedTimestamp datetime NOT NULL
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
        DateTime updated,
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
                MailingAddress_Street, MailingAddress_City, MailingAddress_State, MailingAddress_Zip, Email, Deceased,
                Audit_UpdatedTimestamp)
            VALUES (@Id, @FirstName, @MiddleInitial, @LastName, @Suffix, @Gender, @DateOfBirth, @UsbcId,
                @Street, @City, @State, @Zip, @Email, @Deceased,
                @Updated)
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
        insert.Parameters.AddWithValue("@Updated", updated);
        await insert.ExecuteNonQueryAsync();
    }

    private async Task SeedExistingBowlerAsync(
        int legacyId,
        BowlerId? id = null,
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
            id: id, name: name, legacyId: legacyId, gender: gender, dateOfBirth: dateOfBirth, usbcId: usbcId,
            address: address, emailAddress: emailAddress, legacyAddressText: legacyAddressText, isDeceased: isDeceased);
        await _dbContext.Set<Bowler>().AddAsync(bowler, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _dbContext.ChangeTracker.Clear();
    }

    private BowlerWeeklySyncJob CreateJob(
        FakeLogger<BowlerWeeklySyncJob>? logger = null,
        Mock<IManualInterventionNotifier>? notifier = null,
        AppDbContext? dbContext = null) =>
        new(
            dbContext ?? _dbContext,
            _legacyConnection,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            (notifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            logger ?? new FakeLogger<BowlerWeeklySyncJob>(),
            TinTestServices.Profiles(dbContext ?? _dbContext),
            TinTestServices.Alerts(dbContext ?? _dbContext),
            TimeProvider.System);

    [Fact(DisplayName = "SyncAsync should never name bowler_ssns in its SQL")]
    public async Task SyncAsync_ShouldNotNameSsnTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var existing = BowlerFactory.Create(legacyId: 1);
        _dbContext.Set<Bowler>().Add(existing);
        _dbContext.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(existing.Id));
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();
        await InsertLegacyBowlerAsync(1, Since, lastName: "Changed");
        await InsertLegacyBowlerAsync(2, Since);
        var capture = new SqlCaptureInterceptor();
        await using var context = fixture.CreateDbContext(capture);

        // Act
        await CreateJob(dbContext: context).SyncAsync(Since, ct);

        // Assert
        capture.Commands.ShouldNotBeEmpty();
        capture.AnyCommandNames("bowler_ssns").ShouldBeFalse();
    }

    [Fact(DisplayName = "SyncAsync should only read bowlers updated at or after the since value")]
    public async Task SyncAsync_ShouldOnlyReadBowlersUpdatedAtOrAfterSince()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, Since.AddSeconds(-1));
        await InsertLegacyBowlerAsync(2, Since);
        await InsertLegacyBowlerAsync(3, Since.AddDays(1));
        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var legacyIds = await _dbContext.Set<Bowler>().Select(b => b.LegacyId).ToListAsync(ct);
        legacyIds.Order().ShouldBe([2, 3]);
    }

    [Fact(DisplayName = "SyncAsync should create a bowler when the legacy id has no website record")]
    public async Task SyncAsync_ShouldCreateBowler_WhenLegacyIdHasNoWebsiteRecord()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(
            1,
            Since.AddDays(1),
            firstName: "William \"Bill\"",
            middleInitial: "M",
            lastName: "Smith",
            suffix: "Jr",
            gender: 1,
            dateOfBirth: new DateTime(1990, 6, 15, 0, 0, 0, DateTimeKind.Unspecified));
        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(ct);
        bowler.LegacyId.ShouldBe(1);
        bowler.Name.FirstName.ShouldBe("William");
        bowler.Name.Nickname.ShouldBe("Bill");
        bowler.Name.LastName.ShouldBe("Smith");
        bowler.Name.MiddleName.ShouldBe("M");
        bowler.Name.Suffix.ShouldBe(NameSuffix.Jr);
        bowler.Gender.ShouldBe(Gender.Female);
        bowler.DateOfBirth.ShouldBe(new DateOnly(1990, 6, 15));
    }

    [Fact(DisplayName = "SyncAsync should update an existing bowler whose fields differ from the Software")]
    public async Task SyncAsync_ShouldUpdateExistingBowler_WhenFieldsDiffer()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(
            1,
            name: NameFactory.Create(firstName: "Original", lastName: "Bowler"),
            gender: Gender.Male,
            dateOfBirth: new DateOnly(1980, 1, 1));
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), firstName: "David", lastName: "Smith", gender: 1);
        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(ct);
        bowler.Name.FirstName.ShouldBe("David");
        bowler.Name.LastName.ShouldBe("Smith");
        bowler.Gender.ShouldBe(Gender.Female);
        bowler.DateOfBirth.ShouldBeNull();
    }

    [Fact(DisplayName = "SyncAsync should create a bowler with the legacy UsbcId")]
    public async Task SyncAsync_ShouldStoreUsbcId_WhenCreatingBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), usbcId: "4821-09317");
        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(ct);
        bowler.UsbcId.ShouldBe("4821-09317");
    }

    [Fact(DisplayName = "SyncAsync should update an existing bowler whose only difference is the UsbcId")]
    public async Task SyncAsync_ShouldUpdateBowler_WhenOnlyUsbcIdDiffers()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var name = NameFactory.Create(firstName: "David", lastName: "Smith");
        await SeedExistingBowlerAsync(1, name: name, gender: Gender.Male, dateOfBirth: new DateOnly(1980, 1, 1), usbcId: "1111-11111");
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), firstName: "David", lastName: "Smith", gender: 0, dateOfBirth: new DateTime(1980, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), usbcId: "4821-09317");
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(ct);
        bowler.UsbcId.ShouldBe("4821-09317");
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 updated");
    }

    [Fact(DisplayName = "SyncAsync should treat an existing bowler with the same UsbcId as already current")]
    public async Task SyncAsync_ShouldTreatBowlerAsUnchanged_WhenUsbcIdMatches()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var name = NameFactory.Create(firstName: "David", lastName: "Smith");
        await SeedExistingBowlerAsync(1, name: name, gender: Gender.Male, dateOfBirth: new DateOnly(1980, 1, 1), usbcId: "4821-09317");
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), firstName: "David", lastName: "Smith", gender: 0, dateOfBirth: new DateTime(1980, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), usbcId: "4821-09317");
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 already current");
    }

    [Fact(DisplayName = "SyncAsync should keep the website UsbcId and report no change when the legacy value is blank")]
    public async Task SyncAsync_ShouldKeepUsbcId_WhenLegacyValueIsBlank()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var name = NameFactory.Create(firstName: "David", lastName: "Smith");
        await SeedExistingBowlerAsync(1, name: name, gender: Gender.Male, dateOfBirth: new DateOnly(1980, 1, 1), usbcId: "4821-09317");
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), firstName: "David", lastName: "Smith", gender: 0, dateOfBirth: new DateTime(1980, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), usbcId: null);
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(ct);
        bowler.UsbcId.ShouldBe("4821-09317");
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 already current");
    }

    [Fact(DisplayName = "SyncAsync should be idempotent: a second run changes nothing but still evicts")]
    public async Task SyncAsync_ShouldBeIdempotent_WhenRunTwice()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), firstName: "David", lastName: "Smith", gender: 0);
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);
        await job.SyncAsync(Since, ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("weekly-sync-test", _ => Task.FromResult("cached"), tags: ["neba:bowlers"], token: ct);
        logger.Collector.Clear();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        (await _dbContext.Set<Bowler>().CountAsync(ct)).ShouldBe(1);
        var stillCached = await cache.GetOrSetAsync("weekly-sync-test", _ => Task.FromResult("fresh"), token: ct);
        stillCached.ShouldBe("fresh");
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 already current");
    }

    [Fact(DisplayName = "SyncAsync should evict only the bowlers cache tag when it creates or updates a bowler")]
    public async Task SyncAsync_ShouldEvictBowlersTagOnly_WhenBowlerChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, Since.AddDays(1));
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("weekly-sync-bowlers", _ => Task.FromResult("stale"), tags: ["neba", "neba:bowlers"], token: ct);
        await cache.GetOrSetAsync("weekly-sync-other", _ => Task.FromResult("kept"), tags: ["neba", "neba:documents"], token: ct);
        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowlers = await cache.GetOrSetAsync("weekly-sync-bowlers", _ => Task.FromResult("fresh"), token: ct);
        var other = await cache.GetOrSetAsync("weekly-sync-other", _ => Task.FromResult("fresh"), token: ct);
        bowlers.ShouldBe("fresh");
        other.ShouldBe("kept");
    }

    [Fact(DisplayName = "SyncAsync should keep the website nickname when the legacy first name has no quoted nickname")]
    public async Task SyncAsync_ShouldKeepNickname_WhenLegacyNameHasNoQuotes()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(
            1,
            name: NameFactory.Create(firstName: "William", lastName: "Smith", nickname: "Bill"));
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), firstName: "William", lastName: "Smythe");
        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(ct);
        bowler.Name.LastName.ShouldBe("Smythe");
        bowler.Name.Nickname.ShouldBe("Bill");
    }

    [Fact(DisplayName = "SyncAsync should replace the website nickname when the legacy first name has a quoted nickname")]
    public async Task SyncAsync_ShouldReplaceNickname_WhenLegacyNameHasQuotedNickname()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(
            1,
            name: NameFactory.Create(firstName: "William", lastName: "Smith", nickname: "Bill"));
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), firstName: "William \"Will\"", lastName: "Smith");
        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().SingleAsync(ct);
        bowler.Name.Nickname.ShouldBe("Will");
    }

    [Fact(DisplayName = "SyncAsync should save the other bowlers and alert when the database rejects one row")]
    public async Task SyncAsync_ShouldSaveRestAndAlert_WhenDatabaseRejectsOneRow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        // Passes domain validation but exceeds the bowlers.last_name column length.
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), lastName: new string('x', 100));
        await InsertMatchingLegacyBowlerAsync(2, Since.AddDays(1), email: "not an email");

        DiscordAlert? alert = null;
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((a, _) => alert = a)
            .Returns(Task.CompletedTask);
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger, notifier);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        (await _dbContext.Set<Bowler>().SingleAsync(ct)).LegacyId.ShouldBe(2);
        logger.Collector.GetSnapshot().ShouldContain(record => record.Level == LogLevel.Error && record.Exception != null);
        alert.ShouldNotBeNull();
        alert.Metadata.ShouldNotBeNull();
        alert.Metadata["LegacyBowlerIds"].ShouldBe(DiscordFieldFormatter.JoinLines(["1"]));
        alert.Metadata["EmailInvalid"].ShouldBe("2");
    }

    [Fact(DisplayName = "SyncAsync should save the deceased mark alone when the database rejects the row")]
    public async Task SyncAsync_ShouldSaveMarkAlone_WhenDatabaseRejectsDeceasedRow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedExistingBowlerAsync(1, emailAddress: EmailAddressFactory.Create());
        await SeedExistingBowlerAsync(2, usbcId: "4821-09317");
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), usbcId: "4821-09317", deceased: true);
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.Is<DiscordAlert>(alert => alert.Title == "Bowlers failed in weekly sync"), ct))
            .Returns(Task.CompletedTask);
        var job = CreateJob(notifier: notifier);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await _dbContext.Set<Bowler>().AsNoTracking().SingleAsync(b => b.LegacyId == 1, ct);
        bowler.IsDeceased.ShouldBeTrue();
        bowler.EmailAddress.ShouldBeNull();
        bowler.UsbcId.ShouldBeNull();
        notifier.VerifyAll();
    }

    [Fact(DisplayName = "SyncAsync should skip a bad row, save the rest, and send one alert")]
    public async Task SyncAsync_ShouldSkipBadRowSaveRestAndAlert_WhenOneRowFailsMapping()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), lastName: " ");
        await InsertLegacyBowlerAsync(2, Since.AddDays(1), lastName: "Jones");

        DiscordAlert? alert = null;
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((a, _) => alert = a)
            .Returns(Task.CompletedTask);
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger, notifier);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        (await _dbContext.Set<Bowler>().SingleAsync(ct)).LegacyId.ShouldBe(2);
        logger.Collector.GetSnapshot().ShouldContain(record => record.Level == LogLevel.Error);
        alert.ShouldNotBeNull();
        alert.Metadata.ShouldNotBeNull();
        alert.Metadata["LegacyBowlerIds"].ShouldContain("1");
    }

    private static readonly DateTime Dob = new(1990, 6, 15, 0, 0, 0, DateTimeKind.Unspecified);
    private static readonly DateTime OldTimestamp = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

    // A website bowler whose name, gender and birth date match the legacy row InsertMatchingLegacyBowlerAsync writes,
    // so only contact details can differ.
    private Task SeedMatchingBowlerAsync(
        int legacyId, Address? address = null, EmailAddress? emailAddress = null, string? legacyAddressText = null, bool isDeceased = false)
        => SeedExistingBowlerAsync(
            legacyId,
            name: NameFactory.Create(firstName: "David", lastName: "Smith"),
            gender: Gender.Male,
            dateOfBirth: new DateOnly(1990, 6, 15),
            address: address,
            emailAddress: emailAddress,
            legacyAddressText: legacyAddressText,
            isDeceased: isDeceased);

    private Task InsertMatchingLegacyBowlerAsync(
        int id,
        DateTime updated,
        string street = "",
        string city = "",
        string state = "",
        string zip = "",
        string email = "",
        bool deceased = false)
        => InsertLegacyBowlerAsync(
            id, updated, dateOfBirth: Dob, street: street, city: city, state: state, zip: zip, email: email, deceased: deceased);

    private static Mock<IManualInterventionNotifier> CapturingNotifier(List<DiscordAlert> alerts)
    {
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => alerts.Add(alert))
            .Returns(Task.CompletedTask);

        return notifier;
    }

    private Task<Bowler> ReloadSingleAsync()
    {
        _dbContext.ChangeTracker.Clear();
        return _dbContext.Set<Bowler>().AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "SyncAsync should reload and save a bowler changed on the website during the run, with no failure alert")]
    [InlineData(1, TestDisplayName = "One clash, on the chunk save")]
    [InlineData(2, TestDisplayName = "A second clash, on the row save")]
    public async Task SyncAsync_ShouldReloadAndSave_WhenRowChangesDuringRun(int clashes)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = BowlerId.New();
        await SeedExistingBowlerAsync(1, id: bowlerId);
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), lastName: "Changed");
        var interceptor = ConflictInjectingInterceptor.ForBowler(fixture.ConnectionString, bowlerId, clashes);
        await using var context = fixture.CreateDbContext(interceptor);
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger, dbContext: context);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        interceptor.Injected.ShouldBe(clashes);
        (await ReloadSingleAsync()).Name.LastName.ShouldBe("Changed");
        logger.Collector.GetSnapshot().ShouldContain(record => record.Message.Contains("1 updated", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "SyncAsync should report a bowler that keeps changing during the run as failed")]
    public async Task SyncAsync_ShouldReportFailure_WhenRowKeepsChanging()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = BowlerId.New();
        await SeedExistingBowlerAsync(1, id: bowlerId);
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), lastName: "Changed");
        var interceptor = ConflictInjectingInterceptor.ForBowler(fixture.ConnectionString, bowlerId, times: 3);
        await using var context = fixture.CreateDbContext(interceptor);
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(logger, CapturingNotifier(alerts), context);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        interceptor.Injected.ShouldBe(3);
        alerts.ShouldHaveSingleItem().Metadata!["LegacyBowlerIds"].ShouldContain("1");
        var records = logger.Collector.GetSnapshot();
        records.ShouldContain(record => record.Level == LogLevel.Warning && record.Message.Contains("reloading and applying it again", StringComparison.Ordinal));
        records.ShouldContain(record => record.Level == LogLevel.Error && record.Message.Contains("could not save legacy bowler 1", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "SyncAsync should read a deceased row updated before the since value and mark the bowler")]
    public async Task SyncAsync_ShouldMarkBowler_WhenDeceasedRowIsOutsideWindow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedMatchingBowlerAsync(1, address: AddressFactory.CreateUsAddress(), emailAddress: EmailAddressFactory.Create());
        await InsertMatchingLegacyBowlerAsync(1, OldTimestamp, state: "CT", deceased: true);
        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await ReloadSingleAsync();
        bowler.IsDeceased.ShouldBeTrue();
        bowler.EmailAddress.ShouldBeNull();
        bowler.Address!.Street.ShouldBeEmpty();
        bowler.Address.Region.ShouldBe("CT");
    }

    [Fact(DisplayName = "SyncAsync should create a deceased bowler from a deceased row outside the window")]
    public async Task SyncAsync_ShouldCreateDeceasedBowler_WhenDeceasedRowIsOutsideWindow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertMatchingLegacyBowlerAsync(1, OldTimestamp, state: "MA", deceased: true);
        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await ReloadSingleAsync();
        bowler.IsDeceased.ShouldBeTrue();
        bowler.Address!.Region.ShouldBe("MA");
    }

    [Fact(DisplayName = "SyncAsync should report a re-read deceased row as already current, write nothing and still evict")]
    public async Task SyncAsync_ShouldReportDeceasedRowCurrent_WhenReRead()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertMatchingLegacyBowlerAsync(1, OldTimestamp, state: "CT", deceased: true);
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);
        await job.SyncAsync(Since, ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("weekly-sync-test", _ => Task.FromResult("cached"), tags: ["neba:bowlers"], token: ct);
        logger.Collector.Clear();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 already current");
        (await cache.GetOrSetAsync("weekly-sync-test", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "SyncAsync should apply only the mark to a deceased row not updated since the since value")]
    public async Task SyncAsync_ShouldApplyMarkOnly_WhenDeceasedRowIsOutsideWindow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var websiteName = NameFactory.Create(firstName: "Robert", lastName: "Original", middleName: "James");
        await SeedExistingBowlerAsync(1, name: websiteName, gender: Gender.Male, emailAddress: EmailAddressFactory.Create());
        await InsertLegacyBowlerAsync(
            1, OldTimestamp, firstName: "Bob", lastName: "Different", gender: 1, usbcId: "4821-09317", deceased: true);
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await ReloadSingleAsync();
        bowler.IsDeceased.ShouldBeTrue();
        bowler.EmailAddress.ShouldBeNull();
        bowler.Name.ShouldBe(websiteName);
        bowler.Gender.ShouldBe(Gender.Male);
        bowler.UsbcId.ShouldBeNull();
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 updated");
    }

    [Fact(DisplayName = "SyncAsync should still mark a bowler deceased, evict and alert when the legacy name is invalid")]
    public async Task SyncAsync_ShouldMarkBowlerDeceased_WhenNameIsInvalid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedMatchingBowlerAsync(1, emailAddress: EmailAddressFactory.Create());
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), firstName: string.Empty, deceased: true);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("weekly-sync-mark", _ => Task.FromResult("stale"), tags: ["neba:bowlers"], token: ct);

        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.Is<DiscordAlert>(alert => alert.Title == "Bowlers failed in weekly sync"), ct))
            .Returns(Task.CompletedTask);
        var job = CreateJob(notifier: notifier);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await ReloadSingleAsync();
        bowler.IsDeceased.ShouldBeTrue();
        bowler.EmailAddress.ShouldBeNull();
        (await cache.GetOrSetAsync("weekly-sync-mark", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
        notifier.VerifyAll();
    }

    [Fact(DisplayName = "SyncAsync should keep a deceased bowler's birth date and report it current when the row has none")]
    public async Task SyncAsync_ShouldKeepBirthDateAndReportCurrent_WhenDeceasedRowHasNoBirthDate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedMatchingBowlerAsync(1, address: AddressFactory.CreateUsAddress(), isDeceased: true);
        await InsertLegacyBowlerAsync(1, OldTimestamp, dateOfBirth: null, state: "CT", deceased: true);
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        (await ReloadSingleAsync()).DateOfBirth.ShouldBe(new DateOnly(1990, 6, 15));
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 already current");
    }

    [Fact(DisplayName = "SyncAsync should keep a bowler deceased when the row in the window is not marked")]
    public async Task SyncAsync_ShouldKeepBowlerDeceased_WhenRowIsNotMarked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedMatchingBowlerAsync(1, isDeceased: true);
        await InsertMatchingLegacyBowlerAsync(1, Since.AddDays(1), deceased: false);
        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        (await ReloadSingleAsync()).IsDeceased.ShouldBeTrue();
    }

    [Fact(DisplayName = "SyncAsync should count a changed address as updated and clear its coordinates")]
    public async Task SyncAsync_ShouldCountChangedAddressAsUpdated()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedMatchingBowlerAsync(
            1,
            address: AddressFactory.CreateUsAddress(street: "123 Main St", city: "Hartford", postalCode: "06103", coordinates: AddressFactory.ValidCoordinates),
            legacyAddressText: "123 MAIN ST, HARTFORD, CT 06103");
        await InsertMatchingLegacyBowlerAsync(1, Since.AddDays(1), street: "456 Elm St", city: "Hartford", state: "CT", zip: "06103");
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await ReloadSingleAsync();
        bowler.Address!.Street.ShouldBe("456 Elm St");
        bowler.Address.Coordinates.ShouldBeNull();
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 updated");
    }

    [Fact(DisplayName = "SyncAsync should report the same address written differently as already current")]
    public async Task SyncAsync_ShouldReportSameAddressWrittenDifferentlyAsCurrent()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedMatchingBowlerAsync(
            1,
            address: AddressFactory.CreateUsAddress(street: "123 Main St", city: "Hartford", postalCode: "06103", coordinates: AddressFactory.ValidCoordinates),
            legacyAddressText: "123 MAIN ST, HARTFORD, CT 06103");
        await InsertMatchingLegacyBowlerAsync(1, Since.AddDays(1), street: " 123  main st ", city: "HARTFORD", state: "ct", zip: "06103");
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        (await ReloadSingleAsync()).Address!.Coordinates.ShouldNotBeNull();
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 already current");
    }

    [Fact(DisplayName = "SyncAsync should update once when only the saved text is new, then report already current")]
    public async Task SyncAsync_ShouldUpdateOnce_WhenOnlySavedTextIsNew()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedMatchingBowlerAsync(
            1, address: AddressFactory.CreateUsAddress(street: "123 Main St", city: "Hartford", postalCode: "06103"));
        await InsertMatchingLegacyBowlerAsync(1, Since.AddDays(1), street: "123 Main St", city: "Hartford", state: "CT", zip: "06103");
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);

        // Act
        await job.SyncAsync(Since, ct);
        var first = logger.Collector.GetSnapshot().Single().Message;
        logger.Collector.Clear();
        await job.SyncAsync(Since, ct);

        // Assert
        first.ShouldContain("1 updated");
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 already current");
        (await ReloadSingleAsync()).LegacyAddressText.ShouldBe("123 MAIN ST, HARTFORD, CT 06103");
    }

    [Fact(DisplayName = "SyncAsync should keep the website address and email and report already current when the legacy values are blank")]
    public async Task SyncAsync_ShouldKeepContactAndReportCurrent_WhenLegacyValuesAreBlank()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedMatchingBowlerAsync(
            1, address: AddressFactory.CreateUsAddress(), emailAddress: EmailAddressFactory.Create(), legacyAddressText: "KEPT");
        await InsertMatchingLegacyBowlerAsync(1, Since.AddDays(1));
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var bowler = await ReloadSingleAsync();
        bowler.Address.ShouldNotBeNull();
        bowler.EmailAddress.ShouldNotBeNull();
        bowler.LegacyAddressText.ShouldBe("KEPT");
        logger.Collector.GetSnapshot().Single().Message.ShouldContain("1 already current");
    }

    [Fact(DisplayName = "SyncAsync should send one alert that groups contact problems by reason, with legacy bowler ids")]
    public async Task SyncAsync_ShouldSendOneAlertGroupedByReason()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertMatchingLegacyBowlerAsync(1, Since.AddDays(1), street: "1 A St", city: "B", state: "XX", zip: "06103");
        await InsertMatchingLegacyBowlerAsync(2, Since.AddDays(1), street: "1 A St", city: "B", state: "XX", zip: "06103");
        await InsertMatchingLegacyBowlerAsync(3, Since.AddDays(1), email: "not an email");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var alert = alerts.ShouldHaveSingleItem();
        alert.Title.ShouldBe(LegacyContactAlerts.Title);
        alert.Metadata!["AddressUnreadable"].ShouldBe(DiscordFieldFormatter.JoinLines(["1", "2"]));
        alert.Metadata["EmailInvalid"].ShouldBe("3");
    }

    [Fact(DisplayName = "SyncAsync should send one alert holding both failed rows and contact problems")]
    public async Task SyncAsync_ShouldSendOneAlert_WithFailedRowsAndContactProblems()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), lastName: " ");
        await InsertMatchingLegacyBowlerAsync(2, Since.AddDays(1), email: "not an email");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var alert = alerts.ShouldHaveSingleItem();
        alert.Title.ShouldBe("Bowlers failed in weekly sync");
        alert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        alert.Body.ShouldContain("could not be synced to the website");
        alert.Body.ShouldContain(LegacyContactAlerts.Body);
        alert.Metadata!["FailedBowlerCount"].ShouldBe("1");
        alert.Metadata["LegacyBowlerIds"].ShouldContain("1");
        alert.Metadata["EmailInvalid"].ShouldBe("2");
    }

    [Fact(DisplayName = "SyncAsync should drop a failed row's contact problems from the alert")]
    public async Task SyncAsync_ShouldDropFailedRowsContactProblems()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertLegacyBowlerAsync(1, Since.AddDays(1), lastName: " ", email: "not an email");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var alert = alerts.ShouldHaveSingleItem();
        alert.Metadata!.ShouldContainKey("FailedBowlerCount");
        alert.Metadata!.ShouldNotContainKey("EmailInvalid");
    }

    [Fact(DisplayName = "SyncAsync should name only legacy bowler ids and reasons in the alert")]
    public async Task SyncAsync_ShouldNameOnlyIdsAndReasonsInAlert()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertMatchingLegacyBowlerAsync(
            1, Since.AddDays(1), street: "123 Secret Lane", city: "Hiddenville", state: "XX", zip: "06103", email: "private person@x");
        var alerts = new List<DiscordAlert>();
        var logger = new FakeLogger<BowlerWeeklySyncJob>();
        var job = CreateJob(logger, CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        var alert = alerts.ShouldHaveSingleItem();
        var text = alert.Title + " " + alert.Body + " " + string.Join(" ", alert.Metadata!.Values);
        text.ShouldNotContain("Secret", Case.Insensitive);
        text.ShouldNotContain("Hiddenville", Case.Insensitive);
        text.ShouldNotContain("06103");
        text.ShouldNotContain("private", Case.Insensitive);
        logger.Collector.GetSnapshot().ShouldAllBe(record => !record.Message.Contains("Secret", StringComparison.OrdinalIgnoreCase));
    }

    [Fact(DisplayName = "SyncAsync should save every bowler when more than one batch of changes comes back")]
    public async Task SyncAsync_ShouldSaveEveryBowler_WhenMoreThanOneBatch()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        for (var id = 1; id <= 120; id++)
        {
            await InsertLegacyBowlerAsync(id, Since.AddDays(1), lastName: $"Bowler{id}");
        }

        var job = CreateJob();

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        (await _dbContext.Set<Bowler>().CountAsync(ct)).ShouldBe(120);
    }

    [Fact(DisplayName = "SyncAsync should alert once when the Software shows again an address the website replaced")]
    public async Task SyncAsync_ShouldAlertOnce_WhenReplacedAddressReturns()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        const string oldText = "456 ELM ST, HARTFORD, CT 06103";
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "David", lastName: "Smith"),
            legacyId: 1,
            gender: Gender.Male,
            dateOfBirth: DateOnly.FromDateTime(Dob),
            address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates),
            legacyAddressText: oldText);
        bowler.RecordSoftwareAddressWritten("123 MAIN ST, HARTFORD, CT 06103", replacedText: null, stillCurrent: true);
        _dbContext.Set<Bowler>().Add(bowler);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();
        await InsertMatchingLegacyBowlerAsync(1, Since.AddDays(1), street: "456 Elm St", city: "Hartford", state: "CT", zip: "06103");
        var alerts = new List<DiscordAlert>();
        var job = CreateJob(notifier: CapturingNotifier(alerts));

        // Act
        await job.SyncAsync(Since, ct);
        _dbContext.ChangeTracker.Clear();
        await job.SyncAsync(Since, ct);

        // Assert
        var alert = alerts.ShouldHaveSingleItem();
        alert.Metadata.ShouldNotBeNull();
        alert.Metadata["OldAddressReturned"].ShouldBe("1");
        (await ReloadSingleAsync()).Address!.Street.ShouldBe("456 Elm St");
    }

    [Fact(DisplayName = "SyncAsync should keep a verified address that was sent after the job read the Software")]
    public async Task SyncAsync_ShouldKeepSentAddress_WhenSendFinishesAfterRowsAreRead()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        const string oldText = "456 ELM ST, HARTFORD, CT 06103";
        const string sentText = "123 MAIN ST, HARTFORD, CT 06103";
        var bowlerId = BowlerId.New();
        await SeedExistingBowlerAsync(
            1,
            id: bowlerId,
            name: NameFactory.Create(firstName: "David", lastName: "Smith"),
            gender: Gender.Male,
            dateOfBirth: DateOnly.FromDateTime(Dob),
            address: AddressFactory.CreateUsAddress(
                street: "123 Main St", city: "Hartford", state: UsState.Connecticut, postalCode: "06103", coordinates: AddressFactory.ValidCoordinates),
            legacyAddressText: oldText);
        await InsertMatchingLegacyBowlerAsync(1, Since.AddDays(1), street: "456 Elm St", city: "Hartford", state: "CT", zip: "06103");

        // The send runs between the job's read of the Software and its load of the website's bowler.
        var send = new BeforeFirstQueryInterceptor(async () =>
        {
            await using var update = _legacyConnection.CreateCommand();
            update.CommandText = "UPDATE Bowlers SET MailingAddress_Street = '123 Main St' WHERE Id = 1";
            await update.ExecuteNonQueryAsync(ct);

            await using var website = fixture.CreateDbContext();
            var bowler = await website.Set<Bowler>().SingleAsync(candidate => candidate.Id == bowlerId, ct);
            bowler.RecordSoftwareAddressWritten(sentText, replacedText: null, stillCurrent: true);
            await website.SaveChangesAsync(ct);
        });
        await using var context = fixture.CreateDbContext(send);

        // The strict notifier fails the run if any alert is sent.
        var job = CreateJob(dbContext: context);

        // Act
        await job.SyncAsync(Since, ct);

        // Assert
        send.Ran.ShouldBeTrue();
        var saved = await ReloadSingleAsync();
        saved.Address!.Street.ShouldBe("123 Main St");
        saved.Address.Coordinates.ShouldNotBeNull();
        saved.LegacyAddressText.ShouldBe(sentText);
    }

    private sealed class BeforeFirstQueryInterceptor(Func<Task> interfere)
        : DbCommandInterceptor
    {
        public bool Ran { get; private set; }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (!Ran)
            {
                Ran = true;
                await interfere();
            }

            return result;
        }
    }
}