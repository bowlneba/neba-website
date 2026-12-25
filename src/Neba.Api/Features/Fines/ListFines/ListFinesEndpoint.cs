using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.ListFines;

internal sealed class ListFinesEndpoint(Messaging.IQueryHandler<ListFinesQuery, PagedResult<BowlerFineDto>> queryHandler)
    : Endpoint<ListFinesRequest, PaginationResponse<BowlerFineResponse>>
{
    public override void Configure()
    {
        Get(string.Empty);
        Group<FinesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Fines")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewFines.PolicyName);
        PreProcessor<NoStorePreProcessor<ListFinesRequest>>();

        Description(description => description
            .WithName("ListFines")
            .WithTags("Admin")
            .Produces<PaginationResponse<BowlerFineResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(ListFinesRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListFinesQuery
            {
                Year = req.Year,
                Status = req.Status is null ? null : FineStatus.FromName(req.Status),
                Page = req.Page,
                PageSize = req.PageSize
            },
            ct);

        // Stryker disable once Statement
        await Send.OkAsync(
            new PaginationResponse<BowlerFineResponse>
            {
                Items = [.. result.Items.Select(fine => fine.ToResponse())],
                TotalItems = result.TotalItems,
                PageNumber = req.Page,
                PageSize = req.PageSize
            },
            ct);
    }
}