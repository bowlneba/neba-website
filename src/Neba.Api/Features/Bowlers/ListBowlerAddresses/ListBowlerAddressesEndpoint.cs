using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesEndpoint(
    IQueryHandler<ListBowlerAddressesQuery, PagedResult<BowlerAddressListItemDto>> queryHandler)
    : Endpoint<ListBowlerAddressesRequest, PaginationResponse<BowlerAddressListItemResponse>>
{
    public override void Configure()
    {
        Get("addresses");
        Group<BowlersEndpointGroup>();

        Options(options => options
            .WithVersionSet("Bowlers")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewBowlerAddresses.PolicyName);
        PreProcessor<NoStorePreProcessor<ListBowlerAddressesRequest>>();

        Description(description => description
            .WithName("ListBowlerAddresses")
            .WithTags("Admin")
            .Produces<PaginationResponse<BowlerAddressListItemResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(ListBowlerAddressesRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListBowlerAddressesQuery
            {
                Filter = BowlerAddressFilter.FromName(req.Filter),
                Search = req.Search,
                Page = req.Page,
                PageSize = req.PageSize
            }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new PaginationResponse<BowlerAddressListItemResponse>
        {
            Items = [.. result.Items.Select(item => new BowlerAddressListItemResponse
            {
                BowlerId = item.Id.Value.ToString(),
                BowlerName = item.Name.ToListName(),
                UsbcId = item.UsbcId,
                City = item.City,
                Region = item.Region,
                SoftwareSendStatus = item.SoftwareSendStatus,
                SoftwareSendStatusAt = item.SoftwareSendStatusAt,
                IsNotSent = item.IsNotSent
            })],
            TotalItems = result.TotalItems,
            PageNumber = req.Page,
            PageSize = req.PageSize
        }, ct);
    }
}
