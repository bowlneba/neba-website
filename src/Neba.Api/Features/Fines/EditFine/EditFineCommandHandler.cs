using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.EditFine;

internal sealed class EditFineCommandHandler(
    AppDbContext appDbContext,
    ILogger<EditFineCommandHandler> logger)
    : ICommandHandler<EditFineCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        EditFineCommand command, CancellationToken cancellationToken)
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

        var template = await appDbContext.FineTemplates
            .AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == command.FineTemplateId, cancellationToken);
        if (template is null)
        {
            return BowlerFineErrors.TemplateNotFound;
        }

        // The foreign key guarantees the tournament.
        var given = await appDbContext.ReadFineTournamentAsync(fine.GivenTournamentId, cancellationToken);
        var changed = fine.Change(template, command.Amount, command.Note, given!, command.SquadId);

        if (changed.IsError)
        {
            return changed.Errors;
        }

        try
        {
            var saved = await appDbContext.SaveFineChangesAsync(BowlerFineErrors.ConcurrentChange, logger, cancellationToken);
            return saved.IsError ? saved.Errors : Result.Updated;
        }
        catch (ReferenceConstraintException exception)
        {
            // Staff deleted the fine from the list after the read above.
            logger.LogTemplateGoneDuringEdit(exception, command.FineTemplateId);
            return BowlerFineErrors.TemplateNotFound;
        }
    }
}

internal static partial class EditFineLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Fine template {FineTemplateId} was deleted while a fine was moved to it.")]
    public static partial void LogTemplateGoneDuringEdit(
        this ILogger<EditFineCommandHandler> logger, Exception exception, FineTemplateId fineTemplateId);
}