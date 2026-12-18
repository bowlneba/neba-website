using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.CheckFiledEarnings;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class PayAlerts
{
    public static async Task EnqueueFiledCheckAsync(
        TaxPayReader reader, IBackgroundJobScheduler scheduler, int year, BowlerId bowlerId, CancellationToken ct)
    {
        if (await reader.HasSentReturnAsync(TaxForm.Nec1099, year, bowlerId, ct))
        {
            // Never deduplicated: a run already started may have read the totals before this change.
            scheduler.Enqueue(new CheckFiledEarningsJob());
        }
    }
}