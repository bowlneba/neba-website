using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Lineage;

namespace Neba.Website.Tests.Tournaments.Portal.Lineage;

[UnitTest]
[Component("Website.Tournaments.Portal.LineageView")]
public sealed class LineageViewTests
{
    [Theory(DisplayName = "Why should say what a statement still waits on")]
    [InlineData("Projected", "Projected", "1 squad without all scores, finals not decided.", TestDisplayName = "Both")]
    [InlineData("Bowled", "Unknown", "Finals games not entered.", TestDisplayName = "Finals")]
    [InlineData("Projected", "Bowled", "1 squad without all scores.", TestDisplayName = "Squad")]
    [InlineData("Bowled", "Bowled", "Not every figure is in.", TestDisplayName = "Neither")]
    public void Why_ShouldNameWhatIsMissing(string squadSource, string finalsSource, string expected)
    {
        // Arrange
        var lineage = LineageResponseFactory.Create(
            finalsSource: finalsSource, isFinal: false,
            squads: [LineageResponseFactory.Squad(source: squadSource)]);

        // Act
        var why = LineageView.Why(lineage);

        // Assert
        why.ShouldBe(expected);
    }

    [Fact(DisplayName = "Why should say a Baker squad has not started")]
    public void Why_ShouldSayNotStarted_WhenBaker()
    {
        // Arrange
        var lineage = LineageResponseFactory.Create(
            teams: 20, isFinal: false, squads: [LineageResponseFactory.Squad(source: "Projected")]);

        // Act
        var why = LineageView.Why(lineage);

        // Assert
        why.ShouldBe("1 squad not started.");
    }

    [Fact(DisplayName = "Why should say a tournament has no squads")]
    public void Why_ShouldSayNoSquads_WhenNoneExist()
    {
        // Arrange
        var lineage = LineageResponseFactory.Create(isFinal: false, squads: []);

        // Act
        var why = LineageView.Why(lineage);

        // Assert
        why.ShouldBe("No squads yet.");
    }

    [Fact(DisplayName = "Why should say every figure is in for a final statement")]
    public void Why_ShouldSayComplete_WhenFinal()
    {
        // Arrange
        var lineage = LineageResponseFactory.Create();

        // Act
        var why = LineageView.Why(lineage);

        // Assert
        why.ShouldBe("Every squad is bowled and the finals games are in.");
    }

    [Theory(DisplayName = "An amount should be a plain number with a period, or empty")]
    [InlineData("", true, null, TestDisplayName = "Empty")]
    [InlineData(" 3.50 ", true, "3.50", TestDisplayName = "Spaces")]
    [InlineData("50,00", false, null, TestDisplayName = "Comma")]
    [InlineData("-5", false, null, TestDisplayName = "Negative")]
    [InlineData("abc", false, null, TestDisplayName = "Words")]
    public void TryAmount_ShouldReadPlainNumbers(string text, bool expected, string? amount)
    {
        // Arrange
        // Act
        var parsed = LineageView.TryAmount(text, out var value);

        // Assert
        parsed.ShouldBe(expected);
        value.ShouldBe(amount is null ? null : decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory(DisplayName = "The finals line should say when it comes from the finalist count")]
    [InlineData(null, "Finals games", TestDisplayName = "Bowled or typed")]
    [InlineData(1, "Finals games (projected, 1 finalist)", TestDisplayName = "One")]
    [InlineData(32, "Finals games (projected, 32 finalists)", TestDisplayName = "Many")]
    public void FinalsLabel_ShouldNameFinalists(int? finalists, string expected)
    {
        // Arrange
        // Act
        var label = LineageView.FinalsLabel(finalists);

        // Assert
        label.ShouldBe(expected);
    }
}