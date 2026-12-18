using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.CheckAllUnverifiedTins;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class CheckAllUnverifiedTinsJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<ITinMatcher> _matcher = new(MockBehavior.Strict);
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly Mock<IBackgroundJobScheduler> _scheduler = new(MockBehavior.Strict);
    private readonly Mock<ITaxFormAmountSource> _amounts = new(MockBehavior.Strict);
    private readonly FakeTimeProvider _clock = new(BowlerTaxProfileFactory.ValidAt);
    private int _sends;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<List<BowlerId>> SeedAsync()
    {
        List<Bowler> bowlers = [.. Enumerable.Range(1, 2)
            .Select(number => BowlerFactory.Create(id: BowlerId.New(), websiteId: number, legacyId: number))];

        await using var db = fixture.CreateDbContext();
        db.Bowlers.AddRange(bowlers);
        db.Set<BowlerSsn>().AddRange(
            BowlerSsnFactory.Create(bowlers[0].Id, "923456781"),
            BowlerSsnFactory.Create(bowlers[1].Id, "923456782"));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        _amounts.SetupGet(source => source.Form).Returns(TaxForm.Misc1099);
        _amounts
            .Setup(source => source.ListReportableAsync(2026, It.IsAny<CancellationToken>()))
            .ReturnsAsync([.. bowlers.Select(bowler => TaxFormAmountFactory.Create(bowler.Id, bowler.Name))]);

        return [.. bowlers.Select(bowler => bowler.Id).OrderBy(id => id.Value)];
    }

    private void Reply(TinSubmitOutcome outcome, Func<Task>? onFirst = null)
        => _matcher
            .Setup(m => m.SubmitAsync(It.IsAny<Guid>(), It.IsAny<Name>(), It.IsAny<Encrypted<BowlerPii>>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                if (Interlocked.Increment(ref _sends) == 1 && onFirst is not null)
                {
                    await onFirst();
                }

                return TinSubmitResultFactory.Create(outcome);
            });

    private void ExpectFollowUps()
    {
        _scheduler
            .Setup(s => s.Schedule(It.IsAny<RefreshPendingTinChecksJob>(), It.IsAny<TimeSpan>()))
            .Returns("job-id");
        _scheduler.Setup(s => s.AddOrUpdateRecurring(
            "tin-refresh-pending", It.IsAny<RefreshPendingTinChecksJob>(), "0 */4 * * *"));
    }

    private CheckAllUnverifiedTinsJobHandler CreateHandler(AppDbContext db, IKeyedLockProvider? locks = null)
    {
        var hasher = TestBowlerPii.CreateHasher();
        var reader = new TinSsnReader(db);
        var provider = locks ?? TinTestLocks.Granting().Object;
        var submitter = new TinCheckSubmitter(
            db, new TinProfiles(db, reader, hasher, provider), reader, _matcher.Object, hasher, _scheduler.Object, _clock,
            NullLogger<TinCheckSubmitter>.Instance);

        return new CheckAllUnverifiedTinsJobHandler(
            new TinCheckCandidates([_amounts.Object], db, _clock),
            submitter,
            _scheduler.Object,
            provider,
            _notifier.Object,
            _clock,
            NullLogger<CheckAllUnverifiedTinsJobHandler>.Instance);
    }

    // Ends a wait loop whose condition never comes true, so the test fails instead of hanging.
    private static CancellationTokenSource WaitLimit()
    {
        var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(30));

        return limit;
    }

    // The handler waits a second between sends on the fake clock, so the clock has to be moved for it.
    private async Task FinishAsync(Func<Task> start, Func<Task> meanwhile)
    {
        var run = start();
        await meanwhile();
        using var limit = WaitLimit();

        while (!run.IsCompleted)
        {
            _clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(10, limit.Token);
        }

        await run;
    }

    private async Task RunAsync(IKeyedLockProvider? locks = null)
    {
        await using var db = fixture.CreateDbContext();
        var handler = CreateHandler(db, locks);
        await FinishAsync(
            () => handler.ExecuteAsync(new CheckAllUnverifiedTinsJob(2026), TestContext.Current.CancellationToken),
            () => Task.CompletedTask);
    }

    [Fact(DisplayName = "Each candidate should be sent once, a second apart, then follow-ups scheduled")]
    public async Task ExecuteAsync_ShouldSendEachWithAPause()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync();
        Reply(TinSubmitOutcome.Accepted);
        ExpectFollowUps();
        await using var db = fixture.CreateDbContext();

        var handler = CreateHandler(db);
        var sentBeforeThePause = 0;

        // Act
        await FinishAsync(
            () => handler.ExecuteAsync(new CheckAllUnverifiedTinsJob(2026), ct),
            async () =>
            {
                using var limit = WaitLimit();

                while (Volatile.Read(ref _sends) == 0)
                {
                    await Task.Delay(10, limit.Token);
                }

                // Real time passes, the fake clock does not.
                await Task.Delay(500, ct);
                sentBeforeThePause = Volatile.Read(ref _sends);
            });

        // Assert
        sentBeforeThePause.ShouldBe(1);
        _sends.ShouldBe(2);
        _scheduler.Verify(s => s.Schedule(It.IsAny<RefreshPendingTinChecksJob>(), It.IsAny<TimeSpan>()), Times.Exactly(5));
    }

    [Fact(DisplayName = "A run that cannot get the job's lock should send nothing and try again later")]
    public async Task ExecuteAsync_ShouldReschedule_WhenAnotherRunHoldsTheLock()
    {
        // Arrange
        await SeedAsync();
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync("tin-check-all", TimeSpan.Zero, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IDisposable?)null);
        _scheduler
            .Setup(s => s.Schedule(new CheckAllUnverifiedTinsJob(2026), TimeSpan.FromMinutes(5)))
            .Returns("job-id");

        // Act
        await RunAsync(locks.Object);

        // Assert
        _matcher.Invocations.ShouldBeEmpty();
        _scheduler.Invocations.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A bowler whose request cannot be built should not stop the run")]
    public async Task ExecuteAsync_ShouldContinue_WhenOneCannotBePrepared()
    {
        // Arrange
        await SeedAsync();
        Reply(TinSubmitOutcome.NotPrepared);
        ExpectFollowUps();

        // Act
        await RunAsync();

        // Assert
        _sends.ShouldBe(2);
    }

    [Fact(DisplayName = "A bowler who became Pending after the count should be skipped")]
    public async Task ExecuteAsync_ShouldSkip_WhenPendingSinceTheCount()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var ids = await SeedAsync();
        Reply(TinSubmitOutcome.Accepted, async () =>
        {
            await using var other = fixture.CreateDbContext();
            var name = (await other.Bowlers.AsNoTracking().SingleAsync(b => b.Id == ids[1], ct)).Name;
            var hashes = await new TinSsnReader(other).ReadHashesAsync([ids[1]], ct);
            other.BowlerTaxProfiles.Add(BowlerTaxProfileFactory.CreatePending(
                ids[1], TinPairHash.Compute(TestBowlerPii.CreateHasher(), name, hashes[ids[1]]), Guid.CreateVersion7()));
            await other.SaveChangesAsync(ct);
        });
        ExpectFollowUps();

        // Act
        await RunAsync();

        // Assert
        _sends.ShouldBe(1);
    }

    [Fact(DisplayName = "No credit should alert once and stop")]
    public async Task ExecuteAsync_ShouldStopAndAlert_WhenNoCredit()
    {
        // Arrange
        await SeedAsync();
        Reply(TinSubmitOutcome.NoCredit);
        ExpectFollowUps();
        _notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await RunAsync();

        // Assert
        _sends.ShouldBe(1);
        _notifier.Invocations.ShouldHaveSingleItem();
        // What was sent before the stop still gets its follow-ups.
        _scheduler.Verify(s => s.Schedule(It.IsAny<RefreshPendingTinChecksJob>(), It.IsAny<TimeSpan>()), Times.Exactly(5));
    }

    [Theory(DisplayName = "A rate limit or an unreachable TaxBandits should fail the job")]
    [InlineData(true, TestDisplayName = "Rate limited")]
    [InlineData(false, TestDisplayName = "Not sent")]
    public async Task ExecuteAsync_ShouldThrow_WhenTaxBanditsRefuses(bool rateLimited)
    {
        // Arrange
        await SeedAsync();
        Reply(rateLimited ? TinSubmitOutcome.RateLimited : TinSubmitOutcome.NotSent);
        ExpectFollowUps();

        // Act
        var exception = await Record.ExceptionAsync(() => RunAsync());

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        _sends.ShouldBe(1);
        _scheduler.Verify(s => s.Schedule(It.IsAny<RefreshPendingTinChecksJob>(), It.IsAny<TimeSpan>()), Times.Exactly(5));
    }

    [Fact(DisplayName = "The job should name its year and never retry on its own")]
    public void Job_ShouldNameItsYearAndNotRetry()
    {
        // Arrange
        var job = new CheckAllUnverifiedTinsJob(2026);

        // Act
        var attribute = typeof(CheckAllUnverifiedTinsJob).GetCustomAttributes(typeof(NoAutomaticRetryAttribute), inherit: false);

        // Assert
        job.JobName.ShouldBe("Check unverified TINs for 2026");
        attribute.ShouldHaveSingleItem();
    }
}