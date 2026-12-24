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
}
