using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxFilingAlertsGuardTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private TaxFilingAlerts Alerts(AppDbContext db, IKeyedLockProvider? locks = null)
        => new(db, locks ?? TinTestLocks.Granting().Object, _notifier.Object, TaxFilingSeed.Clock(),
            NullLogger<TaxFilingAlerts>.Instance);

    // A send found unsent after a day: Prepared again, with a Reset alert owed.
    private async Task<TaxReturnId> ResetRowAsync(CancellationToken ct)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        prepare.MarkAlerted(TaxFilingSeed.Now);
        file.MarkAlerted(TaxFilingSeed.Now);
        var row = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id);
        row.ReturnToPrepared(TaxFilingSeed.Now.AddDays(1));
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        return row.Id;
    }

    [Fact(DisplayName = "A Reset alert whose post failed should be sent again")]
    public async Task SendOwedAsync_ShouldResendReset()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await ResetRowAsync(ct);
        _notifier.SetupSequence(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), ct))
            .ThrowsAsync(new HttpRequestException("down"))
            .Returns(Task.CompletedTask);
        await using var first = fixture.CreateDbContext();
        await Alerts(first).SendOwedAsync(ct);
        await using var second = fixture.CreateDbContext();

        // Act
        await Alerts(second).SendOwedAsync(ct);

        // Assert
        _notifier.Verify(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), ct), Times.Exactly(2));
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single().ResetAlertedAtUtc.ShouldNotBeNull();
    }

    [Fact(DisplayName = "An alert another job already stamped should not be posted again")]
    public async Task SendReturnAlertAsync_ShouldReloadUnderTheLock()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await ResetRowAsync(ct);
        await using var mine = fixture.CreateDbContext();
        var stale = (await mine.FindTaxReturnAsync(id, ct))!;
        await using (var other = fixture.CreateDbContext())
        {
            (await other.FindTaxReturnAsync(id, ct))!.MarkAlerted(TaxReturnAlert.Stuck, TaxFilingSeed.Now);
            await other.SaveChangesAsync(ct);
        }

        // Act
        await Alerts(mine).SendReturnAlertAsync(TaxReturnAlert.Stuck, [stale], "title", "body", ct);

        // Assert (NotifyAsync has no setup, so a post would throw inside TryPostAsync and still count)
        _notifier.Verify(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "A return alert should wait for a later run when the alerts lock is taken")]
    public async Task SendReturnAlertAsync_ShouldSkip_WhenLocked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await ResetRowAsync(ct);
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync("tax-filing-alerts", It.IsAny<TimeSpan>(), ct))
            .ReturnsAsync((IDisposable?)null);
        await using var db = fixture.CreateDbContext();
        var row = (await db.FindTaxReturnAsync(id, ct))!;

        // Act
        await Alerts(db, locks.Object).SendReturnAlertAsync(TaxReturnAlert.Stuck, [row], "title", "body", ct);

        // Assert
        _notifier.Verify(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()), Times.Never);
        row.IsAlerted(TaxReturnAlert.Stuck).ShouldBeFalse();
    }
}
