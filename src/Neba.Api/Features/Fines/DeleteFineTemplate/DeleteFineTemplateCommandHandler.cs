using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.DeleteFineTemplate;

internal sealed class DeleteFineTemplateCommandHandler(
    AppDbContext appDbContext,
    ILogger<DeleteFineTemplateCommandHandler> logger)
    : ICommandHandler<DeleteFineTemplateCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(
        DeleteFineTemplateCommand command, CancellationToken cancellationToken)
    {
        var template = await appDbContext.FineTemplates
            .SingleOrDefaultAsync(t => t.Id == command.FineTemplateId, cancellationToken);

        if (template is null)
        {
            return Result.Deleted;
        }

        var canDelete = FineTemplate.EnsureCanDelete(
            await appDbContext.BowlerFines.AnyAsync(
                fine => fine.FineTemplateId == command.FineTemplateId, cancellationToken));
        if (canDelete.IsError)
        {
            return canDelete.Errors;
        }

        appDbContext.FineTemplates.Remove(template);

        try
        {
            var saved = await appDbContext.SaveFineChangesAsync(
                FineTemplateErrors.ConcurrentChange, logger, cancellationToken);

            return saved.IsError ? saved.Errors : Result.Deleted;
        }
        catch (ReferenceConstraintException exception)
        {
            // Someone gave the fine after the check above.
            logger.LogFineTemplateGivenDuringDelete(exception, command.FineTemplateId);
            return FineTemplateErrors.HasBeenGiven;
        }
    }
}

internal static partial class DeleteFineTemplateLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Fine template {FineTemplateId} was given while it was being deleted.")]
    public static partial void LogFineTemplateGivenDuringDelete(
        this ILogger<DeleteFineTemplateCommandHandler> logger, Exception exception, FineTemplateId fineTemplateId);
}