using System.Diagnostics.CodeAnalysis;

using Hangfire.Common;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.Sync;
using Neba.Api.Tests.Encryption;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Legacy;
using Neba.TestFactory.TaxReporting;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Legacy;

[IntegrationTest]
[Component("Legacy")]
[Collection(nameof(LegacyDatabasesTestScope))]
public sealed class OwnedBowlerSyncTests(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    private const int LegacyId = 1;
    private readonly List<DiscordAlert> _alerts = [];
    private readonly ServiceProvider _services = BuildServices();
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "The fixture owns and disposes the database.")]
    private LegacySqlServerDatabase _legacy = null!;

    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddFusionCache();

        return services.BuildServiceProvider();
    }

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _legacy = await legacyFixture.GetOrCreateDatabaseAsync(nameof(OwnedBowlerSyncTests), LegacySoftwareBowlersTable.CreateAsync);
        await _legacy.ResetAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await fixture.ResetAsync();
    }

    private async Task<Bowler> SeedAsync(bool websiteOwned)
    {
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create(legacyId: LegacyId, name: NameFactory.Create("David", "Smith-Jones"));
        var fingerprint = TinPairHash.Compute(TestBowlerPii.CreateHasher(), bowler.Name, TestBowlerPii.Hash(SsnFactory.ValidSsn));

        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);
        db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowler.Id));
        db.BowlerTaxProfiles.Add(websiteOwned
            ? BowlerTaxProfileFactory.CreateWebsiteOwned(bowler.Id, fingerprint)
            : BowlerTaxProfileFactory.CreateFailed(bowler.Id, fingerprint));
        await db.SaveChangesAsync(ct);

        await LegacySoftwareBowlersTable.InsertAsync(_legacy.Connection, LegacyId);
        await LegacySoftwareBowlersTable.SetNameAsync(_legacy.Connection, LegacyId, "Dave", "Smyth");

        return bowler;
    }

    private async Task<BowlerTaxProfile> ReadProfileAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.BowlerTaxProfiles.AsNoTracking().Include(p => p.Differences)
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private IManualInterventionNotifier Notifier()
    {
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback((DiscordAlert alert, CancellationToken _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);

        return notifier.Object;
    }

    private async Task RunAsync(string run, IManualInterventionNotifier notifier, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        var profiles = TinTestServices.Profiles(db);
        var alerts = TinTestServices.Alerts(db, notifier);
        var cache = _services.GetRequiredService<IFusionCache>();

        if (run == "update")
        {
            await new UpdateBowlerSyncJob(
                db, _legacy.Connection, LegacyJobClientMocks.Accepting().Object, cache, notifier,
                NullLogger<UpdateBowlerSyncJob>.Instance, profiles, alerts, TimeProvider.System).SyncAsync(LegacyId, ct);

            return;
        }

        // The inserted row is stamped 2026-12-01.
        var since = run == "weeklyInWindow"
            ? new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Unspecified)
            : new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Unspecified);
        await new BowlerWeeklySyncJob(
            db, _legacy.Connection, cache, notifier, NullLogger<BowlerWeeklySyncJob>.Instance, profiles, alerts,
            TimeProvider.System).SyncAsync(since, ct);
    }

    [Theory(DisplayName = "The syncs should keep an owned name, record differences and alert once without values")]
    [InlineData("update", TestDisplayName = "One bowler")]
    [InlineData("weeklyInWindow", TestDisplayName = "Weekly, changed row")]
    [InlineData("weeklyOutside", TestDisplayName = "Weekly, unchanged row")]
    public async Task Sync_ShouldKeepOwnedName(string run)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedAsync(websiteOwned: true);

        // Act
        await RunAsync(run, Notifier(), ct);
        await RunAsync(run, Notifier(), ct);

        // Assert
        await using var db = fixture.CreateDbContext();
        var stored = await db.Bowlers.AsNoTracking().SingleAsync(ct);
        stored.Name.FirstName.ShouldBe("David");
        stored.Name.LastName.ShouldBe("Smith-Jones");
        var profile = await ReadProfileAsync();
        profile.Status.ShouldBe(TinStatus.Verified);
        profile.Differences.Select(d => d.Field).ShouldBe([OwnedField.FirstName, OwnedField.LastName], ignoreOrder: true);
        var alert = _alerts.ShouldHaveSingleItem();
        var text = string.Join(" ", alert.Metadata?.Values ?? []);
        text.ShouldContain(bowler.Id.ToString());
        text.ShouldContain("lastName");
        SsnLeakAssertions.ShouldHoldNone(alert,
            [.. SsnLeakAssertions.SecretsFor(SsnFactory.ValidSsn), "David", "Dave", "Smith-Jones", "Smyth"]);
    }

    [Fact(DisplayName = "An alert that fails to post should not hold back the SSN sync")]
    public async Task Sync_ShouldQueueSsnSync_WhenAlertFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(websiteOwned: true);
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("made-up"));
        List<Job> queued = [];
        await using var db = fixture.CreateDbContext();
        var job = new UpdateBowlerSyncJob(
            db, _legacy.Connection, LegacyJobClientMocks.Accepting(queued).Object,
            _services.GetRequiredService<IFusionCache>(), notifier.Object, NullLogger<UpdateBowlerSyncJob>.Instance,
            TinTestServices.Profiles(db), TinTestServices.Alerts(db, notifier.Object), TimeProvider.System);

        // Act
        var exception = await Record.ExceptionAsync(() => job.SyncAsync(LegacyId, ct));

        // Assert
        exception.ShouldBeOfType<HttpRequestException>();
        queued.ShouldHaveSingleItem().Type.ShouldBe(typeof(BowlerSsnSyncJob));
    }

    [Fact(DisplayName = "The weekly sync should copy nothing else from an owned row outside the window")]
    public async Task Sync_ShouldCopyNothing_WhenOwnedRowIsOutsideWindow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedAsync(websiteOwned: true);

        // Act
        await RunAsync("weeklyOutside", Notifier(), ct);

        // Assert
        await using var db = fixture.CreateDbContext();
        var stored = await db.Bowlers.AsNoTracking().SingleAsync(ct);
        stored.UsbcId.ShouldBe(bowler.UsbcId);
        stored.DateOfBirth.ShouldBe(bowler.DateOfBirth);
        stored.Name.MiddleName.ShouldBe(bowler.Name.MiddleName);
    }

    [Theory(DisplayName = "The syncs should copy a software-owned name and reset its check")]
    [InlineData("update", TestDisplayName = "One bowler")]
    [InlineData("weeklyInWindow", TestDisplayName = "Weekly")]
    public async Task Sync_ShouldResetCheck_WhenSoftwareOwnedNameChanges(string run)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(websiteOwned: false);

        // Act
        await RunAsync(run, Notifier(), ct);

        // Assert
        await using var db = fixture.CreateDbContext();
        (await db.Bowlers.AsNoTracking().SingleAsync(ct)).Name.LastName.ShouldBe("Smyth");
        var profile = await ReadProfileAsync();
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.AttemptsUsed.ShouldBe((short)1);
        _alerts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A difference alert that failed to post should be sent by the next run")]
    public async Task Sync_ShouldSendOwedAlert_AfterAFailedPost()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(websiteOwned: true);
        var failing = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        failing.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("made-up"));

        // Act
        var exception = await Record.ExceptionAsync(() => RunAsync("update", failing.Object, ct));
        await RunAsync("update", Notifier(), ct);

        // Assert
        exception.ShouldBeOfType<HttpRequestException>();
        _alerts.ShouldHaveSingleItem();
    }
}