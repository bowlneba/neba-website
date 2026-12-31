using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.PrizeList;

namespace Neba.Website.Tests.Tournaments.Portal.PrizeList;

[UnitTest]
[Component("Website.Tournaments.Portal.PrizeListForm")]
public sealed class PrizeListFormTests
{
    private const string Id = PrizeBowlerResponseFactory.ValidBowlerId;
    private const string Second = "01JSTX1234567890ABCDEFGH2J";

    private static readonly PrizeBowlerResponse[] Two =
    [
        PrizeBowlerResponseFactory.Create(),
        PrizeBowlerResponseFactory.Create(Second, "Dana Ruiz")
    ];

    private static PrizeListForm Form(PrizeListResponse response) => PrizeListForm.From(response);

    [Fact(DisplayName = "A singles list never saved should start from the suggestions, with a first out and a raffle row")]
    public void From_ShouldStartFromSuggestions()
    {
        // Arrange
        var response = PrizeListResponseFactory.Create(suggestions: [SidePrizeResponseFactory.Create()]);

        // Act
        var form = Form(response);

        // Assert
        form.HighQualifierIds.ShouldBe([Id]);
        form.HighQualifierAmount.ShouldBe("75");
        form.SideCutTotal.ShouldBe("50");
        form.Balls.Select(row => (row.Reason, row.BowlerId)).ShouldBe(
            [(BallPrizeReasonNames.FirstOut, null), (BallPrizeReasonNames.Raffle, null)]);
        form.ShowsHighSideCut.ShouldBeTrue();
    }

    [Fact(DisplayName = "A saved list should start from what is saved, not from the suggestions")]
    public void From_ShouldStartFromSaved()
    {
        // Arrange
        var response = PrizeListResponseFactory.Create(
            savedAtUtc: PrizeListResponseFactory.ValidSavedAtUtc,
            sidePrizes: [SidePrizeResponseFactory.Create(SidePrizeKindNames.Ball, BallPrizeReasonNames.Other)],
            suggestions: [SidePrizeResponseFactory.Create()]);

        // Act
        var form = Form(response);

        // Assert
        form.HighQualifierIds.ShouldBe([null]);
        form.Balls.ShouldHaveSingleItem().Reason.ShouldBe(BallPrizeReasonNames.Other);
    }

    [Fact(DisplayName = "Doubles should start with two empty high qualifiers and two first out rows")]
    public void From_ShouldShapeDoubles()
    {
        // Arrange
        var response = PrizeListResponseFactory.Create(
            teamSize: 2, suggestions: [SidePrizeResponseFactory.Create()]);

        // Act
        var form = Form(response);

        // Assert
        form.HighQualifierIds.ShouldBe([null, null]);
        form.ShowsHighSideCut.ShouldBeFalse();
        form.ShowsRaffle.ShouldBeFalse();
        form.Balls.Select(row => row.Reason).ShouldBe(
            [BallPrizeReasonNames.FirstOut, BallPrizeReasonNames.FirstOut]);
    }

