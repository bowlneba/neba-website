using ErrorOr;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxReturnGuardTests
{
    private static readonly DateTimeOffset At = TaxReturnFactory.ValidAt;

    [Fact(DisplayName = "A filed return should refuse every step that would send it again")]
    public void FiledReturn_ShouldRefuseASecondSend()
    {
        // Arrange
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        var row = TaxReturnFactory.CreateFiled(file);
        var again = TaxFilingFactory.Create(kind: TaxFilingKind.File);

        // Act
        var stamped = row.StampForFiling(again);
        var marked = row.MarkFiling(file.Id, At);

        // Assert
        stamped.FirstError.ShouldBe(TaxReturnErrors.InvalidTransition(TaxReturnStatus.Filed));
        marked.FirstError.ShouldBe(TaxReturnErrors.InvalidTransition(TaxReturnStatus.Filed));
        row.Status.ShouldBe(TaxReturnStatus.Filed);
        row.FiledFilingId.ShouldBe(file.Id);
    }

    [Fact(DisplayName = "MarkFiling should refuse a draft stamped for another filing")]
    public void MarkFiling_ShouldRefuseAnotherFiling()
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared();
        row.StampForFiling(TaxFilingFactory.Create(kind: TaxFilingKind.File));
        var other = TaxFilingFactory.Create(kind: TaxFilingKind.File);

        // Act
        var result = row.MarkFiling(other.Id, At);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.FilingMismatch);
        row.Status.ShouldBe(TaxReturnStatus.Prepared);
    }

    [Theory(DisplayName = "Discard should refuse a return that was, or may have been, sent")]
    [InlineData("filing", TestDisplayName = "Filing")]
    [InlineData("filed", TestDisplayName = "Filed")]
    [InlineData("accepted", TestDisplayName = "Accepted")]
    [InlineData("rejected", TestDisplayName = "Rejected")]
    [InlineData("preparing", TestDisplayName = "Preparing")]
    public void Discard_ShouldRefuse(string state)
    {
        // Arrange
        var row = state switch
        {
            "filing" => TaxReturnFactory.CreateFiling(TaxFilingFactory.Create(kind: TaxFilingKind.File)),
            "filed" => TaxReturnFactory.CreateFiled(),
            "accepted" => TaxReturnFactory.CreateAccepted(),
            "rejected" => TaxReturnFactory.CreateRejected(),
            _ => TaxReturnFactory.Create(),
        };
        var before = row.Status;

        // Act
        var result = row.Discard(TaxFilingFactory.Create(kind: TaxFilingKind.Discard), At);

        // Assert
        row.CanDiscard.ShouldBeFalse();
        result.FirstError.ShouldBe(TaxReturnErrors.NotDraft);
        row.Status.ShouldBe(before);
    }

    [Theory(DisplayName = "AbandonLost should wait out the recovery grace period")]
    [InlineData(14, false, TestDisplayName = "Before 15 minutes")]
    [InlineData(15, true, TestDisplayName = "At 15 minutes")]
    public void AbandonLost_ShouldWaitForGrace(int minutes, bool allowed)
    {
        // Arrange
        var row = TaxReturnFactory.Create(at: At);

        // Act
        var result = row.AbandonLost(At.AddMinutes(minutes));

        // Assert
        result.IsError.ShouldBe(!allowed);
        row.Status.ShouldBe(allowed ? TaxReturnStatus.Discarded : TaxReturnStatus.Preparing);
    }

    [Theory(DisplayName = "A removed orphan draft should discard the row only after the grace period, and owe an alert")]
    [InlineData(14, false, TestDisplayName = "Before 15 minutes")]
    [InlineData(15, true, TestDisplayName = "At 15 minutes")]
    public void DiscardAfterOrphanDelete_ShouldWaitForGrace(int minutes, bool allowed)
    {
        // Arrange
        var row = TaxReturnFactory.Create(at: At);
        var now = At.AddMinutes(minutes);

        // Act
        var result = row.DiscardAfterOrphanDelete(now);

        // Assert
        result.IsError.ShouldBe(!allowed);
        row.Status.ShouldBe(allowed ? TaxReturnStatus.Discarded : TaxReturnStatus.Preparing);
        row.ResetAtUtc.ShouldBe(allowed ? now : null);
    }

    [Theory(DisplayName = "A record deleted at the vendor should discard only a row whose send is unclear")]
    [InlineData("filing", true, TestDisplayName = "Filing")]
    [InlineData("prepared", false, TestDisplayName = "Prepared")]
    [InlineData("filed", false, TestDisplayName = "Filed")]
    [InlineData("accepted", false, TestDisplayName = "Accepted")]
    public void DiscardDeletedAtVendor_ShouldNeedFiling(string state, bool allowed)
    {
        // Arrange
        var row = state switch
        {
            "filing" => TaxReturnFactory.CreateFiling(TaxFilingFactory.Create(kind: TaxFilingKind.File)),
            "prepared" => TaxReturnFactory.CreatePrepared(),
            "filed" => TaxReturnFactory.CreateFiled(),
            _ => TaxReturnFactory.CreateAccepted(),
        };

        // Act
        var result = row.DiscardDeletedAtVendor(At);

        // Assert
        result.IsError.ShouldBe(!allowed);
        (row.Status == TaxReturnStatus.Discarded).ShouldBe(allowed);
        (row.ResetAtUtc is not null).ShouldBe(allowed);
    }

    [Theory(DisplayName = "A filed return should go back to Prepared only after a day")]
    [InlineData(23, false, TestDisplayName = "Before 24 hours")]
    [InlineData(24, true, TestDisplayName = "At 24 hours")]
    public void ReturnToPrepared_ShouldWaitADay(int hours, bool allowed)
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled(delivery: DeliveryMethod.OnlineAccess);
        row.RequestMail(null, At);

        // Act
        var result = row.ReturnToPrepared(At.AddHours(hours));

        // Assert
        result.IsError.ShouldBe(!allowed);
        row.Status.ShouldBe(allowed ? TaxReturnStatus.Prepared : TaxReturnStatus.Filed);
        (row.MailRequestedAtUtc is null).ShouldBe(allowed);
        (row.ResetAtUtc is not null).ShouldBe(allowed);
    }

    [Theory(DisplayName = "Only a Filed return should go back to Prepared")]
    [InlineData(true, TestDisplayName = "Accepted")]
    [InlineData(false, TestDisplayName = "Rejected")]
    public void ReturnToPrepared_ShouldRefuseSettled(bool accepted)
    {
        // Arrange
        var row = accepted ? TaxReturnFactory.CreateAccepted() : TaxReturnFactory.CreateRejected();

        // Act
        var result = row.ReturnToPrepared(At.AddDays(30));

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.InvalidTransition(row.Status));
    }

    [Fact(DisplayName = "A second reset should owe a new alert")]
    public void Reset_ShouldOweAlertAgain()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled();
        row.ReturnToPrepared(At.AddDays(1));
        row.MarkAlerted(TaxReturnAlert.Reset, At.AddDays(1));
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        row.StampForFiling(file);
        row.MarkFiling(file.Id, At.AddDays(1));
        row.MarkFiled(At.AddDays(1));

        // Act
        row.ReturnToPrepared(At.AddDays(2));

        // Assert
        row.IsAlerted(TaxReturnAlert.Reset).ShouldBeFalse();
    }

    [Theory(DisplayName = "RequestMail should not repeat an unclear order unless staff ask after a day")]
    [InlineData(false, 48, false, TestDisplayName = "Automatic, never")]
    [InlineData(true, 23, false, TestDisplayName = "Staff, too soon")]
    [InlineData(true, 24, true, TestDisplayName = "Staff, after a day")]
    public void RequestMail_ShouldGuardAnUnclearOrder(bool byStaff, int hoursLater, bool allowed)
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled(delivery: DeliveryMethod.OnlineAccess);
        row.RequestMail(null, At);
        var filing = byStaff ? TaxFilingFactory.Create(kind: TaxFilingKind.Mail) : null;

        // Act
        var result = row.RequestMail(filing, At.AddHours(hoursLater));

        // Assert
        result.IsError.ShouldBe(!allowed);
        if (!allowed)
        {
            result.FirstError.ShouldBe(TaxReturnErrors.MailResultUnknown);
        }
    }

    [Theory(DisplayName = "Only a queued filing should start")]
    [InlineData("running", TestDisplayName = "Running")]
    [InlineData("completed", TestDisplayName = "Completed")]
    [InlineData("failed", TestDisplayName = "Failed")]
    public void Start_ShouldRefuseASecondRun(string state)
    {
        // Arrange
        var filing = state switch
        {
            "running" => TaxFilingFactory.CreateRunning(),
            "completed" => TaxFilingFactory.CreateCompleted(),
            _ => TaxFilingFactory.CreateFailed(),
        };

        // Act
        var result = filing.Start(At);

        // Assert
        result.FirstError.ShouldBe(TaxFilingErrors.NotQueued);
    }

    [Fact(DisplayName = "A filing should need an actor whose two-factor code was accepted")]
    public void Create_ShouldRequireTwoFactor()
    {
        // Arrange
        var actor = FilingActorFactory.CreateWithoutTwoFactor();

        // Act
        var result = TaxFiling.Create(
            TaxFilingKind.File, TaxForm.Misc1099, TaxFilingFactory.ValidTaxYear, actor, 1, 2_500m, At);

        // Assert
        result.FirstError.ShouldBe(TaxFilingErrors.NotAuthorized);
    }

    [Theory(DisplayName = "Sent values should never print")]
    [InlineData("name", TestDisplayName = "Name")]
    [InlineData("address", TestDisplayName = "Address")]
    [InlineData("amounts", TestDisplayName = "Amounts")]
    [InlineData("draft", TestDisplayName = "Draft input")]
    public void ToString_ShouldRedact(string kind)
    {
        // Arrange
        object value = kind switch
        {
            "name" => RecipientNameFactory.Create(),
            "address" => RecipientAddressFactory.Create(),
            "amounts" => ReturnAmountsFactory.Create(),
            _ => TaxReturnDraftInputFactory.Create(),
        };

        // Act
        var text = value.ToString();

        // Assert
        text.ShouldBe("[REDACTED]");
    }
}