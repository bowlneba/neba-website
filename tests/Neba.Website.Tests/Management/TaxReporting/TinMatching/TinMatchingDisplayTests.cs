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
    [Fact(DisplayName = "Every TIN status should have a label, and an unknown one should stay as sent")]
    public void StatusLabel_ShouldNameEveryStatus()
    {
        // Arrange
        var statuses = TinStatusValues.All;

        // Act
        var labels = statuses.Select(TinMatchingDisplay.StatusLabel).ToList();

        // Assert
        labels.ShouldBe(["No SSN", "Unverified", "Pending", "Verified", "Manually verified", "Failed"], ignoreOrder: true);
        TinMatchingDisplay.StatusLabel("somethingNew").ShouldBe("somethingNew");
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
