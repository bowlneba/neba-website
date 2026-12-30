using System.Text;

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
public sealed class CutSheetDocumentTests
{
    private static readonly ReportHeading Heading = new(
        "Summer Singles", "Sample Lanes, July 10-11, 2027, Cut Sheet", null,
        new DateTimeOffset(2027, 7, 11, 13, 5, 0, TimeSpan.FromHours(-4)));

    private static List<FinalsEntrySpec> Squad(int first, int count, int top, params bool?[] fits)
        => [.. Enumerable.Range(0, count).Select(i => new FinalsEntrySpec(first + i, top - (i * 3), fits))];

    // Three squads of 32, 80 and 49, with 28 Seniors and too few Super Seniors for a spot of their own.
    private static FinalsCutReading Large()
    {
        var morning = Squad(1, 32, 1127);
        var afternoon = Squad(100, 74, 1227);
        afternoon.AddRange(Squad(200, 6, 900, true, true));
        var sunday = Squad(300, 27, 1249);
        sunday.AddRange(Squad(400, 22, 1000, false, true));

        var cut = FinalsCutFactory.Create(field: FinalsCutFieldFactory.Create(
            [morning, afternoon, sunday], poolRatios: [7, 7]));

        return FinalsCutReadingFactory.Create(cut: cut, poolNames: ["Super Senior", "Senior"]);
    }

    private static CutSheetContent Content(FinalsCutReading reading, FinalsCutOutcome? outcome = null)
        => CutSheetContent.From(reading, outcome ?? FinalsCutOutcome.None);

    [Fact(DisplayName = "A large cut sheet should fit one page")]
    public void Build_ShouldMakeOnePage_WhenLargeTournament()
    {
        // Arrange
        var content = Content(Large());

        // Act
        var pages = CutSheetDocument.Build(Heading, content).GenerateImages().ToList();

        // Assert
        pages.Count.ShouldBe(1);
        Encoding.ASCII.GetString(CutSheetDocument.Generate(Heading, content), 0, 4).ShouldBe("%PDF");
    }

    [Fact(DisplayName = "Each side cut heading should take that side cut's color")]
    public void From_ShouldColorSideCutHeadings()
    {
        // Arrange
        var reading = Large() with { PoolColors = ["#FF0000", "#FFFF00"] };

        // Act
        var content = Content(reading);

        // Assert
        content.SideCuts.Select(box => box.HeadingColor).ShouldBe(["#FF0000", "#FFFF00"]);
        content.Squads.ShouldAllBe(box => box.HeadingColor == null);
    }

    [Theory(DisplayName = "Heading words should be black or white to suit the fill")]
    [InlineData("#FFFF00", "#000000")]
    [InlineData("#FFC0CB", "#000000")]
    [InlineData("#0000FF", "#FFFFFF")]
    [InlineData("#800080", "#FFFFFF")]
    public void TextOn_ShouldPickReadableColor(string fill, string expected)
    {
        // Arrange

        // Act
        var color = CutSheetDocument.TextOn(fill);

        // Assert
        color.ShouldBe(expected);
    }

    [Fact(DisplayName = "The sheet should count entries and describe each side cut")]
    public void From_ShouldDescribeSideCuts()
    {
        // Arrange
        var reading = Large();

        // Act
        var content = Content(reading);

        // Assert
        content.Totals.Select(t => t.Value + " " + t.Label).ShouldBe(
        [
            "161 Entries", "161 Bowlers", content.Totals[2].Value + " Finalists", "6 Super Senior entries",
            "28 Senior entries",
        ]);
        content.SideCuts[0].Facts.ShouldBe(["6 entries, no spot", "Counted in Senior"]);
        content.SideCuts[0].CutScore.ShouldBeNull();
        content.SideCuts[1].Facts.ShouldContain("Includes 6 from Super Senior");
        content.Squads[0].Title.ShouldBe("Saturday 9 AM");
        content.Squads[0].Facts.ShouldBe(["32 entries, 5 spots"]);
        content.Key.ShouldStartWith("The score in a heading is the lowest that got in.");
    }

    [Fact(DisplayName = "A repeat qualifier should be noted with the score that seeds them")]
    public void From_ShouldNoteEarlierSquad_WhenBowlerAdvancedTwice()
    {
        // Arrange
        List<FinalsEntrySpec> morning = [new(1, 1412), .. Squad(10, 11, 1300)];
        List<FinalsEntrySpec> afternoon = [new(1, 1455), .. Squad(100, 11, 1300)];
        var reading = FinalsCutReadingFactory.Create(
            cut: FinalsCutFactory.Create(field: FinalsCutFieldFactory.Create([morning, afternoon])));

        // Act
        var content = Content(reading);

        // Assert
        content.Squads[1].Rows[0].Note.ShouldBe("Advanced Sat 9 AM, seeded on 1455");
    }

