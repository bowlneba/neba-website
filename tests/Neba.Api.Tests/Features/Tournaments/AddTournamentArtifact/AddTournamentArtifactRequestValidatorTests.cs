using Neba.Api.Features.Tournaments.AddTournamentArtifact;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.AddTournamentArtifact;

[UnitTest]
[Component("Tournaments")]
public sealed class AddTournamentArtifactRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a good request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = AddTournamentArtifactRequestFactory.Create();

        // Act
        var result = new AddTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse a bad tournament ID and a bad artifact")]
    public void Validate_ShouldFail_WhenIdOrArtifactIsInvalid()
    {
        // Arrange
        var request = AddTournamentArtifactRequestFactory.Create(
            tournamentId: "abc", artifact: TournamentArtifactInputFactory.Create(name: ""));

        // Act
        var result = new AddTournamentArtifactRequestValidator().Validate(request);

        // Assert
        result.Errors.Count.ShouldBe(2);
    }
}
