using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.CheckFiledEarnings;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class PayAlerts
{
    private const string DedupeKey = "tax-pay-filed-earnings-check";

    public static async Task EnqueueFiledCheckAsync(
        TaxPayReader reader, IBackgroundJobScheduler scheduler, int year, BowlerId bowlerId, CancellationToken ct)
    {
        if (await reader.HasSentReturnAsync(TaxForm.Nec1099, year, bowlerId, ct))
        {
            // The job reads every sent return, so one run covers a burst. The daily 09:00 run is the fallback.
            scheduler.EnqueueOnce(new CheckFiledEarningsJob(), DedupeKey, TimeSpan.FromSeconds(30));
        }
    }
}
