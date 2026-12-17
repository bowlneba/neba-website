using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.OrderMailedCopy;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class OrderMailedCopyCommandHandler(
    AppDbContext db,
    FilingLock filingLock,
    FilingActorReader actors,
    MailOrderer orderer,
    IInformationReturnFiler filer,
    ITaxFilingAuditLog audit,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : ICommandHandler<OrderMailedCopyCommand, MailOrderDto>
{
    public async Task<ErrorOr<MailOrderDto>> HandleAsync(OrderMailedCopyCommand command, CancellationToken cancellationToken)
    {
        var actor = await actors.ReadAsync(command.Caller, cancellationToken);
        if (actor.IsError)
        {
            return actor.Errors;
        }

        var found = await db.FindTaxReturnAsync(command.Id, cancellationToken);

        if (found is null)
        {
            return TaxReturnErrors.NotFound(command.Id);
        }

        using var held = await filingLock.AcquireAsync(
            new TaxFilingKey(found.Form, found.TaxYear), FilingLock.RequestWait, cancellationToken);

        if (held is null)
        {
            return TaxFilingRequestErrors.Busy;
        }

        db.ChangeTracker.Clear();
        var row = await db.FindTaxReturnAsync(command.Id, cancellationToken);

        if (row is null)
        {
            return TaxReturnErrors.NotFound(command.Id);
        }

        if (row.MailOrderedAtUtc is not null)
        {
            return new MailOrderDto(AlreadyOrdered: true);
        }

        var wasUnclear = row.MailRequestedAtUtc is not null;

        if (wasUnclear && await SettleEarlierOrderAsync(row, cancellationToken) is { } answer)
        {
            return answer;
        }

        await orderer.RefreshConsentAsync([row], cancellationToken);

        var now = clock.GetUtcNow();
        var created = TaxFiling.Create(
            TaxFilingKind.Mail, row.Form, row.TaxYear, actor.Value, 1, row.Amounts.Total, now);

        if (created.IsError)
        {
            return created.Errors;
        }

        var filing = created.Value;
        var requested = row.RequestMail(filing, now);

        if (requested.IsError)
        {
            // Keeps a newly read consent.
            await db.SaveOrConflictAsync(cancellationToken);

            return requested.Errors;
        }

        filing.Start(now);
        filing.MarkAlerted(now);
        db.TaxFilings.Add(filing);

        var sent = await orderer.SendAsync(
            [row], wasUnclear ? new HashSet<TaxReturnId> { row.Id } : [], cancellationToken);

        if (sent is null)
        {
            return TaxFilingRequestErrors.ConcurrentChange;
        }

        await audit.RecordFilingAsync(filing, CancellationToken.None);

        var (failure, error) = Judge(sent);

        if (failure is null)
        {
            filing.Complete(clock.GetUtcNow());
        }
        else
        {
            filing.Fail(failure, clock.GetUtcNow());
        }

        await db.SaveOrConflictAsync(CancellationToken.None);

        // Postal status settles an unclear order.
        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();

        return error is { } refused ? refused : new MailOrderDto(AlreadyOrdered: false);
    }

    // An earlier order with no readable reply: ask for postal status before ordering again.
    // Null means it did not go through, so order again.
    private async Task<ErrorOr<MailOrderDto>?> SettleEarlierOrderAsync(TaxReturn row, CancellationToken ct)
    {
        var status = await filer.GetStatusAsync(row.SubmissionId!, [new VendorReturn(row.Id, row.RecordId!)], ct);

        if (status.Outcome != FilerCallOutcome.Completed
            || status.For(row.Id) is not { Outcome: FilerReturnOutcome.Done, Value: { } value })
        {
            return (ErrorOr<MailOrderDto>)TaxReturnErrors.MailResultUnknown;
        }

        if (value.Mailing != MailingStatus.Initiated)
        {
            return null;
        }

        row.RecordMailingStatus(value.Mailing, clock.GetUtcNow());
        var settled = await db.SaveOrConflictAsync(ct);

        return settled.IsError ? (ErrorOr<MailOrderDto>)settled.Errors : new MailOrderDto(AlreadyOrdered: true);
    }

    private static (TaxFilingFailure? Failure, Error? Error) Judge(MailOrderResult sent)
        => sent switch
        {
            { Ordered.Count: > 0 } => (null, null),
            { Unknown.Count: > 0 } => (TaxFilingFailure.ResultUnknown, TaxReturnErrors.MailResultUnknown),
            { Outcome: FilerCallOutcome.NoCredit } => (TaxFilingFailure.NoCredit, TaxFilingRequestErrors.MailNoCredit),
            { Outcome: FilerCallOutcome.RateLimited } => (TaxFilingFailure.RateLimited, TaxFilingRequestErrors.MailNotSent),
            { Outcome: FilerCallOutcome.NotSent } => (TaxFilingFailure.NotSent, TaxFilingRequestErrors.MailNotSent),
            { NotYetAllowed.Count: > 0 } => (TaxFilingFailure.Refused, TaxFilingRequestErrors.MailNotYetAllowed),
            _ => (TaxFilingFailure.Refused, TaxFilingRequestErrors.MailNotSent),
        };
}