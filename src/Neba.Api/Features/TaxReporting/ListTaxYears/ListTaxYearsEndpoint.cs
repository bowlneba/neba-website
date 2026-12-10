using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.ListTaxYears;

internal sealed class ListTaxYearsEndpoint(
    IQueryHandler<ListTaxYearsQuery, IReadOnlyCollection<TaxYearDto>> queryHandler)
    : EndpointWithoutRequest<CollectionResponse<TaxYearResponse>>
{
    public override void Configure()
    {
        Get(string.Empty);
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("ListTaxYears")
            .WithTags("Admin")
            .Produces<CollectionResponse<TaxYearResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var years = await queryHandler.HandleAsync(new ListTaxYearsQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new CollectionResponse<TaxYearResponse>
        {
            Items = [.. years.Select(year => new TaxYearResponse
            {
                Year = year.Year,
                ThresholdAmount = year.ThresholdAmount,
                IsCurrent = year.IsCurrent
            })]
        }, ct);
    }
}
