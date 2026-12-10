using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.GetBowlerYearlyEarnings;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetBowlerYearlyEarningsSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new GetBowlerYearlyEarningsSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(404, TestDisplayName = "404")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange & Act
        var summary = new GetBowlerYearlyEarningsSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
