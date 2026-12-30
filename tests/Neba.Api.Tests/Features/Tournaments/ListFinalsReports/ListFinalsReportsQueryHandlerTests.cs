using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListFinalsReports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.ListFinalsReports;

[UnitTest]
[Component("Tournaments")]
public sealed class ListFinalsReportsQueryHandlerTests
{
    private static FinalsReportDto Describe(
        TournamentStatus status,
        FinalsReport report,
        bool projected = false,
        bool comeOver = false,
        SavedFinalsReportDto? saved = null)
        => ListFinalsReportsQueryHandler.ToDto(
            FinalsReportSubjectFactory.Create(
                status: status,
                matchPlay: comeOver ? FinalsMatchPlayFactory.Create() : null,
                cut: FinalsReportSubjectFactory.Reading(projected: projected)),
            report,
            saved);

    public static TheoryData<string, string, bool, bool, bool, string?> SaveStates => new()
    {
        { "Scheduled", "cut-sheet", false, false, false, "Saved when the tournament is completed." },
        { "Scheduled", "bracket", true, false, false, "Saved when the tournament is completed." },
        { "Completed", "cut-sheet", false, false, true, null },
        { "Completed", "cut-sheet", true, false, false, "Saved once every squad is scored." },
        { "Completed", "bracket", true, false, false, "Saved once every squad is scored." },
        { "Completed", "bracket", false, false, false, "Saved once match play comes over." },
        { "Completed", "bracket", false, true, true, null },
        { "Completed", "finals-recap-sheet", false, true, false, null },
        { "Truncated", "cut-sheet", false, false, true, null },
        { "Truncated", "bracket", false, false, false, null },
        { "Cancelled", "cut-sheet", false, false, false, null },
    };

    [Theory(DisplayName = "Should say whether a copy can be saved, or when it will be")]
    [MemberData(nameof(SaveStates))]
    public void ToDto_ShouldSayWhenSaved(
        string status, string report, bool projected, bool comeOver, bool canSave, string? note)
    {
        // Act
        var dto = Describe(TournamentStatus.FromName(status), FinalsReport.FromSegment(report)!, projected, comeOver);

        // Assert
        dto.CanSave.ShouldBe(canSave);
        dto.SaveNote.ShouldBe(note);
    }

    [Fact(DisplayName = "A report with a copy should carry it and no note")]
    public void ToDto_ShouldCarrySavedCopy()
    {
        // Arrange
        var saved = new SavedFinalsReportDto("01JZ8K3M4N5P6Q7R8S9T0V1W2X", DateTimeOffset.UnixEpoch, null);

        // Act
        var dto = Describe(TournamentStatus.Scheduled, FinalsReport.CutSheet, saved: saved);

        // Assert
        dto.SavedCopy.ShouldBe(saved);
        dto.SaveNote.ShouldBeNull();
    }

    [Fact(DisplayName = "A tournament with no cut rule should promise no copy")]
    public void ToDto_ShouldPromiseNothing_WhenNoRule()
    {
        // Arrange
        var subject = FinalsReportSubjectFactory.Create(
            tournamentType: TournamentType.Doubles,
            cut: (ErrorOr<Api.Features.Tournaments.FinalsCutReading>)TournamentErrors.NoFinalsCutRule);

        // Act
        var dto = ListFinalsReportsQueryHandler.ToDto(subject, FinalsReport.Bracket, null);

        // Assert
        dto.CannotPrintReason.ShouldBe("There is no cut rule for this type of tournament.");
        dto.SaveNote.ShouldBeNull();
    }

    [Fact(DisplayName = "Recap rounds should count their sheets and those still waiting")]
    public void ToDto_ShouldCountSheets()
    {
        // Arrange
        var subject = FinalsReportSubjectFactory.Create(finalists: 35);

        // Act
        var dto = ListFinalsReportsQueryHandler.ToDto(subject, FinalsReport.FinalsRecapSheet, null);

        // Assert
        dto.Rounds.Take(2).ShouldBe([new(35, "Round of 35", 3, 0), new(32, "Round of 32", 16, 3)]);
    }

    [Theory(DisplayName = "An eliminator's bracket row should say it is a list")]
    [InlineData(1, "Seeds, scores and winners on one page.")]
    [InlineData(2, "Each round in score order on one list.")]
    public void ToDto_ShouldDescribeFormat(int format, string expected)
    {
        // Arrange
        var subject = FinalsReportSubjectFactory.Create(finalsFormat: FinalsFormat.FromValue(format));

        // Act
        var dto = ListFinalsReportsQueryHandler.ToDto(subject, FinalsReport.Bracket, null);

        // Assert
        dto.Description.ShouldBe(expected);
    }
}
