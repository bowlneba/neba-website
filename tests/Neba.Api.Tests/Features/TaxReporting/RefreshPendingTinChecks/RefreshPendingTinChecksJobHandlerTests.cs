using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.RefreshPendingTinChecks;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class RefreshPendingTinChecksJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<ITinMatcher> _matcher = new(MockBehavior.Strict);
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly FakeLogger<RefreshPendingTinChecksJobHandler> _logger = new();
    private readonly Mock<IBackgroundJobScheduler> _scheduler = new(MockBehavior.Strict);
    private readonly FakeTimeProvider _clock = new(BowlerTaxProfileFactory.ValidAt);
    private readonly List<DiscordAlert> _alerts = [];

    public async ValueTask InitializeAsync()
    {
        _scheduler.Setup(s => s.AddOrUpdateRecurring(
            "tin-refresh-pending", It.IsAny<RefreshPendingTinChecksJob>(), "0 */4 * * *"));
        _scheduler.Setup(s => s.RemoveRecurring("tin-refresh-pending"));
        await fixture.ResetAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static TinFingerprint Fingerprint(Bowler bowler)
        => TinPairHash.Compute(TestBowlerPii.CreateHasher(), bowler.Name, TestBowlerPii.Hash(SsnFactory.ValidSsn));

    private async Task<Bowler> SeedAsync(Func<Bowler, BowlerTaxProfile> profile, bool withSsn = true, int number = 1)
    {
        var bowler = BowlerFactory.Create(id: BowlerId.New(), legacyId: number, websiteId: number);
        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);

        if (withSsn)
        {
            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowler.Id));
        }

        db.BowlerTaxProfiles.Add(profile(bowler));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    private Task<Bowler> SeedPendingAsync(bool submitted = true)
        => SeedAsync(bowler => BowlerTaxProfileFactory.CreatePending(bowler.Id, Fingerprint(bowler), submitted: submitted));

    private async Task<BowlerTaxProfile> ReadProfileAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.BowlerTaxProfiles.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
    }

    private void Status(TinLookupOutcome outcome = TinLookupOutcome.Found, TinAnswer answer = TinAnswer.Pending)
        => _matcher
            .Setup(m => m.GetStatusAsync(
                BowlerTaxProfileFactory.ValidSubmissionId, BowlerTaxProfileFactory.ValidRecordId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TinStatusResultFactory.Create(outcome, answer));

    private void Lookup(TinLookupOutcome outcome, TinAnswer answer = TinAnswer.Pending)
        => _matcher
            .Setup(m => m.FindAsync(
                BowlerTaxProfileFactory.ValidRequestId, new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 2),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(TinLookupResultFactory.Create(outcome, answer));

    private void RecordAlerts()
        => _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback((DiscordAlert alert, CancellationToken _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);

    private async Task RunAsync(IKeyedLockProvider? locks = null)
    {
        await using var db = fixture.CreateDbContext();
        var provider = locks ?? TinTestLocks.Granting().Object;
        var handler = new RefreshPendingTinChecksJobHandler(
            db,
            new TinProfiles(db, new TinSsnReader(db), TestBowlerPii.CreateHasher(), provider),
            _matcher.Object,
            TinTestServices.Alerts(db, _notifier.Object),
            provider,
            _notifier.Object,
            _scheduler.Object,
            _clock,
            _logger);

        await handler.ExecuteAsync(new RefreshPendingTinChecksJob(), TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "A check still waiting should keep the recurring look on")]
    public async Task ExecuteAsync_ShouldKeepWatching_WhenACheckIsStillWaiting()
    {
        // Arrange
        await SeedPendingAsync();
        Status();

        // Act
        await RunAsync();

        // Assert
        _scheduler.Verify(s => s.AddOrUpdateRecurring(
            "tin-refresh-pending", It.IsAny<RefreshPendingTinChecksJob>(), "0 */4 * * *"), Times.Once);
        _scheduler.Verify(s => s.RemoveRecurring(It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "No waiting check should turn the recurring look off")]
    public async Task ExecuteAsync_ShouldStopWatching_WhenNothingIsWaiting()
    {
        // Arrange: no profiles.

        // Act
        await RunAsync();

        // Assert
        _scheduler.Verify(s => s.RemoveRecurring("tin-refresh-pending"), Times.Once);
    }

    [Fact(DisplayName = "A run that cannot get the job's lock should do nothing")]
    public async Task ExecuteAsync_ShouldDoNothing_WhenAnotherRunHoldsTheLock()
    {
        // Arrange
        await SeedPendingAsync();
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync("tin-refresh-pending", TimeSpan.Zero, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IDisposable?)null);

        // Act
        await RunAsync(locks.Object);

        // Assert
        _matcher.Invocations.ShouldBeEmpty();
    }

    [Theory(DisplayName = "An answer should settle a waiting check")]
    [InlineData(true, "Verified", TestDisplayName = "Matched")]
    [InlineData(false, "Failed", TestDisplayName = "Not matched")]
    public async Task ExecuteAsync_ShouldApplyAnswer(bool matched, string status)
    {
        // Arrange
        await SeedPendingAsync();
        Status(answer: matched ? TinAnswer.Matched : TinAnswer.NotMatched);

        // Act
        await RunAsync();

        // Assert
        (await ReadProfileAsync()).Status.ToString().ShouldBe(status, StringCompareShould.IgnoreCase);
    }

    [Fact(DisplayName = "A pair changed since the check should be reset without asking TaxBandits")]
    public async Task ExecuteAsync_ShouldReset_WhenPairChanged()
    {
        // Arrange
        await SeedAsync(bowler => BowlerTaxProfileFactory.CreateFailed(bowler.Id));

        // Act
        await RunAsync();

        // Assert
        (await ReadProfileAsync()).Status.ShouldBe(TinStatus.Unverified);
    }

    [Fact(DisplayName = "A pair that changed and was checked again before the lock should not be reset")]
    public async Task ExecuteAsync_ShouldKeepNewerCheck_WhenPairChangedAgainBeforeTheLock()
    {
        // Arrange: the stored pair is stale. While the job waits for the lock, staff rename and verify the bowler.
        var bowler = await SeedAsync(b => BowlerTaxProfileFactory.CreateFailed(b.Id));
        var locks = TinTestLocks.Granting();
        locks.Setup(l => l.TryAcquireAsync(
                TinProfiles.LockKey(bowler.Id), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(async (string _, TimeSpan _, CancellationToken ct) =>
            {
                await using var db = fixture.CreateDbContext();
                var stored = await db.Bowlers.SingleAsync(ct);
                stored.ChangeLegalName(NameFactory.Create("David", "Renamed"));
                db.Entry(stored).State = EntityState.Modified;
                var profile = await db.BowlerTaxProfiles.SingleAsync(ct);
                db.Remove(profile);
                await db.SaveChangesAsync(ct);
                db.BowlerTaxProfiles.Add(BowlerTaxProfileFactory.CreateWebsiteOwned(stored.Id, Fingerprint(stored)));
                await db.SaveChangesAsync(ct);

                return Mock.Of<IDisposable>();
            });

        // Act
        await RunAsync(locks.Object);

        // Assert
        (await ReadProfileAsync()).Status.ShouldBe(TinStatus.Verified);
    }

    [Fact(DisplayName = "A send under five minutes old should not be looked for")]
    public async Task ExecuteAsync_ShouldWait_WhenSendMayStillRun()
    {
        // Arrange
        await SeedPendingAsync(submitted: false);
        _clock.Advance(TimeSpan.FromMinutes(4));

        // Act
        await RunAsync();

        // Assert
        _matcher.Invocations.ShouldBeEmpty();
        (await ReadProfileAsync()).Status.ShouldBe(TinStatus.Pending);
    }

    [Fact(DisplayName = "A lost request that is found should record its ids and answer")]
    public async Task ExecuteAsync_ShouldRecordIds_WhenLostRequestFound()
    {
        // Arrange
        await SeedPendingAsync(submitted: false);
        _clock.Advance(TimeSpan.FromMinutes(6));
        Lookup(TinLookupOutcome.Found, TinAnswer.Matched);

        // Act
        await RunAsync();

        // Assert
        var profile = await ReadProfileAsync();
        profile.Status.ShouldBe(TinStatus.Verified);
        profile.SubmissionId.ShouldBe(BowlerTaxProfileFactory.ValidSubmissionId);
    }

    [Fact(DisplayName = "A request TaxBandits never got should return the try after 24 hours, not before")]
    public async Task ExecuteAsync_ShouldReturnTry_WhenNotFoundForADay()
    {
        // Arrange
        await SeedPendingAsync(submitted: false);
        Lookup(TinLookupOutcome.NotFound);
        _clock.Advance(TimeSpan.FromHours(1));

        // Act
        await RunAsync();
        var waiting = await ReadProfileAsync();
        _clock.Advance(TimeSpan.FromHours(24));
        await RunAsync();
        var returned = await ReadProfileAsync();

        // Assert
        waiting.Status.ShouldBe(TinStatus.Pending);
        waiting.AttemptsUsed.ShouldBe((short)1);
        returned.Status.ShouldBe(TinStatus.Unverified);
        returned.AttemptsUsed.ShouldBe((short)0);
        returned.LastErrorCode.ShouldBe(TinCheckCodes.NotReceived);
    }

    [Fact(DisplayName = "An unreachable TaxBandits should never return the try, and an overdue check alerts once")]
    public async Task ExecuteAsync_ShouldAlertOnce_WhenOverdue()
    {
        // Arrange
        await SeedPendingAsync(submitted: false);
        Lookup(TinLookupOutcome.Unavailable);
        RecordAlerts();
        _clock.Advance(TimeSpan.FromHours(25));

        // Act
        await RunAsync();
        await RunAsync();

        // Assert
        var profile = await ReadProfileAsync();
        profile.Status.ShouldBe(TinStatus.Pending);
        profile.AttemptsUsed.ShouldBe((short)1);
        _alerts.ShouldHaveSingleItem().Metadata.ShouldNotBeNull()["Reason"].ShouldBe(TinCheckCodes.Overdue);
    }

    [Fact(DisplayName = "A status we do not know should alert, and a failed post is sent by the next run")]
    public async Task ExecuteAsync_ShouldAlertAgain_WhenPostFailed()
    {
        // Arrange
        await SeedPendingAsync();
        Status(answer: TinAnswer.Unrecognized);
        _notifier
            .SetupSequence(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("made-up"))
            .Returns(Task.CompletedTask);

        // Act
        await RunAsync();
        var afterFailure = await ReadProfileAsync();
        await RunAsync();

        // Assert
        afterFailure.LastErrorCode.ShouldBeNull();
        (await ReadProfileAsync()).LastErrorCode.ShouldBe(TinCheckCodes.UnknownStatus);
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Error);
    }

    [Fact(DisplayName = "One bowler's failure should be logged and the next still refreshed")]
    public async Task ExecuteAsync_ShouldContinue_WhenOneBowlerFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedPendingAsync();
        await SeedAsync(
            bowler =>
            {
                var fingerprint = new TinFingerprint(BowlerTaxProfileFactory.OtherPairHash, BowlerTaxProfileFactory.OtherSsnHash);
                var profile = BowlerTaxProfileFactory.CreatePending(
                    bowler.Id, fingerprint, Guid.CreateVersion7(), submitted: false);
                profile.RecordSubmission(profile.RequestId!.Value, "submission-2", "record-2");

                return profile;
            },
            withSsn: false,
            number: 2);
        Status(answer: TinAnswer.NotMatched);
        _matcher
            .Setup(m => m.GetStatusAsync("submission-2", "record-2", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("made-up"));

        // Act
        await RunAsync();

        // Assert
        await using var db = fixture.CreateDbContext();
        var statuses = await db.BowlerTaxProfiles.Select(p => p.Status).ToListAsync(ct);
        statuses.ShouldBe([TinStatus.Failed, TinStatus.Pending], ignoreOrder: true);
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Error);
    }

    [Fact(DisplayName = "Difference alerts still owed should be sent")]
    public async Task ExecuteAsync_ShouldSendOwedDifferenceAlerts()
    {
        // Arrange
        await SeedAsync(bowler =>
        {
            var profile = BowlerTaxProfileFactory.CreateWebsiteOwned(bowler.Id, Fingerprint(bowler));
            profile.RecordDifference(OwnedField.LastName, BowlerTaxProfileFactory.ValidAt);

            return profile;
        });
        RecordAlerts();

        // Act
        await RunAsync();

        // Assert
        _alerts.ShouldHaveSingleItem();
    }
}