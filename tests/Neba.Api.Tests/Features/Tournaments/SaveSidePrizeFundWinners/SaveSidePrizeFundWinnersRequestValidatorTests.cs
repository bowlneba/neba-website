using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Features.Tournaments.SaveSidePrizeFundWinners;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.SaveSidePrizeFundWinners;

[UnitTest]
[Component("Tournaments")]
public sealed class SaveSidePrizeFundWinnersRequestValidatorTests
{
    public static TheoryData<string, SidePrizeFundWinnerInput, bool> Winners() => new()
    {
        { "Valid", SidePrizeFundWinnerInputFactory.Create(), true },
        { "Bad bowler", SidePrizeFundWinnerInputFactory.Create("abc"), false },
        { "Zero", SidePrizeFundWinnerInputFactory.Create(amount: 0m), false },
        { "Rounds to zero", SidePrizeFundWinnerInputFactory.Create(amount: 0.001m), false },
        { "Too much", SidePrizeFundWinnerInputFactory.Create(amount: 100_000m), false }
    };

    [Theory(DisplayName = "Validate should check each winner's shape")]
    [MemberData(nameof(Winners), DisableDiscoveryEnumeration = true)]
    public void Validate_ShouldCheckWinner(string label, SidePrizeFundWinnerInput winner, bool isValid)
    {
        // Arrange
        var request = SaveSidePrizeFundWinnersRequestFactory.Create(winners: [winner]);

        // Act
        var result = new SaveSidePrizeFundWinnersRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(isValid, label);
    }

    [Theory(DisplayName = "Validate should require ULID IDs and a winner list")]
    [InlineData("abc", SidePrizeFundIds.ValidFundId, true, TestDisplayName = "Tournament")]
    [InlineData(SidePrizeFundIds.ValidTournamentId, "abc", true, TestDisplayName = "Fund")]
    [InlineData(SidePrizeFundIds.ValidTournamentId, SidePrizeFundIds.ValidFundId, false, TestDisplayName = "No list")]
    public void Validate_ShouldCheckRequest(string tournamentId, string fundId, bool hasList)
    {
        // Arrange
        var request = SaveSidePrizeFundWinnersRequestFactory.Create(tournamentId, fundId);
        if (!hasList)
        {
#nullable disable
            request = request with { Winners = null };
#nullable enable
        }

        // Act
        var result = new SaveSidePrizeFundWinnersRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem();
    }
}
