using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Features.Tournaments.EditSidePrizeFund;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.EditSidePrizeFund;

[UnitTest]
[Component("Tournaments")]
public sealed class EditSidePrizeFundRequestValidatorTests
{
#nullable disable
    public static TheoryData<string, SidePrizeFundInput, bool> Funds()
    {
        var valid = SidePrizeFundInputFactory.Create();

        return new()
        {
            { "Valid", valid, true },
            { "No name", valid with { Name = "" }, false },
            { "Long name", valid with { Name = new string('a', 101) }, false },
            { "Unknown gender", valid with { Gender = "X" }, false },
            { "Female", valid with { Gender = "F" }, true },
            { "Negative NEBA money", valid with { NebaMoney = -1m }, false },
            { "No NEBA money", valid with { NebaMoney = 0m }, true },
            { "Bad sponsor", valid with { Contributions = [SidePrizeFundContributionInputFactory.Create("abc")] }, false },
            { "Tiny sponsor amount", valid with { Contributions = [SidePrizeFundContributionInputFactory.Create(amount: 0.001m)] }, false },
            { "No places list", valid with { Places = null }, false },
            { "Zero place amount", valid with { Places = [SidePrizeFundPlaceInputFactory.Create(amount: 0m)] }, false },
            { "Huge place amount", valid with { Places = [SidePrizeFundPlaceInputFactory.Create(amount: 100_000m)] }, false }
        };
    }
#nullable enable

    [Theory(DisplayName = "Validate should check the fund's shape")]
    [MemberData(nameof(Funds), DisableDiscoveryEnumeration = true)]
    public void Validate_ShouldCheckFund(string label, SidePrizeFundInput fund, bool isValid)
    {
        // Arrange
        var request = EditSidePrizeFundRequestFactory.Create(fund: fund);

        // Act
        var result = new EditSidePrizeFundRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBe(isValid, label);
    }

    [Fact(DisplayName = "Validate should require ULID IDs")]
    public void Validate_ShouldCheckIds()
    {
        // Arrange
        var request = EditSidePrizeFundRequestFactory.Create(tournamentId: "abc", fundId: "abc");

        // Act
        var result = new EditSidePrizeFundRequestValidator().Validate(request);

        // Assert
        result.Errors.Count.ShouldBe(2);
    }
}
