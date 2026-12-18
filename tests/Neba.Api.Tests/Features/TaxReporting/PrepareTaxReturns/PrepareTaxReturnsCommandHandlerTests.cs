using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Moq;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.PrepareTaxReturns;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class PrepareTaxReturnsCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly RecordingBackgroundJobScheduler _scheduler = new();
    private readonly Mock<IInformationReturnFiler> _filer = TaxFilingSeed.Filer();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private readonly RecordingTaxFilingAuditLog _audit = new();

    private PrepareTaxReturnsCommandHandler Handler(
        AppDbContext db, FilingLock? filingLock = null, IBackgroundJobScheduler? scheduler = null)
        => new(db, filingLock ?? TaxFilingSeed.Lock(),
            new FilingActorReader(new StubStoredSessionReader
            {
                Record = StoredRefreshTokenFactory.Create(twoFactorCodeAcceptedAt: TaxFilingSeed.Now),
            }),
            TaxFilingSeed.Reader(db, _filer.Object),
            TaxFilingSeed.Readiness(db),
            new VendorDraftChecker(_filer.Object), _filer.Object,
            _audit, scheduler ?? _scheduler, TaxFilingSeed.Clock());

    private static PrepareTaxReturnsCommand Command()
        => new()
        {
            Form = TaxForm.Misc1099,
            TaxYear = TaxFilingSeed.Year,
            OverrideReasons = new Dictionary<BowlerId, string>(),
            Caller = new FilingCaller(Ulid.NewUlid(), "staff@example.com"),
        };

    [Fact(DisplayName = "Prepare should not draft a bowler who already has a live return")]
    public async Task HandleAsync_ShouldSkipLiveReturn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await TaxFilingSeed.DraftsAsync(fixture, await TaxFilingSeed.OneBowlerAsync(fixture, ct), ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.NothingToPrepare);
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Count.ShouldBe(1);
        _scheduler.Enqueued.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A 1099-NEC Prepare should be refused until the year's pay is marked complete")]
    public async Task HandleAsync_ShouldRefuseNec_WhenPayNotComplete()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await TaxFilingSeed.PayAsync(fixture, bowlers[0].Id, 2_500m, ct, complete: false);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command() with { Form = TaxForm.Nec1099 }, ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.NotReady);
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldBeEmpty();
    }

    [Fact(DisplayName = "A queued 1099-MISC Prepare should not block a 1099-NEC Prepare")]
    public async Task HandleAsync_ShouldPrepareBothForms()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await TaxFilingSeed.PayAsync(fixture, bowlers[0].Id, 2_500m, ct);
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        await Handler(first).HandleAsync(Command(), ct);

        // Act
        var result = await Handler(second).HandleAsync(Command() with { Form = TaxForm.Nec1099 }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).Select(filing => filing.Form)
            .ShouldBe([TaxForm.Misc1099, TaxForm.Nec1099], ignoreOrder: true);
    }

    [Fact(DisplayName = "A second Prepare should be refused while the first is queued")]
    public async Task HandleAsync_ShouldRefuseSecondPrepare()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        await Handler(first).HandleAsync(Command(), ct);

        // Act
        var result = await Handler(second).HandleAsync(Command(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.Running);
        _scheduler.Enqueued.OfType<PrepareTaxReturnsJob>().Count().ShouldBe(1);
    }

    [Theory(DisplayName = "Prepare should not delete or replace a refused draft the vendor says was sent or cannot confirm")]
    [InlineData(true, TestDisplayName = "Vendor says sent")]
    [InlineData(false, TestDisplayName = "Vendor does not answer")]
    public async Task HandleAsync_ShouldKeepRow_WhenNotConfirmedDraft(bool sent)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var row = TaxReturnFactory.CreatePrepared(prepare, bowlers[0].Id);
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        row.StampForFiling(file);
        row.MarkFiling(file.Id, TaxFilingSeed.Now);
        row.RefuseTransmit("F00-000001", "TIN", TaxFilingSeed.Now);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        _filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), ct))
            .ReturnsAsync(sent
                ? new FilerReply<VendorReturnStatus>(FilerCallOutcome.Completed,
                    [new(row.Id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Transmitted))])
                : new FilerReply<VendorReturnStatus>(FilerCallOutcome.Unknown, []));
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(), ct);

        // Assert (DeleteAsync has no setup, so a delete throws)
        result.FirstError.ShouldBe(TaxFilingRequestErrors.NothingToPrepare);
        var saved = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldHaveSingleItem();
        saved.Status.ShouldBe(sent ? TaxReturnStatus.Filed : TaxReturnStatus.Error);
        _scheduler.Enqueued.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Prepare should refuse when not configured, too early, not ready or locked")]
    [InlineData("configured", TestDisplayName = "Not configured")]
    [InlineData("early", TestDisplayName = "Too early")]
    [InlineData("ready", TestDisplayName = "Not ready")]
    [InlineData("locked", TestDisplayName = "Locked")]
    public async Task HandleAsync_ShouldRefuse(string cause)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var expected = TaxFilingRequestErrors.NotConfigured;
        var command = Command();
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        FilingLock? filingLock = null;
        switch (cause)
        {
            case "configured":
                _filer.SetupGet(f => f.IsPayerConfigured).Returns(false);
                break;
            case "early":
                expected = TaxFilingRequestErrors.TooEarly;
                _filer.SetupGet(f => f.FilesRealReturns).Returns(true);
                command = command with { TaxYear = TaxFilingSeed.Year + 1 };
                break;
            case "ready":
                expected = TaxFilingRequestErrors.NotReady;
                await using (var setup = fixture.CreateDbContext())
                {
                    await setup.Tournaments.ExecuteUpdateAsync(
                        set => set.SetProperty(t => t.ResultsRecordedAt, (DateTimeOffset?)null), ct);
                }

                break;
            default:
                expected = TaxFilingRequestErrors.Busy;
                locks.Setup(l => l.TryAcquireAsync(It.IsAny<string>(), FilingLock.RequestWait, ct))
                    .ReturnsAsync((IDisposable?)null);
                filingLock = new FilingLock(locks.Object);
                break;
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db, filingLock).HandleAsync(command, ct);

        // Assert
        result.FirstError.ShouldBe(expected);
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldBeEmpty();
        _scheduler.Enqueued.ShouldBeEmpty();
    }

    private async Task<BowlerId> UnverifiedBowlerAsync(CancellationToken ct)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await using var db = fixture.CreateDbContext();
        var bowler = await db.Bowlers.SingleAsync(ct);
        bowler.KeepTypedAddress(AddressFactory.CreateUsAddress(street: "9 Other St"), cannotBeVerified: false)
            .IsError.ShouldBeFalse();
        await db.SaveChangesAsync(ct);

        return bowlers[0].Id;
    }

    [Theory(DisplayName = "Reasons should be judged before anything is saved")]
    [InlineData("missing", TestDisplayName = "Missing")]
    [InlineData("unwanted", TestDisplayName = "Unwanted")]
    [InlineData("unknown", TestDisplayName = "Unknown bowler")]
    public async Task HandleAsync_ShouldJudgeReasonsFirst(string cause)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = cause == "unwanted"
            ? (await TaxFilingSeed.OneBowlerAsync(fixture, ct))[0].Id
            : await UnverifiedBowlerAsync(ct);
        var reasons = new Dictionary<BowlerId, string>();
        if (cause != "missing")
        {
            reasons[cause == "unknown" ? BowlerId.New() : bowlerId] = "Confirmed by phone.";
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command() with { OverrideReasons = reasons }, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldBeEmpty();
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldBeEmpty();
    }

    [Fact(DisplayName = "An override should be saved and audited")]
    public async Task HandleAsync_ShouldAuditOverride()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = await UnverifiedBowlerAsync(ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(
            Command() with { OverrideReasons = new Dictionary<BowlerId, string> { [bowlerId] = "By phone." } }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        _audit.Overrides.ShouldBe([bowlerId]);
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldHaveSingleItem().AddressOverrideReason.ShouldBe("By phone.");
    }

    [Fact(DisplayName = "A refused draft the vendor never held should be replaced")]
    public async Task HandleAsync_ShouldReplaceErrorRow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var error = TaxReturnFactory.CreateError(prepare, bowlers[0].Id);
        await TaxFilingSeed.SaveAsync(fixture, [prepare], [error], ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(), ct);

        // Assert
        result.Value.ReturnCount.ShouldBe(1);
        var rows = await TaxFilingSeed.ReturnsAsync(fixture, ct);
        rows.Single(row => row.Id == error.Id).Status.ShouldBe(TaxReturnStatus.Discarded);
        rows.Single(row => row.Id != error.Id).Status.ShouldBe(TaxReturnStatus.Preparing);
    }

    [Fact(DisplayName = "Prepare should start the status watch before it queues the job")]
    public async Task HandleAsync_ShouldWatchBeforeEnqueue()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var order = new List<string>();
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.AddOrUpdateRecurring(
                It.IsAny<string>(), It.IsAny<RefreshTaxReturnStatusJob>(), It.IsAny<string>()))
            .Callback(() => order.Add("watch"));
        scheduler.Setup(s => s.Schedule(It.IsAny<RefreshTaxReturnStatusJob>(), It.IsAny<TimeSpan>())).Returns("job");
        scheduler.Setup(s => s.Enqueue(It.IsAny<PrepareTaxReturnsJob>()))
            .Callback(() => order.Add("enqueue"))
            .Returns("job");
        await using var db = fixture.CreateDbContext();

        // Act
        await Handler(db, scheduler: scheduler.Object).HandleAsync(Command(), ct);

        // Assert
        order.ShouldBe(["watch", "enqueue"]);
    }
}