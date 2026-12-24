using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Tests.Tournaments.Detail.Lanes;

[UnitTest]
[Component("Website.Tournaments.Lanes")]
public sealed class SquadOrderTests
{
    private static readonly DateTimeOffset Nine = new(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5));

    private static readonly LaneSquadViewModel Morning = LaneSquadViewModelFactory.Create(id: "morning", startsAt: Nine);
    private static readonly LaneSquadViewModel Afternoon = LaneSquadViewModelFactory.Create(id: "afternoon", startsAt: Nine.AddHours(4));
    private static readonly LaneSquadViewModel NextDay = LaneSquadViewModelFactory.Create(id: "next-day", startsAt: Nine.AddDays(1));

    // Given out of order on purpose.
    private static readonly LaneSquadViewModel[] Squads = [NextDay, Morning, Afternoon];

    [Theory(DisplayName = "The current squad should be the last to start, until an hour before the next one")]
    [InlineData(-24 * 60, "morning", TestDisplayName = "Days before the first")]
    [InlineData(0, "morning", TestDisplayName = "First starts")]
    [InlineData(179, "morning", TestDisplayName = "An hour and a minute before the second")]
    [InlineData(180, "afternoon", TestDisplayName = "An hour before the second")]
    [InlineData(300, "afternoon", TestDisplayName = "Second bowling")]
    [InlineData(23 * 60, "next-day", TestDisplayName = "An hour before the next day's squad")]
    [InlineData(72 * 60, "next-day", TestDisplayName = "After the last")]
    public void Current_ShouldPickTheSquadThatMattersNow(int minutesAfterNine, string expected)
    {
        // Arrange
        var now = Nine.AddMinutes(minutesAfterNine);

        // Act
        var current = SquadOrder.Current(Squads, now);

        // Assert
        current!.Id.ShouldBe(expected);
    }

    [Fact(DisplayName = "Squads should show the current one first, then later ones, then earlier ones")]
    public void Arrange_ShouldPutCurrentThenLaterThenEarlier()
    {
        // Arrange
        var now = Nine.AddHours(5);

        // Act
        var arranged = SquadOrder.Arrange(Squads, now);

        // Assert
        arranged.Select(squad => squad.Id).ShouldBe(["afternoon", "next-day", "morning"]);
    }

    [Fact(DisplayName = "No squads should arrange to nothing")]
    public void Arrange_ShouldReturnNothing_WhenThereAreNoSquads()
    {
        // Arrange

        // Act
        var arranged = SquadOrder.Arrange([], Nine);

        // Assert
        arranged.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Each squad should be labeled for the time")]
    [InlineData(-60, "morning", "Up next", TestDisplayName = "Next to start")]
    [InlineData(-60, "afternoon", "Later", TestDisplayName = "After the next")]
    [InlineData(1, "morning", "Bowling now", TestDisplayName = "Just started")]
    [InlineData(1, "afternoon", "Up next", TestDisplayName = "Next while one bowls")]
    [InlineData(200, "morning", "Earlier", TestDisplayName = "In the hour before the next")]
    [InlineData(479, "afternoon", "Bowling now", TestDisplayName = "Almost four hours in")]
    [InlineData(480, "afternoon", "Earlier", TestDisplayName = "Four hours after the start")]
    public void Label_ShouldSayWhereTheSquadStands(int minutesAfterNine, string squadId, string expected)
    {
        // Arrange
        var squad = Squads.Single(candidate => candidate.Id == squadId);

        // Act
        var label = SquadOrder.Label(squad, Squads, Nine.AddMinutes(minutesAfterNine));

        // Assert
        label.ShouldBe(expected);
    }
}