using Asp.Versioning;
using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Fines.CreateFineTemplate;
using Neba.Api.Features.Fines.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.CreateFineTemplate;

internal sealed class CreateFineTemplateEndpoint(Messaging.ICommandHandler<CreateFineTemplateCommand, FineTemplateId> commandHandler)
    : Endpoint<CreateFineTemplateRequest, CreatedFineTemplateResponse>
{
    public override void Configure()
    {
        Post(string.Empty);
        Group<FineTemplatesEndpointGroup>();

        Options(options => options
            .WithVersionSet("FineTemplates")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.CreateFineTemplates.PolicyName);
        PreProcessor<NoStorePreProcessor<CreateFineTemplateRequest>>();

        Description(description => description
            .WithName("CreateFineTemplate")
            .WithTags("Admin")
            .Produces<CreatedFineTemplateResponse>(StatusCodes.Status201Created)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(CreateFineTemplateRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new CreateFineTemplateCommand
            {
                Name = req.FineTemplate.Name,
                Description = req.FineTemplate.Description,
                DefaultAmount = req.FineTemplate.DefaultAmount
            },
            ct);

        if (result.IsError)
        {
            await FineResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // No single-fine GET exists, so 201 carries the ID and no Location, as CreateUserEndpoint does.
        // Stryker disable once Statement
        await Send.ResponseAsync(
            new CreatedFineTemplateResponse { Id = result.Value.Value.ToString() }, StatusCodes.Status201Created, ct);
    }
}
