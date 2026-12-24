using EntityFramework.Exceptions.Common;
using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.CreateFineTemplate;

internal sealed class CreateFineTemplateCommandHandler(
    AppDbContext appDbContext,
    ILogger<CreateFineTemplateCommandHandler> logger)
    : ICommandHandler<CreateFineTemplateCommand, FineTemplateId>
{
    public async Task<ErrorOr<FineTemplateId>> HandleAsync(
        CreateFineTemplateCommand command, CancellationToken cancellationToken)
    {
        var created = FineTemplate.Create(command.Name, command.Description, command.DefaultAmount);
        if (created.IsError)
        {
            return created.Errors;
        }

        appDbContext.FineTemplates.Add(created.Value);

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        // The name is the only thing a new row can clash on; the ID is new.
        catch (UniqueConstraintException exception)
        {
            logger.LogFineTemplateNameTaken(exception);
            return FineTemplateErrors.NameTaken;
        }

        return created.Value.Id;
    }
}
