using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentArtifactTests
{
    private static TournamentArtifactDetails Details(string name = "Cut sheet", SquadId? squadId = null) => new()
    {
        Name = name,
        Category = ArtifactCategory.Results,
        Audience = ArtifactAudience.Public,
        SquadId = squadId
    };

    [Theory(DisplayName = "Update should refuse a name with nothing in it")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Spaces only")]
    public void Update_ShouldReturnError_WhenNameIsBlank(string name)
    {
        // Arrange
        var artifact = TournamentArtifactFactory.Create();

        // Act
        var result = artifact.Update(Details(name), []);

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.NameRequired);
        artifact.Name.ShouldBe(TournamentArtifactFactory.ValidName);
    }

    [Fact(DisplayName = "Update should refuse a name of 201 characters")]
    public void Update_ShouldReturnError_WhenNameIsTooLong()
    {
        // Arrange
        var artifact = TournamentArtifactFactory.Create();

        // Act
        var result = artifact.Update(Details(new string('a', 201)), []);

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.NameTooLong);
    }

    [Fact(DisplayName = "Create should trim the name")]
    public void Create_ShouldTrimName()
    {
        // Arrange
        const string name = "  Final standings  ";

        // Act
        var artifact = TournamentArtifactFactory.Create(name: name);

        // Assert
        artifact.Name.ShouldBe("Final standings");
    }

    [Fact(DisplayName = "Update should refuse a squad of another tournament")]
    public void Update_ShouldReturnError_WhenSquadIsNotInTournament()
    {
        // Arrange
        var artifact = TournamentArtifactFactory.Create();

        // Act
        var result = artifact.Update(Details(squadId: SquadId.New()), [SquadId.New()]);

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.SquadNotInTournament);
        artifact.SquadId.ShouldBeNull();
    }

    [Fact(DisplayName = "Update should change the name, category, audience and squad")]
    public void Update_ShouldChangeAllFourFields()
    {
        // Arrange
        var artifact = TournamentArtifactFactory.Create();
        var squadId = SquadId.New();
        var details = new TournamentArtifactDetails
        {
            Name = "USBC report",
            Category = ArtifactCategory.Usbc,
            Audience = ArtifactAudience.StaffOnly,
            SquadId = squadId
        };

        // Act
        var result = artifact.Update(details, [squadId]);

        // Assert
        result.IsError.ShouldBeFalse();
        artifact.Name.ShouldBe("USBC report");
        artifact.Category.ShouldBe(ArtifactCategory.Usbc);
        artifact.Audience.ShouldBe(ArtifactAudience.StaffOnly);
        artifact.SquadId.ShouldBe(squadId);
    }
}
