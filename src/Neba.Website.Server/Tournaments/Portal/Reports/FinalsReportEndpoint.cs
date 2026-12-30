using System.Globalization;
using System.Net;
using System.Net.Mime;
using System.Text.Json;

using Microsoft.Net.Http.Headers;

using Neba.Api.Contracts.Tournaments.TournamentReports;

using Refit;

using ContentDispositionHeaderValue = Microsoft.Net.Http.Headers.ContentDispositionHeaderValue;

namespace Neba.Website.Server.Tournaments.Portal.Reports;

/// <summary>
/// Passes one finals report from the API to a new browser tab.
/// </summary>
/// <remarks>
/// Every failure returns a body: a bare 403 or 404 under <c>/portal</c> would be swapped for the portal's no-access page.
/// </remarks>
internal static class FinalsReportEndpoint
{
    private const string Route = TournamentPortal.HomeRoute + "/reports/{report}/print";

    /// <summary>The address that prints a report. The last two choose the recap sheets and are left out otherwise.</summary>
    public static string Href(
        string tournamentId, string report, int? round = null, bool? includeUndetermined = null)
    {
        var href = $"{TournamentPortal.HomeHref(tournamentId)}/reports/{Uri.EscapeDataString(report)}/print";

        if (round is not { } size)
        {
            return href;
        }

        href += "?round=" + size.ToString(CultureInfo.InvariantCulture);

        return includeUndetermined == false ? href + "&includeUndetermined=false" : href;
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapFinalsReport()
            => endpoints.MapGet(Route, GetAsync).RequireAuthorization(TournamentAreas.ReportsPolicy);
    }

    // Not ApiExecutor, which moves the page on a 401: there is no page here.
    internal static async Task<IResult> GetAsync(
        [AsParameters] FinalsReportPrint print,
        ITournamentReportsApi reportsApi,
        HttpContext context,
        ILogger<TournamentAreaCatalog> logger,
        CancellationToken cancellationToken)
    {
        var (id, report, round, includeUndetermined) = print;

        try
        {
            // Refit 18 puts a failed send in the response; reading the body can still throw.
            using var response = await reportsApi.PrintFinalsReportAsync(
                id, report, round, includeUndetermined, cancellationToken);

            if (response.IsSuccessStatusCode && response.Content is { } content)
            {
                var pdf = await content.ReadAsByteArrayAsync(cancellationToken);

                var disposition = new ContentDispositionHeaderValue("inline");
                disposition.SetHttpFileName(
                    content.Headers.ContentDisposition?.FileNameStar
                        ?? content.Headers.ContentDisposition?.FileName?.Trim('"')
                        ?? "report.pdf");
                context.Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
                // Staff data: the API says the same, and this relay must not lose it.
                context.Response.Headers.CacheControl = "no-store";

                return Results.File(pdf, MediaTypeNames.Application.Pdf);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return Results.LocalRedirect("/account/logout");
            }

            logger.LogFinalsReportFailed(id, report, (int?)response.StatusCode, response.Error);

            return response.StatusCode switch
            {
                HttpStatusCode.NotFound => Message("There is no such report to print.", StatusCodes.Status404NotFound),
                HttpStatusCode.Forbidden => Message("You may not print this report.", StatusCodes.Status403Forbidden),
                HttpStatusCode.Conflict => Message(
                    Reason((response.Error as ApiException)?.Content), StatusCodes.Status409Conflict),
                _ => Failed()
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            logger.LogFinalsReportFailed(id, report, null, ex);
            return Failed();
        }
    }

    // The API's sentence for why it cannot print.
    private static string Reason(string? content)
    {
        const string Unknown = "This report cannot print right now.";

        if (string.IsNullOrWhiteSpace(content))
        {
            return Unknown;
        }

        try
        {
            using var problem = JsonDocument.Parse(content);

            return problem.RootElement.TryGetProperty("errors", out var errors)
                && errors.ValueKind == JsonValueKind.Array
                && errors.GetArrayLength() > 0
                && errors[0].TryGetProperty("reason", out var reason)
                && reason.GetString() is { Length: > 0 } text
                    ? text
                    : Unknown;
        }
        catch (JsonException)
        {
            return Unknown;
        }
    }

    private static IResult Failed()
        => Message("The report could not be made. Close this tab and try again.", StatusCodes.Status502BadGateway);

    private static IResult Message(string text, int status)
        => Results.Text(text, "text/plain; charset=utf-8", statusCode: status);
}

/// <summary>What the address asks to print.</summary>
internal readonly record struct FinalsReportPrint(string Id, string Report, int? Round, bool? IncludeUndetermined);

internal static partial class FinalsReportLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "No finals report {Report} for tournament {TournamentId}: API status {Status}")]
    public static partial void LogFinalsReportFailed(
        this ILogger<TournamentAreaCatalog> logger,
        string tournamentId, string report, int? status, Exception? exception);
}