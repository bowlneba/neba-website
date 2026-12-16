using Neba.Api.BackgroundJobs;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;

namespace Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;

internal sealed class CheckAllUnverifiedTinsJobHandler(
    TinCheckCandidates candidates,
    TinCheckSubmitter submitter,
    IBackgroundJobScheduler scheduler,
    IKeyedLockProvider locks,
    IManualInterventionNotifier notifier,
    TimeProvider clock,
    ILogger<CheckAllUnverifiedTinsJobHandler> logger)
    : IBackgroundJobHandler<CheckAllUnverifiedTinsJob>
{
    private static readonly TimeSpan Pace = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan BusyWait = TimeSpan.FromMinutes(5);

    public async Task ExecuteAsync(CheckAllUnverifiedTinsJob job, CancellationToken cancellationToken)
    {
        // Not [DisableConcurrentExecution]: Hangfire reads job filters from the shared scheduler method.
        using var held = await locks.TryAcquireAsync("tin-check-all", TimeSpan.Zero, cancellationToken);

        if (held is null)
        {
            // One run at a time keeps the pace, so this year waits its turn rather than being dropped.
            scheduler.Schedule(job, BusyWait);

            return;
        }

        // A run that stops early has still sent some, so they get their follow-ups too.
        try
        {
            foreach (var bowlerId in await candidates.ListAsync(job.Year, cancellationToken))
            {
                var result = await submitter.SubmitAsync(bowlerId, cancellationToken);

                if (result.IsError)
                {
                    logger.LogTinCheckSkipped(bowlerId, result.FirstError.Code);
                    continue;
                }

                if (result.Value.Outcome == TinSubmitOutcome.NoCredit)
                {
                    await notifier.NotifyAsync(
                        new DiscordAlert(
                            DiscordAlertSeverity.Warning,
                            "TaxBandits needs credit",
                            "Checking all unverified bowlers stopped. Add credit, then run it again."),
                        cancellationToken);

                    return;
                }

                if (result.Value.Outcome == TinSubmitOutcome.NotPrepared)
                {
                    // One unreadable SSN must not stop every run at the same bowler.
                    logger.LogTinCheckSkipped(bowlerId, nameof(TinSubmitOutcome.NotPrepared));
                    continue;
                }

                if (result.Value.Outcome is TinSubmitOutcome.RateLimited or TinSubmitOutcome.NotSent)
                {
                    // Thrown so DiscordJobFailureFilter alerts. The recurring job settles what was sent.
                    throw new InvalidOperationException($"TIN checking stopped: {result.Value.Outcome}.");
                }

                await Task.Delay(Pace, clock, cancellationToken);
            }
        }
        finally
        {
            scheduler.ScheduleFollowUps();
        }
    }
}

internal static partial class CheckAllUnverifiedTinsLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Skipped TIN check for bowler {BowlerId}: {ErrorCode}.")]
    public static partial void LogTinCheckSkipped(
        this ILogger<CheckAllUnverifiedTinsJobHandler> logger, BowlerId bowlerId, string errorCode);
}