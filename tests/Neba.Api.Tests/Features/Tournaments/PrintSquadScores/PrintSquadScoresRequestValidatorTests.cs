using Neba.Api.Features.Tournaments.PrintSquadScores;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.PrintSquadScores;

[UnitTest]
[Component("Tournaments")]
public sealed class PrintSquadScoresRequestValidatorTests
{
    private const string ValidId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E";

    private readonly PrintSquadScoresRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed when both IDs are ULIDs")]
    public void Validate_ShouldSucceed_WhenIdsAreValid()
    {
        // Arrange
        var request = new PrintSquadScoresRequest { TournamentId = ValidId, SquadId = ValidId };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should fail each ID with its own error code")]
    [InlineData("", "Required", TestDisplayName = "Empty")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAA", "InvalidLength", TestDisplayName = "25 characters")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAA", "InvalidLength", TestDisplayName = "27 characters")]
    [InlineData("01J7ZK8X6ZQJ8V3F8N9T9C9R2U", "InvalidFormat", TestDisplayName = "Not a ULID")]
    public void Validate_ShouldFail_WhenAnIdIsBad(string id, string code)
    {
        // Arrange
        var request = new PrintSquadScoresRequest { TournamentId = id, SquadId = id };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == $"PrintSquadScoresRequest.TournamentId{code}");
        result.Errors.ShouldContain(error => error.ErrorCode == $"PrintSquadScoresRequest.SquadId{code}");
    }
}
