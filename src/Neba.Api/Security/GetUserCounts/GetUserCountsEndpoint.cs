using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.GetUserCounts;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Security.GetUserCounts;

internal sealed class GetUserCountsEndpoint(IQueryHandler<GetUserCountsQuery, UserCountsDto> queryHandler)
    : EndpointWithoutRequest<UserCountsResponse>
{
    public override void Configure()
    {
        Get("users/counts");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.GetUsers.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("GetUserCounts")
            .WithTags("Admin")
            .Produces<UserCountsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var counts = await queryHandler.HandleAsync(new GetUserCountsQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new UserCountsResponse { InvitationsPending = counts.InvitationsPending }, ct);
    }
}
