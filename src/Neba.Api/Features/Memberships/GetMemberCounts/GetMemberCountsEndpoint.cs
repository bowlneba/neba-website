using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Memberships.GetMemberCounts;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Memberships.GetMemberCounts;

internal sealed class GetMemberCountsEndpoint(IQueryHandler<GetMemberCountsQuery, MemberCountsDto> queryHandler)
    : Endpoint<GetMemberCountsRequest, MemberCountsResponse>
{
    public override void Configure()
    {
        Get("{year}/member-counts");
        Group<MembershipYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Memberships")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewMemberships.PolicyName);
        PreProcessor<NoStorePreProcessor<GetMemberCountsRequest>>();

        Description(description => description
            .WithName("GetMemberCounts")
            .WithTags("Admin")
            .Produces<MemberCountsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetMemberCountsRequest req, CancellationToken ct)
    {
        var counts = await queryHandler.HandleAsync(
            new GetMemberCountsQuery { Year = req.Year, ExcludedTypes = req.ExcludeType }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new MemberCountsResponse
        {
            AsOf = counts.AsOf,
            Total = counts.Total,
            PriorTotalAtSameDate = counts.PriorTotalAtSameDate,
            Months = [.. counts.Months.Select(month => new MemberMonthResponse
            {
                MonthEnd = month.MonthEnd,
                Count = month.Count,
                PriorCount = month.PriorCount
            })],
            States = [.. counts.States.Select(state => new MemberStateResponse
            {
                State = state.State,
                Count = state.Count
            })]
        }, ct);
    }
}
