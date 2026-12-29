using Neba.Api.Features.Tournaments.DeleteTournamentArtifact;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.DeleteTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class DeleteTournamentArtifactSummaryTests
{
    [Fact(DisplayName = "Constructor should set the summary and description")]
    public void Constructor_ShouldSetSummaryAndDescription_WhenConstructed()
    {
        // Arrange

        // Act
        var summary = new DeleteTournamentArtifactSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Theory(DisplayName = "Constructor should register a response for each status code")]
    [InlineData(204, TestDisplayName = "204")]
    [InlineData(400, TestDisplayName = "400")]
    [InlineData(401, TestDisplayName = "401")]
    [InlineData(403, TestDisplayName = "403")]
    public void Constructor_ShouldRegisterResponse_WhenConstructed(int statusCode)
    {
        // Arrange

        // Act
        var summary = new DeleteTournamentArtifactSummary();

        // Assert
        summary.Responses.ShouldContainKey(statusCode);
    }
}
