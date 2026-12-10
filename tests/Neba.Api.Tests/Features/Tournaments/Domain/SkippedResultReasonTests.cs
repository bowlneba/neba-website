using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class SkippedResultReasonTests
{
    [Theory(DisplayName = "SkippedResultReason should keep its stored values")]
    [InlineData("UnmappedBowler", 0, TestDisplayName = "Unmapped bowler")]
    [InlineData("DuplicateRows", 1, TestDisplayName = "Duplicate rows")]
    [InlineData("CannotBePlaced", 2, TestDisplayName = "Cannot be placed")]
    [InlineData("Rejected", 3, TestDisplayName = "Rejected")]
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