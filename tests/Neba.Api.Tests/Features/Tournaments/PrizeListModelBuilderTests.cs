using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[UnitTest]
[Component("Tournaments")]
public sealed class PrizeListModelBuilderTests
{
    private static readonly BowlerId Winner = BowlerId.New();
    private static readonly BowlerId Second = BowlerId.New();

    private static PrizeListResult Result(BowlerId id, int place, decimal money, bool smart = false)
        => new(id, place, money, 10, smart);

    [Fact(DisplayName = "Build should take the high qualifier and title cash off the singles place money")]
    public void Build_ShouldSplitPlaceMoney()
    {
        // Arrange
        var data = PrizeListDataFactory.Create(results: [Result(Winner, 1, 700m), Result(Second, 2, 200m)]);

        // Act
        var model = PrizeListModelBuilder.Build(data,
        [
            SidePrizeDefinitionFactory.Create(bowlerId: Winner, amount: 75m),
            SidePrizeDefinitionFactory.Create(SidePrizeKind.TitleEntryCash, bowlerId: Winner, amount: 125m)
        ]);

        // Assert
        var first = model.Places[0];
        first.PlaceMoney.ShouldBe(500m);
        first.TitleEntryCash.ShouldBe(125m);
        first.ChampionsEntry.ShouldBeFalse();
        model.SidePrizes.ShouldHaveSingleItem().Kind.ShouldBe("HighQualifier");
    }

    [Fact(DisplayName = "Build should give a title winner an entry, and list them even with no money")]
    public void Build_ShouldGiveEntry_WhenNoTitleCash()
    {
        // Arrange
        var data = PrizeListDataFactory.Create(results: [Result(Winner, 1, 0m), Result(Second, 2, 0m)]);

        // Act
        var model = PrizeListModelBuilder.Build(data, []);

        // Assert
        var place = model.Places.ShouldHaveSingleItem();
        place.BowlerId.ShouldBe(Winner);
        place.ChampionsEntry.ShouldBeTrue();
    }

    [Fact(DisplayName = "Build should keep team title cash on its own line")]
    public void Build_ShouldKeepTeamTitleCashAsSidePrize()
    {
        // Arrange
        var data = PrizeListDataFactory.Create(TournamentType.Doubles, [Result(Winner, 1, 500m)]);

        // Act
        var model = PrizeListModelBuilder.Build(data,
            [SidePrizeDefinitionFactory.Create(SidePrizeKind.TitleEntryCash, bowlerId: Winner, amount: 125m)]);

        // Assert
        model.Places[0].PlaceMoney.ShouldBe(500m);
        model.Places[0].TitleEntryCash.ShouldBeNull();
        model.Places[0].ChampionsEntry.ShouldBeFalse();
        model.SidePrizes.ShouldHaveSingleItem().Amount.ShouldBe(125m);
    }

    [Fact(DisplayName = "Build should follow the result's scholarship mark for the high qualifier")]
    public void Build_ShouldMarkHighQualifierFromResult()
    {
        // Arrange
        var data = PrizeListDataFactory.Create(results: [Result(Winner, 1, 500m, smart: true)]);

        // Act
        var model = PrizeListModelBuilder.Build(data, [SidePrizeDefinitionFactory.Create(bowlerId: Winner)]);

        // Assert
        model.SidePrizes.ShouldHaveSingleItem().IsScholarship.ShouldBeTrue();
    }

    // Pinned before side prize funds existed, so a copy saved then does not read as out of date.
    [Theory(DisplayName = "Fingerprint should be unchanged for a tournament without side fund winners")]
    [InlineData("Public", "730d24f2bbf20a939cc878f4231afb7ee16603cec880058ce7102d700feda5e2", TestDisplayName = "Public copy text")]
    [InlineData("Usbc", "bf14c5f023ffb08036276e80449879b97d1450013485a19208c0bfb4e6f84282", TestDisplayName = "Usbc copy text")]
    public void Fingerprint_ShouldMatchEarlierHash_WhenNoFunds(string copy, string expected)
    {
        // Arrange
        var winner = new BowlerId("01000000000000000000000001");
        var data = PrizeListDataFactory.Create(
            results: [Result(winner, 1, 500m)],
            bowlers: new Dictionary<BowlerId, PrizeListBowler> { [winner] = PrizeListDataFactory.Bowler(usbcId: "1-2") });
        var model = PrizeListModelBuilder.Build(data, [SidePrizeDefinitionFactory.Ball(winner)]);

        // Act
        var hash = PrizeListModelBuilder.Fingerprint(model, PrizeListCopy.FromName(copy));

        // Assert
        hash.ShouldBe(expected);
    }

    [Fact(DisplayName = "Fingerprint should differ when only the bowler changes")]
    public void Fingerprint_ShouldDiffer_WhenBowlerChanges()
    {
        // Arrange
        var data = PrizeListDataFactory.Create(
            results: [Result(Winner, 1, 500m), Result(Second, 2, 200m)],
            bowlers: new Dictionary<BowlerId, PrizeListBowler>
            {
                [Winner] = PrizeListDataFactory.Bowler(),
                [Second] = PrizeListDataFactory.Bowler()
            });
        var one = PrizeListModelBuilder.Build(data, [SidePrizeDefinitionFactory.Ball(Winner)]);
        var other = PrizeListModelBuilder.Build(data, [SidePrizeDefinitionFactory.Ball(Second)]);

        // Act
        var first = PrizeListModelBuilder.Fingerprint(one, PrizeListCopy.Public);
        var changed = PrizeListModelBuilder.Fingerprint(other, PrizeListCopy.Public);

        // Assert
        changed.ShouldNotBe(first);
        first.Length.ShouldBe(64);
    }

