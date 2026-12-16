using Neba.Api.Features.TaxReporting.MarkTaxReturnCorrected;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.MarkTaxReturnCorrected;

[UnitTest]
[Component("TaxReporting")]
public sealed class MarkTaxReturnCorrectedSummaryTests
{
    [Theory(DisplayName = "Constructor should set the summary and register a response for each status code")]
    [InlineData(204, TestDisplayName = "204")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(404, TestDisplayName = "404")]
    [InlineData(409, TestDisplayName = "409")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange & Act
        var summary = new MarkTaxReturnCorrectedSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
