using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Tournaments.ListSquads;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.RateLimiting;

namespace Neba.Api.Features.Tournaments.ListSquads;

internal sealed class ListSquadsEndpoint(
    IQueryHandler<ListSquadsQuery, ErrorOr<IReadOnlyCollection<SquadDto>>> queryHandler)
    : Endpoint<ListSquadsRequest, CollectionResponse<SquadResponse>>
{
    public override void Configure()
    {
        Get("{id}/squads");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

        AllowAnonymous();

        Description(description => description
            .WithName("ListSquads")
            .WithTags("Public")
            .Produces<CollectionResponse<SquadResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(ListSquadsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListSquadsQuery { Id = new TournamentId(req.TournamentId) },
            ct);

        if (result.IsError)
        {
            foreach (var error in result.Errors)
            {
                AddError(error.Description, error.Code);
            }

            await Send.ErrorsAsync(
                result.FirstError.Type == ErrorType.NotFound
                    ? StatusCodes.Status404NotFound
                    : StatusCodes.Status500InternalServerError,
                ct);

            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new CollectionResponse<SquadResponse>
            {
                Items = [.. result.Value.Select(squad => new SquadResponse
                {
                    SquadId = squad.Id.Value.ToString(),
                    StartsAt = squad.StartsAt
                })]
            },
            ct);
    }
}
