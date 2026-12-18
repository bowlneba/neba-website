using Neba.Api.Features.TaxReporting.MarkTaxPayComplete;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.MarkTaxPayComplete;

[UnitTest]
[Component("TaxReporting")]
public sealed class MarkTaxPayCompleteSummaryTests
{
    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(409, TestDisplayName = "409")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange

        // Act
        var summary = new MarkTaxPayCompleteSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
