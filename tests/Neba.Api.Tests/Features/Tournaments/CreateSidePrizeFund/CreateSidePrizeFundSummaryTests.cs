using Neba.Api.Features.Tournaments.CreateSidePrizeFund;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.CreateSidePrizeFund;

[UnitTest]
[Component("Tournaments")]
public sealed class CreateSidePrizeFundSummaryTests
{
    [Theory(DisplayName = "Constructor should describe the endpoint and each status code")]
    [InlineData(201, TestDisplayName = "201")]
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
        var summary = new CreateSidePrizeFundSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
