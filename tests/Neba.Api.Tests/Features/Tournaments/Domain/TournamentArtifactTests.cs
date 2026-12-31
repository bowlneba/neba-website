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

    [Theory(DisplayName = "A prize list copy should take its name, category and audience from the copy")]
    [InlineData("Public", "Prize List", "Results", "Public")]
    [InlineData("Usbc", "Prize List (USBC)", "USBC", "StaffOnly")]
    public void CreateFromPrizeList_ShouldTakeCopySettings(string copy, string name, string category, string audience)
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var artifact = TournamentArtifact.CreateFromPrizeList(
            id, PrizeListCopy.FromName(copy), TournamentArtifactFactory.CreateFile(), "abc",
            TournamentArtifactFactory.ValidAddedAtUtc);

        // Assert
        artifact.Name.ShouldBe(name);
        artifact.Category.Name.ShouldBe(category);
        artifact.Audience.Name.ShouldBe(audience);
        artifact.SourceFingerprint.ShouldBe("abc");
        artifact.PrizeListCopy.ShouldBe(PrizeListCopy.FromName(copy));
        artifact.Report.ShouldBeNull();
    }

    [Fact(DisplayName = "Replacing a prize list file should keep the new fingerprint")]
    public void ReplacePrizeListFile_ShouldKeepFingerprint()
    {
        // Arrange
        var artifact = TournamentArtifact.CreateFromPrizeList(
            TournamentId.New(), PrizeListCopy.Public, TournamentArtifactFactory.CreateFile(), "old",
            TournamentArtifactFactory.ValidAddedAtUtc);
        var file = TournamentArtifactFactory.CreateFile(path: "tournaments/artifacts/new.pdf");

        // Act
        artifact.ReplacePrizeListFile(file, "new", TournamentArtifactFactory.ValidAddedAtUtc.AddHours(1));

        // Assert
        artifact.File.Path.ShouldBe("tournaments/artifacts/new.pdf");
        artifact.SourceFingerprint.ShouldBe("new");
        artifact.AddedAtUtc.ShouldBe(TournamentArtifactFactory.ValidAddedAtUtc.AddHours(1));
    }

    [Fact(DisplayName = "The USBC copy should not become public")]
    public void Update_ShouldRefusePublicUsbcCopy()
    {
        // Arrange
        var artifact = TournamentArtifact.CreateFromPrizeList(
            TournamentId.New(), PrizeListCopy.Usbc, TournamentArtifactFactory.CreateFile(), "abc",
            TournamentArtifactFactory.ValidAddedAtUtc);

        // Act
        var result = artifact.Update(
            TournamentArtifactDetailsFactory.Create(audience: ArtifactAudience.Public), []);

        // Assert
        result.FirstError.ShouldBe(TournamentArtifactErrors.UsbcCopyStaysStaffOnly);
        artifact.Audience.ShouldBe(ArtifactAudience.StaffOnly);
    }
}
