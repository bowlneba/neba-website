using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;

internal static class TinFollowUps
{
    extension(IBackgroundJobScheduler scheduler)
    {
        /// <summary>Looks in the hour after a send. The job takes no arguments and is safe to repeat.</summary>
        public void ScheduleFollowUps()
        {
            foreach (var minutes in (int[])[1, 5, 15, 30, 60])
            {
                scheduler.Schedule(new RefreshPendingTinChecksJob(), TimeSpan.FromMinutes(minutes));
            }
        }

        /// <summary>Turns on the slow recurring look, for an answer that takes longer than the follow-ups.</summary>
        public void WatchPendingChecks()
            => scheduler.AddOrUpdateRecurring(
                RefreshPendingTinChecksJob.RecurringJobId,
                new RefreshPendingTinChecksJob(),
                RefreshPendingTinChecksJob.Cron);

        /// <summary>Turns the recurring look off, so nothing runs while no check is waiting.</summary>
        public void StopWatchingPendingChecks()
            => scheduler.RemoveRecurring(RefreshPendingTinChecksJob.RecurringJobId);
    }
}
