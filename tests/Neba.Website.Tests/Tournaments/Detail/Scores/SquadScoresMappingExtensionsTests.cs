using Neba.Api.Contracts.Tournaments.ListSquadScores;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail.Scores;

namespace Neba.Website.Tests.Tournaments.Detail.Scores;

[UnitTest]
[Component("Website.Tournaments.Scores")]
public sealed class SquadScoresMappingExtensionsTests
{
    private static SquadScoreRowResponse Row(params int?[] games)
        => SquadScoreRowResponseFactory.Create(games: games);

    private static SquadSheetViewModel Sheet(params SquadScoreRowResponse[] finished)
        => SquadScoresResponseFactory
            .Create([SquadStandingsResponseFactory.Create(finished: finished)])
            .ToViewModel().Squads[0];

    [Fact(DisplayName = "The games the API marks as the squad's high should be marked, finisher or not")]
    public void ToViewModel_ShouldMarkHighGames()
    {
        // Arrange
        var response = SquadScoresResponseFactory.Create([SquadStandingsResponseFactory.Create(
            finished: [SquadScoreRowResponseFactory.Create(games: [250, 180], highGames: [1])],
            didNotFinish: [SquadScoreRowResponseFactory.Create(games: [190, 210], highGames: [2])])]);

        // Act
        var sheet = response.ToViewModel().Squads[0];

        // Assert
        sheet.Finished[0].Games.Select(cell => cell.IsSquadHigh).ShouldBe([true, false, false, false, false]);
        sheet.DidNotFinish[0].Games.Select(cell => cell.IsSquadHigh).ShouldBe([false, true, false, false, false]);
    }

    [Theory(DisplayName = "Only a 300 should be perfect")]
    [InlineData(300, true, TestDisplayName = "300")]
    [InlineData(299, false, TestDisplayName = "299")]
    public void ToViewModel_ShouldMarkPerfectGames(int score, bool expected)
    {
        // Arrange
        var row = Row(score);

        // Act
        var sheet = Sheet(row);

        // Assert
        sheet.Finished[0].Games[0].IsPerfect.ShouldBe(expected);
    }

    [Fact(DisplayName = "The games the API marks as a big block should be marked")]
    public void ToViewModel_ShouldMarkBigBlocks()
    {
        // Arrange
        var row = SquadScoreRowResponseFactory.Create(games: [266, 267, 267, 180], bigBlockGames: [1, 2, 3]);

        // Act
        var sheet = Sheet(row);

        // Assert
        sheet.Finished[0].Games.Select(cell => cell.InBigBlock).ShouldBe([true, true, true, false, false]);
    }

    [Theory(DisplayName = "+/- should be signed, with E for even")]
    [InlineData(50, "+50", "scores__plus", TestDisplayName = "over")]
    [InlineData(-24, "\u221224", "scores__minus", TestDisplayName = "under")]
    [InlineData(0, "E", "scores__plus", TestDisplayName = "even")]
    public void ToViewModel_ShouldFormatOverUnder(int overUnder, string expected, string css)
    {
        // Arrange
        var row = SquadScoreRowResponseFactory.Create(overUnder: overUnder);

        // Act
        var sheet = Sheet(row);

        // Assert
        sheet.Finished[0].OverUnder.ShouldBe(expected);
        sheet.Finished[0].OverUnderCss.ShouldBe(css);
    }

    [Fact(DisplayName = "A bowler with no scores should have no total or +/-")]
    public void ToViewModel_ShouldLeaveTotalsEmpty_WhenNoScores()
    {
        // Arrange
        var row = Row(null, null);

        // Act
        var sheet = Sheet(row);

        // Assert
        sheet.Finished[0].Total.ShouldBeNull();
        sheet.Finished[0].OverUnder.ShouldBeEmpty();
    }

    [Theory(DisplayName = "A squad is partly imported only when no finisher has every game")]
    [InlineData(new[] { 200, 200 }, true, TestDisplayName = "everyone short")]
    [InlineData(new[] { 200, 200, 200, 200, 200 }, false, TestDisplayName = "someone has every game")]
    public void ToSheet_ShouldTellWhetherPartlyImported(int[] games, bool expected)
    {
        // Arrange
        var row = Row([.. games.Select(game => (int?)game)]);

        // Act
        var sheet = Sheet(row);

        // Assert
        sheet.IsPartlyImported.ShouldBe(expected);
    }

