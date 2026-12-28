using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.GetSquadScores;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.GetSquadScores;

internal sealed class GetSquadScoresEndpoint(
    IQueryHandler<GetSquadScoresQuery, ErrorOr<GetSquadScoresDto>> queryHandler)
    : Endpoint<GetSquadScoresRequest, GetSquadScoresResponse>
{
    public override void Configure()
    {
        Get("{id}/squads/{squadId}/scores");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewScores.PolicyName);
        PreProcessor<NoStorePreProcessor<GetSquadScoresRequest>>();

        Description(description => description
            .WithName("GetSquadScores")
            .WithTags("Admin")
            .Produces<GetSquadScoresResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(GetSquadScoresRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetSquadScoresQuery
            {
                TournamentId = new TournamentId(req.TournamentId),
                SquadId = new SquadId(req.SquadId)
            },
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
        await Send.OkAsync(new GetSquadScoresResponse { Standings = result.Value.Standings?.ToResponse() }, ct);
    }
}
