using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.DeleteFine;

internal sealed class DeleteFineCommandHandler(
    AppDbContext appDbContext,
    ILogger<DeleteFineCommandHandler> logger)
    : ICommandHandler<DeleteFineCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(
        DeleteFineCommand command, CancellationToken cancellationToken)
    {
        var fine = await appDbContext.BowlerFines.SingleOrDefaultAsync(f => f.Id == command.FineId, cancellationToken);
        if (fine is null)
        {
            return Result.Deleted;
        }

        if (fine.Version != command.Version)
        {
            return BowlerFineErrors.ConcurrentChange;
        }

        var canDelete = fine.EnsureCanDelete();
        if (canDelete.IsError)
        {
            return canDelete.Errors;
        }

        appDbContext.BowlerFines.Remove(fine);

        var saved = await appDbContext.SaveFineChangesAsync(BowlerFineErrors.ConcurrentChange, logger, cancellationToken);
        return saved.IsError ? saved.Errors : Result.Deleted;
    }
}