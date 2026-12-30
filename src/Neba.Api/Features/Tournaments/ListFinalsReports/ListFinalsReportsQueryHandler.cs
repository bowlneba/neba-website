using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListFinalsReports;

internal sealed class ListFinalsReportsQueryHandler(FinalsReportBuilder builder, AppDbContext appDbContext)
    : IQueryHandler<ListFinalsReportsQuery, ErrorOr<IReadOnlyCollection<FinalsReportDto>>>
{
    public async Task<ErrorOr<IReadOnlyCollection<FinalsReportDto>>> HandleAsync(
        ListFinalsReportsQuery query, CancellationToken cancellationToken)
    {
        var subject = await builder.ReadAsync(query.TournamentId, cancellationToken);

        if (subject.IsError)
        {
            return subject.Errors;
        }

        var copies = await appDbContext.Set<TournamentArtifact>()
            .AsNoTracking()
            .Where(a => a.TournamentId == query.TournamentId && a.Report != null)
            .Select(a => new { a.Report, a.Id, a.AddedAtUtc, a.OutdatedAtUtc })
            .ToListAsync(cancellationToken);

        var saved = copies.ToDictionary(
            c => c.Report!,
            c => new SavedFinalsReportDto(c.Id.Value.ToString(), c.AddedAtUtc, c.OutdatedAtUtc));

        IReadOnlyCollection<FinalsReportDto> reports =
        [
            .. FinalsReport.List
                .OrderBy(report => report.Value)
                .Select(report => ToDto(subject.Value, report, saved.GetValueOrDefault(report)))
        ];

        return reports.ToErrorOr();
    }

    internal static FinalsReportDto ToDto(
        FinalsReportSubject subject, FinalsReport report, SavedFinalsReportDto? saved)
    {
        var state = FinalsReportBuilder.Describe(subject, report);
        var status = subject.Tournament.Status;

        // Staff may also save a truncated tournament's reports by hand.
        var canSave = report.IsSaved
            && state.Version == FinalsReportVersion.Final
            && (status == TournamentStatus.Completed || status == TournamentStatus.Truncated);

        return new()
        {
            Report = report.Segment,
            Name = report.Name,
            Description = Description(subject, report),
            Version = state.Version?.ToString(),
            CannotPrintReason = state.CannotPrint?.Description,
            Warnings = state.Warnings,
            CanSave = canSave,
            SaveNote = saved is null && !canSave ? SaveNote(subject, report) : null,
            SavedCopy = saved,
            Rounds =
            [
                .. state.Rounds.Select(round => new FinalsReportRoundDto(
                    round.Code,
                    round.Name,
                    round.Sheets.Count,
                    round.Sheets.Count(sheet => !sheet.IsDetermined)))
            ]
        };
    }

    private static string Description(FinalsReportSubject subject, FinalsReport report)
    {
        if (report == FinalsReport.CutSheet)
        {
            return "Who made the finals from each squad, the side cuts and at large.";
        }

        if (report == FinalsReport.FinalsRecapSheet)
        {
            return "One round at a time, with seeds and names filled in.";
        }

        return subject.Tournament.FinalsFormat == FinalsFormat.Eliminator
            ? "Each round in score order on one list."
            : "Seeds, scores and winners on one page.";
    }

    // When a copy will be saved; null when it never will be.
    private static string? SaveNote(FinalsReportSubject subject, FinalsReport report)
    {
        var status = subject.Tournament.Status;

        if (!report.IsSaved || status == TournamentStatus.Cancelled || status == TournamentStatus.Truncated
            || HasNoRule(subject, report))
        {
            return null;
        }

        if (status != TournamentStatus.Completed)
        {
            return "Saved when the tournament is completed.";
        }

        var comeOver = subject.MatchPlay.State == FinalsMatchPlayState.ComeOver;

        if (report == FinalsReport.Bracket && comeOver)
        {
            return null;
        }

        if (!subject.Cut.IsError && subject.Cut.Value.Cut.IsProjected)
        {
            return "Saved once every squad is scored.";
        }

        return report == FinalsReport.Bracket && !subject.Cut.IsError ? "Saved once match play comes over." : null;
    }

    // A bracket of the 2027 Tournament of Champions can still be saved from match play.
    private static bool HasNoRule(FinalsReportSubject subject, FinalsReport report)
    {
        var rules = FinalsCutRules.For(subject.Tournament.TournamentType, subject.Tournament.StartDate);

        return rules.IsError
            && (report != FinalsReport.Bracket || rules.FirstError != TournamentErrors.ChampionsFinalsRuleNotSet);
    }
}
