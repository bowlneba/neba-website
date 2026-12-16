using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.DiscardTaxReturnDrafts;

internal sealed class DiscardTaxReturnDraftsCommandHandler(
    AppDbContext db, FilingLock filingLock, FilingActorReader actors, DraftDiscarder discarder)
    : ICommandHandler<DiscardTaxReturnDraftsCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(DiscardTaxReturnDraftsCommand command, CancellationToken cancellationToken)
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

        // A queued File has not taken the lock yet, and its drafts must not vanish under it.
        if (await db.FindUnfinishedFilingAsync(key, cancellationToken) is not null)
        {
            return TaxFilingRequestErrors.Running;
        }

        var rows = await db.ListDiscardableAsync(key, cancellationToken);

        return rows.Count == 0
            ? Result.Deleted
            : await discarder.DiscardAsync(key, rows, actor.Value, cancellationToken);
    }
}
