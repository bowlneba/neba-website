using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class OilPatternRevealPolicyTests
{
    [Fact(DisplayName = "IsRevealed returns true when there is no reveal date")]
    public void IsRevealed_ShouldReturnTrue_WhenRevealDateTimeIsNull()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;

        // Act
        var result = OilPatternRevealPolicy.IsRevealed(null, callerMaySetLanePattern: false, now);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "IsRevealed returns true when the caller holds the Set Lane Pattern permission, regardless of the reveal date")]
    public void IsRevealed_ShouldReturnTrue_WhenCallerHasTournamentManagementPermission()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var futureRevealDate = now.AddDays(7);

        // Act
        var result = OilPatternRevealPolicy.IsRevealed(futureRevealDate, callerMaySetLanePattern: true, now);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "IsRevealed returns false when the reveal date is in the future and the caller lacks the Set Lane Pattern permission")]
    public void IsRevealed_ShouldReturnFalse_WhenRevealDateTimeIsInFutureAndCallerLacksManagementPermission()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var futureRevealDate = now.AddDays(7);

        // Act — covers both the anonymous caller and the authenticated-but-non-management caller; the
        // policy takes no authentication flag at all, so both shapes reduce to the same boolean input.
        var result = OilPatternRevealPolicy.IsRevealed(futureRevealDate, callerMaySetLanePattern: false, now);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact(DisplayName = "IsRevealed returns true when the reveal date has already passed and the caller lacks the Set Lane Pattern permission")]
    public void IsRevealed_ShouldReturnTrue_WhenRevealDateTimeHasPassedAndCallerLacksManagementPermission()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var pastRevealDate = now.AddDays(-7);

        // Act
        var result = OilPatternRevealPolicy.IsRevealed(pastRevealDate, callerMaySetLanePattern: false, now);

        // Assert
        result.ShouldBeTrue();
    }
}