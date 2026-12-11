using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Memberships.GetFirstSeasonCounts;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Memberships.GetFirstSeasonCounts;

internal sealed class GetFirstSeasonCountsEndpoint(
    IQueryHandler<GetFirstSeasonCountsQuery, FirstSeasonCountsDto> queryHandler)
    : Endpoint<GetFirstSeasonCountsRequest, FirstSeasonCountsResponse>
{
    public override void Configure()
    {
        Get("{year}/first-season-counts");
        Group<MembershipYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Memberships")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewMemberships.PolicyName);
        PreProcessor<NoStorePreProcessor<GetFirstSeasonCountsRequest>>();

        Description(description => description
            .WithName("GetFirstSeasonCounts")
            .WithTags("Admin")
            .Produces<FirstSeasonCountsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetFirstSeasonCountsRequest req, CancellationToken ct)
    {
        var counts = await queryHandler.HandleAsync(new GetFirstSeasonCountsQuery { Year = req.Year }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new FirstSeasonCountsResponse
        {
            NewMembers = counts.NewMembers,
            BowledTwoOrMore = counts.BowledTwoOrMore
        }, ct);
    }
}
