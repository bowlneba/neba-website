using System.Net.ServerSentEvents;
using System.Text.Json;
using System.Threading.Channels;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

namespace Neba.Website.Server.LiveUpdates;

internal sealed class TournamentChangeStreams(
    ITournamentChangeSource source,
    TimeProvider timeProvider,
    ILogger<TournamentChangeStreams> logger)
    : ITournamentChangeStreams, IDisposable
{
    internal static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(15);

    // The API says "listening" as soon as the stream opens.
    internal static readonly TimeSpan OpenTimeout = TimeSpan.FromSeconds(10);

    // The API sends something every 25 seconds, so a minute of silence means the link is dead.
    internal static readonly TimeSpan SilenceTimeout = TimeSpan.FromSeconds(60);

    // A stream that ends sooner than this did not end on purpose. Opening the next one at once would spin.
    internal static readonly TimeSpan ShortestNormalLife = TimeSpan.FromSeconds(10);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly Lock _gate = new();
    private readonly Dictionary<string, TournamentStream> _streams = [];

    public ITournamentChangeWatch Watch(string tournamentId)
    {
        lock (_gate)
        {
            if (!_streams.TryGetValue(tournamentId, out var stream))
            {
                _streams[tournamentId] = stream = new TournamentStream(tournamentId);
                _ = DetachedTask.StartAsync(() => RunAsync(stream));
            }

            var watch = new ChangeWatch(this, stream);
            stream.Watches.Add(watch);

            // A late joiner would otherwise wait for the next stream to hear what the first one heard.
            if (stream.LastState is { } state)
            {
                watch.Write(state);
            }

            return watch;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            foreach (var stream in _streams.Values)
            {
                stream.Stop.Cancel();
            }

            _streams.Clear();
        }
    }

    private async Task RunAsync(TournamentStream stream)
    {
        var stop = stream.Stop.Token;

        while (!stop.IsCancellationRequested)
        {
            var opened = timeProvider.GetTimestamp();

            try
            {
                await ReadOneAsync(stream, stop);

                // The API ends every stream after about 200 seconds, and when it shuts down. Neither is a fault.
                if (timeProvider.GetElapsedTime(opened) >= ShortestNormalLife)
                {
                    continue;
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // Any failure means the same thing here: the stream is down, so try again.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                logger.LogStreamDropped(stream.TournamentId, ex);
            }

            Send(stream, new ChangeSignal(ChangeSignalType.Down));

            try
            {
                await Task.Delay(RetryDelay, timeProvider, stop);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private async Task ReadOneAsync(TournamentStream stream, CancellationToken stop)
    {
        using var silence = new CancellationTokenSource(OpenTimeout, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(stop, silence.Token);

        await foreach (var item in source.OpenAsync(stream.TournamentId, linked.Token))
        {
            silence.CancelAfter(SilenceTimeout);

            switch (item.EventType)
            {
                case TournamentStreamEvents.Listening:
                    Send(stream, new ChangeSignal(ChangeSignalType.Listening));
                    break;
                case TournamentStreamEvents.Changed:
                    var change = JsonSerializer.Deserialize<TournamentChangedEvent>(item.Data, JsonOptions);
                    Send(stream, new ChangeSignal(ChangeSignalType.Changed, change?.Kind));
                    break;
            }
        }
    }

    private void Send(TournamentStream stream, ChangeSignal signal)
    {
        lock (_gate)
        {
            if (signal.Type != ChangeSignalType.Changed)
            {
                stream.LastState = signal;
            }

            foreach (var watch in stream.Watches)
            {
                watch.Write(signal);
            }
        }
    }

    private void Remove(ChangeWatch watch, TournamentStream stream)
    {
        lock (_gate)
        {
            if (!stream.Watches.Remove(watch) || stream.Watches.Count > 0)
            {
                return;
            }

            if (_streams.GetValueOrDefault(stream.TournamentId) == stream)
            {
                _streams.Remove(stream.TournamentId);
            }

            stream.Stop.Cancel();
        }
    }

    private sealed class TournamentStream(string tournamentId)
    {
        public string TournamentId { get; } = tournamentId;

        public HashSet<ChangeWatch> Watches { get; } = [];

        // Never disposed: the loop may still hold its token, and it has no timer or handle to free.
        public CancellationTokenSource Stop { get; } = new();

        public ChangeSignal? LastState { get; set; }
    }

    private sealed class ChangeWatch(TournamentChangeStreams owner, TournamentStream stream) : ITournamentChangeWatch
    {
        // Unbounded is safe: the reader empties it at least once a second, and a signal is a few bytes.
        private readonly Channel<ChangeSignal> _signals = Channel.CreateUnbounded<ChangeSignal>(
            new UnboundedChannelOptions { SingleReader = true });

        public ChannelReader<ChangeSignal> Signals => _signals.Reader;

        public void Write(ChangeSignal signal) => _signals.Writer.TryWrite(signal);

        public void Dispose()
        {
            owner.Remove(this, stream);
            _signals.Writer.TryComplete();
        }
    }
}

internal static partial class TournamentChangeStreamsLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "The live update stream for tournament {TournamentId} dropped; trying again.")]
    public static partial void LogStreamDropped(this ILogger<TournamentChangeStreams> logger, string tournamentId, Exception exception);
}
