using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Registrations;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Legacy.Registrations;

[UnitTest]
[Component("Legacy")]
public sealed class LegacyRegistrationMappingTests
{
    [Theory(DisplayName = "MapStatus reads Paid as Paid and unpaid as Reserved")]
    [InlineData(true, "Paid", TestDisplayName = "Paid")]
    [InlineData(false, "Reserved", TestDisplayName = "Not paid")]
    public void MapStatus_ShouldFollowPaidFlag(bool paid, string expected)
    {
        // Arrange

        // Act
        var status = LegacyRegistrationMapping.MapStatus(paid);

        // Assert
        status.ShouldBe(RegistrationStatus.FromName(expected));
    }

    [Theory(DisplayName = "MapLane reads a lane number and spot letters")]
    [InlineData("12A", (short)12, "A", TestDisplayName = "One letter")]
    [InlineData("12AA", (short)12, "AA", TestDisplayName = "Two letters")]
    [InlineData(" 7b ", (short)7, "B", TestDisplayName = "Spaces and a small letter")]
    public void MapLane_ShouldReadLane(string assignment, short laneNumber, string spotLetter)
    {
        // Arrange

        // Act
        var lane = LegacyRegistrationMapping.MapLane(assignment);

        // Assert
        lane.ShouldNotBeNull();
        lane.LaneNumber.ShouldBe(laneNumber);
        lane.SpotLetter.ShouldBe(spotLetter);
    }

    [Theory(DisplayName = "MapLane returns null when the assignment cannot be read")]
    [InlineData("", TestDisplayName = "Blank")]
    [InlineData(null, TestDisplayName = "Null")]
    [InlineData("A12", TestDisplayName = "Letter first")]
    [InlineData("0A", TestDisplayName = "Lane zero")]
    [InlineData("100A", TestDisplayName = "Lane 100")]
    public void MapLane_ShouldReturnNull_WhenUnreadable(string? assignment)
    {
        // Arrange

        // Act
        var lane = LegacyRegistrationMapping.MapLane(assignment);

        // Assert
        lane.ShouldBeNull();
    }
}