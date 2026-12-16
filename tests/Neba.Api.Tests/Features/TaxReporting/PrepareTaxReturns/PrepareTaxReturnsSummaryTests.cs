using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.PrepareTaxReturns;

[UnitTest]
[Component("TaxReporting")]
public sealed class PrepareTaxReturnsSummaryTests
{
    [Theory(DisplayName = "Constructor should set the summary and register a response for each status code")]
    [InlineData(202, TestDisplayName = "202")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(409, TestDisplayName = "409")]
    [InlineData(422, TestDisplayName = "422")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange & Act
        var summary = new PrepareTaxReturnsSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
