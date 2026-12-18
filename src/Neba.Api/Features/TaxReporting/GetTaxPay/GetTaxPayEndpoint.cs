using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxPay;

internal sealed class GetTaxPayEndpoint(
    IQueryHandler<GetTaxPayQuery, TaxPayDto> queryHandler)
    : Endpoint<GetTaxPayRequest, TaxPayResponse>
{
    public override void Configure()
    {
        Get("{year}/pay");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetTaxPayRequest>>();

        Description(description => description
            .WithName("GetTaxPay")
            .WithTags("Admin")
            .Produces<TaxPayResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(GetTaxPayRequest req, CancellationToken ct)
    {
        var dto = await queryHandler.HandleAsync(new GetTaxPayQuery { Year = req.Year }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new TaxPayResponse
        {
            Year = dto.Year,
            Threshold = dto.Threshold,
            IsComplete = dto.Completion is not null,
            CompletedByName = dto.Completion?.CompletedByName,
            CompletedAtUtc = dto.Completion?.CompletedAtUtc,
            HasMarkedAmounts = dto.HasMarkedAmounts,
            Amounts = [.. dto.Amounts.Select(amount => new TaxPayAmountResponse
            {
                BowlerId = amount.BowlerId.Value.ToString(),
                BowlerName = amount.BowlerName,
                Amount = amount.Amount,
                EntryCountWhenSet = amount.EntryCountWhenSet,
                IsCountChanged = amount.IsCountChanged,
                EnteredByName = amount.EnteredByName,
                EnteredAtUtc = amount.EnteredAtUtc,
                Version = amount.Version,
                CanBeChosen = amount.CanBeChosen,
                ReturnStatus = amount.ReturnStatus,
                NeedsCorrection = amount.NeedsCorrection
            })]
        }, ct);
    }
}
