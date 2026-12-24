using Asp.Versioning;
using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Fines.GetFineCounts;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.GetFineCounts;

internal sealed class GetFineCountsEndpoint(Messaging.IQueryHandler<GetFineCountsQuery, FineCountsDto> queryHandler)
    : EndpointWithoutRequest<FineCountsResponse>
{
    public override void Configure()
    {
        Get("counts");
        Group<FinesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Fines")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewFines.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("GetFineCounts")
            .WithTags("Admin")
            .Produces<FineCountsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var counts = await queryHandler.HandleAsync(new GetFineCountsQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new FineCountsResponse { Unpaid = counts.Unpaid }, ct);
    }
}
