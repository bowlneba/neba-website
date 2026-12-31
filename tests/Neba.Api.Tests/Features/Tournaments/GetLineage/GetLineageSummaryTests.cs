using Neba.Api.Features.Tournaments.GetLineage;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.GetLineage;

[UnitTest]
[Component("Tournaments")]
public sealed class GetLineageSummaryTests
{
    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200)]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(409)]
    [InlineData(500)]
    public void Constructor_ShouldRegisterResponse_WhenConstructed(int statusCode)
    {
        // Arrange
        // Act
        var summary = new GetLineageSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
