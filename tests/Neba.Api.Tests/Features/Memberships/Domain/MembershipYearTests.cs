using System.Globalization;

using Neba.Api.Features.Memberships.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Memberships.Domain;

[UnitTest]
[Component("Memberships")]
public sealed class MembershipYearTests
{
    [Theory(DisplayName = "Today should be the Eastern date")]
    [InlineData("2026-01-01T03:00:00Z", "2025-12-31", TestDisplayName = "Just after UTC midnight in winter is the day before")]
    [InlineData("2026-07-01T03:59:00Z", "2026-06-30", TestDisplayName = "Just before Eastern midnight in summer is the day before")]
    [InlineData("2026-07-01T04:00:00Z", "2026-07-01", TestDisplayName = "Eastern midnight in summer starts the day")]
    public void Today_ShouldBeEasternDate(string instant, string expected)
    {
        // Arrange
        var utc = DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

        // Act
        var today = MembershipYear.Today(utc);

        // Assert
        today.ShouldBe(DateOnly.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Theory(DisplayName = "LatestSelectable should offer next year from 1 November")]
    [InlineData(10, 31, 2026, TestDisplayName = "31 October offers this year")]
    [InlineData(11, 1, 2027, TestDisplayName = "1 November offers next year")]
    public void LatestSelectable_ShouldRollOverInNovember(int month, int day, int expected)
    {
        // Arrange
        var today = new DateOnly(2026, month, day);

        // Act
        var latest = MembershipYear.LatestSelectable(today);

        // Assert
        latest.ShouldBe(expected);
    }

    [Theory(DisplayName = "AsOf should be today, or 31 December of a year that has ended")]
    [InlineData(2025, "2025-12-31", TestDisplayName = "A past year")]
    [InlineData(2026, "2026-06-15", TestDisplayName = "The current year")]
    [InlineData(2027, "2026-06-15", TestDisplayName = "Next year")]
    public void AsOf_ShouldStopAtYearEnd(int year, string expected)
    {
        // Arrange
        var today = new DateOnly(2026, 6, 15);

        // Act
        var asOf = MembershipYear.AsOf(year, today);

        // Assert
        asOf.ShouldBe(DateOnly.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Fact(DisplayName = "MonthStarts should run from November of the year before through December")]
    public void MonthStarts_ShouldHoldFourteenMonths()
    {
        // Arrange

        // Act
        var months = MembershipYear.MonthStarts(2026);

        // Assert
        months.Count.ShouldBe(14);
        months[0].ShouldBe(new DateOnly(2025, 11, 1));
        months[^1].ShouldBe(new DateOnly(2026, 12, 1));
        months.ShouldAllBe(month => month.Day == 1);
    }

    [Fact(DisplayName = "CountByMonth should be null for a month that has not started")]
    public void CountByMonth_ShouldBeNull_WhenMonthHasNotStarted()
    {
        // Arrange
        DateOnly[] starts = [new(2026, 1, 5)];

        // Act
        var count = MembershipYear.CountByMonth(starts, new DateOnly(2026, 7, 1), new DateOnly(2026, 6, 15));

        // Assert
        count.ShouldBeNull();
    }

    [Fact(DisplayName = "CountByMonth should count only starts up to today in the current month")]
    public void CountByMonth_ShouldStopAtToday_InCurrentMonth()
    {
        // Arrange
        DateOnly[] starts = [new(2026, 1, 5), new(2026, 6, 15), new(2026, 6, 16)];

        // Act
        var count = MembershipYear.CountByMonth(starts, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 15));

        // Assert
        count.ShouldBe(2);
    }

    [Fact(DisplayName = "CountByMonth should include earlier starts and stop at the month's end")]
    public void CountByMonth_ShouldCountThroughMonthEnd()
    {
        // Arrange
        DateOnly[] starts = [new(2025, 9, 1), new(2025, 11, 30), new(2025, 12, 1)];

        // Act
        var count = MembershipYear.CountByMonth(starts, new DateOnly(2025, 11, 1), new DateOnly(2026, 6, 15));

        // Assert
        count.ShouldBe(2);
    }
}
