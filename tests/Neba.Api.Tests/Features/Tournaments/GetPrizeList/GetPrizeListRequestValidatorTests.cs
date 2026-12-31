using Neba.Api.Features.Tournaments.GetPrizeList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.GetPrizeList;

[UnitTest]
[Component("Tournaments")]
public sealed class GetPrizeListRequestValidatorTests
{
    [Theory(DisplayName = "Validate should require a ULID tournament ID")]
    [InlineData(SavePrizeListRequestFactory.ValidTournamentId, true, TestDisplayName = "ULID")]
    [InlineData("abc", false, TestDisplayName = "Not a ULID")]
    [InlineData("", false, TestDisplayName = "Empty")]
    public void Validate_ShouldCheckTournamentId(string tournamentId, bool isValid)
    {
        // Arrange
        var request = GetPrizeListRequestFactory.Create(tournamentId);

        // Act
        var result = new GetPrizeListRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(isValid);
    }
}
