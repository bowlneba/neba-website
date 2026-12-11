using Neba.Api.Features.Memberships.GetMemberCounts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Memberships.GetMemberCounts;

[UnitTest]
[Component("Memberships")]
public sealed class GetMemberCountsSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription()
    {
        // Arrange & Act
        var summary = new GetMemberCountsSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange & Act
        var summary = new GetMemberCountsSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
