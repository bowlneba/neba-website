using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Tests.Tournaments.Detail.Lanes;

[UnitTest]
[Component("Website.Tournaments.Lanes")]
public sealed class LaneAssignmentMappingExtensionsTests
{
    [Theory(DisplayName = "A lane should fall in the pair that starts on an odd lane")]
    [InlineData(1, "1-2", TestDisplayName = "1")]
    [InlineData(2, "1-2", TestDisplayName = "2")]
    [InlineData(9, "9-10", TestDisplayName = "9")]
    [InlineData(10, "9-10", TestDisplayName = "10")]
    public void ToViewModel_ShouldPairAnOddLaneWithTheNext(int lane, string expected)
    {
        // Arrange
        var response = SquadLaneAssignmentsResponseFactory.Create(
            bowlers: [LaneAssignmentResponseFactory.Create(laneNumber: lane)]);

        // Act
        var squad = response.ToViewModel();

        // Assert
        squad.Rows.ShouldHaveSingleItem().Pair.ShouldBe(expected);
    }

    [Fact(DisplayName = "Rows should be in pair then letter order, with AA after E")]
    public void ToViewModel_ShouldSortByPairThenLetter()
    {
        // Arrange
        var response = SquadLaneAssignmentsResponseFactory.Create(bowlers:
        [
            LaneAssignmentResponseFactory.Create(laneNumber: 1, spotLetter: "C"),
            LaneAssignmentResponseFactory.Create(laneNumber: 2, spotLetter: "AA"),
            LaneAssignmentResponseFactory.Create(laneNumber: 2, spotLetter: "B"),
            LaneAssignmentResponseFactory.Create(laneNumber: 2, spotLetter: "E")
        ]);

        // Act
        var squad = response.ToViewModel();

        // Assert
        squad.Rows.Select(row => row.SpotLetter).ShouldBe(["B", "C", "E", "AA"]);
    }

    [Fact(DisplayName = "The list should map its squads in order")]
    public void ToViewModel_ShouldMapTheList()
    {
        // Arrange
        var response = LaneAssignmentsResponseFactory.Create(squads: [.. SquadLaneAssignmentsResponseFactory.Bogus(2, 4101)]);

        // Act
        var lanes = response.ToViewModel();

        // Assert
        lanes.HasEnded.ShouldBeFalse();
        lanes.HasLanes.ShouldBeTrue();
        lanes.Squads.Select(squad => squad.Id).ShouldBe(response.Squads.Select(squad => squad.SquadId));
    }

    [Fact(DisplayName = "A squad's heading should read as a day and time")]
    public void Heading_ShouldReadAsDayAndTime()
    {
        // Arrange
        var squad = LaneSquadViewModelFactory.Create(startsAt: new(2027, 1, 9, 13, 0, 0, TimeSpan.FromHours(-5)));

        // Act
        var heading = squad.Heading;

        // Assert
        heading.ShouldBe("Saturday, January 9, 1:00 PM");
    }
}
