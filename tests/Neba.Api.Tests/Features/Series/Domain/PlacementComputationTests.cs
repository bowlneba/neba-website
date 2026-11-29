using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class PlacementComputationTests
{
    private static StageComputation Compute(
        IReadOnlyCollection<BowlerId> field,
        IReadOnlyList<StageResultRow> rows,
        IReadOnlyDictionary<BowlerId, BowlerSortName>? names = null,
        int? finalistCount = null,
        PlacementPlay? play = null)
        => PlacementComputation.Compute(
            field,
            StageTournamentResultsFactory.Create(results: rows),
            play ?? PlacementPlayFactory.Create(),
            names ?? new Dictionary<BowlerId, BowlerSortName>(),
            finalistCount);

    private static StageResultRow Row(BowlerId id, int place) => StageResultRowFactory.Create(id, place);

    [Fact(DisplayName = "Compute should rank bowlers who bowled by place with unique positions")]
    public void Compute_ShouldRankByPlace()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(3);

        // Act
        var result = Compute(ids, [Row(ids[0], 3), Row(ids[1], 1), Row(ids[2], 2)]);

        // Assert
        result.Positions.ShouldBe([
            new PositionDraft(ids[1], 1, true, null),
            new PositionDraft(ids[2], 2, true, null),
            new PositionDraft(ids[0], 3, true, null)]);
    }

    [Fact(DisplayName = "Compute should break tied places by BowlerId")]
    public void Compute_ShouldBreakTiesByBowlerId()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(3);

        // Act
        var result = Compute([ids[2], ids[0], ids[1]], [Row(ids[2], 1), Row(ids[1], 1), Row(ids[0], 1)]);

        // Assert
        result.Positions.Select(p => p.BowlerId).ShouldBe([ids[0], ids[1], ids[2]]);
        result.Positions.Select(p => p.Position).ShouldBe([1, 2, 3]);
    }

    [Fact(DisplayName = "Compute should rank no-shows after bowlers who bowled, by last then first name")]
    public void Compute_ShouldOrderNoShowsByName()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(5);
        var names = new Dictionary<BowlerId, BowlerSortName>
        {
            [ids[1]] = BowlerSortNameFactory.Create("smith", "Zed"),
            [ids[2]] = BowlerSortNameFactory.Create("Smith", "Amy"),
            [ids[3]] = BowlerSortNameFactory.Create("Adams", "Bob"),
            [ids[4]] = BowlerSortNameFactory.Create("Jones", "Cy"),
        };

        // Act
        var result = Compute(ids, [Row(ids[0], 9)], names);

        // Assert
        result.Positions.Select(p => p.BowlerId).ShouldBe([ids[0], ids[3], ids[4], ids[2], ids[1]]);
        result.Positions.Select(p => p.Bowled).ShouldBe([true, false, false, false, false]);
        result.Positions.Select(p => p.Position).ShouldBe([1, 2, 3, 4, 5]);
    }

    [Fact(DisplayName = "Compute should break equal no-show names by BowlerId")]
    public void Compute_ShouldBreakNoShowNameTiesByBowlerId()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(2);
        var sameName = BowlerSortNameFactory.Create();
        var names = new Dictionary<BowlerId, BowlerSortName> { [ids[0]] = sameName, [ids[1]] = sameName };

        // Act
        var result = Compute([ids[1], ids[0]], [], names);

        // Assert
        result.Positions.Select(p => p.BowlerId).ShouldBe([ids[0], ids[1]]);
        result.Positions.ShouldAllBe(p => !p.Bowled);
    }

    [Fact(DisplayName = "Compute should ignore result rows for bowlers outside the field")]
    public void Compute_ShouldIgnoreBowlersOutsideField()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(2);

        // Act
        var result = Compute([ids[1]], [Row(ids[0], 1), Row(ids[1], 2)]);

        // Assert
        result.Positions.ShouldBe([new PositionDraft(ids[1], 1, true, null)]);
    }

    [Fact(DisplayName = "Compute should mark the first finalist-count positions as finalists")]
    public void Compute_ShouldFlagFinalists_WhenFinaleHasCount()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(4);

        // Act
        var result = Compute(ids, [Row(ids[0], 1), Row(ids[1], 2), Row(ids[2], 3)], finalistCount: 2);

        // Assert
        result.Positions.Select(p => p.IsFinalist).ShouldBe([true, true, false, false]);
    }

    [Fact(DisplayName = "Compute should flag every position a finalist when the count exceeds the field")]
    public void Compute_ShouldFlagAll_WhenCountExceedsField()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(2);

        // Act
        var result = Compute(ids, [Row(ids[0], 1), Row(ids[1], 2)], finalistCount: 10);

        // Assert
        result.Positions.ShouldAllBe(p => p.IsFinalist == true);
    }

    [Fact(DisplayName = "Compute should leave the finalist flag null when there is no Finale")]
    public void Compute_ShouldLeaveFinalistNull_WhenNoFinale()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(2);

        // Act
        var result = Compute(ids, [Row(ids[0], 1), Row(ids[1], 2)], finalistCount: null);

        // Assert
        result.Positions.ShouldAllBe(p => p.IsFinalist == null);
    }

    [Fact(DisplayName = "Compute should return equal output for the same input twice and for reversed input")]
    public void Compute_ShouldBeDeterministic()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(6);
        var names = new Dictionary<BowlerId, BowlerSortName>
        {
            [ids[4]] = BowlerSortNameFactory.Create("Young", "Al"),
            [ids[5]] = BowlerSortNameFactory.Create("Adams", "Al"),
        };
        IReadOnlyList<StageResultRow> rows = [Row(ids[0], 2), Row(ids[1], 2), Row(ids[2], 1), Row(ids[3], 3)];

        // Act
        var first = Compute(ids, rows, names, 3);
        var second = Compute(ids, rows, names, 3);
        var reversed = Compute([.. ids.Reverse()], [.. rows.Reverse()], names, 3);

        // Assert
        second.Positions.ShouldBe(first.Positions);
        reversed.Positions.ShouldBe(first.Positions);
    }

    [Theory(DisplayName = "Compute should rank a bowler with no real place after placed bowlers and before no-shows")]
    [InlineData(0, TestDisplayName = "place of zero")]
    [InlineData(-1, TestDisplayName = "negative place")]
    public void Compute_ShouldRankUnplacedAfterPlaced_WhenPlaceIsBelowOne(int place)
    {
        // Arrange
        var ids = AdvancementTestData.Ids(3);

        // Act
        var result = Compute(ids, [Row(ids[0], place), Row(ids[2], 5)], finalistCount: 1);

        // Assert
        result.Positions.ShouldBe([
            new PositionDraft(ids[2], 1, true, true),
            new PositionDraft(ids[0], 2, true, false),
            new PositionDraft(ids[1], 3, false, false)]);
    }

    private static MatchPlayFinish Out(int round, int? score = 200) => MatchPlayFinishFactory.Create(round, score);

    private static MatchPlayFinish Champion(int score = 200) => Out(MatchPlayFinish.ChampionRound, score);

    [Fact(DisplayName = "Compute should rank match play bowlers by how far they got, ignoring finishing place")]
    public void Compute_ShouldRankMatchPlayByEliminationRound()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(6);
        var matchPlay = new Dictionary<BowlerId, MatchPlayFinish>
        {
            [ids[0]] = Out(32, 300),
            [ids[1]] = Out(16),
            [ids[2]] = Out(8),
            [ids[3]] = Out(4),
            [ids[4]] = Out(2),
            [ids[5]] = Champion(100),
        };

        // Act: finishing places run the opposite way
        var result = Compute(
            ids, [.. ids.Select((id, i) => Row(id, i + 1))], play: PlacementPlayFactory.Create(matchPlay: matchPlay));

        // Assert
        result.Positions.Select(p => p.BowlerId).ShouldBe([ids[5], ids[4], ids[3], ids[2], ids[1], ids[0]]);
    }

    [Fact(DisplayName = "Compute should order one elimination round by the losing score, highest first, with no score last")]
    public void Compute_ShouldRankSameRoundByLosingScore()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(3);
        var matchPlay = new Dictionary<BowlerId, MatchPlayFinish>
        {
            [ids[0]] = Out(8, null),
            [ids[1]] = Out(8, 180),
            [ids[2]] = Out(8, 240),
        };

        // Act
        var result = Compute(
            ids, [Row(ids[0], 1), Row(ids[1], 2), Row(ids[2], 3)], play: PlacementPlayFactory.Create(matchPlay: matchPlay));

        // Assert
        result.Positions.Select(p => p.BowlerId).ShouldBe([ids[2], ids[1], ids[0]]);
    }

    [Fact(DisplayName = "Compute should break equal losing scores by finishing place, then BowlerId, with no place last")]
    public void Compute_ShouldBreakMatchPlayTiesByPlaceThenBowlerId()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(4);
        var matchPlay = ids.ToDictionary(id => id, _ => Out(8, 200));

        // Act
        var result = Compute(
            [ids[3], ids[2], ids[1], ids[0]],
            [Row(ids[1], 6), Row(ids[2], 6), Row(ids[3], 5)],
            play: PlacementPlayFactory.Create(matchPlay: matchPlay));

        // Assert
        result.Positions.Select(p => p.BowlerId).ShouldBe([ids[3], ids[1], ids[2], ids[0]]);
    }

    [Fact(DisplayName = "Compute should rank a match play bowler with no result row ahead of the rest, as having bowled")]
    public void Compute_ShouldRankMatchPlayBowlerWithoutResultRow()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(2);
        var matchPlay = new Dictionary<BowlerId, MatchPlayFinish> { [ids[1]] = Out(16) };

        // Act
        var result = Compute(ids, [Row(ids[0], 1)], play: PlacementPlayFactory.Create(matchPlay: matchPlay));

        // Assert
        result.Positions.ShouldBe([
            new PositionDraft(ids[1], 1, true, null),
            new PositionDraft(ids[0], 2, true, null)]);
    }

    [Fact(DisplayName = "Compute should order bowlers with no place by qualifying block, then its high game, after placed bowlers")]
    public void Compute_ShouldRankUnplacedByBlockThenHighGame()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(5);
        var blocks = new Dictionary<BowlerId, QualifyingBlock>
        {
            [ids[0]] = QualifyingBlockFactory.Create(900, 200),
            [ids[1]] = QualifyingBlockFactory.Create(1000, 210),
            [ids[2]] = QualifyingBlockFactory.Create(1000, 250),
            [ids[4]] = QualifyingBlockFactory.Create(700, 180),
        };

        // Act: ids[3] has a result row but neither place nor block; ids[4] is placed with the lowest block
        var result = Compute(
            ids, [Row(ids[3], 0), Row(ids[4], 40)], play: PlacementPlayFactory.Create(blocks: blocks));

        // Assert
        result.Positions.Select(p => p.BowlerId).ShouldBe([ids[4], ids[2], ids[1], ids[0], ids[3]]);
        result.Positions.ShouldAllBe(p => p.Bowled);
    }

    [Fact(DisplayName = "Compute should keep place order for placed bowlers whatever their blocks")]
    public void Compute_ShouldIgnoreBlocks_WhenPlaced()
    {
        // Arrange
        var ids = AdvancementTestData.Ids(2);
        var blocks = new Dictionary<BowlerId, QualifyingBlock> { [ids[1]] = QualifyingBlockFactory.Create(1400) };

        // Act
        var result = Compute(ids, [Row(ids[0], 4), Row(ids[1], 4)], play: PlacementPlayFactory.Create(blocks: blocks));

        // Assert
        result.Positions.Select(p => p.BowlerId).ShouldBe([ids[0], ids[1]]);
    }
}
