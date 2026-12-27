using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.BowlingCenters;

namespace Neba.Website.Tests.Management.BowlingCenters;

[UnitTest]
[Component("Website.Management.BowlingCenters")]
public sealed class LaneTotalsTests
{
    [Theory(DisplayName = "Each lane in a whole range should count once")]
    [InlineData(1, 22, 27, 60, 56, TestDisplayName = "A gap")]
    [InlineData(1, 10, 5, 14, 14, TestDisplayName = "An overlap")]
    [InlineData(1, 10, null, 20, 10, TestDisplayName = "A blank first lane")]
    [InlineData(1, 10, 11, null, 10, TestDisplayName = "A blank last lane")]
    [InlineData(1, 10, 20, 15, 10, TestDisplayName = "A reversed range")]
    [InlineData(1, 10, 11, 201, 10, TestDisplayName = "Past lane 200")]
    [InlineData(1, 10, 0, 20, 10, TestDisplayName = "Before lane 1")]
    public void From_ShouldCountLanes(int? firstStart, int? firstEnd, int? secondStart, int? secondEnd, int lanes)
    {
        // Arrange
        (int?, int?)[] ranges = [(firstStart, firstEnd), (secondStart, secondEnd)];

        // Act
        var totals = LaneTotals.From(ranges);

        // Assert
        totals.Lanes.ShouldBe(lanes);
    }

    [Theory(DisplayName = "The totals should read in the singular and the plural")]
    [InlineData(2, "2 lanes, 1 pair", "2 lanes (1 pair)", TestDisplayName = "One pair")]
    [InlineData(60, "60 lanes, 30 pairs", "60 lanes (30 pairs)", TestDisplayName = "Thirty pairs")]
    public void Totals_ShouldReadAsText(int lanes, string listed, string compact)
    {
        // Arrange
        var totals = new LaneTotals(lanes);

        // Act & Assert
        totals.Listed.ShouldBe(listed);
        totals.Compact.ShouldBe(compact);
    }
}
