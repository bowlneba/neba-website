using Neba.Api.Features.Tournaments.MakeLineageOfficial;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.MakeLineageOfficial;

[UnitTest]
[Component("Tournaments")]
public sealed class MakeLineageOfficialSummaryTests
{
    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(204)]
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
        var summary = new MakeLineageOfficialSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.ShouldContainKey(statusCode);
    }
}
