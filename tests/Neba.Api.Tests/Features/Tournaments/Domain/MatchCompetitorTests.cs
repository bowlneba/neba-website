using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments.MatchPlay")]
public sealed class MatchCompetitorTests
{
    [Fact(DisplayName = "Create returns an error when a forfeit is also a win")]
    public void Create_ShouldReturnError_WhenForfeitAlsoWon()
    {
        // Arrange & Act
        var result = MatchCompetitor.Create(TournamentFinalistId.New(), won: true, forfeited: true, null, []);

        // Assert
        result.FirstError.ShouldBe(MatchPlayErrors.WonAndForfeited);
    }

    [Fact(DisplayName = "Create returns an error when a reason is given without a forfeit")]
    public void Create_ShouldReturnError_WhenReasonGivenWithoutForfeit()
    {
        // Arrange & Act
        var result = MatchCompetitor.Create(TournamentFinalistId.New(), false, false, "Left early", []);

        // Assert
        result.FirstError.ShouldBe(MatchPlayErrors.ForfeitReasonInvalid);
    }

    [Fact(DisplayName = "Create returns an error when the reason is too long")]
    public void Create_ShouldReturnError_WhenReasonIsTooLong()
    {
        // Arrange
        var reason = new string('a', MatchCompetitor.ForfeitReasonMaxLength + 1);

        // Act
        var result = MatchCompetitor.Create(TournamentFinalistId.New(), false, true, reason, []);

        // Assert
        result.FirstError.ShouldBe(MatchPlayErrors.ForfeitReasonInvalid);
    }

    [Fact(DisplayName = "Create returns an error when a game number repeats")]
    public void Create_ShouldReturnError_WhenGameNumberRepeats()
    {
        // Arrange
        MatchGameScoreDefinition[] scores = [new(1, BowlerId.New(), 200), new(1, BowlerId.New(), 180)];

        // Act
        var result = MatchCompetitor.Create(TournamentFinalistId.New(), false, false, null, scores);

        // Assert
        result.FirstError.ShouldBe(MatchPlayErrors.GameDuplicated);
    }

    [Fact(DisplayName = "Create keeps a forfeit reason and every game")]
    public void Create_ShouldReturnCompetitor_WhenValid()
    {
        // Arrange
        MatchGameScoreDefinition[] scores = [new(1, BowlerId.New(), 200), new(2, null, 180)];

        // Act
        var result = MatchCompetitor.Create(TournamentFinalistId.New(), false, true, "Left early", scores);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ForfeitReason.ShouldBe("Left early");
        result.Value.Scores.Select(score => score.Score).ShouldBe([200, 180]);
    }
}
