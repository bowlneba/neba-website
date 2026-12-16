using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

internal sealed class GetYearlyEarningsCountsEndpoint(
    IQueryHandler<GetYearlyEarningsCountsQuery, YearlyEarningsCountsDto> queryHandler)
    : Endpoint<GetYearlyEarningsCountsRequest, YearlyEarningsCountsResponse>
{
    public override void Configure()
    {
        Get("{year}/earnings/counts");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetYearlyEarningsCountsRequest>>();

        Description(description => description
            .WithName("GetYearlyEarningsCounts")
            .WithTags("Admin")
            .Produces<YearlyEarningsCountsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetYearlyEarningsCountsRequest req, CancellationToken ct)
    {
        var dto = await queryHandler.HandleAsync(new GetYearlyEarningsCountsQuery { Year = req.Year }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new YearlyEarningsCountsResponse
        {
            Year = dto.Year,
            EarnerCount = dto.EarnerCount,
            AtOrOverCount = dto.AtOrOverCount,
            AtOrOverWithoutSsnCount = dto.AtOrOverWithoutSsnCount,
            LeftOutCount = dto.LeftOutCount,
            TinCheckableCount = dto.TinCheckableCount
        }, ct);
    }
}