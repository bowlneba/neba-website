using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxYear;

internal sealed class GetTaxYearEndpoint(
    IQueryHandler<GetTaxYearQuery, TaxYearDetailDto> queryHandler)
    : Endpoint<GetTaxYearRequest, TaxYearDetailResponse>
{
    public override void Configure()
    {
        Get("{year}");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetTaxYearRequest>>();

        Description(description => description
            .WithName("GetTaxYear")
            .WithTags("Admin")
            .Produces<TaxYearDetailResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetTaxYearRequest req, CancellationToken ct)
    {
        var dto = await queryHandler.HandleAsync(new GetTaxYearQuery { Year = req.Year }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new TaxYearDetailResponse
        {
            Year = dto.Year,
            ThresholdAmount = dto.ThresholdAmount,
            IsCurrent = dto.IsCurrent,
            EarnerCount = dto.EarnerCount,
            AtOrOverCount = dto.AtOrOverCount,
            AtOrOverWithoutSsnCount = dto.AtOrOverWithoutSsnCount,
            LeftOutCount = dto.LeftOutCount,
            TotalEarnings = dto.TotalEarnings
        }, ct);
    }
}
