using Neba.Api.Features.Tournaments.DownloadTournamentArtifact;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.DownloadTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class DownloadTournamentArtifactRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept valid IDs")]
    public void Validate_ShouldSucceed_WhenIdsAreValid()
    {
        // Arrange
        var request = DownloadTournamentArtifactRequestFactory.Create();

        // Act
        var result = new DownloadTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should refuse a TournamentId that is not a ULID")]
    [InlineData("", TestDisplayName = "empty")]
    [InlineData("abc", TestDisplayName = "too short")]
    public void Validate_ShouldFail_WhenTournamentIdIsInvalid(string value)
    {
        // Arrange
        var request = DownloadTournamentArtifactRequestFactory.Create(tournamentId: value);

        // Act
        var result = new DownloadTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
    }

    [Theory(DisplayName = "Validate should refuse a ArtifactId that is not a ULID")]
    [InlineData("", TestDisplayName = "empty")]
    [InlineData("abc", TestDisplayName = "too short")]
    public void Validate_ShouldFail_WhenArtifactIdIsInvalid(string value)
    {
        // Arrange
        var request = DownloadTournamentArtifactRequestFactory.Create(artifactId: value);

        // Act
        var result = new DownloadTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
    }
}
