using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.DiscardTaxReturn;

internal sealed class DiscardTaxReturnCommandHandler(
    AppDbContext db, FilingLock filingLock, FilingActorReader actors, DraftDiscarder discarder)
    : ICommandHandler<DiscardTaxReturnCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(DiscardTaxReturnCommand command, CancellationToken cancellationToken)
    {
        var actor = await actors.ReadAsync(command.Caller, cancellationToken);
        if (actor.IsError)
        {
            return actor.Errors;
        }

        var found = await db.FindTaxReturnAsync(command.Id, cancellationToken);

        if (found is null)
        {
            return Result.Deleted;
        }

        var key = new TaxFilingKey(found.Form, found.TaxYear);
        using var held = await filingLock.AcquireAsync(key, FilingLock.RequestWait, cancellationToken);

        if (held is null)
        {
            return TaxFilingRequestErrors.Busy;
        }

        // Read again under the lock.
        db.ChangeTracker.Clear();
        var row = await db.FindTaxReturnAsync(command.Id, cancellationToken);

        if (row is null || row.Status == TaxReturnStatus.Discarded)
        {
            return Result.Deleted;
        }

        var isRunning = await db.FindUnfinishedFilingAsync(key, cancellationToken) is not null;

        return row switch
        {
            _ when isRunning => TaxFilingRequestErrors.Running,
            { CanDiscard: true } => await discarder.DiscardAsync(key, [row], actor.Value),
            _ => TaxReturnErrors.NotDraft,
        };
    }
}