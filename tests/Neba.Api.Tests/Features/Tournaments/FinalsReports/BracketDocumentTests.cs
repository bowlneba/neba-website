using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Reports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using QuestPDF.Fluent;

namespace Neba.Api.Tests.Features.Tournaments.FinalsReports;

[UnitTest]
[Component("Tournaments")]
public sealed class BracketDocumentTests
{
    private static readonly ReportHeading Heading = new(
        "Summer Singles", "Sample Lanes, July 10-11, 2027, Match Play Bracket", null, DateTimeOffset.UnixEpoch);

    private static FinalsCutReading Seeded(int finalists)
        => FinalsCutReadingFactory.Create(cut: FinalsCutFactory.Create() with
        {
            FinalistCount = finalists,
            Seeds = [.. Enumerable.Range(1, finalists).Select(n => new FinalsSeed(n, FinalsCutFieldFactory.Id(n), null))],
        });

    private static FinalsMatch HeadToHead(
        int round, int number, FinalsMatchCompetitor first, FinalsMatchCompetitor second)
        => new(round, number, 1, [first, second]);

    // Seeds 1 to 4, played to a champion.
    private static FinalsMatchPlay Four(params FinalsMatch[] matches)
        => FinalsMatchPlayFactory.Create(
            [.. Enumerable.Range(1, 4).Select(n => FinalsMatchPlayFactory.Finalist(n))], matches);

    private static BracketSlot SlotOf(BracketContent content, int round, int seed)
        => content.Model.Rounds[round].Single(slot => slot?.Seed == seed)!;

    [Fact(DisplayName = "A tie should print both scores with the roll-off, and say what they mean")]
    public void From_ShouldPrintRollOff_WhenTied()
    {
        // Arrange
        var matchPlay = Four(
            HeadToHead(4, 1,
                FinalsMatchPlayFactory.Competitor(1, won: true, games: [235], rollOff: 40),
                FinalsMatchPlayFactory.Competitor(4, games: [235], rollOff: 32)),
            HeadToHead(4, 2,
                FinalsMatchPlayFactory.Competitor(2, won: true),
                FinalsMatchPlayFactory.Competitor(3, forfeited: true)));

        // Act
        var content = BracketContent.From(null, matchPlay);

        // Assert
        SlotOf(content, 0, 1).Score.ShouldBe("235-40");
        SlotOf(content, 0, 4).Score.ShouldBe("235-32");
        SlotOf(content, 0, 3).Score.ShouldBe("Forfeit");
        content.FooterNote.ShouldBe("235-40 means a score of 235 and 40 in the roll-off");
        content.Model.Notes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A tie with no roll-off score should say so in the match")]
    public void From_ShouldSayRollOffNotEntered_WhenMissing()
    {
        // Arrange
        var matchPlay = Four(
            HeadToHead(4, 1, FinalsMatchPlayFactory.Competitor(1), FinalsMatchPlayFactory.Competitor(4)),
            HeadToHead(4, 2,
                FinalsMatchPlayFactory.Competitor(2, won: true), FinalsMatchPlayFactory.Competitor(3)));

        // Act
        var content = BracketContent.From(null, matchPlay);

        // Assert
        content.Model.Notes[(0, 1)].Note.ShouldBe("Roll-off not entered");
        content.FooterNote.ShouldBeNull();
    }

    [Fact(DisplayName = "Two games should print as their total, and the winners move on")]
    public void From_ShouldPrintTotals_ForTwoGames()
    {
        // Arrange
        var matchPlay = Four(
            HeadToHead(4, 1,
                FinalsMatchPlayFactory.Competitor(1, won: true, games: [200, 215]),
                FinalsMatchPlayFactory.Competitor(4, games: [180, 190])),
            HeadToHead(4, 2,
                FinalsMatchPlayFactory.Competitor(3, won: true, games: [220, 221]),
                FinalsMatchPlayFactory.Competitor(2, games: [180, 190])),
            HeadToHead(2, 1,
                FinalsMatchPlayFactory.Competitor(3, won: true, games: [230, 231]),
                FinalsMatchPlayFactory.Competitor(1, games: [190, 191])));

        // Act
        var content = BracketContent.From(null, matchPlay);

        // Assert
        SlotOf(content, 0, 1).Score.ShouldBe("415");
        SlotOf(content, 1, 3).Score.ShouldBe("461");
        SlotOf(content, 1, 3).Won.ShouldBeTrue();
        content.Model.Rounds[^1][0]!.Seed.ShouldBe(3);
    }

    [Fact(DisplayName = "With only the play-in saved, the byes should come from the calculated seeds")]
    public void From_ShouldCombinePlayInWithCalculatedByes()
    {
        // Arrange: 35 finalists, seeds 30 to 35 in the play-in. Seed 30 won its match.
        var reading = Seeded(35);
        (int High, int Low)[] pairs = [(32, 33), (31, 34), (30, 35)];
        var matchPlay = FinalsMatchPlayFactory.Create(
            [.. Enumerable.Range(30, 6).Select(n => FinalsMatchPlayFactory.Finalist(n))],
            [
                .. pairs.Select((pair, i) => HeadToHead(35, i + 1,
                    FinalsMatchPlayFactory.Competitor(pair.High, won: true, games: [215]),
                    FinalsMatchPlayFactory.Competitor(pair.Low, games: [190])))
            ]);

        // Act
        var content = BracketContent.From(reading, matchPlay);

        // Assert
        content.Model.FieldSize.ShouldBe(35);
        var second = content.Model.Rounds[1].Select(slot => slot?.Seed).OfType<int>().ToList();
        second.Order().ShouldBe(Enumerable.Range(1, 32));
        content.Model.Rounds[0].Count(slot => slot?.Score.Length > 0).ShouldBe(6);
    }

    [Fact(DisplayName = "Before roll call a roll-off spot should name those in it")]
    public void From_ShouldShowRollOffSpots_BeforeRollCall()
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
        var content = BracketContent.From(reading, FinalsMatchPlay.Create([], []));

        // Assert
        SlotOf(content, 0, 4).RollOff.ShouldBe(
            [FinalsCutReadingFactory.NameOf(4).LastName, FinalsCutReadingFactory.NameOf(5).LastName]);
        content.Model.Rounds[^1][0].ShouldBeNull();
    }

    [Theory(DisplayName = "A bracket should print on one page at any size")]
    [InlineData(2)]
    [InlineData(35)]
    [InlineData(64)]
    public void Build_ShouldUseOnePage(int finalists)
    {
        // Arrange
        var content = BracketContent.From(Seeded(finalists), FinalsMatchPlay.Create([], []));

        // Act
        var pages = BracketDocument.Build(Heading, content)
            .GenerateImages(new QuestPDF.Infrastructure.ImageGenerationSettings { RasterDpi = 36 })
            .Count();

        // Assert
        pages.ShouldBe(1);
    }
}
