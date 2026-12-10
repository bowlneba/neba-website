using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class ReportingThresholdTests
{
    [Theory(DisplayName = "IsMetBy should be true at or over the amount and false under it")]
    [InlineData(599.99, false)]
    [InlineData(600, true)]
    [InlineData(600.01, true)]
    public void IsMetBy_ShouldBeTrueAtOrOver(double total, bool expected)
    {
        // Arrange
        var threshold = ReportingThresholdFactory.Create(amount: 600m);

        // Act
        var met = threshold.IsMetBy((decimal)total);

        // Assert
        met.ShouldBe(expected);
    }
}
