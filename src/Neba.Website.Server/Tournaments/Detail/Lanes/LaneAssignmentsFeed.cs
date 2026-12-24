using ErrorOr;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>
/// Keeps one list for each tournament being watched and hands it to every open page, so a full bowling center costs
/// the API one read for each change.
/// </summary>
internal sealed class LaneAssignmentsFeed(
    ITournamentChangeStreams streams,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<LaneAssignmentsFeed> logger)
    : ILaneAssignmentsFeed, IDisposable
{
    internal static readonly TimeSpan CheckWhileUp = TimeSpan.FromSeconds(60);
    internal static readonly TimeSpan CheckWhileDown = TimeSpan.FromSeconds(15);
    internal static readonly TimeSpan BetweenReads = TimeSpan.FromSeconds(1);
    internal static readonly TimeSpan OffAfter = TimeSpan.FromMinutes(5);

    // Someone who reloads, or the next visitor, should not have to start over.
    internal static readonly TimeSpan KeepAfterLastPage = TimeSpan.FromSeconds(30);

    private readonly Lock _gate = new();
    private readonly Dictionary<string, Watched> _watched = [];

    public ILaneAssignmentsSubscription Subscribe(string tournamentId, Action<LaneAssignmentsSnapshot> onChange)
    {
        lock (_gate)
        {
            if (!_watched.TryGetValue(tournamentId, out var watched))
            {
                _watched[tournamentId] = watched = new Watched(tournamentId);
                _ = DetachedTask.StartAsync(() => RunAsync(watched));
            }

            var subscription = new Subscription(this, watched, onChange, watched.Snapshot);
            watched.Subscriptions.Add(subscription);

            return subscription;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            foreach (var watched in _watched.Values)
            {
                watched.Stop.Cancel();
            }

            _watched.Clear();
        }
    }

    private async Task RunAsync(Watched watched)
    {
        var stop = watched.Stop.Token;

        try
        {
            using var changes = streams.Watch(watched.TournamentId);
            await FollowAsync(watched, changes, stop);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // Nobody is watching any more.
        }
#pragma warning disable CA1031 // Nothing waits for this task, so a failure would go unseen.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogLaneFeedStopped(watched.TournamentId, ex);

            // Forgotten first, so that no page joins a feed that has nothing more to say.
            Forget(watched);

            // The open pages would otherwise go on saying they are live.
            Publish(watched, LiveState.Off);
        }
        finally
        {
            Forget(watched);
        }
    }

    // The next page to open must start a new one, not join this one.
    private void Forget(Watched watched)
    {
        lock (_gate)
        {
            if (_watched.GetValueOrDefault(watched.TournamentId) == watched)
            {
                _watched.Remove(watched.TournamentId);
            }
        }
    }

    private async Task FollowAsync(Watched watched, ITournamentChangeWatch changes, CancellationToken stop)
    {
        var progress = new Progress { LastSuccess = timeProvider.GetTimestamp() };

        do
        {
            var checkEvery = progress.IsLive ? CheckWhileUp : CheckWhileDown;

            await WaitForNextLookAsync(changes, progress.LastRead, checkEvery, stop);

            var mustRead = TakeSignals(changes, progress);
            mustRead |= progress.LastRead is { } last && timeProvider.GetElapsedTime(last) >= checkEvery;

            // With no stream at the start, read anyway: a list that is not live is better than none.
            if (mustRead || progress.LastRead is null)
            {
                await RefreshAsync(watched, progress, stop);
            }

            Publish(watched, StateOf(progress.IsLive, timeProvider.GetElapsedTime(progress.LastSuccess)));
        }
        while (watched.Snapshot.Lanes is not { HasEnded: true });
    }

    private async Task WaitForNextLookAsync(
        ITournamentChangeWatch changes, long? lastRead, TimeSpan checkEvery, CancellationToken stop)
    {
        // Counted from the last read, not from the last signal: a stream that keeps failing sends one each time.
        var untilCheck = lastRead is { } start ? checkEvery - timeProvider.GetElapsedTime(start) : checkEvery;

        if (untilCheck > TimeSpan.Zero)
        {
            await WaitForSignalAsync(changes, untilCheck, stop);
        }

        // Several messages close together make one read. The first is acted on at once.
        if (lastRead is { } previous && BetweenReads - timeProvider.GetElapsedTime(previous) is { Ticks: > 0 } wait)
        {
            await Task.Delay(wait, timeProvider, stop);
        }
    }

    // Takes every waiting signal, and says whether any of them calls for a read.
    private static bool TakeSignals(ITournamentChangeWatch changes, Progress progress)
    {
        var mustRead = false;

        while (changes.Signals.TryRead(out var signal))
        {
            progress.StreamIsUp = signal.Type switch
            {
                ChangeSignalType.Listening => true,
                ChangeSignalType.Down => false,
                _ => progress.StreamIsUp
            };

            mustRead |= signal is { Type: ChangeSignalType.Listening }
                or { Type: ChangeSignalType.Changed, Kind: TournamentChangeKinds.Lanes };
        }

        return mustRead;
    }

    private async Task RefreshAsync(Watched watched, Progress progress, CancellationToken stop)
    {
        progress.LastRead = timeProvider.GetTimestamp();
        var lanes = await ReadAsync(watched.TournamentId, stop);
        progress.LastReadWorked = lanes is not null;

        if (lanes is not null)
        {
            progress.LastSuccess = timeProvider.GetTimestamp();
            watched.Snapshot = watched.Snapshot with { Lanes = lanes, LastReadAt = timeProvider.GetUtcNow() };
        }
    }

    private static LiveState StateOf(bool isUp, TimeSpan sinceLastSuccess)
        => (isUp, sinceLastSuccess >= OffAfter) switch
        {
            (true, _) => LiveState.Live,
            (false, true) => LiveState.Off,
            _ => LiveState.Reconnecting
        };

    // Returns at the first signal, or when the time runs out.
    private async Task WaitForSignalAsync(ITournamentChangeWatch changes, TimeSpan limit, CancellationToken stop)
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

    private async Task<LaneAssignmentsViewModel?> ReadAsync(string tournamentId, CancellationToken stop)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var api = scope.ServiceProvider.GetRequiredService<ITournamentsApi>();

            var result = await scope.ServiceProvider.GetRequiredService<ApiExecutor>().ExecuteAsync(
                "TournamentsApi",
                "ListLaneAssignments",
                ct => api.ListLaneAssignmentsAsync(tournamentId, ct),
                stop);

            if (result.IsError)
            {
                // A deleted tournament has nothing left to show, so treat it as ended. Anything else may pass.
                return result.FirstError.Type == ErrorType.NotFound
                    ? new LaneAssignmentsViewModel { HasEnded = true, Squads = [] }
                    : null;
            }

            return result.Value.ToViewModel();
        }
