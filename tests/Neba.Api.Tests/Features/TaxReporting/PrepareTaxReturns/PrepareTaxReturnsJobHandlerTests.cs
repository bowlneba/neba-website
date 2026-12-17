using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.PrepareTaxReturns;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class PrepareTaxReturnsJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IInformationReturnFiler> _filer = TaxFilingSeed.Filer();
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly RecordingBackgroundJobScheduler _scheduler = new();

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private PrepareTaxReturnsJobHandler Handler(AppDbContext db)
    {
        var clock = TaxFilingSeed.Clock();

        return new(db, TaxFilingSeed.Lock(), new TinSsnReader(db), _filer.Object,
            new TaxFilingAlerts(db, TinTestLocks.Granting().Object, _notifier.Object, clock,
                NullLogger<TaxFilingAlerts>.Instance),
            _scheduler, clock);
    }

    private async Task<(TaxFiling Filing, TaxReturn Row)> QueueAsync(CancellationToken ct)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var filing = TaxFilingFactory.Create();
        var row = TaxReturnFactory.Create(filing, bowlers[0].Id);
        await TaxFilingSeed.SaveAsync(fixture, [filing], [row], ct);

        return (filing, row);
    }

    private async Task RunAsync(TaxFilingId id, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        await Handler(db).ExecuteAsync(new PrepareTaxReturnsJob(id), ct);
    }

    [Fact(DisplayName = "Running the Prepare job twice should create drafts once")]
    public async Task ExecuteAsync_ShouldCreateOnce()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, row) = await QueueAsync(ct);
        _filer.Setup(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct))
            .ReturnsAsync(new FilerReply<CreatedReturn>(FilerCallOutcome.Completed,
                [new(row.Id, FilerReturnOutcome.Done, new CreatedReturn("submission-1", "record-1"))]));
        await RunAsync(filing.Id, ct);

        // Act
        await RunAsync(filing.Id, ct);

        // Assert
        _filer.Verify(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct), Times.Once);
    }

    [Fact(DisplayName = "A lost create reply should leave the row Preparing and fail the filing as unknown")]
    public async Task ExecuteAsync_ShouldKeepRow_WhenReplyLost()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        _filer.Setup(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct))
            .ReturnsAsync(new FilerReply<CreatedReturn>(FilerCallOutcome.Unknown, []));

        // Act
        await RunAsync(filing.Id, ct);

        // Assert
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldHaveSingleItem().Status.ShouldBe(TaxReturnStatus.Preparing);
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldHaveSingleItem()
            .FailureCode.ShouldBe(TaxFilingFailure.ResultUnknown);
    }

    [Fact(DisplayName = "A refused row should stay Error when the whole create call also fails")]
    public async Task ExecuteAsync_ShouldKeepRefusedRow_WhenCallFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.BowlersAsync(
            fixture, [("Ann", "Archer", "523456781", 2_500m), ("Ben", "Baker", "523456782", 2_500m)], ct);
        var filing = TaxFilingFactory.Create(returnCount: 2);
        var refused = TaxReturnFactory.Create(filing, bowlers[0].Id);
        var unsent = TaxReturnFactory.Create(
            filing, bowlers[1].Id, TaxReturnDraftInputFactory.Create(ssnHash: BowlerTaxProfileFactory.OtherSsnHash));
        await TaxFilingSeed.SaveAsync(fixture, [filing], [refused, unsent], ct);
        _filer.Setup(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct))
            .ReturnsAsync(new FilerReply<CreatedReturn>(FilerCallOutcome.NotSent,
                [new(refused.Id, FilerReturnOutcome.Refused, Error: new FilerError("SsnChanged", "TIN"))]));

        // Act
        await RunAsync(filing.Id, ct);

        // Assert
        var rows = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ToDictionary(row => row.Id);
        rows[refused.Id].Status.ShouldBe(TaxReturnStatus.Error);
        rows[refused.Id].ErrorCode.ShouldBe("SsnChanged");
        rows[unsent.Id].Status.ShouldBe(TaxReturnStatus.Discarded);
    }

    [Fact(DisplayName = "A filing already running should send nothing")]
    public async Task ExecuteAsync_ShouldSendNothing_WhenAlreadyRunning()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var filing = TaxFilingFactory.CreateRunning();
        await TaxFilingSeed.SaveAsync(fixture, [filing], [TaxReturnFactory.Create(filing, bowlers[0].Id)], ct);

        // Act
        await RunAsync(filing.Id, ct);

        // Assert (CreateAsync has no setup, so a call throws)
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldHaveSingleItem().State.ShouldBe(TaxFilingState.Running);
    }

    [Fact(DisplayName = "A row whose SSN is gone should be discarded without a create call")]
    public async Task ExecuteAsync_ShouldAbandonRowWithoutSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        await using (var db = fixture.CreateDbContext())
        {
            await db.Set<BowlerSsn>().ExecuteDeleteAsync(ct);
        }

        // Act
        await RunAsync(filing.Id, ct);

        // Assert (CreateAsync has no setup, so a call throws)
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldHaveSingleItem().Status.ShouldBe(TaxReturnStatus.Discarded);
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldHaveSingleItem().State.ShouldBe(TaxFilingState.Completed);
    }

    [Fact(DisplayName = "After one failed batch the later batches should not be sent")]
    public async Task ExecuteAsync_ShouldStopAfterFailedBatch()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        const int count = CreateReturnsRequest.MaxReturns + 1;
        var bowlers = await TaxFilingSeed.BowlersAsync(
            fixture,
            [.. Enumerable.Range(0, count).Select(i => ("Ann", "Archer", $"523{i:000000}", 2_500m))],
            ct);
        var filing = TaxFilingFactory.Create(returnCount: count);
        var rows = bowlers.Select((bowler, i) => TaxReturnFactory.Create(
            filing, bowler.Id, TaxReturnDraftInputFactory.Create(ssnHash: $"{i:000}{new string('h', 40)}="))).ToList();
        await TaxFilingSeed.SaveAsync(fixture, [filing], rows, ct);
        _filer.Setup(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct))
            .ReturnsAsync(new FilerReply<CreatedReturn>(FilerCallOutcome.NoCredit, []));

        // Act
        await RunAsync(filing.Id, ct);

        // Assert
        _filer.Verify(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct), Times.Once);
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldAllBe(row => row.Status == TaxReturnStatus.Discarded);
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldHaveSingleItem()
            .FailureCode.ShouldBe(TaxFilingFailure.NoCredit);
    }

    [Fact(DisplayName = "A taken lock should put the job back in the queue and send nothing")]
    public async Task ExecuteAsync_ShouldRescheduleWhenLocked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync(It.IsAny<string>(), FilingLock.JobWait, ct))
            .ReturnsAsync((IDisposable?)null);
        await using var db = fixture.CreateDbContext();
        var handler = new PrepareTaxReturnsJobHandler(
            db, new FilingLock(locks.Object), new TinSsnReader(db), _filer.Object,
            new TaxFilingAlerts(db, TinTestLocks.Granting().Object, _notifier.Object, TaxFilingSeed.Clock(),
                NullLogger<TaxFilingAlerts>.Instance),
            _scheduler, TaxFilingSeed.Clock());

        // Act
        await handler.ExecuteAsync(new PrepareTaxReturnsJob(filing.Id), ct);

        // Assert
        _scheduler.Scheduled.ShouldHaveSingleItem().Delay.ShouldBe(TimeSpan.FromMinutes(1));
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldHaveSingleItem().State.ShouldBe(TaxFilingState.Queued);
    }

    [Fact(DisplayName = "A completed create reply that leaves a return out should fail the filing as unknown")]
    public async Task ExecuteAsync_ShouldFailAsUnknown_WhenReplyLeavesReturnOut()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        _filer.Setup(f => f.CreateAsync(It.IsAny<CreateReturnsRequest>(), ct))
            .ReturnsAsync(new FilerReply<CreatedReturn>(FilerCallOutcome.Completed, []));

        // Act
        await RunAsync(filing.Id, ct);

        // Assert
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldHaveSingleItem().Status.ShouldBe(TaxReturnStatus.Preparing);
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldHaveSingleItem()
            .FailureCode.ShouldBe(TaxFilingFailure.ResultUnknown);
    }
}
