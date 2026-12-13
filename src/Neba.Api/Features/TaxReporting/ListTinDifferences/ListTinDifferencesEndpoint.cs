using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting.ListTinDifferences;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.ListTinDifferences;

internal sealed class ListTinDifferencesEndpoint(
    IQueryHandler<ListTinDifferencesQuery, IReadOnlyCollection<TinDifferenceDto>> queryHandler)
    : EndpointWithoutRequest<CollectionResponse<TinDifferenceResponse>>
{
    public override void Configure()
    {
        Get("differences");
        Group<TaxProfilesEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxProfiles")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("ListTinDifferences")
            .WithTags("Admin")
            .Produces<CollectionResponse<TinDifferenceResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var differences = await queryHandler.HandleAsync(new ListTinDifferencesQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new CollectionResponse<TinDifferenceResponse>
        {
            Items = [.. differences.Select(difference => new TinDifferenceResponse
            {
                BowlerId = difference.BowlerId.Value.ToString(),
                BowlerName = difference.Name.ToListName(),
                Status = difference.Status,
                Fields = difference.Fields
            })]
        }, ct);
    }
}
