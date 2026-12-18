using Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.RemoveTaxPayAmount;

[UnitTest]
[Component("TaxReporting")]
public sealed class RemoveTaxPayAmountSummaryTests
{
    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(204, TestDisplayName = "204")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(409, TestDisplayName = "409")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange

        // Act
        var summary = new RemoveTaxPayAmountSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
