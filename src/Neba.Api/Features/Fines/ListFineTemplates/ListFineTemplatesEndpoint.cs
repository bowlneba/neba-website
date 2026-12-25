using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines.ListFineTemplates;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.ListFineTemplates;

internal sealed class ListFineTemplatesEndpoint(Messaging.IQueryHandler<ListFineTemplatesQuery, IReadOnlyCollection<FineTemplateDto>> queryHandler)
    : EndpointWithoutRequest<CollectionResponse<FineTemplateResponse>>
{
    public override void Configure()
    {
        Get(string.Empty);
        Group<FineTemplatesEndpointGroup>();

        Options(options => options
            .WithVersionSet("FineTemplates")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewFines.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("ListFineTemplates")
            .WithTags("Admin")
            .Produces<CollectionResponse<FineTemplateResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var templates = await queryHandler.HandleAsync(new ListFineTemplatesQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(
            new CollectionResponse<FineTemplateResponse>
            {
                Items = [.. templates.Select(template => new FineTemplateResponse
                {
                    Id = template.Id.Value.ToString(),
                    Name = template.Name,
                    Description = template.Description,
                    DefaultAmount = template.DefaultAmount,
                    IsRetired = template.IsRetired,
                    HasBeenGiven = template.HasBeenGiven,
                    Version = template.Version
                })]
            },
            ct);
    }
}