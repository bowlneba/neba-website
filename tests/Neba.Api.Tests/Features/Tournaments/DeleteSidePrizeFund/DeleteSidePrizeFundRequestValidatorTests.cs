using Neba.Api.Features.Tournaments.DeleteSidePrizeFund;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.DeleteSidePrizeFund;

[UnitTest]
[Component("Tournaments")]
public sealed class DeleteSidePrizeFundRequestValidatorTests
{
    [Theory(DisplayName = "Validate should require ULIDs")]
    [InlineData(SidePrizeFundIds.ValidTournamentId, SidePrizeFundIds.ValidFundId, true, TestDisplayName = "ULIDs")]
    [InlineData("abc", SidePrizeFundIds.ValidFundId, false, TestDisplayName = "Tournament not a ULID")]
    [InlineData(SidePrizeFundIds.ValidTournamentId, "abc", false, TestDisplayName = "Fund not a ULID")]
    public void Validate_ShouldCheckIds(string tournamentId, string fundId, bool isValid)
    {
        // Arrange
        var request = DeleteSidePrizeFundRequestFactory.Create(tournamentId, fundId);

        // Act
        var result = new DeleteSidePrizeFundRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(isValid);
    }
}
