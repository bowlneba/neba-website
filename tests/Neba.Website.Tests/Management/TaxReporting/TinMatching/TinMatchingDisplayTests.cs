using ErrorOr;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.TinMatching;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Management.TaxReporting.TinMatching;

[UnitTest]
[Component("Website.Management.TinMatching")]
public sealed class TinMatchingDisplayTests
{
    [Theory(DisplayName = "Every TIN status should have its own label and pill, and an unknown one stay as sent")]
    [InlineData(TinStatusValues.NoSsn, "No SSN", "mgmt-pill-bad", TestDisplayName = "No SSN")]
    [InlineData(TinStatusValues.Unverified, "Unverified", null, TestDisplayName = "Unverified")]
    [InlineData(TinStatusValues.Pending, "Pending", "mgmt-pill-warn", TestDisplayName = "Pending")]
    [InlineData(TinStatusValues.Verified, "Verified", "mgmt-pill-good", TestDisplayName = "Verified")]
    [InlineData(TinStatusValues.ManuallyVerified, "Manually verified", "mgmt-pill-good", TestDisplayName = "Manually verified")]
    [InlineData(TinStatusValues.Failed, "Failed", "mgmt-pill-bad", TestDisplayName = "Failed")]
    [InlineData("somethingNew", "somethingNew", null, TestDisplayName = "Unknown")]
    public void StatusLabel_ShouldNameStatus(string status, string label, string? pill)
    {
        // Arrange & Act
        var actual = (TinMatchingDisplay.StatusLabel(status), TinMatchingDisplay.PillClass(status));

        // Assert
        actual.ShouldBe((label, pill));
    }

    [Theory(DisplayName = "A check's result should say what happened, with its severity")]
    [InlineData(TinStatusValues.Verified, "TaxBandits matched the name and SSN. Verified.", "Success", TestDisplayName = "Verified")]
    [InlineData(TinStatusValues.Failed, "The check failed. See the record.", "Warning", TestDisplayName = "Failed")]
    [InlineData(TinStatusValues.Pending, "Sent to TaxBandits. No answer yet.", "Info", TestDisplayName = "Pending")]
    [InlineData(TinStatusValues.Unverified, "The check did not finish. See the record.", "Warning", TestDisplayName = "Anything else")]
    public void Result_ShouldDescribeOutcome(string status, string message, string severity)
    {
        // Arrange & Act
        var result = TinMatchingDisplay.Result(status);

        // Assert
        result.Message.ShouldBe(message);
        result.Severity.ToString().ShouldBe(severity);
    }

    [Theory(DisplayName = "Each check code should have the text that belongs to it")]
    [InlineData(TinCheckCodeValues.NoCredit, "lack of credit", TestDisplayName = "No credit")]
    [InlineData(TinCheckCodeValues.RateLimited, "limiting requests", TestDisplayName = "Rate limited")]
    [InlineData(TinCheckCodeValues.ServiceUnavailable, "could not be reached", TestDisplayName = "Unavailable")]
    [InlineData(TinCheckCodeValues.SubmissionRejected, "refused the request", TestDisplayName = "Rejected")]
    [InlineData(TinCheckCodeValues.NameNotSendable, "cannot take this name", TestDisplayName = "Name not sendable")]
    [InlineData(TinCheckCodeValues.Canceled, "canceled the check", TestDisplayName = "Canceled")]
    [InlineData(TinCheckCodeValues.NotReceived, "never received", TestDisplayName = "Not received")]
    [InlineData(TinCheckCodeValues.UnknownStatus, "does not know", TestDisplayName = "Unknown status")]
    [InlineData(TinCheckCodeValues.Overdue, "after 24 hours", TestDisplayName = "Overdue")]
    public void CheckCodeText_ShouldMatchItsCode(string code, string phrase)
    {
        // Arrange & Act
        var text = TinMatchingDisplay.CheckCodeText(code);

        // Assert
        text.ShouldContain(phrase);
    }

