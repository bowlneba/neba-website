using Neba.Api.Features.Bowlers.ResendBowlerAddress;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Bowlers.ResendBowlerAddress;

[UnitTest]
[Component("Bowlers")]
public sealed class ResendBowlerAddressSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new ResendBowlerAddressSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(202, TestDisplayName = "202")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(404, TestDisplayName = "404")]
    [InlineData(409, TestDisplayName = "409")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange & Act
        var summary = new ResendBowlerAddressSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
