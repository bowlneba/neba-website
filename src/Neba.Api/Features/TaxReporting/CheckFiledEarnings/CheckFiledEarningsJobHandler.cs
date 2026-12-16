using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.CheckFiledEarnings;

internal sealed class CheckFiledEarningsJobHandler(
    AppDbContext db,
    FilingLock filingLock,
    IEnumerable<ITaxFormAmountSource> sources,
    TaxFilingAlerts alerts,
    TimeProvider clock)
    : IBackgroundJobHandler<CheckFiledEarningsJob>
{
    public async Task ExecuteAsync(CheckFiledEarningsJob job, CancellationToken cancellationToken)
    {
        using var actor = AmbientActorContext.SetActor(TaxFilingActors.Automatic);

        var keys = (await db.ListSentAsync(cancellationToken))
            .Select(row => new TaxFilingKey(row.Form, row.TaxYear))
            .Distinct()
            .ToList();

        foreach (var key in keys)
        {
            using var held = await filingLock.AcquireAsync(key, FilingLock.PollWait, cancellationToken);

            if (held is null)
            {
                continue;
            }

            db.ChangeTracker.Clear();
            var rows = (await db.ListSentAsync(cancellationToken))
                .Where(row => row.Form == key.Form && row.TaxYear == key.TaxYear)
                .ToList();
            var totals = await sources.ReadTotalsAsync(key.TaxYear, [.. rows.Select(row => row.BowlerId)], cancellationToken);

            foreach (var row in rows)
            {
                row.CheckEarnings(totals[row.BowlerId].Total, clock.GetUtcNow());
            }

            await db.SaveOrConflictAsync(cancellationToken);
        }

        db.ChangeTracker.Clear();
        await alerts.SendOwedAsync(cancellationToken);
    }
}
