using Neba.Api.Features.Tournaments.ListSidePrizeFunds;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListSidePrizeFunds;

[UnitTest]
[Component("Tournaments")]
public sealed class ListSidePrizeFundsRequestValidatorTests
{
    [Theory(DisplayName = "Validate should require ULIDs")]
    [InlineData(SidePrizeFundIds.ValidTournamentId, true, TestDisplayName = "ULID")]
    [InlineData("abc", false, TestDisplayName = "Not a ULID")]
    public void Validate_ShouldCheckIds(string tournamentId, bool isValid)
    {
        // Arrange
        var request = ListSidePrizeFundsRequestFactory.Create(tournamentId);

        // Act
        var result = new ListSidePrizeFundsRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(isValid);
    }
}
