using System.Globalization;

using ErrorOr;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.TaxReporting.Pay;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayDisplayTests
{
    private static decimal Dec(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    [Theory(DisplayName = "An entry source should read as its label, and an unknown one as itself")]
    [InlineData(TaxPayEntrySourceValues.Registrations, "Paid registrations", TestDisplayName = "Paid registrations")]
    [InlineData("somethingNew", "somethingNew", TestDisplayName = "Unknown")]
    public void SourceLabel_ShouldLabelSource(string source, string expected)
    {
        // Arrange
        // Act
        var label = TaxPayDisplay.SourceLabel(source);

        // Assert
        label.ShouldBe(expected);
    }

    [Theory(DisplayName = "A count gap should read as its label, and an unknown one as itself")]
    [InlineData(TaxPayCountGapValues.Unfinished, "Not finished yet", TestDisplayName = "Unfinished")]
    [InlineData(TaxPayCountGapValues.NoResults, "No results yet", TestDisplayName = "No results")]
    [InlineData(TaxPayCountGapValues.NoRegistrations, "No paid registrations", TestDisplayName = "No registrations")]
    [InlineData("somethingNew", "somethingNew", TestDisplayName = "Unknown")]
    public void GapLabel_ShouldLabelGap(string gap, string expected)
    {
        // Arrange
        // Act
        var label = TaxPayDisplay.GapLabel(gap);

        // Assert
        label.ShouldBe(expected);
    }

    [Theory(DisplayName = "A count gap should read in the middle of a sentence, and an unknown one as itself")]
    [InlineData(TaxPayCountGapValues.Unfinished, "not finished yet", TestDisplayName = "Unfinished")]
    [InlineData(TaxPayCountGapValues.NoResults, "no results yet", TestDisplayName = "No results")]
    [InlineData(TaxPayCountGapValues.NoRegistrations, "no paid registrations", TestDisplayName = "No registrations")]
    [InlineData("somethingNew", "somethingNew", TestDisplayName = "Unknown")]
    public void GapNotice_ShouldDescribeGap(string gap, string expected)
    {
        // Arrange
        // Act
        var notice = TaxPayDisplay.GapNotice(gap);

        // Assert
        notice.ShouldBe(expected);
    }

    [Theory(DisplayName = "Entries should show a grouped number")]
    [InlineData(0, "0", TestDisplayName = "Zero")]
    [InlineData(48, "48", TestDisplayName = "Small")]
    [InlineData(1236, "1,236", TestDisplayName = "Thousands")]
    public void Entries_ShouldShowNumber(int entries, string expected)
    {
        // Arrange
        // Act
        var text = TaxPayDisplay.Entries(entries);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "The suggested total should be rate times entries, rounded half up to the cent")]
    [InlineData("5.50", 1236, "6798.00", TestDisplayName = "Whole result")]
    [InlineData("1.005", 1, "1.01", TestDisplayName = "Half rounds up, not to even")]
    [InlineData("0.025", 1, "0.03", TestDisplayName = "Half rounds up again")]
    [InlineData("0.333", 100, "33.30", TestDisplayName = "Rounds down below half")]
    [InlineData("5.50", 0, "0.00", TestDisplayName = "No entries")]
    public void Suggested_ShouldRoundHalfUp(string rate, int total, string expected)
    {
        // Arrange
        // Act
        var suggested = TaxPayDisplay.Suggested(Dec(rate), total);

        // Assert
        suggested.ShouldBe(Dec(expected));
    }

    [Theory(DisplayName = "An amount above zero, in whole cents, up to 9,999,999.99 should parse")]
    [InlineData("0.01", "0.01", TestDisplayName = "Smallest")]
    [InlineData("1500", "1500", TestDisplayName = "Whole dollars")]
    [InlineData("1500.5", "1500.5", TestDisplayName = "One decimal")]
    [InlineData("9999999.99", "9999999.99", TestDisplayName = "Largest")]
    [InlineData("1,234.50", "1234.50", TestDisplayName = "Thousands comma")]
    public void TryParseAmount_ShouldAccept_WhenValid(string text, string expected)
    {
        // Arrange
        // Act
        var parsed = TaxPayDisplay.TryParseAmount(text, out var amount, out _);

        // Assert
        parsed.ShouldBeTrue();
        amount.ShouldBe(Dec(expected));
    }

    [Theory(DisplayName = "A zero, negative, over-precise, too large or unreadable amount should not parse")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Spaces")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("0.00", TestDisplayName = "Zero cents")]
    [InlineData("-5", TestDisplayName = "Negative")]
    [InlineData("12.345", TestDisplayName = "Three decimals")]
    [InlineData("9999999.995", TestDisplayName = "Three decimals at the top")]
    [InlineData("10000000", TestDisplayName = "Above the maximum")]
    [InlineData("abc", TestDisplayName = "Letters")]
    [InlineData("1e3", TestDisplayName = "Exponent")]
    [InlineData("1.2.3", TestDisplayName = "Two points")]
    [InlineData("1250,00", TestDisplayName = "Comma for the decimal point")]
    [InlineData("12,5", TestDisplayName = "Comma before one digit")]
    [InlineData("1,23,456", TestDisplayName = "Group of two")]
    public void TryParseAmount_ShouldRefuse_WhenInvalid(string text)
    {
        // Arrange
        // Act
        var parsed = TaxPayDisplay.TryParseAmount(text, out _, out _);

        // Assert
        parsed.ShouldBeFalse();
    }

    [Fact(DisplayName = "A missing amount should not parse")]
    public void TryParseAmount_ShouldRefuse_WhenNull()
    {
        // Arrange
        // Act
        var parsed = TaxPayDisplay.TryParseAmount(null, out _, out _);

        // Assert
        parsed.ShouldBeFalse();
    }

    [Theory(DisplayName = "A rate should parse when above zero, and is nothing otherwise")]
    [InlineData("5.50", "5.50", TestDisplayName = "Cents")]
    [InlineData("5", "5", TestDisplayName = "Whole")]
    [InlineData("0.125", "0.125", TestDisplayName = "Three decimals are allowed in a rate")]
    public void ParseRate_ShouldParse_WhenValid(string text, string expected)
    {
        // Arrange
        // Act
        var rate = TaxPayDisplay.ParseRate(text);

        // Assert
        rate.ShouldBe(Dec(expected));
    }

    [Theory(DisplayName = "A rate that is empty, zero, negative or not a number should be nothing")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData(" ", TestDisplayName = "Space")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("-1", TestDisplayName = "Negative")]
    [InlineData("abc", TestDisplayName = "Letters")]
    [InlineData("5,5", TestDisplayName = "Misplaced comma")]
    [InlineData("792281625142643375935439503", TestDisplayName = "Large enough to overflow the total")]
    public void ParseRate_ShouldReturnNull_WhenInvalid(string text)
    {
        // Arrange
        // Act
        var rate = TaxPayDisplay.ParseRate(text);

        // Assert
        rate.ShouldBeNull();
    }

    [Fact(DisplayName = "A validation error should show its own description and a missing bowler fixed text")]
    public void ErrorText_ShouldShowText_ForValidationAndNotFound()
    {
        // Arrange
        var validation = Error.Validation("TaxReporting.SetTaxPayAmount.Validation", "This bowler cannot be chosen.");
        var notFound = Error.NotFound("TaxReporting.SetTaxPayAmount.NotFound", "The requested resource was not found.");

        // Act
        var texts = new[] { validation, notFound }.Select(TaxPayDisplay.ErrorText).ToList();

        // Assert
        texts.ShouldBe(["This bowler cannot be chosen.", "That bowler was not found."]);
    }

    [Fact(DisplayName = "A conflict should say the page was reloaded, whatever the API said")]
    public void ErrorText_ShouldSayReloaded_ForConflict()
    {
        // Arrange
        var conflict = Error.Conflict("TaxReporting.SetTaxPayAmount.Conflict", "The amount changed or was removed. Reload and try again.");

        // Act
        var text = TaxPayDisplay.ErrorText(conflict);

        // Assert
        text.ShouldBe("This changed while you were working. The page was reloaded. Check it, then try again.");
    }

    [Fact(DisplayName = "A permission refusal should say so")]
    public void ErrorText_ShouldSayNoPermission_ForPermissionRefusal()
    {
        // Arrange
        var refusal = Error.Failure(
            "TaxReporting.SetTaxPayAmount.HttpError", "An unexpected error occurred. Please try again.",
            new Dictionary<string, object> { [ApiExecutor.PermissionRefusalKey] = true });

        // Act
        var text = TaxPayDisplay.ErrorText(refusal);

        // Assert
        text.ShouldBe("You do not have permission to do this.");
    }

    [Fact(DisplayName = "Any other failure should say it may or may not have gone through")]
    public void ErrorText_ShouldSayMaybeSent_ForOtherFailures()
    {
        // Arrange
        var failure = Error.Failure("TaxReporting.SetTaxPayAmount.HttpError", "An unexpected error occurred. Please try again.");
        var unauthorized = Error.Unauthorized("TaxReporting.SetTaxPayAmount.Unauthorized", "Your session has expired.");

        // Act
        var texts = new[] { failure, unauthorized }.Select(TaxPayDisplay.ErrorText).ToList();

        // Assert
        texts.ShouldAllBe(text => text == "It may or may not have gone through. Reload and check the list.");
    }

    [Theory(DisplayName = "The by-line should name the person and the Eastern time, with the year only for another year")]
    [InlineData("2027-01-10T03:30:00Z", "by Dana Reyes on Jan 9, 10:30 PM", TestDisplayName = "Still the day before, Eastern")]
    [InlineData("2027-07-01T03:30:00Z", "by Dana Reyes on Jun 30, 11:30 PM", TestDisplayName = "Daylight time")]
    [InlineData("2026-12-30T15:00:00Z", "by Dana Reyes on Dec 30, 2026, 10:00 AM", TestDisplayName = "Another year")]
    public void ByLine_ShouldNameWhoAndEasternTime(string utc, string expected)
    {
        // Arrange
        var at = DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture);
        var now = new DateTimeOffset(2027, 8, 1, 12, 0, 0, TimeSpan.Zero);

        // Act
        var line = TaxPayDisplay.ByLine("Dana Reyes", at, now);

        // Assert
        line.ShouldBe(expected);
    }

    [Theory(DisplayName = "Each refused amount should say why")]
    [InlineData("0", "Enter an amount above $0.00.", TestDisplayName = "Zero")]
    [InlineData("10000000", "The most you can enter is $9,999,999.99.", TestDisplayName = "Too large")]
    [InlineData("1.005", "Use whole cents, like 25.00.", TestDisplayName = "Part of a cent")]
    public void TryParseAmount_ShouldSayWhy_WhenRefused(string text, string expected)
    {
        // Arrange
        // Act
        var parsed = TaxPayDisplay.TryParseAmount(text, out _, out var problem);

        // Assert
        parsed.ShouldBeFalse();
        problem.ShouldBe(expected);
    }

    [Fact(DisplayName = "A rate limit refusal should show the API's own words")]
    public void ErrorText_ShouldUseDescription_WhenRateLimited()
    {
        // Arrange
        var error = ErrorOr.Error.Failure("Api.SetTaxPayAmount.TooManyRequests", "Too many tries.");

        // Act
        var text = TaxPayDisplay.ErrorText(error);

        // Assert
        text.ShouldBe("Too many tries.");
    }
}