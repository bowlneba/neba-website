using Neba.Api.Features.Tournaments.UploadTournamentArtifactFile;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.UploadTournamentArtifactFile;

[UnitTest]
[Component("Tournaments")]
public sealed class UploadTournamentArtifactFileSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new UploadTournamentArtifactFileSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(200, TestDisplayName = "200")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    public void Constructor_ShouldRegisterResponse_WhenConstructed(int statusCode)
    {
        // Arrange

        // Act
        var summary = new UploadTournamentArtifactFileSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
