using Hangfire;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Legacy.Bowlers;

namespace Neba.Api.Legacy;

internal sealed class LegacySoftwareBowlerRefresh(IBackgroundJobClient jobs)
    : ISoftwareBowlerRefresh
{
    public void Queue(int legacyBowlerId)
        => jobs.Enqueue<UpdateBowlerSyncJob>(job => job.SyncAsync(legacyBowlerId, CancellationToken.None));
}
