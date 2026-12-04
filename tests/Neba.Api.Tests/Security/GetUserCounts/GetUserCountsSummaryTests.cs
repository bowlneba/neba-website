using Neba.Api.Security.GetUserCounts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.GetUserCounts;

[UnitTest]
[Component("Security")]
public sealed class GetUserCountsSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange
        // Act
        var summary = new GetUserCountsSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange
        // Act
        var summary = new GetUserCountsSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
