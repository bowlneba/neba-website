using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.SquadPicker")]
public sealed class PortalSquadTests
{
    [Fact(DisplayName = "Squads should be numbered in the order they bowl, whatever order they arrive in")]
    public void ListFrom_ShouldNumberByStart_WhenSquadsArriveOutOfOrder()
    {
        // Arrange
        var morning = SquadResponseFactory.ValidStartsAt;
        var later = SquadResponseFactory.Create(squadId: "b", startsAt: morning.AddHours(4));
        var earlier = SquadResponseFactory.Create(squadId: "a", startsAt: morning);

        // Act
        var squads = PortalSquad.ListFrom([later, earlier]);

        // Assert
        squads.Select(squad => (squad.Id, squad.Number)).ShouldBe([("a", 1), ("b", 2)]);
    }

    [Theory(DisplayName = "A squad's time should be the Eastern clock time, with no offset")]
    [InlineData(1, -5, TestDisplayName = "January")]
    [InlineData(7, -4, TestDisplayName = "July")]
    public void ListFrom_ShouldKeepTheEasternClockTime(int month, int offsetHours)
    {
        // Arrange
        var startsAt = new DateTimeOffset(2027, month, 9, 9, 0, 0, TimeSpan.FromHours(offsetHours));

        // Act
        var squad = PortalSquad.ListFrom([SquadResponseFactory.Create(startsAt: startsAt)]).Single();

        // Assert
        squad.StartsAt.ShouldBe(new DateTime(2027, month, 9, 9, 0, 0, DateTimeKind.Unspecified));
    }

    [Theory(DisplayName = "Squads should be numbered in order and keep the bowling center's clock time, summer and winter")]
    [InlineData("2027-07-10T09:00:00-04:00", "Saturday, 9:00 AM", TestDisplayName = "summer")]
    [InlineData("2027-01-09T09:00:00-05:00", "Saturday, 9:00 AM", TestDisplayName = "winter")]
    public void ListFrom_ShouldNumberAndKeepClockTime(string startsAt, string when)
    {
        // Arrange
        var start = DateTimeOffset.Parse(startsAt, System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var squads = PortalSquad.ListFrom(
        [
            SquadResponseFactory.Create(squadId: "first", startsAt: start),
            SquadResponseFactory.Create(squadId: "second", startsAt: start.AddHours(4))
        ]);

        // Assert
        squads.Select(squad => (squad.Id, squad.Name)).ShouldBe([("first", "Squad 1"), ("second", "Squad 2")]);
        squads[0].When.ShouldBe(when);
    }
}
