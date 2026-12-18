using Asp.Versioning;

using ErrorOr;

using FastEndpoints.AspVersioning;

using Neba.Api.Auditing;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.MarkTaxReturnCorrected;

internal sealed class MarkTaxReturnCorrectedCommandHandler(
    AppDbContext db,
    FilingLock filingLock,
    FilingActorReader actors,
    IEnumerable<ITaxFormAmountSource> sources,
    ITaxFilingAuditLog audit,
    TimeProvider clock)
    : ICommandHandler<MarkTaxReturnCorrectedCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(MarkTaxReturnCorrectedCommand command, CancellationToken cancellationToken)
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

        var totals = await sources.ReadTotalsAsync(row.Form, row.TaxYear, [row.BowlerId], cancellationToken);
        var wasFlagged = row.NeedsCorrection;
        var marked = row.MarkCorrected(totals[row.BowlerId].Total, actor.Value.Id, clock.GetUtcNow());

        if (marked.IsError)
        {
            return marked.Errors;
        }

        if (!wasFlagged)
        {
            return Result.Updated;
        }

        var saved = await db.SaveOrConflictAsync(cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        await audit.RecordMarkedCorrectedAsync(row, CancellationToken.None);

        return Result.Updated;
    }
}