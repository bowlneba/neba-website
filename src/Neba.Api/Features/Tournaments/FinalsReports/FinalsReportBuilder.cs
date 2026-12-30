using System.Globalization;

using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.Api.Reports;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>How settled a printed report is.</summary>
internal enum FinalsReportVersion
{
    Projected,
    Final,
    BeforeRollCall,
}

/// <summary>Everything read about one tournament to decide what prints.</summary>
/// <param name="Tournament">Its cut settings.</param>
/// <param name="MatchPlay">What has come over.</param>
/// <param name="Cut">The calculated cut, or why there is none.</param>
internal sealed record FinalsReportSubject(
    QualifyingTournament Tournament, FinalsMatchPlay MatchPlay, ErrorOr<FinalsCutReading> Cut);

/// <summary>Whether one report can print, and what it would be.</summary>
/// <param name="Report">Which report.</param>
/// <param name="Version">Null when it cannot print.</param>
/// <param name="CannotPrint">Why not; null when it can.</param>
/// <param name="Warnings">What staff should check.</param>
/// <param name="Rounds">The rounds recap sheets can be printed for; empty for the other reports.</param>
internal sealed record FinalsReportState(
    FinalsReport Report,
    FinalsReportVersion? Version,
    Error? CannotPrint,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<RecapRound> Rounds);

internal sealed record FinalsReportFile(byte[] Pdf, string FileName);

