using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain.FinalsCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class FinalsCutOutcomeTests
{
    private static Ulid Id(int bowler) => FinalsCutFieldFactory.Id(bowler);

    // Field 5 from 25 entries: 4 from the squad and one at large, with bowlers 10 and 11 tied for it.
    private static FinalsCut CutWithRollOff() => FinalsCutFactory.Create(field: FinalsCutFieldFactory.Create(
    [
        [
            new(1, 1200), new(2, 1190), new(3, 1180), new(4, 1170), new(10, 1050), new(11, 1050),
            .. Enumerable.Range(500, 19).Select(bowler => new FinalsEntrySpec(bowler, 700)),
        ]
    ]));

    // A round of 5 that has come over, with these bowlers in it.
    private static FinalsMatchPlay ComeOver(params int[] bowlers) => FinalsMatchPlayFactory.Create(
        [.. bowlers.Select(bowler => FinalsMatchPlayFactory.Finalist(bowler))],
        [new FinalsMatch(bowlers.Length, 1, 1, [])]);

    [Fact(DisplayName = "Play-in only compares nothing")]
    public void Compare_ShouldMarkNothing_WhenPlayInOnly()
    {
        // Arrange
        var matchPlay = FinalsMatchPlayFactory.Create(
            [FinalsMatchPlayFactory.Finalist(4)], [new FinalsMatch(5, 1, 1, [])]);

        // Act
        var outcome = FinalsCutOutcome.Compare(CutWithRollOff(), matchPlay);

        // Assert
        outcome.ShouldBe(FinalsCutOutcome.None);
    }

    [Theory(DisplayName = "Those in a roll-off are marked by how many of them are in match play")]
    [InlineData(new[] { 1, 2, 3, 4, 10 }, "Advanced", 1, TestDisplayName = "as many as the spots")]
    [InlineData(new[] { 1, 2, 3, 4, 500 }, null, 0, TestDisplayName = "fewer than the spots")]
    [InlineData(new[] { 1, 2, 3, 10, 11 }, "InFinals", 2, TestDisplayName = "more than the spots")]
    public void Compare_ShouldMarkRollOff(int[] bowlers, string? expected, int marked)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(bowlers);
        var cut = CutWithRollOff();

        // Act
        var outcome = FinalsCutOutcome.Compare(cut, ComeOver(bowlers));

        // Assert
        var marks = new[] { Id(10), Id(11) }.Where(outcome.Marks.ContainsKey).Select(id => outcome.Marks[id]).ToList();
        marks.Count.ShouldBe(marked);
        marks.ShouldAllBe(mark => mark.ToString() == expected);
        outcome.Replacements.ShouldNotContain(Id(10));
        outcome.Replacements.ShouldNotContain(Id(11));
    }

    [Fact(DisplayName = "An absent finalist and their replacement are marked")]
    public void Compare_ShouldMarkAbsentAndReplacement()
    {
        // Arrange
        var cut = CutWithRollOff();

        // Act: bowler 4 is missing and bowler 500 is in.
        var outcome = FinalsCutOutcome.Compare(cut, ComeOver(1, 2, 3, 10, 500));

        // Assert
        outcome.Marks[Id(4)].ShouldBe(FinalsCutMark.DidNotBowlFinals);
        outcome.Replacements.ShouldBe([Id(500)]);
    }

    [Fact(DisplayName = "Those who only cash are never marked as not bowling")]
    public void Compare_ShouldNotMarkCashers()
    {
        // Arrange: 343 entries, field 68, so 4 only cash.
        var cut = FinalsCutFactory.Create(field: FinalsCutFieldFactory.Create(
            [[.. Enumerable.Range(1, 343).Select(bowler => new FinalsEntrySpec(bowler, 2000 - bowler))]]));

        // Act
        var outcome = FinalsCutOutcome.Compare(cut, ComeOver([.. Enumerable.Range(1, 64)]));

        // Assert
        cut.Cashers.Count.ShouldBe(4);
        outcome.Marks.ShouldBeEmpty();
        outcome.Replacements.ShouldBeEmpty();
    }
}
