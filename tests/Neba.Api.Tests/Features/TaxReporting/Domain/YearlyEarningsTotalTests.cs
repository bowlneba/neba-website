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
}
