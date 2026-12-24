using System.Collections.Concurrent;
using System.Threading.Channels;

using Neba.Website.Server.LiveUpdates;

namespace Neba.Website.Tests.TestSupport;

internal sealed class FakeStreams : ITournamentChangeStreams
{
    private readonly ConcurrentQueue<FakeWatch> _watches = new();

    public IReadOnlyList<FakeWatch> Watches => [.. _watches];

    public ITournamentChangeWatch Watch(string tournamentId)
    {
        var watch = new FakeWatch();
        _watches.Enqueue(watch);

        return watch;
    }
}

internal sealed class FakeWatch : ITournamentChangeWatch
{
    private readonly Channel<ChangeSignal> _signals = Channel.CreateUnbounded<ChangeSignal>();
    private volatile bool _isDisposed;

    public ChannelReader<ChangeSignal> Signals => _signals.Reader;

    public bool IsDisposed => _isDisposed;

    public void Listen() => _signals.Writer.TryWrite(new ChangeSignal(ChangeSignalType.Listening));

    public void Change(string kind = "lanes") => _signals.Writer.TryWrite(new ChangeSignal(ChangeSignalType.Changed, kind));

    public void Down() => _signals.Writer.TryWrite(new ChangeSignal(ChangeSignalType.Down));

    public void Fail() => _signals.Writer.TryComplete(new InvalidOperationException("The stream's channel broke."));

    public void Dispose() => _isDisposed = true;
}
