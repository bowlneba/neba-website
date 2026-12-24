using Neba.Api.Contracts.Tournaments.ListLaneAssignments;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListLaneAssignments;

// Anyone can read this list, so a new field fails here until someone decides it is public.
[UnitTest]
[Component("Tournaments")]
public sealed class ListLaneAssignmentsExposureTests
{
    [Theory(DisplayName = "A response type should expose exactly the agreed properties")]
    [InlineData(typeof(LaneAssignmentsResponse), new[] { "HasEnded", "Squads" }, TestDisplayName = "List")]
    [InlineData(typeof(SquadLaneAssignmentsResponse), new[] { "Bowlers", "SquadId", "StartsAt" }, TestDisplayName = "Squad")]
    [InlineData(typeof(LaneAssignmentResponse), new[] { "BowlerName", "LaneNumber", "SpotLetter" }, TestDisplayName = "Bowler")]
    public void ResponseType_ShouldExposeOnlyAgreedProperties(Type responseType, string[] expected)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(responseType);

        // Act
        var properties = responseType.GetProperties().Select(property => property.Name);

        // Assert
        properties.ShouldBe(expected, ignoreOrder: true);
    }
}