/// <summary>
/// Decides and builds a tournament's finals reports. The Reports page, the print address and the saved copies all go
/// through it, so they agree on the version and the reason.
/// </summary>
internal sealed class FinalsReportBuilder(
    QualifyingFieldReader fieldReader,
    FinalsMatchPlayReader matchPlayReader,
    FinalsCutReader cutReader,
    ReportHeadingReader headingReader,
    TimeProvider timeProvider)
{
    public async Task<ErrorOr<FinalsReportSubject>> ReadAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var tournament = await fieldReader.ReadTournamentAsync(id, cancellationToken);

        if (tournament.IsError)
        {
            return tournament.Errors;
        }

        var matchPlay = await matchPlayReader.ReadAsync(id, cancellationToken);
        var cut = await cutReader.ReadAsync(tournament.Value, cancellationToken);

        return new FinalsReportSubject(tournament.Value, matchPlay, cut);
    }

    public async Task<ErrorOr<FinalsReportFile>> PrintAsync(
        FinalsReportSubject subject,
        FinalsReport report,
        int? round,
        bool includeUndetermined,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(subject);

        if (Describe(subject, report).CannotPrint is { } reason)
        {
            return reason;
        }

        var heading = await headingReader.ReadAsync(subject.Tournament.Id, cancellationToken);
        var now = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), EasternTimeZone.Instance);

        return Render(subject, report, heading, now, round, includeUndetermined);
    }

    public static FinalsReportState Describe(FinalsReportSubject subject, FinalsReport report)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(report);

        if (CannotPrint(subject, report) is { } reason)
        {
            return new(report, null, reason, [], []);
        }

        var version = FinalsReportVersion.Final;
        if (report == FinalsReport.CutSheet)
        {
            if (subject.Cut.Value.Cut.IsProjected)
            {
                version = FinalsReportVersion.Projected;
            }
        }
        else if (subject.MatchPlay.State != FinalsMatchPlayState.ComeOver)
        {
            version = FinalsReportVersion.BeforeRollCall;
        }

        return new(
            report,
            version,
            null,
            report == FinalsReport.CutSheet ? Warnings(subject.Cut.Value.Cut) : [],
            report == FinalsReport.FinalsRecapSheet ? RecapRounds(subject) : []);
    }

    /// <summary>Builds the file. The report must be one that can print.</summary>
    internal static ErrorOr<FinalsReportFile> Render(
        FinalsReportSubject subject,
        FinalsReport report,
        TournamentReportHeading heading,
        DateTimeOffset now,
        int? round = null,
        bool includeUndetermined = true)
    {
        var state = Describe(subject, report);

        if (state.CannotPrint is { } reason)
        {
            return reason;
        }

        var startDate = heading.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        if (report == FinalsReport.CutSheet)
        {
            return RenderCutSheet(subject, state.Version!.Value, heading, now, startDate);
        }

        if (report == FinalsReport.Bracket)
        {
            return RenderBracket(subject, state.Version!.Value, heading, now, startDate);
        }

        // With no round asked for, the first one.
        var chosen = state.Rounds.FirstOrDefault(r => round is null || r.Code == round);

        if (chosen is null)
        {
            return TournamentErrors.FinalsRoundNotFound;
        }

        var sheets = chosen.Printable(includeUndetermined);

        if (sheets.Count == 0)
        {
            return TournamentErrors.NoRecapSheetDetermined;
        }

        return new FinalsReportFile(
            FinalsRecapSheetDocument.Generate(
                heading.TournamentName,
                heading.Logo,
                sheets,
                subject.Tournament.TournamentType == TournamentType.TournamentOfChampions ? 2 : 1),
            $"{report.Segment}-{Slug(chosen.Name)}-{startDate}.pdf");
    }

    private static Error? CannotPrint(FinalsReportSubject subject, FinalsReport report)
    {
        var tournament = subject.Tournament;

        if (tournament.Status == TournamentStatus.Cancelled)
        {
            return TournamentErrors.CancelledHasNoReports;
        }

        // Once match play has come over, the finalists and their seeds are known: no scores or ratios are needed.
        if (report != FinalsReport.CutSheet && subject.MatchPlay.State == FinalsMatchPlayState.ComeOver)
        {
            var rules = FinalsCutRules.For(tournament.TournamentType, tournament.StartDate);

            return rules.IsError && rules.FirstError != TournamentErrors.ChampionsFinalsRuleNotSet
                ? rules.FirstError
                : null;
        }

        if (subject.Cut.IsError)
        {
            return subject.Cut.FirstError;
        }

        return report != FinalsReport.CutSheet && subject.Cut.Value.Cut.IsProjected
            ? TournamentErrors.SquadsStillToScore
            : null;
    }

    private static IReadOnlyList<string> Warnings(FinalsCut cut)
        => cut.UnknownCount switch
        {
            0 => [],
            1 => ["1 bowler has no birth date or gender on file, so they are in no side cut."],
            var count =>
            [
                ReportText.Number(count)
                    + " bowlers have no birth date or gender on file, so they are in no side cut."
            ],
        };

    private static IReadOnlyList<RecapRound> RecapRounds(FinalsReportSubject subject)
        => subject.Tournament.FinalsFormat == FinalsFormat.Eliminator
            ? FinalsRecapContent.Eliminator(Reading(subject), subject.MatchPlay)
            : FinalsRecapContent.Bracket(Reading(subject), subject.MatchPlay);

    // Null once match play has come over for a tournament whose cut cannot be worked out.
    private static FinalsCutReading? Reading(FinalsReportSubject subject)
        => subject.Cut.IsError ? null : subject.Cut.Value;

    private static FinalsReportFile RenderCutSheet(
        FinalsReportSubject subject,
        FinalsReportVersion version,
        TournamentReportHeading heading,
        DateTimeOffset now,
        string startDate)
    {
        var reading = subject.Cut.Value;
        var projected = version == FinalsReportVersion.Projected;

        var top = new ReportHeading(
            heading.TournamentName,
            ReportText.Subtitle(heading, "Cut Sheet"),
            heading.Logo,
            now,
            projected ? "Projected" : null,
            projected
                ? "from scores and paid entries on " + now.ToString("MMM d, yyyy h:mm tt", ReportDocument.Culture)
                : null);

        var content = CutSheetContent.From(reading, FinalsCutOutcome.Compare(reading.Cut, subject.MatchPlay));

        var fileName = projected
            ? "cut-sheet-projected-" + now.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture) + ".pdf"
            : "cut-sheet-" + startDate + ".pdf";

        return new(CutSheetDocument.Generate(top, content), fileName);
    }

    private static FinalsReportFile RenderBracket(
        FinalsReportSubject subject,
        FinalsReportVersion version,
        TournamentReportHeading heading,
        DateTimeOffset now,
        string startDate)
    {
        var eliminator = subject.Tournament.FinalsFormat == FinalsFormat.Eliminator;
        var before = version == FinalsReportVersion.BeforeRollCall;

        var top = new ReportHeading(
            heading.TournamentName,
            ReportText.Subtitle(heading, eliminator ? "Match Play" : "Match Play Bracket"),
            heading.Logo,
            now,
            before ? "Before roll call" : null,
            before ? "seeds from qualifying" : null);

        // A tournament with no format on file has a bracket, as the match play sync assumes.
        var pdf = eliminator
            ? EliminatorDocument.Generate(top, EliminatorContent.From(Reading(subject), subject.MatchPlay))
            : BracketDocument.Generate(top, BracketContent.From(Reading(subject), subject.MatchPlay));

        return new(pdf, "bracket-" + startDate + ".pdf");
    }

    // "Round of 32" is "round-of-32" in a file name.
    private static string Slug(string roundName)
        => string.Create(roundName.Length, roundName, (chars, name) =>
        {
            name.AsSpan().ToLowerInvariant(chars);
            chars.Replace(' ', '-');
        });
}