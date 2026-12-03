using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.ReferenceData;
using Neba.Api.Messaging;

namespace Neba.Api.ReferenceData.ListCanadianProvinces;

internal sealed class ListCanadianProvincesEndpoint(
    IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>> queryHandler)
    : EndpointWithoutRequest<CollectionResponse<CanadianProvinceResponse>>
{
    private readonly IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>> _queryHandler = queryHandler;

    public override void Configure()
    {
        Get("canadian-provinces");
        Group<ReferenceDataEndpointGroup>();

        Options(options => options
            .WithVersionSet("ReferenceData")
            .MapToApiVersion(new ApiVersion(1, 0)));

        AllowAnonymous();

        Description(description => description
            .WithName("ListCanadianProvinces")
            .WithTags("Public")
            .Produces<CollectionResponse<CanadianProvinceResponse>>(StatusCodes.Status200OK));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await _queryHandler.HandleAsync(new ListCanadianProvincesQuery(), ct);

        var response = new CollectionResponse<CanadianProvinceResponse>
        {
            Items = [.. result
                .Select(province => new CanadianProvinceResponse { Name = province.Name, Code = province.Code })],
        };

        await Send.OkAsync(response, ct);
    }
}
