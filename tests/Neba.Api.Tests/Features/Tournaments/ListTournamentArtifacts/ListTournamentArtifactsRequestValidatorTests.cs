using Neba.Api.Features.Tournaments.ListTournamentArtifacts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListTournamentArtifacts;

[UnitTest]
[Component("Tournaments")]
public sealed class ListTournamentArtifactsRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept valid IDs")]
    public void Validate_ShouldSucceed_WhenIdsAreValid()
    {
        // Arrange
        var request = ListTournamentArtifactsRequestFactory.Create();

        // Act
        var result = new ListTournamentArtifactsRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should refuse a TournamentId that is not a ULID")]
    [InlineData("", TestDisplayName = "empty")]
    [InlineData("abc", TestDisplayName = "too short")]
    public void Validate_ShouldFail_WhenTournamentIdIsInvalid(string value)
    {
        // Arrange
        var request = ListTournamentArtifactsRequestFactory.Create(tournamentId: value);

        // Act
        var result = new ListTournamentArtifactsRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeFalse();
    }
}
