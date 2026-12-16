using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class PrepareTaxReturnsCommandHandler(
    AppDbContext db,
    FilingLock filingLock,
    FilingActorReader actors,
    FilingCandidateReader reader,
    TaxYearReadinessReader readinessReader,
    VendorDraftChecker draftChecker,
    IInformationReturnFiler filer,
    ITaxFilingAuditLog audit,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : ICommandHandler<PrepareTaxReturnsCommand, PreparedFilingDto>
{
    public async Task<ErrorOr<PreparedFilingDto>> HandleAsync(
        PrepareTaxReturnsCommand command, CancellationToken cancellationToken)
    {
        if (!filer.IsPayerConfigured)
        {
            return TaxFilingRequestErrors.NotConfigured;
        }

        if (!TaxFilingCalendar.CanPrepare(command.TaxYear, clock.GetUtcNow(), filer.FilesRealReturns))
        {
            return TaxFilingRequestErrors.TooEarly;
        }

        var actor = await actors.ReadAsync(command.Caller, cancellationToken);
        if (actor.IsError)
        {
            return actor.Errors;
        }

        var key = new TaxFilingKey(command.Form, command.TaxYear);
        using var held = await filingLock.AcquireAsync(key, FilingLock.RequestWait, cancellationToken);

        if (held is null)
        {
            return TaxFilingRequestErrors.Busy;
        }

        if (await db.FindUnfinishedFilingAsync(key, cancellationToken) is not null)
        {
            return TaxFilingRequestErrors.Running;
        }

        if (!(await readinessReader.ReadAsync(command.TaxYear, cancellationToken)).IsReady)
        {
            return TaxFilingRequestErrors.NotReady;
        }

        var rows = await reader.ReadAsync(command.Form, command.TaxYear, cancellationToken);

        var chosen = rows
            .Where(row => FilingCandidateRules.IsOpenToPrepare(row.Latest))
            .Select(row => (Row: row, Draft: FilingCandidateRules.DraftInput(row.Candidate)))
            .Where(pair => pair.Draft is not null)
            .ToList();

        // All reasons are judged before anything is deleted or saved.
        var chosenIds = chosen.Select(pair => pair.Row.Candidate.BowlerId).ToHashSet();

        var unknown = command.OverrideReasons.Keys.Where(id => !chosenIds.Contains(id)).ToList();

        if (unknown.Count > 0)
        {
            return TaxFilingRequestErrors.UnknownBowler(unknown[0]);
        }

        foreach (var (row, _) in chosen)
        {
            var needs = FilingCandidateRules.NeedsAddressReason(row.Candidate);
            var given = command.OverrideReasons.ContainsKey(row.Candidate.BowlerId);

            if (needs != given)
            {
                return needs ? TaxReturnErrors.AddressReasonRequired : TaxReturnErrors.AddressReasonNotWanted;
            }
        }

        if (chosen.Count == 0)
        {
            return TaxFilingRequestErrors.NothingToPrepare;
        }

        // Error rows leave before their replacements are inserted.
        var errorIds = chosen
            .Where(pair => pair.Row.Latest?.Status == TaxReturnStatus.Error)
            .Select(pair => pair.Row.Latest!.Id)
            .ToHashSet();

        var check = new VendorDraftCheck([], [], []);

        if (errorIds.Count > 0)
        {
            var errorRows = (await db.ListDiscardableAsync(key, cancellationToken))
                .Where(row => errorIds.Contains(row.Id))
                .ToList();

            check = await draftChecker.RemoveAsync(errorRows, cancellationToken);

            var kept = check.Sent.Concat(check.Unconfirmed).Select(row => row.BowlerId).ToHashSet();
            chosen = [.. chosen.Where(pair => !kept.Contains(pair.Row.Candidate.BowlerId))];
        }

        var now = clock.GetUtcNow();

        foreach (var sent in check.Sent)
        {
            var marked = sent.MarkSentOutside(now);
            if (marked.IsError)
            {
                return marked.Errors;
            }
        }

        if (chosen.Count == 0)
        {
            var kept = await db.SaveOrConflictAsync(CancellationToken.None);
            scheduler.ScheduleStatusFollowUps();

            return kept.IsError ? kept.Errors : TaxFilingRequestErrors.NothingToPrepare;
        }

        var created = TaxFiling.Create(
            TaxFilingKind.Prepare, command.Form, command.TaxYear, actor.Value,
            chosen.Count, chosen.Sum(pair => pair.Draft!.Amounts.Total), now);

        if (created.IsError)
        {
            return created.Errors;
        }

        var filing = created.Value;

        List<TaxReturn> returns = [];

        foreach (var (row, draft) in chosen)
        {
            var candidate = row.Candidate;
            var taxReturn = TaxReturn.Create(
                filing,
                candidate.BowlerId,
                draft!,
                DeliveryMethod.For(draft!.Email is not null, command.TaxYear, now),
                !FilingCandidateRules.NeedsAddressReason(candidate),
                command.OverrideReasons.GetValueOrDefault(candidate.BowlerId),
                now);

            if (taxReturn.IsError)
            {
                return taxReturn.Errors;
            }

            returns.Add(taxReturn.Value);
        }

        db.TaxFilings.Add(filing);

        foreach (var row in check.Removed)
        {
            // A removed row whose bowler is no longer chosen is still discarded: the vendor record is gone.
            var discarded = row.Discard(filing, now);
            if (discarded.IsError)
            {
                return discarded.Errors;
            }
        }

        // First save: the filing and the discards. Second: the new rows, so the unique index sees the old ones gone.
        var first = await db.SaveOrConflictAsync(CancellationToken.None);
        if (first.IsError)
        {
            return first.Errors;
        }

        db.TaxReturns.AddRange(returns);

        var second = await db.SaveOrConflictAsync(CancellationToken.None);
        if (second.IsError)
        {
            db.ChangeTracker.Clear();
            var orphan = await db.FindTaxFilingAsync(filing.Id, CancellationToken.None);
            orphan?.Fail(TaxFilingFailure.NotSent, now);
            await db.SaveOrConflictAsync(CancellationToken.None);

            return second.Errors;
        }

        await audit.RecordFilingAsync(filing, CancellationToken.None);

        foreach (var taxReturn in returns.Where(row => row.AddressOverrideReason is not null))
        {
            await audit.RecordWarningOverrideAsync(filing, taxReturn.BowlerId, CancellationToken.None);
        }

        // Watch first: if the enqueue is lost, the refresh job fails the filing.
        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();
        scheduler.Enqueue(new PrepareTaxReturnsJob(filing.Id));

        return new PreparedFilingDto(filing.Id, returns.Count);
    }
}
