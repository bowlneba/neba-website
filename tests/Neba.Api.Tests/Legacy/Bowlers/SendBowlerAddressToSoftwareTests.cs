using System.Diagnostics.CodeAnalysis;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Geography;
using Neba.Api.Identity;
using Neba.Api.Legacy;
using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Legacy;

namespace Neba.Api.Tests.Legacy.Bowlers;

// The job signs in with exactly the grants in the script the product owner runs.
[IntegrationTest]
[Component("Legacy")]
[Collection(nameof(LegacyDatabasesTestScope))]
public sealed class SendBowlerAddressToSoftwareTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private const int LegacyId = BowlerFactory.ValidSoftwareLegacyId;
    private const string OldStreet = "1 Old Rd";
    private const string OtherStreet = "9 Elsewhere Ave";

    private static readonly DateTimeOffset Now = new(2026, 12, 3, 15, 0, 0, TimeSpan.Zero);

    private static readonly string OldText = LegacyContactMapping.Normalize(
        OldStreet, LegacyBowlerRowFactory.ValidCity, LegacyBowlerRowFactory.ValidState, LegacyBowlerRowFactory.ValidZip);

    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly Mock<IJobAttempt> _jobAttempt = new(MockBehavior.Strict);
    private readonly Mock<IDisposable> _lockHandle = new(MockBehavior.Strict);
    private readonly Mock<IKeyedLockProvider> _lockProvider = new(MockBehavior.Strict);
    private readonly FakeLogger<SendBowlerAddressToSoftware> _logger = new();
    private readonly List<DiscordAlert> _alerts = [];

    // Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;
    private LegacyRestrictedLogin _login = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(
            nameof(SendBowlerAddressToSoftwareTests), LegacySoftwareBowlersTable.CreateAsync);
        await _legacyDatabase.ResetAsync();
        _login = await LegacyRestrictedLogin.CreateAsync(_legacyDatabase, TestContext.Current.CancellationToken);

        _lockHandle.Setup(h => h.Dispose());
        _lockProvider
            .Setup(p => p.TryAcquireAsync(It.IsAny<string>(), SendBowlerAddressToSoftware.LockWait, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_lockHandle.Object);
    }

    public async ValueTask DisposeAsync()
    {
        await _login.DisposeAsync();
        await fixture.ResetAsync();
    }

    private async Task<BowlerId> SeedBowlerAsync(Address? address = null, string? syncedText = null)
    {
        var bowler = BowlerFactory.Create(
            address: address ?? AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates),
            legacyAddressText: syncedText ?? OldText,
            softwareAddressStatus: SoftwareAddressStatus.Pending);

        await SaveNewAsync(bowler);

        return bowler.Id;
    }

    private async Task SaveNewAsync(Bowler bowler)
    {
        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<Bowler> LoadBowlerAsync(BowlerId id)
    {
        await using var db = fixture.CreateDbContext();
        return await db.Bowlers.AsNoTracking().SingleAsync(b => b.Id == id, TestContext.Current.CancellationToken);
    }

    private Task InsertSoftwareRowAsync(LegacySoftwareAddressRow? row = null)
        => LegacySoftwareBowlersTable.InsertAsync(_legacyDatabase.Connection, LegacyId, row ?? OldSoftwareRow());

    private static LegacySoftwareAddressRow OldSoftwareRow()
        => LegacySoftwareAddressRowFactory.Create(street: OldStreet, verified: false) with { Latitude = null, Longitude = null };

    private Task<LegacySoftwareAddressRow?> ReadSoftwareRowAsync()
        => LegacySoftwareBowlersTable.ReadAsync(_legacyDatabase.Connection, LegacyId);

    private async Task RunAsync(BowlerId bowlerId, AppDbContext? db = null, LegacySettings? settings = null)
    {
        await using var owned = fixture.CreateDbContext();
        var sut = new SendBowlerAddressToSoftware(
            db ?? owned,
            new LegacyWriteConnectionFactory(Options.Create(settings ?? _login.Settings)),
            _lockProvider.Object,
            _notifier.Object,
            _jobAttempt.Object,
            new FakeTimeProvider(Now),
            _logger);

        await sut.HandleAsync(new BowlerAddressSendRequested { BowlerId = bowlerId }, TestContext.Current.CancellationToken);
    }

    private void ExpectAlert()
        => _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);

    private LegacySettings WrongPassword()
        => new()
        {
            ConnectionString = _login.Settings.ConnectionString,
            WriteUsername = _login.Settings.WriteUsername,
            WritePassword = "not-the-password"
        };

    private void ShouldLog(LogLevel level, string start)
        => _logger.Collector.GetSnapshot()
            .ShouldContain(record => record.Level == level && record.Message.StartsWith(start, StringComparison.Ordinal));

    private void ShouldLogNoAddress()
        => _logger.Collector.GetSnapshot().ShouldAllBe(record =>
            !record.Message.Contains("Main", StringComparison.OrdinalIgnoreCase)
            && !record.Message.Contains("Old Rd", StringComparison.OrdinalIgnoreCase)
            && !record.Message.Contains(LegacyBowlerRowFactory.ValidCity, StringComparison.OrdinalIgnoreCase));

    [Fact(DisplayName = "The address should be written over the one last synced, and the status cleared")]
    public async Task HandleAsync_ShouldWriteAddress_WhenSoftwareHoldsTheSyncedText()
    {
        // Arrange
        var address = AddressFactory.CreateUsAddress(
            unit: "Apt 4B", coordinates: Coordinates.Create(41.763712345, -72.685098765).Value);
        var id = await SeedBowlerAsync(address);
        await InsertSoftwareRowAsync();

        // Act
        await RunAsync(id);

        // Assert
        var row = await ReadSoftwareRowAsync();
        row.ShouldBe(LegacySoftwareAddressRowFactory.Create(
            street: "123 Main St Apt 4B", latitude: 41.76371m, longitude: -72.68510m));

        var bowler = await LoadBowlerAsync(id);
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.SoftwareAddressStatusAt.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBe(row!.Text);
        bowler.SoftwarePreviousAddressText.ShouldBe(OldText);
        ShouldLog(LogLevel.Information, "Address written to the Software for legacy bowler");

        _lockProvider.Verify(p => p.TryAcquireAsync(
            SendBowlerAddressToSoftware.LockKey(id), SendBowlerAddressToSoftware.LockWait, It.IsAny<CancellationToken>()), Times.Once);
        _lockHandle.Verify(h => h.Dispose(), Times.Once);
        ShouldLogNoAddress();
    }

    [Fact(DisplayName = "Sending an address should never name bowler_ssns in its SQL")]
    public async Task HandleAsync_ShouldNotNameSsnTable()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(id));
            await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await InsertSoftwareRowAsync();
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);

        // Act
        await RunAsync(id, db);

        // Assert
        capture.Commands.ShouldNotBeEmpty();
        capture.AnyCommandNames("bowler_ssns").ShouldBeFalse();
    }

    [Fact(DisplayName = "The job's saves should be made under the legacy actor")]
    public async Task HandleAsync_ShouldSaveUnderLegacyActor()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        await InsertSoftwareRowAsync();
        string? actor = null;
        await using var db = fixture.CreateDbContext(new ConflictInjectingInterceptor(_ =>
        {
            actor = AmbientActorContext.ActorId;
            return Task.CompletedTask;
        }));

        // Act
        await RunAsync(id, db);

        // Assert
        actor.ShouldBe(LegacyActor.Id);
    }

    [Fact(DisplayName = "A second run should do nothing")]
    public async Task HandleAsync_ShouldDoNothing_WhenRunAgain()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        await InsertSoftwareRowAsync();
        await RunAsync(id);
        var first = await LoadBowlerAsync(id);

        // Act: empty settings make any Software call fail.
        await RunAsync(id, settings: new LegacySettings());

        // Assert
        var second = await LoadBowlerAsync(id);
        second.Version.ShouldBe(first.Version);
        second.SoftwarePreviousAddressText.ShouldBe(OldText);
    }

    [Theory(DisplayName = "The job should make no Software call for a bowler with nothing to send")]
    [InlineData("Unknown", TestDisplayName = "No such bowler")]
    [InlineData("NothingOutstanding", TestDisplayName = "Nothing outstanding")]
    [InlineData("Failed", TestDisplayName = "Failed, waiting for staff")]
    [InlineData("Deceased", TestDisplayName = "Deceased")]
    public async Task HandleAsync_ShouldStop_WhenThereIsNothingToSend(string state)
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            legacyId: LegacyId,
            address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates),
            isDeceased: state == "Deceased",
            softwareAddressStatus: state switch
            {
                "Failed" => SoftwareAddressStatus.Failed,
                "Deceased" => SoftwareAddressStatus.Pending,
                _ => null
            });

        if (state != "Unknown")
        {
            await SaveNewAsync(bowler);
        }

        // Act: empty settings make any Software call fail, and the strict mocks allow no alert.
        var exception = await Record.ExceptionAsync(() => RunAsync(bowler.Id, settings: new LegacySettings()));

        // Assert
        exception.ShouldBeNull();
        ShouldLog(LogLevel.Information, "No address send needed for bowler");
    }

    // The website's own city column is as short as the Software's, so only the street can overflow.
    [Theory(DisplayName = "A street too long for the Software should be marked and reported without a Software call")]
    [InlineData(51, null, TestDisplayName = "Long street")]
    [InlineData(44, "Apt 4B", TestDisplayName = "Long only with its unit")]
    public async Task HandleAsync_ShouldMarkTooLong_WhenAColumnWouldOverflow(int streetLength, string? unit)
    {
        // Arrange
        var id = await SeedBowlerAsync(AddressFactory.CreateUsAddress(
            street: new string('S', streetLength), unit: unit, coordinates: AddressFactory.ValidCoordinates));
        ExpectAlert();

        // Act
        await RunAsync(id, settings: new LegacySettings());

        // Assert
        var bowler = await LoadBowlerAsync(id);
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.TooLong);
        bowler.SoftwareAddressStatusAt.ShouldBe(Now);
        _alerts.ShouldHaveSingleItem().Metadata!["Reason"].ShouldBe("TooLong");
    }

    [Fact(DisplayName = "A street and city of exactly 50 characters should be written")]
    public async Task HandleAsync_ShouldWrite_WhenColumnsAreExactlyFull()
    {
        // Arrange
        var street = new string('S', 50);
        var city = new string('C', 50);
        var id = await SeedBowlerAsync(AddressFactory.CreateUsAddress(
            street: street, city: city, coordinates: AddressFactory.ValidCoordinates));
        await InsertSoftwareRowAsync();

        // Act
        await RunAsync(id);

        // Assert
        var row = await ReadSoftwareRowAsync();
        row!.Street.ShouldBe(street);
        row.City.ShouldBe(city);
    }

    [Theory(DisplayName = "The Software row should be written when it holds nothing newer")]
    [InlineData("Blank", TestDisplayName = "Blank")]
    [InlineData("StandInZip", TestDisplayName = "99999 ZIP matching the synced text")]
    [InlineData("OtherCoordinates", TestDisplayName = "Same text, other coordinates")]
    [InlineData("Unverified", TestDisplayName = "Same text, not marked verified")]
    public async Task HandleAsync_ShouldWrite_WhenSoftwareRowMayBeReplaced(string state)
    {
        // Arrange
        var row = state switch
        {
            "Blank" => OldSoftwareRow() with { Street = "", City = "", State = "", Zip = "" },
            "StandInZip" => OldSoftwareRow() with { Zip = LegacyBowlerRowFactory.StandInZip },
            "OtherCoordinates" => LegacySoftwareAddressRowFactory.Create(latitude: 1m),
            _ => LegacySoftwareAddressRowFactory.Create(verified: false)
        };
        var id = await SeedBowlerAsync(syncedText: state == "StandInZip" ? row.Text : null);
        await InsertSoftwareRowAsync(row);

        // Act
        await RunAsync(id);

        // Assert
        (await ReadSoftwareRowAsync()).ShouldBe(LegacySoftwareAddressRowFactory.Create());
        (await LoadBowlerAsync(id)).SoftwareAddressStatus.ShouldBeNull();
    }

    [Fact(DisplayName = "Writing over a blanked Software address should record blank as the replaced text")]
    public async Task HandleAsync_ShouldRecordBlankAsReplaced_WhenSoftwareAddressWasBlanked()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        await InsertSoftwareRowAsync(OldSoftwareRow() with { Street = "", City = "", State = "", Zip = "" });

        // Act
        await RunAsync(id);

        // Assert
        (await LoadBowlerAsync(id)).SoftwarePreviousAddressText.ShouldBe(string.Empty);
    }

    [Fact(DisplayName = "A Software row that already holds the address should count as sent without a write")]
    public async Task HandleAsync_ShouldNotWrite_WhenSoftwareAlreadyHoldsTheAddress()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        await InsertSoftwareRowAsync(LegacySoftwareAddressRowFactory.Create());

        // An UPDATE would block on this and time the test out.
        await using var hold = await LegacySoftwareRowHold.AcquireAsync(
            _legacyDatabase.ConnectionString, LegacyId, TestContext.Current.CancellationToken);

        // Act
        await RunAsync(id).WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

        // Assert
        var bowler = await LoadBowlerAsync(id);
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBe(BowlerFactory.ValidWrittenAddressText);
    }

    [Theory(DisplayName = "A Software row that moved on should be left alone, without an alert")]
    [InlineData(false, TestDisplayName = "Another address")]
    [InlineData(true, TestDisplayName = "Deceased")]
    public async Task HandleAsync_ShouldMarkChangedInSoftware_WhenSoftwareMovedOn(bool deceased)
    {
        // Arrange
        var row = deceased ? OldSoftwareRow() with { Deceased = true } : OldSoftwareRow() with { Street = OtherStreet };
        var id = await SeedBowlerAsync();
        await InsertSoftwareRowAsync(row);

        // Act
        await RunAsync(id);

        // Assert
        (await ReadSoftwareRowAsync()).ShouldBe(row);
        var bowler = await LoadBowlerAsync(id);
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.ChangedInSoftware);
        bowler.LegacyAddressText.ShouldBe(OldText);
        ShouldLog(LogLevel.Warning, "Address not written: the Software's address changed for legacy bowler");
        ShouldLogNoAddress();
    }

    [Fact(DisplayName = "A bowler missing from the Software should be marked failed and reported")]
    public async Task HandleAsync_ShouldMarkFailed_WhenSoftwareRowIsMissing()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        ExpectAlert();

        // Act
        await RunAsync(id);

        // Assert
        (await LoadBowlerAsync(id)).SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Failed);
        _alerts.ShouldHaveSingleItem().Metadata!["Reason"].ShouldBe("MissingRow");
    }

    [Theory(DisplayName = "A change in the Software between the read and the write should write nothing")]
    [InlineData(false, TestDisplayName = "Changed to another address")]
    [InlineData(true, TestDisplayName = "Changed to the same address")]
    public async Task HandleAsync_ShouldNotOverwrite_WhenSoftwareChangesBeforeTheUpdate(bool toTarget)
    {
        // Arrange
        var changed = toTarget ? LegacySoftwareAddressRowFactory.Create() : OldSoftwareRow() with { Street = OtherStreet };
        var id = await SeedBowlerAsync();
        await InsertSoftwareRowAsync();
        var ct = TestContext.Current.CancellationToken;
        await using var hold = await LegacySoftwareRowHold.AcquireAsync(_legacyDatabase.ConnectionString, LegacyId, ct);

        // Act
        var run = RunAsync(id);
        await hold.WaitForBlockedWriterAsync(_legacyDatabase.Connection, ct);
        await hold.ChangeAndReleaseAsync(changed, ct);
        await run;

        // Assert
        (await ReadSoftwareRowAsync()).ShouldBe(changed);
        (await LoadBowlerAsync(id)).SoftwareAddressStatus
            .ShouldBe(toTarget ? null : SoftwareAddressStatus.ChangedInSoftware);
    }

    [Fact(DisplayName = "A website change during the save should be reloaded and the write recorded")]
    public async Task HandleAsync_ShouldReloadAndRecord_WhenTheBowlerRowMoved()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        await InsertSoftwareRowAsync();
        var conflicts = ConflictInjectingInterceptor.ForBowler(fixture.ConnectionString, id, times: 2);
        await using var db = fixture.CreateDbContext(conflicts);

        // Act
        await RunAsync(id, db);

        // Assert
        conflicts.Injected.ShouldBe(2);
        _logger.Collector.GetSnapshot()
            .Count(record => record.Level == LogLevel.Warning && record.Message.Contains("changed while saving its send state", StringComparison.Ordinal))
            .ShouldBe(2);
        var bowler = await LoadBowlerAsync(id);
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBe(BowlerFactory.ValidWrittenAddressText);
    }

    [Fact(DisplayName = "A newer website address should keep its pending status while the write is recorded")]
    public async Task HandleAsync_ShouldLeavePending_WhenTheWebsiteAddressMovedOn()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        await InsertSoftwareRowAsync();
        var newer = AddressFactory.CreateUsAddress(street: OtherStreet, coordinates: AddressFactory.ValidCoordinates);
        await using var db = fixture.CreateDbContext(new ConflictInjectingInterceptor(async ct =>
        {
            await using var other = fixture.CreateDbContext();
            var current = await other.Bowlers.SingleAsync(b => b.Id == id, ct);
            current.VerifyAddress(newer, writeBackAvailable: true, Now).IsError.ShouldBeFalse();
            await other.SaveChangesAsync(ct);
        }));

        // Act
        await RunAsync(id, db);

        // Assert
        var bowler = await LoadBowlerAsync(id);
        bowler.Address!.Street.ShouldBe(OtherStreet);
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Pending);
        bowler.LegacyAddressText.ShouldBe(BowlerFactory.ValidWrittenAddressText);
    }

    [Theory(DisplayName = "A save that keeps losing the row should fail the job, and a rerun should finish it")]
    [InlineData(false, TestDisplayName = "Recording a write")]
    [InlineData(true, TestDisplayName = "Saving a status")]
    public async Task HandleAsync_ShouldThrow_WhenEverySaveConflicts(bool changedInSoftware)
    {
        // Arrange
        var id = await SeedBowlerAsync();
        await InsertSoftwareRowAsync(changedInSoftware ? OldSoftwareRow() with { Street = OtherStreet } : null);
        var conflicts = ConflictInjectingInterceptor.ForBowler(fixture.ConnectionString, id, times: 3);
        await using var db = fixture.CreateDbContext(conflicts);

        // Act
        var exception = await Record.ExceptionAsync(() => RunAsync(id, db));
        await RunAsync(id);

        // Assert
        exception.ShouldBeOfType<DbUpdateConcurrencyException>();
        conflicts.Injected.ShouldBe(3);
        (await LoadBowlerAsync(id)).SoftwareAddressStatus
            .ShouldBe(changedInSoftware ? SoftwareAddressStatus.ChangedInSoftware : null);
    }

    [Fact(DisplayName = "A failure with retries left should rethrow only the SQL error number")]
    public async Task HandleAsync_ShouldRethrowSanitized_WhenRetriesRemain()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        _jobAttempt.SetupGet(a => a.IsFinal).Returns(false);

        // Act
        var exception = await Record.ExceptionAsync(() => RunAsync(id, settings: WrongPassword()));

        // Assert
        var failure = exception.ShouldBeOfType<LegacyAddressWriteException>();
        failure.ErrorNumber.ShouldBe(18456);
        failure.InnerException.ShouldBeNull();
        failure.Message.ShouldBe("Writing an address to the Software failed (SQL error 18456).");
        (await LoadBowlerAsync(id)).SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Pending);
        _logger.Collector.GetSnapshot().ShouldAllBe(record => record.Exception == null);
    }

    [Fact(DisplayName = "The last failure should mark the send failed, alert once and not rethrow")]
    public async Task HandleAsync_ShouldMarkFailedAndAlert_OnTheLastAttempt()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        _jobAttempt.SetupGet(a => a.IsFinal).Returns(true);
        ExpectAlert();

        // Act
        await RunAsync(id, settings: WrongPassword());

        // Assert
        var bowler = await LoadBowlerAsync(id);
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Failed);
        bowler.SoftwareAddressStatusAt.ShouldBe(Now);

        var alert = _alerts.ShouldHaveSingleItem();
        alert.Title.ShouldBe(SendBowlerAddressToSoftware.AlertTitle);
        alert.Metadata!.Keys.Order().ShouldBe(["LegacyBowlerId", "Reason", "SqlErrorNumber"]);
        alert.Metadata["Reason"].ShouldBe("Failed");
        _logger.Collector.GetSnapshot().ShouldContain(record => record.Level == LogLevel.Error);
        ShouldLogNoAddress();
    }

    [Fact(DisplayName = "The last failure should neither mark nor alert when the website's address has moved on")]
    public async Task HandleAsync_ShouldNotAlert_WhenAddressMovedOnBeforeTheLastFailure()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        var newer = AddressFactory.CreateUsAddress(street: OtherStreet, coordinates: AddressFactory.ValidCoordinates);

        // Asked after the write has failed, so the newer save lands between the failure and the mark.
        _jobAttempt.SetupGet(a => a.IsFinal).Returns(() =>
        {
            using var other = fixture.CreateDbContext();
            other.Bowlers.Single(b => b.Id == id).VerifyAddress(newer, writeBackAvailable: true, Now);
            other.SaveChanges();
            return true;
        });

        // Act: the strict notifier allows no alert.
        await RunAsync(id, settings: WrongPassword());

        // Assert
        var bowler = await LoadBowlerAsync(id);
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Pending);
        bowler.Address!.Street.ShouldBe(OtherStreet);
    }

    [Fact(DisplayName = "An alert that cannot be posted should fail the job")]
    public async Task HandleAsync_ShouldThrow_WhenTheAlertFails()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        _jobAttempt.SetupGet(a => a.IsFinal).Returns(true);
        _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("down"));

        // Act
        var exception = await Record.ExceptionAsync(() => RunAsync(id, settings: WrongPassword()));

        // Assert
        exception.ShouldBeOfType<HttpRequestException>();
    }

    [Fact(DisplayName = "A held lock should fail the job so that it runs again")]
    public async Task HandleAsync_ShouldThrow_WhenTheLockIsHeld()
    {
        // Arrange
        var id = await SeedBowlerAsync();
        _lockProvider
            .Setup(p => p.TryAcquireAsync(It.IsAny<string>(), SendBowlerAddressToSoftware.LockWait, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IDisposable?)null);

        // Act
        var exception = await Record.ExceptionAsync(() => RunAsync(id, settings: new LegacySettings()));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }
}