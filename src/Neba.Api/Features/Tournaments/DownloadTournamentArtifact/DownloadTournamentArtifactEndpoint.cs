using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.RateLimiting;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.DownloadTournamentArtifact;

internal sealed class DownloadTournamentArtifactEndpoint(
    Messaging.IQueryHandler<DownloadTournamentArtifactQuery, ErrorOr<TournamentArtifactFileDto>> queryHandler)
    : Endpoint<DownloadTournamentArtifactRequest>
{
    public override void Configure()
    {
        Get("{tournamentId}/artifacts/{artifactId}/file");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

        AllowAnonymous();
        PreProcessor<NoStorePreProcessor<DownloadTournamentArtifactRequest>>();

        Description(description => description
            .WithName("DownloadTournamentArtifact")
            .WithTags("Public")
            .Produces<byte[]>(StatusCodes.Status200OK, "application/octet-stream")
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests));
    }

    public override async Task HandleAsync(DownloadTournamentArtifactRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new DownloadTournamentArtifactQuery
            {
                TournamentId = new TournamentId(req.TournamentId),
                ArtifactId = new TournamentArtifactId(req.ArtifactId),
                IncludeStaffOnly = User.HasAnyPermission([PermissionCatalog.ViewTournamentArtifacts])
            },
            ct);

        if (result.IsError)
        {
            await TournamentArtifactResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        HttpContext.Response.Headers.XContentTypeOptions = "nosniff";

        // Sending a file name marks it as an attachment; the website decides what opens in the browser.
        // Stryker disable once Statement
        await Send.StreamAsync(
            result.Value.Content,
            fileName: result.Value.FileName,
            fileLengthBytes: result.Value.Length,
            contentType: result.Value.ContentType,
            cancellation: ct);
    }
}