    [Theory(DisplayName = "Fingerprint should cover only what each copy prints")]
    [InlineData("Public", "usbcId", false)]
    [InlineData("Usbc", "usbcId", true)]
    [InlineData("Public", "ball", true)]
    [InlineData("Usbc", "ball", false)]
    public void Fingerprint_ShouldCoverWhatTheCopyPrints(string copy, string change, bool differs)
    {
        // Arrange
        static PrizeListModel Model(string? usbcId, bool ball) => PrizeListModelBuilder.Build(
            PrizeListDataFactory.Create(
                results: [Result(Winner, 1, 500m)],
                bowlers: new Dictionary<BowlerId, PrizeListBowler>
                {
                    [Winner] = PrizeListDataFactory.Bowler(usbcId: usbcId)
                }),
            ball ? [SidePrizeDefinitionFactory.Ball(Winner)] : []);

        var before = Model(null, false);
        var after = change == "usbcId" ? Model("1-2", false) : Model(null, true);

        // Act
        var same = PrizeListModelBuilder.Fingerprint(before, PrizeListCopy.FromName(copy))
            == PrizeListModelBuilder.Fingerprint(after, PrizeListCopy.FromName(copy));

        // Assert
        same.ShouldBe(!differs);
    }

    private static PrizeListData FundData(params PrizeListSavedFund[] funds)
        => PrizeListDataFactory.Create(
            results: [Result(Winner, 1, 500m), Result(Second, 2, 200m)],
            bowlers: new Dictionary<BowlerId, PrizeListBowler>
            {
                [Winner] = PrizeListDataFactory.Bowler("Alex", "Adams", "1-2"),
                [Second] = PrizeListDataFactory.Bowler("Blair", "Brown", "3-4")
            },
            funds: funds);

    [Fact(DisplayName = "Build should sort funds by name and winners by place then name, leaving out a fund with no winners")]
    public void Build_ShouldSortFunds()
    {
        // Arrange
        var data = FundData(
            PrizeListSavedFundFactory.Create("Youth",
            [
                PrizeListSavedFundWinnerFactory.Create(Second, place: 1),
                PrizeListSavedFundWinnerFactory.Create(Winner, place: 1)
            ]),
            PrizeListSavedFundFactory.Create("Empty", []),
            PrizeListSavedFundFactory.Create("Senior", [PrizeListSavedFundWinnerFactory.Create(Winner)]));

        // Act
        var model = PrizeListModelBuilder.Build(data, []);

        // Assert
        model.Funds.Select(f => f.Name).ShouldBe(["Senior", "Youth"]);
        model.Funds[1].Winners.Select(w => w.BowlerId).ShouldBe([Winner, Second]);
    }

    [Fact(DisplayName = "Fingerprint should be the same when the winners are read in another order")]
    public void Fingerprint_ShouldIgnoreRowOrder()
    {
        // Arrange
        var first = PrizeListSavedFundWinnerFactory.Create(Winner, place: 1);
        var second = PrizeListSavedFundWinnerFactory.Create(Second, place: 2);
        var one = PrizeListModelBuilder.Build(FundData(PrizeListSavedFundFactory.Create(winners: [first, second])), []);
        var other = PrizeListModelBuilder.Build(FundData(PrizeListSavedFundFactory.Create(winners: [second, first])), []);

        // Act
        var hash = PrizeListModelBuilder.Fingerprint(one, PrizeListCopy.Public);

        // Assert
        PrizeListModelBuilder.Fingerprint(other, PrizeListCopy.Public).ShouldBe(hash);
    }

    [Theory(DisplayName = "Fingerprint should change with fund winners, and with a member ID on the USBC copy only")]
    [InlineData("Public", false, TestDisplayName = "Public copy")]
    [InlineData("Usbc", true, TestDisplayName = "Usbc copy")]
    public void Fingerprint_ShouldCoverFundWinners(string copyName, bool usbcIdCounts)
    {
        // Arrange
        var copy = PrizeListCopy.FromName(copyName);
        var none = PrizeListModelBuilder.Build(FundData(), []);
        var model = PrizeListModelBuilder.Build(
            FundData(PrizeListSavedFundFactory.Create(winners: [PrizeListSavedFundWinnerFactory.Create(Winner)])), []);
        var otherId = model with
        {
            Funds = [.. model.Funds.Select(f => f with { Winners = [.. f.Winners.Select(w => w with { UsbcId = "9-9" })] })]
        };

        // Act
        var hash = PrizeListModelBuilder.Fingerprint(model, copy);

        // Assert
        hash.ShouldNotBe(PrizeListModelBuilder.Fingerprint(none, copy));
        (PrizeListModelBuilder.Fingerprint(otherId, copy) != hash).ShouldBe(usbcIdCounts);
    }
}