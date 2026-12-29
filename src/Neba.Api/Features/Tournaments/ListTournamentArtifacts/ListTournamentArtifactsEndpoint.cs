using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.RateLimiting;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.ListTournamentArtifacts;

internal sealed class ListTournamentArtifactsEndpoint(
    Messaging.IQueryHandler<ListTournamentArtifactsQuery, ErrorOr<IReadOnlyCollection<TournamentArtifactDto>>> queryHandler)
    : Endpoint<ListTournamentArtifactsRequest, CollectionResponse<TournamentArtifactResponse>>
{
    public override void Configure()
    {
        Get("{tournamentId}/artifacts");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

        AllowAnonymous();
        PreProcessor<NoStorePreProcessor<ListTournamentArtifactsRequest>>();

        Description(description => description
            .WithName("ListTournamentArtifacts")
            .WithTags("Public")
            .Produces<CollectionResponse<TournamentArtifactResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests));
    }

    public override async Task HandleAsync(ListTournamentArtifactsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListTournamentArtifactsQuery { TournamentId = new TournamentId(req.TournamentId) }, ct);

        if (result.IsError)
        {
            await TournamentArtifactResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // The cached list holds every artifact, so who sees what is decided here.
        var canView = User.HasAnyPermission([PermissionCatalog.ViewTournamentArtifacts]);

        // Stryker disable once Statement
        await Send.OkAsync(
            new CollectionResponse<TournamentArtifactResponse>
            {
                Items =
                [
                    .. result.Value
                        .Where(artifact => canView || artifact.Audience == ArtifactAudience.Public.Name)
                        .Select(artifact => artifact.ToResponse(includeAddedBy: canView))
                ]
            },
            ct);
    }
}
