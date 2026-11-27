using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesPayoutTests
{
    [Theory(DisplayName = "Create should accept a position from 1 to 200 and an amount from 0 to 99,999.99")]
    [InlineData(1, "0", TestDisplayName = "lowest values")]
    [InlineData(200, "99999.99", TestDisplayName = "highest values")]
    public void Create_ShouldSucceed_WhenValuesAreInRange(int position, string text)
    {
        // Arrange
        var amount = decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var result = SeriesPayout.Create(position, BowlerId.New(), amount);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Position.ShouldBe(position);
        result.Value.Amount.ShouldBe(amount);
    }

    [Theory(DisplayName = "Create should refuse a position or an amount out of range")]
    [InlineData(0, "1", "Series.PrizeFund.PositionInvalid", TestDisplayName = "position zero")]
    [InlineData(201, "1", "Series.PrizeFund.PositionInvalid", TestDisplayName = "position above the cap")]
    [InlineData(1, "-0.01", "Series.PrizeFund.AmountInvalid", TestDisplayName = "negative amount")]
    [InlineData(1, "100000", "Series.PrizeFund.AmountInvalid", TestDisplayName = "amount above the cap")]
    [InlineData(1, "1.005", "Series.PrizeFund.AmountInvalid", TestDisplayName = "three decimals")]
    public void Create_ShouldFail_WhenValueIsOutOfRange(int position, string text, string code)
    {
        // Arrange
        var amount = decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var result = SeriesPayout.Create(position, BowlerId.New(), amount);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe(code);
    }

    [Fact(DisplayName = "ChangeAmount should keep the old amount when the new one is invalid")]
    public void ChangeAmount_ShouldKeepAmount_WhenInvalid()
    {
        // Arrange
        var item = SeriesPayoutFactory.Create(amount: 10m);

        // Act
        var result = item.ChangeAmount(-1m);

        // Assert
        result.IsError.ShouldBeTrue();
        item.Amount.ShouldBe(10m);
    }
}
