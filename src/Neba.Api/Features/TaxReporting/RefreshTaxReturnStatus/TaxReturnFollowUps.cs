using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;

internal static class TaxReturnFollowUps
{
    extension(IBackgroundJobScheduler scheduler)
    {
        public void ScheduleStatusFollowUps()
        {
            foreach (var minutes in (int[])[1, 5, 15, 30, 60])
            {
                scheduler.Schedule(new RefreshTaxReturnStatusJob(), TimeSpan.FromMinutes(minutes));
            }
        }

        public void WatchTaxReturnStatus()
            => scheduler.AddOrUpdateRecurring(
                RefreshTaxReturnStatusJob.RecurringJobId,
                new RefreshTaxReturnStatusJob(),
                RefreshTaxReturnStatusJob.Cron);

        public void StopWatchingTaxReturnStatus()
            => scheduler.RemoveRecurring(RefreshTaxReturnStatusJob.RecurringJobId);
    }
}
