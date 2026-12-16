using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.TaxReporting.OrderRequiredMail;

internal static class RequiredMailFollowUps
{
    extension(IBackgroundJobScheduler scheduler)
    {
        /// <summary>TaxBandits refuses mail for some minutes after a send (13 minutes seen).</summary>
        public void ScheduleRequiredMail()
        {
            foreach (var minutes in (int[])[15, 30, 60])
            {
                scheduler.Schedule(new OrderRequiredMailJob(), TimeSpan.FromMinutes(minutes));
            }
        }
    }
}
