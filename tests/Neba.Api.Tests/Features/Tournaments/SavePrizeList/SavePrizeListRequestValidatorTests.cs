using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.Api.Features.Tournaments.SavePrizeList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.SavePrizeList;

[UnitTest]
[Component("Tournaments")]
public sealed class SavePrizeListRequestValidatorTests
{
    private static bool IsValid(SavePrizeListRequest request)
        => new SavePrizeListRequestValidator().Validate(request).IsValid;

    [Fact(DisplayName = "Validate should accept a good request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = SavePrizeListRequestFactory.Create(prizeList: PrizeListInputFactory.Create(
            [SidePrizeInputFactory.Create(), SidePrizeInputFactory.Create(SidePrizeKindValues.Ball)],
            highSideCutTotal: 100.50m,
            placeMarks: [PlaceScholarshipInputFactory.Create()]));

        // Act
        var result = IsValid(request);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should require a ULID tournament ID")]
    public void Validate_ShouldFail_WhenTournamentIdIsInvalid()
    {
        // Arrange
        var request = SavePrizeListRequestFactory.Create(tournamentId: "abc");

        // Act
        var result = IsValid(request);

        // Assert
        result.ShouldBeFalse();
    }

#nullable disable
    [Fact(DisplayName = "Validate should require the prize list")]
    public void Validate_ShouldFail_WhenPrizeListIsMissing()
    {
        // Arrange
        var request = SavePrizeListRequestFactory.Create() with { PrizeList = null };

        // Act
        var result = IsValid(request);

        // Assert
        result.ShouldBeFalse();
    }

    [Theory(DisplayName = "Validate should require both collections")]
    [InlineData(true, TestDisplayName = "Side prizes")]
    [InlineData(false, TestDisplayName = "Place marks")]
    public void Validate_ShouldFail_WhenACollectionIsMissing(bool sidePrizes)
    {
        // Arrange
        var list = PrizeListInputFactory.Create();
        var request = SavePrizeListRequestFactory.Create(
            prizeList: sidePrizes ? list with { SidePrizes = null } : list with { PlaceMarks = null });

        // Act
        var result = IsValid(request);

        // Assert
        result.ShouldBeFalse();
    }
#nullable enable

    [Theory(DisplayName = "Validate should refuse a high side cut total out of range")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("10000", TestDisplayName = "Too large")]
    [InlineData("1.005", TestDisplayName = "Part of a cent")]
    public void Validate_ShouldFail_WhenTotalIsOutOfRange(string total)
    {
        // Arrange
        var request = SavePrizeListRequestFactory.Create(prizeList: PrizeListInputFactory.Create(
            highSideCutTotal: decimal.Parse(total, System.Globalization.CultureInfo.InvariantCulture)));

        // Act
        var result = IsValid(request);

        // Assert
        result.ShouldBeFalse();
    }

    [Theory(DisplayName = "Validate should check each side prize")]
    [InlineData(99, null, SidePrizeInputFactory.ValidBowlerId, "75", TestDisplayName = "Unknown kind")]
    [InlineData(3, 99, SidePrizeInputFactory.ValidBowlerId, "75", TestDisplayName = "Unknown ball reason")]
    [InlineData(1, null, "abc", "75", TestDisplayName = "Bowler ID")]
    [InlineData(1, null, SidePrizeInputFactory.ValidBowlerId, "-1", TestDisplayName = "Negative amount")]
    [InlineData(1, null, SidePrizeInputFactory.ValidBowlerId, "10000", TestDisplayName = "Amount too large")]
    public void Validate_ShouldFail_WhenASidePrizeIsInvalid(int kind, int? ballReason, string bowlerId, string amount)
    {
        // Arrange
        var prize = SidePrizeInputFactory.Create(
            kind, ballReason, bowlerId, decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture));
        var request = SavePrizeListRequestFactory.Create(prizeList: PrizeListInputFactory.Create([prize]));

        // Act
        var result = IsValid(request);

        // Assert
        result.ShouldBeFalse();
    }

    [Theory(DisplayName = "Validate should check the place marks")]
    [InlineData(true, TestDisplayName = "Bowler marked twice")]
    [InlineData(false, TestDisplayName = "Bowler ID")]
    public void Validate_ShouldFail_WhenPlaceMarksAreInvalid(bool twice)
    {
        // Arrange
        var request = SavePrizeListRequestFactory.Create(prizeList: PrizeListInputFactory.Create(
            placeMarks: twice
                ? [PlaceScholarshipInputFactory.Create(), PlaceScholarshipInputFactory.Create(isScholarship: false)]
                : [PlaceScholarshipInputFactory.Create("abc")]));

        // Act
        var result = IsValid(request);

        // Assert
        result.ShouldBeFalse();
    }
}