#pragma warning disable CA1031 // One bad answer must not stop the updates for everyone watching.
        catch (Exception ex) when (ex is not OperationCanceledException)
#pragma warning restore CA1031
        {
            logger.LogLaneReadFailed(tournamentId, ex);
            return null;
        }
    }

    private void Publish(Watched watched, LiveState state)
    {
        Subscription[] subscriptions;
        LaneAssignmentsSnapshot snapshot;

        lock (_gate)
        {
            snapshot = watched.Snapshot = watched.Snapshot with { State = state };
            subscriptions = [.. watched.Subscriptions];
        }

        foreach (var subscription in subscriptions)
        {
            try
            {
                subscription.OnChange(snapshot);
            }
#pragma warning disable CA1031 // One page's failure must not keep the update from the others.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                logger.LogLanePageFailed(watched.TournamentId, ex);
            }
        }
    }

    private void Remove(Subscription subscription, Watched watched)
    {
        int departure;

        lock (_gate)
        {
            if (!watched.Subscriptions.Remove(subscription) || watched.Subscriptions.Count > 0)
            {
                return;
            }

            departure = ++watched.Departures;
        }

        _ = DetachedTask.StartAsync(() => StopIfStillUnwatchedAsync(watched, departure));
    }

    private async Task StopIfStillUnwatchedAsync(Watched watched, int departure)
    {
        await Task.Delay(KeepAfterLastPage, timeProvider);

        lock (_gate)
        {
            // A later departure has its own wait, so an earlier one must not cut it short.
            if (watched.Departures != departure
                || watched.Subscriptions.Count > 0
                || _watched.GetValueOrDefault(watched.TournamentId) != watched)
            {
                return;
            }

            _watched.Remove(watched.TournamentId);
        }

        await watched.Stop.CancelAsync();
    }

    // What one feed knows about its stream and its reads.
    private sealed class Progress
    {
        public bool StreamIsUp { get; set; }

        public bool LastReadWorked { get; set; }

        /// <summary>Null until the first read.</summary>
        public long? LastRead { get; set; }

        public long LastSuccess { get; set; }

        public bool IsLive => StreamIsUp && LastReadWorked;
    }

    private sealed class Watched(string tournamentId)
    {
        public string TournamentId { get; } = tournamentId;

        public HashSet<Subscription> Subscriptions { get; } = [];

        public CancellationTokenSource Stop { get; } = new();

        /// <summary>How many times the last page has left.</summary>
        public int Departures { get; set; }

        public LaneAssignmentsSnapshot Snapshot { get; set; } = LaneAssignmentsSnapshot.Initial;
    }

    private sealed class Subscription(
        LaneAssignmentsFeed owner, Watched watched, Action<LaneAssignmentsSnapshot> onChange, LaneAssignmentsSnapshot current)
        : ILaneAssignmentsSubscription
    {
        public LaneAssignmentsSnapshot Current { get; } = current;

        public Action<LaneAssignmentsSnapshot> OnChange { get; } = onChange;

        public void Dispose() => owner.Remove(this, watched);
    }
}

internal static partial class LaneAssignmentsFeedLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Lane assignments for tournament {TournamentId} could not be read; trying again.")]
    public static partial void LogLaneReadFailed(this ILogger<LaneAssignmentsFeed> logger, string tournamentId, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Lane updates for tournament {TournamentId} stopped.")]
    public static partial void LogLaneFeedStopped(this ILogger<LaneAssignmentsFeed> logger, string tournamentId, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "An open page could not take a lane update for tournament {TournamentId}.")]
    public static partial void LogLanePageFailed(this ILogger<LaneAssignmentsFeed> logger, string tournamentId, Exception exception);
}