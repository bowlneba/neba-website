using Moq;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[UnitTest]
[Component("TaxReporting")]
public sealed class VendorDraftCheckerTests
{
    private readonly Mock<IInformationReturnFiler> _filer = new(MockBehavior.Strict);

    private void Says(TaxReturnId id, VendorFilingStatus status)
        => _filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(
                FilerCallOutcome.Completed, [new(id, FilerReturnOutcome.Done, new VendorReturnStatus(status))]));

    [Theory(DisplayName = "RemoveAsync should never delete a record the vendor does not call a draft")]
    [InlineData("Transmitted", TestDisplayName = "Sent")]
    [InlineData("Accepted", TestDisplayName = "Accepted")]
    [InlineData("Rejected", TestDisplayName = "Rejected")]
    [InlineData("Unrecognized", TestDisplayName = "Unknown status")]
    public async Task RemoveAsync_ShouldNotDelete(string status)
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared();
        Says(row.Id, Enum.Parse<VendorFilingStatus>(status));

        // Act (DeleteAsync has no setup, so a delete throws)
        var result = await new VendorDraftChecker(_filer.Object).RemoveAsync([row], TestContext.Current.CancellationToken);

        // Assert
        result.Removed.ShouldBeEmpty();
        result.Sent.Concat(result.Unconfirmed).ShouldHaveSingleItem().ShouldBeSameAs(row);
    }

    [Theory(DisplayName = "RemoveAsync should not delete when the status is not known")]
    [InlineData("Unknown", TestDisplayName = "Reply lost")]
    [InlineData("NotSent", TestDisplayName = "Not sent")]
    [InlineData("Completed", TestDisplayName = "Record missing from the reply")]
    public async Task RemoveAsync_ShouldNotDelete_WhenStatusUnknown(string outcome)
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared();
        _filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(Enum.Parse<FilerCallOutcome>(outcome), []));

        // Act
        var result = await new VendorDraftChecker(_filer.Object).RemoveAsync([row], TestContext.Current.CancellationToken);

        // Assert
        result.Unconfirmed.ShouldHaveSingleItem();
        result.Removed.ShouldBeEmpty();
    }

    [Theory(DisplayName = "A record the vendor calls deleted should be removed only when the list agrees")]
    [InlineData("Completed", false, true, TestDisplayName = "Not listed")]
    [InlineData("Completed", true, false, TestDisplayName = "Still listed")]
    [InlineData("Unknown", false, false, TestDisplayName = "List not read")]
    public async Task RemoveAsync_ShouldConfirmDeleted(string outcome, bool listed, bool removed)
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared();
        Says(row.Id, VendorFilingStatus.Deleted);
        _filer.Setup(f => f.ListAsync(TaxForm.Misc1099, TaxFilingFactory.ValidTaxYear, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerList(
                Enum.Parse<FilerCallOutcome>(outcome),
                listed ? [new FoundReturn("submission-1", row.RecordId!, null, VendorFilingStatus.Draft)] : []));

        // Act (DeleteAsync has no setup, so a delete throws)
        var result = await new VendorDraftChecker(_filer.Object).RemoveAsync([row], TestContext.Current.CancellationToken);

        // Assert
        result.Removed.Count.ShouldBe(removed ? 1 : 0);
        result.Unconfirmed.Count.ShouldBe(removed ? 0 : 1);
    }

    [Fact(DisplayName = "Many records the vendor calls deleted should be confirmed with one list read")]
    public async Task RemoveAsync_ShouldReadListOnce()
    {
        // Arrange
        var prepare = TaxFilingFactory.Create(returnCount: 2);
        var first = TaxReturnFactory.CreatePrepared(prepare);
        var second = TaxReturnFactory.CreatePrepared(prepare);
        _filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(FilerCallOutcome.Completed,
            [
                new(first.Id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Deleted)),
                new(second.Id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Deleted)),
            ]));
        _filer.Setup(f => f.ListAsync(TaxForm.Misc1099, TaxFilingFactory.ValidTaxYear, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerList(FilerCallOutcome.Completed, []));

        // Act
        var result = await new VendorDraftChecker(_filer.Object)
            .RemoveAsync([first, second], TestContext.Current.CancellationToken);

        // Assert
        result.Removed.Count.ShouldBe(2);
        _filer.Verify(
            f => f.ListAsync(It.IsAny<TaxForm>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "RemoveAsync should ignore a sent row and call nothing")]
    public async Task RemoveAsync_ShouldIgnoreSentRow()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled();

        // Act
        var result = await new VendorDraftChecker(_filer.Object).RemoveAsync([row], TestContext.Current.CancellationToken);

        // Assert
        result.Removed.ShouldBeEmpty();
    }

    [Fact(DisplayName = "RemoveAsync should delete only the records confirmed as drafts")]
    public async Task RemoveAsync_ShouldDeleteOnlyDrafts()
    {
        // Arrange
        var prepare = TaxFilingFactory.Create(returnCount: 2);
        var draft = TaxReturnFactory.CreatePrepared(prepare);
        var sent = TaxReturnFactory.CreatePrepared(prepare);
        _filer.Setup(f => f.GetStatusAsync("submission-1", It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(FilerCallOutcome.Completed,
            [
                new(draft.Id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Draft)),
                new(sent.Id, FilerReturnOutcome.Done, new VendorReturnStatus(VendorFilingStatus.Transmitted)),
            ]));
        _filer.Setup(f => f.DeleteAsync(
                TaxForm.Misc1099, TaxFilingFactory.ValidTaxYear, "submission-1",
                It.Is<IReadOnlyList<VendorReturn>>(list => list.Count == 1 && list[0].RecordId == draft.RecordId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<FilerDone>(
                FilerCallOutcome.Completed, [new(draft.Id, FilerReturnOutcome.Done, new FilerDone())]));

        // Act
        var result = await new VendorDraftChecker(_filer.Object)
            .RemoveAsync([draft, sent], TestContext.Current.CancellationToken);

        // Assert
        result.Removed.ShouldHaveSingleItem().ShouldBeSameAs(draft);
        result.Sent.ShouldHaveSingleItem().ShouldBeSameAs(sent);
    }
}