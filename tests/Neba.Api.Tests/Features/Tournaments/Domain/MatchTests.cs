using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using Match = Neba.Api.Features.Tournaments.Domain.Match;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments.MatchPlay")]
public sealed class MatchTests
{
    [Theory(DisplayName = "Create returns an error when any number is below one")]
    [InlineData((short)0, (short)1, (short)1, TestDisplayName = "Round 0")]
    [InlineData((short)1, (short)0, (short)1, TestDisplayName = "Match number 0")]
    [InlineData((short)1, (short)1, (short)0, TestDisplayName = "Advancing count 0")]
    public void Create_ShouldReturnError_WhenAnyNumberIsBelowOne(short round, short matchNumber, short advancingCount)
    {
        // Arrange & Act
        var result = Match.Create(null, round, matchNumber, advancingCount);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Match.Numbers.Invalid");
    }

    [Fact(DisplayName = "AddCompetitor returns an error when the finalist is already in the match")]
    public void AddCompetitor_ShouldReturnError_WhenFinalistIsAlreadyInMatch()
    {
        // Arrange
        var finalistId = TournamentFinalistId.New();
        var match = MatchFactory.Create(competitors: [MatchCompetitorFactory.Create(finalistId)]);

        // Act
        var result = match.AddCompetitor(MatchCompetitorFactory.Create(finalistId));

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Match.Competitors.Duplicated");
        match.Competitors.Count.ShouldBe(1);
    }
}
