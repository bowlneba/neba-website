using Neba.Api.Features.Tournaments.ListRegistrations;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListRegistrations;

[UnitTest]
[Component("Tournaments")]
public sealed class LanePairCapacityTests
{
    [Theory(DisplayName = "The most bowlers on a pair should follow the management software's rule")]
    [InlineData(1, 31, 6, TestDisplayName = "Singles, 31 lanes")]
    [InlineData(1, 32, 5, TestDisplayName = "Singles, 32 lanes")]
    [InlineData(2, 31, 6, TestDisplayName = "Doubles, 31 lanes")]
    [InlineData(2, 32, 4, TestDisplayName = "Doubles, 32 lanes")]
    [InlineData(3, 31, 6, TestDisplayName = "Trios, 31 lanes")]
    [InlineData(3, 32, 6, TestDisplayName = "Trios, 32 lanes")]
    [InlineData(5, 31, 10, TestDisplayName = "Baker, 31 lanes")]
    [InlineData(5, 32, 10, TestDisplayName = "Baker, 32 lanes")]
    [InlineData(1, null, null, TestDisplayName = "Singles, lanes not known")]
    [InlineData(2, null, null, TestDisplayName = "Doubles, lanes not known")]
    [InlineData(3, null, 6, TestDisplayName = "Trios, lanes not known")]
    [InlineData(5, null, 10, TestDisplayName = "Baker, lanes not known")]
    public void For_ShouldFollowTheSoftwareRule(int teamSize, int? lanesInCenter, int? expected)
    {
        // Arrange

        // Act
        var result = LanePairCapacity.For(teamSize, lanesInCenter);

        // Assert
        result.ShouldBe(expected);
    }
}
