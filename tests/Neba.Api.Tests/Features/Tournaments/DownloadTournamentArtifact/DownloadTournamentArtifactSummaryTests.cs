using Neba.Api.Features.Tournaments.DownloadTournamentArtifact;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.DownloadTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class DownloadTournamentArtifactSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new DownloadTournamentArtifactSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(404, TestDisplayName = "404")]
    [InlineData(429, TestDisplayName = "429")]
    public void Constructor_ShouldRegisterResponse_WhenConstructed(int statusCode)
    {
        // Arrange

        // Act
        var summary = new DownloadTournamentArtifactSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
