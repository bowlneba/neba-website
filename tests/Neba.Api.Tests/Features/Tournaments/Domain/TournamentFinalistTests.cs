using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments.MatchPlay")]
public sealed class TournamentFinalistTests
{
    [Theory(DisplayName = "Create returns an error when the seed is below one")]
    [InlineData(0, TestDisplayName = "Seed 0")]
    [InlineData(-1, TestDisplayName = "Seed -1")]
    public void Create_ShouldReturnError_WhenSeedIsBelowOne(int seed)
    {
        // Arrange & Act
        var result = TournamentFinalist.Create(BowlerId.New(), seed);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("TournamentFinalist.Seed.Invalid");
    }

    [Fact(DisplayName = "Create keeps the bowler and allows an unknown seed")]
    public void Create_ShouldReturnFinalist_WhenSeedIsNull()
    {
        // Arrange
        var bowlerId = BowlerId.New();

        // Act
        var result = TournamentFinalist.Create(bowlerId, null);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.BowlerId.ShouldBe(bowlerId);
        result.Value.Seed.ShouldBeNull();
    }

    [Fact(DisplayName = "SetSeed returns an error and keeps the seed when the new one is below one")]
    public void SetSeed_ShouldReturnError_WhenSeedIsBelowOne()
    {
        // Arrange
        var finalist = TournamentFinalist.Create(BowlerId.New(), 3).Value;

        // Act
        var result = finalist.SetSeed(0);

        // Assert
        result.IsError.ShouldBeTrue();
        finalist.Seed.ShouldBe(3);
    }
}
