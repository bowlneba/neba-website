using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;

internal static class TinFollowUps
{
    extension(IBackgroundJobScheduler scheduler)
    {
        /// <summary>Early looks after a send, on top of the 30-minute job. The job takes no arguments and is safe to repeat.</summary>
        public void ScheduleFollowUps()
        {
            foreach (var minutes in (int[])[1, 5, 15])
            {
                scheduler.Schedule(new RefreshPendingTinChecksJob(), TimeSpan.FromMinutes(minutes));
            }
        }
    }
}
