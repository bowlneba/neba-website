using ErrorOr;

using Neba.Api.BackgroundJobs;
using Neba.Api.Discord;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.FinalsReports;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.SaveFinalsReports;

internal sealed partial class SaveFinalsReportJobHandler(
    SavedReportWriter writer,
    IManualInterventionNotifier manualInterventionNotifier,
    IFusionCache cache,
    ILogger<SaveFinalsReportJobHandler> logger)
    : IBackgroundJobHandler<SaveFinalsReportJob>
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan RepeatAlertInterval = TimeSpan.FromDays(1);

    public async Task ExecuteAsync(SaveFinalsReportJob job, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);

        var report = FinalsReport.FromSegment(job.Report)
            ?? throw new InvalidOperationException($"There is no report called {job.Report}.");

        var saved = await writer.SaveAsync(job.TournamentId, report, LockWait, cancellationToken);

        if (!saved.IsError)
        {
            return;
        }

        var error = saved.FirstError;

        // Thrown so Hangfire tries again, and staff are told after the last try.
        if (error == TournamentErrors.ReportBeingSaved)
        {
            throw new InvalidOperationException(error.Description);
        }

        LogNotSaved(job.TournamentId, job.Report, error.Code);

        // A tournament deleted or reopened since the job was queued has nothing to save.
        if (error.Type == ErrorType.NotFound || error == TournamentErrors.ReportNotCompleted)
        {
            return;
        }

        await AlertOnceAsync(job, report, error, cancellationToken);
    }

    // Sent inside the factory: if sending fails nothing is stored, and the retry tries again.
    private Task<bool> AlertOnceAsync(
        SaveFinalsReportJob job, FinalsReport report, Error error, CancellationToken cancellationToken)
        => cache.GetOrSetAsync<bool>(
            $"finals-report-alert:{job.TournamentId}:{job.Report}:{error.Code}",
            async (_, token) =>
            {
                await manualInterventionNotifier.NotifyAsync(
                    new DiscordAlert(
                        DiscordAlertSeverity.Warning,
                        $"{report.Name} not saved",
                        $"{error.Description} Any copy already saved was left as it was.",
                        new Dictionary<string, string> { ["TournamentId"] = job.TournamentId.ToString() }),
                    token);

                return true;
            },
            new FusionCacheEntryOptions(RepeatAlertInterval),
            token: cancellationToken).AsTask();

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Finals report {Report} of tournament {TournamentId} was not saved: {ErrorCode}")]
    private partial void LogNotSaved(TournamentId tournamentId, string report, string errorCode);
}
