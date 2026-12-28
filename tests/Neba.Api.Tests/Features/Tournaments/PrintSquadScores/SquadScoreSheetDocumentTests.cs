using System.Text;

using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrintSquadScores;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using QuestPDF.Fluent;

namespace Neba.Api.Tests.Features.Tournaments.PrintSquadScores;

[UnitTest]
[Component("Tournaments")]
public sealed class SquadScoreSheetDocumentTests
{
    private static SquadStandingsDto Squad(
        IReadOnlyCollection<SquadScoreRowDto>? finished = null,
        int entries = 93,
        int? spots = 5,
        int? advancing = 5,
        int? cutScore = 1100)
        => SquadStandingsDtoFactory.Create(finished: finished) with
        {
            Entries = entries,
            Spots = spots,
            Advancing = advancing,
            CutScore = cutScore
        };

    [Fact(DisplayName = "Generate should make a PDF with no logo, no cut and a did-not-finish group")]
    public void Generate_ShouldMakePdf_WhenNoLogoAndNoCut()
    {
        // Arrange
        var earlier = SquadId.New();
        var standings = SquadStandingsDtoFactory.Create(
            finished:
            [
                SquadScoreRowDtoFactory.Create(
                    sideCutAbbreviation: "SR", sideCutColor: "#FBF592", games: [300, 279, 248, 215, 233],
                    highGames: [1], bigBlockGames: [1, 2, 3], advancedInSquadId: earlier)
            ],
            didNotFinish: [SquadScoreRowDtoFactory.Create(games: [200, null, null, null, null])]) with
        {
            Spots = null,
            Advancing = null,
            CutScore = null
        };
        var sheet = SquadScoreSheetDtoFactory.Create(
            standings: standings,
            squadStarts: new Dictionary<SquadId, DateTimeOffset> { [earlier] = standings.StartsAt });

        // Act
        var result = SquadScoreSheetDocument.Generate(sheet);

        // Assert
        Encoding.ASCII.GetString(result, 0, 4).ShouldBe("%PDF");
    }

    [Fact(DisplayName = "Sixty bowlers should make two pages")]
    public void Build_ShouldMakeTwoPages_WhenSixtyBowlers()
    {
        // Arrange
        var standings = Squad(finished: SquadScoreRowDtoFactory.Bogus(60, seed: 6021), entries: 60);
        var sheet = SquadScoreSheetDtoFactory.Create(standings: standings);

        // Act
        var pages = SquadScoreSheetDocument.Build(sheet).GenerateImages();

        // Assert
        pages.Count().ShouldBe(2);
    }

    [Theory(DisplayName = "The cut line should follow the last finisher who advances")]
    [InlineData(new[] { true, true, false }, 1100, 1, TestDisplayName = "Between finishers")]
    [InlineData(new[] { true, true, true }, 1100, 2, TestDisplayName = "Everyone advances")]
    [InlineData(new[] { false, false, false }, null, -1, TestDisplayName = "No cut")]
    public void CutAfter_ShouldFollowTheLastAdvancer(bool[] advances, int? cutScore, int expected)
    {
        // Arrange
        var standings = Squad(
            finished: [.. advances.Select(advance => SquadScoreRowDtoFactory.Create(advances: advance))],
            cutScore: cutScore);

        // Act
        var result = SquadScoreSheetDocument.CutAfter(standings);

        // Assert
        result.ShouldBe(expected);
    }

    [Theory(DisplayName = "The summary should say the first thing that fits")]
    [InlineData(93, 5, 5, 1100, "93 entries, 5 spots, cut at 1100", TestDisplayName = "Cut")]
    [InlineData(93, 5, 7, 1100, "93 entries, 5 spots, 7 advance because of a tie at 1100", TestDisplayName = "Tie")]
    [InlineData(93, 5, 0, null, "93 entries, 5 spots", TestDisplayName = "No cut score")]
    [InlineData(1, null, null, null, "1 entry", TestDisplayName = "No cut ratio")]
    public void SummaryLine_ShouldDescribeTheCut(int entries, int? spots, int? advancing, int? cutScore, string expected)
    {
        // Arrange
        var standings = Squad(entries: entries, spots: spots, advancing: advancing, cutScore: cutScore);

        // Act
        var result = SquadScoreSheetDocument.SummaryLine(standings);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact(DisplayName = "The summary should say so when nobody has every game")]
    public void SummaryLine_ShouldSayNotEveryGameIsIn_WhenNobodyHasEveryGame()
    {
        // Arrange
        var standings = Squad(
            finished: [SquadScoreRowDtoFactory.Create(games: [200, 200, null, null, null])],
            spots: null, advancing: null, cutScore: null);

        // Act
        var result = SquadScoreSheetDocument.SummaryLine(standings);

        // Assert
        result.ShouldBe("93 entries. Not every game is in yet.");
    }

    [Theory(DisplayName = "The subtitle should give the squad, center and date")]
    [InlineData(0, "Sample Lanes", "Saturday 9 AM - Sample Lanes - January 9, 2027 - Scores", TestDisplayName = "On the hour")]
    [InlineData(30, " ", "Saturday 9:30 AM - January 9, 2027 - Scores", TestDisplayName = "Half past, no center")]
    public void Subtitle_ShouldDescribeTheSquad(int minutes, string center, string expected)
    {
        // Arrange
        var standings = SquadStandingsDtoFactory.Create(
            startsAt: SquadStandingsDtoFactory.ValidStartsAt.AddMinutes(minutes));
        var sheet = SquadScoreSheetDtoFactory.Create(standings: standings, bowlingCenterName: center);

        // Act
        var result = SquadScoreSheetDocument.Subtitle(sheet);

        // Assert
        result.ShouldBe(expected);
    }
}
