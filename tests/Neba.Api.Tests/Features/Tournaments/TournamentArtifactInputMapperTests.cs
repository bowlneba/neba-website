using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentArtifactInputMapperTests
{
    [Fact(DisplayName = "ToDetails should keep the name, category, audience and squad")]
    public void ToDetails_ShouldMapEveryField_WhenSquadIsGiven()
    {
        // Arrange
        var squadId = SquadId.New();
        var input = TournamentArtifactInputFactory.Create(name: "Report", category: ArtifactCategoryValues.Usbc,
            audience: ArtifactAudienceValues.StaffOnly, squadId: squadId.ToString());

        // Act
        var details = input.ToDetails();

        // Assert
        details.ShouldBe(TournamentArtifactDetailsFactory.Create(
            "Report", ArtifactCategory.Usbc, ArtifactAudience.StaffOnly, squadId));
    }

    [Fact(DisplayName = "ToDetails should leave the squad empty when none is given")]
    public void ToDetails_ShouldHaveNoSquad_WhenNoneIsGiven()
    {
        // Arrange
        var input = TournamentArtifactInputFactory.Create();

        // Act
        var details = input.ToDetails();

        // Assert
        details.SquadId.ShouldBeNull();
    }
}