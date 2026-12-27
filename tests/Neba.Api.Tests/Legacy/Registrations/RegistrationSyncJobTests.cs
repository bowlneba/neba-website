using System.Data.SqlTypes;
using System.Diagnostics.CodeAnalysis;

using Hangfire;
using Hangfire.Common;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.Registrations;
using Neba.Api.LiveUpdates;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using Npgsql;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Legacy.Registrations;

[IntegrationTest]
[Component("Legacy")]
public sealed class RegistrationSyncJobTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private const int LegacySquadId = 500;
    private const int SecondLegacySquadId = 501;
    private const int LegacyBowlerId = 1;
    private const int CheckInId = 100;
    private const int LegacyMembershipId = 900;

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly List<Job> _queued = [];
    private readonly List<DiscordAlert> _alerts = [];
    private readonly FakeLogger<RegistrationSyncJob> _logger = new();

    // Ownership stays with LegacySqlServerFixture, which disposes it with the class.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it with the class.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;
    private ServiceProvider _serviceProvider = null!;

    private SqlConnection LegacyConnection => _legacyDatabase.Connection;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var services = new ServiceCollection();
        services.AddFusionCache().WithDefaultEntryOptions(options => options.Duration = TimeSpan.FromHours(1));
        _serviceProvider = services.BuildServiceProvider();

        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(nameof(RegistrationSyncJobTests), CreateSchemaAsync);
        await _legacyDatabase.ResetAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    [Fact(DisplayName = "UpsertAsync should add a reservation with its lane")]
    public async Task UpsertAsync_ShouldAddRegistration()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (squadId, bowlerId) = await SeedWebsiteAsync();
        await InsertCheckInAsync(paid: false, assignment: "12A");

        // Act
        await CreateJob().UpsertAsync(CheckInId, ct);

        // Assert
        var registration = (await RegistrationsAsync()).ShouldHaveSingleItem();
        registration.LegacyId.ShouldBe(CheckInId);
        registration.SquadId.ShouldBe(squadId);
        registration.BowlerId.ShouldBe(bowlerId);
        registration.Status.ShouldBe(RegistrationStatus.Reserved);
        registration.LaneAssignment!.ToString().ShouldBe("12A");
    }

    [Fact(DisplayName = "UpsertAsync should apply a payment and a lane change to the same registration")]
    public async Task UpsertAsync_ShouldUpdateRegistration()
    {
        // Arrange
        await SeedWebsiteAsync();
        await InsertCheckInAsync(paid: false, assignment: "12A");
        await RunUpsertAsync();
        var first = (await RegistrationsAsync()).Single();
        await ExecuteLegacyAsync("UPDATE CheckIns SET Paid = 1, Assignment = '14B'");

        // Act
        await RunUpsertAsync();

        // Assert
        var registration = (await RegistrationsAsync()).ShouldHaveSingleItem();
        registration.Id.ShouldBe(first.Id);
        registration.Status.ShouldBe(RegistrationStatus.Paid);
        registration.LaneAssignment!.ToString().ShouldBe("14B");
    }

    [Fact(DisplayName = "UpsertAsync should change nothing when run twice")]
    public async Task UpsertAsync_ShouldBeIdempotent()
    {
        // Arrange
        await SeedWebsiteAsync();
        await InsertCheckInAsync();
        await RunUpsertAsync();
        var first = (await RegistrationsAsync()).Single();

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem().Id.ShouldBe(first.Id);
    }

    [Fact(DisplayName = "DeleteAsync should delete the registration once the check-in is gone, and again changes nothing")]
    public async Task DeleteAsync_ShouldDeleteRegistration()
    {
        // Arrange
        await SeedWebsiteAsync();
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await ExecuteLegacyAsync("DELETE FROM CheckIns");

        // Act
        await RunDeleteAsync();
        await RunDeleteAsync();

        // Assert
        (await RegistrationsAsync()).ShouldBeEmpty();
        ShouldHaveLogged(LogLevel.Information, "nothing to delete");
    }

    [Fact(DisplayName = "UpsertAsync should keep the registration when the check-in is gone")]
    public async Task UpsertAsync_ShouldKeepRegistration_WhenRowIsGone()
    {
        // Arrange
        await SeedWebsiteAsync();
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await ExecuteLegacyAsync("DELETE FROM CheckIns");

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem();
        ShouldHaveLogged(LogLevel.Information, "nothing to update");
    }

    [Fact(DisplayName = "DeleteAsync should update the registration when the check-in is still there")]
    public async Task DeleteAsync_ShouldUpdate_WhenRowStillExists()
    {
        // Arrange
        await SeedWebsiteAsync();
        await InsertCheckInAsync(paid: false);
        await RunUpsertAsync();
        await ExecuteLegacyAsync("UPDATE CheckIns SET Paid = 1");

        // Act
        await RunDeleteAsync();

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem().Status.ShouldBe(RegistrationStatus.Paid);
        ShouldHaveLogged(LogLevel.Warning, "the Software still has it");
    }

    [Theory(DisplayName = "DeleteAsync should delete the membership only when the Software no longer has it")]
    [InlineData(true, 0, TestDisplayName = "Membership deleted in the Software")]
    [InlineData(false, 1, TestDisplayName = "Membership kept in the Software")]
    public async Task DeleteAsync_ShouldFollowTheSoftwareForTheMembership(bool membershipDeleted, int expected)
    {
        // Arrange
        await SeedWebsiteAsync(membershipLegacyId: LegacyMembershipId);
        await InsertLegacyMembershipAsync();
        await InsertCheckInAsync(membershipId: LegacyMembershipId);
        await RunUpsertAsync();
        await ExecuteLegacyAsync("DELETE FROM CheckIns");
        if (membershipDeleted)
        {
            await ExecuteLegacyAsync("DELETE FROM BowlerMemberships");
        }

        // Act
        await RunDeleteAsync();

        // Assert
        (await RegistrationsAsync()).ShouldBeEmpty();
        (await MembershipsAsync()).Count.ShouldBe(expected);
    }

    [Fact(DisplayName = "DeleteAsync should never delete a membership with no legacy ID")]
    public async Task DeleteAsync_ShouldKeepWebsiteMembership()
    {
        // Arrange
        await SeedWebsiteAsync(membershipLegacyId: LegacyMembershipId);
        await InsertLegacyMembershipAsync();
        await InsertCheckInAsync(membershipId: LegacyMembershipId);
        await RunUpsertAsync();
        await ExecuteWebsiteAsync("UPDATE app.bowler_memberships SET legacy_id = NULL");
        await ExecuteLegacyAsync("DELETE FROM CheckIns; DELETE FROM BowlerMemberships");

        // Act
        await RunDeleteAsync();

        // Assert
        (await RegistrationsAsync()).ShouldBeEmpty();
        (await MembershipsAsync()).ShouldHaveSingleItem();
    }

    [Theory(DisplayName = "A bowler removed and added again should end with the new check-in, in either call order")]
    [InlineData(true, TestDisplayName = "Delete first")]
    [InlineData(false, TestDisplayName = "Add first")]
    public async Task Sync_ShouldEndWithNewCheckIn_WhenRemovedAndAddedAgain(bool deleteFirst)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedWebsiteAsync();
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await ExecuteLegacyAsync("DELETE FROM CheckIns");
        await InsertCheckInAsync(id: CheckInId + 1);

        // Act
        if (deleteFirst)
        {
            await RunDeleteAsync();
            await CreateJob().UpsertAsync(CheckInId + 1, ct);
        }
        else
        {
            await CreateJob().UpsertAsync(CheckInId + 1, ct);
            await RunDeleteAsync();
        }

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem().LegacyId.ShouldBe(CheckInId + 1);
    }

    [Fact(DisplayName = "A duplicate check-in should keep the first and alert, and deleting the first queues the other")]
    public async Task Sync_ShouldKeepFirstAndQueueOther_WhenDuplicate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedWebsiteAsync();
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await InsertCheckInAsync(id: CheckInId + 1);
        await CreateJob().UpsertAsync(CheckInId + 1, ct);
        var kept = (await RegistrationsAsync()).ShouldHaveSingleItem().LegacyId;
        await ExecuteLegacyAsync($"DELETE FROM CheckIns WHERE Id = {CheckInId}");

        // Act
        await RunDeleteAsync();

        // Assert
        kept.ShouldBe(CheckInId);
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Title.ShouldBe("Bowler registered twice in one squad");
        alert.Metadata!["KeptLegacyCheckInId"].ShouldBe("100");
        var job = _queued.ShouldHaveSingleItem();
        job.Method.Name.ShouldBe(nameof(RegistrationSyncJob.UpsertAsync));
        job.Args[0].ShouldBe(CheckInId + 1);
        ShouldHaveLogged(LogLevel.Warning, "repeats a bowler in a squad");
    }

    [Fact(DisplayName = "A check-in that has moved away should give up its place with no alert, and be queued")]
    public async Task UpsertAsync_ShouldTakeThePlace_WhenTheOtherCheckInHasMoved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedWebsiteAsync(secondSquad: true);
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await ExecuteLegacyAsync($"UPDATE CheckIns SET SquadId = {SecondLegacySquadId}");
        await InsertCheckInAsync(id: CheckInId + 1);

        // Act
        await CreateJob().UpsertAsync(CheckInId + 1, ct);

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem().LegacyId.ShouldBe(CheckInId + 1);
        _alerts.ShouldBeEmpty();
        var job = _queued.ShouldHaveSingleItem();
        job.Method.Name.ShouldBe(nameof(RegistrationSyncJob.UpsertAsync));
        job.Args[0].ShouldBe(CheckInId);
    }

    [Fact(DisplayName = "A paid duplicate should replace an unpaid registration and alert")]
    public async Task UpsertAsync_ShouldReplaceUnpaidRegistration_WhenDuplicateIsPaid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedWebsiteAsync();
        await InsertCheckInAsync(paid: false);
        await RunUpsertAsync();
        await InsertCheckInAsync(id: CheckInId + 1, paid: true);

        // Act
        await CreateJob().UpsertAsync(CheckInId + 1, ct);

        // Assert
        var registration = (await RegistrationsAsync()).ShouldHaveSingleItem();
        registration.LegacyId.ShouldBe(CheckInId + 1);
        registration.Status.ShouldBe(RegistrationStatus.Paid);
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Metadata!["KeptLegacyCheckInId"].ShouldBe("101");
        alert.Metadata["LeftOutLegacyCheckInId"].ShouldBe("100");
    }

    [Fact(DisplayName = "A place held by a registration made on the website should be kept and alert")]
    public async Task UpsertAsync_ShouldKeepWebsiteRegistration()
    {
        // Arrange
        var (squadId, bowlerId) = await SeedWebsiteAsync();
        _dbContext.Registrations.Add(RegistrationFactory.Create(squadId, bowlerId, legacyId: 1));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _dbContext.ChangeTracker.Clear();
        await ExecuteWebsiteAsync("UPDATE app.registrations SET legacy_id = NULL");
        await InsertCheckInAsync();

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem().LegacyId.ShouldBeNull();
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Title.ShouldBe("Bowler registered twice in one squad");
        alert.Metadata!["KeptLegacyCheckInId"].ShouldBe("None (made on the website)");
    }

    [Fact(DisplayName = "An unknown squad should alert once for two check-ins")]
    public async Task UpsertAsync_ShouldAlertOnce_WhenSquadIsUnknown()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await InsertCheckInAsync(squadId: 999);
        await InsertCheckInAsync(id: CheckInId + 1, bowlerId: 2, squadId: 999);

        // Act
        await RunUpsertAsync();
        await CreateJob().UpsertAsync(CheckInId + 1, ct);

        // Assert
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Title.ShouldBe("Registrations skipped: squad not on the website");
        alert.Metadata!["LegacySquadId"].ShouldBe("999");
        (await RegistrationsAsync()).ShouldBeEmpty();
        ShouldHaveLogged(LogLevel.Warning, "Legacy squad 999");
    }

    [Fact(DisplayName = "A new bowler should be created, the bowler cache cleared and the SSN job queued")]
    public async Task UpsertAsync_ShouldCreateBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSquadAsync();
        await InsertLegacyBowlerAsync();
        await InsertCheckInAsync();
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("registration-bowlers", _ => Task.FromResult("stale"), tags: ["neba:bowlers"], token: ct);

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem();
        var cached = await cache.GetOrSetAsync("registration-bowlers", _ => Task.FromResult("fresh"), token: ct);
        cached.ShouldBe("fresh");
        var job = _queued.ShouldHaveSingleItem();
        job.Type.ShouldBe(typeof(BowlerSsnSyncJob));
        job.Args[0].ShouldBe(LegacyBowlerId);
    }

    [Fact(DisplayName = "A bowler that cannot be created should alert once for two check-ins")]
    public async Task UpsertAsync_ShouldAlertOnce_WhenBowlerCannotBeCreated()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedSquadAsync();
        await InsertCheckInAsync();
        await InsertCheckInAsync(id: CheckInId + 1);

        // Act
        await RunUpsertAsync();
        await CreateJob().UpsertAsync(CheckInId + 1, ct);

        // Assert
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Title.ShouldBe("Registration skipped: bowler could not be created");
        alert.Metadata!["LegacyBowlerId"].ShouldBe("1");
        (await RegistrationsAsync()).ShouldBeEmpty();
        ShouldHaveLogged(LogLevel.Warning, "is not in the Software; skipping sync");
    }

    [Fact(DisplayName = "A bowler that fails to map should alert, log an error and save nothing")]
    public async Task UpsertAsync_ShouldAlert_WhenBowlerFailsToMap()
    {
        // Arrange
        await SeedSquadAsync();
        await InsertLegacyBowlerAsync(firstName: string.Empty);
        await InsertCheckInAsync();

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldBeEmpty();
        _alerts.ShouldHaveSingleItem().Metadata!["LegacyBowlerId"].ShouldBe("1");
        ShouldHaveLogged(LogLevel.Error, "Could not apply legacy check-in");
    }

    [Fact(DisplayName = "A new bowler with a bad email should be created, with an alert")]
    public async Task UpsertAsync_ShouldAlert_WhenNewBowlerHasContactProblem()
    {
        // Arrange
        await SeedSquadAsync();
        await InsertLegacyBowlerAsync(email: "not an email");
        await InsertCheckInAsync();

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem();
        _alerts.ShouldHaveSingleItem().Metadata!["EmailInvalid"].ShouldBe("1");
    }

    [Fact(DisplayName = "A check-in moved to a bowler new to the website should create the bowler and queue the SSN job")]
    public async Task UpsertAsync_ShouldCreateBowler_WhenCheckInMovesToNewBowler()
    {
        // Arrange
        await SeedWebsiteAsync();
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await InsertLegacyBowlerAsync(id: 2);
        await ExecuteLegacyAsync("UPDATE CheckIns SET BowlerId = 2");

        // Act
        await RunUpsertAsync();

        // Assert
        var bowler = await _dbContext.Set<Bowler>().AsNoTracking()
            .SingleAsync(b => b.LegacyId == 2, TestContext.Current.CancellationToken);
        (await RegistrationsAsync()).ShouldHaveSingleItem().BowlerId.ShouldBe(bowler.Id);
        var job = _queued.ShouldHaveSingleItem();
        job.Type.ShouldBe(typeof(BowlerSsnSyncJob));
        job.Args[0].ShouldBe(2);
    }

    [Fact(DisplayName = "A lane move in the Software should send one live update for the tournament")]
    public async Task UpsertAsync_ShouldSendOneLiveUpdate_WhenLaneMoves()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (squadId, _) = await SeedWebsiteAsync();
        await InsertCheckInAsync(assignment: "12A");
        await RunUpsertAsync();
        await ExecuteLegacyAsync("UPDATE CheckIns SET Assignment = '14B'");
        var tournamentId = await _dbContext.Tournaments
            .Where(tournament => tournament.Squads.Any(squad => squad.Id == squadId))
            .Select(tournament => tournament.Id)
            .SingleAsync(ct);
        await using var listener = new NpgsqlConnection(fixture.ConnectionString);
        List<string> heard = [];
        listener.Notification += (_, e) => heard.Add(e.Payload);
        await listener.OpenAsync(ct);
        await using var listen = new NpgsqlCommand($"LISTEN {LiveUpdate.Channel}", listener);
        await listen.ExecuteNonQueryAsync(ct);
        await using var dbContext = fixture.CreateDbContext(
            new LiveUpdateInterceptor(NullLogger<LiveUpdateInterceptor>.Instance));

        // Act
        await CreateJob(dbContext: dbContext).UpsertAsync(CheckInId, ct);

        // Assert
        await using var ping = new NpgsqlCommand("SELECT 1", listener);
        await ping.ExecuteNonQueryAsync(ct);
        heard.ShouldHaveSingleItem()
            .ShouldBe(new LiveUpdate(tournamentId, TournamentChangeKinds.Lanes).ToPayload());
    }

    [Fact(DisplayName = "A check-in moved to another bowler should move the registration")]
    public async Task UpsertAsync_ShouldMoveRegistration_WhenBowlerChanges()
    {
        // Arrange
        await SeedWebsiteAsync();
        var other = await SeedBowlerAsync(2);
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await ExecuteLegacyAsync("UPDATE CheckIns SET BowlerId = 2");

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem().BowlerId.ShouldBe(other);
    }

    [Fact(DisplayName = "A check-in moved to another squad should move the registration")]
    public async Task UpsertAsync_ShouldMoveRegistration_WhenSquadChanges()
    {
        // Arrange
        await SeedWebsiteAsync(secondSquad: true);
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await ExecuteLegacyAsync($"UPDATE CheckIns SET SquadId = {SecondLegacySquadId}");
        var secondSquadId = await _dbContext.Set<Squad>()
            .Where(s => s.LegacyId == SecondLegacySquadId)
            .Select(s => s.Id)
            .SingleAsync(TestContext.Current.CancellationToken);

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem().SquadId.ShouldBe(secondSquadId);
    }

    [Fact(DisplayName = "A check-in moved to a bowler who already has a place should leave only that bowler's registration")]
    public async Task UpsertAsync_ShouldRemoveOldRegistration_WhenNewBowlerHoldsThePlace()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedWebsiteAsync();
        var other = await SeedBowlerAsync(2);
        await InsertCheckInAsync();
        await InsertCheckInAsync(id: CheckInId + 1, bowlerId: 2);
        await RunUpsertAsync();
        await CreateJob().UpsertAsync(CheckInId + 1, ct);
        _dbContext.ChangeTracker.Clear();
        await ExecuteLegacyAsync($"UPDATE CheckIns SET BowlerId = 2 WHERE Id = {CheckInId}");

        // Act
        await RunUpsertAsync();

        // Assert
        var registration = (await RegistrationsAsync()).ShouldHaveSingleItem();
        registration.LegacyId.ShouldBe(CheckInId + 1);
        registration.BowlerId.ShouldBe(other);
        _alerts.ShouldHaveSingleItem().Metadata!["KeptLegacyCheckInId"].ShouldBe("101");
    }

    [Fact(DisplayName = "A check-in moved to a squad not on the website should leave its old squad and queue the check-in it kept out")]
    public async Task UpsertAsync_ShouldRemoveOldRegistration_WhenNewSquadIsUnknown()
    {
        // Arrange
        await SeedWebsiteAsync();
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await InsertCheckInAsync(id: CheckInId + 1);
        await ExecuteLegacyAsync($"UPDATE CheckIns SET SquadId = 999 WHERE Id = {CheckInId}");

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldBeEmpty();
        _alerts.ShouldHaveSingleItem().Metadata!["LegacySquadId"].ShouldBe("999");
        _queued.Select(job => (job.Method.Name, (int)job.Args[0]))
            .ShouldBe([(nameof(RegistrationSyncJob.UpsertAsync), CheckInId + 1)]);
    }

    [Theory(DisplayName = "A check-in moved away should queue the check-in it kept out of the old place")]
    [InlineData("BowlerId = 2", TestDisplayName = "To another bowler")]
    [InlineData("SquadId = 501", TestDisplayName = "To another squad")]
    public async Task UpsertAsync_ShouldQueueOtherCheckIn_WhenCheckInMoves(string change)
    {
        // Arrange
        await SeedWebsiteAsync(secondSquad: true);
        await SeedBowlerAsync(2);
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await InsertCheckInAsync(id: CheckInId + 1);
        await ExecuteLegacyAsync($"UPDATE CheckIns SET {change} WHERE Id = {CheckInId}");

        // Act
        await RunUpsertAsync();

        // Assert
        _queued.Select(job => (job.Method.Name, (int)job.Args[0]))
            .ShouldBe([(nameof(RegistrationSyncJob.UpsertAsync), CheckInId + 1)]);
    }

    [Fact(DisplayName = "A duplicate check-in synced twice should alert once")]
    public async Task UpsertAsync_ShouldAlertOnce_WhenDuplicateRunsAgain()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedWebsiteAsync();
        await InsertCheckInAsync();
        await RunUpsertAsync();
        await InsertCheckInAsync(id: CheckInId + 1);

        // Act
        await CreateJob().UpsertAsync(CheckInId + 1, ct);
        await CreateJob().UpsertAsync(CheckInId + 1, ct);

        // Assert
        _alerts.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A check-in with no lane yet should save without one and log no warning")]
    public async Task UpsertAsync_ShouldNotWarn_WhenLaneIsBlank()
    {
        // Arrange
        await SeedWebsiteAsync();
        await InsertCheckInAsync(assignment: "");

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem().LaneAssignment.ShouldBeNull();
        _logger.Collector.GetSnapshot().ShouldNotContain(record => record.Level == LogLevel.Warning);
    }

    [Fact(DisplayName = "A membership not on the website yet should leave no link until the next run")]
    public async Task UpsertAsync_ShouldAddMembershipLinkLater()
    {
        // Arrange
        await SeedWebsiteAsync();
        await InsertCheckInAsync(membershipId: LegacyMembershipId);
        await RunUpsertAsync();
        var before = (await RegistrationsAsync()).Single().BowlerMembershipId;
        var membershipId = await SeedMembershipAsync();

        // Act
        await RunUpsertAsync();

        // Assert
        before.ShouldBeNull();
        (await RegistrationsAsync()).Single().BowlerMembershipId.ShouldBe(membershipId);
        ShouldHaveLogged(LogLevel.Information, "saving the registration without it");
    }

    [Fact(DisplayName = "An unreadable lane should save with none")]
    public async Task UpsertAsync_ShouldSaveWithoutLane_WhenUnreadable()
    {
        // Arrange
        await SeedWebsiteAsync();
        await InsertCheckInAsync(assignment: "??");

        // Act
        await RunUpsertAsync();

        // Assert
        (await RegistrationsAsync()).ShouldHaveSingleItem().LaneAssignment.ShouldBeNull();
        ShouldHaveLogged(LogLevel.Warning, "could not be read");
    }

    [Fact(DisplayName = "A lock that cannot be taken should throw so the job runs again")]
    public async Task UpsertAsync_ShouldThrow_WhenLockIsHeld()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(l => l.TryAcquireAsync("registration-sync:100", It.IsAny<TimeSpan>(), ct))
            .ReturnsAsync((IDisposable?)null);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() => CreateJob(locks).UpsertAsync(CheckInId, ct));
    }

    private RegistrationSyncJob CreateJob(Mock<IKeyedLockProvider>? locks = null, AppDbContext? dbContext = null)
    {
        if (locks is null)
        {
            var held = new Mock<IDisposable>(MockBehavior.Strict);
            held.Setup(h => h.Dispose());
            locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
            locks
                .Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(held.Object);
        }

        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);

        return new RegistrationSyncJob(
            dbContext ?? _dbContext,
            LegacyConnection,
            locks.Object,
            LegacyJobClientMocks.Accepting(_queued).Object,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            notifier.Object,
            _logger);
    }

    private void ShouldHaveLogged(LogLevel level, string text)
        => _logger.Collector.GetSnapshot()
            .ShouldContain(record => record.Level == level && record.Message.Contains(text, StringComparison.Ordinal));

    private async Task RunUpsertAsync()
    {
        await CreateJob().UpsertAsync(CheckInId, TestContext.Current.CancellationToken);
        _dbContext.ChangeTracker.Clear();
    }

    private async Task RunDeleteAsync()
    {
        await CreateJob().DeleteAsync(CheckInId, TestContext.Current.CancellationToken);
        _dbContext.ChangeTracker.Clear();
    }

    private async Task<SquadId> SeedSquadAsync(bool secondSquad = false)
    {
        var season = SeasonFactory.Create();
        List<Squad> squads = [SquadFactory.Create(legacyId: LegacySquadId)];

        if (secondSquad)
        {
            squads.Add(SquadFactory.Create(
                bowlingDateTime: SquadFactory.ValidBowlingDateTime.AddHours(4), legacyId: SecondLegacySquadId));
        }

        var tournament = TournamentFactory.Create(seasonId: season.Id, squads: squads);

        _dbContext.Add(season);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _dbContext.ChangeTracker.Clear();

        // The factory gives each tournament its own copy of the squads.
        return tournament.Squads.Single(s => s.LegacyId == LegacySquadId).Id;
    }

    private async Task<BowlerId> SeedBowlerAsync(int legacyId)
    {
        var bowler = BowlerFactory.Create(legacyId: legacyId);
        _dbContext.Add(bowler);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _dbContext.ChangeTracker.Clear();

        return bowler.Id;
    }

    private async Task<(SquadId SquadId, BowlerId BowlerId)> SeedWebsiteAsync(
        int? membershipLegacyId = null, bool secondSquad = false)
    {
        var squadId = await SeedSquadAsync(secondSquad);
        var bowlerId = await SeedBowlerAsync(LegacyBowlerId);

        if (membershipLegacyId is not null)
        {
            await SeedMembershipAsync();
        }

        return (squadId, bowlerId);
    }

    private async Task<BowlerMembershipId> SeedMembershipAsync()
    {
        var bowler = await _dbContext.Set<Bowler>()
            .Include(b => b.Memberships)
            .SingleAsync(b => b.LegacyId == LegacyBowlerId, TestContext.Current.CancellationToken);
        bowler.AddLegacyMembership(
            LegacyMembershipId,
            MembershipType.FromLegacyId(1),
            50m,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31)).IsError.ShouldBeFalse();
        var membershipId = bowler.Memberships.Single().Id;
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        _dbContext.ChangeTracker.Clear();

        return membershipId;
    }

    private Task<List<Registration>> RegistrationsAsync()
        => _dbContext.Registrations.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);

    private Task<List<BowlerMembership>> MembershipsAsync()
        => _dbContext.Set<BowlerMembership>().AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);

    private Task ExecuteWebsiteAsync(string sql)
        => _dbContext.Database.ExecuteSqlRawAsync(sql, TestContext.Current.CancellationToken);

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities",
        Justification = "Test SQL built from constants.")]
    private async Task ExecuteLegacyAsync(string sql)
    {
        await using var command = LegacyConnection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private Task InsertLegacyMembershipAsync()
        => ExecuteLegacyAsync($"INSERT INTO BowlerMemberships (Id) VALUES ({LegacyMembershipId})");

    private Task InsertLegacyBowlerAsync(int id = LegacyBowlerId, string firstName = "David", string email = "")
        => ExecuteLegacyAsync(
            $"INSERT INTO Bowlers (Id, FirstName, LastName, Gender, Email) VALUES ({id}, '{firstName}', 'Smith', 0, '{email}')");

    private async Task InsertCheckInAsync(
        int id = CheckInId,
        int bowlerId = LegacyBowlerId,
        int squadId = LegacySquadId,
        bool paid = true,
        string assignment = "12A",
        int? membershipId = null)
    {
        await using var insert = LegacyConnection.CreateCommand();
        insert.CommandText = """
            INSERT INTO CheckIns (Id, BowlerId, SquadId, Paid, Assignment, MembershipDue_Id)
            VALUES (@Id, @BowlerId, @SquadId, @Paid, @Assignment, @MembershipId)
            """;
        insert.Parameters.AddWithValue("@Id", id);
        insert.Parameters.AddWithValue("@BowlerId", bowlerId);
        insert.Parameters.AddWithValue("@SquadId", squadId);
        insert.Parameters.AddWithValue("@Paid", paid);
        insert.Parameters.AddWithValue("@Assignment", assignment);
        insert.Parameters.AddWithValue("@MembershipId", membershipId ?? SqlInt32.Null);
        await insert.ExecuteNonQueryAsync();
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
            );
            CREATE TABLE BowlerMemberships (
                Id int PRIMARY KEY
            );
            CREATE TABLE CheckIns (
                Id int PRIMARY KEY,
                BowlerId int NOT NULL,
                SquadId int NOT NULL,
                Paid bit NOT NULL,
                Assignment nvarchar(4) NULL,
                MembershipDue_Id int NULL
            );
            """;
        await create.ExecuteNonQueryAsync();
    }
}