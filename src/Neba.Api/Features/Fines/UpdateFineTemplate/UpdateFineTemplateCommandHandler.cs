using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.UpdateFineTemplate;

internal sealed class UpdateFineTemplateCommandHandler(
    AppDbContext appDbContext,
    ILogger<UpdateFineTemplateCommandHandler> logger)
    : ICommandHandler<UpdateFineTemplateCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        UpdateFineTemplateCommand command, CancellationToken cancellationToken)
    {
        var template = await appDbContext.FineTemplates
            .SingleOrDefaultAsync(t => t.Id == command.FineTemplateId, cancellationToken);

        if (template is null)
        {
            return FineTemplateErrors.NotFound(command.FineTemplateId);
        }

        if (template.Version != command.Version)
        {
            return FineTemplateErrors.ConcurrentChange;
        }

        var updated = template.Update(command.Name, command.Description, command.DefaultAmount, command.IsRetired);
        if (updated.IsError)
        {
            return updated.Errors;
        }

        try
        {
            var saved = await appDbContext.SaveFineChangesAsync(
                FineTemplateErrors.ConcurrentChange, logger, cancellationToken);

            return saved.IsError ? saved.Errors : Result.Updated;
        }
        catch (UniqueConstraintException exception)
        {
            logger.LogFineTemplateNameTaken(exception);
            return FineTemplateErrors.NameTaken;
        }
    }
}