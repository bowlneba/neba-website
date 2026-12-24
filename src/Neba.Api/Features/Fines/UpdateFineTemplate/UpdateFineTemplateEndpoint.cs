using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Fines.UpdateFineTemplate;
using Neba.Api.Features.Fines.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.UpdateFineTemplate;

internal sealed class UpdateFineTemplateEndpoint(Messaging.ICommandHandler<UpdateFineTemplateCommand, Updated> commandHandler)
    : Endpoint<UpdateFineTemplateRequest>
{
    public override void Configure()
    {
        Put("{fineTemplateId}");
        Group<FineTemplatesEndpointGroup>();

        Options(options => options
            .WithVersionSet("FineTemplates")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditFineTemplates.PolicyName);
        PreProcessor<NoStorePreProcessor<UpdateFineTemplateRequest>>();

        Description(description => description
            .WithName("UpdateFineTemplate")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(UpdateFineTemplateRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new UpdateFineTemplateCommand
            {
                FineTemplateId = new FineTemplateId(req.FineTemplateId),
                Version = req.Version,
                Name = req.FineTemplate.Name,
                Description = req.FineTemplate.Description,
                DefaultAmount = req.FineTemplate.DefaultAmount,
                IsRetired = req.IsRetired
            },
            ct);

        if (result.IsError)
        {
            await FineResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}