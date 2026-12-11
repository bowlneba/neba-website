using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Memberships.ListMembershipYears;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Memberships.ListMembershipYears;

internal sealed class ListMembershipYearsEndpoint(
    IQueryHandler<ListMembershipYearsQuery, IReadOnlyCollection<MembershipYearDto>> queryHandler)
    : EndpointWithoutRequest<CollectionResponse<MembershipYearResponse>>
{
    public override void Configure()
    {
        Get(string.Empty);
        Group<MembershipYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Memberships")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewMemberships.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("ListMembershipYears")
            .WithTags("Admin")
            .Produces<CollectionResponse<MembershipYearResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var years = await queryHandler.HandleAsync(new ListMembershipYearsQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new CollectionResponse<MembershipYearResponse>
        {
            Items = [.. years.Select(year => new MembershipYearResponse
            {
                Year = year.Year,
                IsCurrent = year.IsCurrent,
                HasSeasonStatistics = year.HasSeasonStatistics
            })]
        }, ct);
    }
}
