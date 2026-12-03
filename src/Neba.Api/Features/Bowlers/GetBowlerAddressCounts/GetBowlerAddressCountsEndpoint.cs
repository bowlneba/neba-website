using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

internal sealed class GetBowlerAddressCountsEndpoint(
    IQueryHandler<GetBowlerAddressCountsQuery, BowlerAddressCountsDto> queryHandler)
    : EndpointWithoutRequest<BowlerAddressCountsResponse>
{
    public override void Configure()
    {
        Get("addresses/counts");
        Group<BowlersEndpointGroup>();

        Options(options => options
            .WithVersionSet("Bowlers")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewBowlerAddresses.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("GetBowlerAddressCounts")
            .WithTags("Admin")
            .Produces<BowlerAddressCountsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var counts = await queryHandler.HandleAsync(new GetBowlerAddressCountsQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new BowlerAddressCountsResponse
        {
            Unverified = counts.Unverified,
            NoAddress = counts.NoAddress,
            CannotBeVerified = counts.CannotBeVerified,
            NotSent = counts.NotSent,
            Verified = counts.Verified,
            All = counts.All
        }, ct);
    }
}
