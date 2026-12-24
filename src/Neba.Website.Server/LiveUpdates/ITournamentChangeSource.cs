using System.Net.ServerSentEvents;

namespace Neba.Website.Server.LiveUpdates;

internal interface ITournamentChangeSource
{
    /// <summary>Opens one stream and gives its events until it ends. Throws when it cannot be opened or drops.</summary>
    IAsyncEnumerable<SseItem<string>> OpenAsync(string tournamentId, CancellationToken ct);
}
