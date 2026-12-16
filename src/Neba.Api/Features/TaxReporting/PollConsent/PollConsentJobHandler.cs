using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.PollConsent;

internal sealed class PollConsentJobHandler(AppDbContext db, FilingLock filingLock, MailOrderer orderer)
    : IBackgroundJobHandler<PollConsentJob>
{
    public async Task ExecuteAsync(PollConsentJob job, CancellationToken cancellationToken)
    {
        using var actor = AmbientActorContext.SetActor(TaxFilingActors.Automatic);

        var keys = (await db.ListAwaitingConsentAsync(cancellationToken))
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

            // Loaded again under the lock.
            db.ChangeTracker.Clear();
            var rows = (await db.ListAwaitingConsentAsync(cancellationToken))
                .Where(row => row.Form == key.Form && row.TaxYear == key.TaxYear)
                .ToList();

            await orderer.RefreshConsentAsync(rows, cancellationToken);
            await db.SaveOrConflictAsync(cancellationToken);
        }
    }
}
