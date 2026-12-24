using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Lanes;

namespace Neba.Website.Tests.Tournaments.Portal.Lanes;

[UnitTest]
[Component("Website.Tournaments.Portal.LaneAssignmentsPage")]
public sealed class SquadLanesMappingExtensionsTests
{
    [Theory(DisplayName = "Both lanes of a pair should give the pair's odd lane")]
    [InlineData(5, 5, TestDisplayName = "Lane 5")]
    [InlineData(6, 5, TestDisplayName = "Lane 6")]
    [InlineData(1, 1, TestDisplayName = "Lane 1")]
    [InlineData(2, 1, TestDisplayName = "Lane 2")]
    public void ToViewModel_ShouldGiveTheOddLane(int lane, int expected)
    {
        // Arrange
        var response = RegistrationResponseFactory.Create(laneNumber: lane);

        // Act
        var result = response.ToViewModel();

        // Assert
        result.FirstLane.ShouldBe(expected);
    }

    [Fact(DisplayName = "A bowler with no lane should have no pair and no spot")]
    public void ToViewModel_ShouldGiveNoPair_WhenThereIsNoLane()
    {
        // Arrange
        var response = SquadRegistrationsResponseFactory.Create(
            registrations: [RegistrationResponseFactory.Create(hasLane: false)]);

        // Act
        var result = response.ToViewModel();

        // Assert
        var bowler = result.NoLane.Single();
        bowler.FirstLane.ShouldBeNull();
        bowler.Place.ShouldBe("no lane yet");
        result.Pairs.ShouldAllBe(pair => pair.Bowlers.Count == 0);
    }

    [Fact(DisplayName = "A box should list the bowlers of both lanes by letter, the doubled letters last")]
    public void ToViewModel_ShouldOrderABoxBySpot()
    {
        // Arrange
        var response = SquadRegistrationsResponseFactory.Create(
            registrations:
            [
                RegistrationResponseFactory.Create(laneNumber: 11, spotLetter: "C"),
                RegistrationResponseFactory.Create(laneNumber: 11, spotLetter: "AA"),
                RegistrationResponseFactory.Create(laneNumber: 12, spotLetter: "A")
            ],
            lanePairs: [LanePairResponseFactory.Create(firstLane: 11)]);

        // Act
        var result = response.ToViewModel();

        // Assert
        result.Pairs.Single().Bowlers.Select(bowler => bowler.SpotLetter).ShouldBe(["A", "C", "AA"]);
    }

    [Theory(DisplayName = "Only a paid registration should be paid")]
    [InlineData("Paid", true, TestDisplayName = "Paid")]
    [InlineData("Reserved", false, TestDisplayName = "Reserved")]
    public void ToViewModel_ShouldMarkPaid(string status, bool expected)
    {
        // Arrange
        var response = RegistrationResponseFactory.Create(status: status);

        // Act
        var result = response.ToViewModel();

        // Assert
        result.IsPaid.ShouldBe(expected);
    }
}
