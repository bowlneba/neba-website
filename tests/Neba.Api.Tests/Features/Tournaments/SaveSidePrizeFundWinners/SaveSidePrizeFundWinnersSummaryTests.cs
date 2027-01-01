using Neba.Api.Features.Tournaments.SaveSidePrizeFundWinners;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.SaveSidePrizeFundWinners;

[UnitTest]
[Component("Tournaments")]
public sealed class SaveSidePrizeFundWinnersSummaryTests
{
    [Theory(DisplayName = "Constructor should describe the endpoint and each status code")]
    [InlineData(204, TestDisplayName = "204")]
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
        var summary = new SaveSidePrizeFundWinnersSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
