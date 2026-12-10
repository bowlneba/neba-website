using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class SkippedResultReasonTests
{
    [Theory(DisplayName = "SkippedResultReason should keep its stored values")]
    [InlineData("UnmappedBowler", 0)]
    [InlineData("DuplicateRows", 1)]
    [InlineData("CannotBePlaced", 2)]
    [InlineData("Rejected", 3)]
    public void SkippedResultReason_ShouldKeepStoredValues(string name, int value)
    {
        // Arrange & Act
        var reason = SkippedResultReason.FromName(name);

        // Assert
        reason.Value.ShouldBe(value);
    }

    [Fact(DisplayName = "SkippedResultReason should list four reasons")]
    public void SkippedResultReason_ShouldListFourReasons()
    {
        // Arrange & Act
        var reasons = SkippedResultReason.List;

        // Assert
        reasons.Count.ShouldBe(4);
    }
}
