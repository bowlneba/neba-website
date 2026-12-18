using Neba.Api.Features.TaxReporting.SetTaxPayAmount;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.SetTaxPayAmount;

[UnitTest]
[Component("TaxReporting")]
public sealed class SetTaxPayAmountSummaryTests
{
    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(404, TestDisplayName = "404")]
    [InlineData(409, TestDisplayName = "409")]
    [InlineData(422, TestDisplayName = "422")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange

        // Act
        var summary = new SetTaxPayAmountSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
