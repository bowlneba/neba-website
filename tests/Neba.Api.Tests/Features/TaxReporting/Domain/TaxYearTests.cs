using System.Globalization;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxYearTests
{
    [Fact(DisplayName = "Window should run from January 1 up to, but not including, January 1 of the next year")]
    public void Window_ShouldBeTheHalfOpenCalendarYear()
    {
        // Arrange
        const int year = 2026;

        // Act
        var (start, end) = TaxYear.Window(year);

        // Assert
        start.ShouldBe(new DateOnly(2026, 1, 1));
        end.ShouldBe(new DateOnly(2027, 1, 1));
    }

    [Fact(DisplayName = "Window should contain its first day and exclude the next year's first day")]
    public void Window_Contains_ShouldBeHalfOpen()
    {
        // Arrange
        var window = TaxYear.Window(2026);

        // Act
        var first = window.Contains(new DateOnly(2026, 1, 1));
        var last = window.Contains(new DateOnly(2026, 12, 31));
        var next = window.Contains(new DateOnly(2027, 1, 1));
        var before = window.Contains(new DateOnly(2025, 12, 31));

        // Assert
        first.ShouldBeTrue();
        last.ShouldBeTrue();
        next.ShouldBeFalse();
        before.ShouldBeFalse();
    }

    [Theory(DisplayName = "Containing should give the calendar year in Eastern time, not UTC")]
    [InlineData("2027-01-01T04:59:59Z", 2026, TestDisplayName = "11:59:59 PM Eastern on New Year's Eve is still 2026")]
    [InlineData("2027-01-01T05:00:00Z", 2027, TestDisplayName = "Midnight Eastern starts 2027")]
    [InlineData("2026-01-01T04:59:59Z", 2025, TestDisplayName = "The same edge a year earlier")]
    [InlineData("2026-12-31T23:30:00-05:00", 2026, TestDisplayName = "An Eastern offset is read as the same instant")]
    [InlineData("2026-07-04T03:59:59Z", 2026, TestDisplayName = "Summer time does not move the year")]
    public void Containing_ShouldReturnTheEasternYear(string instant, int expected)
    {
        // Arrange
        var at = DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

        // Act
        var year = TaxYear.Containing(at);

        // Assert
        year.ShouldBe(expected);
    }

    [Fact(DisplayName = "ListedYears should list 2026 onward with events, plus the current year, newest first, once each")]
    public void ListedYears_ShouldListFirstListedYearOnward_WithCurrentYear()
    {
        // Arrange
        int[] yearsWithEvents = [2025, 2026, 2026, 2101, 2027];

        // Act
        var years = TaxYear.ListedYears(yearsWithEvents, 2028);

        // Assert
        years.ShouldBe([2028, 2027, 2026]);
    }
}
