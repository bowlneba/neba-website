using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

internal sealed class GetTaxYearReadinessEndpoint(
    IQueryHandler<GetTaxYearReadinessQuery, TaxYearReadinessDto> queryHandler)
    : Endpoint<GetTaxYearReadinessRequest, TaxYearReadinessResponse>
{
    public override void Configure()
    {
        Get("{year}/readiness");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetTaxYearReadinessRequest>>();

        Description(description => description
            .WithName("GetTaxYearReadiness")
            .WithTags("Admin")
            .Produces<TaxYearReadinessResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetTaxYearReadinessRequest req, CancellationToken ct)
    {
        var dto = await queryHandler.HandleAsync(new GetTaxYearReadinessQuery { Year = req.Year }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new TaxYearReadinessResponse
        {
            Year = dto.Year,
            IsReady = dto.IsReady,
            Checks = [.. dto.Checks.Select(check => new ReadinessCheckResponse
            {
                Kind = check.Kind,
                Severity = check.IsWarning ? ReadinessSeverityValues.Warning : ReadinessSeverityValues.Blocking,
                Message = check.Message,
                SubjectId = check.SubjectId,
                SubjectName = check.SubjectName,
                Details = [.. check.Details.Select(detail => new ReadinessDetailResponse
                {
                    LegacyBowlerId = detail.LegacyBowlerId,
                    BowlerId = detail.BowlerId?.Value.ToString(),
                    BowlerName = detail.BowlerName,
                    Step = detail.Step,
                    Reason = detail.Reason,
                    RowCount = detail.RowCount,
                    Date = detail.Date,
                    Amount = detail.Amount
                })]
            })]
        }, ct);
    }
}
