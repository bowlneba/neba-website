using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrizeListReports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.PrizeListReports;

[UnitTest]
[Component("Tournaments")]
public sealed class PrizeListContentTests
{
    private static PrizeListContent Public(PrizeListModel model) => PrizeListContent.From(model, PrizeListCopy.Public);

    private static PrizeListContent Usbc(PrizeListModel model) => PrizeListContent.From(model, PrizeListCopy.Usbc);

    [Fact(DisplayName = "From should list the facts, leaving out those unknown")]
    public void From_ShouldListFacts()
    {
        // Arrange
        var all = PrizeListModelFactory.Create(lanePatterns: ["A, 40 ft", "B, 42 ft"]);
        var none = PrizeListModelFactory.Create(entries: null, finalists: 0, lanePatterns: []);

        // Act
        var content = Public(all);
        var empty = Public(none);

        // Assert
        content.Facts.ShouldBe(["Entries: 94", "Finalists: 18", "Lane pattern: A, 40 ft; B, 42 ft"]);
        empty.Facts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The public copy should print display names, qualifying and points, and no member IDs")]
    public void From_ShouldPrintPublicPlaceLine()
    {
        // Arrange
        var model = PrizeListModelFactory.Create(places: [PrizeListPlaceRowFactory.Create()]);

        // Act
        var line = Public(model).Places.ShouldHaveSingleItem();

        // Assert
        line.ShouldBe(new PrizeListLine("1", "Alex Kim", null, "1,121", "", "100", "$1,200", false, true));
        Public(model).ShowsUsbcIds.ShouldBeFalse();
    }

    [Fact(DisplayName = "The USBC copy should print legal names, total pins and games, and no points")]
    public void From_ShouldPrintUsbcPlaceLine()
    {
        // Arrange
        var model = PrizeListModelFactory.Create(places: [PrizeListPlaceRowFactory.Create()]);

        // Act
        var line = Usbc(model).Places.ShouldHaveSingleItem();

        // Assert
        line.ShouldBe(new PrizeListLine(
            "1", "Alexander James Kim", "1042-18834", "2,004", "9", "", "$1,200", false, true));
        Usbc(model).ShowsUsbcIds.ShouldBeTrue();
    }

    [Theory(DisplayName = "Title entry cash and a Champions entry should show on the public copy only")]
    [InlineData(100, false, "$1,200\nToC Entry Paid out $100", "$1,300", TestDisplayName = "Paid out")]
    [InlineData(null, true, "$1,200\n+ ToC Entry", "$1,200", TestDisplayName = "Entry")]
    public void From_ShouldPrintTitleEntry(int? cash, bool entry, string publicPrize, string usbcPrize)
    {
        // Arrange
        var model = PrizeListModelFactory.Create(places:
            [PrizeListPlaceRowFactory.Create(titleEntryCash: cash, championsEntry: entry)]);

        // Act
        var printed = Public(model).Places.ShouldHaveSingleItem().Prize;
        var usbc = Usbc(model).Places.ShouldHaveSingleItem().Prize;

        // Assert
        printed.ShouldBe(publicPrize);
        usbc.ShouldBe(usbcPrize);
    }

    [Fact(DisplayName = "A place with nothing to print should be left out")]
    public void From_ShouldDropEmptyPlace()
    {
        // Arrange
        var model = PrizeListModelFactory.Create(places: [PrizeListPlaceRowFactory.Create(placeMoney: 0m)]);

        // Act
        var content = Public(model);

        // Assert
        content.Places.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A shared place should print its number once")]
    public void From_ShouldPrintSharedPlaceOnce()
    {
        // Arrange
        var model = PrizeListModelFactory.Create(places:
        [
            PrizeListPlaceRowFactory.Create(place: 5),
            PrizeListPlaceRowFactory.Create(place: 5),
            PrizeListPlaceRowFactory.Create(place: 7)
        ]);

        // Act
        var lines = Public(model).Places;

        // Assert
        lines.Select(line => (line.Label, line.StartsGroup)).ShouldBe([("5", true), ("", false), ("7", true)]);
    }

    [Fact(DisplayName = "SMART money should be marked beside the amount")]
    public void From_ShouldMarkSmart()
    {
        // Arrange
        var model = PrizeListModelFactory.Create(
            places: [PrizeListPlaceRowFactory.Create(championsEntry: true, isScholarship: true)],
            sidePrizes: [PrizeListSideRowFactory.Create(amount: 25m, isScholarship: true)]);

        // Act
        var content = Public(model);

        // Assert
        content.Places.ShouldHaveSingleItem().Prize.ShouldBe("$1,200 SMART\n+ ToC Entry");
        content.SidePrizes.ShouldHaveSingleItem().Prize.ShouldBe("$25 SMART");
        content.SidePrizes.ShouldHaveSingleItem().Smart.ShouldBeTrue();
    }

    [Theory(DisplayName = "Each side prize should print its label and award")]
    [InlineData("HighQualifier", null, null, "High qualifier", "$75", TestDisplayName = "High qualifier")]
    [InlineData("HighSideCut", null, "Senior", "High side cut (Senior)", "$75", TestDisplayName = "Side cut")]
    [InlineData("HighSideCut", null, null, "High side cut", "$75", TestDisplayName = "Side cut unnamed")]
    [InlineData("TitleEntryCash", null, null, "ToC Entry Paid out", "$75", TestDisplayName = "Title cash")]
    [InlineData("UnusedEntry", null, null, "Unused Tournament of Champions entry", "$75", TestDisplayName = "Unused")]
    [InlineData("Ball", "FirstOut", null, "First out of the money", "Bowling ball certificate", TestDisplayName = "First out")]
    [InlineData("Ball", "Raffle", null, "Raffle", "Bowling ball certificate", TestDisplayName = "Raffle")]
    [InlineData("Ball", "Other", null, "Other", "Bowling ball certificate", TestDisplayName = "Other ball")]
    public void From_ShouldLabelSidePrize(string kind, string? reason, string? sideCut, string label, string award)
    {
        // Arrange
        var model = PrizeListModelFactory.Create(
            sidePrizes: [PrizeListSideRowFactory.Create(kind, reason, sideCutName: sideCut)]);

        // Act
        var line = Public(model).SidePrizes.ShouldHaveSingleItem();

        // Assert
        (line.Label, line.Prize).ShouldBe((label, award));
    }

    [Fact(DisplayName = "Tied side cut winners should share a group")]
    public void From_ShouldGroupTies()
    {
        // Arrange
        var model = PrizeListModelFactory.Create(sidePrizes:
        [
            PrizeListSideRowFactory.Create("HighSideCut", sideCutName: "Senior"),
            PrizeListSideRowFactory.Create("HighSideCut", sideCutName: "Women")
        ]);

        // Act
        var lines = Public(model).SidePrizes;

        // Assert
        lines.Select(line => line.StartsGroup).ShouldBe([true, false]);
    }

    [Fact(DisplayName = "The USBC copy should have no ball lines")]
    public void From_ShouldDropBalls_ForUsbc()
    {
        // Arrange
        var model = PrizeListModelFactory.Create(sidePrizes:
        [
            PrizeListSideRowFactory.Create(),
            PrizeListSideRowFactory.Create("Ball", "Raffle")
        ]);

        // Act
        var lines = Usbc(model).SidePrizes;

        // Assert
        lines.ShouldHaveSingleItem().Name.ShouldBe("Daniela Marie Ruiz");
    }

    [Fact(DisplayName = "A team winner's title entry cash should join their USBC place line")]
    public void From_ShouldAddTeamTitleCashToPlace()
    {
        // Arrange
        var winner = BowlerId.New();
        var model = PrizeListModelFactory.Create(
            places: [PrizeListPlaceRowFactory.Create(bowlerId: winner, placeMoney: 500m)],
            sidePrizes: [PrizeListSideRowFactory.Create("TitleEntryCash", bowlerId: winner, amount: 100m)]);

        // Act
        var usbc = Usbc(model);
        var printed = Public(model);

        // Assert
        usbc.Places.ShouldHaveSingleItem().Prize.ShouldBe("$600");
        usbc.SidePrizes.ShouldBeEmpty();
        printed.Places.ShouldHaveSingleItem().Prize.ShouldBe("$500");
        printed.SidePrizes.ShouldHaveSingleItem().Prize.ShouldBe("$100");
    }

    [Fact(DisplayName = "Title entry cash with no place line should stay a side line for USBC")]
    public void From_ShouldKeepTitleCash_WhenNoPlaceLine()
    {
        // Arrange
        var model = PrizeListModelFactory.Create(
            places: [], sidePrizes: [PrizeListSideRowFactory.Create("TitleEntryCash", amount: 100m)]);

        // Act
        var usbc = Usbc(model);

        // Assert
        usbc.SidePrizes.ShouldHaveSingleItem().Prize.ShouldBe("$100");
    }

    [Theory(DisplayName = "From should give each fund its own lines, with the member ID on the USBC copy only")]
    [InlineData("Public", "Dana Ruiz", null, TestDisplayName = "Public copy")]
    [InlineData("Usbc", "Daniela Marie Ruiz", "2210-55107", TestDisplayName = "USBC copy")]
    public void From_ShouldListFunds(string copy, string name, string? usbcId)
    {
        // Arrange
        var model = PrizeListModelFactory.Create(funds:
        [
            PrizeListFundFactory.Create(winners:
            [
                PrizeListFundRowFactory.Create(place: 1, amount: 100.50m, isScholarship: true),
                PrizeListFundRowFactory.Create(place: 1)
            ])
        ]);

        // Act
        var content = PrizeListContent.From(model, PrizeListCopy.FromName(copy));

        // Assert
        var fund = content.Funds.ShouldHaveSingleItem();
        fund.Heading.ShouldBe("Youth Prize Fund");
        fund.Lines.Select(l => (l.Label, l.Name, l.UsbcId, l.Score, l.Prize, l.Smart)).ShouldBe(
        [
            ("1", name, usbcId, "1,187", "$100.5 SMART", true),
            (string.Empty, name, usbcId, "1,187", "$100", false)
        ]);
    }
}