    [Fact(DisplayName = "A squad still to bowl should show its held spots and the first five out")]
    public void From_ShouldShowHeldSpots_WhenProjected()
    {
        // Arrange
        List<FinalsEntrySpec> unbowled = [.. Enumerable.Range(100, 24).Select(bowler => new FinalsEntrySpec(bowler))];
        var reading = FinalsCutReadingFactory.Create(
            cut: FinalsCutFactory.Create(field: FinalsCutFieldFactory.Create([Squad(1, 24, 1200), unbowled])));

        // Act
        var content = Content(reading);

        // Assert
        content.Squads[1].Facts.ShouldBe(["24 paid entries, 4 spots held"]);
        content.Squads[1].Body.ShouldBe("Still to bowl");
        content.Squads[1].CutScore.ShouldBeNull();
        content.Totals[2].Note.ShouldBe("4 held for Sat 1 PM");
        content.Others.Single(box => box.Title == "First five out").Rows.Count.ShouldBe(5);
    }

    [Fact(DisplayName = "A re-entry should be marked while a squad is still to bowl")]
    public void From_ShouldMarkReEntry_WhenProjected()
    {
        // Arrange
        List<FinalsEntrySpec> unbowled =
            [new(5), .. Enumerable.Range(100, 23).Select(bowler => new FinalsEntrySpec(bowler))];
        var reading = FinalsCutReadingFactory.Create(
            cut: FinalsCutFactory.Create(field: FinalsCutFieldFactory.Create([Squad(1, 24, 1200), unbowled])));

        // Act
        var content = Content(reading);

        // Assert
        content.AtLarge!.Rows.ShouldHaveSingleItem().Note.ShouldBe("Entered Sat 1 PM, Re-entry");
        content.Key.ShouldContain("Re-entry: bowled more than one squad.");
    }

    [Fact(DisplayName = "A re-entry should not be marked once every squad is scored")]
    public void From_ShouldNotMarkReEntry_WhenEverySquadScored()
    {
        // Arrange
        List<FinalsEntrySpec> afternoon = [new(5, 700), .. Squad(100, 23, 1000)];
        var reading = FinalsCutReadingFactory.Create(
            cut: FinalsCutFactory.Create(field: FinalsCutFieldFactory.Create([Squad(1, 24, 1200), afternoon])));

        // Act
        var content = Content(reading);

        // Assert
        content.AtLarge!.Rows.ShouldHaveSingleItem().Note.ShouldBeNull();
        content.Key.ShouldNotContain("Re-entry");
    }

    // Field 5 from 25 entries: 4 from the squad and one at large, with bowlers 10 and 11 tied for it.
    private static FinalsCutReading Tie()
        => FinalsCutReadingFactory.Create(cut: FinalsCutFactory.Create(field: FinalsCutFieldFactory.Create(
        [
            [
                new(1, 1200), new(2, 1190), new(3, 1180), new(4, 1170), new(10, 1050), new(11, 1050),
                .. Enumerable.Range(500, 19).Select(bowler => new FinalsEntrySpec(bowler, 700)),
            ]
        ])));

    [Fact(DisplayName = "A roll-off should list the tied bowlers only in its own box")]
    public void From_ShouldBoxRollOff()
    {
        // Arrange
        var reading = Tie();

        // Act
        var content = Content(reading);

        // Assert
        var rollOff = content.Others.ShouldHaveSingleItem();
        rollOff.Facts.ShouldBe(["2 bowlers for 1 spot at large"]);
        rollOff.Rows.Count.ShouldBe(2);
        content.AtLarge!.Rows.ShouldBeEmpty();
        content.AtLarge.Facts.ShouldBe(["1 spot, 1 by roll-off"]);
    }

    [Fact(DisplayName = "After match play the sheet should mark who bowled, who did not and who replaced them")]
    public void From_ShouldAddMarks_WhenMatchPlayHasComeOver()
    {
        // Arrange
        var outcome = new FinalsCutOutcome(
            new Dictionary<Ulid, FinalsCutMark>
            {
                [FinalsCutFieldFactory.Id(4)] = FinalsCutMark.DidNotBowlFinals,
                [FinalsCutFieldFactory.Id(10)] = FinalsCutMark.Advanced,
            },
            [FinalsCutFieldFactory.Id(500)]);

        // Act
        var content = Content(Tie(), outcome);

        // Assert
        content.Squads[0].Rows[3].Note.ShouldBe("Did not bowl finals");
        content.AtLarge!.Rows.ShouldHaveSingleItem().Note.ShouldBe("Replacement");
        content.Others.Single().Rows[0].Note.ShouldBe("Advanced");
        content.Key.ShouldContain("Advanced: won the roll-off.");
        content.Key.ShouldContain("Replacement: took the spot");
    }
}