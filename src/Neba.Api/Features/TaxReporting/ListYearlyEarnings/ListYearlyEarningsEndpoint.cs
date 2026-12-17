using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.ListYearlyEarnings;

internal sealed class ListYearlyEarningsEndpoint(
    IQueryHandler<ListYearlyEarningsQuery, PagedResult<YearlyEarningsListItemDto>> queryHandler)
    : Endpoint<ListYearlyEarningsRequest, PaginationResponse<YearlyEarningsListItemResponse>>
{
    public override void Configure()
    {
        Get("{year}/earnings");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<ListYearlyEarningsRequest>>();

        Description(description => description
            .WithName("ListYearlyEarnings")
            .WithTags("Admin")
            .Produces<PaginationResponse<YearlyEarningsListItemResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(ListYearlyEarningsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListYearlyEarningsQuery
            {
                Year = req.Year,
                Filter = YearlyEarningsFilter.FromName(req.Filter),
                TinStatus = req.TinStatus,
                Page = req.Page,
                PageSize = req.PageSize
            }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new PaginationResponse<YearlyEarningsListItemResponse>
        {
            Items = [.. result.Items.Select(item => new YearlyEarningsListItemResponse
            {
                BowlerId = item.BowlerId.Value.ToString(),
                BowlerName = item.Name.ToLegalName(),
                Total = item.Total,
                TournamentPrizeMoney = item.TournamentPrizeMoney,
                SeriesPayouts = item.SeriesPayouts,
                IsAtOrOverThreshold = item.IsAtOrOverThreshold,
                HasSsnOnFile = item.HasSsnOnFile,
                LeftOutReasons = item.LeftOutReasons,
                TinStatus = item.TinStatus,
                DiffersFromSoftware = item.DiffersFromSoftware,
                IsEighteenOrUnder = item.IsEighteenOrUnder
            })],
            TotalItems = result.TotalItems,
            PageNumber = req.Page,
            PageSize = req.PageSize
        }, ct);
    }
}