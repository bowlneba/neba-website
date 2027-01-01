using Neba.Api.Features.Tournaments.ListSidePrizeFunds;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListSidePrizeFunds;

[UnitTest]
[Component("Tournaments")]
public sealed class ListSidePrizeFundsSummaryTests
{
    [Theory(DisplayName = "Constructor should describe the endpoint and each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    [InlineData(404, TestDisplayName = "404")]
    public void Constructor_ShouldRegisterResponse(int statusCode)
    {
        // Arrange

        // Act
        var summary = new ListSidePrizeFundsSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
