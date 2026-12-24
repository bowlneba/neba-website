using Neba.Api.Features.Tournaments.GetTournament;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.GetTournament;

[UnitTest]
[Component("Tournaments")]
public sealed class GetTournamentRequestValidatorTests
{
    private readonly GetTournamentRequestValidator _validator = new();

    [Theory(DisplayName = "Validate should fail with TournamentIdInvalidFormat when 26 characters are not a ULID")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!!!!!!!", TestDisplayName = "Punctuation")]
    [InlineData("01J7ZK8X6ZQJ8V3F8N9T9C9R2U", TestDisplayName = "Letter outside the alphabet")]
    [InlineData("81J7ZK8X6ZQJ8V3F8N9T9C9R2E", TestDisplayName = "Timestamp overflow")]
    public void Validate_ShouldFailWithInvalidFormat_WhenIdIsNotAUlid(string id)
    {
        // Arrange
        var request = new GetTournamentRequest { TournamentId = id };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "GetTournamentRequest.TournamentIdInvalidFormat");
    }
}
