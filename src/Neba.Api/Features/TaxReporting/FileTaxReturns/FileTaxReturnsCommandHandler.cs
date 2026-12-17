using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using FluentValidation;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class FileTaxReturnsCommandHandler(
    AppDbContext db,
    FilingLock filingLock,
    FilingActorReader actors,
    FilingCandidateReader reader,
    TaxYearReadinessReader readinessReader,
    ITaxFilingAuditLog audit,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : ICommandHandler<FileTaxReturnsCommand, QueuedFilingDto>
{
    public async Task<ErrorOr<QueuedFilingDto>> HandleAsync(FileTaxReturnsCommand command, CancellationToken cancellationToken)
    {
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

        var drafts = await db.ListDraftsAsync(key, cancellationToken);

        if (drafts.Count == 0)
        {
            return TaxFilingRequestErrors.NoDrafts;
        }

        var rows = (await reader.ReadAsync(
                command.Form, command.TaxYear, [.. drafts.Select(draft => draft.BowlerId)], cancellationToken))
            .ToDictionary(row => row.Candidate.BowlerId);

        if (drafts.Exists(draft => !rows.TryGetValue(draft.BowlerId, out var row)
                || FilingCandidateRules.IsDraftStale(draft, row.Candidate)))
        {
            return TaxFilingRequestErrors.OutOfDate;
        }

        if (drafts.Count != command.ExpectedCount)
        {
            return TaxFilingRequestErrors.CountDiffers;
        }

        var now = clock.GetUtcNow();
        var created = TaxFiling.Create(
            TaxFilingKind.File, command.Form, command.TaxYear, actor.Value,
            drafts.Count, drafts.Sum(draft => draft.Amounts.Total), now);

        if (created.IsError)
        {
            return created.Errors;
        }

        var filing = created.Value;
        db.TaxFilings.Add(filing);

        foreach (var draft in drafts)
        {
            var stamped = draft.StampForFiling(filing);
            if (stamped.IsError)
            {
                return stamped.Errors;
            }
        }

        var saved = await db.SaveOrConflictAsync(cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        // Watch first: if a later step fails, the refresh job fails the filing.
        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();

        await audit.RecordFilingAsync(filing, CancellationToken.None);

        scheduler.Enqueue(new FileTaxReturnsJob(filing.Id));

        return new QueuedFilingDto(filing.Id);
    }
}