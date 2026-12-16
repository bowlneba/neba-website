using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.RefreshTaxReturnStatus;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class RefreshTaxReturnStatusJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IInformationReturnFiler> _filer = TaxFilingSeed.Filer();
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly RecordingBackgroundJobScheduler _scheduler = new();
    private readonly FakeTimeProvider _clock = TaxFilingSeed.Clock();

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task RunAsync(CancellationToken ct, ILogger<RefreshTaxReturnStatusJobHandler>? logger = null)
    {
        await using var db = fixture.CreateDbContext();
        var locks = TinTestLocks.Granting().Object;
        var handler = new RefreshTaxReturnStatusJobHandler(
            db, TaxFilingSeed.Lock(), _filer.Object,
            new TaxFilingAlerts(db, locks, _notifier.Object, _clock, NullLogger<TaxFilingAlerts>.Instance),
            locks, _scheduler, _clock, logger ?? NullLogger<RefreshTaxReturnStatusJobHandler>.Instance);

        await handler.ExecuteAsync(new RefreshTaxReturnStatusJob(), ct);
    }

    // A row whose create reply never arrived, under a filing that has ended.
    private async Task<TaxReturn> LostCreateAsync(CancellationToken ct, TaxFiling? filing = null)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = filing ?? TaxFilingFactory.CreateFailed(failure: TaxFilingFailure.ResultUnknown);
        var row = TaxReturnFactory.Create(prepare, bowlers[0].Id);
        await TaxFilingSeed.SaveAsync(fixture, [prepare], [row], ct);

        return row;
    }

    private void Lists(params FoundReturn[] found)
        => _filer.Setup(f => f.ListAsync(TaxForm.Misc1099, TaxFilingSeed.Year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerList(FilerCallOutcome.Completed, found));

    private void Answers(TaxReturnId id, VendorFilingStatus status)
        => _filer.Setup(f => f.GetStatusAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(
                FilerCallOutcome.Completed, [new(id, FilerReturnOutcome.Done, new VendorReturnStatus(status))]));

    private async Task<TaxReturn> ReadRowAsync(CancellationToken ct)
        => (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single();

    private static FoundReturn Found(TaxReturn row, string recordId, VendorFilingStatus status)
        => new("submission-9", recordId, row.BowlerId.ToString(), status);

    private void Deletes(TaxReturnId id, string recordId, FilerReturnOutcome outcome)
        => _filer.Setup(f => f.DeleteAsync(
                TaxForm.Misc1099, TaxFilingSeed.Year, "submission-9",
                It.Is<IReadOnlyList<VendorReturn>>(list => list.Count == 1 && list[0].RecordId == recordId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<FilerDone>(FilerCallOutcome.Completed, [new(id, outcome)]));

    [Fact(DisplayName = "Recovery should delete an unknown draft, discard the row and alert, never adopting it")]
    public async Task ExecuteAsync_ShouldDeleteOrphanDraft()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await LostCreateAsync(ct);
        _clock.Advance(TimeSpan.FromMinutes(16));
        Lists(Found(row, "record-9", VendorFilingStatus.Draft));
        Deletes(row.Id, "record-9", FilerReturnOutcome.Done);

        // Act
        await RunAsync(ct);

        // Assert
        var saved = await ReadRowAsync(ct);
        saved.Status.ShouldBe(TaxReturnStatus.Discarded);
        saved.RecordId.ShouldBeNull();
        saved.SubmissionId.ShouldBeNull();
        saved.ResetAlertedAtUtc.ShouldNotBeNull();
        _notifier.Verify(
            n => n.NotifyAsync(It.Is<DiscordAlert>(a => a.Title == "1099 draft removed"), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory(DisplayName = "Recovery should delete nothing when a listed record may have been sent")]
    [InlineData("Transmitted", false, TestDisplayName = "Sent")]
    [InlineData("Unrecognized", false, TestDisplayName = "Unknown status")]
    [InlineData("Transmitted", true, TestDisplayName = "A draft and a sent record")]
    public async Task ExecuteAsync_ShouldOnlyAlert_WhenNotAllDrafts(string status, bool alsoDraft)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await LostCreateAsync(ct);
        _clock.Advance(TimeSpan.FromMinutes(16));
        List<FoundReturn> found = [Found(row, "record-9", Enum.Parse<VendorFilingStatus>(status))];
        if (alsoDraft)
        {
            found.Add(Found(row, "record-10", VendorFilingStatus.Draft));
        }

        Lists([.. found]);

        // Act
        await RunAsync(ct);

        // Assert (DeleteAsync has no setup, so a delete throws and the alert would be missing)
        var saved = await ReadRowAsync(ct);
        saved.Status.ShouldBe(TaxReturnStatus.Preparing);
        saved.UnknownStatusAlertedAtUtc.ShouldNotBeNull();
        _filer.Verify(f => f.DeleteAsync(
            It.IsAny<TaxForm>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Recovery should keep the row when a delete is not confirmed")]
    public async Task ExecuteAsync_ShouldKeepRow_WhenDeleteUnconfirmed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await LostCreateAsync(ct);
        _clock.Advance(TimeSpan.FromMinutes(16));
        Lists(Found(row, "record-9", VendorFilingStatus.Draft));
        Deletes(row.Id, "record-9", FilerReturnOutcome.Unknown);

        // Act
        await RunAsync(ct);

        // Assert
        (await ReadRowAsync(ct)).Status.ShouldBe(TaxReturnStatus.Preparing);
    }

    [Theory(DisplayName = "Recovery should give up a lost row only after the grace period and only on a whole list")]
    [InlineData(14, true, "Preparing", 0, TestDisplayName = "Too soon")]
    [InlineData(16, true, "Discarded", 1, TestDisplayName = "Past grace")]
    [InlineData(16, false, "Preparing", 1, TestDisplayName = "List incomplete")]
    public async Task ExecuteAsync_ShouldAbandonOnlyWhenSure(int minutes, bool whole, string expected, int listCalls)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await LostCreateAsync(ct);
        _clock.Advance(TimeSpan.FromMinutes(minutes));
        _filer.Setup(f => f.ListAsync(TaxForm.Misc1099, TaxFilingSeed.Year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerList(whole ? FilerCallOutcome.Completed : FilerCallOutcome.Unknown, []));

        // Act
        await RunAsync(ct);

        // Assert
        (await ReadRowAsync(ct)).Status.Name.ShouldBe(expected, StringCompareShould.IgnoreCase);
        _filer.Verify(
            f => f.ListAsync(It.IsAny<TaxForm>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Exactly(listCalls));
    }

    [Fact(DisplayName = "A queued Prepare older than the grace period should not be abandoned")]
    public async Task ExecuteAsync_ShouldNotAbandonQueuedPrepare()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await LostCreateAsync(ct, TaxFilingFactory.Create());
        _clock.Advance(TimeSpan.FromMinutes(20));

        // Act
        await RunAsync(ct);

        // Assert (ListAsync has no setup, so a call would fail the year and be logged; the row is what matters)
        (await ReadRowAsync(ct)).Status.ShouldBe(TaxReturnStatus.Preparing);
        _filer.Verify(
            f => f.ListAsync(It.IsAny<TaxForm>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "A Filing row the vendor still calls a draft should wait before it reverts")]
    [InlineData(14, "Filing", TestDisplayName = "A send may still be landing")]
    [InlineData(16, "Prepared", TestDisplayName = "Not sent")]
    public async Task ExecuteAsync_ShouldWaitBeforeRevert(int minutes, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateFailed(TaxFilingKind.File, TaxFilingFailure.ResultUnknown);
        var row = TaxReturnFactory.CreatePrepared(prepare, bowlers[0].Id);
        row.StampForFiling(file);
        row.MarkFiling(file.Id, TaxFilingSeed.Now);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);
        _clock.Advance(TimeSpan.FromMinutes(minutes));
        Answers(row.Id, VendorFilingStatus.Draft);

        // Act
        await RunAsync(ct);

        // Assert
        (await ReadRowAsync(ct)).Status.Name.ShouldBe(expected, StringCompareShould.IgnoreCase);
    }

    private async Task<TaxReturn> SentAsync(bool filed, CancellationToken ct)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        prepare.MarkAlerted(TaxFilingSeed.Now);
        file.MarkAlerted(TaxFilingSeed.Now);
        var row = filed
            ? TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id)
            : TaxReturnFactory.CreateFiling(file, prepare, bowlers[0].Id);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        return row;
    }

    [Fact(DisplayName = "A Filing row the vendor calls deleted should be discarded and alerted")]
    public async Task ExecuteAsync_ShouldDiscardDeletedFiling()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await SentAsync(filed: false, ct);
        Answers(row.Id, VendorFilingStatus.Deleted);
        Lists();

        // Act
        await RunAsync(ct);

        // Assert
        var saved = await ReadRowAsync(ct);
        saved.Status.ShouldBe(TaxReturnStatus.Discarded);
        saved.ResetAlertedAtUtc.ShouldNotBeNull();
    }

    [Theory(DisplayName = "A Filed row the vendor still holds as a draft should return to Prepared after a day")]
    [InlineData(23, "Filed", TestDisplayName = "Before 24 hours")]
    [InlineData(25, "Prepared", TestDisplayName = "After 24 hours")]
    public async Task ExecuteAsync_ShouldReturnUnsentFiled(int hours, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await SentAsync(filed: true, ct);
        _clock.Advance(TimeSpan.FromHours(hours));
        Answers(row.Id, VendorFilingStatus.Draft);

        // Act
        await RunAsync(ct);

        // Assert
        var saved = await ReadRowAsync(ct);
        saved.Status.Name.ShouldBe(expected, StringCompareShould.IgnoreCase);
        (saved.ResetAlertedAtUtc is not null).ShouldBe(expected == "Prepared");
    }

    [Fact(DisplayName = "A failed refresh should log the exception's type and none of its text")]
    public async Task ExecuteAsync_ShouldLogTypeOnly()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SentAsync(filed: true, ct);
        _filer.Setup(f => f.GetStatusAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Zebulon Quillfeather 523456789"));
        var logger = new FakeLogger<RefreshTaxReturnStatusJobHandler>();

        // Act
        await RunAsync(ct, logger);

        // Assert
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Message.ShouldContain(nameof(InvalidOperationException));
        record.Message.ShouldNotContain("Quillfeather");
        record.Message.ShouldNotContain("523456789");
        record.Exception.ShouldBeNull();
    }

    [Theory(DisplayName = "Refresh should not discard a row unless the list agrees it is gone")]
    [InlineData("listed", "Filing", TestDisplayName = "The list still shows it")]
    [InlineData("unreadable", "Filing", TestDisplayName = "The list cannot be read")]
    [InlineData("gone", "Discarded", TestDisplayName = "Status and list agree")]
    public async Task ExecuteAsync_ShouldDiscardOnlyWhenListAgrees(string list, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await SentAsync(filed: false, ct);
        Answers(row.Id, VendorFilingStatus.Deleted);
        if (list == "unreadable")
        {
            _filer.Setup(f => f.ListAsync(TaxForm.Misc1099, TaxFilingSeed.Year, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FilerList(FilerCallOutcome.Unknown, []));
        }
        else
        {
            Lists(list == "listed" ? [Found(row, row.RecordId!, VendorFilingStatus.Draft)] : []);
        }

        // Act
        await RunAsync(ct);

        // Assert
        (await ReadRowAsync(ct)).Status.Name.ShouldBe(expected, StringCompareShould.IgnoreCase);
    }

    [Fact(DisplayName = "A filing left running too long should be failed")]
    public async Task ExecuteAsync_ShouldFailStuckFiling()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await TaxFilingSeed.SaveAsync(fixture, [TaxFilingFactory.CreateRunning()], [], ct);
        _clock.Advance(TimeSpan.FromDays(1));

        // Act
        await RunAsync(ct);

        // Assert
        var filing = (await TaxFilingSeed.FilingsAsync(fixture, ct)).Single();
        filing.State.ShouldBe(TaxFilingState.Failed);
        filing.FailureCode.ShouldBe(TaxFilingFailure.TimedOut);
        filing.AlertedAtUtc.ShouldNotBeNull();
    }

    [Theory(DisplayName = "A sent row should follow what the vendor says")]
    [InlineData("Transmitted", "Filed", TestDisplayName = "Transmitted")]
    [InlineData("Accepted", "Accepted", TestDisplayName = "Accepted")]
    [InlineData("Rejected", "Rejected", TestDisplayName = "Rejected")]
    [InlineData("Unrecognized", "Filing", TestDisplayName = "Unrecognized")]
    public async Task ExecuteAsync_ShouldMapVendorStatus(string answer, string expected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await SentAsync(filed: false, ct);
        Answers(row.Id, Enum.Parse<VendorFilingStatus>(answer));

        // Act
        await RunAsync(ct);

        // Assert
        (await ReadRowAsync(ct)).Status.Name.ShouldBe(expected, StringCompareShould.IgnoreCase);
    }

    [Fact(DisplayName = "Every unknown draft should be deleted, and the row kept while one is unconfirmed")]
    public async Task ExecuteAsync_ShouldDeleteEveryOrphanDraft()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await LostCreateAsync(ct);
        _clock.Advance(TimeSpan.FromMinutes(16));
        Lists(
            Found(row, "record-9", VendorFilingStatus.Draft),
            Found(row, "record-10", VendorFilingStatus.Draft),
            Found(row, "record-11", VendorFilingStatus.Deleted));
        Deletes(row.Id, "record-9", FilerReturnOutcome.Done);
        Deletes(row.Id, "record-10", FilerReturnOutcome.Unknown);

        // Act
        await RunAsync(ct);

        // Assert
        (await ReadRowAsync(ct)).Status.ShouldBe(TaxReturnStatus.Preparing);
        _filer.Verify(f => f.DeleteAsync(
            It.IsAny<TaxForm>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact(DisplayName = "The same condition should be posted once")]
    public async Task ExecuteAsync_ShouldNotRepeatAlert()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await SentAsync(filed: false, ct);
        Answers(row.Id, VendorFilingStatus.Unrecognized);
        await RunAsync(ct);

        // Act
        await RunAsync(ct);

        // Assert
        _notifier.Verify(
            n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory(DisplayName = "The job should recur only while there is work")]
    [InlineData(true, TestDisplayName = "Work left")]
    [InlineData(false, TestDisplayName = "Nothing left")]
    public async Task ExecuteAsync_ShouldWatchOnlyWithWork(bool work)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        if (work)
        {
            var row = await SentAsync(filed: true, ct);
            Answers(row.Id, VendorFilingStatus.Transmitted);
        }

        // Act
        await RunAsync(ct);

        // Assert
        _scheduler.Recurring.Count.ShouldBe(work ? 1 : 0);
        _scheduler.Removed.Count.ShouldBe(work ? 0 : 1);
    }

    [Fact(DisplayName = "One year's failure should not stop the next")]
    public async Task ExecuteAsync_ShouldContinuePastOneYearsFailure()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SentAsync(filed: true, ct);
        var prepare = TaxFilingFactory.CreateCompleted(taxYear: TaxFilingSeed.Year - 1);
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File, taxYear: TaxFilingSeed.Year - 1);
        var older = TaxReturnFactory.CreateFiled(
            file, prepare, (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single().BowlerId);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [older], ct);
        _filer.Setup(f => f.GetStatusAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("down"));
        var logger = new FakeLogger<RefreshTaxReturnStatusJobHandler>();

        // Act
        await RunAsync(ct, logger);

        // Assert
        logger.Collector.GetSnapshot().Count.ShouldBe(2);
    }
}
