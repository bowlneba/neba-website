using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Series;

[UnitTest]
[Component("Series")]
public sealed class PrizeFundDisplayTests
{
    private static IReadOnlyList<SeriesPrizeViewModel> Prizes(params (int Position, int Amount)[] rows)
        => [.. rows.Select(r => SeriesPrizeViewModelFactory.Create(r.Position, r.Amount))];

    private static IEnumerable<string> Text(PrizeColumn column)
        => column.Lines.Select(l => l.Positions + ": " + l.Pays);

    [Fact(DisplayName = "Columns should be empty and Total null when nothing is saved")]
    public void Columns_ShouldBeEmpty_WhenNothingIsSaved()
    {
        // Arrange
        var prizes = Prizes();

        // Act
        var columns = PrizeFundDisplay.Columns(prizes, 4);

        // Assert
        columns.ShouldBeEmpty();
        PrizeFundDisplay.Total(prizes).ShouldBeNull();
    }

    [Fact(DisplayName = "Columns should split at the finalist cut, group equal neighbors and total a fund with no gaps")]
    public void Columns_ShouldSplitAndGroup()
    {
        // Arrange
        var prizes = Prizes((1, 1000), (2, 500), (3, 125), (4, 125), (5, 100), (6, 100));

        // Act
        var columns = PrizeFundDisplay.Columns(prizes, 3);

        // Assert
        columns.Select(c => c.Title).ShouldBe(["Finale", "Placement"]);
        Text(columns[0]).ShouldBe(["1st: $1,000", "2nd: $500", "3rd: $125"]);
        Text(columns[1]).ShouldBe(["4th: $125", "5th to 6th: $100 each"]);
        PrizeFundDisplay.Total(prizes).ShouldBe(1950m);
    }

    [Fact(DisplayName = "Columns should list gaps as TBA, keep zero as an amount and give no total")]
    public void Columns_ShouldShowGaps()
    {
        // Arrange
        var prizes = Prizes((1, 500), (3, 0), (6, 50));

        // Act
        var columns = PrizeFundDisplay.Columns(prizes, null);

        // Assert
        columns.Single().Title.ShouldBeNull();
        Text(columns.Single()).ShouldBe(["1st: $500", "2nd: TBA", "3rd: $0", "4th to 5th: TBA", "6th: $50"]);
        PrizeFundDisplay.Total(prizes).ShouldBeNull();
    }

    [Fact(DisplayName = "Columns should show only the Finale column when no row is below the cut")]
    public void Columns_ShouldShowOneColumn_WhenOnlyFinaleRows()
    {
        // Arrange
        var prizes = Prizes((1, 500));

        // Act
        var columns = PrizeFundDisplay.Columns(prizes, 4);

        // Assert
        columns.Single().Title.ShouldBe("Finale");
        Text(columns.Single()).ShouldBe(["1st: $500"]);
    }

    [Fact(DisplayName = "Gaps should name the missing positions, and be null for a fund with none")]
    public void Gaps_ShouldNameMissingPositions()
    {
        // Arrange
        var withGaps = Prizes((1, 500), (3, 100), (9, 50));
        var complete = Prizes((1, 500), (2, 100));

        // Act
        var gaps = PrizeFundDisplay.Gaps(withGaps);

        // Assert
        gaps.ShouldBe("2nd, 4th to 8th");
        PrizeFundDisplay.Gaps(complete).ShouldBeNull();
    }
}