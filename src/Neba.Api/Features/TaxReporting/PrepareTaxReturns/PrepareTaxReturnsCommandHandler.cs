using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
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

        if (await CheckKeyIsOpenAsync(key, cancellationToken) is { } closed)
        {
            return closed;
        }

        var rows = await reader.ReadAsync(command.Form, command.TaxYear, cancellationToken);

        var chosen = rows
            .Where(row => FilingCandidateRules.IsOpenToPrepare(row.Latest))
            .Select(row => (Row: row, Draft: FilingCandidateRules.DraftInput(row.Candidate)))
            .Where(pair => pair.Draft is not null)
            .ToList();

        // All reasons are judged before anything is deleted or saved.
        var reasonError = CheckAddressReasons([.. chosen.Select(pair => pair.Row)], command.OverrideReasons);

        if (reasonError is { } invalid)
        {
            return invalid;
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

        var check = await RemoveErrorRowsAsync(key, errorIds, cancellationToken);
        var keptIds = check.Sent.Concat(check.Unconfirmed).Select(row => row.BowlerId).ToHashSet();
        chosen = [.. chosen.Where(pair => !keptIds.Contains(pair.Row.Candidate.BowlerId))];

        var now = clock.GetUtcNow();

        if (MarkSentOutside(check.Sent, now) is { } failed)
        {
            return failed;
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
            var taxReturn = CreateReturn(filing, row.Candidate, draft!, command, now);

            if (taxReturn.IsError)
            {
                return taxReturn.Errors;
            }

            returns.Add(taxReturn.Value);
        }

        var saved = await SaveAsync(filing, check.Removed, returns, now);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        // Watch first: if a later step fails, the refresh job fails the filing.
        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();

        await audit.RecordFilingAsync(filing, CancellationToken.None);

        foreach (var taxReturn in returns.Where(row => row.AddressOverrideReason is not null))
        {
            await audit.RecordWarningOverrideAsync(filing, taxReturn.BowlerId, CancellationToken.None);
        }

        scheduler.Enqueue(new PrepareTaxReturnsJob(filing.Id));

        return new PreparedFilingDto(filing.Id, returns.Count);
    }

    private async Task<Error?> CheckKeyIsOpenAsync(TaxFilingKey key, CancellationToken ct)
    {
        if (await db.FindUnfinishedFilingAsync(key, ct) is not null)
        {
            return TaxFilingRequestErrors.Running;
        }

        var readiness = await readinessReader.ReadAsync(key.TaxYear, ct);

        return readiness.IsReady ? null : TaxFilingRequestErrors.NotReady;
    }

    private async Task<VendorDraftCheck> RemoveErrorRowsAsync(
        TaxFilingKey key, HashSet<TaxReturnId> errorIds, CancellationToken ct)
    {
        if (errorIds.Count == 0)
        {
            return new VendorDraftCheck([], [], []);
        }

        var errorRows = (await db.ListDiscardableAsync(key, ct))
            .Where(row => errorIds.Contains(row.Id))
            .ToList();

        return await draftChecker.RemoveAsync(errorRows, ct);
    }

    // Takes no token: the vendor has already acted on the removed rows.
    private async Task<ErrorOr<Success>> SaveAsync(
        TaxFiling filing, IReadOnlyList<TaxReturn> removed, List<TaxReturn> returns, DateTimeOffset now)
    {
        db.TaxFilings.Add(filing);

        foreach (var row in removed)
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

        return Result.Success;
    }

    private static List<Error>? MarkSentOutside(IReadOnlyList<TaxReturn> sent, DateTimeOffset now)
    {
        foreach (var row in sent)
        {
            var marked = row.MarkSentOutside(now);
            if (marked.IsError)
            {
                return marked.Errors;
            }
        }

        return null;
    }

    private static Error? CheckAddressReasons<TReason>(
        List<FilingCandidateRow> chosen, IReadOnlyDictionary<BowlerId, TReason> reasons)
    {
        var chosenIds = chosen.Select(row => row.Candidate.BowlerId).ToHashSet();
        var unknown = reasons.Keys.Where(id => !chosenIds.Contains(id)).ToList();

        if (unknown.Count > 0)
        {
            return TaxFilingRequestErrors.UnknownBowler(unknown[0]);
        }

        foreach (var candidate in chosen.Select(row => row.Candidate))
        {
            var needs = FilingCandidateRules.NeedsAddressReason(candidate);

            if (needs != reasons.ContainsKey(candidate.BowlerId))
            {
                return needs ? TaxReturnErrors.AddressReasonRequired : TaxReturnErrors.AddressReasonNotWanted;
            }
        }

        return null;
    }

    private static ErrorOr<TaxReturn> CreateReturn(
        TaxFiling filing, FilingCandidate candidate, TaxReturnDraftInput draft,
        PrepareTaxReturnsCommand command, DateTimeOffset now)
        => TaxReturn.Create(
            filing,
            candidate.BowlerId,
            draft,
            DeliveryMethod.For(draft.Email is not null, command.TaxYear, now),
            !FilingCandidateRules.NeedsAddressReason(candidate),
            command.OverrideReasons.GetValueOrDefault(candidate.BowlerId),
            now);
}