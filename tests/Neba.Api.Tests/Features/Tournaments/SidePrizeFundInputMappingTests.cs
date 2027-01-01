using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Tournaments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[UnitTest]
[Component("Tournaments")]
public sealed class SidePrizeFundInputMappingTests
{
    [Fact(DisplayName = "ToDefinition should carry the gender, sponsor money and places")]
    public void ToDefinition_ShouldMapEveryPart()
    {
        // Arrange
        var sponsorId = SponsorId.New();
        var input = SidePrizeFundInputFactory.Create(
            gender: "F",
            contributions: [SidePrizeFundContributionInputFactory.Create(sponsorId.ToString(), 250m)],
            places: [SidePrizeFundPlaceInputFactory.Create(1, 350m)]);

        // Act
        var result = input.ToDefinition();

        // Assert
        result.Gender.ShouldBe(Gender.Female);
        var line = result.Contributions.ShouldHaveSingleItem();
        line.SponsorId.ShouldBe(sponsorId);
        line.Amount.ShouldBe(250m);
        var place = result.Places.ShouldHaveSingleItem();
        (place.Place, place.Amount).ShouldBe((1, 350m));
    }
}