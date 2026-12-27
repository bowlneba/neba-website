using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.ListSquadScores;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.RateLimiting;

namespace Neba.Api.Features.Tournaments.ListSquadScores;

internal sealed class ListSquadScoresEndpoint(
    IQueryHandler<ListSquadScoresQuery, ErrorOr<SquadScoresDto>> queryHandler)
    : Endpoint<ListSquadScoresRequest, SquadScoresResponse>
{
    public override void Configure()
    {
        Get("{id}/squad-scores");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

        AllowAnonymous();

        Description(description => description
            .WithName("ListSquadScores")
            .WithTags("Public")
            .Produces<SquadScoresResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(ListSquadScoresRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListSquadScoresQuery { Id = new TournamentId(req.TournamentId) },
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
            new SquadScoresResponse
            {
                Squads = [.. result.Value.Squads.Select(squad => new SquadStandingsResponse
                {
                    SquadId = squad.SquadId.Value.ToString(),
                    StartsAt = squad.StartsAt,
                    GamesPerSquad = squad.GamesPerSquad,
                    Entries = squad.Entries,
                    Spots = squad.Spots,
                    Advancing = squad.Advancing,
                    CutScore = squad.CutScore,
                    Finished = [.. squad.Finished.Select(ToResponse)],
                    DidNotFinish = [.. squad.DidNotFinish.Select(ToResponse)]
                })]
            },
            ct);
    }

    private static SquadScoreRowResponse ToResponse(SquadScoreRowDto row)
        => new()
        {
            BowlerName = row.BowlerName,
            SideCutAbbreviation = row.SideCutAbbreviation,
            SideCutName = row.SideCutName,
            SideCutColor = row.SideCutColor,
            Games = row.Games,
            Total = row.Total,
            Advances = row.Advances,
            AdvancedInSquadId = row.AdvancedInSquadId?.Value.ToString()
        };
}