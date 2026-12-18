using System.Globalization;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class ReturnAmountsTests
{
    [Theory(DisplayName = "Amounts should be whole cents, over zero and within the column")]
    [InlineData("0", "0", TestDisplayName = "Nothing")]
    [InlineData("1.001", "0", TestDisplayName = "Part of a cent in prize money")]
    [InlineData("10", "1.001", TestDisplayName = "Part of a cent in payouts")]
    [InlineData("-1", "10", TestDisplayName = "Negative part")]
    [InlineData("10000000", "0", TestDisplayName = "Over the column")]
    public void Create_ShouldRefuseAmounts(string prizeMoney, string seriesPayouts)
    {
        // Arrange
        var earnings = YearlyEarningsTotalFactory.Create(
            decimal.Parse(prizeMoney, CultureInfo.InvariantCulture),
            decimal.Parse(seriesPayouts, CultureInfo.InvariantCulture));

        // Act
        var result = ReturnAmounts.Create(earnings);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.AmountsInvalid);
    }

    [Fact(DisplayName = "Amounts should keep each part and their total")]
    public void Create_ShouldKeepThePartsAndTotal()
    {
        // Arrange
        var earnings = YearlyEarningsTotalFactory.Create(1_500.25m, 750.50m);

        // Act
        var amounts = ReturnAmounts.Create(earnings).Value;

        // Assert
        amounts.TournamentPrizeMoney.ShouldBe(1_500.25m);
        amounts.SeriesPayouts.ShouldBe(750.50m);
        amounts.Total.ShouldBe(2_250.75m);
        amounts.ToString().ShouldBe("[REDACTED]");
    }

    [Fact(DisplayName = "A draft's input should never print itself")]
    public void DraftInput_ShouldRedact()
    {
        // Arrange
        var input = TaxReturnDraftInputFactory.Create();

        // Act
        var text = input.ToString();

        // Assert
        text.ShouldBe("[REDACTED]");
    }

    [Fact(DisplayName = "Amounts should accept pay on its own")]
    public void Create_ShouldKeepPay()
    {
        // Arrange
        var earnings = YearlyEarningsTotalFactory.Create(0m, 0m, 2_500.50m);

        // Act
        var amounts = ReturnAmounts.Create(earnings).Value;

        // Assert
        amounts.Pay.ShouldBe(2_500.50m);
        amounts.Total.ShouldBe(2_500.50m);
    }

    [Fact(DisplayName = "Amounts should refuse pay with a part of a cent")]
    public void Create_ShouldRefusePay_WhenFractionalCent()
    {
        // Arrange
        var earnings = YearlyEarningsTotalFactory.Create(10m, 0m, 1.001m);

        // Act
        var result = ReturnAmounts.Create(earnings);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.AmountsInvalid);
    }
}