using System.Net;
using System.Net.Mime;

using Microsoft.Net.Http.Headers;

using Neba.Api.Contracts.Tournaments;

using ContentDispositionHeaderValue = Microsoft.Net.Http.Headers.ContentDispositionHeaderValue;

namespace Neba.Website.Server.Tournaments.Portal.Scores;

/// <summary>
/// Passes one squad's printable score sheet from the API to a new browser tab.
/// </summary>
/// <remarks>
/// Every failure returns a body: a bare 403 or 404 under <c>/portal</c> would be swapped for the portal's no-access page.
/// </remarks>
internal static class ScoreSheetEndpoint
{
    private const string Route = TournamentPortal.HomeRoute + "/squads/{squadId}/score-sheet";

    public static string Href(string tournamentId, string squadId)
        => $"{TournamentPortal.HomeHref(tournamentId)}/{TournamentPortal.SquadsSegment}/{Uri.EscapeDataString(squadId)}/score-sheet";

    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapScoreSheet()
            => endpoints.MapGet(Route, GetAsync).RequireAuthorization(TournamentAreas.ScoresPolicy);
    }

    // Not ApiExecutor, which moves the page on a 401: there is no page here.
    internal static async Task<IResult> GetAsync(
        string id,
        string squadId,
        ITournamentsApi tournamentsApi,
        HttpContext context,
        ILogger<TournamentAreaCatalog> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            // Refit 18 puts a failed send in the response; reading the body can still throw.
            using var response = await tournamentsApi.GetSquadScoreSheetAsync(id, squadId, cancellationToken);

            if (response.IsSuccessStatusCode && response.Content is { } content)
            {
                var pdf = await content.ReadAsByteArrayAsync(cancellationToken);

                var disposition = new ContentDispositionHeaderValue("inline");
                disposition.SetHttpFileName(
                    content.Headers.ContentDisposition?.FileNameStar
                        ?? content.Headers.ContentDisposition?.FileName?.Trim('"')
                        ?? "scores.pdf");
                context.Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
                // Staff data: the API says the same, and this relay must not lose it.
                context.Response.Headers.CacheControl = "no-store";

                return Results.File(pdf, MediaTypeNames.Application.Pdf);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return Results.LocalRedirect("/account/logout");
            }

            logger.LogScoreSheetFailed(id, squadId, (int?)response.StatusCode, response.Error);

            return response.StatusCode switch
            {
                HttpStatusCode.NotFound => Message("This squad has no scores to print.", StatusCodes.Status404NotFound),
                HttpStatusCode.Forbidden => Message("You may not print these scores.", StatusCodes.Status403Forbidden),
                _ => Failed()
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            logger.LogScoreSheetFailed(id, squadId, null, ex);
            return Failed();
        }
    }

    private static IResult Failed()
        => Message("The score sheet could not be made. Close this tab and try again.", StatusCodes.Status502BadGateway);

    private static IResult Message(string text, int status)
        => Results.Text(text, "text/plain; charset=utf-8", statusCode: status);
}

internal static partial class ScoreSheetLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "No score sheet for tournament {TournamentId}, squad {SquadId}: API status {Status}")]
    public static partial void LogScoreSheetFailed(
        this ILogger<TournamentAreaCatalog> logger,
        string tournamentId, string squadId, int? status, Exception? exception);
}