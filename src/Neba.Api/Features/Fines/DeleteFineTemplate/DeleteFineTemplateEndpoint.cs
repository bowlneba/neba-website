using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Fines.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.DeleteFineTemplate;

internal sealed class DeleteFineTemplateEndpoint(Messaging.ICommandHandler<DeleteFineTemplateCommand, Deleted> commandHandler)
    : Endpoint<DeleteFineTemplateRequest>
{
    public override void Configure()
    {
        Delete("{fineTemplateId}");
        Group<FineTemplatesEndpointGroup>();

        Options(options => options
            .WithVersionSet("FineTemplates")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.DeleteFineTemplates.PolicyName);
        PreProcessor<NoStorePreProcessor<DeleteFineTemplateRequest>>();

        Description(description => description
            .WithName("DeleteFineTemplate")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(DeleteFineTemplateRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new DeleteFineTemplateCommand { FineTemplateId = new FineTemplateId(req.FineTemplateId) }, ct);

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