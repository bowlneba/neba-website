using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class YearlyEarningsTotalTests
{
    [Fact(DisplayName = "Total should add tournament prize money and Series payouts")]
    public void Total_ShouldAddBothParts()
    {
        // Arrange
        var earnings = YearlyEarningsTotalFactory.Create(tournamentPrizeMoney: 1_000m, seriesPayouts: 250.50m);

        // Act
        var total = earnings.Total;

        // Assert
        total.ShouldBe(1_250.50m);
    }

    [Fact(DisplayName = "Total should be zero when both parts are zero")]
    public void Total_ShouldBeZero_WhenBothPartsAreZero()
    {
        // Arrange & Act
        var total = YearlyEarningsTotal.None.Total;

        // Assert
        total.ShouldBe(0m);
    }

    [Fact(DisplayName = "Total should add prize money, payouts and pay")]
    public void Total_ShouldAddPay()
    {
        // Arrange
        var earnings = YearlyEarningsTotalFactory.Create(tournamentPrizeMoney: 1_000m, seriesPayouts: 250m, pay: 500.25m);

        // Act
        var total = earnings.Total;

        // Assert
        total.ShouldBe(1_750.25m);
    }

    [Fact(DisplayName = "Pay should default to 0")]
    public void Pay_ShouldDefaultToZero()
    {
        // Arrange

        // Act
        var earnings = new YearlyEarningsTotal(1_000m, 250m);

        // Assert
        earnings.Pay.ShouldBe(0m);
    }
}