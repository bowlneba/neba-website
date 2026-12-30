using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentArtifactReportTests
{
    [Fact(DisplayName = "A saved report should be a public result under the report's name, added by BowlNEBA")]
    public void CreateFromReport_ShouldSetDefaults()
    {
        // Arrange

        // Act
        var artifact = TournamentArtifactFactory.CreateFromReport(report: FinalsReport.Bracket);

        // Assert
        artifact.Name.ShouldBe("Match Play Bracket");
        artifact.Report.ShouldBe(FinalsReport.Bracket);
        artifact.Category.ShouldBe(ArtifactCategory.Results);
        artifact.Audience.ShouldBe(ArtifactAudience.Public);
        artifact.AddedBy.ShouldBe("BowlNEBA");
        artifact.OutdatedAtUtc.ShouldBeNull();
    }

    [Fact(DisplayName = "A recap sheet should never become a saved copy")]
    public void CreateFromReport_ShouldThrow_WhenReportIsNeverSaved()
    {
        // Arrange
        var report = FinalsReport.FinalsRecapSheet;

        // Act
        var create = () => TournamentArtifactFactory.CreateFromReport(report: report);

        // Assert
        Should.Throw<ArgumentException>(create);
    }

    [Theory(DisplayName = "A copy may be saved only once a tournament has finished")]
    [InlineData("Scheduled", false)]
    [InlineData("Completed", true)]
    [InlineData("Truncated", true)]
    [InlineData("Cancelled", false)]
    public void MaySaveFor_ShouldAllowFinishedTournaments(string status, bool expected)
    {
        // Arrange
        var tournamentStatus = TournamentStatus.FromName(status);

        // Act
        var may = FinalsReport.MaySaveFor(tournamentStatus);

        // Assert
        may.ShouldBe(expected);
    }

    [Fact(DisplayName = "A remade copy should keep its ID and what staff set, and no longer be out of date")]
    public void ReplaceFile_ShouldKeepStaffEdits()
    {
        // Arrange
        var artifact = TournamentArtifactFactory.CreateFromReport();
        var id = artifact.Id;
        artifact.Update(
            TournamentArtifactDetailsFactory.Create("Who made it", ArtifactCategory.Results, ArtifactAudience.StaffOnly),
            []).IsError.ShouldBeFalse();
        artifact.MarkOutdated(TournamentArtifactFactory.ValidAddedAtUtc.AddHours(1));
        var file = TournamentArtifactFactory.CreateFile(path: "tournaments/artifacts/reports/new.pdf");
        var later = TournamentArtifactFactory.ValidAddedAtUtc.AddHours(2);

        // Act
        artifact.ReplaceFile(file, later);

        // Assert
        artifact.Id.ShouldBe(id);
        artifact.Name.ShouldBe("Who made it");
        artifact.Audience.ShouldBe(ArtifactAudience.StaffOnly);
        artifact.File.Path.ShouldBe("tournaments/artifacts/reports/new.pdf");
        artifact.AddedAtUtc.ShouldBe(later);
        artifact.OutdatedAtUtc.ShouldBeNull();
    }

    [Fact(DisplayName = "Marking a copy out of date should record when")]
    public void MarkOutdated_ShouldRecordTime()
    {
        // Arrange
        var artifact = TournamentArtifactFactory.CreateFromReport();
        var at = TournamentArtifactFactory.ValidAddedAtUtc.AddDays(1);

        // Act
        artifact.MarkOutdated(at);

        // Assert
        artifact.OutdatedAtUtc.ShouldBe(at);
    }
}