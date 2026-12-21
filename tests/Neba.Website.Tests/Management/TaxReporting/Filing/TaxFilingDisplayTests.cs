using System.Globalization;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.TaxReporting.Filing;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxFilingDisplayTests
{
    [Theory(DisplayName = "January to April Eastern should open the year just ended")]
    [InlineData("2027-01-01T04:59:00Z", 2026, TestDisplayName = "Still December Eastern")]
    [InlineData("2027-01-10T15:00:00Z", 2026, TestDisplayName = "January")]
    [InlineData("2027-05-01T03:59:00Z", 2026, TestDisplayName = "Still April Eastern")]
    [InlineData("2027-05-01T04:00:00Z", 2027, TestDisplayName = "May")]
    public void DefaultYear_ShouldFollowEasternMonth(string utc, int expected)
    {
        // Arrange
        var now = DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture);

        // Act
        var year = TaxFilingDisplay.DefaultYear(now);

        // Assert
        year.ShouldBe(expected);
    }

    [Theory(DisplayName = "Each filing failure should have its own wording")]
    [InlineData(TaxFilingFailureValues.NotSent, TaxFilingKindValues.File, "Some may already have been sent.", TestDisplayName = "Not sent, File")]
    [InlineData(TaxFilingFailureValues.NotSent, TaxFilingKindValues.Prepare, "Nothing was sent to the IRS.", TestDisplayName = "Not sent, Prepare")]
    [InlineData(TaxFilingFailureValues.NoCredit, TaxFilingKindValues.File, "Some may already have been sent.", TestDisplayName = "No credit, File")]
    [InlineData(TaxFilingFailureValues.NoCredit, TaxFilingKindValues.Prepare, "credit ran out. Add credit in TaxBandits, then try again.", TestDisplayName = "No credit, Prepare")]
    [InlineData(TaxFilingFailureValues.RateLimited, TaxFilingKindValues.File, "limiting requests", TestDisplayName = "Rate limited")]
    [InlineData(TaxFilingFailureValues.Refused, TaxFilingKindValues.File, "website@bowlneba.com", TestDisplayName = "Refused")]
    [InlineData(TaxFilingFailureValues.ResultUnknown, TaxFilingKindValues.File, "checking what was sent. Do not send again", TestDisplayName = "Unknown, File")]
    [InlineData(TaxFilingFailureValues.ResultUnknown, TaxFilingKindValues.Prepare, "checking what was created.", TestDisplayName = "Unknown, Prepare")]
    [InlineData(TaxFilingFailureValues.TimedOut, TaxFilingKindValues.File, "did not finish in time", TestDisplayName = "Timed out")]
    [InlineData(TaxFilingFailureValues.NotAuthorized, TaxFilingKindValues.File, "no two-factor proof", TestDisplayName = "Not authorized")]
    [InlineData(TaxFilingFailureValues.OutOfDate, TaxFilingKindValues.File, "Discard it and prepare again.", TestDisplayName = "Out of date")]
    [InlineData("somethingNew", TaxFilingKindValues.File, "The action did not finish.", TestDisplayName = "Unknown code")]
    public void FailureText_ShouldExplainCode(string code, string kind, string expected)
    {
        // Arrange
        // Act
        var text = TaxFilingDisplay.FailureText(code, kind);

        // Assert
        text.ShouldContain(expected);
    }

    [Theory(DisplayName = "A rejected or errored return should name the field and code")]
    [InlineData(TaxReturnStatusValues.Rejected, "TIN", "Rejected: the IRS did not accept the SSN (F00-1). Fix it, then prepare again.", TestDisplayName = "Rejected SSN")]
    [InlineData(TaxReturnStatusValues.Error, "FirstNm", "Error: TaxBandits refused the first name (F00-1). Prepare again after fixing it.", TestDisplayName = "Error name")]
    [InlineData(TaxReturnStatusValues.Error, "Other", "Error: TaxBandits refused the return (F00-1). Prepare again after fixing it.", TestDisplayName = "Unknown field")]
    public void ProblemText_ShouldNameField(string status, string field, string expected)
    {
        // Arrange
        var row = TaxFilingHost.Return(status) with { ErrorCode = "F00-1", ErrorField = field };

        // Act
        var text = TaxFilingDisplay.ProblemText(row);

        // Assert
        text.ShouldBe(expected);
    }

    [Fact(DisplayName = "A ZIP code refused for its state should say it must match the state")]
    public void ProblemText_ShouldSayZipMustMatchState()
    {
        // Arrange
        var row = TaxFilingHost.Return(TaxReturnStatusValues.Error) with { ErrorCode = "R00-000185", ErrorField = "ZipCd" };

        // Act
        var text = TaxFilingDisplay.ProblemText(row);

        // Assert
        text.ShouldBe("Error: TaxBandits refused the ZIP code (R00-000185): it must match the state. Prepare again after fixing it.");
    }

    [Theory(DisplayName = "A sent return should say where its copy stands")]
    [InlineData(TaxReturnStatusValues.Filing, DeliveryMethodValues.OnlineAccess, null, null, "Sent; no answer yet", TestDisplayName = "Filing")]
    [InlineData(TaxReturnStatusValues.Filed, DeliveryMethodValues.PostalOnly, null, null, "Goes by mail", TestDisplayName = "Mail only")]
    [InlineData(TaxReturnStatusValues.Filed, DeliveryMethodValues.PostalAndOnline, null, null, "Goes by email and mail", TestDisplayName = "Both")]
    [InlineData(TaxReturnStatusValues.Filed, DeliveryMethodValues.OnlineAccess, OnlineAccessStatusValues.EmailSent, null, "Email sent; waiting for consent", TestDisplayName = "Emailed")]
    [InlineData(TaxReturnStatusValues.Filed, DeliveryMethodValues.OnlineAccess, OnlineAccessStatusValues.Created, null, "Email not sent yet", TestDisplayName = "Not emailed")]
    [InlineData(TaxReturnStatusValues.Accepted, DeliveryMethodValues.OnlineAccess, null, ConsentStatusValues.Consented, "Consented online", TestDisplayName = "Consented")]
    public void SentDetail_ShouldDescribeDelivery(string status, string delivery, string? online, string? consent, string expected)
    {
        // Arrange
        var row = TaxFilingHost.Return(status) with { Delivery = delivery, OnlineAccessStatus = online, ConsentStatus = consent };

        // Act
        var text = TaxFilingDisplay.SentDetail(TaxFormValues.Misc1099, row);

        // Assert
        text.ShouldBe(expected);
    }

    [Fact(DisplayName = "An ordered or requested mail copy, and a needed correction, should show first")]
    public void SentDetail_ShouldPreferCorrectionThenMail()
    {
        // Arrange
        var ordered = TaxFilingHost.Return(TaxReturnStatusValues.Filed) with
        {
            MailOrderedAtUtc = new DateTimeOffset(2027, 1, 25, 14, 0, 0, TimeSpan.Zero),
        };
        var requested = TaxFilingHost.Return(TaxReturnStatusValues.Filed) with { MailRequestedAtUtc = ordered.MailOrderedAtUtc };
        var changed = ordered with { NeedsCorrection = true, CurrentTotalAmount = 2_750m };

        // Act
        var texts = new[] { ordered, requested, changed }.Select(row => TaxFilingDisplay.SentDetail(TaxFormValues.Misc1099, row)).ToList();

        // Assert
        texts.ShouldBe(
        [
            "Mail ordered Jan 25",
            "Mail asked for; waiting for TaxBandits to confirm",
            "Correct in TaxBandits: earnings changed to $2,750.00",
        ]);
    }

    [Theory(DisplayName = "An out-of-date draft should say what changed")]
    [InlineData(StaleDraftReasonValues.Amount, "Amount changed: now $2,750.00", TestDisplayName = "Amount")]
    [InlineData(StaleDraftReasonValues.Name, "Name changed", TestDisplayName = "Name")]
    [InlineData(StaleDraftReasonValues.Email, "Email changed", TestDisplayName = "Email")]
    [InlineData(StaleDraftReasonValues.Address, "Address changed", TestDisplayName = "Address")]
    [InlineData(StaleDraftReasonValues.Ssn, "SSN changed", TestDisplayName = "SSN")]
    [InlineData(StaleDraftReasonValues.NoLongerEligible, "Can no longer be filed", TestDisplayName = "Not eligible")]
    public void StaleReason_ShouldDescribeChange(string reason, string expected)
    {
        // Arrange
        // Act
        var text = TaxFilingDisplay.StaleReason(TaxFormValues.Misc1099, reason, 2_750m);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "FormName should name each form as staff know it, and an unknown one as itself")]
    [InlineData(TaxFormValues.Misc1099, "1099-MISC", TestDisplayName = "MISC")]
    [InlineData(TaxFormValues.Nec1099, "1099-NEC", TestDisplayName = "NEC")]
    [InlineData("1099-new", "1099-new", TestDisplayName = "Unknown")]
    public void FormName_ShouldNameForm(string form, string expected)
    {
        // Arrange
        // Act
        var name = TaxFilingDisplay.FormName(form);

        // Assert
        name.ShouldBe(expected);
    }

    [Fact(DisplayName = "An out-of-date NEC draft should say the pay changed, with the current pay")]
    public void StaleReason_ShouldSayPayChanged_ForNec()
    {
        // Arrange
        // Act
        var text = TaxFilingDisplay.StaleReason(TaxFormValues.Nec1099, StaleDraftReasonValues.Amount, 2_750m);

        // Assert
        text.ShouldBe("Pay changed: now $2,750.00");
    }

    [Fact(DisplayName = "A sent NEC return that needs correction should say pay changed, with the current pay")]
    public void SentDetail_ShouldSayPayChanged_ForNec()
    {
        // Arrange
        var row = TaxFilingHost.NecReturn(TaxReturnStatusValues.Accepted) with { NeedsCorrection = true, CurrentPay = 2_900m };

        // Act
        var text = TaxFilingDisplay.SentDetail(TaxFormValues.Nec1099, row);

        // Assert
        text.ShouldBe("Correct in TaxBandits: pay changed to $2,900.00");
    }
}