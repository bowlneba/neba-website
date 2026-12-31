using System.Net;
using System.Net.Mime;

using Microsoft.Net.Http.Headers;

using Neba.Api.Contracts.Tournaments.Lineage;

using ContentDispositionHeaderValue = Microsoft.Net.Http.Headers.ContentDispositionHeaderValue;

namespace Neba.Website.Server.Tournaments.Portal.Lineage;

/// <summary>
/// Passes a printable lineage statement from the API to a new browser tab.
/// </summary>
/// <remarks>
/// Every failure returns a body: a bare 403 or 404 under <c>/portal</c> would be swapped for the portal's no-access page.
/// </remarks>
internal static class LineagePdfEndpoint
{
    private const string Route = TournamentPortal.HomeRoute + "/lineage/print";

    public static string Href(string tournamentId, bool includeSquads)
        => $"{TournamentPortal.HomeHref(tournamentId)}/lineage/print?includeSquads={(includeSquads ? "true" : "false")}";

    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapLineagePdf()
            => endpoints.MapGet(Route, GetAsync).RequireAuthorization(TournamentAreas.LineagePolicy);
    }

    // Not ApiExecutor, which moves the page on a 401: there is no page here.
    internal static async Task<IResult> GetAsync(
        string id,
        bool? includeSquads,
        ILineageApi lineageApi,
        HttpContext context,
        ILogger<TournamentAreaCatalog> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            // Refit 18 puts a failed send in the response; reading the body can still throw.
            using var response = await lineageApi.PrintLineageAsync(id, includeSquads, cancellationToken);

            if (response.IsSuccessStatusCode && response.Content is { } content)
            {
                var pdf = await content.ReadAsByteArrayAsync(cancellationToken);

                var disposition = new ContentDispositionHeaderValue("inline");
                disposition.SetHttpFileName(
                    content.Headers.ContentDisposition?.FileNameStar
                        ?? content.Headers.ContentDisposition?.FileName?.Trim('"')
                        ?? "lineage.pdf");
                context.Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
                // Staff data: the API says the same, and this relay must not lose it.
                context.Response.Headers.CacheControl = "no-store";

                return Results.File(pdf, MediaTypeNames.Application.Pdf);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return Results.LocalRedirect("/account/logout");
            }

            logger.LogLineagePdfFailed(id, (int?)response.StatusCode, response.Error);

            return response.StatusCode switch
            {
                HttpStatusCode.NotFound => Message("This tournament was not found.", StatusCodes.Status404NotFound),
                HttpStatusCode.Forbidden => Message("You may not print this statement.", StatusCodes.Status403Forbidden),
                HttpStatusCode.Conflict => Message("This tournament has no lineage statement.", StatusCodes.Status409Conflict),
                _ => Failed()
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            logger.LogLineagePdfFailed(id, null, ex);
            return Failed();
        }
    }

    private static IResult Failed()
        => Message("The statement could not be made. Close this tab and try again.", StatusCodes.Status502BadGateway);

    private static IResult Message(string text, int status)
        => Results.Text(text, "text/plain; charset=utf-8", statusCode: status);
}

internal static partial class LineagePdfLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "No lineage statement for tournament {TournamentId}: API status {Status}")]
    public static partial void LogLineagePdfFailed(
        this ILogger<TournamentAreaCatalog> logger,
        string tournamentId, int? status, Exception? exception);
}
