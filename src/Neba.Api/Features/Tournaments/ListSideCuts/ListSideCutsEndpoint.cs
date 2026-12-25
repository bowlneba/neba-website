using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.SideCuts.ListSideCuts;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.ListSideCuts;

internal sealed class ListSideCutsEndpoint(IQueryHandler<ListSideCutsQuery, SideCutsDto> queryHandler)
    : EndpointWithoutRequest<ListSideCutsResponse>
{
    public override void Configure()
    {
        Get(string.Empty);
        Group<SideCutsEndpointGroup>();

        Options(options => options
            .WithVersionSet("SideCuts")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.SetSideCuts.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("ListSideCuts")
            .WithTags("Admin")
            .Produces<ListSideCutsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(new ListSideCutsQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(
            new ListSideCutsResponse
            {
                SideCuts =
                [
                    .. result.SideCuts.Select(sideCut => new SideCutResponse
                    {
                        Id = sideCut.Id.Value.ToString(),
                        Name = sideCut.Name,
                        Color = sideCut.Color,
                        DisplayOrder = sideCut.DisplayOrder
                    })
                ],
                Profiles =
                [
                    .. result.Profiles.Select(profile => new SideCutProfileResponse
                    {
                        Gender = profile.Gender?.Name,
                        MinimumAge = profile.MinimumAge,
                        MaximumAge = profile.MaximumAge,
                        SideCutIds = [.. profile.Fits.Select(id => id.Value.ToString())]
                    })
                ]
            },
            ct);
    }
}
