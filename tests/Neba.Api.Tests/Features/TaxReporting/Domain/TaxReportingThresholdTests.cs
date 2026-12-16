using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxReportingThresholdTests
{
    [Theory(DisplayName = "IsMetBy should be true at or over the amount and false under it")]
    [InlineData(599.99, false, TestDisplayName = "A cent under")]
    [InlineData(600, true, TestDisplayName = "At the amount")]
    [InlineData(600.01, true, TestDisplayName = "A cent over")]
    public void IsMetBy_ShouldBeTrueAtOrOver(double total, bool expected)
    {
        // Arrange
        var threshold = TaxReportingThresholdFactory.Create(amount: 600m);

        // Act
        var met = threshold.IsMetBy((decimal)total);

        // Assert
        met.ShouldBe(expected);
    }

    [Theory(DisplayName = "Create should refuse a year or amount out of range")]
    [InlineData(1999, 600, TestDisplayName = "Year before 2000")]
    [InlineData(2101, 600, TestDisplayName = "Year after 2100")]
    [InlineData(2026, 0, TestDisplayName = "Zero amount")]
    [InlineData(2026, -1, TestDisplayName = "Negative amount")]
    public void Create_ShouldThrow_WhenOutOfRange(int taxYear, int amount)
    {
        // Arrange
        void Create() => TaxReportingThreshold.Create(taxYear, amount);

        // Act
        var exception = Record.Exception(Create);

        // Assert
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Theory(DisplayName = "Create should accept the first and last tax years")]
    [InlineData(2000, TestDisplayName = "2000")]
    [InlineData(2100, TestDisplayName = "2100")]
    public void Create_ShouldAcceptBoundaryYears(int taxYear)
    {
        // Arrange
        const decimal amount = 600m;

        // Act
        var threshold = TaxReportingThreshold.Create(taxYear, amount);

        // Assert
        threshold.TaxYear.ShouldBe(taxYear);
    }
}