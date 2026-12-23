using System.Runtime.CompilerServices;
using System.Threading.Channels;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

namespace Neba.Api.LiveUpdates;

/// <summary>
/// Turns a subscription into server-sent events.
/// </summary>
internal static class LiveUpdateStream
{
    /// <summary>A quiet connection is closed by proxies, so something is sent at least this often.</summary>
    internal static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(25);

    /// <summary>
    /// The stream ends itself before the ingress's 240-second request timeout can cut it. The reader opens the next
    /// one at once.
    /// </summary>
    internal static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(200);

    public static async IAsyncEnumerable<StreamItem> ReadAsync(
        ChannelReader<string> kinds,
        TimeProvider timeProvider,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var opened = timeProvider.GetTimestamp();

        // Sent at once. The reader loads its data after this, so a change between the two is never missed.
        yield return Item(TournamentStreamEvents.Listening, TournamentChangedEvent.None);

        var next = WaitForMessageAsync(kinds, ct);

        while (timeProvider.GetElapsedTime(opened) < MaxAge)
        {
            var heartbeat = Task.Delay(HeartbeatInterval, timeProvider, ct);

            if (await Task.WhenAny(next, heartbeat) == heartbeat)
            {
                await heartbeat;
                yield return Item(TournamentStreamEvents.Heartbeat, TournamentChangedEvent.None);
                continue;
            }

            if (!await next)
            {
                yield break;
            }

            while (kinds.TryRead(out var kind))
            {
                yield return Item(TournamentStreamEvents.Changed, new TournamentChangedEvent { Kind = kind });
            }

            next = WaitForMessageAsync(kinds, ct);
        }
    }

    // A task, not the ValueTask: it is awaited beside each heartbeat until it completes.
    private static Task<bool> WaitForMessageAsync(ChannelReader<string> kinds, CancellationToken ct)
        => kinds.WaitToReadAsync(ct).AsTask();

    private static StreamItem Item(string eventName, TournamentChangedEvent data)
        => new(id: null, eventName, data, retry: null);
}
