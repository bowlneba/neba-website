using System.Diagnostics.CodeAnalysis;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.OrderRequiredMail;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class FileTaxReturnsJobHandler(
    AppDbContext db,
    FilingLock filingLock,
    FilingCandidateReader reader,
    TaxYearReadinessReader readinessReader,
    IInformationReturnFiler filer,
    TaxFilingAlerts alerts,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : IBackgroundJobHandler<FileTaxReturnsJob>
{
    private static readonly TimeSpan BusyWait = TimeSpan.FromMinutes(1);

    public async Task ExecuteAsync(FileTaxReturnsJob job, CancellationToken cancellationToken)
    {
        var found = await db.FindTaxFilingAsync(job.FilingId, cancellationToken);

        if (found is null || found.Kind != TaxFilingKind.File)
        {
            return;
        }

        using var held = await filingLock.AcquireAsync(
            new TaxFilingKey(found.Form, found.TaxYear), FilingLock.JobWait, cancellationToken);

        if (held is null)
        {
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
            await db.SaveChangesAsync(cancellationToken);
            await SendAsync(filing, cancellationToken);
        }

        await alerts.SendOwedAsync(cancellationToken);
    }

    private async Task SendAsync(TaxFiling filing, CancellationToken ct)
    {
        var rows = await db.ListToTransmitAsync(filing.Id, ct);

        if (!await IsStillCurrentAsync(filing, rows, ct))
        {
            filing.Fail(TaxFilingFailure.OutOfDate, clock.GetUtcNow());
            await db.SaveChangesAsync(ct);

            return;
        }

        TaxFilingFailure? failure = null;
        var unconfirmed = false;

        foreach (var submission in rows.GroupBy(row => row.SubmissionId!, StringComparer.Ordinal))
        {
            List<TaxReturn> batch = [.. submission];

            foreach (var row in batch)
            {
                if (row.MarkFiling(filing.Id, clock.GetUtcNow()).IsError)
                {
                    throw new InvalidOperationException($"Return {row.Id} cannot be marked for sending.");
                }
            }

            // Filing is saved before transmit. If this save fails, nothing is sent.
            await db.SaveChangesAsync(ct);

            var reply = await filer.TransmitAsync(
                submission.Key, [.. batch.Select(row => new VendorReturn(row.Id, row.RecordId!))], ct);

            switch (reply.Outcome)
            {
                case FilerCallOutcome.Completed:
                    Apply(batch, reply);
                    // A row the reply left out stays Filing, so the filing cannot be called done.
                    unconfirmed |= batch.Exists(row => row.Status == TaxReturnStatus.Filing);
                    break;
                case FilerCallOutcome.Unknown:
                    // Rows stay Filing. Only a status check moves them.
                    failure = TaxFilingFailure.ResultUnknown;
                    break;
                default:
                    failure = reply.Outcome switch
                    {
                        FilerCallOutcome.NoCredit => TaxFilingFailure.NoCredit,
                        FilerCallOutcome.RateLimited => TaxFilingFailure.RateLimited,
                        FilerCallOutcome.Refused => TaxFilingFailure.Refused,
                        _ => TaxFilingFailure.NotSent,
                    };
                    // A refused row stays Error even when the whole call also failed.
                    foreach (var row in batch)
                    {
                        if (reply.For(row.Id) is { Outcome: FilerReturnOutcome.Refused } refused)
                        {
                            row.RefuseTransmit(refused.Error?.Code, refused.Error?.Field, clock.GetUtcNow());
                        }
                        else
                        {
                            row.RevertToPrepared(clock.GetUtcNow());
                        }
                    }

                    break;
            }

            await db.SaveChangesAsync(CancellationToken.None);

            // Later submissions stay Prepared and are not sent.
            if (failure is not null)
            {
                break;
            }
        }

        // Outranks a later failure, whose text could say that nothing was sent.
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

        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();

        if (TaxFilingCalendar.IsAutomaticMailDue(filing.TaxYear, clock.GetUtcNow()))
        {
            scheduler.ScheduleRequiredMail();
        }
    }

    private async Task<bool> IsStillCurrentAsync(TaxFiling filing, List<TaxReturn> rows, CancellationToken ct)
    {
        if (rows.Count != filing.ReturnCount
            || !(await readinessReader.ReadAsync(filing.TaxYear, ct)).IsReady)
        {
            return false;
        }

        var current = (await reader.ReadAsync(filing.Form, filing.TaxYear, [.. rows.Select(row => row.BowlerId)], ct))
            .ToDictionary(row => row.Candidate.BowlerId);

        return rows.TrueForAll(row => current.TryGetValue(row.BowlerId, out var candidate)
            && !FilingCandidateRules.IsDraftStale(row, candidate.Candidate));
    }

    private void Apply(IEnumerable<TaxReturn> batch, FilerReply<FilerDone> reply)
    {
        foreach (var row in batch)
        {
            var result = reply.For(row.Id);
            var now = clock.GetUtcNow();

            switch (result.Outcome)
            {
                case FilerReturnOutcome.Done:
                case FilerReturnOutcome.AlreadyTransmitted:
                    row.MarkFiled(now);
                    break;
                case FilerReturnOutcome.Refused:
                    row.RefuseTransmit(result.Error?.Code, result.Error?.Field, now);
                    break;
                case FilerReturnOutcome.NotYetAllowed:
                    row.RevertToPrepared(now);
                    break;
                default:
                    // Not named in the reply: stays Filing.
                    break;
            }
        }
    }
}