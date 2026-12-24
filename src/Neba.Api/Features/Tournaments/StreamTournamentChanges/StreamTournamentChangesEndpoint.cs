using System.Net.Mime;

using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.LiveUpdates;
using Neba.Api.Messaging;
using Neba.Api.RateLimiting;

namespace Neba.Api.Features.Tournaments.StreamTournamentChanges;

internal sealed class StreamTournamentChangesEndpoint(
    IQueryHandler<TournamentExistsQuery, bool> queryHandler,
    LiveUpdateHub hub,
    TimeProvider timeProvider)
    : Endpoint<StreamTournamentChangesRequest>
{
    public override void Configure()
    {
        Get("{id}/changes");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

        AllowAnonymous();

        Description(description => description
            .WithName("StreamTournamentChanges")
            .WithTags("Public")
            .Produces<TournamentChangedEvent>(StatusCodes.Status200OK, MediaTypeNames.Text.EventStream)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError)
            .ProducesProblemDetails(StatusCodes.Status503ServiceUnavailable));
    }

    public override async Task HandleAsync(StreamTournamentChangesRequest req, CancellationToken ct)
    {
        var tournamentId = new TournamentId(req.TournamentId);

        if (!await queryHandler.HandleAsync(new TournamentExistsQuery { Id = tournamentId }, ct))
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        using var subscription = hub.Subscribe(tournamentId, RateLimitingConfiguration.ClientIp(HttpContext));

        if (subscription is null)
        {
            AddError("Too many live connections. Try again shortly.", "LiveUpdates.Full");
            await Send.ErrorsAsync(StatusCodes.Status503ServiceUnavailable, ct);
            // Stryker disable once Statement
            return;
        }

        // Both tokens are needed: FastEndpoints hands the stream its own one, which ends it when the API shuts down
        // but not when the reader leaves. ct does that.
        await Send.EventStreamAsync(LiveUpdateStream.ReadAsync(subscription.Kinds, timeProvider, ct), ct);
    }
}