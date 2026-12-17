using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxReturnTests
{
    private static readonly DateTimeOffset At = TaxReturnFactory.ValidAt;

    [Fact(DisplayName = "Create should start a return Preparing with the draft's values")]
    public void Create_ShouldStartPreparing()
    {
        // Arrange
        var prepare = TaxFilingFactory.Create();
        var bowlerId = BowlerId.New();
        var draft = TaxReturnDraftInputFactory.Create();

        // Act
        var row = TaxReturnFactory.Create(prepare, bowlerId, draft, DeliveryMethod.OnlineAccess);

        // Assert
        row.Status.ShouldBe(TaxReturnStatus.Preparing);
        row.StatusChangedAtUtc.ShouldBe(At);
        row.Form.ShouldBe(prepare.Form);
        row.TaxYear.ShouldBe(prepare.TaxYear);
        row.PreparedFilingId.ShouldBe(prepare.Id);
        row.BowlerId.ShouldBe(bowlerId);
        row.DeliveryMethod.ShouldBe(DeliveryMethod.OnlineAccess);
        row.ReadDraftInput().ShouldBe(draft);
    }

    [Fact(DisplayName = "Create should need a Prepare filing")]
    public void Create_ShouldRefuseFilingOfAnotherKind()
    {
        // Arrange
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);

        // Act
        var result = TaxReturn.Create(
            file, BowlerId.New(), TaxReturnDraftInputFactory.Create(), DeliveryMethod.PostalOnly, true, null, At);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.FilingMismatch);
    }

    [Theory(DisplayName = "Create should need a reason exactly when the address is unverified")]
    [InlineData(true, 0, null, TestDisplayName = "Verified, no reason")]
    [InlineData(true, 10, "TaxReporting.TaxReturn.AddressReasonNotWanted", TestDisplayName = "Verified, with a reason")]
    [InlineData(false, 0, "TaxReporting.TaxReturn.AddressReasonRequired", TestDisplayName = "Unverified, no reason")]
    [InlineData(false, 500, null, TestDisplayName = "Unverified, 500 characters")]
    [InlineData(false, 501, "TaxReporting.TaxReturn.AddressReasonTooLong", TestDisplayName = "Unverified, 501 characters")]
    public void Create_ShouldJudgeAddressReason(bool verified, int reasonLength, string? errorCode)
    {
        // Arrange
        var reason = new string('r', reasonLength);

        // Act
        var result = TaxReturn.Create(
            TaxFilingFactory.Create(), BowlerId.New(), TaxReturnDraftInputFactory.Create(),
            DeliveryMethod.PostalOnly, verified, reason, At);

        // Assert
        (result.IsError ? result.FirstError.Code : null).ShouldBe(errorCode);
    }

    [Fact(DisplayName = "Create should need an email for online delivery")]
    public void Create_ShouldRequireEmail()
    {
        // Arrange
        var draft = TaxReturnDraftInputFactory.Create(email: null);

        // Act
        var result = TaxReturn.Create(
            TaxFilingFactory.Create(), BowlerId.New(), draft, DeliveryMethod.OnlineAccess, true, null, At);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.EmailRequired);
    }

    [Fact(DisplayName = "RecordCreated should move to Prepared and keep the ids")]
    public void RecordCreated_ShouldStoreVendorIds()
    {
        // Arrange
        var row = TaxReturnFactory.Create();

        // Act
        var result = row.RecordCreated("submission-9", "record-9", At);

        // Assert
        result.IsError.ShouldBeFalse();
        row.Status.ShouldBe(TaxReturnStatus.Prepared);
        row.SubmissionId.ShouldBe("submission-9");
        row.RecordId.ShouldBe("record-9");
    }

    [Fact(DisplayName = "A refusal should keep a code and field within their limits")]
    public void RefuseCreate_ShouldCutLongCodes()
    {
        // Arrange
        var row = TaxReturnFactory.Create();

        // Act
        row.RefuseCreate(new string('c', 60), new string('f', 150), At);

        // Assert
        row.Status.ShouldBe(TaxReturnStatus.Error);
        row.ErrorCode.ShouldBe(new string('c', TaxReturn.MaxErrorCodeLength));
        row.ErrorField.ShouldBe(new string('f', TaxReturn.MaxErrorFieldLength));
    }

    [Fact(DisplayName = "MarkSentOutside should need a vendor record")]
    public void MarkSentOutside_ShouldNeedRecord()
    {
        // Arrange
        var row = TaxReturnFactory.CreateError();

        // Act
        var result = row.MarkSentOutside(At);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.NoVendorRecord);
    }

    [Fact(DisplayName = "A draft found already sent should become Filed and keep when")]
    public void MarkSentOutside_ShouldMoveADraftToFiled()
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared();

        // Act
        var result = row.MarkSentOutside(At);

        // Assert
        result.IsError.ShouldBeFalse();
        row.Status.ShouldBe(TaxReturnStatus.Filed);
        row.SentOutsideAtUtc.ShouldBe(At);
    }

    [Fact(DisplayName = "Reject should keep the code and field")]
    public void Reject_ShouldKeepError()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled();

        // Act
        row.Reject("R00-000001", "TIN", At);

        // Assert
        row.Status.ShouldBe(TaxReturnStatus.Rejected);
        row.ErrorCode.ShouldBe("R00-000001");
        row.ErrorField.ShouldBe("TIN");
    }

    [Fact(DisplayName = "Consent should never be taken back")]
    public void RecordOnlineAccess_ShouldNeverTakeConsentBack()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled(delivery: DeliveryMethod.OnlineAccess);
        row.RecordOnlineAccess(OnlineAccessStatus.EmailSent, ConsentStatus.Consented, At);

        // Act
        row.RecordOnlineAccess(null, ConsentStatus.NotYetConsented, At.AddDays(1));

        // Assert
        row.ConsentStatus.ShouldBe(ConsentStatus.Consented);
        row.OnlineAccessStatus.ShouldBe(OnlineAccessStatus.EmailSent);
        row.ConsentCheckedAtUtc.ShouldBe(At.AddDays(1));
    }

    [Fact(DisplayName = "Consent should be ignored before the return is sent")]
    public void RecordOnlineAccess_ShouldIgnoreUnsentRow()
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared();

        // Act
        row.RecordOnlineAccess(OnlineAccessStatus.EmailSent, ConsentStatus.Consented, At);

        // Assert
        row.ConsentStatus.ShouldBeNull();
        row.OnlineAccessStatus.ShouldBeNull();
    }

    [Fact(DisplayName = "A started mailing should set the order time once")]
    public void RecordMailingStatus_ShouldSettleOrder()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled(delivery: DeliveryMethod.OnlineAccess);
        row.RequestMail(null, At);

        // Act
        row.RecordMailingStatus(MailingStatus.Initiated, At.AddHours(1));
        row.RecordMailingStatus(MailingStatus.Initiated, At.AddHours(2));

        // Assert
        row.MailOrderedAtUtc.ShouldBe(At.AddHours(1));
    }

    [Theory(DisplayName = "Mail should be refused when it is not wanted")]
    [InlineData("unsent", "TaxReporting.TaxReturn.NotSent", TestDisplayName = "Not sent")]
    [InlineData("postal", "TaxReporting.TaxReturn.NotEmailDelivery", TestDisplayName = "Already by mail")]
    [InlineData("consented", "TaxReporting.TaxReturn.Consented", TestDisplayName = "Consented")]
    [InlineData("ordered", "TaxReporting.TaxReturn.MailAlreadyOrdered", TestDisplayName = "Already ordered")]
    public void RequestMail_ShouldRefuse(string state, string errorCode)
    {
        // Arrange
        var row = state switch
        {
            "unsent" => TaxReturnFactory.CreatePrepared(delivery: DeliveryMethod.OnlineAccess),
            "postal" => TaxReturnFactory.CreateFiled(delivery: DeliveryMethod.PostalOnly),
            _ => TaxReturnFactory.CreateFiled(delivery: DeliveryMethod.OnlineAccess),
        };

        if (state == "consented")
        {
            row.RecordOnlineAccess(null, ConsentStatus.Consented, At);
        }

        if (state == "ordered")
        {
            row.RequestMail(null, At);
            row.ConfirmMailOrdered(At);
        }

        // Act
        var result = row.RequestMail(TaxFilingFactory.Create(kind: TaxFilingKind.Mail), At.AddDays(2));

        // Assert
        result.FirstError.Code.ShouldBe(errorCode);
        row.NeedsMail.ShouldBeFalse();
    }

    [Fact(DisplayName = "An order the vendor did not take should be cleared")]
    public void ClearMailRequest_ShouldForgetAnUntakenOrder()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled(delivery: DeliveryMethod.OnlineAccess);
        row.RequestMail(TaxFilingFactory.Create(kind: TaxFilingKind.Mail), At);

        // Act
        row.ClearMailRequest();

        // Assert
        row.MailRequestedAtUtc.ShouldBeNull();
        row.MailFilingId.ShouldBeNull();
        row.NeedsMail.ShouldBeTrue();
    }

    [Fact(DisplayName = "A changed total should flag once and clear when it returns")]
    public void CheckEarnings_ShouldFlagOnce()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled();
        var filed = row.Amounts.Total;

        // Act
        var first = row.CheckEarnings(filed + 1, At);
        var second = row.CheckEarnings(filed + 1, At);
        var flagged = row.NeedsCorrection;
        row.CheckEarnings(filed, At);

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeFalse();
        flagged.ShouldBeTrue();
        row.NeedsCorrection.ShouldBeFalse();
    }

    [Fact(DisplayName = "Marking corrected twice should succeed")]
    public void MarkCorrected_ShouldBeRepeatable()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled();
        var corrected = row.Amounts.Total + 100;
        row.CheckEarnings(corrected, At);

        // Act
        var first = row.MarkCorrected(corrected, FilingActorFactory.ValidId, At);
        var second = row.MarkCorrected(corrected, FilingActorFactory.ValidId, At.AddDays(1));

        // Assert
        first.IsError.ShouldBeFalse();
        second.IsError.ShouldBeFalse();
        row.CorrectedTotal.ShouldBe(corrected);
        row.CorrectedAtUtc.ShouldBe(At);
        row.CheckEarnings(corrected, At).ShouldBeFalse();
    }

    [Fact(DisplayName = "A return that was never flagged should not be marked corrected")]
    public void MarkCorrected_ShouldRefuseAnUnflaggedReturn()
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled();

        // Act
        var result = row.MarkCorrected(row.Amounts.Total, FilingActorFactory.ValidId, At);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.NotFlagged);
    }

    [Fact(DisplayName = "A return put back to Prepared should drop what was recorded about a sent copy")]
    public void ReturnToPrepared_ShouldClearSentData()
    {
        // Arrange
        var row = TaxReturnFactory.CreatePrepared(delivery: DeliveryMethod.OnlineAccess);
        row.MarkSentOutside(At);
        row.RequestMail(null, At);
        row.ConfirmMailOrdered(At);
        row.RecordMailingStatus(MailingStatus.Initiated, At);
        row.CheckEarnings(row.Amounts.Total + 1, At);
        row.MarkCorrected(row.Amounts.Total + 1, FilingActorFactory.ValidId, At);

        // Act
        var result = row.ReturnToPrepared(At.AddDays(1));

        // Assert
        result.IsError.ShouldBeFalse();
        row.SentOutsideAtUtc.ShouldBeNull();
        row.MailRequestedAtUtc.ShouldBeNull();
        row.MailOrderedAtUtc.ShouldBeNull();
        row.MailingStatus.ShouldBeNull();
        row.CorrectedTotal.ShouldBeNull();
        row.CorrectedBy.ShouldBeNull();
        row.CorrectedAtUtc.ShouldBeNull();
    }

    [Theory(DisplayName = "Each alert should be stamped on its own")]
    [InlineData("Rejected", TestDisplayName = "Rejected")]
    [InlineData("Stuck", TestDisplayName = "Stuck")]
    [InlineData("UnknownStatus", TestDisplayName = "Unknown status")]
    [InlineData("MailFailed", TestDisplayName = "Mail failed")]
    [InlineData("FoundSent", TestDisplayName = "Found sent")]
    [InlineData("Reset", TestDisplayName = "Reset")]
    public void MarkAlerted_ShouldBePerAlert(string name)
    {
        // Arrange
        var row = TaxReturnFactory.Create();
        var alert = TaxReturnAlert.FromName(name);

        // Act
        row.MarkAlerted(alert, At);

        // Assert
        TaxReturnAlert.List.Where(row.IsAlerted).ShouldBe([alert]);
    }

    [Fact(DisplayName = "A new status should allow a new stuck alert")]
    public void Transition_ShouldClearStuckAlerts()
    {
        // Arrange
        var row = TaxReturnFactory.Create();
        row.MarkAlerted(TaxReturnAlert.Stuck, At);

        // Act
        row.RecordCreated(TaxReturnFactory.ValidSubmissionId, "record-1", At);

        // Assert
        row.IsAlerted(TaxReturnAlert.Stuck).ShouldBeFalse();
    }

    [Theory(DisplayName = "CanOrderMail should wait a day after an order with no answer")]
    [InlineData(null, true, TestDisplayName = "Never asked")]
    [InlineData(1, false, TestDisplayName = "Asked an hour ago")]
    [InlineData(25, true, TestDisplayName = "Asked a day ago")]
    public void CanOrderMail_ShouldWaitAfterAnUnclearOrder(int? hoursSinceAsked, bool expected)
    {
        // Arrange
        var row = TaxReturnFactory.CreateFiled(delivery: DeliveryMethod.OnlineAccess);
        var now = TaxReturnFactory.ValidAt.AddDays(10);
        if (hoursSinceAsked is { } hours)
        {
            row.RequestMail(null, now.AddHours(-hours)).IsError.ShouldBeFalse();
        }

        // Act
        var result = row.CanOrderMail(now);

        // Assert
        result.ShouldBe(expected);
    }
}
