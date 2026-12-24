using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.ListLaneAssignments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.RateLimiting;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed class ListLaneAssignmentsEndpoint(
    IQueryHandler<ListLaneAssignmentsQuery, ErrorOr<LaneAssignmentsDto>> queryHandler)
    : Endpoint<ListLaneAssignmentsRequest, LaneAssignmentsResponse>
{
    public override void Configure()
    {
        Get("{id}/lane-assignments");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

        AllowAnonymous();

        Description(description => description
            .WithName("ListLaneAssignments")
            .WithTags("Public")
            .Produces<LaneAssignmentsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(ListLaneAssignmentsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListLaneAssignmentsQuery { Id = new TournamentId(req.TournamentId) },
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
            new LaneAssignmentsResponse
            {
                HasEnded = result.Value.HasEnded,
                Squads = [.. result.Value.Squads.Select(squad => new SquadLaneAssignmentsResponse
                {
                    SquadId = squad.SquadId.Value.ToString(),
                    StartsAt = squad.StartsAt,
                    Bowlers = [.. squad.Bowlers.Select(bowler => new LaneAssignmentResponse
                    {
                        LaneNumber = bowler.LaneNumber,
                        SpotLetter = bowler.SpotLetter,
                        BowlerName = bowler.BowlerName
                    })]
                })]
            },
            ct);
    }
}
