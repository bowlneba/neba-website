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

    [Fact(DisplayName = "Each bowler should take the name and color of their side cut")]
    public void ToViewModel_ShouldGiveEachBowlerTheirSideCut()
    {
        // Arrange
        var sideCut = SquadSideCutResponseFactory.Create(name: "Women", color: "#F9A6D8");
        var response = SquadRegistrationsResponseFactory.Create(
            registrations:
            [
                RegistrationResponseFactory.Create(laneNumber: 1, sideCutId: sideCut.SideCutId),
                RegistrationResponseFactory.Create(laneNumber: 3, sideCutUnknown: true)
            ],
            lanePairs: [LanePairResponseFactory.Create(firstLane: 1), LanePairResponseFactory.Create(firstLane: 3)],
            sideCuts: [sideCut]);

        // Act
        var result = response.ToViewModel();

        // Assert
        result.SideCuts.Select(cut => cut.Name).ShouldBe(["Women"]);
        var bowlers = result.Registrations.ToList();
        (bowlers[0].SideCutName, bowlers[0].SideCutColor, bowlers[0].SideCutUnknown).ShouldBe(("Women", "#F9A6D8", false));
        (bowlers[1].SideCutName, bowlers[1].SideCutColor, bowlers[1].SideCutUnknown).ShouldBe((null, null, true));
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

    [Theory(DisplayName = "A bowler's name and each mark should carry over to its own field")]
    [InlineData(true, false, false, TestDisplayName = "Membership")]
    [InlineData(false, true, false, TestDisplayName = "Re-entry")]
    [InlineData(false, false, true, TestDisplayName = "Hall of Fame")]
    public void ToViewModel_ShouldKeepTheMarksApart(bool membership, bool reentry, bool hallOfFame)
    {
        // Arrange
        var response = RegistrationResponseFactory.Create(
            registrationId: "r1", bowlerName: "Pat Jones",
            boughtMembership: membership, isReentry: reentry, hallOfFame: hallOfFame);

        // Act
        var result = response.ToViewModel();

        // Assert
        result.RegistrationId.ShouldBe("r1");
        result.BowlerName.ShouldBe("Pat Jones");
        result.BoughtMembership.ShouldBe(membership);
        result.IsReentry.ShouldBe(reentry);
        result.HallOfFame.ShouldBe(hallOfFame);
    }

    [Theory(DisplayName = "A pair's most and whether every pair is known should carry over")]
    [InlineData(4, true, TestDisplayName = "Known")]
    [InlineData(null, false, TestDisplayName = "Not known")]
    public void ToViewModel_ShouldGiveThePairLimits(int? most, bool allKnown)
    {
        // Arrange
        var response = SquadRegistrationsResponseFactory.Create(
            lanePairs: [LanePairResponseFactory.Create(firstLane: 5, maxBowlers: most, hasMax: most is not null)],
            allPairsKnown: allKnown);

        // Act
        var result = response.ToViewModel();

        // Assert
        result.Pairs.Single(pair => pair.FirstLane == 5).MaxBowlers.ShouldBe(most);
        result.AllPairsKnown.ShouldBe(allKnown);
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