    [Fact(DisplayName = "A squad with no label and an unlisted earlier squad should still read")]
    public void ToSheet_ShouldFallBack_WhenLabelsAreMissing()
    {
        // Arrange
        var squad = SquadStandingsResponseFactory.Create(
            finished: [SquadScoreRowResponseFactory.Create(advancedInSquadId: "01JZ8K3M4N5P6Q7R8S9T0V1W2Z")]);

        // Act
        var sheet = squad.ToSheet(new Dictionary<string, string>());

        // Assert
        sheet.Label.ShouldBe("Sat 9 AM");
        sheet.Finished[0].AdvancedOn.ShouldBe("Advanced on an earlier squad");
    }

    [Fact(DisplayName = "The cut line should follow the last bowler who advances")]
    public void ToViewModel_ShouldPlaceCutAfterLastAdvancer()
    {
        // Arrange
        var response = SquadScoresResponseFactory.Create([SquadStandingsResponseFactory.Create(finished:
        [
            SquadScoreRowResponseFactory.Create(advances: true),
            SquadScoreRowResponseFactory.Create(),
            SquadScoreRowResponseFactory.Create(advances: true),
            SquadScoreRowResponseFactory.Create()
        ])]);

        // Act
        var sheet = response.ToViewModel().Squads[0];

        // Assert
        sheet.CutAfter.ShouldBe(2);
    }

    [Fact(DisplayName = "A squad with no cut score should have no cut line")]
    public void ToViewModel_ShouldHaveNoCutLine_WhenNoCutScore()
    {
        // Arrange
        var squad = SquadStandingsResponseFactory.Create(entries: 1, hasCut: false);

        // Act
        var sheet = SquadScoresResponseFactory.Create([squad]).ToViewModel().Squads[0];

        // Assert
        sheet.CutAfter.ShouldBe(-1);
        sheet.Summary.Spots.ShouldBeNull();
        sheet.Summary.Advancing.ShouldBeNull();
        sheet.Summary.Entries.ShouldBe("1 entry");
    }

    [Theory(DisplayName = "The summary should name the advancing count only when a tie adds more")]
    [InlineData(5, 7, "7 advance", TestDisplayName = "tie")]
    [InlineData(5, 5, null, TestDisplayName = "no tie")]
    [InlineData(5, 3, null, TestDisplayName = "fewer than spots")]
    public void ToViewModel_ShouldSummarize(int spots, int advancing, string? expected)
    {
        // Arrange
        var response = SquadScoresResponseFactory.Create(
            [SquadStandingsResponseFactory.Create(entries: 93, spots: spots, advancing: advancing)]);

        // Act
        var summary = response.ToViewModel().Squads[0].Summary;

        // Assert
        summary.Entries.ShouldBe("93 entries");
        summary.Spots.ShouldBe("5 spots");
        summary.Advancing.ShouldBe(expected);
    }

    [Theory(DisplayName = "A squad should be labeled by day and time")]
    [InlineData(0, "Sat 9 AM", TestDisplayName = "on the hour")]
    [InlineData(30, "Sat 9:30 AM", TestDisplayName = "half past")]
    public void ToViewModel_ShouldLabelSquads(int minutes, string expected)
    {
        // Arrange
        var response = SquadScoresResponseFactory.Create([SquadStandingsResponseFactory.Create(
            startsAt: SquadStandingsResponseFactory.ValidStartsAt.AddMinutes(minutes))]);

        // Act
        var sheet = response.ToViewModel().Squads[0];

        // Assert
        sheet.Label.ShouldBe(expected);
    }

    [Fact(DisplayName = "An advanced bowler should name the earlier squad, and a side cut should become a badge")]
    public void ToViewModel_ShouldCarryBadgeAndAdvancedOn()
    {
        // Arrange
        const string laterId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Z";
        var response = SquadScoresResponseFactory.Create(
        [
            SquadStandingsResponseFactory.Create(),
            SquadStandingsResponseFactory.Create(
                squadId: laterId,
                startsAt: SquadStandingsResponseFactory.ValidStartsAt.AddHours(4),
                finished:
                [
                    SquadScoreRowResponseFactory.Create(
                        sideCutAbbreviation: "SS", sideCutName: "Super Senior", sideCutColor: "#A7E3A1",
                        advancedInSquadId: SquadStandingsResponseFactory.ValidSquadId)
                ])
        ]);

        // Act
        var row = response.ToViewModel().Squads[1].Finished[0];

        // Assert
        row.AdvancedOn.ShouldBe("Advanced on Sat 9 AM");
        row.Badge.ShouldBe(SideCutBadgeFactory.Create());
    }
}