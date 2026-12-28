using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments.MatchPlay")]
public sealed class MatchGameScoreTests
{
    [Theory(DisplayName = "Create returns an error when the score is out of range")]
    [InlineData((short)1, -1, TestDisplayName = "Score -1")]
    [InlineData((short)1, 301, TestDisplayName = "Score 301")]
    [InlineData((short)0, 200, TestDisplayName = "Game 0")]
    public void Create_ShouldReturnError_WhenScoreIsOutOfRange(short gameNumber, int score)
    {
        // Arrange & Act
        var result = MatchGameScore.Create(gameNumber, BowlerId.New(), score);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("MatchGameScore.Invalid");
    }

    [Fact(DisplayName = "Create allows a game with no bowler, as in Baker")]
    public void Create_ShouldReturnScore_WhenBowlerIsNull()
    {
        // Arrange & Act
        var result = MatchGameScore.Create(1, null, 300);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.BowlerId.ShouldBeNull();
    }
}
