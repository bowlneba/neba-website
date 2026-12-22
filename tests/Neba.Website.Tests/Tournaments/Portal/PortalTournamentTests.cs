using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.PortalTournament")]
public sealed class PortalTournamentTests
{
    [Theory(DisplayName = "The dates should leave out what both days share")]
    [InlineData("2027-01-16", "2027-01-16", "January 16, 2027", TestDisplayName = "One day")]
    [InlineData("2027-01-16", "2027-01-17", "January 16 to 17, 2027", TestDisplayName = "The same month")]
    [InlineData("2027-01-31", "2027-02-01", "January 31 to February 1, 2027", TestDisplayName = "Two months")]
    [InlineData("2026-12-31", "2027-01-01", "December 31, 2026 to January 1, 2027", TestDisplayName = "Two years")]
    public void FormatDates_ShouldLeaveOutSharedParts_WhenFormatted(string start, string end, string expected)
    {
        // Arrange
        var tournament = PortalTournamentFactory.Create(
            startDate: DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
            endDate: DateOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture));

        // Act
        var dates = tournament.FormatDates();

        // Assert
        dates.ShouldBe(expected);
    }
}