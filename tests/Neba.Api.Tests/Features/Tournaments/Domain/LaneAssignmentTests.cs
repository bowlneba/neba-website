using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments.Registration")]
public sealed class LaneAssignmentTests
{
    [Theory(DisplayName = "Create accepts lanes 1 to 99 with one or two letters")]
    [InlineData((short)1, "A", TestDisplayName = "Lowest lane")]
    [InlineData((short)12, "E", TestDisplayName = "Two-digit lane")]
    [InlineData((short)99, "AA", TestDisplayName = "Highest lane, two letters")]
    public void Create_ShouldReturnLaneAssignment_WhenInputIsValid(short laneNumber, string spotLetter)
    {
        // Arrange

        // Act
        var result = LaneAssignment.Create(laneNumber, spotLetter);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.LaneNumber.ShouldBe(laneNumber);
        result.Value.SpotLetter.ShouldBe(spotLetter);
    }

    [Fact(DisplayName = "Create trims and capitalizes the spot letter")]
    public void Create_ShouldTrimAndCapitalizeSpotLetter()
    {
        // Arrange

        // Act
        var result = LaneAssignment.Create(7, " b ");

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.SpotLetter.ShouldBe("B");
    }

    [Theory(DisplayName = "Create refuses a lane or spot letter outside the rules")]
    [InlineData((short)0, "A", TestDisplayName = "Lane 0")]
    [InlineData((short)100, "A", TestDisplayName = "Lane 100")]
    [InlineData((short)12, "", TestDisplayName = "No letter")]
    [InlineData((short)12, "AAA", TestDisplayName = "Three letters")]
    [InlineData((short)12, "1", TestDisplayName = "A digit")]
    public void Create_ShouldReturnError_WhenInputIsInvalid(short laneNumber, string spotLetter)
    {
        // Arrange

        // Act
        var result = LaneAssignment.Create(laneNumber, spotLetter);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Registration.LaneAssignment.Invalid");
    }

    [Fact(DisplayName = "ToString joins the lane number and spot letter")]
    public void ToString_ShouldReturnLaneAndSpot()
    {
        // Arrange
        var assignment = LaneAssignment.Create(12, "A").Value;

        // Act
        var result = assignment.ToString();

        // Assert
        result.ShouldBe("12A");
    }
}