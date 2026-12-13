using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetTaxProfileCounts;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxProfileCounts;

internal sealed class GetTaxProfileCountsEndpoint(
    IQueryHandler<GetTaxProfileCountsQuery, int> queryHandler)
    : EndpointWithoutRequest<TaxProfileCountsResponse>
{
    public override void Configure()
    {
        Get("counts");
        Group<TaxProfilesEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxProfiles")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("GetTaxProfileCounts")
            .WithTags("Admin")
            .Produces<TaxProfileCountsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var differs = await queryHandler.HandleAsync(new GetTaxProfileCountsQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new TaxProfileCountsResponse { DiffersFromSoftwareCount = differs }, ct);
    }
}
