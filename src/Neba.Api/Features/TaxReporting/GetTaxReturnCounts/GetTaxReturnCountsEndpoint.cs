using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetTaxReturnCounts;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxReturnCounts;

internal sealed class GetTaxReturnCountsEndpoint(IQueryHandler<GetTaxReturnCountsQuery, TaxReturnCountsDto> queryHandler)
    : Endpoint<GetTaxReturnCountsRequest, TaxReturnCountsResponse>
{
    public override void Configure()
    {
        Get("{year}/forms/{form}/returns/counts");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetTaxReturnCountsRequest>>();

        Description(description => description
            .WithName("GetTaxReturnCounts")
            .WithTags("Admin")
            .Produces<TaxReturnCountsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetTaxReturnCountsRequest req, CancellationToken ct)
    {
        var dto = await queryHandler.HandleAsync(new GetTaxReturnCountsQuery(TaxForm.FromName(req.Form), req.Year), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new TaxReturnCountsResponse
        {
            RejectedCount = dto.Rejected,
            ErrorCount = dto.Error,
            ChangedCount = dto.Changed,
        }, ct);
    }
}
