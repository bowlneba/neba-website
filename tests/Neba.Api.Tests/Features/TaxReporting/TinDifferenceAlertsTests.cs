using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TinDifferenceAlertsTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly List<DiscordAlert> _alerts = [];

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<List<BowlerId>> SeedDifferencesAsync(int bowlers)
    {
        await using var db = fixture.CreateDbContext();
        List<BowlerId> ids = [];

        foreach (var index in Enumerable.Range(1, bowlers))
        {
            var bowler = BowlerFactory.Create(id: BowlerId.New(), legacyId: index, websiteId: index);
            // The request id and the SSN hash are unique columns.
            var fingerprint = new TinFingerprint(BowlerTaxProfileFactory.ValidPairHash, $"made-up-ssn-hash-{index}");
            var profile = BowlerTaxProfileFactory.CreateWebsiteOwned(bowler.Id, fingerprint, Guid.CreateVersion7());
            profile.RecordDifference(OwnedField.LastName, BowlerTaxProfileFactory.ValidAt);
            profile.RecordDifference(OwnedField.FirstName, BowlerTaxProfileFactory.ValidAt);
            db.Bowlers.Add(bowler);
            db.BowlerTaxProfiles.Add(profile);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            db.ChangeTracker.Clear();
            ids.Add(bowler.Id);
        }

        return ids;
    }

    private Mock<IManualInterventionNotifier> Recording()
    {
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback((DiscordAlert alert, CancellationToken _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);

        return notifier;
    }

    private async Task<int> CountOwedAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.Set<BowlerTaxDifference>()
            .CountAsync(difference => difference.AlertedAtUtc == null, TestContext.Current.CancellationToken);
    }

    private async Task SendAsync(IManualInterventionNotifier notifier)
    {
        await using var db = fixture.CreateDbContext();
        await TinTestServices.Alerts(db, notifier).SendOwedAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Each alert should hold up to ten bowlers, then be stamped")]
    public async Task SendOwedAsync_ShouldBatchAndStamp()
    {
        // Arrange
        var ids = await SeedDifferencesAsync(11);
        var notifier = Recording().Object;

        // Act
        await SendAsync(notifier);
        await SendAsync(notifier);

        // Assert
        _alerts.Count.ShouldBe(2);
        var text = string.Join("\n", _alerts.Select(alert => alert.Metadata!["Bowlers"]));
        ids.ShouldAllBe(id => text.Contains($"{id}: firstName, lastName", StringComparison.Ordinal));
        (await CountOwedAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "A failed post should stamp nothing, so the next run sends it")]
    public async Task SendOwedAsync_ShouldStampNothing_WhenPostFails()
    {
        // Arrange
        await SeedDifferencesAsync(1);
        var failing = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        failing.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("made-up"));

        // Act
        var exception = await Record.ExceptionAsync(() => SendAsync(failing.Object));
        var owedAfterFailure = await CountOwedAsync();
        await SendAsync(Recording().Object);

        // Assert
        exception.ShouldBeOfType<HttpRequestException>();
        owedAfterFailure.ShouldBe(2);
        _alerts.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "Nothing owed should send nothing")]
    public async Task SendOwedAsync_ShouldSendNothing_WhenNothingOwed()
    {
        // Arrange
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);

        // Act
        var exception = await Record.ExceptionAsync(() => SendAsync(notifier.Object));

        // Assert
        exception.ShouldBeNull();
    }

    [Fact(DisplayName = "A refused lock should send nothing and leave the alert owed")]
    public async Task SendOwedAsync_ShouldSendNothing_WhenLockRefused()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedDifferencesAsync(1);
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync("tin-difference-alerts", It.IsAny<TimeSpan>(), ct))
            .ReturnsAsync((IDisposable?)null);
        await using AppDbContext db = fixture.CreateDbContext();
        var alerts = new TinDifferenceAlerts(
            db, locks.Object, new Mock<IManualInterventionNotifier>(MockBehavior.Strict).Object, TimeProvider.System);

        // Act
        await alerts.SendOwedAsync(ct);

        // Assert
        (await CountOwedAsync()).ShouldBe(2);
    }
}
