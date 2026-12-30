using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;

namespace Neba.Api.Features.Tournaments.SaveFinalsReports;

/// <summary>Marks the saved copies out of date, then queues a save for each report the tournament can have.</summary>
internal sealed class SaveFinalsReportsOnChange(
    AppDbContext appDbContext,
    FinalsMatchPlayReader matchPlayReader,
    IBackgroundJobScheduler backgroundJobScheduler,
    TimeProvider timeProvider)
    : IDomainEventJob<FinalsReportsOutdated>
{
    public async Task HandleAsync(FinalsReportsOutdated domainEvent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        var saved = await appDbContext.TournamentArtifacts
            .Where(a => a.TournamentId == domainEvent.TournamentId && a.Report != null)
            .ToListAsync(ct);
        var now = timeProvider.GetUtcNow();

        foreach (var artifact in saved)
        {
            artifact.MarkOutdated(now);
        }

        await appDbContext.SaveChangesAsync(ct);

        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == domainEvent.TournamentId)
            .Select(t => new { t.Status, t.TournamentType, t.StartDate })
            .SingleOrDefaultAsync(ct);

        // A truncated tournament saves nothing by itself.
        if (tournament is null || tournament.Status != TournamentStatus.Completed)
        {
            return;
        }

        var reports = await ReportsForAsync(
            domainEvent.TournamentId, tournament.TournamentType, tournament.StartDate, ct);

        foreach (var report in reports)
        {
            backgroundJobScheduler.Enqueue(
                new SaveFinalsReportJob { TournamentId = domainEvent.TournamentId, Report = report.Segment });
        }
    }

    private async Task<IReadOnlyList<FinalsReport>> ReportsForAsync(
        TournamentId id, TournamentType tournamentType, DateOnly startDate, CancellationToken ct)
    {
        var rules = FinalsCutRules.For(tournamentType, startDate);

        if (!rules.IsError)
        {
            return [FinalsReport.CutSheet, FinalsReport.Bracket];
        }

        // With no cut rule of its own, this one can still draw the match play that happened.
        if (rules.FirstError != TournamentErrors.ChampionsFinalsRuleNotSet)
        {
            return [];
        }

        var matchPlay = await matchPlayReader.ReadAsync(id, ct);

        return matchPlay.State == FinalsMatchPlayState.None ? [] : [FinalsReport.Bracket];
    }
}