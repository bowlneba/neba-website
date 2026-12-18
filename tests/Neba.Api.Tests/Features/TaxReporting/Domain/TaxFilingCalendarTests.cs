using System.Globalization;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxFilingCalendarTests
{
    [Theory(DisplayName = "Real returns should open January 1 Eastern; sandbox any day")]
    [InlineData("2027-01-01T04:59:00Z", true, false, TestDisplayName = "Real, December 31 Eastern")]
    [InlineData("2027-01-01T05:00:00Z", true, true, TestDisplayName = "Real, January 1")]
    [InlineData("2026-06-01T12:00:00Z", false, true, TestDisplayName = "Sandbox, mid year")]
    public void CanPrepare_ShouldOpenJanuaryFirstEastern(string now, bool filesRealReturns, bool expected)
    {
        // Arrange
        var instant = DateTimeOffset.Parse(now, CultureInfo.InvariantCulture);

        // Act
        var canPrepare = TaxFilingCalendar.CanPrepare(2026, instant, filesRealReturns);

        // Assert
        canPrepare.ShouldBe(expected);
    }

    [Theory(DisplayName = "Required mail should start January 25 Eastern")]
    [InlineData("2027-01-25T04:59:00Z", false, TestDisplayName = "The 24th")]
    [InlineData("2027-01-25T05:00:00Z", true, TestDisplayName = "The 25th")]
    public void IsAutomaticMailDue_ShouldStartOnThe25th(string now, bool expected)
    {
        // Arrange
        var instant = DateTimeOffset.Parse(now, CultureInfo.InvariantCulture);

        // Act
        var due = TaxFilingCalendar.IsAutomaticMailDue(2026, instant);

        // Assert
        due.ShouldBe(expected);
    }

    [Fact(DisplayName = "Each deadline should fall in the year after the tax year")]
    public void Deadlines_ShouldFallInTheNextYear()
    {
        // Arrange
        const int taxYear = 2026;

        // Act
        DateOnly[] dates =
        [
            TaxFilingCalendar.PrepareOpensOn(taxYear), TaxFilingCalendar.AutomaticMailOn(taxYear),
            TaxFilingCalendar.SendBy(taxYear), TaxFilingCalendar.IrsDeadline(TaxForm.Misc1099, taxYear)
        ];

        // Assert
        dates.ShouldBe([new(2027, 1, 1), new(2027, 1, 25), new(2027, 1, 31), new(2027, 3, 31)]);
    }

    [Theory(DisplayName = "The 1099-NEC deadline should be January 31, moved past a weekend")]
    [InlineData(2025, "2026-02-02", TestDisplayName = "A Saturday")]
    [InlineData(2026, "2027-02-01", TestDisplayName = "A Sunday")]
    [InlineData(2027, "2028-01-31", TestDisplayName = "A Monday")]
    public void IrsDeadline_ShouldRollNecPastAWeekend(int taxYear, string expected)
    {
        // Arrange

        // Act
        var deadline = TaxFilingCalendar.IrsDeadline(TaxForm.Nec1099, taxYear);

        // Assert
        deadline.ShouldBe(DateOnly.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));
    }
}
