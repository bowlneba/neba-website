using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;
using Neba.Website.Server.Tournaments;

namespace Neba.Website.Tests.Tournaments;

[UnitTest]
[Component("Website.Tournaments.OilPatterns")]
public sealed class OilPatternWarningHandoffTests
{
    [Fact(DisplayName = "Warnings should be handed over once, to their own pattern only")]
    public void Take_ShouldHandOverOnce_ToItsOwnPattern()
    {
        // Arrange
        var handoff = new OilPatternWarningHandoff();
        var warning = OilPatternKegelWarningResponseFactory.Create();
        handoff.Hold("first", [warning]);

        // Act
        var other = handoff.Take("second");
        var own = handoff.Take("first");
        var again = handoff.Take("first");

        // Assert
        other.ShouldBeEmpty();
        own.ShouldBe([warning]);
        again.ShouldBeEmpty();
    }
}
