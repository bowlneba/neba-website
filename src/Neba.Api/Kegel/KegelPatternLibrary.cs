using System.Net;
using System.Text;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Options;

using Polly;

namespace Neba.Api.Kegel;

internal sealed partial class KegelPatternLibrary(
    HttpClient httpClient,
    IOptions<KegelSettings> settings,
    ILogger<KegelPatternLibrary> logger)
    : IKegelPatternLibrary
{
    private const string LibraryName = "Kegel Pattern Library";
    private const string TitleSuffix = "| " + LibraryName;
    private const int MaxCharacters = 512 * 1024;
    private const string TitleClose = "</title>";

    // Only to read the path of a relative Location.
    private static readonly Uri AnyHost = new("https://localhost/");

    // Covers the body too: with ResponseHeadersRead, the pipeline's timeouts end at the headers.
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(7);

    public async Task<KegelCheckResult> CheckAsync(Guid kegelId, string name, CancellationToken cancellationToken)
    {
        if (!settings.Value.Enabled)
        {
            return new(KegelCheckOutcome.NotChecked);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeLimit);

        try
        {
            using var response = await httpClient.GetAsync(
                new Uri($"pattern/{kegelId:D}", UriKind.Relative),
                HttpCompletionOption.ResponseHeadersRead,
                timeout.Token);

            if (IsMissing(response))
            {
                return new(KegelCheckOutcome.NotFound);
            }

            if (response.StatusCode != HttpStatusCode.OK)
            {
                logger.LogKegelUnexpectedStatus(kegelId, (int)response.StatusCode);
                return new(KegelCheckOutcome.NotChecked);
            }

            var title = await ReadTitleAsync(response.Content, timeout.Token);

            return Compare(title, name);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or IOException or ExecutionRejectedException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogKegelCheckFailed(exception, kegelId);
            return new(KegelCheckOutcome.NotChecked);
        }
    }

    // Kegel answers an unknown ID with a redirect to /404. Any other redirect says nothing about the ID.
    internal static bool IsMissing(HttpResponseMessage response)
        => response.StatusCode == HttpStatusCode.NotFound
            || ((int)response.StatusCode is >= 300 and < 400
                && response.Headers.Location is { } location
                && new Uri(AnyHost, location).AbsolutePath == "/404");

    private static KegelCheckResult Compare(string? title, string name)
    {
        if (title is null)
        {
            return new(KegelCheckOutcome.NotChecked);
        }

        var normalized = Normalize(title);

        if (string.Equals(normalized, LibraryName, StringComparison.OrdinalIgnoreCase))
        {
            return new(KegelCheckOutcome.NotAPattern);
        }

        if (!normalized.EndsWith(TitleSuffix, StringComparison.OrdinalIgnoreCase))
        {
            return new(KegelCheckOutcome.NotChecked);
        }

        var kegelName = normalized[..^TitleSuffix.Length].Trim();

        if (kegelName.Length == 0)
        {
            return new(KegelCheckOutcome.NotAPattern);
        }

        var outcome = string.Equals(kegelName, Normalize(name), StringComparison.OrdinalIgnoreCase)
            ? KegelCheckOutcome.Matched
            : KegelCheckOutcome.NameMismatch;

        return new(outcome, kegelName);
    }

    private static string Normalize(string value)
        => string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static async Task<string?> ReadTitleAsync(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        var buffer = new char[4096];
        var page = new StringBuilder();
        int read;

        while (page.Length < MaxCharacters
            && (read = await reader.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
        {
            page.Append(buffer, 0, read);

            // Search the page only once a closing tag has arrived, which may straddle two reads.
            var from = Math.Max(0, page.Length - read - TitleClose.Length + 1);

            if (!page.ToString(from, page.Length - from).Contains(TitleClose, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var match = TitleElement().Match(page.ToString());

            if (match.Success)
            {
                return WebUtility.HtmlDecode(match.Groups["title"].Value);
            }
        }

        return null;
    }

    [GeneratedRegex("<title[^>]*>(?<title>[^<]*)</title>", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TitleElement();
}

internal static partial class KegelPatternLibraryLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Kegel ID {KegelId} not checked: the site answered {StatusCode}.")]
    public static partial void LogKegelUnexpectedStatus(
        this ILogger<KegelPatternLibrary> logger, Guid kegelId, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Kegel ID {KegelId} not checked: the site could not be read.")]
    public static partial void LogKegelCheckFailed(
        this ILogger<KegelPatternLibrary> logger, Exception exception, Guid kegelId);
}