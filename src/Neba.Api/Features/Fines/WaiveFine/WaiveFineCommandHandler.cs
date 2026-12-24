using ErrorOr;
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.WaiveFine;

internal sealed class WaiveFineCommandHandler(
    AppDbContext appDbContext,
    ILogger<WaiveFineCommandHandler> logger)
    : ICommandHandler<WaiveFineCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        WaiveFineCommand command, CancellationToken cancellationToken)
    {
        var fine = await appDbContext.BowlerFines.SingleOrDefaultAsync(f => f.Id == command.FineId, cancellationToken);
        if (fine is null)
        {
            return BowlerFineErrors.NotFound(command.FineId);
        }

        if (fine.Version != command.Version)
        {
            return BowlerFineErrors.ConcurrentChange;
        }

        var changed = fine.Waive(command.Reason);

        if (changed.IsError)
        {
            return changed.Errors;
        }

        var saved = await appDbContext.SaveFineChangesAsync(BowlerFineErrors.ConcurrentChange, logger, cancellationToken);
        return saved.IsError ? saved.Errors : Result.Updated;
    }
}
