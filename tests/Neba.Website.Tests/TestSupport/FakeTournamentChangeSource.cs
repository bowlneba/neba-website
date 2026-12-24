using System.Collections.Concurrent;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Website.Server.LiveUpdates;

namespace Neba.Website.Tests.TestSupport;

/// <summary>Streams that a test writes to, ends or fails.</summary>
internal sealed class FakeTournamentChangeSource : ITournamentChangeSource
{
    private readonly ConcurrentQueue<Stream> _opened = new();

    public IReadOnlyList<Stream> Opened => [.. _opened];

    public async IAsyncEnumerable<SseItem<string>> OpenAsync(
        string tournamentId, [EnumeratorCancellation] CancellationToken ct)
    {
        var stream = new Stream(tournamentId, ct);
        _opened.Enqueue(stream);

        await foreach (var item in stream.Items.Reader.ReadAllAsync(ct))
        {
            yield return item;
        }
    }

    internal sealed class Stream(string tournamentId, CancellationToken ct)
    {
        public string TournamentId { get; } = tournamentId;

        public CancellationToken Token { get; } = ct;

        public Channel<SseItem<string>> Items { get; } = Channel.CreateUnbounded<SseItem<string>>();

        public void Send(string eventName, string kind = "")
            => Items.Writer.TryWrite(new SseItem<string>($$"""{"kind":"{{kind}}"}""", eventName));

        public void Listen() => Send(TournamentStreamEvents.Listening);

        public void Change(string kind = TournamentChangeKinds.Lanes) => Send(TournamentStreamEvents.Changed, kind);

        public void End() => Items.Writer.TryComplete();

        public void Fail() => Items.Writer.TryComplete(new HttpRequestException("The stream broke."));
    }
}
