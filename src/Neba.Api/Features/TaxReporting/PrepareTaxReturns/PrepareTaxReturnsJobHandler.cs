using System.Diagnostics.CodeAnalysis;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class PrepareTaxReturnsJobHandler(
    AppDbContext db,
    FilingLock filingLock,
    TinSsnReader ssnReader,
    IInformationReturnFiler filer,
    TaxFilingAlerts alerts,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : IBackgroundJobHandler<PrepareTaxReturnsJob>
{
    private static readonly TimeSpan BusyWait = TimeSpan.FromMinutes(1);

    public async Task ExecuteAsync(PrepareTaxReturnsJob job, CancellationToken cancellationToken)
    {
        var found = await db.FindTaxFilingAsync(job.FilingId, cancellationToken);

        if (found is null || found.Kind != TaxFilingKind.Prepare)
        {
            return;
        }

        using var held = await filingLock.AcquireAsync(
            new TaxFilingKey(found.Form, found.TaxYear), FilingLock.JobWait, cancellationToken);

        if (held is null)
        {
            // Nothing has been sent. The refresh job fails a filing that never gets its turn.
            scheduler.Schedule(job, BusyWait);

            return;
        }

        db.ChangeTracker.Clear();
        var filing = await db.FindTaxFilingAsync(job.FilingId, cancellationToken);

        if (filing is null || filing.State != TaxFilingState.Queued)
        {
            return;
        }

        using var actor = AmbientActorContext.SetActor(filing.RequestedBy);

        if (filing.Start(clock.GetUtcNow()).IsError)
        {
            filing.Fail(TaxFilingFailure.NotAuthorized, clock.GetUtcNow());
            await db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // Running is saved before any vendor call, so a second run does nothing.
            await db.SaveChangesAsync(cancellationToken);
            await CreateAsync(filing, cancellationToken);
        }

        await alerts.SendOwedAsync(cancellationToken);
    }

    private async Task CreateAsync(TaxFiling filing, CancellationToken ct)
    {
        var rows = await db.ListToCreateAsync(filing.Id, ct);
        var ssns = await ssnReader.ReadForSendAsync([.. rows.Select(row => row.BowlerId)], ct);

        // An SSN removed since the request: nothing was sent for this row.
        foreach (var row in rows.Where(row => !ssns.ContainsKey(row.BowlerId)))
        {
            row.AbandonUnsent(clock.GetUtcNow());
        }

        TaxFilingFailure? failure = null;
        var unconfirmed = false;

        foreach (var batch in rows.Where(row => ssns.ContainsKey(row.BowlerId)).Chunk(CreateReturnsRequest.MaxReturns))
        {
            // After one failed call, later batches are not sent.
            if (failure is not null)
            {
                Abandon(batch);
                continue;
            }

            var request = new CreateReturnsRequest(filing.Form, filing.TaxYear, [.. batch.Select(row => new NewReturn
            {
                Id = row.Id,
                BowlerId = row.BowlerId,
                Draft = row.ReadDraftInput(),
                Delivery = row.DeliveryMethod,
                Ssn = ssns[row.BowlerId],
            })]);

            var reply = await filer.CreateAsync(request, ct);

            // First, so a refused row stays Error even when the whole call also failed.
            Apply(batch, reply);

            if (reply.Outcome == FilerCallOutcome.Unknown)
            {
                // The rest stay Preparing for the status job. Nothing is created again.
                failure = TaxFilingFailure.ResultUnknown;
            }
            else if (reply.Outcome != FilerCallOutcome.Completed)
            {
                failure = ToFailure(reply.Outcome);
                Abandon(batch.Where(row => row.Status == TaxReturnStatus.Preparing));
            }

            else
            {
                // A row the reply left out stays Preparing for the status job.
                unconfirmed |= batch.Any(row => row.Status == TaxReturnStatus.Preparing);
            }

            // The vendor has acted: store its ids even if the server is stopping.
            await db.SaveChangesAsync(CancellationToken.None);
        }

        if (unconfirmed)
        {
            failure = TaxFilingFailure.ResultUnknown;
        }

        if (failure is null)
        {
            filing.Complete(clock.GetUtcNow());
        }
        else
        {
            filing.Fail(failure, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(CancellationToken.None);
        scheduler.ScheduleStatusFollowUps();
    }

    private void Apply(IEnumerable<TaxReturn> batch, FilerReply<CreatedReturn> reply)
    {
        foreach (var row in batch)
        {
            var result = reply.For(row.Id);

            if (result is { Outcome: FilerReturnOutcome.Done, Value: { } created })
            {
                row.RecordCreated(created.SubmissionId, created.RecordId, clock.GetUtcNow());
            }
            else if (result.Outcome == FilerReturnOutcome.Refused)
            {
                row.RefuseCreate(result.Error?.Code, result.Error?.Field, clock.GetUtcNow());
            }

            // Anything else stays Preparing.
        }
    }

    private void Abandon(IEnumerable<TaxReturn> batch)
    {
        foreach (var row in batch)
        {
            row.AbandonUnsent(clock.GetUtcNow());
        }
    }

    private static TaxFilingFailure ToFailure(FilerCallOutcome outcome)
        => outcome switch
        {
            FilerCallOutcome.NoCredit => TaxFilingFailure.NoCredit,
            FilerCallOutcome.RateLimited => TaxFilingFailure.RateLimited,
            FilerCallOutcome.Refused => TaxFilingFailure.Refused,
            _ => TaxFilingFailure.NotSent,
        };
}