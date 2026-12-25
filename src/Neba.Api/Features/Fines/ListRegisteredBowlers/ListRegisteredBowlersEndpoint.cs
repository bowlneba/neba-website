using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines.ListRegisteredBowlers;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.ListRegisteredBowlers;

internal sealed class ListRegisteredBowlersEndpoint(Messaging.IQueryHandler<ListRegisteredBowlersQuery, ErrorOr<IReadOnlyCollection<RegisteredBowlerDto>>> queryHandler)
    : Endpoint<ListRegisteredBowlersRequest, CollectionResponse<RegisteredBowlerResponse>>
{
    public override void Configure()
    {
        Get("{tournamentId}/registered-bowlers");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.GiveFines.PolicyName);
        PreProcessor<NoStorePreProcessor<ListRegisteredBowlersRequest>>();

        Description(description => description
            .WithName("ListRegisteredBowlers")
            .WithTags("Admin")
            .Produces<CollectionResponse<RegisteredBowlerResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(ListRegisteredBowlersRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListRegisteredBowlersQuery { TournamentId = new TournamentId(req.TournamentId) }, ct);

        if (result.IsError)
        {
            await FineResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new CollectionResponse<RegisteredBowlerResponse>
            {
                Items = [.. result.Value.Select(bowler => new RegisteredBowlerResponse
                {
                    BowlerId = bowler.Id.Value.ToString(),
                    BowlerName = bowler.Name.ToListName(),
                    UsbcId = bowler.UsbcId
                })]
            },
            ct);
    }
}