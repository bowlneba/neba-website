using Neba.Api.Features.Tournaments.MakePrizeList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.MakePrizeList;

[UnitTest]
[Component("Tournaments")]
public sealed class MakePrizeListRequestValidatorTests
{
    [Theory(DisplayName = "Validate should require a ULID tournament ID")]
    [InlineData(SavePrizeListRequestFactory.ValidTournamentId, true, TestDisplayName = "ULID")]
    [InlineData("abc", false, TestDisplayName = "Not a ULID")]
    public void Validate_ShouldCheckTournamentId(string tournamentId, bool isValid)
    {
        // Arrange
        var request = MakePrizeListRequestFactory.Create(tournamentId);

        // Act
        var result = new MakePrizeListRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(isValid);
    }
}
