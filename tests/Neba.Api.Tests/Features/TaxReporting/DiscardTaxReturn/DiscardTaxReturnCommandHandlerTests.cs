using ErrorOr;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.DiscardTaxReturn;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.DiscardTaxReturn;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class DiscardTaxReturnCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly FilingCaller Caller = new(Ulid.NewUlid(), "staff@example.com");

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private static FilingActorReader Actors()
        => new(new StubStoredSessionReader
        {
            Record = StoredRefreshTokenFactory.Create(twoFactorCodeAcceptedAt: TaxFilingSeed.Now),
        });

    private static DraftDiscarder Discarder(AppDbContext db, Mock<IInformationReturnFiler> filer)
        => new(db, new VendorDraftChecker(filer.Object), new RecordingTaxFilingAuditLog(),
            new RecordingBackgroundJobScheduler(), TaxFilingSeed.Clock());

    // The vendor still holds it as a draft and confirms the delete.
    private static Mock<IInformationReturnFiler> Confirming(TaxReturnId id)
    {
        var filer = TaxFilingSeed.Filer();
        filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(FilerCallOutcome.Completed,
                [new(id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Draft))]));
        filer.Setup(f => f.DeleteAsync(
                TaxForm.Misc1099, TaxFilingSeed.Year, "submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<FilerDone>(
                FilerCallOutcome.Completed, [new(id, FilerReturnOutcome.Done, new FilerDone())]));

        return filer;
    }

    private async Task<ErrorOr<Deleted>> RunAsync(
        TaxReturnId id, Mock<IInformationReturnFiler> filer, CancellationToken ct, FilingLock? filingLock = null)
    {
        await using var db = fixture.CreateDbContext();

        return await new DiscardTaxReturnCommandHandler(db, filingLock ?? TaxFilingSeed.Lock(), Actors(), Discarder(db, filer))
            .HandleAsync(new DiscardTaxReturnCommand(id, Caller), ct);
    }

    [Fact(DisplayName = "A draft should be deleted at the vendor and recorded as discarded")]
    public async Task HandleAsync_ShouldDiscardDraft()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var ids = await TaxFilingSeed.DraftsAsync(fixture, await TaxFilingSeed.OneBowlerAsync(fixture, ct), ct);

        // Act
        var result = await RunAsync(ids[0], Confirming(ids[0]), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single().Status.ShouldBe(TaxReturnStatus.Discarded);
        (await TaxFilingSeed.FilingsAsync(fixture, ct)).ShouldContain(filing => filing.Kind == TaxFilingKind.Discard);
    }

    [Theory(DisplayName = "A taken lock or a running filing should refuse and leave the draft")]
    [InlineData(true, TestDisplayName = "Locked")]
    [InlineData(false, TestDisplayName = "A filing is running")]
    public async Task HandleAsync_ShouldRefuse(bool locked)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var ids = await TaxFilingSeed.DraftsAsync(fixture, await TaxFilingSeed.OneBowlerAsync(fixture, ct), ct);
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), ct))
            .ReturnsAsync((IDisposable?)null);
        if (!locked)
        {
            await TaxFilingSeed.SaveAsync(fixture, [TaxFilingFactory.CreateRunning(TaxFilingKind.File)], [], ct);
        }

        // Act
        var result = await RunAsync(
            ids[0], TaxFilingSeed.Filer(), ct, locked ? new FilingLock(locks.Object) : null);

        // Assert
        result.FirstError.ShouldBe(locked ? TaxFilingRequestErrors.Busy : TaxFilingRequestErrors.Running);
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single().Status.ShouldBe(TaxReturnStatus.Prepared);
    }

    [Fact(DisplayName = "An id that is not there should count as discarded")]
    public async Task HandleAsync_ShouldSucceed_WhenGone()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await RunAsync(TaxReturnId.New(), TaxFilingSeed.Filer(), ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "A sent return should not be discarded")]
    public async Task HandleAsync_ShouldRefuseSentReturn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        var row = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        // Act
        var result = await RunAsync(row.Id, TaxFilingSeed.Filer(), ct);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.NotDraft);
    }
}
