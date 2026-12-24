using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Tests.Tournaments.Detail.Lanes;

[UnitTest]
[Component("Website.Tournaments.Lanes")]
public sealed class LaneChangesTests
{
    private static LaneAssignmentsViewModel Lanes(params LaneRowViewModel[] rows)
        => LaneAssignmentsViewModelFactory.Create(squads: [LaneSquadViewModelFactory.Create(rows: rows)]);

    private static LaneRowViewModel Row(int pairStart, string name = LaneRowViewModelFactory.ValidBowlerName)
        => LaneRowViewModelFactory.Create(pairStart: pairStart, bowlerName: name);

    [Fact(DisplayName = "A move should be one row gone and one new, naming both pairs")]
    public void Between_ShouldNameBothPairs_WhenABowlerMoves()
    {
        // Arrange
        var before = Lanes(Row(5));
        var after = Lanes(Row(9));

        // Act
        var changes = LaneChanges.Between(before, after);

        // Assert
        changes.Removed.ShouldHaveSingleItem().Row.PairStart.ShouldBe(5);
        changes.Added.ShouldHaveSingleItem().Row.PairStart.ShouldBe(9);
        changes.Describe((_, _) => true).ShouldBe("Updated: lanes 5-6 and 9-10");
    }

    [Theory(DisplayName = "Additions should be described by their pairs")]
    [InlineData(1, "Updated: lanes 1-2", TestDisplayName = "One pair")]
    [InlineData(2, "Updated: lanes 1-2 and 3-4", TestDisplayName = "Two pairs")]
    [InlineData(3, "Updated: lanes 1-2, 3-4 and 5-6", TestDisplayName = "Three pairs")]
    [InlineData(4, "Updated: 4 pairs of lanes", TestDisplayName = "Four pairs")]
    public void Describe_ShouldListThePairs(int pairs, string expected)
    {
        // Arrange
        var after = Lanes([.. Enumerable.Range(0, pairs).Select(i => Row((i * 2) + 1, $"Bowler {i}"))]);

        // Act
        var text = LaneChanges.Between(Lanes(), after).Describe((_, _) => true);

        // Assert
        text.ShouldBe(expected);
    }

    [Fact(DisplayName = "A removal should name its pair")]
    public void Describe_ShouldNameThePair_WhenABowlerIsRemoved()
    {
        // Arrange

        // Act
        var text = LaneChanges.Between(Lanes(Row(7)), Lanes()).Describe((_, _) => true);

        // Assert
        text.ShouldBe("Updated: lanes 7-8");
    }

    [Fact(DisplayName = "The same list again should be no change")]
    public void Describe_ShouldReturnNull_WhenNothingChanged()
    {
        // Arrange

        // Act
        var changes = LaneChanges.Between(Lanes(Row(5)), Lanes(Row(5)));

        // Assert
        changes.Added.ShouldBeEmpty();
        changes.Removed.ShouldBeEmpty();
        changes.Describe((_, _) => true).ShouldBeNull();
    }

    [Fact(DisplayName = "A change the visitor cannot see should say nothing")]
    public void Describe_ShouldReturnNull_WhenNoChangeIsVisible()
    {
        // Arrange
        var changes = LaneChanges.Between(Lanes(Row(5)), Lanes(Row(9)));

        // Act
        var text = changes.Describe((_, _) => false);

        // Assert
        text.ShouldBeNull();
    }
}
