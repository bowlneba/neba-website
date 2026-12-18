using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.OrderRequiredMail;
using Neba.Api.Tests.TaxBandits;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.FileTaxReturns;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class FileTaxReturnsJobHandlerTests(AppDbContextFixture fixture)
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

    private FileTaxReturnsJobHandler Handler(AppDbContext db, IInformationReturnFiler? filer = null,
        TimeProvider? time = null)
    {
        var clock = time ?? TaxFilingSeed.Clock();
        var sender = filer ?? _filer.Object;

        return new(db, TaxFilingSeed.Lock(), TaxFilingSeed.Reader(db, sender),
            TaxFilingSeed.Readiness(db), sender,
            new TaxFilingAlerts(db, TinTestLocks.Granting().Object, _notifier.Object, clock,
                NullLogger<TaxFilingAlerts>.Instance),
            _scheduler, clock);
    }

    // Drafts stamped with a queued File filing, as the request leaves them.
    private async Task<(TaxFilingId Filing, TaxReturnId Row)> QueueAsync(CancellationToken ct)
    {
        var ids = await TaxFilingSeed.DraftsAsync(fixture, await TaxFilingSeed.OneBowlerAsync(fixture, ct), ct);
        await using var db = fixture.CreateDbContext();
        var draft = await db.FindTaxReturnAsync(ids[0], ct);
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        db.TaxFilings.Add(file);
        draft!.StampForFiling(file);
        await db.SaveChangesAsync(ct);

        return (file.Id, ids[0]);
    }

    private async Task RunAsync(TaxFilingId id, CancellationToken ct, IInformationReturnFiler? filer = null)
    {
        await using var db = fixture.CreateDbContext();
        await Handler(db, filer).ExecuteAsync(new FileTaxReturnsJob(id), ct);
    }

    private void Transmits(FilerReply<FilerDone> reply)
        => _filer.Setup(f => f.TransmitAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(reply);

    private async Task<(TaxReturn Row, TaxFiling File)> ReadAsync(CancellationToken ct)
        => ((await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single(),
            (await TaxFilingSeed.FilingsAsync(fixture, ct)).Single(f => f.Kind == TaxFilingKind.File));

    [Fact(DisplayName = "Running the File job twice should transmit once")]
    public async Task ExecuteAsync_ShouldTransmitOnce()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, row) = await QueueAsync(ct);
        Transmits(new(FilerCallOutcome.Completed, [new(row, FilerReturnOutcome.Done, new FilerDone())]));
        await RunAsync(filing, ct);

        // Act
        await RunAsync(filing, ct);

        // Assert
        _filer.Verify(
            f => f.TransmitAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()),
            Times.Once);
        (await ReadAsync(ct)).Row.Status.ShouldBe(TaxReturnStatus.Filed);
    }

    [Theory(DisplayName = "The File job should schedule the mail order only from January 25")]
    [InlineData(24, 0, TestDisplayName = "January 24")]
    [InlineData(25, 3, TestDisplayName = "January 25")]
    public async Task ExecuteAsync_ShouldScheduleMailAfterThe25th(int day, int scheduled)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, row) = await QueueAsync(ct);
        Transmits(new(FilerCallOutcome.Completed, [new(row, FilerReturnOutcome.Done, new FilerDone())]));
        var time = new FakeTimeProvider(new DateTimeOffset(2027, 1, day, 15, 0, 0, TimeSpan.Zero));
        await using var db = fixture.CreateDbContext();

        // Act
        await Handler(db, time: time).ExecuteAsync(new FileTaxReturnsJob(filing), ct);

        // Assert
        _scheduler.Scheduled.Count(job => job.Job is OrderRequiredMailJob).ShouldBe(scheduled);
    }

    [Theory(DisplayName = "The File job should leave a row Filing when the result is unknown, and Prepared when nothing was sent")]
    [InlineData("Unknown", "Filing", "ResultUnknown", TestDisplayName = "Unknown")]
    [InlineData("NotSent", "Prepared", "NotSent", TestDisplayName = "Not sent")]
    [InlineData("NoCredit", "Prepared", "NoCredit", TestDisplayName = "No credit")]
    [InlineData("RateLimited", "Prepared", "RateLimited", TestDisplayName = "Rate limited")]
    public async Task ExecuteAsync_ShouldSettleByOutcome(string outcome, string status, string failure)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        Transmits(new(Enum.Parse<FilerCallOutcome>(outcome), []));

        // Act
        await RunAsync(filing, ct);

        // Assert
        var (row, file) = await ReadAsync(ct);
        row.Status.Name.ShouldBe(status, StringCompareShould.IgnoreCase);
        file.FailureCode!.Name.ShouldBe(failure, StringCompareShould.IgnoreCase);
    }

    [Fact(DisplayName = "A refused row should stay Error when the whole transmit call also fails")]
    public async Task ExecuteAsync_ShouldKeepRefusedRow_WhenCallFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, row) = await QueueAsync(ct);
        Transmits(new(FilerCallOutcome.NoCredit,
            [new(row, FilerReturnOutcome.Refused, Error: new FilerError("F00-000001", "TIN"))]));

        // Act
        await RunAsync(filing, ct);

        // Assert
        var (saved, file) = await ReadAsync(ct);
        saved.Status.ShouldBe(TaxReturnStatus.Error);
        file.FailureCode.ShouldBe(TaxFilingFailure.NoCredit);
    }

    [Fact(DisplayName = "A lost transmit reply should send once and leave the row Filing")]
    public async Task ExecuteAsync_ShouldNotResend_WhenReplyIsLost()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        using var server = new TaxBanditsServer();
        server.Token().Transmit(200, "{}");
        await using var harness = new TaxBanditsHarness(server, filingHandler: new LostReplyHandler("/transmit"));
        await RunAsync(filing, ct, harness.Filer);

        // Act
        await RunAsync(filing, ct, harness.Filer);

        // Assert
        server.RequestsTo("/transmit").Count.ShouldBe(1);
        (await ReadAsync(ct)).Row.Status.ShouldBe(TaxReturnStatus.Filing);
    }

    [Fact(DisplayName = "The File job should send nothing for a 1099-NEC when pay was reopened after Prepare")]
    public async Task ExecuteAsync_ShouldSendNothing_WhenPayReopened()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await TaxFilingSeed.PayAsync(fixture, bowlers[0].Id, 2_500m, ct);
        var ids = await TaxFilingSeed.DraftsAsync(fixture, bowlers, ct, TaxForm.Nec1099);
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File, form: TaxForm.Nec1099);
        await using (var queue = fixture.CreateDbContext())
        {
            var draft = await queue.FindTaxReturnAsync(ids[0], ct);
            queue.TaxFilings.Add(file);
            draft!.StampForFiling(file);
            await queue.SaveChangesAsync(ct);
            await queue.TaxPayYears.ExecuteDeleteAsync(ct);
        }

        // Act
        await RunAsync(file.Id, ct);

        // Assert (TransmitAsync has no setup, so a call throws)
        var (row, filing) = await ReadAsync(ct);
        row.Status.ShouldBe(TaxReturnStatus.Prepared);
        filing.FailureCode.ShouldBe(TaxFilingFailure.OutOfDate);
    }

    [Fact(DisplayName = "The File job should send nothing when a draft is out of date")]
    public async Task ExecuteAsync_ShouldSendNothing_WhenOutOfDate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        await using (var change = fixture.CreateDbContext())
        {
            await change.Database.ExecuteSqlRawAsync("UPDATE app.tournament_results SET prize_money = 2600", ct);
        }

        // Act
        await RunAsync(filing, ct);

        // Assert (TransmitAsync has no setup, so a call throws)
        var (row, file) = await ReadAsync(ct);
        row.Status.ShouldBe(TaxReturnStatus.Prepared);
        file.FailureCode.ShouldBe(TaxFilingFailure.OutOfDate);
    }

    [Fact(DisplayName = "A completed transmit reply that leaves a return out should fail the filing as unknown")]
    public async Task ExecuteAsync_ShouldFailAsUnknown_WhenReplyLeavesReturnOut()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (filing, _) = await QueueAsync(ct);
        Transmits(new(FilerCallOutcome.Completed, []));

        // Act
        await RunAsync(filing, ct);

        // Assert
        var (row, file) = await ReadAsync(ct);
        row.Status.ShouldBe(TaxReturnStatus.Filing);
        file.State.ShouldBe(TaxFilingState.Failed);
        file.FailureCode.ShouldBe(TaxFilingFailure.ResultUnknown);
    }
}