    [Fact(DisplayName = "Trios should show no balls")]
    public void From_ShouldHideBalls_ForTrios()
    {
        // Arrange
        var response = PrizeListResponseFactory.Create(teamSize: 3);

        // Act
        var form = Form(response);

        // Assert
        form.ShowsBalls.ShouldBeFalse();
        form.Balls.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A title winner with saved cash should be ticked, and a saved winner no longer first stays")]
    public void From_ShouldFillTitleLines()
    {
        // Arrange
        var response = PrizeListResponseFactory.Create(
            savedAtUtc: PrizeListResponseFactory.ValidSavedAtUtc,
            bowlers: Two,
            sidePrizes: [SidePrizeResponseFactory.Create(SidePrizeKindNames.TitleEntryCash, bowlerId: Second, amount: 250m)],
            titleWinners: [TitleWinnerResponseFactory.Create()]);

        // Act
        var form = Form(response);

        // Assert
        form.TitleLines.Select(line => (line.BowlerId, line.IsCash, line.IsStale, line.Amount))
            .ShouldBe([(Id, false, false, "300"), (Second, true, true, "250")]);
    }

    [Theory(DisplayName = "The split line should show on a tie, or when rounding changes a lone share")]
    [InlineData("51", 1, null, TestDisplayName = "Lone whole dollar")]
    [InlineData("50.50", 1, "Alex Kim receives $51.", TestDisplayName = "Lone with cents")]
    [InlineData("75", 2,
        "Split 2 ways, each share rounded up to a whole dollar: Alex Kim and Dana Ruiz receive $38 each, $76 in all.",
        TestDisplayName = "Tie")]
    public void SplitText_ShouldDescribeShares(string total, int winners, string? expected)
    {
        // Arrange
        var form = Form(PrizeListResponseFactory.Create(bowlers: Two));
        form.SideCutTotal = total;
        foreach (var bowler in Two.Take(winners))
        {
            form.AddSideCutWinner(bowler.BowlerId);
        }

        // Act
        var text = form.SplitText;

        // Assert
        text.ShouldBe(expected);
    }

    [Fact(DisplayName = "Place money should drop the high qualifier and one-bowler title cash as they are typed")]
    public void PlaceMoney_ShouldFollowEdits()
    {
        // Arrange
        var form = Form(PrizeListResponseFactory.Create(
            titleWinners: [TitleWinnerResponseFactory.Create()],
            suggestions: [SidePrizeResponseFactory.Create()]));
        form.TitleLines[0].IsCash = true;
        form.HighQualifierAmount = "100";

        // Act
        var money = form.PlaceMoney(form.Places[0]);

        // Assert
        money.ShouldBe(600m);
    }

    [Fact(DisplayName = "A high qualifier recorded with less than the prize should warn")]
    public void HighQualifierWarnings_ShouldWarn()
    {
        // Arrange
        var form = Form(PrizeListResponseFactory.Create(
            suggestions: [SidePrizeResponseFactory.Create()],
            placePrizes: [PlacePrizeResponseFactory.Create(recordedMoney: 50m)]));

        // Act
        var warnings = form.HighQualifierWarnings.ToList();

        // Assert
        warnings.ShouldBe(["Alex Kim is recorded with less than $75."]);
    }

    [Theory(DisplayName = "A bad amount should stop the save at its field")]
    [InlineData("", TestDisplayName = "Missing")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("10000", TestDisplayName = "Too large")]
    [InlineData("1.005", TestDisplayName = "Part of a cent")]
    public void Check_ShouldRefuseAmounts(string amount)
    {
        // Arrange
        var form = Form(PrizeListResponseFactory.Create(
            savedAtUtc: PrizeListResponseFactory.ValidSavedAtUtc,
            sidePrizes: [SidePrizeResponseFactory.Create()]));
        form.HighQualifierAmount = amount;

        // Act
        var problems = form.Check();

        // Assert
        problems.ShouldHaveSingleItem().FieldId.ShouldBe("pl-hq-amount");
    }

    [Fact(DisplayName = "Balls with no bowler or a repeated reason, and removed winners, should stop the save")]
    public void Check_ShouldRefuseRows()
    {
        // Arrange
        var form = Form(PrizeListResponseFactory.Create(
            savedAtUtc: PrizeListResponseFactory.ValidSavedAtUtc,
            bowlers: [PrizeBowlerResponseFactory.Create(), PrizeBowlerResponseFactory.Create(Second, "Gone", isRemoved: true)],
            sidePrizes:
            [
                SidePrizeResponseFactory.Create(SidePrizeKindNames.Ball),
                SidePrizeResponseFactory.Create(SidePrizeKindNames.Ball),
                SidePrizeResponseFactory.Create(SidePrizeKindNames.HighSideCut, bowlerId: Second)
            ]));
        form.AddBall(BallPrizeReasonNames.Other);

        // Act
        var problems = form.Check();

        // Assert
        problems.Select(problem => problem.FieldId).ShouldBe(["pl-cut-" + Second, "pl-ball-1", "pl-ball-2"]);
    }

    [Fact(DisplayName = "The request should send winners without amounts, SMART only where allowed, and changed marks only")]
    public void ToRequest_ShouldBuildRequest()
    {
        // Arrange
        var form = Form(PrizeListResponseFactory.Create(
            bowlers: [PrizeBowlerResponseFactory.Create(), PrizeBowlerResponseFactory.Create(Second, "Youth", mayTakeScholarship: true)],
            suggestions: [SidePrizeResponseFactory.Create()],
            placePrizes:
            [
                PlacePrizeResponseFactory.Create(),
                PlacePrizeResponseFactory.Create(2, Second, "Youth")
            ]));
        form.AddSideCutWinner(Id);
        form.AddSideCutWinner(Second);
        form.Balls[0].BowlerId = Second;
        form.Places[1].IsScholarship = true;

        // Act
        var request = form.ToRequest("tournament");

        // Assert
        request.TournamentId.ShouldBe("tournament");
        request.PrizeList.HighSideCutTotal.ShouldBe(50m);
        request.PrizeList.PlaceMarks.ShouldHaveSingleItem().BowlerId.ShouldBe(Second);
        request.PrizeList.SidePrizes.Select(p => (p.Kind, p.BallReason, p.BowlerId, p.Amount, p.IsScholarship)).ShouldBe(
        [
            (SidePrizeKindValues.HighQualifier, null, Id, 75m, false),
            (SidePrizeKindValues.HighSideCut, null, Id, null, false),
            (SidePrizeKindValues.HighSideCut, null, Second, null, true),
            (SidePrizeKindValues.Ball, BallPrizeReasonValues.FirstOut, Second, null, false)
        ]);
    }

    [Theory(DisplayName = "Check should refuse a high side cut share that rounds up past the largest amount")]
    [InlineData("9999.50", 1, true)]
    [InlineData("9999", 1, false)]
    [InlineData("9999.50", 2, false)]
    public void Check_ShouldRefuseAShareTooLarge(string total, int winners, bool isRefused)
    {
        // Arrange
        var form = Form(PrizeListResponseFactory.Create(bowlers: Two));
        form.SideCutTotal = total;
        foreach (var bowler in Two.Take(winners))
        {
            form.AddSideCutWinner(bowler.BowlerId);
        }

        // Act
        var problems = form.Check();

        // Assert
        problems.Any(problem => problem.FieldId == "pl-cut-total").ShouldBe(isRefused);
    }
}