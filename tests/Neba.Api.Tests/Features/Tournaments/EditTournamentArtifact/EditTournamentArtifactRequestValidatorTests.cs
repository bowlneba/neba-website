using Neba.Api.Features.Tournaments.EditTournamentArtifact;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.EditTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class EditTournamentArtifactRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a good request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = EditTournamentArtifactRequestFactory.Create();

        // Act
        var result = new EditTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse IDs that are not ULIDs")]
    public void Validate_ShouldFail_WhenIdsAreInvalid()
    {
        // Arrange
        var request = EditTournamentArtifactRequestFactory.Create(tournamentId: "abc", artifactId: "abc");

        // Act
        var result = new EditTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.Errors.Count.ShouldBe(2);
    }

#nullable disable
    [Fact(DisplayName = "Validate should require the artifact")]
    public void Validate_ShouldFail_WhenArtifactIsMissing()
    {
        // Arrange
        var request = EditTournamentArtifactRequestFactory.Create() with { Artifact = null };

        // Act
        var result = new EditTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("EditTournamentArtifactRequest.ArtifactRequired");
    }
#nullable enable

    [Fact(DisplayName = "Validate should check the artifact's own fields")]
    public void Validate_ShouldFail_WhenNameIsEmpty()
    {
        // Arrange
        var request = EditTournamentArtifactRequestFactory.Create() with
        {
            Artifact = TournamentArtifactInputFactory.Create(name: "")
        };

        // Act
        var result = new EditTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem();
    }
}