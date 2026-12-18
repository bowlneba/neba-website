using Neba.Api.Features.TaxReporting.GetTaxPay;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxPay;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxPaySummaryTests
{
    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange

        // Act
        var summary = new GetTaxPaySummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
