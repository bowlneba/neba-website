using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxFiling;

internal sealed class GetTaxFilingEndpoint(IQueryHandler<GetTaxFilingQuery, ErrorOr<TaxFilingDto>> queryHandler)
    : Endpoint<GetTaxFilingRequest, TaxFilingResponse>
{
    public override void Configure()
    {
        Get("{id}");
        Group<TaxFilingsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxFilings")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetTaxFilingRequest>>();

        Description(description => description
            .WithName("GetTaxFiling")
            .WithTags("Admin")
            .Produces<TaxFilingResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetTaxFilingRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(new GetTaxFilingQuery(new TaxFilingId(req.Id)), ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new TaxFilingResponse
        {
            FilingId = dto.Id.Value.ToString(),
            Kind = dto.Kind,
            State = dto.State,
            FailureCode = dto.FailureCode,
            ReturnCount = dto.ReturnCount,
            Returns = [.. dto.Returns.Select(row => new TaxFilingResultResponse
            {
                ReturnId = row.Id.Value.ToString(),
                BowlerId = row.BowlerId.Value.ToString(),
                BowlerName = row.BowlerName,
                Status = row.Status,
                ErrorCode = row.ErrorCode,
                ErrorField = row.ErrorField,
            })],
        }, ct);
    }
}
