using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentSidePrizeTests
{
    [Theory(DisplayName = "Create should count only the cash that no result already holds")]
    [InlineData("HighQualifier", false, false, TestDisplayName = "High qualifier is in the place money")]
    [InlineData("HighSideCut", false, true, TestDisplayName = "High side cut counts")]
    [InlineData("Ball", false, false, TestDisplayName = "A ball has no money")]
    [InlineData("TitleEntryCash", false, false, TestDisplayName = "Singles title cash is in the place money")]
    [InlineData("TitleEntryCash", true, true, TestDisplayName = "Team title cash counts")]
    [InlineData("UnusedEntry", false, true, TestDisplayName = "Unused entry counts")]
    public void Create_ShouldSetCountsAsEarnings(string kind, bool teamEvent, bool expected)
    {
        // Arrange
        var definition = SidePrizeDefinitionFactory.Create(
            SidePrizeKind.FromName(kind), amount: kind == "HighSideCut" ? 50m : null);

        // Act
        var prize = TournamentSidePrize.Create(definition, teamEvent);

        // Assert
        prize.Value.CountsAsEarnings.ShouldBe(expected);
    }

    [Fact(DisplayName = "Create should refuse a ball without a reason")]
    public void Create_ShouldRefuseBallWithoutReason()
    {
        // Arrange
        var definition = SidePrizeDefinitionFactory.Create(SidePrizeKind.Ball) with { BallReason = null };

        // Act
        var prize = TournamentSidePrize.Create(definition, teamEvent: false);

        // Assert
        prize.FirstError.ShouldBe(TournamentPrizeListErrors.BallReason);
    }

    [Fact(DisplayName = "Create should refuse cash without an amount")]
    public void Create_ShouldRefuseCashWithoutAmount()
    {
        // Arrange
        var definition = SidePrizeDefinitionFactory.Create(SidePrizeKind.HighQualifier) with { Amount = 0m };

        // Act
        var prize = TournamentSidePrize.Create(definition, teamEvent: false);

        // Assert
        prize.FirstError.ShouldBe(TournamentPrizeListErrors.AmountRequired);
    }

    [Fact(DisplayName = "Create should refuse SMART on a prize whose money a result holds")]
    public void Create_ShouldRefuseScholarshipOnUncountedPrize()
    {
        // Arrange
        var definition = SidePrizeDefinitionFactory.Create(SidePrizeKind.HighQualifier, isScholarship: true);

        // Act
        var prize = TournamentSidePrize.Create(definition, teamEvent: false);

        // Assert
        prize.FirstError.ShouldBe(TournamentPrizeListErrors.NoScholarshipOfItsOwn);
    }

    [Fact(DisplayName = "A ball keeps no amount")]
    public void Create_ShouldDropAmount_ForBall()
    {
        // Arrange
        var definition = SidePrizeDefinitionFactory.Create(SidePrizeKind.Ball, amount: 100m);

        // Act
        var prize = TournamentSidePrize.Create(definition, teamEvent: false);

        // Assert
        prize.Value.Amount.ShouldBeNull();
    }
}
