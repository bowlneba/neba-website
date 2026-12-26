using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Tournaments.GetTournamentSideCuts;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.GetTournamentSideCuts;

internal sealed class GetTournamentSideCutsEndpoint(
    IQueryHandler<GetTournamentSideCutsQuery, ErrorOr<TournamentSideCutsDto>> queryHandler)
    : Endpoint<GetTournamentSideCutsRequest, CollectionResponse<TournamentSideCutResponse>>
{
    public override void Configure()
    {
        Get("{id}/side-cuts");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.SetSideCuts.PolicyName);
        PreProcessor<NoStorePreProcessor<GetTournamentSideCutsRequest>>();

        Description(description => description
            .WithName("GetTournamentSideCuts")
            .WithTags("Admin")
            .Produces<CollectionResponse<TournamentSideCutResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetTournamentSideCutsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetTournamentSideCutsQuery { TournamentId = new TournamentId(req.Id) }, ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new CollectionResponse<TournamentSideCutResponse>
            {
                Items =
                [
                    .. result.Value.SideCuts.Select(sideCut => new TournamentSideCutResponse
                    {
                        SideCutId = sideCut.SideCutId.Value.ToString(),
                        Name = sideCut.Name,
                        Priority = sideCut.Priority,
                        Ratio = sideCut.Ratio
                    })
                ]
            },
            ct);
    }
}