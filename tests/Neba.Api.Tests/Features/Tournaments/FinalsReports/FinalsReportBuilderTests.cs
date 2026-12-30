using ErrorOr;

using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.FinalsReports;

[UnitTest]
[Component("Tournaments")]
public sealed class FinalsReportBuilderTests
{
    private static readonly DateTimeOffset Now = new(2027, 7, 11, 14, 5, 0, TimeSpan.FromHours(-4));

    private static FinalsMatchPlay ComeOver => FinalsMatchPlayFactory.Create();

    private static ErrorOr<FinalsCutReading> NoCut(Error reason) => reason;

    public static TheoryData<string, string, string?, string?> Versions => new()
    {
        { "cut-sheet", "projected", "Projected", null },
        { "cut-sheet", "scored", "Final", null },
        { "bracket", "projected", null, "Every squad must be scored first." },
        { "finals-recap-sheet", "projected", null, "Every squad must be scored first." },
        { "bracket", "scored", "BeforeRollCall", null },
        { "finals-recap-sheet", "scored", "BeforeRollCall", null },
        { "bracket", "come over", "Final", null },
        { "finals-recap-sheet", "come over", "Final", null },
    };

    [Theory(DisplayName = "Each report should have the version the state of the tournament calls for")]
    [MemberData(nameof(Versions))]
    public void Describe_ShouldPickVersion(string report, string state, string? version, string? reason)
    {
        // Arrange
        var subject = state switch
        {
            "projected" => FinalsReportSubjectFactory.Create(
                cut: FinalsReportSubjectFactory.Reading(projected: true)),
            "come over" => FinalsReportSubjectFactory.Create(matchPlay: ComeOver),
            _ => FinalsReportSubjectFactory.Create(),
        };

        // Act
        var described = FinalsReportBuilder.Describe(subject, FinalsReport.FromSegment(report)!);

        // Assert
        described.Version?.ToString().ShouldBe(version);
        (described.Version is null).ShouldBe(version is null);
        described.CannotPrint?.Description.ShouldBe(reason);
    }

    [Fact(DisplayName = "Match play that has come over should print with no cut to work from")]
    public void Describe_ShouldPrintFromMatchPlay_WhenNoCut()
    {
        // Arrange
        var subject = FinalsReportSubjectFactory.Create(
            matchPlay: ComeOver, cut: NoCut(TournamentErrors.NoSquadCutRatio));

        // Act
        var bracket = FinalsReportBuilder.Describe(subject, FinalsReport.Bracket);
        var cutSheet = FinalsReportBuilder.Describe(subject, FinalsReport.CutSheet);

        // Assert
        bracket.CannotPrint.ShouldBeNull();
        cutSheet.CannotPrint.ShouldBe(TournamentErrors.NoSquadCutRatio);
    }

    [Fact(DisplayName = "The 2027 Tournament of Champions should print only its match play")]
    public void Describe_ShouldAllowChampionsMatchPlay()
    {
        // Arrange
        var cut = NoCut(TournamentErrors.ChampionsFinalsRuleNotSet);
        var before = FinalsReportSubjectFactory.Create(
            tournamentType: TournamentType.TournamentOfChampions, cut: cut);

        // Act
        var waiting = FinalsReportBuilder.Describe(before, FinalsReport.Bracket);
        var after = FinalsReportBuilder.Describe(before with { MatchPlay = ComeOver }, FinalsReport.Bracket);

        // Assert
        waiting.CannotPrint.ShouldBe(TournamentErrors.ChampionsFinalsRuleNotSet);
        after.Version.ShouldBe(FinalsReportVersion.Final);
    }

    [Fact(DisplayName = "A cancelled tournament or one with no cut rule should print nothing, match play or not")]
    public void Describe_ShouldRefuse_WhenCancelledOrNoRule()
    {
        // Arrange
        var cancelled = FinalsReportSubjectFactory.Create(status: TournamentStatus.Cancelled, matchPlay: ComeOver);
        var early = FinalsReportSubjectFactory.Create(startDate: new DateOnly(2025, 7, 1), matchPlay: ComeOver);
        var doubles = FinalsReportSubjectFactory.Create(tournamentType: TournamentType.Doubles, matchPlay: ComeOver);

        // Act
        var reasons = new[] { cancelled, early, doubles }
            .Select(subject => FinalsReportBuilder.Describe(subject, FinalsReport.Bracket).CannotPrint)
            .ToList();

        // Assert
        reasons.ShouldBe(
        [
            TournamentErrors.CancelledHasNoReports,
            TournamentErrors.FinalsReportsStartIn2026,
            TournamentErrors.NoFinalsCutRule,
        ]);
    }

