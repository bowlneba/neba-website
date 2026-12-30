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
public sealed class FinalsRecapSheetDocumentTests
{
    private static readonly FinalsMatchPlay NoMatchPlay = FinalsMatchPlay.Create([], []);

    private static FinalsCutReading Seeded(int finalists)
        => FinalsCutReadingFactory.Create(cut: FinalsCutFactory.Create() with
        {
            FinalistCount = finalists,
            Seeds = [.. Enumerable.Range(1, finalists).Select(n => new FinalsSeed(n, FinalsCutFieldFactory.Id(n), null))],
        });

    [Fact(DisplayName = "A bracket of 35 should have 3 sheets for the round of 35 and 16 for the round of 32")]
    public void Bracket_ShouldMakeOneSheetPerMatch()
    {
        // Arrange

        // Act
        var rounds = FinalsRecapContent.Bracket(Seeded(35), NoMatchPlay);

        // Assert
        rounds.Select(r => r.Name)
            .ShouldBe(["Round of 35", "Round of 32", "Round of 16", "Round of 8", "Round of 4", "Final"]);
        rounds[0].Printable(false).Count.ShouldBe(3);
        rounds[1].Printable(true).Count.ShouldBe(16);
        rounds[1].Printable(false).Count.ShouldBe(13);
        rounds[2].Printable(false).ShouldBeEmpty();
        rounds[0].Sheets[0].Label.ShouldBe("Round of 35, match 1");
        rounds[1].Sheets.SelectMany(s => new[] { s.Top, s.Bottom })
            .ShouldContain(line => line.Name == "Winner of round of 35, match 1");
    }

    [Fact(DisplayName = "The final should have no line for where the winner goes")]
    public void Bracket_ShouldLeaveNextLineOffTheFinal()
    {
        // Arrange

        // Act
        var rounds = FinalsRecapContent.Bracket(Seeded(4), NoMatchPlay);

        // Assert
        rounds[0].Sheets.ShouldAllBe(s => s.HasNextLine);
        rounds[^1].Sheets.Single().HasNextLine.ShouldBeFalse();
        rounds[^1].Sheets.Single().Label.ShouldBe("Final");
    }

    [Fact(DisplayName = "A roll-off place should not be determined")]
    public void Bracket_ShouldTreatRollOffAsUndetermined()
    {
        // Arrange
        var rollOff = new FinalsRollOff(
            FinalsRollOffKind.LastSeed, null, 200, [FinalsCutFieldFactory.Id(4), FinalsCutFieldFactory.Id(5)], 1, []);
        var reading = FinalsCutReadingFactory.Create(cut: FinalsCutFactory.Create() with
        {
            Seeds = [.. Enumerable.Range(1, 3).Select(n => new FinalsSeed(n, FinalsCutFieldFactory.Id(n), null)),
                new FinalsSeed(4, null, rollOff)],
        });

        // Act
        var first = FinalsRecapContent.Bracket(reading, NoMatchPlay)[0];

        // Assert
        first.Printable(false).Count.ShouldBe(1);
        first.Sheets[0].Bottom.Name.ShouldStartWith("Roll-off: ");
    }

    [Fact(DisplayName = "With only the play-in saved, its winners should be known in the next round")]
    public void Bracket_ShouldShowPlayInWinners()
    {
        // Arrange
        (int High, int Low)[] pairs = [(32, 33), (31, 34), (30, 35)];
        var matchPlay = FinalsMatchPlayFactory.Create(
            [.. Enumerable.Range(30, 6).Select(n => FinalsMatchPlayFactory.Finalist(n))],
            [
                .. pairs.Select((pair, i) => new FinalsMatch(35, i + 1, 1,
                [
                    FinalsMatchPlayFactory.Competitor(pair.High, won: true, games: [215]),
                    FinalsMatchPlayFactory.Competitor(pair.Low, games: [190]),
                ]))
            ]);

        // Act
        var rounds = FinalsRecapContent.Bracket(Seeded(35), matchPlay);

        // Assert
        rounds[1].Printable(false).Count.ShouldBe(16);
    }

    [Fact(DisplayName = "An eliminator of 12 should pair bowlers in seed order with no next line")]
    public void Eliminator_ShouldPairInSeedOrder()
    {
        // Arrange

        // Act
        var rounds = FinalsRecapContent.Eliminator(Seeded(12), NoMatchPlay);

        // Assert
        rounds[0].Printable(false).Count.ShouldBe(4);
        rounds[0].Sheets[0].Top.Seed.ShouldBe("5");
        rounds[0].Sheets[0].Bottom.Seed.ShouldBe("6");
        rounds[1].Printable(true).Count.ShouldBe(4);
        rounds[1].Printable(false).Count.ShouldBe(2);
        rounds[1].Sheets[^1].Bottom.Name.ShouldBe("Advances from round 1");
        rounds.SelectMany(r => r.Sheets).ShouldAllBe(s => !s.HasNextLine);
    }

    [Fact(DisplayName = "An eliminator with round 1 saved should know who is in round 2")]
    public void Eliminator_ShouldKnowSavedWinners()
    {
        // Arrange
        int[] scores = [219, 198, 241, 179, 226, 214, 225, 187];
        var matchPlay = FinalsMatchPlayFactory.Create(
            [.. Enumerable.Range(5, 8).Select(n => FinalsMatchPlayFactory.Finalist(n))],
            [new FinalsMatch(12, 1, 4,
                [.. scores.Select((score, i) => FinalsMatchPlayFactory.Competitor(5 + i, i % 2 == 0, games: [score]))])]);

        // Act
        var rounds = FinalsRecapContent.Eliminator(Seeded(12), matchPlay);

        // Assert
        rounds[0].Sheets.Select(s => s.Top.Seed).ShouldBe(["5", "7", "9", "11"]);
        rounds[1].Printable(false).Count.ShouldBe(4);
    }

    [Theory(DisplayName = "Sheets should print four to a page")]
    [InlineData(1, 3, 1, false)]
    [InlineData(2, 16, 4, false)]
    [InlineData(2, 16, 4, true)]
    public void Build_ShouldPutFourOnAPage(int games, int count, int expected, bool hasLogo)
    {
        // Arrange
        var logo = hasLogo ? ReportDocument.NebaLogo : null;
        var sheet = new RecapSheet(
            "Round of 32, match 16",
            new("32", "Christopher Vandermeulen-Maplethorpe Jr"),
            new(string.Empty, "Winner of round of 35, match 1", false),
            true);

        // Act
        var pages = FinalsRecapSheetDocument
            .Build("Sample Tournament of Champions", logo, [.. Enumerable.Repeat(sheet, count)], games)
            .GenerateImages(new ImageGenerationSettings { RasterDpi = 36 })
            .Count();

        // Assert
        pages.ShouldBe(expected);
    }
}