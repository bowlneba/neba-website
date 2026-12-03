using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsEndpoint(
    IQueryHandler<ListBowlingCenterRecordsQuery, PagedResult<BowlingCenterRecordSummaryDto>> queryHandler)
    : Endpoint<ListBowlingCenterRecordsRequest, PaginationResponse<BowlingCenterRecordSummaryResponse>>
{
    public override void Configure()
    {
        Get("records");
        Group<BowlingCentersEndpointGroup>();

        Options(options => options
            .WithVersionSet("BowlingCenters")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewBowlingCenters.PolicyName);
        PreProcessor<NoStorePreProcessor<ListBowlingCenterRecordsRequest>>();

        Description(description => description
            .WithName("ListBowlingCenterRecords")
            .WithTags("Admin")
            .Produces<PaginationResponse<BowlingCenterRecordSummaryResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(ListBowlingCenterRecordsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListBowlingCenterRecordsQuery { Search = req.Search, Page = req.Page, PageSize = req.PageSize }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new PaginationResponse<BowlingCenterRecordSummaryResponse>
        {
            Items = [.. result.Items.Select(item => new BowlingCenterRecordSummaryResponse
            {
                CertificationNumber = item.CertificationNumber,
                Name = item.Name,
                City = item.City,
                Region = item.Region,
                Status = item.Status
            })],
            TotalItems = result.TotalItems,
            PageNumber = req.Page,
            PageSize = req.PageSize
        }, ct);
    }
}