    [Theory(DisplayName = "The cut sheet should warn of bowlers in no side cut for want of a record")]
    [InlineData(1, "1 bowler has no birth date or gender on file, so they are in no side cut.")]
    [InlineData(2, "2 bowlers have no birth date or gender on file, so they are in no side cut.")]
    public void Describe_ShouldWarn_WhenRecordsMissing(int unknown, string expected)
    {
        // Arrange
        var subject = FinalsReportSubjectFactory.Create(cut: FinalsReportSubjectFactory.Reading(unknown: unknown));

        // Act
        var cutSheet = FinalsReportBuilder.Describe(subject, FinalsReport.CutSheet);
        var bracket = FinalsReportBuilder.Describe(subject, FinalsReport.Bracket);

        // Assert
        cutSheet.Warnings.ShouldBe([expected]);
        bracket.Warnings.ShouldBeEmpty();
    }

    [Theory(DisplayName = "A file should be named for the report and the tournament's date")]
    [InlineData("cut-sheet", null, false, "cut-sheet-2027-07-10.pdf")]
    [InlineData("cut-sheet", null, true, "cut-sheet-projected-2027-07-11-1405.pdf")]
    [InlineData("bracket", null, false, "bracket-2027-07-10.pdf")]
    [InlineData("finals-recap-sheet", null, false, "finals-recap-sheet-round-of-12-2027-07-10.pdf")]
    [InlineData("finals-recap-sheet", 8, false, "finals-recap-sheet-round-of-8-2027-07-10.pdf")]
    public void Render_ShouldNameFile(string report, int? round, bool projected, string expected)
    {
        // Arrange
        var subject = FinalsReportSubjectFactory.Create(
            cut: FinalsReportSubjectFactory.Reading(projected: projected));

        // Act
        var file = FinalsReportBuilder.Render(
            subject, FinalsReport.FromSegment(report)!, FinalsReportSubjectFactory.Heading(), Now, round);

        // Assert
        file.Value.FileName.ShouldBe(expected);
        file.Value.Pdf.ShouldNotBeEmpty();
    }

    [Fact(DisplayName = "An eliminator should print its list and name its rounds by number")]
    public void Render_ShouldPrintEliminator()
    {
        // Arrange
        var subject = FinalsReportSubjectFactory.Create(finalsFormat: FinalsFormat.Eliminator);

        // Act
        var list = FinalsReportBuilder.Render(
            subject, FinalsReport.Bracket, FinalsReportSubjectFactory.Heading(), Now);
        var sheets = FinalsReportBuilder.Render(
            subject, FinalsReport.FinalsRecapSheet, FinalsReportSubjectFactory.Heading(), Now);

        // Assert
        list.Value.FileName.ShouldBe("bracket-2027-07-10.pdf");
        sheets.Value.FileName.ShouldBe("finals-recap-sheet-round-1-2027-07-10.pdf");
    }

    [Fact(DisplayName = "A round that is not in the finals, or has no sheet ready, should be refused")]
    public void Render_ShouldRefuseRound()
    {
        // Arrange
        var subject = FinalsReportSubjectFactory.Create(finalists: 35);
        var heading = FinalsReportSubjectFactory.Heading();

        // Act
        var missing = FinalsReportBuilder.Render(subject, FinalsReport.FinalsRecapSheet, heading, Now, 12);
        var waiting = FinalsReportBuilder.Render(
            subject, FinalsReport.FinalsRecapSheet, heading, Now, 16, includeUndetermined: false);

        // Assert
        missing.FirstError.ShouldBe(TournamentErrors.FinalsRoundNotFound);
        waiting.FirstError.ShouldBe(TournamentErrors.NoRecapSheetDetermined);
    }
}
