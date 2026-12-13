using System.Diagnostics.CodeAnalysis;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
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
using Neba.TestFactory.Legacy;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Legacy.Bowlers;

// One of the two biggest risks: an address the website sends must survive the sync that reads it back, and a stale
// save in the Software must not leave the website claiming a verified address the Software no longer holds.
[IntegrationTest]
[Component("Legacy")]
[Collection(nameof(LegacyDatabasesTestScope))]
public sealed class SoftwareAddressRoundTripTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private const int LegacyId = BowlerFactory.ValidSoftwareLegacyId;

    private static readonly DateTimeOffset Now = new(2026, 12, 3, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateTime Since = new(2026, 11, 29, 8, 0, 0, DateTimeKind.Unspecified);
    private static readonly DateTime Updated = new(2026, 12, 3, 12, 0, 0, DateTimeKind.Unspecified);

    private static readonly LegacySoftwareAddressRow OldRow =
        LegacySoftwareAddressRowFactory.Create(street: "1 Old Rd", verified: false) with { Latitude = null, Longitude = null };

    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);

    // Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.")]
    private LegacySqlServerDatabase _legacyDatabase = null!;
    private LegacyRestrictedLogin _login = null!;
    private ServiceProvider _serviceProvider = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var services = new ServiceCollection();
        services.AddFusionCache();
        _serviceProvider = services.BuildServiceProvider();

        _legacyDatabase = await legacyFixture.GetOrCreateDatabaseAsync(
            nameof(SoftwareAddressRoundTripTests), LegacySoftwareBowlersTable.CreateAsync);
        await _legacyDatabase.ResetAsync();
        _login = await LegacyRestrictedLogin.CreateAsync(_legacyDatabase, TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
        await _login.DisposeAsync();
        await fixture.ResetAsync();
    }

    private async Task<BowlerId> VerifyAndSendAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        await LegacySoftwareBowlersTable.InsertAsync(_legacyDatabase.Connection, LegacyId, OldRow, Updated);

        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(
                firstName: LegacyBowlerRowFactory.ValidFirstName, lastName: LegacyBowlerRowFactory.ValidLastName),
            legacyId: LegacyId,
            legacyAddressText: OldRow.Text);
        bowler.VerifyAddress(
            AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates), writeBackAvailable: true, Now)
            .IsError.ShouldBeFalse();
        bowler.ClearDomainEvents();

        await using (var seed = fixture.CreateDbContext())
        {
            seed.Bowlers.Add(bowler);
            await seed.SaveChangesAsync(ct);
        }

        var handle = new Mock<IDisposable>(MockBehavior.Strict);
        handle.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(p => p.TryAcquireAsync(SendBowlerAddressToSoftware.LockKey(bowler.Id), SendBowlerAddressToSoftware.LockWait, ct))
            .ReturnsAsync(handle.Object);

        await using var db = fixture.CreateDbContext();
        var sut = new SendBowlerAddressToSoftware(
            db,
            new LegacyWriteConnectionFactory(Options.Create(_login.Settings)),
            locks.Object,
            _notifier.Object,
            new Mock<IJobAttempt>(MockBehavior.Strict).Object,
            new FakeTimeProvider(Now),
            NullLogger<SendBowlerAddressToSoftware>.Instance);
        await sut.HandleAsync(new BowlerAddressSendRequested { BowlerId = bowler.Id }, ct);

        return bowler.Id;
    }

    private async Task SyncAsync()
    {
        await using var db = fixture.CreateDbContext();
        var sync = new BowlerWeeklySyncJob(
            db,
            _legacyDatabase.Connection,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            _notifier.Object,
            NullLogger<BowlerWeeklySyncJob>.Instance,
            TinTestServices.Profiles(db),
            TinTestServices.Alerts(db),
            TimeProvider.System);
        await sync.SyncAsync(Since, TestContext.Current.CancellationToken);
    }

    private async Task<Bowler> LoadBowlerAsync(BowlerId id)
    {
        await using var db = fixture.CreateDbContext();
        return await db.Bowlers.AsNoTracking().SingleAsync(b => b.Id == id, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "The weekly sync should leave an address the website sent as it is")]
    public async Task Sync_ShouldChangeNothing_AfterAnAddressWasSent()
    {
        // Arrange
        var id = await VerifyAndSendAsync();
        var sent = await LoadBowlerAsync(id);

        // Act: the strict notifier allows no alert.
        await SyncAsync();

        // Assert
        var bowler = await LoadBowlerAsync(id);
        bowler.Address.ShouldBe(sent.Address);
        bowler.Address!.Coordinates.ShouldNotBeNull();
        bowler.LegacyAddressText.ShouldBe(sent.LegacyAddressText);
        bowler.SoftwarePreviousAddressText.ShouldBe(OldRow.Text);
        bowler.SoftwareAddressStatus.ShouldBeNull();
    }

    [Fact(DisplayName = "The weekly sync should take back the old address a stale Software save restored, and alert")]
    public async Task Sync_ShouldClearVerificationAndAlert_WhenAStaleSaveRestoresTheOldAddress()
    {
        // Arrange
        var id = await VerifyAndSendAsync();
        await LegacySoftwareBowlersTable.SetAddressAsync(_legacyDatabase.Connection, LegacyId, OldRow, Updated);
        var alerts = new List<DiscordAlert>();
        _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => alerts.Add(alert))
            .Returns(Task.CompletedTask);

        // Act
        await SyncAsync();

        // Assert
        var bowler = await LoadBowlerAsync(id);
        bowler.Address!.Street.ShouldBe(OldRow.Street);
        bowler.Address.Coordinates.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBe(OldRow.Text);
        bowler.SoftwarePreviousAddressText.ShouldBeNull();
        alerts.ShouldHaveSingleItem().Metadata!.ShouldContainKey(nameof(LegacyContactProblem.OldAddressReturned));
    }
}