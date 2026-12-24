using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

namespace Neba.Website.Server.LiveUpdates;

/// <summary>
/// Reads a list again when its tournament changes, and says how far the list can be trusted. Runs once. Each read runs
/// where <see cref="RunAsync"/> was called: with a person's sign-in on their page, with none in a shared feed.
/// </summary>
internal sealed class LiveReader(ITournamentChangeWatch changes, TimeProvider timeProvider)
{
    internal static readonly TimeSpan CheckWhileUp = TimeSpan.FromSeconds(60);
    internal static readonly TimeSpan CheckWhileDown = TimeSpan.FromSeconds(15);
    internal static readonly TimeSpan BetweenReads = TimeSpan.FromSeconds(1);
    internal static readonly TimeSpan OffAfter = TimeSpan.FromMinutes(5);

    private bool _streamIsUp;
    private bool _lastReadWorked;
    private bool _isFinished;
    private long _lastSuccess;

    // Null until the first read.
    private long? _lastRead;

    private bool IsLive => _streamIsUp && _lastReadWorked;

    private LiveState State => (IsLive, timeProvider.GetElapsedTime(_lastSuccess) >= OffAfter) switch
    {
        (true, _) => LiveState.Live,
        (false, true) => LiveState.Off,
        _ => LiveState.Reconnecting
    };

    public async Task RunAsync(
        Func<CancellationToken, Task<LiveReadResult>> readAsync, Action<LiveState> publish, CancellationToken stop)
    {
        _lastSuccess = timeProvider.GetTimestamp();

        while (!_isFinished)
        {
            var checkEvery = IsLive ? CheckWhileUp : CheckWhileDown;

            await WaitForNextLookAsync(checkEvery, stop);

            var mustRead = TakeSignals();
            mustRead |= _lastRead is { } last && timeProvider.GetElapsedTime(last) >= checkEvery;

            // With no stream at the start, read anyway: a list that is not live is better than none.
            if (mustRead || _lastRead is null)
            {
                await ReadAsync(readAsync, stop);
            }

            publish(State);
        }
    }

    private async Task ReadAsync(Func<CancellationToken, Task<LiveReadResult>> readAsync, CancellationToken stop)
    {
        _lastRead = timeProvider.GetTimestamp();
        var result = await readAsync(stop);
        _lastReadWorked = result != LiveReadResult.Failed;
        _isFinished = result == LiveReadResult.Finished;

        if (_lastReadWorked)
        {
            _lastSuccess = timeProvider.GetTimestamp();
        }
    }

    private async Task WaitForNextLookAsync(TimeSpan checkEvery, CancellationToken stop)
    {
        // Counted from the last read, not from the last signal: a stream that keeps failing sends one each time.
        var untilCheck = _lastRead is { } start ? checkEvery - timeProvider.GetElapsedTime(start) : checkEvery;

        if (untilCheck > TimeSpan.Zero)
        {
            await WaitForSignalAsync(untilCheck, stop);
        }

        // Several messages close together make one read. The first is acted on at once.
        if (_lastRead is { } previous && BetweenReads - timeProvider.GetElapsedTime(previous) is { Ticks: > 0 } wait)
        {
            await Task.Delay(wait, timeProvider, stop);
        }
    }

    // Returns at the first signal, or when the time runs out.
    private async Task WaitForSignalAsync(TimeSpan limit, CancellationToken stop)
    {
        using var timer = new CancellationTokenSource(limit, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(stop, timer.Token);

        try
        {
            await changes.Signals.WaitToReadAsync(linked.Token);
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            // Time for the regular check.
        }
    }

    // Takes every waiting signal, and says whether any of them calls for a read.
    private bool TakeSignals()
    {
        var mustRead = false;

        while (changes.Signals.TryRead(out var signal))
        {
            _streamIsUp = signal.Type switch
            {
                ChangeSignalType.Listening => true,
                ChangeSignalType.Down => false,
                _ => _streamIsUp
            };

            mustRead |= signal is { Type: ChangeSignalType.Listening }
                or { Type: ChangeSignalType.Changed, Kind: TournamentChangeKinds.Lanes };
        }

        return mustRead;
    }
}
