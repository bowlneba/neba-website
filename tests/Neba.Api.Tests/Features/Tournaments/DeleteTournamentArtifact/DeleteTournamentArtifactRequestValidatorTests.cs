using Neba.Api.Features.Tournaments.DeleteTournamentArtifact;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.DeleteTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class DeleteTournamentArtifactRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a good request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = DeleteTournamentArtifactRequestFactory.Create();

        // Act
        var result = new DeleteTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse IDs that are not ULIDs")]
    public void Validate_ShouldFail_WhenIdsAreInvalid()
    {
        // Arrange
        var request = DeleteTournamentArtifactRequestFactory.Create(tournamentId: "abc", artifactId: "abc");

        // Act
        var result = new DeleteTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.Errors.Count.ShouldBe(2);
    }
}
