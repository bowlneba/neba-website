using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Reports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Neba.Api.Tests.Features.Tournaments.FinalsReports;

[UnitTest]
[Component("Tournaments")]
public sealed class EliminatorDocumentTests
{
    private static readonly ReportHeading Heading = new(
        "Sample Eliminator", "Sample Lanes, July 10-11, 2027, Match Play", null, DateTimeOffset.UnixEpoch);

    private static FinalsCutReading Seeded(int finalists)
        => FinalsCutReadingFactory.Create(cut: FinalsCutFactory.Create() with
        {
            FinalistCount = finalists,
            Seeds = [.. Enumerable.Range(1, finalists).Select(n => new FinalsSeed(n, FinalsCutFieldFactory.Id(n), null))],
        });

    // Seeds 5 to 12 bowl round 1; 9 and 10 tie at the line and 9 wins the roll-off.
    private static FinalsMatchPlay RoundOne(bool seeded = true)
    {
        int[] scores = [219, 198, 241, 179, 214, 214, 225, 187];
        bool[] won = [true, false, true, false, true, false, true, false];

        return FinalsMatchPlayFactory.Create(
            [.. Enumerable.Range(5, 8).Select(n => FinalsMatchPlayFactory.Finalist(n, seeded: seeded))],
            [
                new FinalsMatch(12, 1, 4,
                [
                    .. scores.Select((score, i) => FinalsMatchPlayFactory.Competitor(
                        5 + i, won[i], games: [score], rollOff: (5 + i) switch { 9 => 40, 10 => 32, _ => null }))
                ]),
            ]);
    }

    [Fact(DisplayName = "Before match play every round should print with what is known")]
    public void From_ShouldPrintEveryRound_BeforeMatchPlay()
    {
        // Arrange

        // Act
        var content = EliminatorContent.From(Seeded(12), FinalsMatchPlay.Create([], []));

        // Assert
        content.Sections.Select(s => s.Name).ShouldBe(["Round 1", "Round 2", "Round 3", "Final"]);
        content.Sections.Select(s => s.Summary)
            .ShouldBe(["8 bowlers, 4 advance", "8 bowlers, 4 advance", "4 bowlers, 2 advance", "2 bowlers, 1 wins"]);
        content.Sections[0].Rows.Select(r => r.Seed).ShouldBe(["5", "6", "7", "8", "9", "10", "11", "12"]);
        content.Sections[1].Rows.Select(r => r.Seed).ShouldBe(["1", "2", "3", "4", "", "", "", ""]);
        content.Sections[0].Byes.ShouldBe(["Malcolm Meadowcroft", "Joel Zellwood", "Benjamin Underhill", "Quentin Halloway"]);
        content.Sections.ShouldAllBe(s => s.CutAfter == null);
    }

    [Fact(DisplayName = "A saved round should list scores in order with the line under those who advanced")]
    public void From_ShouldOrderByScore_WhenRoundSaved()
    {
        // Arrange

        // Act: only the first round is saved, so the byes come from the calculated seeds.
        var content = EliminatorContent.From(Seeded(12), RoundOne());

        // Assert
        var first = content.Sections[0];
        first.Rows.Select(r => r.Score).ShouldBe(["241", "225", "219", "214-40", "214-32", "198", "187", "179"]);
        first.CutAfter.ShouldBe(4);
        content.FooterNote.ShouldBe("214-40 means a score of 214 and 40 in the roll-off");
        content.Sections[1].Rows.Select(r => r.Seed).ShouldBe(["1", "2", "3", "4", "5", "7", "9", "11"]);
    }

    [Fact(DisplayName = "Blank seeds should print blank and order by calculated seed")]
    public void From_ShouldOrderByCalculatedSeed_WhenSeedsBlank()
    {
        // Arrange: a two bowler final that has come over with no seeds.
        var matchPlay = FinalsMatchPlayFactory.Create(
            [FinalsMatchPlayFactory.Finalist(2, seeded: false), FinalsMatchPlayFactory.Finalist(1, seeded: false)],
            [new FinalsMatch(2, 1, 1,
            [
                FinalsMatchPlayFactory.Competitor(2, forfeited: true),
                FinalsMatchPlayFactory.Competitor(1, won: true, games: [236]),
            ])]);

        // Act
        var content = EliminatorContent.From(Seeded(2), matchPlay);

        // Assert
        content.Sections.Single().Rows.ShouldBe(
        [
            new("", "Al Bowler1, champion", "236", true),
            new("", "Al Bowler2", "Forfeit"),
        ]);
    }

    [Theory(DisplayName = "An eliminator should print, long ones running to more pages")]
    [InlineData(12, 1)]
    [InlineData(64, 3)]
    public void Build_ShouldRender(int finalists, int atLeast)
    {
        // Arrange
        var content = EliminatorContent.From(Seeded(finalists), FinalsMatchPlay.Create([], []));

        // Act
        var pages = EliminatorDocument.Build(Heading, content)
            .GenerateImages(new ImageGenerationSettings { RasterDpi = 36 })
            .Count();

        // Assert
        pages.ShouldBeGreaterThanOrEqualTo(atLeast);
    }
}