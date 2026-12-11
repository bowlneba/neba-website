using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Memberships.ListNonRenewals;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Memberships.ListNonRenewals;

internal sealed class ListNonRenewalsEndpoint(
    IQueryHandler<ListNonRenewalsQuery, PagedResult<NonRenewalDto>> queryHandler)
    : Endpoint<ListNonRenewalsRequest, PaginationResponse<NonRenewalResponse>>
{
    public override void Configure()
    {
        Get("{year}/non-renewals");
        Group<MembershipYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Memberships")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewMemberships.PolicyName);
        PreProcessor<NoStorePreProcessor<ListNonRenewalsRequest>>();

        Description(description => description
            .WithName("ListNonRenewals")
            .WithTags("Admin")
            .Produces<PaginationResponse<NonRenewalResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(ListNonRenewalsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListNonRenewalsQuery { Year = req.Year, Page = req.Page, PageSize = req.PageSize }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new PaginationResponse<NonRenewalResponse>
        {
            Items = [.. result.Items.Select(item => new NonRenewalResponse
            {
                BowlerId = item.BowlerId.Value.ToString(),
                BowlerName = item.Name.ToListName(),
                Tournaments = item.Tournaments
            })],
            TotalItems = result.TotalItems,
            PageNumber = req.Page,
            PageSize = req.PageSize
        }, ct);
    }
}