    [Fact(DisplayName = "Every check code should have its own plain text, and an unknown one the fallback")]
    public void CheckCodeText_ShouldNameEveryCode()
    {
        // Arrange
        var codes = typeof(TinCheckCodeValues).GetFields()
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();

        // Act
        var texts = codes.Select(TinMatchingDisplay.CheckCodeText).ToList();
        var fallback = TinMatchingDisplay.CheckCodeText("somethingNew");

        // Assert
        codes.ShouldNotBeEmpty();
        fallback.ShouldBe("The last check did not finish.");
        texts.ShouldNotContain(fallback);
        texts.Distinct().Count().ShouldBe(codes.Count);
    }

    [Theory(DisplayName = "Every owned field should have a label")]
    [InlineData(OwnedFieldValues.FirstName, "First name", TestDisplayName = "First name")]
    [InlineData(OwnedFieldValues.MiddleName, "Middle name", TestDisplayName = "Middle name")]
    [InlineData(OwnedFieldValues.LastName, "Last name", TestDisplayName = "Last name")]
    [InlineData(OwnedFieldValues.Suffix, "Suffix", TestDisplayName = "Suffix")]
    [InlineData(OwnedFieldValues.Ssn, "SSN", TestDisplayName = "SSN")]
    [InlineData("somethingNew", "somethingNew", TestDisplayName = "Unknown")]
    public void FieldLabel_ShouldNameField(string field, string expected)
    {
        // Arrange & Act
        var label = TinMatchingDisplay.FieldLabel(field);

        // Assert
        label.ShouldBe(expected);
    }

    [Theory(DisplayName = "Every history action should have a label")]
    [InlineData(TaxProfileActionValues.ManuallyVerified, "Verified manually", TestDisplayName = "Verified")]
    [InlineData(TaxProfileActionValues.LegalNameChanged, "Legal name changed", TestDisplayName = "Renamed")]
    [InlineData(TaxProfileActionValues.NicknameChanged, "Nickname changed", TestDisplayName = "Nickname")]
    [InlineData(TaxProfileActionValues.ReturnedToSoftware, "Returned to the Software", TestDisplayName = "Returned")]
    [InlineData("somethingNew", "somethingNew", TestDisplayName = "Unknown")]
    public void ActionLabel_ShouldNameAction(string action, string expected)
    {
        // Arrange & Act
        var label = TinMatchingDisplay.ActionLabel(action);

        // Assert
        label.ShouldBe(expected);
    }

    [Theory(DisplayName = "ErrorText should pass on the API's reason, and hide anything else")]
    [InlineData("conflict", "Say this.", TestDisplayName = "Conflict")]
    [InlineData("validation", "Say this.", TestDisplayName = "Validation")]
    [InlineData("tooMany", "Say this.", TestDisplayName = "Too many requests")]
    [InlineData("permission", "You don't have permission to do that.", TestDisplayName = "Plain 403")]
    [InlineData("failure", "It may or may not have gone through. Reload to check.", TestDisplayName = "Anything else")]
    public void ErrorText_ShouldDescribeError(string kind, string expected)
    {
        // Arrange
        var error = kind switch
        {
            "conflict" => Error.Conflict("Api.Op.Conflict", "Say this."),
            "validation" => Error.Validation("Api.Op.Validation", "Say this."),
            "tooMany" => Error.Failure("Api.Op.TooManyRequests", "Say this."),
            "permission" => Error.Failure(
                "Api.Op.HttpError", "Raw", new Dictionary<string, object> { [ApiExecutor.PermissionRefusalKey] = true }),
            _ => Error.Failure("Api.Op.Exception", "Raw exception text"),
        };

        // Act
        var text = TinMatchingDisplay.ErrorText(error);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "LegalName should put the last name first and add what is there")]
    [InlineData(null, null, "Smith, David", TestDisplayName = "No middle or suffix")]
    [InlineData("Lee", null, "Smith, David Lee", TestDisplayName = "Middle")]
    [InlineData("Lee", "Jr.", "Smith, David Lee, Jr.", TestDisplayName = "Middle and suffix")]
    public void LegalName_ShouldFormatName(string? middle, string? suffix, string expected)
    {
        // Arrange
        var profile = TaxProfileResponseFactory.Create(middleName: middle, suffix: suffix);

        // Act
        var name = TinMatchingDisplay.LegalName(profile);

        // Assert
        name.ShouldBe(expected);
    }
}