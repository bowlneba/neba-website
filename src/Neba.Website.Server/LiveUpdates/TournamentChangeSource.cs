using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;

namespace Neba.Website.Server.LiveUpdates;

internal sealed class TournamentChangeSource(IHttpClientFactory httpClientFactory) : ITournamentChangeSource
{
    public const string ClientName = "LiveUpdates";

    public async IAsyncEnumerable<SseItem<string>> OpenAsync(
        string tournamentId, [EnumeratorCancellation] CancellationToken ct)
    {
        using var client = httpClientFactory.CreateClient(ClientName);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/tournaments/{Uri.EscapeDataString(tournamentId)}/changes");
        request.Headers.Accept.ParseAdd("text/event-stream");

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);

        await foreach (var item in SseParser.Create(stream).EnumerateAsync(ct))
        {
            yield return item;
        }
    }
}
