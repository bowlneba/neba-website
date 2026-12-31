using Neba.Api.Features.Tournaments.PrintLineage;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.PrintLineage;

[UnitTest]
[Component("Tournaments")]
public sealed class PrintLineageSummaryTests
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
        var summary = new PrintLineageSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
