using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Mime;

using Microsoft.Net.Http.Headers;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

using ContentDispositionHeaderValue = Microsoft.Net.Http.Headers.ContentDispositionHeaderValue;

namespace Neba.Website.Server.Tournaments;

/// <summary>Passes one artifact's file from the API to the browser.</summary>
internal static class ArtifactFileEndpoint
{
    private const string Route = "/tournaments/{id}/artifacts/{artifactId}/file";

    public static string Href(string tournamentId, string artifactId)
        => $"/tournaments/{Uri.EscapeDataString(tournamentId)}/artifacts/{Uri.EscapeDataString(artifactId)}/file";

    extension(IEndpointRouteBuilder endpoints)
    {
        // No sign-in requirement: the API gives a public file to anyone and a staff file only to those who may see it.
        public void MapArtifactFile() => endpoints.MapGet(Route, GetAsync);
    }

    internal static async Task<IResult> GetAsync(
        string id,
        string artifactId,
        ITournamentArtifactsApi artifactsApi,
        HttpContext context,
        ILogger<ArtifactFileMarker> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await artifactsApi.DownloadTournamentArtifactAsync(id, artifactId, cancellationToken);

            // The body is still arriving while the result below is sent, so the request disposes the response.
            context.Response.RegisterForDispose(response);

            if (response.IsSuccessStatusCode && response.Content is { } content)
            {
                var stream = await content.ReadAsStreamAsync(cancellationToken);
                var type = content.Headers.ContentType?.MediaType ?? MediaTypeNames.Application.Octet;
                var opens = type == MediaTypeNames.Application.Pdf || type.StartsWith("image/", StringComparison.Ordinal);

                var disposition = new ContentDispositionHeaderValue(opens ? "inline" : "attachment");
                disposition.SetHttpFileName(
                    content.Headers.ContentDisposition?.FileNameStar
                        ?? content.Headers.ContentDisposition?.FileName?.Trim('"')
                        ?? "file");

                context.Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
                context.Response.Headers.CacheControl = "no-store";
                context.Response.Headers.XContentTypeOptions = "nosniff";

                context.Response.ContentLength = content.Headers.ContentLength;

                return Results.Stream(stream, type);
            }

            logger.LogArtifactFileFailed(id, artifactId, (int?)response.StatusCode, response.Error);

            return response.StatusCode == HttpStatusCode.NotFound
                ? Message("This file is not available.", StatusCodes.Status404NotFound)
                : Failed();
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            logger.LogArtifactFileFailed(id, artifactId, null, ex);
            return Failed();
        }
    }

    private static IResult Failed()
        => Message("The file could not be opened. Close this tab and try again.", StatusCodes.Status502BadGateway);

    private static IResult Message(string text, int status)
        => Results.Text(text, "text/plain; charset=utf-8", statusCode: status);
}

/// <summary>The log category for the file route, which is a static class and cannot be one.</summary>
[SuppressMessage("Minor Code Smell", "S2094:Classes should not be empty", Justification = "A log category.")]
internal sealed class ArtifactFileMarker;

internal static partial class ArtifactFileLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "No artifact file for tournament {TournamentId}, artifact {ArtifactId}: API status {Status}")]
    public static partial void LogArtifactFileFailed(
        this ILogger<ArtifactFileMarker> logger,
        string tournamentId, string artifactId, int? status, Exception? exception);
}