using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Samples;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.SampleAreas")]
public sealed class SampleAreasTests
{
    [Fact(DisplayName = "Every sample area is marked a placeholder, and the real areas are not")]
    public void All_ShouldBePlaceholders_WhenComparedWithRealArea()
    {
        // Arrange
        var real = TournamentAreas.LanePattern;

        // Act
        var samples = SampleAreas.All;

        // Assert
        samples.ShouldAllBe(area => area.IsPlaceholder);
        real.IsPlaceholder.ShouldBeFalse();
        TournamentAreas.LaneAssignments.IsPlaceholder.ShouldBeFalse();
    }
}