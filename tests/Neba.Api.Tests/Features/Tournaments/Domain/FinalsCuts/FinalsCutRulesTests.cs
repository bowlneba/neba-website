using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain.FinalsCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class FinalsCutRulesTests
{
    [Theory(DisplayName = "2026 types with a cut count the field in steps and give side cuts at large spots")]
    [InlineData("Singles")]
    [InlineData("Non-Champions")]
    [InlineData("Senior")]
    [InlineData("Women")]
    [InlineData("Senior / Women")]
    public void For_ShouldUseSteps_In2026(string type)
    {
        // Arrange
        var startDate = new DateOnly(2026, 12, 31);

        // Act
        var result = FinalsCutRules.For(TournamentType.FromName(type), startDate);

        // Assert
        result.Value.ShouldBe(new FinalsCutRules(FinalsFieldMethod.Steps, FinalsSideCutMethod.TakeAtLargeSpots, 0));
    }

    [Theory(DisplayName = "From 2027 the field is rounded down and side cuts add spots")]
    [InlineData("Singles")]
    [InlineData("Non-Champions")]
    [InlineData("Senior")]
    [InlineData("Women")]
    [InlineData("Senior / Women")]
    public void For_ShouldRoundDown_From2027(string type)
    {
        // Arrange
        var startDate = new DateOnly(2027, 1, 1);

        // Act
        var result = FinalsCutRules.For(TournamentType.FromName(type), startDate);

        // Assert
        result.Value.ShouldBe(new FinalsCutRules(FinalsFieldMethod.RoundedDown, FinalsSideCutMethod.AddSpots, 0));
    }

    [Fact(DisplayName = "The 2026 Tournament of Champions has at least 16 finalists")]
    public void For_ShouldSetMinimumField_ForChampionsIn2026()
    {
        // Arrange
        var startDate = new DateOnly(2026, 12, 5);

        // Act
        var result = FinalsCutRules.For(TournamentType.TournamentOfChampions, startDate);

        // Assert
        result.Value.ShouldBe(new FinalsCutRules(FinalsFieldMethod.Steps, FinalsSideCutMethod.TakeAtLargeSpots, 16));
    }

    [Fact(DisplayName = "The Tournament of Champions is refused from 2027")]
    public void For_ShouldRefuseChampions_From2027()
    {
        // Arrange
        var startDate = new DateOnly(2027, 12, 4);

        // Act
        var result = FinalsCutRules.For(TournamentType.TournamentOfChampions, startDate);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.ChampionsFinalsRuleNotSet);
    }

    [Theory(DisplayName = "Types with no cut rule are refused")]
    [InlineData("Doubles")]
    [InlineData("Trios")]
    [InlineData("Baker")]
    [InlineData("Masters")]
    [InlineData("Invitational")]
    [InlineData("Youth")]
    public void For_ShouldRefuse_WhenTypeHasNoRule(string type)
    {
        // Arrange
        var startDate = new DateOnly(2027, 3, 6);

        // Act
        var result = FinalsCutRules.For(TournamentType.FromName(type), startDate);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.NoFinalsCutRule);
    }

    [Fact(DisplayName = "Tournaments before 2026 are refused")]
    public void For_ShouldRefuse_Before2026()
    {
        // Arrange
        var startDate = new DateOnly(2025, 12, 31);

        // Act
        var result = FinalsCutRules.For(TournamentType.Singles, startDate);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.FinalsReportsStartIn2026);
    }
}
