using System.Globalization;

using Microsoft.Extensions.Time.Testing;

using Neba.ServiceDefaults.Time;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Time;

[UnitTest]
[Component("Time")]
public sealed class NebaTimeTests
{
    [Theory(DisplayName = "ToEastern should use the offset in force on each side of a daylight saving change")]
    [InlineData("2027-03-14T06:59:00+00:00", "2027-03-14T01:59:00-05:00", TestDisplayName = "Before spring forward")]
    [InlineData("2027-03-14T07:00:00+00:00", "2027-03-14T03:00:00-04:00", TestDisplayName = "After spring forward")]
    [InlineData("2027-11-07T05:30:00+00:00", "2027-11-07T01:30:00-04:00", TestDisplayName = "First 1:30 of fall back")]
    [InlineData("2027-11-07T06:30:00+00:00", "2027-11-07T01:30:00-05:00", TestDisplayName = "Second 1:30 of fall back")]
    public void ToEastern_ShouldUseOffsetInForce_WhenClocksChange(string utc, string expected)
    {
        // Arrange
        var instant = DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture);
        var expectedEastern = DateTimeOffset.Parse(expected, CultureInfo.InvariantCulture);

        // Act
        var eastern = NebaTime.ToEastern(instant);

        // Assert
        eastern.ShouldBe(expectedEastern);
        eastern.Offset.ShouldBe(expectedEastern.Offset);
    }

    [Theory(DisplayName = "FromEasternClock should resolve ordinary, skipped and repeated clock times")]
    [InlineData("2027-01-15T09:00:00", "2027-01-15T09:00:00-05:00", TestDisplayName = "Winter")]
    [InlineData("2027-07-15T09:00:00", "2027-07-15T09:00:00-04:00", TestDisplayName = "Summer")]
    [InlineData("2027-03-14T02:30:00", "2027-03-14T03:30:00-04:00", TestDisplayName = "Skipped time moves forward")]
    [InlineData("2027-11-07T01:30:00", "2027-11-07T01:30:00-05:00", TestDisplayName = "Repeated time is standard time")]
    public void FromEasternClock_ShouldResolveClockTime_WhenGivenEasternReading(string clockTime, string expected)
    {
        // Arrange
        var local = DateTime.Parse(clockTime, CultureInfo.InvariantCulture);
        var expectedEastern = DateTimeOffset.Parse(expected, CultureInfo.InvariantCulture);

        // Act
        var eastern = NebaTime.FromEasternClock(local);

        // Assert
        eastern.ShouldBe(expectedEastern);
        eastern.Offset.ShouldBe(expectedEastern.Offset);
    }

    [Theory(DisplayName = "DateAndTimeOf should return the Eastern date and clock time of an instant")]
    [InlineData("2025-07-12T13:00:00+00:00", "2025-07-12", "09:00", TestDisplayName = "Summer")]
    [InlineData("2026-01-15T14:00:00+00:00", "2026-01-15", "09:00", TestDisplayName = "Winter")]
    [InlineData("2026-07-15T01:30:00+00:00", "2026-07-14", "21:30", TestDisplayName = "UTC is already tomorrow in summer")]
    [InlineData("2026-01-16T02:30:00+00:00", "2026-01-15", "21:30", TestDisplayName = "UTC is already tomorrow in winter")]
    [InlineData("2025-07-12T22:00:00+09:00", "2025-07-12", "09:00", TestDisplayName = "Input offset is ignored")]
    [InlineData("2027-03-14T07:30:00+00:00", "2027-03-14", "03:30", TestDisplayName = "Just after the skipped hour")]
    [InlineData("2027-11-07T07:00:00+00:00", "2027-11-07", "02:00", TestDisplayName = "After the repeated hour")]
    public void DateAndTimeOf_ShouldReturnEasternDateAndTime_WhenGivenAnInstant(string instant, string expectedDate, string expectedTime)
    {
        // Arrange
        var value = DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

        // Act
        var (date, time) = NebaTime.DateAndTimeOf(value);

        // Assert
        date.ShouldBe(DateOnly.Parse(expectedDate, CultureInfo.InvariantCulture));
        time.ShouldBe(TimeOnly.Parse(expectedTime, CultureInfo.InvariantCulture));
    }

    [Fact(DisplayName = "Today should return the Eastern date when UTC is already on the next day")]
    public void Today_ShouldReturnEasternDate_WhenUtcIsTheNextDay()
    {
        // Arrange
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 1, 16, 2, 0, 0, TimeSpan.Zero));

        // Act
        var today = NebaTime.Today(clock);

        // Assert
        today.ShouldBe(new DateOnly(2027, 1, 15));
    }

    [Theory(DisplayName = "DateOf should return the Eastern calendar date of an instant")]
    [InlineData("2027-01-01T04:59:00+00:00", "2026-12-31", TestDisplayName = "Last minute of the Eastern year")]
    [InlineData("2027-01-01T05:00:00+00:00", "2027-01-01", TestDisplayName = "First minute of the Eastern year")]
    public void DateOf_ShouldReturnEasternDate_WhenNearMidnight(string instant, string expected)
    {
        // Arrange
        var value = DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

        // Act
        var date = NebaTime.DateOf(value);

        // Assert
        date.ShouldBe(DateOnly.Parse(expected, CultureInfo.InvariantCulture));
    }

#nullable disable
    [Fact(DisplayName = "Today should reject a missing clock")]
    public void Today_ShouldThrow_WhenClockIsNull()
    {
        // Arrange
        TimeProvider clock = null;

        // Act
        DateOnly ReadToday() => NebaTime.Today(clock);

        // Assert
        Should.Throw<ArgumentNullException>(() => ReadToday());
    }
#nullable enable
}