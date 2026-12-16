using Neba.Api.Features.TaxReporting.OrderMailedCopy;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.OrderMailedCopy;

[UnitTest]
[Component("TaxReporting")]
public sealed class OrderMailedCopySummaryTests
{
    [Theory(DisplayName = "Constructor should set the summary and register a response for each status code")]
    [InlineData(202, TestDisplayName = "202")]
    [InlineData(204, TestDisplayName = "204")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(404, TestDisplayName = "404")]
    [InlineData(409, TestDisplayName = "409")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange & Act
        var summary = new OrderMailedCopySummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
