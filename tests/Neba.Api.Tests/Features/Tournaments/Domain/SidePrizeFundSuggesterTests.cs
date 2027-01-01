using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class SidePrizeFundSuggesterTests
{
    private static readonly BowlerId First = BowlerId.New();
    private static readonly BowlerId Second = BowlerId.New();
    private static readonly BowlerId Third = BowlerId.New();

    private static SidePrizeFund Fund(params decimal[] places)
        => SidePrizeFundFactory.Create(nebaMoney: places.Sum(), places: SidePrizeFundPlaceDefinitionFactory.Paying(places));

    private static SidePrizeFundFacts Facts(params (BowlerId Id, SidePrizeFundBowler Bowler)[] bowlers)
        => SidePrizeFundFactsFactory.Create(bowlers: bowlers.ToDictionary(b => b.Id, b => b.Bowler));

    private static SidePrizeFundBowler Youth(int place) => SidePrizeFundBowlerFactory.Create(resultPlace: place);

    [Fact(DisplayName = "Suggest should pay a sole winner of a place with cents exactly that")]
    public void Suggest_ShouldPayExactCents_WhenSoleWinner()
    {
        // Arrange
        var fund = Fund(100.50m);

        // Act
        var winners = SidePrizeFundSuggester.Suggest(fund, Facts((First, Youth(4))));

        // Assert
        winners.ShouldHaveSingleItem().ShouldBe(new SidePrizeFundWinnerDefinition(First, 1, 100.50m, true));
    }

    [Fact(DisplayName = "Suggest should split the places a tie covers, rounding each share up")]
    public void Suggest_ShouldSplitTie_AcrossLastPaidPlace()
    {
        // Arrange
        var fund = Fund(100m, 51m);

        // Act
        var winners = SidePrizeFundSuggester.Suggest(
            fund, Facts((First, Youth(1)), (Second, Youth(7)), (Third, Youth(7))));

        // Assert
        winners.Select(w => (w.BowlerId, w.Place, w.Amount))
            .ShouldBe([(First, 1, 100m), (Second, 2, 26m), (Third, 2, 26m)], ignoreOrder: true);
    }

    [Fact(DisplayName = "Suggest should leave places unpaid when fewer bowlers are eligible")]
    public void Suggest_ShouldStop_WhenBowlersRunOut()
    {
        // Arrange
        var fund = Fund(100m, 50m);

        // Act
        var winners = SidePrizeFundSuggester.Suggest(fund, Facts((First, Youth(3))));

        // Assert
        winners.ShouldHaveSingleItem().Amount.ShouldBe(100m);
    }

    [Fact(DisplayName = "Suggest should skip ineligible and undecided bowlers")]
    public void Suggest_ShouldSkipBowlersWhoCannotWin()
    {
        // Arrange
        var fund = Fund(100m);

        // Act
        var winners = SidePrizeFundSuggester.Suggest(fund, Facts(
            (First, Youth(1) with { DateOfBirth = null }),
            (Second, Youth(2) with { DateOfBirth = new DateOnly(1990, 1, 1) }),
            (Third, Youth(3))));

        // Assert
        winners.ShouldHaveSingleItem().BowlerId.ShouldBe(Third);
    }

    [Theory(DisplayName = "Suggest should start SMART ticked only for a winner under 18 on the end date")]
    [InlineData(2008, 10, 4, false, TestDisplayName = "18 on the end date")]
    [InlineData(2008, 10, 5, true, TestDisplayName = "18 the day after")]
    public void Suggest_ShouldTickSmart_WhenUnder18(int year, int month, int day, bool expected)
    {
        // Arrange
        var fund = SidePrizeFundFactory.Create(maximumAge: 21);

        // Act
        var winners = SidePrizeFundSuggester.Suggest(
            fund, Facts((First, Youth(1) with { DateOfBirth = new DateOnly(year, month, day) })));

        // Assert
        winners.ShouldHaveSingleItem().IsScholarship.ShouldBe(expected);
    }
}