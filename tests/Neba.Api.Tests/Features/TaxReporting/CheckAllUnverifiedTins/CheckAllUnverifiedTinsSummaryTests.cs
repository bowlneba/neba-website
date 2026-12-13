using Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.CheckAllUnverifiedTins;

[UnitTest]
[Component("TaxReporting")]
public sealed class CheckAllUnverifiedTinsSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new CheckAllUnverifiedTinsSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(202, TestDisplayName = "202")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange & Act
        var summary = new CheckAllUnverifiedTinsSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
