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

    [Fact(DisplayName = "Every bowler with the squad's high score in a game should be marked, finisher or not")]
    public void ToViewModel_ShouldMarkAllHighGameTies()
    {
        // Arrange
        var response = SquadScoresResponseFactory.Create([SquadStandingsResponseFactory.Create(
            finished: [Row(250, 180), Row(250, 200)],
            didNotFinish: [Row(190, 210)])]);

        // Act
        var sheet = response.ToViewModel().Squads[0];

        // Assert
        sheet.Finished.Select(row => row.Games[0].IsSquadHigh).ShouldBe([true, true]);
        sheet.Finished.Select(row => row.Games[1].IsSquadHigh).ShouldBe([false, false]);
        sheet.DidNotFinish[0].Games[1].IsSquadHigh.ShouldBeTrue();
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

    [Theory(DisplayName = "A full block of three should be marked at 800 or more")]
    [InlineData(266, false, TestDisplayName = "799")]
    [InlineData(267, true, TestDisplayName = "800")]
    public void ToViewModel_ShouldMarkBigBlocks(int third, bool expected)
    {
        // Arrange
        var row = Row(266, 267, third, 180, 180);

        // Act
        var sheet = Sheet(row);

        // Assert
        sheet.Finished[0].Games.Select(cell => cell.InBigBlock).ShouldBe([expected, expected, expected, false, false]);
    }

    [Fact(DisplayName = "A block short of a game should not be marked")]
    public void ToViewModel_ShouldNotMarkIncompleteBlock()
    {
        // Arrange
        var row = Row(150, 150, 150, 300, 300, null);

        // Act
        var sheet = Sheet(row);

        // Assert
        sheet.Finished[0].Games.ShouldAllBe(cell => !cell.InBigBlock);
    }

    [Theory(DisplayName = "+/- should count 200 for each game bowled")]
    [InlineData(230, 220, "+50", "scores__plus", TestDisplayName = "over")]
    [InlineData(180, 196, "\u221224", "scores__minus", TestDisplayName = "under")]
    [InlineData(190, 210, "E", "scores__plus", TestDisplayName = "even")]
    public void ToViewModel_ShouldFormatOverUnder(int first, int second, string expected, string css)
    {
        // Arrange
        var row = Row(first, second, null);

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
        var squad = new SquadStandingsResponse
        {
            SquadId = SquadStandingsResponseFactory.ValidSquadId,
            StartsAt = SquadStandingsResponseFactory.ValidStartsAt,
            Entries = 1,
            Finished = [SquadScoreRowResponseFactory.Create(advances: true)],
            DidNotFinish = []
        };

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
        row.Badge.ShouldBe(new SideCutBadge("SS", "Super Senior", "#A7E3A1"));
    }
}