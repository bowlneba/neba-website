# Live lane assignments on the tournament page (#310)

Shows each squad's bowlers and lanes on the public tournament page, and updates open pages within about two seconds of the website saving a change. It also sets the website's pattern for live updates, which later pages reuse. "The Software" below means the management software (`nebamgmt-v3`).

## Implementing this plan

### Read first

1. This section.
2. "Decisions locked in during scoping", and "What the visitor sees" and "Defaults" in Phase 2.
3. The commit plan.
4. For each commit, only the sections in the map below, and the "Not checked" list of its phase.

Do not read the whole file. It is about 3100 lines, mostly code.

### When two parts disagree

Decisions come first, then the notes, the code drafts, and last #310 and older docs. Where a name here does not match the repository, the repository wins: use its name and fix this file in the same commit. Text marked *supersedes* replaces the older text it names.

### State of the drafts

- No code here has been compiled or run. Warnings are errors in this repository, so expect small analyzer fixes.
- Each file holds one type, even where a block here shows several.
- Two guesses to settle early: whether EF can translate the null check on `LaneAssignment` (commit 6, with a fallback in the text), and whether `RemoveAllResilienceHandlers` works on a plain named client (commit 10).
- The .NET event stream parser should ignore the empty `retry:` line that FastEndpoints writes. A test in commit 10 proves it.

### For each commit

1. Read its entry in the commit plan and its sections.
2. Make the changes and their tests in this session.
3. Run `dotnet build`, then only that area's tests, once:
   - `dotnet test --filter-class "*LiveUpdateHubTests"`, or `--filter-trait "Component=..."` for an area. A project with no match exits with code 8; read each project's summary line.
   - `npx playwright test LaneAssignments` for a browser spec.
   - Show failures, not whole logs. Integration tests need Docker running.
4. Fix what fails. If the code moved away from this file, fix this file too.
5. Stage the files by name, never `git add -A`. Commit with the subject given and the attribution lines the session provides.
6. Tick the box under Progress. The tick goes in with the next commit; the last one goes in with the format commit.

### Do not

- Use subagents to build. This file already holds what they would need.
- Add a feature flag or an off switch, Redis, a table or migration, a new permission, a domain event or a background job for the message.
- Cache the list with `IFusionCache`.
- Return or show whether a bowler has paid, a bowler ID, or a count that gives it away.
- Group bowlers by team, show an "it is over" note, highlight search matches in place of filtering, or add a link to the list.
- Rename `#blazor-reconnect-modal`.
- Edit `nebamgmt-v3`, push, or open a pull request without being asked.

### Before specific commits

- **3 and 4:** both use Postgres `LISTEN` and `pg_notify`. The test containers are enough.
- **4:** read `PooledAuditSaveChangesInterceptor` first. This interceptor follows its shape.
- **8:** do not deploy. The change takes effect at the next one, and the deploy's what-if check will report it.
- **14:** check that mock ID `01JX0000000000000000000074` is still free.
- **18:** the load test runs against staging, by a person, before release. Write it and check that it starts; do not run it at full size.

No secret or license is needed.

### Which sections each commit needs

| Commit | Sections |
| --- | --- |
| 1 | None. This file and the mockup |
| 2 | Contracts: `StreamTournamentChanges`. Live updates: `LiveUpdate`, `LiveUpdateMetrics`, `LiveUpdateHub`, `LiveUpdateStream` |
| 3 | Live updates: `LiveUpdateListener`, `LiveUpdatesConfiguration` (API) |
| 4 | Database (Phase 1). Tests: "The interceptor" |
| 5 | Rate limiting |
| 6 | Contracts: `ListLaneAssignments`, `ITournamentsApi.cs`. "`Features/Tournaments/ListLaneAssignments/`". Tests: "New factories" |
| 7 | "`Features/Tournaments/StreamTournamentChanges/`" |
| 8 | Hosting |
| 9 | Docs (Phase 1) |
| 10 | "Live updates in the web server". Docs (Phase 2) for the learnings entry |
| 11 | "The feed": view models, mapping, `SquadOrder`, `LaneChanges` |
| 12 | "The feed": `LaneAssignmentsFeed.cs` |
| 13 | "The page": `EasternTime`, `LiveStatus` |
| 14 | Tests (Phase 2): "Mock API" |
| 15 | "What the visitor sees". "The page": `LaneAssignments`, `LaneSquad`, "Styles". The mockup |
| 16 | "The page": `TournamentDetail.razor`. Tests (Phase 2): `LaneAssignments.spec.ts` |
| 17 | Docs (Phase 2): the help page |
| 18 | Docs in both phases. Tests (Phase 2): "Load test" |
| 19 | None |

For every commit from 2 to 7, "The rest" under Tests in Phase 1 lists what its tests cover. From 10 to 16, the table under Tests in Phase 2 does.

### Mockup

`docs/plans/mockups/live-lane-assignments/option-2-board.html` is the chosen design. Commits 13, 15 and 16 use it. Open it from disk; its dark box switches the states. Compare the built page with it in light, dark and at 375 pixels wide.

### Progress

- [x] 1. Plan live lane assignments
- [x] 2. Track live update streams by tournament
- [x] 3. Listen for live updates from every API copy
- [x] 4. Send a live update when a save changes lanes
- [x] 5. Let a full bowling center open a tournament's page
- [x] 6. Add an endpoint to list a tournament's lane assignments
- [x] 7. Add an endpoint that streams a tournament's changes
- [x] 8. Keep each visitor on one copy of the website
- [x] 9. Document how live updates reach the web server
- [x] 10. Read a tournament's change stream on the web server
- [x] 11. Work out squad order and lane changes
- [x] 12. Share one lane list among every open page
- [x] 13. Add an indicator for pages that update by themselves
- [x] 14. Teach the mock API about lanes
- [x] 15. Add the lane assignments section
- [x] 16. Show lane assignments on the tournament page
- [x] 17. Explain how to find your lane
- [x] 18. Record the steps to release live lane assignments
- [x] 19. Run dotnet format

## Decisions locked in during scoping

All dated 2026-12-23 and made by the product owner unless marked as a default.

### How a change reaches a page

1. A registration job, or any other save, commits a change.
2. Right after the save, the API sends one Postgres notification that names the tournament. It carries no lane data.
3. Every API copy listens for these and tells the streams it holds for that tournament.
4. Every web server copy with an open page for that tournament holds one stream from the API. It hears "changed", reads the list once, and updates its open pages over the connection each page already has.

- The web server reads the stream, not the phone. *Supersedes* the part of D-30 in `docs/design/tournament-portal/README.md` that has the browser reading it. Reasons: the page already holds a connection to the web server, and the API's per-address limit would refuse a center full of phones.
- Postgres carries the message between API copies. Redis was turned down: it is one more paid resource.
- The message is sent by the save itself, not by a second background job, so it does not wait in the queue again. It is a signal, not a domain event: it does not go through `IDomainEventPublisher`. A lost message is caught by the 60-second check.
- The model is the live lane page in `bowlingmegabucks/tournament-director`: a message says that something changed and never what, the reader asks again, a heartbeat goes out every 25 seconds, and messages within one second join into one. That app runs as one copy, so it needs no step 3.

### Targets

| Area | Target |
| --- | --- |
| Delay | Open pages normally change within 2 seconds of the save. The wait for a job to start is accepted and not counted. |
| Load | 300 pages open on one tournament, 200 of them behind one address. All 200 can open the page within one minute without being refused. Measured before release by the load test in the Phase 2 tests. |
| Reads | One database read per change for each web server copy, not one per phone. The list does not use `IFusionCache`: each API copy keeps its own memory cache and nothing clears the others. |
| Consistency | Late, repeated or out-of-order messages do no harm, because the page reads the whole list again. The page changes nothing, so there are no edit conflicts. |
| Failure | The last list stays up with the time it was last read. The web server asks again every 15 seconds while the stream is down, and every 60 seconds while it is up in case a message was lost. A failed list leaves the rest of the page working. A failed message never fails or undoes a save, and holds it up for 2 seconds at most. |
| Ending | The API stops giving out names as soon as the tournament is Completed, Truncated or Cancelled. Open pages drop the list within the delay above, or 60 seconds if the message was lost. |
| Privacy | Squad time, bowler name, lane and letter only. No bowler ID, membership or payment. No new kind of private data. |
| Retention | Nothing new is stored. |

### Who and when

- Every bowler with a lane shows, paid or reserved. A bowler with no lane is not listed.
- A lane shows as soon as it is assigned, even days ahead.
- There is no switch to turn the list off. *Supersedes* D-35 and the feature flag rule that was in #310. Taking the list down during an event takes a deploy.
- The list does not mark a bowler who has only reserved. A mark would tell the room who has not paid. Settles #310's Q17 and keeps D-32.

### Access

- The list and the stream are public, with no sign-in. No new permission, policy or role.
- Each API copy holds at most 500 streams, and at most 100 from one address, because the stream is open to anyone.
- Staff see the same list here. Their own page is #367.

### The page

- A "Lane assignments" section on the tournament page. It shows for every Scheduled tournament. Until a bowler has a lane it says "No lanes are assigned yet. This list fills in by itself as they are."
- Squads are stacked. The current or next one is first and open, then later squads, then earlier ones, all closed. The current squad is the last one to start, until an hour before the next one.
- One row for each pair of lanes, with "1-2" large at the left: an odd lane and the next even one. *Supersedes* the cards in #310's layout comment, after both were mocked up. Bowlers are in lane then letter order and show the letter alone, because a letter is used once on a pair.
- The same list for every format, with no teams. Showing who is on a team for Baker, doubles and trios is a follow-up, for when the website assigns lanes for teams.
- One search box covers every squad and filters as the visitor types. Squads with a match open. The filter is each visitor's own view: the server always holds the full list, a change to a bowler the filter hides shows nothing, and clearing the filter shows it. The count is "2 bowlers match", never "2 of 65". Filtering was chosen over highlighting after both were mocked up.
- A change in a closed squad says nothing either. An update never clears the filter, moves the page or closes a squad the visitor opened. Changed rows are briefly highlighted.
- A Completed, Truncated or Cancelled tournament has no lane section at all, and on an open page the section goes away. *Supersedes* the "tournament is over" note in #310.

### The live indicator

One shared component, used by every later page that is pushed updates over a stream or a WebSocket. It is not for ordinary Blazor pages.

| State | Text |
| --- | --- |
| Before the first read | "Loading lane assignments…" in the section, and no indicator |
| Live | "Live: lane changes show here as they happen." |
| Just changed | "Updated: lanes 5-6" for a few seconds. Only lanes the visitor can see: in an open squad, and matching the search. |
| Reconnecting | "Reconnecting… Last updated 9:42 AM." |
| Off | "Live updates are off. Reload the page to see changes. Last updated 9:42 AM." |

The words carry the meaning, not the dot's color, and a screen reader hears each change of state. The indicator covers the link between the web server and the API. When the phone loses the web server, Blazor's own reconnect overlay covers the page. A phone that wakes up should return to a current list without a manual reload: Blazor tries again when the page becomes visible, and reloads the page itself when the server no longer knows it. A reload clears the search.

### Defaults taken after review, 2026-12-23

- One address can hold at most 100 streams on an API copy, so that an outsider cannot take every place.
- Sending the message can hold a save for at most 2 seconds.
- A deleted tournament counts as ended: its section goes away from open pages.

### Later pages that use this

- Everything pushed to a page uses `LiveUpdates`: a new kind on the same stream, not a second stream. Public squad scores (#311) are next.
- Each stream belongs to one tournament. A live page about something else needs a change to how streams are keyed; that waits for a real case.
- Staff pages in the Tournament Portal that are ordinary Blazor pages (#367) reuse the same reader, with no second connection.
- Score entry by several people is open: #368's Q11. Tournament Director does it with one HTTP save per score and a one-way stream, with no WebSocket. D-30 names a WebSocket (SignalR). The save hook, the Postgres message and the listener serve either.

### The Software

No change is needed for this ticket. It depends on the change described in the prompt in `docs/plans/registrations-from-software.md` (#309). On 2026-12-23 no local branch of `nebamgmt-v3` called the registration routes. Until that is released, changes reach the website only through the Monday sync.

## Phase 1: API

**Status: approved 2026-12-23.** Nothing here has been compiled or run. Library members were checked against the installed packages (FastEndpoints 9.0.0, Npgsql, Azure.Provisioning.AppContainers 1.2.0) and helper names against the repository on 2026-12-23.

No domain change, no new domain event, and no table, column, index or migration.

### Live updates (new folder `src/Neba.Api/LiveUpdates/`)

Shared plumbing. It knows about tournaments, because there is one stream for each tournament, but not about lanes.

#### `LiveUpdate.cs`

```csharp
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.LiveUpdates;

/// <summary>
/// Says that something about a tournament changed, never what. The reader asks for the data again.
/// </summary>
internal sealed record LiveUpdate(TournamentId TournamentId, string Kind)
{
    /// <summary>The Postgres channel every API copy listens on.</summary>
    public const string Channel = "live_updates";

    private const char Separator = ':';

    /// <summary>The text sent through Postgres.</summary>
    public string ToPayload()
        => $"{TournamentId.Value}{Separator}{Kind}";

    /// <summary>Reads a payload back; null when it is not one of ours.</summary>
    public static LiveUpdate? FromPayload(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var parts = payload.Split(Separator);

        return parts is [var id, { Length: > 0 } kind] && Ulid.TryParse(id, out _)
            ? new LiveUpdate(new TournamentId(id), kind)
            : null;
    }
}
```

The kinds are in Contracts (`TournamentChangeKinds`), because the website reads them too.

#### `LiveUpdateMetrics.cs`

Static, like `SecurityMetrics`. The telemetry setup already collects `Neba.*`.

```csharp
using System.Diagnostics.Metrics;

namespace Neba.Api.LiveUpdates;

internal static class LiveUpdateMetrics
{
    private static readonly Meter Meter = new("Neba.Api.LiveUpdates");

    private static readonly UpDownCounter<long> OpenStreams
        = Meter.CreateUpDownCounter<long>("neba.live_updates.open_streams", description: "Live update streams open on this copy.");

    private static readonly Counter<long> Received
        = Meter.CreateCounter<long>("neba.live_updates.received", description: "Live update messages received from Postgres.");

    public static void StreamOpened() => OpenStreams.Add(1);

    public static void StreamClosed() => OpenStreams.Add(-1);

    public static void MessageReceived(string kind) => Received.Add(1, new KeyValuePair<string, object?>("kind", kind));
}
```

#### `LiveUpdateHub.cs`

```csharp
using System.Threading.Channels;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.LiveUpdates;

/// <summary>
/// The live update streams open on this copy of the API, by tournament.
/// </summary>
internal sealed class LiveUpdateHub
{
    /// <summary>
    /// The most streams one copy holds. A copy of the website needs one for each tournament being watched, so only
    /// misuse reaches this: the stream is open to anyone.
    /// </summary>
    internal const int MaxStreams = 500;

    /// <summary>
    /// The most streams one address holds, so that one outsider cannot take every place. A copy of the website opens
    /// all of its streams from one address, one for each tournament being watched.
    /// </summary>
    internal const int MaxStreamsPerAddress = 100;

    // The reader asks for everything again, so one waiting message of a kind is as good as ten.
    private const int MaxWaitingMessages = 16;

    private readonly Lock _gate = new();
    private readonly Dictionary<TournamentId, HashSet<Subscription>> _byTournament = [];
    private readonly Dictionary<string, int> _byAddress = [];
    private int _count;

    /// <summary>
    /// Starts listening for a tournament; null when this copy, or this address's share of it, is full. Dispose it to stop.
    /// </summary>
    public Subscription? Subscribe(TournamentId tournamentId, string address)
    {
        var subscription = new Subscription(this, tournamentId, address);

        lock (_gate)
        {
            var fromAddress = _byAddress.GetValueOrDefault(address);

            if (_count >= MaxStreams || fromAddress >= MaxStreamsPerAddress)
            {
                return null;
            }

            if (!_byTournament.TryGetValue(tournamentId, out var subscriptions))
            {
                _byTournament[tournamentId] = subscriptions = [];
            }

            subscriptions.Add(subscription);
            _byAddress[address] = fromAddress + 1;
            _count++;
        }

        LiveUpdateMetrics.StreamOpened();

        return subscription;
    }

    /// <summary>Hands a message to every stream for its tournament.</summary>
    public void Publish(LiveUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        lock (_gate)
        {
            if (!_byTournament.TryGetValue(update.TournamentId, out var subscriptions))
            {
                return;
            }

            foreach (var subscription in subscriptions)
            {
                subscription.Write(update.Kind);
            }
        }
    }

    /// <summary>Tells every stream that anything may have changed, after messages may have been missed.</summary>
    public void PublishEverything()
    {
        lock (_gate)
        {
            foreach (var subscription in _byTournament.Values.SelectMany(subscriptions => subscriptions))
            {
                foreach (var kind in TournamentChangeKinds.All)
                {
                    subscription.Write(kind);
                }
            }
        }
    }

    private void Remove(Subscription subscription)
    {
        lock (_gate)
        {
            if (!_byTournament.TryGetValue(subscription.TournamentId, out var subscriptions)
                || !subscriptions.Remove(subscription))
            {
                return;
            }

            if (subscriptions.Count == 0)
            {
                _byTournament.Remove(subscription.TournamentId);
            }

            if (--_byAddress[subscription.Address] == 0)
            {
                _byAddress.Remove(subscription.Address);
            }

            _count--;
        }

        LiveUpdateMetrics.StreamClosed();
    }

    /// <summary>One open stream's place in the hub.</summary>
    internal sealed class Subscription(LiveUpdateHub hub, TournamentId tournamentId, string address) : IDisposable
    {
        // DropWrite never blocks the sender. A full channel already holds a message the reader has yet to act on.
        private readonly Channel<string> _kinds = Channel.CreateBounded<string>(
            new BoundedChannelOptions(MaxWaitingMessages) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

        public TournamentId TournamentId { get; } = tournamentId;

        public string Address { get; } = address;

        public ChannelReader<string> Kinds => _kinds.Reader;

        public void Write(string kind) => _kinds.Writer.TryWrite(kind);

        public void Dispose()
        {
            hub.Remove(this);
            _kinds.Writer.TryComplete();
        }
    }
}
```

When a second kind is added, check `MaxWaitingMessages` again: a channel full of one kind would drop the other.

#### `LiveUpdateStream.cs`

Kept out of the endpoint so it can be tested with a fake clock.

```csharp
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

        var next = kinds.WaitToReadAsync(ct).AsTask();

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

            next = kinds.WaitToReadAsync(ct).AsTask();
        }
    }

    private static StreamItem Item(string eventName, TournamentChangedEvent data)
        => new(id: null, eventName, data, retry: null);
}
```

FastEndpoints writes `id:` and `retry:` lines even when they are null. An empty `retry` is ignored by the format's rules. Check that the .NET parser used in Phase 2 ignores it too; if not, pass a number.

#### `LiveUpdateListener.cs`

```csharp
using Npgsql;

namespace Neba.Api.LiveUpdates;

/// <summary>
/// Listens for messages from every copy of the API, over one Postgres connection of its own.
/// </summary>
internal sealed class LiveUpdateListener(
    NpgsqlDataSource dataSource,
    LiveUpdateHub hub,
    TimeProvider timeProvider,
    ILogger<LiveUpdateListener> logger)
    : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    // A connection that only waits never notices that the other end is gone, so ask now and then.
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(30);
    private const int PingTimeoutSeconds = 5;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ListenAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // Live updates must come back after any failure, and must never stop the API.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                logger.LogListenerDisconnected(ex);
            }

            await Task.Delay(RetryDelay, timeProvider, stoppingToken);
        }
    }

    private async Task ListenAsync(CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        connection.Notification += OnNotification;

        await using (var listen = new NpgsqlCommand($"LISTEN {LiveUpdate.Channel}", connection))
        {
            await listen.ExecuteNonQueryAsync(ct);
        }

        logger.LogListening();

        // Postgres does not replay what was sent while nobody listened.
        hub.PublishEverything();

        await using var ping = new NpgsqlCommand("SELECT 1", connection) { CommandTimeout = PingTimeoutSeconds };

        while (true)
        {
            if (!await connection.WaitAsync(PingInterval, ct))
            {
                await ping.ExecuteNonQueryAsync(ct);
            }
        }
    }

    private void OnNotification(object sender, NpgsqlNotificationEventArgs e)
    {
        if (LiveUpdate.FromPayload(e.Payload) is not { } update)
        {
            logger.LogUnreadableMessage();
            return;
        }

        LiveUpdateMetrics.MessageReceived(update.Kind);
        hub.Publish(update);
    }
}

internal static partial class LiveUpdateListenerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Listening for live updates.")]
    public static partial void LogListening(this ILogger<LiveUpdateListener> logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The live update listener lost its connection; trying again.")]
    public static partial void LogListenerDisconnected(this ILogger<LiveUpdateListener> logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A live update message could not be read; ignored.")]
    public static partial void LogUnreadableMessage(this ILogger<LiveUpdateListener> logger);
}
```

The channel name is a constant, so the `LISTEN` text needs no parameter (Postgres takes none there); expect an analyzer warning to suppress with that reason.

#### `LiveUpdatesConfiguration.cs`

```csharp
namespace Neba.Api.LiveUpdates;

internal static class LiveUpdatesConfiguration
{
    extension(IServiceCollection services)
    {
        public void AddLiveUpdates()
        {
            services.AddSingleton<LiveUpdateHub>();
            services.AddHostedService<LiveUpdateListener>();
        }
    }
}
```

Edit `InfrastructureConfiguration.cs`: `builder.Services.AddLiveUpdates();` after `AddBackgroundJobs(...)`.

### Database

#### `Database/Interceptors/LiveUpdateInterceptor.cs` (new)

```csharp
using System.Runtime.CompilerServices;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.LiveUpdates;

namespace Neba.Api.Database.Interceptors;

/// <summary>
/// Tells every copy of the API that a tournament's lanes may have changed, right after the save that changed them.
/// </summary>
/// <remarks>
/// It is a signal, not a domain event: no job runs for it, and a lost one is made up for by the readers, which ask
/// again now and then. It uses the save's own connection, so inside a transaction Postgres sends it on commit.
/// <c>ExecuteUpdate</c>, <c>ExecuteDelete</c> and the synchronous <c>SaveChanges</c> do not pass through here.
/// </remarks>
internal sealed class LiveUpdateInterceptor(ILogger<LiveUpdateInterceptor> logger)
    : SaveChangesInterceptor
{
    // The database's own retries could otherwise hold the caller for the better part of a minute.
    internal static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(2);

    // One interceptor serves every pooled context, so what a save changed is kept by context
    // (see PooledAuditSaveChangesInterceptor).
    private readonly ConditionalWeakTable<DbContext, Changes> _changes = [];

    // Noted before the save: afterward EF no longer knows what changed, and has let go of what was removed.
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context)
        {
            // Replaces what a failed save left behind.
            _changes.Remove(context);

            var changes = Changes.In(context);

            if (changes.Any)
            {
                _changes.Add(context, changes);
            }
        }

        return ValueTask.FromResult(result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context && _changes.TryGetValue(context, out var changes))
        {
            _changes.Remove(context);
            await SendAsync(context, changes);
        }

        return result;
    }

    private async Task SendAsync(DbContext context, Changes changes)
    {
        try
        {
            // The save is done, so a caller that gave up must not stop the message. Only the clock does.
            using var timeout = new CancellationTokenSource(SendTimeout);
            var tournamentIds = await FindTournamentsAsync(context, changes, timeout.Token);

            var payloads = tournamentIds
                .Select(id => new LiveUpdate(id, TournamentChangeKinds.Lanes).ToPayload())
                .ToArray();

            await context.Database.ExecuteSqlAsync(
                $"SELECT pg_notify({LiveUpdate.Channel}, payload) FROM unnest({payloads}) AS payload",
                timeout.Token);
        }
#pragma warning disable CA1031 // The save already succeeded; a lost message must not make it look failed.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogLiveUpdateNotSent(ex);
        }
    }

    private static async Task<IReadOnlyCollection<TournamentId>> FindTournamentsAsync(
        DbContext context, Changes changes, CancellationToken ct)
    {
        if (changes.SquadIds.Count == 0)
        {
            return changes.TournamentIds;
        }

        var fromSquads = await context.Set<Tournament>()
            .AsNoTracking()
            .Where(tournament => tournament.Squads.Any(squad => changes.SquadIds.Contains(squad.Id)))
            .Select(tournament => tournament.Id)
            .ToListAsync(ct);

        return [.. changes.TournamentIds.Union(fromSquads)];
    }

    private sealed record Changes(IReadOnlyCollection<TournamentId> TournamentIds, IReadOnlyCollection<SquadId> SquadIds)
    {
        public bool Any => TournamentIds.Count > 0 || SquadIds.Count > 0;

        public static Changes In(DbContext context)
        {
            var tracker = context.ChangeTracker;

            var squadIds = tracker.Entries<Registration>()
                .Where(entry => IsChanged(entry.State))
                .Select(entry => entry.Entity.SquadId)
                .Distinct()
                .ToList();

            // A squad is only ever changed through its tournament, which is then tracked beside it.
            var squadsChanged = tracker.Entries<Squad>().Any(entry => IsChanged(entry.State));

            var tournamentIds = tracker.Entries<Tournament>()
                .Where(entry => squadsChanged || IsChanged(entry.State))
                .Select(entry => entry.Entity.Id)
                .ToList();

            return new Changes(tournamentIds, squadIds);
        }

        private static bool IsChanged(EntityState state)
            => state is EntityState.Added or EntityState.Modified or EntityState.Deleted;
    }
}

internal static partial class LiveUpdateInterceptorLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "A live update could not be sent. Open pages catch up on their next check.")]
    public static partial void LogLiveUpdateNotSent(this ILogger<LiveUpdateInterceptor> logger, Exception exception);
}
```

- Any change to a tournament sends a message, not only its status. An extra message costs one read, and a list of properties to watch would go stale.
- Inside a caller's own transaction, a failed statement would make Postgres refuse the commit. No code saves these tables inside its own transaction today. Say so in the learnings file.

#### `Database/DatabaseConfiguration.cs` (edit)

```csharp
var liveUpdates = sp.GetRequiredService<LiveUpdateInterceptor>();
// ...
AddInterceptorsThenExceptionProcessor(options, slowQuery, queryTag, domainEvents, audit, liveUpdates);
// ...
builder.Services.AddSingleton<LiveUpdateInterceptor>();
```

### Contracts (`src/Neba.Api.Contracts/Tournaments/`)

#### `ListLaneAssignments/LaneAssignmentsResponse.cs`

```csharp
namespace Neba.Api.Contracts.Tournaments.ListLaneAssignments;

/// <summary>A tournament's lane assignments, by squad.</summary>
public sealed record LaneAssignmentsResponse
{
    /// <summary>Whether the tournament is over. Its lane assignments are then no longer given out.</summary>
    public required bool HasEnded { get; init; }

    /// <summary>The squads in the order they bowl; empty once the tournament is over.</summary>
    public required IReadOnlyCollection<SquadLaneAssignmentsResponse> Squads { get; init; }
}
```

#### `ListLaneAssignments/SquadLaneAssignmentsResponse.cs`

```csharp
namespace Neba.Api.Contracts.Tournaments.ListLaneAssignments;

/// <summary>One squad and the bowlers who have a lane in it.</summary>
public sealed record SquadLaneAssignmentsResponse
{
    /// <summary>The squad's ID.</summary>
    public required string SquadId { get; init; }

    /// <summary>When the squad starts, with the offset of Eastern time on that day.</summary>
    public required DateTimeOffset StartsAt { get; init; }

    /// <summary>The bowlers in lane then spot order. A bowler with no lane is left out.</summary>
    public required IReadOnlyCollection<LaneAssignmentResponse> Bowlers { get; init; }
}
```

#### `ListLaneAssignments/LaneAssignmentResponse.cs`

```csharp
namespace Neba.Api.Contracts.Tournaments.ListLaneAssignments;

/// <summary>Where one bowler starts. Holds nothing else about the bowler: anyone can read it.</summary>
public sealed record LaneAssignmentResponse
{
    /// <summary>The lane number.</summary>
    public required int LaneNumber { get; init; }

    /// <summary>The spot, one or two capital letters. Used once on a pair of lanes.</summary>
    public required string SpotLetter { get; init; }

    /// <summary>The bowler's display name.</summary>
    public required string BowlerName { get; init; }
}
```

#### `StreamTournamentChanges/TournamentChangedEvent.cs`, `TournamentChangeKinds.cs`, `TournamentStreamEvents.cs`

```csharp
namespace Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

/// <summary>Says that something about a tournament changed. It never says what: read it again.</summary>
public sealed record TournamentChangedEvent
{
    /// <summary>The data sent with an event that reports no change.</summary>
    public static TournamentChangedEvent None { get; } = new() { Kind = string.Empty };

    /// <summary>What to read again; one of <see cref="TournamentChangeKinds"/>. Ignore one you do not know.</summary>
    public required string Kind { get; init; }
}
```

```csharp
namespace Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

/// <summary>What a change message can be about.</summary>
public static class TournamentChangeKinds
{
    /// <summary>The lane assignments, the squads, or whether the tournament is over.</summary>
    public const string Lanes = "lanes";

    /// <summary>Every kind.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Lanes];
}
```

```csharp
namespace Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

/// <summary>The event names on a tournament's change stream.</summary>
public static class TournamentStreamEvents
{
    /// <summary>First on every stream. Read the data after this one, so no change is missed.</summary>
    public const string Listening = "listening";

    /// <summary>Something changed.</summary>
    public const string Changed = "changed";

    /// <summary>Nothing changed, and the stream is still open.</summary>
    public const string Heartbeat = "heartbeat";
}
```

#### `ITournamentsApi.cs` (edit)

```csharp
/// <summary>
/// Gets each squad's bowlers with their lanes. Empty once the tournament is over.
/// </summary>
/// <param name="tournamentId">The tournament's ID.</param>
/// <param name="cancellationToken">A token to cancel the operation.</param>
[Get("/tournaments/{tournamentId}/lane-assignments")]
Task<IApiResponse<LaneAssignmentsResponse>> ListLaneAssignmentsAsync(
    string tournamentId,
    CancellationToken cancellationToken = default);
```

Refit does not read event streams, so the website's stream reader is in Phase 2.

### `Features/Tournaments/ListLaneAssignments/` (new)

#### Request and validator

```csharp
using FastEndpoints;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed class ListLaneAssignmentsRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }
}
```

```csharp
using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed class ListLaneAssignmentsRequestValidator : Validator<ListLaneAssignmentsRequest>
{
    public ListLaneAssignmentsRequestValidator()
    {
        RuleFor(r => r.TournamentId)
            .NotEmpty()
            .WithErrorCode("ListLaneAssignmentsRequest.TournamentIdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("ListLaneAssignmentsRequest.TournamentIdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.");
    }
}
```

#### Query and DTOs

```csharp
using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

/// <summary>
/// Not an <c>ICachedQuery</c> on purpose: each copy of the API keeps its own memory cache, so another copy would go on
/// giving out old lanes after a change. The website reads once for each change, not once for each visitor.
/// </summary>
internal sealed record ListLaneAssignmentsQuery
    : IQuery<ErrorOr<LaneAssignmentsDto>>
{
    public required TournamentId Id { get; init; }
}
```

```csharp
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed record LaneAssignmentsDto
{
    public required bool HasEnded { get; init; }

    public required IReadOnlyCollection<SquadLaneAssignmentsDto> Squads { get; init; }
}

internal sealed record SquadLaneAssignmentsDto
{
    public required SquadId SquadId { get; init; }

    public required DateTimeOffset StartsAt { get; init; }

    public required IReadOnlyCollection<LaneAssignmentDto> Bowlers { get; init; }
}

internal sealed record LaneAssignmentDto
{
    public required int LaneNumber { get; init; }

    public required string SpotLetter { get; init; }

    public required string BowlerName { get; init; }
}
```

One file each, as the folder's neighbors do.

#### `ListLaneAssignmentsQueryHandler.cs`

```csharp
using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed class ListLaneAssignmentsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListLaneAssignmentsQuery, ErrorOr<LaneAssignmentsDto>>
{
    public async Task<ErrorOr<LaneAssignmentsDto>> HandleAsync(
        ListLaneAssignmentsQuery query, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == query.Id)
            .Select(tournament => new
            {
                tournament.Status,
                Squads = tournament.Squads
                    .Select(squad => new { squad.Id, squad.BowlingDateTimeUtc })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(query.Id);
        }

        // Every other status is an end: Completed, Truncated or Cancelled.
        if (tournament.Status != TournamentStatus.Scheduled)
        {
            return new LaneAssignmentsDto { HasEnded = true, Squads = [] };
        }

        var squadIds = tournament.Squads.Select(squad => squad.Id).ToList();

        // Reserved bowlers are listed like paid ones. The answer must not say, or hint, who has not paid.
        var rows = await appDbContext.Registrations
            .AsNoTracking()
            .Where(registration => squadIds.Contains(registration.SquadId) && registration.LaneAssignment != null)
            .Select(registration => new
            {
                registration.SquadId,
                registration.LaneAssignment!.LaneNumber,
                registration.LaneAssignment.SpotLetter,
                registration.Bowler.Name
            })
            .ToListAsync(cancellationToken);

        var bySquad = rows.ToLookup(row => row.SquadId);

        return new LaneAssignmentsDto
        {
            HasEnded = false,
            Squads =
            [
                .. tournament.Squads
                    .OrderBy(squad => squad.BowlingDateTimeUtc)
                    .Select(squad => new SquadLaneAssignmentsDto
                    {
                        SquadId = squad.Id,
                        StartsAt = TimeZoneInfo.ConvertTime(squad.BowlingDateTimeUtc, EasternTimeZone.Instance),
                        Bowlers =
                        [
                            // Sorted here, not in SQL, so the order does not depend on the database collation.
                            .. bySquad[squad.Id]
                                .OrderBy(row => row.LaneNumber)
                                .ThenBy(row => row.SpotLetter.Length)
                                .ThenBy(row => row.SpotLetter, StringComparer.Ordinal)
                                .ThenBy(row => row.Name.LastName, StringComparer.OrdinalIgnoreCase)
                                .ThenBy(row => row.Name.FirstName, StringComparer.OrdinalIgnoreCase)
                                .Select(row => new LaneAssignmentDto
                                {
                                    LaneNumber = row.LaneNumber,
                                    SpotLetter = row.SpotLetter,
                                    BowlerName = row.Name.ToDisplayName()
                                })
                        ]
                    })
            ]
        };
    }
}
```

`registration.LaneAssignment != null` is the first null check on this optional complex property in a query. If EF cannot translate it, filter on `EF.Property<short?>` of the lane number, and keep the test.

#### `ListLaneAssignmentsEndpoint.cs`

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.ListLaneAssignments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.RateLimiting;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed class ListLaneAssignmentsEndpoint(
    IQueryHandler<ListLaneAssignmentsQuery, ErrorOr<LaneAssignmentsDto>> queryHandler)
    : Endpoint<ListLaneAssignmentsRequest, LaneAssignmentsResponse>
{
    public override void Configure()
    {
        Get("{id}/lane-assignments");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

        AllowAnonymous();

        Description(description => description
            .WithName("ListLaneAssignments")
            .WithTags("Public")
            .Produces<LaneAssignmentsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(ListLaneAssignmentsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListLaneAssignmentsQuery { Id = new TournamentId(req.TournamentId) },
            ct);

        if (result.IsError)
        {
            foreach (var error in result.Errors)
            {
                AddError(error.Description, error.Code);
            }

            await Send.ErrorsAsync(
                result.FirstError.Type == ErrorType.NotFound
                    ? StatusCodes.Status404NotFound
                    : StatusCodes.Status500InternalServerError,
                ct);

            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new LaneAssignmentsResponse
            {
                HasEnded = result.Value.HasEnded,
                Squads = [.. result.Value.Squads.Select(squad => new SquadLaneAssignmentsResponse
                {
                    SquadId = squad.SquadId.Value.ToString(),
                    StartsAt = squad.StartsAt,
                    Bowlers = [.. squad.Bowlers.Select(bowler => new LaneAssignmentResponse
                    {
                        LaneNumber = bowler.LaneNumber,
                        SpotLetter = bowler.SpotLetter,
                        BowlerName = bowler.BowlerName
                    })]
                })]
            },
            ct);
    }
}
```

#### `ListLaneAssignmentsSummary.cs`

```csharp
using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.ListLaneAssignments;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed class ListLaneAssignmentsSummary
    : Summary<ListLaneAssignmentsEndpoint>
{
    public ListLaneAssignmentsSummary()
    {
        Summary = "Lists a tournament's lane assignments by squad.";
        Description = "Returns every squad in the order they bowl, each with its bowlers that have a lane, by lane then spot. "
            + "Once the tournament is Completed, Truncated or Cancelled it returns no squads. "
            + "Only the display name, lane and spot return. Whether a bowler has paid never does.";

        ExampleRequest = new ListLaneAssignmentsRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

        Response<LaneAssignmentsResponse>(200, "The squads and their lanes, or no squads when the tournament is over.",
            contentType: MediaTypeNames.Application.Json,
            example: new LaneAssignmentsResponse
            {
                HasEnded = false,
                Squads =
                [
                    new SquadLaneAssignmentsResponse
                    {
                        SquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y",
                        StartsAt = new DateTimeOffset(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5)),
                        Bowlers =
                        [
                            new LaneAssignmentResponse { LaneNumber = 1, SpotLetter = "A", BowlerName = "Jane Smith" },
                            new LaneAssignmentResponse { LaneNumber = 2, SpotLetter = "C", BowlerName = "Sam Jones" }
                        ]
                    }
                ]
            });

        Response(400, "The tournament ID is not a 26-character ULID.");
        Response(404, "The tournament was not found.");
        Response(429, "Too many requests from this address.");
    }
}
```

### `Features/Tournaments/StreamTournamentChanges/` (new)

Request and validator: the same as above, named `StreamTournamentChangesRequest` and `StreamTournamentChangesRequestValidator`, with error codes that start with `StreamTournamentChangesRequest.`.

#### Query and handler

```csharp
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.StreamTournamentChanges;

internal sealed record TournamentExistsQuery : IQuery<bool>
{
    public required TournamentId Id { get; init; }
}
```

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.StreamTournamentChanges;

internal sealed class TournamentExistsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<TournamentExistsQuery, bool>
{
    public Task<bool> HandleAsync(TournamentExistsQuery query, CancellationToken cancellationToken)
        => appDbContext.Tournaments
            .AsNoTracking()
            .AnyAsync(tournament => tournament.Id == query.Id, cancellationToken);
}
```

#### `StreamTournamentChangesEndpoint.cs`

```csharp
using System.Net.Mime;

using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.LiveUpdates;
using Neba.Api.Messaging;
using Neba.Api.RateLimiting;

namespace Neba.Api.Features.Tournaments.StreamTournamentChanges;

internal sealed class StreamTournamentChangesEndpoint(
    IQueryHandler<TournamentExistsQuery, bool> queryHandler,
    LiveUpdateHub hub,
    TimeProvider timeProvider)
    : Endpoint<StreamTournamentChangesRequest>
{
    public override void Configure()
    {
        Get("{id}/changes");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

        AllowAnonymous();

        Description(description => description
            .WithName("StreamTournamentChanges")
            .WithTags("Public")
            .Produces<TournamentChangedEvent>(StatusCodes.Status200OK, MediaTypeNames.Text.EventStream)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests)
            .ProducesProblemDetails(StatusCodes.Status503ServiceUnavailable));
    }

    public override async Task HandleAsync(StreamTournamentChangesRequest req, CancellationToken ct)
    {
        var tournamentId = new TournamentId(req.TournamentId);

        if (!await queryHandler.HandleAsync(new TournamentExistsQuery { Id = tournamentId }, ct))
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        using var subscription = hub.Subscribe(tournamentId, RateLimitingConfiguration.ClientIp(HttpContext));

        if (subscription is null)
        {
            AddError("Too many live connections. Try again shortly.", "LiveUpdates.Full");
            await Send.ErrorsAsync(StatusCodes.Status503ServiceUnavailable, ct);
            // Stryker disable once Statement
            return;
        }

        // Both tokens are needed: FastEndpoints hands the stream its own one, which ends it when the API shuts down
        // but not when the reader leaves. ct does that.
        await Send.EventStreamAsync(LiveUpdateStream.ReadAsync(subscription.Kinds, timeProvider, ct), ct);
    }
}
```

`StreamTournamentChangesSummary` follows the one above: "Streams a message each time something about a tournament changes." Its 200 is `Response<TournamentChangedEvent>(200, ..., contentType: MediaTypeNames.Text.EventStream)`, and it lists 400, 404, 429 and 503. The description names the three events and says to read the data after `listening`.

Nothing is needed to keep the stream uncompressed: `text/event-stream` is not among the types ASP.NET Core compresses by default. A test guards it.

### Rate limiting

#### `RateLimiting/RateLimitingConfiguration.cs` (edit)

```csharp
internal const string TournamentPagePolicy = "tournament-page";

// in AddRateLimiting:
// A bowling center's visitors share one address, and a full squad opens the tournament's page at once.
var tournamentPageLimit = config.GetLimit("TournamentPage", 600, 60);

options.AddPolicy(TournamentPagePolicy,
    context => TournamentPagePartition(context, tournamentPageLimit, authenticatedLimit));
```

```csharp
private static RateLimitPartition<string> TournamentPagePartition(
    HttpContext context, Limit anonymousLimit, Limit authenticatedLimit)
{
    var userId = SignedInClaim(context, ClaimTypes.NameIdentifier);

    return userId is not null
        ? FixedWindow($"tournament-page:user:{userId}", authenticatedLimit)
        : FixedWindow($"tournament-page:{ClientIp(context)}", anonymousLimit);
}
```

`ClientIp` becomes `internal`, because the stream endpoint counts streams by the same address.

`appsettings.json`: `"TournamentPagePermitLimit": 600, "TournamentPageWindowSeconds": 60` under `RateLimiting`.

Two existing endpoints also get `.RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy)`, because the page calls them once for each visitor:

- `GetTournament/GetTournamentEndpoint.cs`
- `ListEligibleBowlers/ListEligibleBowlersEndpoint.cs` (an Invitational's page)

The four share one allowance for each address, since the limit belongs to the policy. 200 visitors who open an Invitational's page in a minute use 400 of the 600. The lane list and the stream use the web server's own address, not a visitor's.

### Hosting (`src/Neba.AppHost/AppHost.cs`, edit)

```csharp
web.PublishAsAzureContainerApp(configureScale + ((_, app) =>
{
    // A Blazor circuit lives on one copy of the site. Without this, a reconnecting visitor can reach a copy that does
    // not know them as soon as a second copy starts.
    app.Configuration.Ingress.StickySessionsAffinity = StickySessionAffinity.Sticky;

    webDomain?.ApplyTo(app);
    webWwwDomain?.ApplyTo(app);
}));
```

Sticky sessions need single revision mode, which ADR-0001 uses. `aspire deploy` in `cd.yml`, `hotfix.yml` and `staging.yml` all build from this file, so no workflow changes. The what-if guard will report the change.

### Tests

All carry `[UnitTest]` or `[IntegrationTest]`, `[Component(...)]`, display names and the three section comments. Polling helpers wait for a condition, never a fixed time.

#### New factories (`tests/Neba.TestFactory/Tournaments/`)

`LaneAssignmentsDtoFactory`, `SquadLaneAssignmentsDtoFactory`, `LaneAssignmentDtoFactory`, `LaneAssignmentsResponseFactory`, `SquadLaneAssignmentsResponseFactory`, `LaneAssignmentResponseFactory`, each with `Create()` and `Bogus(count, seed)`. `Bogus` for a squad gives each bowler a different spot. Defaults: lane 12, spot "A", "Dave Smith", 2025-10-04 09:00 -04:00. `LiveUpdateFactory` (`Create` only) goes in `tests/Neba.TestFactory/LiveUpdates/`. `TournamentChangedEvent` has one field and is built inline.

#### The interceptor (`tests/Neba.Api.Tests/Database/Interceptors/LiveUpdateInterceptorTests.cs`, integration)

A probe listens on its own connection, so the test proves what another copy of the API would hear:

```csharp
private sealed class Probe : IAsyncDisposable
{
    private readonly NpgsqlConnection _connection;
    private readonly List<string> _heard = [];

    private Probe(NpgsqlConnection connection)
    {
        _connection = connection;
        _connection.Notification += (_, e) => _heard.Add(e.Payload);
    }

    public static async Task<Probe> StartAsync(string connectionString, CancellationToken ct)
    {
        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);
        var probe = new Probe(connection);
        await using var listen = new NpgsqlCommand($"LISTEN {LiveUpdate.Channel}", connection);
        await listen.ExecuteNonQueryAsync(ct);

        return probe;
    }

    // Postgres hands over everything already committed before it answers a query, so no waiting is needed.
    public async Task<IReadOnlyList<string>> HeardAsync(CancellationToken ct)
    {
        await using var command = new NpgsqlCommand("SELECT 1", _connection);
        await command.ExecuteNonQueryAsync(ct);

        return [.. _heard];
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
```

```csharp
[Fact(DisplayName = "Moving a bowler to another lane should send one message for the tournament")]
public async Task SaveChangesAsync_ShouldSendOneMessage_WhenLaneChanges()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    var (tournamentId, registrationId) = await SeedRegistrationAsync(ct);
    await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
    await using var db = fixture.CreateDbContext(new LiveUpdateInterceptor(NullLogger<LiveUpdateInterceptor>.Instance));
    var registration = await db.Registrations.SingleAsync(r => r.Id == registrationId, ct);
    registration.UpdateFromLegacy(registration.Status, LaneAssignmentFactory.Create(14, "B"), null);

    // Act
    await db.SaveChangesAsync(ct);

    // Assert
    var payload = (await probe.HeardAsync(ct)).ShouldHaveSingleItem();
    payload.ShouldBe(new LiveUpdate(tournamentId, TournamentChangeKinds.Lanes).ToPayload());
}
```

The same shape for: a registration added; removed; paid; two registrations in one tournament saved together (one message); two tournaments (one each); a squad's time changed; a tournament completed, truncated, cancelled and deleted. And for silence: a save that changes a bowler only, a save that fails, and a transaction rolled back. A committed transaction sends after the commit, not before. A context whose send fails (an extra `DbCommandInterceptor` that throws on `pg_notify`) still saves, and `FakeLogger` holds the warning. One whose send hangs returns within about 2 seconds.

#### The rest

| Test class | Kind | Covers |
| --- | --- | --- |
| `LiveUpdates/LiveUpdateTests` | Unit | Payload there and back; junk, an empty kind and a bad ID read as null |
| `LiveUpdates/LiveUpdateHubTests` | Unit | Only that tournament's streams hear; `PublishEverything` reaches all; stream 501 is refused; stream 101 from one address is refused while another address still gets one; disposing frees its place and is safe twice; a full channel does not block |
| `LiveUpdates/LiveUpdateStreamTests` | Unit, `FakeTimeProvider` | `listening` first; `changed` with its kind; a heartbeat after 25 seconds; ends after 200 seconds; ends when cancelled and when the subscription is disposed |
| `LiveUpdates/LiveUpdateListenerTests` | Integration | Hears another connection's message; after `pg_terminate_backend` on its connection it listens again and tells every stream; an unreadable message is ignored |
| `Legacy/Registrations/RegistrationSyncJobTests` (add one) | Integration | A lane move in the Software ends in one message for the right tournament |
| `ListLaneAssignments/ListLaneAssignmentsQueryHandlerTests` | Integration | Squad order; lanes 1, 2, 10 in number order; A to E on 5 and AA to EE on 6; reserved and paid both listed; no lane left out; a squad with nobody is still there; two bowlers on one spot both show; each ended status gives no squads; unknown tournament; Eastern offset in January and July |
| `ListLaneAssignments/ListLaneAssignmentsEndpointTests` | Unit | Verify snapshot with a fixed seed; the ID reaches the query; 404; 500; an ended tournament |
| `ListLaneAssignments/ListLaneAssignmentsExposureTests` | Unit | The response types have exactly the agreed properties, by reflection, so a new field fails until someone decides it is public |
| Validator, summary and `Configure` tests | Unit | As for `ListEligibleBowlers` |
| `StreamTournamentChanges/StreamTournamentChangesEndpointTests` | Integration, real host as in `RateLimitedEndpointHost` | `text/event-stream`, no `Content-Encoding` when the caller accepts gzip, `listening`, then `changed` after a publish; a reader that leaves frees its place and logs no error; stopping the host ends the stream within 5 seconds; 404; 503 when full |
| `StreamTournamentChanges/TournamentExistsQueryHandlerTests` | Integration | Found and not found |
| `RateLimiting/RateLimitingConfigurationTests` (add rows) | Unit | The two new settings must be above zero |
| `RateLimiting/TournamentPageRateLimitTests` | Integration | By default 200 requests from one address pass on each of the four routes; the policy's own limit applies; `RateLimitedEndpointHost.StartAsync(null, ...)` uses the defaults |
| `AppHost/StickySessionTests` | Integration | The published model gives `web` sticky sessions and not `api`, built as in `AzureMapsWiringTests` |

`InfrastructureConfigurationTests` builds the services: check it still passes with a hosted service that needs a data source. The e2e mock changes in Phase 2, when a page first calls these routes.

### Docs

- New `docs/architecture/live-updates.md`: the path of a message, the two endpoints, the timings, and how to add the next live page (a kind in `TournamentChangeKinds`, what sends it, and what the page reads again).
- New ADR `docs/adr/0013-live-updates.md`, and its row in `docs/adr/README.md`: Postgres messages, the web server reads the stream, no Redis, no job. It says when to look again: more than about 10 API copies, or a message that must not be lost.
- `docs/design/tournament-portal/README.md`: mark D-30 (the browser's part) and D-35 (the flag's part) as superseded, correct the "Live updates" table, and add to the score entry row that the transport is open (#368's Q11) and how Tournament Director does it.
- `docs/learnings/backend.md`, "Live updates": `ExecuteUpdate`, `ExecuteDelete` and the synchronous save send no message; the message is not a domain event; do not save registrations or tournaments inside your own transaction without reading the interceptor.
- `CLAUDE.md`, under Backend, one line: "Live updates: the save interceptor sends the message, never a job or a domain event; `ExecuteUpdate`/`ExecuteDelete` on registrations, squads or tournaments skip it (`docs/architecture/live-updates.md`)."
- `docs/go-live/v1.6.0.md`, a section for #310: the management software change must be live first; check the database's connection limit and use; on staging, watch one stream for ten minutes and check sticky sessions; the load test with its pass marks; time one lane move from save to page.

### Not checked

- Nothing has been compiled. The repository treats warnings as errors, so expect small analyzer fixes.
- Whether the ingress really cuts a stream at 240 seconds while heartbeats flow. The stream ends itself at 200 seconds, so it is safe either way. Check on staging.
- Whether sticky sessions were turned on by hand in Azure. A deploy would undo that.
- The database is a small Burstable server with few connections. This adds one for each API copy, up to 10. Check the limit and current use before release.
- Whether a real center starts on an even lane. The Software pairs lanes from the center's starting lane, and the page pairs an odd lane with the next even one.

### Not in this phase

The page itself, the web server's stream reader and the live indicator (Phase 2). Squad scores (#311), the staff page (#367), teams, and anything that changes a lane.

## Phase 2: UI

**Status: approved 2026-12-23.** Nothing here has been compiled or run. The mockup is confirmed.

No new page and no form, so no `DirtyFormGuard`, page title or menu entry. The section goes on the existing tournament page (`/tournaments/{id}`), which is already interactive and does not prerender.

### Mockup

`docs/plans/mockups/live-lane-assignments/option-2-board.html`, with `lanes.css` and `lanes.js`. Made-up bowlers. The dark "Mockup controls" box is not part of the design: it moves a bowler and shows no lanes yet, loading, a failed first read, each connection state, a squad that has started, an ended tournament, Baker and the dark theme. The page around the section is a shortened stand-in.

### What the visitor sees

| Case | The section |
| --- | --- |
| Scheduled, first read not finished | Heading and "Loading lane assignments…" |
| Scheduled, first read failed | Heading, the indicator ("Reconnecting…") and "The lane assignments could not be loaded." The web server keeps trying, and the rest of the page works |
| Scheduled, no bowler has a lane | Heading and "No lanes are assigned yet. This list fills in by itself as they are." No search. The indicator shows only when it is Reconnecting or Off |
| Scheduled, with lanes | Heading, help button, indicator, search box, squads |
| A squad with no lanes, when another squad has some | Its heading and "No lanes assigned yet." |
| Search with no match | "No bowlers match “smth”." |
| A later read fails | The last list stays, with Reconnecting and the time |
| Completed, Truncated, Cancelled or deleted | No section. On an open page it goes away; the rest of the page still shows what it loaded with |

### Defaults, confirmed 2026-12-23

- **Order while the page is open.** Which squad is first and open is settled when the page opens and does not change until a reload, because moving squads would move the page under the reader. A squad added later goes in by time.
- **Off.** After five minutes with no successful read, the indicator changes from Reconnecting to Off. The web server keeps trying, and it returns to Live if that works.
- **Times** show in Eastern time, squads and "Last updated" alike, not in the phone's own zone.
- **A help page.** `docs/help/find-your-lane.md`, opened by the help button beside the heading.
- **Squad labels.** "Up next", "Later", "Earlier", or "Bowling now" once a squad has started. Default taken while drafting: "Bowling now" becomes "Earlier" four hours after the start, because nothing records when a squad finishes.

### Live updates in the web server (new folder `src/Neba.Website.Server/LiveUpdates/`)

Shared by every later live page. Nothing here knows about lanes.

#### `LiveState.cs`

```csharp
namespace Neba.Website.Server.LiveUpdates;

/// <summary>Whether a page is being kept up to date.</summary>
public enum LiveState
{
    /// <summary>Nothing has been read yet.</summary>
    Connecting,

    /// <summary>Changes show as they happen.</summary>
    Live,

    /// <summary>The link to the API is down. The page shows what it last had.</summary>
    Reconnecting,

    /// <summary>The link has been down so long that the visitor should not rely on the page.</summary>
    Off
}
```

#### `DetachedTask.cs`

```csharp
namespace Neba.Website.Server.LiveUpdates;

internal static class DetachedTask
{
    /// <summary>
    /// Starts work that belongs to the whole server, not to the visitor who happened to start it. Without this the
    /// work would carry that visitor's address and sign-in token on every call it makes, for as long as it runs.
    /// </summary>
    public static Task StartAsync(Func<Task> work)
    {
        using (ExecutionContext.SuppressFlow())
        {
            return Task.Run(work);
        }
    }
}
```

#### `TournamentChangeSource.cs`

```csharp
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;

namespace Neba.Website.Server.LiveUpdates;

internal interface ITournamentChangeSource
{
    /// <summary>Opens one stream and gives its events until it ends. Throws when it cannot be opened or drops.</summary>
    IAsyncEnumerable<SseItem<string>> OpenAsync(string tournamentId, CancellationToken ct);
}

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
```

Put the interface in its own file. The API writes empty `id:` and `retry:` lines. The parser should ignore an empty `retry`; `TournamentChangeSourceTests` proves it with the exact text the API sends.

#### `TournamentChangeStreams.cs`

One stream for each watched tournament, however many kinds of live data read from it.

```csharp
using System.Net.ServerSentEvents;
using System.Text.Json;
using System.Threading.Channels;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

namespace Neba.Website.Server.LiveUpdates;

internal enum ChangeSignalType
{
    /// <summary>The stream is open. Read now: anything may have changed before it was.</summary>
    Listening,

    /// <summary>Something of <see cref="ChangeSignal.Kind"/> changed.</summary>
    Changed,

    /// <summary>The stream is down.</summary>
    Down
}

internal readonly record struct ChangeSignal(ChangeSignalType Type, string? Kind = null);

internal interface ITournamentChangeStreams
{
    /// <summary>Starts watching a tournament. Dispose the result to stop.</summary>
    ITournamentChangeWatch Watch(string tournamentId);
}

internal interface ITournamentChangeWatch : IDisposable
{
    ChannelReader<ChangeSignal> Signals { get; }
}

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
```

Give each interface, enum and record its own file. An analyzer may ask for `Stop` to be disposed; suppress it with the reason in the comment.

#### `LiveUpdatesConfiguration.cs`

```csharp
using Neba.Website.Server.Services;

namespace Neba.Website.Server.LiveUpdates;

internal static class LiveUpdatesConfiguration
{
    extension(IServiceCollection services)
    {
        public void AddLiveUpdates()
        {
            var client = services
                .AddHttpClient(TournamentChangeSource.ClientName, (sp, http) =>
                {
                    http.BaseAddress = sp.GetRequiredService<NebaApiConfiguration>().BaseUrl;

                    // The stream reader has its own time limits.
                    http.Timeout = Timeout.InfiniteTimeSpan;
                });

            // The standard handler's time limits and retries suit short calls. A stream retries by itself.
#pragma warning disable EXTEXP0001
            client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

            services.AddSingleton<ITournamentChangeSource, TournamentChangeSource>();
            services.AddSingleton<ITournamentChangeStreams, TournamentChangeStreams>();
        }
    }
}
```

Unlike the Refit clients, this one has no `ClientIpForwardingHandler` or `BearerTokenHandler`: one stream serves every visitor, so it must not carry the first one's address or token. `Program.cs`, after `AddApiServices`:

```csharp
builder.Services.AddLiveUpdates();
builder.Services.AddSingleton<ILaneAssignmentsFeed, LaneAssignmentsFeed>();
```

### The feed (new folder `src/Neba.Website.Server/Tournaments/Detail/Lanes/`)

The folder is `Lanes`, so that its namespace does not share a name with the `LaneAssignments` component.

#### View models

One file each. They are public because they are component parameters.

```csharp
using System.Globalization;

namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>A tournament's lane assignments.</summary>
public sealed record LaneAssignmentsViewModel
{
    /// <summary>Whether the tournament is over. The section is then not shown.</summary>
    public required bool HasEnded { get; init; }

    /// <summary>The squads in the order they bowl.</summary>
    public required IReadOnlyList<LaneSquadViewModel> Squads { get; init; }

    /// <summary>Whether any bowler has a lane.</summary>
    public bool HasLanes => Squads.Any(squad => squad.Rows.Count > 0);
}

/// <summary>One squad's lanes.</summary>
public sealed record LaneSquadViewModel
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>The squad's ID.</summary>
    public required string Id { get; init; }

    /// <summary>When the squad starts, in Eastern time.</summary>
    public required DateTimeOffset StartsAt { get; init; }

    /// <summary>The bowlers in lane then letter order.</summary>
    public required IReadOnlyList<LaneRowViewModel> Rows { get; init; }

    /// <summary>"Saturday, January 9, 1:00 PM".</summary>
    public string Heading => StartsAt.ToString("dddd, MMMM d, h:mm tt", Culture);
}

/// <summary>Where one bowler starts.</summary>
public sealed record LaneRowViewModel
{
    /// <summary>The odd lane of the pair.</summary>
    public required int PairStart { get; init; }

    /// <summary>The spot letter.</summary>
    public required string SpotLetter { get; init; }

    /// <summary>The bowler's display name.</summary>
    public required string BowlerName { get; init; }

    /// <summary>"5-6".</summary>
    public string Pair => PairLabel(PairStart);

    internal static string PairLabel(int pairStart)
        => string.Create(CultureInfo.InvariantCulture, $"{pairStart}-{pairStart + 1}");

    internal bool Matches(IReadOnlyList<string> words)
    {
        var name = EligibleBowlerViewModel.NormalizeName(BowlerName);

        return words.All(word => name.Contains(word, StringComparison.Ordinal));
    }
}
```

#### `LaneAssignmentMappingExtensions.cs`

```csharp
using Neba.Api.Contracts.Tournaments.ListLaneAssignments;

namespace Neba.Website.Server.Tournaments.Detail.Lanes;

internal static class LaneAssignmentMappingExtensions
{
    extension(LaneAssignmentsResponse response)
    {
        public LaneAssignmentsViewModel ToViewModel() => new()
        {
            HasEnded = response.HasEnded,
            Squads = [.. response.Squads.Select(squad => squad.ToViewModel())]
        };
    }

    extension(SquadLaneAssignmentsResponse response)
    {
        public LaneSquadViewModel ToViewModel() => new()
        {
            Id = response.SquadId,
            StartsAt = response.StartsAt,
            // The API sorts by lane, then letter. A row shows a pair, so sort by pair, then letter.
            Rows =
            [
                .. response.Bowlers
                    .Select(bowler => new LaneRowViewModel
                    {
                        // Lanes 1 and 2 are a pair, then 3 and 4.
                        PairStart = bowler.LaneNumber - ((bowler.LaneNumber - 1) % 2),
                        SpotLetter = bowler.SpotLetter,
                        BowlerName = bowler.BowlerName
                    })
                    .OrderBy(row => row.PairStart)
                    .ThenBy(row => row.SpotLetter.Length)
                    .ThenBy(row => row.SpotLetter, StringComparer.Ordinal)
            ]
        };
    }
}
```

#### `SquadOrder.cs`

```csharp
namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>Works out which squad matters now. Plain functions, with the time passed in.</summary>
internal static class SquadOrder
{
    private static readonly TimeSpan ShowsBeforeStart = TimeSpan.FromHours(1);
    private static readonly TimeSpan LongestSquad = TimeSpan.FromHours(4);

    /// <summary>
    /// The last squad to start, until an hour before the next one. Before the first squad, the first one.
    /// </summary>
    public static LaneSquadViewModel? Current(IReadOnlyList<LaneSquadViewModel> squads, DateTimeOffset now)
        => squads.OrderBy(squad => squad.StartsAt).LastOrDefault(squad => squad.StartsAt - ShowsBeforeStart <= now)
            ?? squads.MinBy(squad => squad.StartsAt);

    /// <summary>The current squad, then later ones, then earlier ones.</summary>
    public static IReadOnlyList<LaneSquadViewModel> Arrange(IReadOnlyList<LaneSquadViewModel> squads, DateTimeOffset now)
    {
        if (Current(squads, now) is not { } current)
        {
            return [];
        }

        return
        [
            current,
            .. squads.Where(squad => squad != current && squad.StartsAt >= current.StartsAt).OrderBy(squad => squad.StartsAt),
            .. squads.Where(squad => squad.StartsAt < current.StartsAt).OrderBy(squad => squad.StartsAt)
        ];
    }

    public static string Label(LaneSquadViewModel squad, IReadOnlyList<LaneSquadViewModel> squads, DateTimeOffset now)
    {
        if (squad.StartsAt <= now)
        {
            return squad == Current(squads, now) && now - squad.StartsAt < LongestSquad ? "Bowling now" : "Earlier";
        }

        // The next squad to start is "Up next" even while the one before it is still bowling.
        return squad.StartsAt == squads.Where(other => other.StartsAt > now).Min(other => other.StartsAt) ? "Up next" : "Later";
    }
}
```

In the hour before a squad, the one before it says "Earlier" even if it is still finishing.

#### `LaneChanges.cs`

```csharp
namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>What differs between two lists. The API sends no bowler ID, so a move is one row gone and one new.</summary>
internal sealed record LaneChanges
{
    public static LaneChanges None { get; } = new()
    {
        Added = new HashSet<(string SquadId, LaneRowViewModel Row)>(),
        Removed = new HashSet<(string SquadId, LaneRowViewModel Row)>()
    };

    /// <summary>Rows that are new, by squad.</summary>
    public required IReadOnlySet<(string SquadId, LaneRowViewModel Row)> Added { get; init; }

    /// <summary>Rows that are gone, by squad.</summary>
    public required IReadOnlySet<(string SquadId, LaneRowViewModel Row)> Removed { get; init; }

    public static LaneChanges Between(LaneAssignmentsViewModel before, LaneAssignmentsViewModel after)
    {
        var old = Rows(before);
        var current = Rows(after);

        return new LaneChanges
        {
            Added = current.Except(old).ToHashSet(),
            Removed = old.Except(current).ToHashSet()
        };
    }

    /// <summary>"Updated: lanes 5-6 and 9-10", from the changes the visitor can see; null when there are none.</summary>
    public string? Describe(Func<string, LaneRowViewModel, bool> isVisible)
    {
        var pairs = Added.Concat(Removed)
            .Where(change => isVisible(change.SquadId, change.Row))
            .Select(change => change.Row.PairStart)
            .Distinct()
            .Order()
            .Select(LaneRowViewModel.PairLabel)
            .ToList();

        return pairs.Count switch
        {
            0 => null,
            1 => "Updated: lanes " + pairs[0],
            2 => "Updated: lanes " + pairs[0] + " and " + pairs[1],
            3 => "Updated: lanes " + pairs[0] + ", " + pairs[1] + " and " + pairs[2],
            _ => "Updated: " + pairs.Count.ToString(DisplayCulture.English) + " pairs of lanes"
        };
    }

    private static HashSet<(string SquadId, LaneRowViewModel Row)> Rows(LaneAssignmentsViewModel lanes)
        => [.. lanes.Squads.SelectMany(squad => squad.Rows.Select(row => (squad.Id, row)))];
}
```

#### `LaneAssignmentsFeed.cs`

```csharp
using ErrorOr;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>What an open page shows: the last list read, and whether it is being kept up to date.</summary>
internal sealed record LaneAssignmentsSnapshot
{
    public static LaneAssignmentsSnapshot Initial { get; } = new() { State = LiveState.Connecting };

    public required LiveState State { get; init; }

    /// <summary>Null until the first read succeeds.</summary>
    public LaneAssignmentsViewModel? Lanes { get; init; }

    public DateTimeOffset? LastReadAt { get; init; }
}

internal interface ILaneAssignmentsFeed
{
    /// <summary>
    /// Follows a tournament's lanes. <paramref name="onChange"/> runs on a background thread, one call at a time, and
    /// must return at once. Dispose the result to stop.
    /// </summary>
    ILaneAssignmentsSubscription Subscribe(string tournamentId, Action<LaneAssignmentsSnapshot> onChange);
}

internal interface ILaneAssignmentsSubscription : IDisposable
{
    /// <summary>What was known when the subscription started.</summary>
    LaneAssignmentsSnapshot Current { get; }
}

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
        }
        finally
        {
            // The next page to open must start a new one, not join this one.
            lock (_gate)
            {
                if (_watched.GetValueOrDefault(watched.TournamentId) == watched)
                {
                    _watched.Remove(watched.TournamentId);
                }
            }
        }
    }

    private async Task FollowAsync(Watched watched, ITournamentChangeWatch changes, CancellationToken stop)
    {
        var streamIsUp = false;
        var lastReadWorked = false;
        var hasRead = false;
        var lastSuccess = timeProvider.GetTimestamp();
        long? lastRead = null;

        while (true)
        {
            var checkEvery = streamIsUp && lastReadWorked ? CheckWhileUp : CheckWhileDown;

            // Counted from the last read, not from the last signal: a stream that keeps failing sends one each time.
            var untilCheck = lastRead is { } start ? checkEvery - timeProvider.GetElapsedTime(start) : checkEvery;

            if (untilCheck > TimeSpan.Zero)
            {
                await WaitForSignalAsync(changes, untilCheck, stop);
            }

            var mustRead = false;

            // Several messages close together make one read. The first is acted on at once.
            if (lastRead is { } previous && BetweenReads - timeProvider.GetElapsedTime(previous) is { Ticks: > 0 } wait)
            {
                await Task.Delay(wait, timeProvider, stop);
            }

            while (changes.Signals.TryRead(out var signal))
            {
                streamIsUp = signal.Type switch
                {
                    ChangeSignalType.Listening => true,
                    ChangeSignalType.Down => false,
                    _ => streamIsUp
                };

                mustRead |= signal is { Type: ChangeSignalType.Listening }
                    or { Type: ChangeSignalType.Changed, Kind: TournamentChangeKinds.Lanes };
            }

            mustRead |= lastRead is { } last && timeProvider.GetElapsedTime(last) >= checkEvery;

            // With no stream at the start, read anyway: a list that is not live is better than none.
            if (mustRead || !hasRead)
            {
                hasRead = true;
                lastRead = timeProvider.GetTimestamp();
                var lanes = await ReadAsync(watched.TournamentId, stop);
                lastReadWorked = lanes is not null;

                if (lanes is not null)
                {
                    lastSuccess = timeProvider.GetTimestamp();
                    watched.Snapshot = watched.Snapshot with { Lanes = lanes, LastReadAt = timeProvider.GetUtcNow() };
                }
            }

            Publish(watched, StateOf(streamIsUp && lastReadWorked, timeProvider.GetElapsedTime(lastSuccess)));

            if (watched.Snapshot.Lanes is { HasEnded: true })
            {
                return;
            }
        }
    }

    private static LiveState StateOf(bool isUp, TimeSpan sinceLastSuccess)
    {
        if (isUp)
        {
            return LiveState.Live;
        }

        return sinceLastSuccess >= OffAfter ? LiveState.Off : LiveState.Reconnecting;
    }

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
        lock (_gate)
        {
            if (!watched.Subscriptions.Remove(subscription) || watched.Subscriptions.Count > 0)
            {
                return;
            }
        }

        _ = DetachedTask.StartAsync(() => StopIfStillUnwatchedAsync(watched));
    }

    private async Task StopIfStillUnwatchedAsync(Watched watched)
    {
        await Task.Delay(KeepAfterLastPage, timeProvider);

        lock (_gate)
        {
            if (watched.Subscriptions.Count > 0 || _watched.GetValueOrDefault(watched.TournamentId) != watched)
            {
                return;
            }

            _watched.Remove(watched.TournamentId);
            watched.Stop.Cancel();
        }
    }

    private sealed class Watched(string tournamentId)
    {
        public string TournamentId { get; } = tournamentId;

        public HashSet<Subscription> Subscriptions { get; } = [];

        public CancellationTokenSource Stop { get; } = new();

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
```

- One file for each type, as elsewhere.
- `ApiExecutor` takes a `NavigationManager`, which is not set up outside a circuit. It uses it only when the API asks for a recent two-factor code, which this public route never does.
- The page's callback only queues work for its own circuit, so a slow phone cannot hold up the others.

### The page

#### `Time/EasternTime.cs` (new)

```csharp
namespace Neba.Website.Server.Time;

/// <summary>The league's own time zone, for times tied to a bowling center and not to the visitor.</summary>
internal static class EasternTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    public static DateTimeOffset From(DateTimeOffset time) => TimeZoneInfo.ConvertTime(time, Zone);
}
```

`TaxFilingDisplay` keeps its own copy. Moving it here is a separate change.

#### `Components/LiveStatus.razor` (new)

```razor
@using System.Globalization
@using Neba.Website.Server.LiveUpdates
@using Neba.Website.Server.Time

<p class="live-status live-status--@State.ToString().ToLowerInvariant()">
    <span class="live-status__mark" aria-hidden="true"></span>
    <span class="@(IsUpdate ? "live-status__update" : null)" role="status">@Text</span>
    @if (State is LiveState.Reconnecting or LiveState.Off && LastUpdatedAt is { } time)
    {
        @* Outside the status: it changes on every check, and a screen reader would read it out each time. *@
        <span>Last updated @EasternTime.From(time).ToString("h:mm tt", CultureInfo.GetCultureInfo("en-US")).</span>
    }
</p>

@code {
    /// <summary>Whether the page is being kept up to date.</summary>
    [Parameter, EditorRequired]
    public LiveState State { get; set; }

    /// <summary>What just changed, in place of the "Live" text for a few seconds.</summary>
    [Parameter]
    public string? UpdatedText { get; set; }

    /// <summary>When the data was last read.</summary>
    [Parameter]
    public DateTimeOffset? LastUpdatedAt { get; set; }

    /// <summary>The "Live" text: what changes on this page.</summary>
    [Parameter, EditorRequired]
    public string LiveText { get; set; } = string.Empty;

    private bool IsUpdate => State == LiveState.Live && UpdatedText is not null;

    private string Text => State switch
    {
        LiveState.Live => UpdatedText ?? LiveText,
        LiveState.Reconnecting => "Reconnecting…",
        LiveState.Off => "Live updates are off. Reload the page to see changes.",
        _ => "Connecting…"
    };
}
```

The words carry the state, not the mark's color. `LiveStatus.razor.css` follows `.live` in the mockup: a filled dot for Live, a ring for Reconnecting, a short bar for Off.

#### `LaneAssignments.razor` (new)

```razor
@using Neba.Website.Server.LiveUpdates

@if (_snapshot.Lanes is not { HasEnded: true })
{
    <section id="lane-assignments" class="lanes" aria-labelledby="lane-assignments-title">
        <div class="lanes__head">
            <div>
                <div class="lanes__title">
                    <h2 id="lane-assignments-title">Lane assignments</h2>
                    <HelpButton DocName="find-your-lane" />
                </div>
                @if (ShowStatus)
                {
                    <LiveStatus State="@_snapshot.State" UpdatedText="@_updatedText" LastUpdatedAt="@_snapshot.LastReadAt"
                                LiveText="Live: lane changes show here as they happen." />
                }
            </div>
            @if (HasLanes)
            {
                <div class="lanes__find">
                    <label for="lane-assignments-search">Find a bowler</label>
                    <input id="lane-assignments-search" type="search" class="neba-input" placeholder="Search by name"
                           autocomplete="off" @bind="_term" @bind:event="oninput" @bind:after="SearchAsync" />
                </div>
            }
        </div>

        @if (_snapshot.Lanes is null)
        {
            <p class="lanes__note">
                @(_snapshot.State == LiveState.Connecting ? "Loading lane assignments…" : "The lane assignments could not be loaded.")
            </p>
        }
        else if (!HasLanes)
        {
            <p class="lanes__note">No lanes are assigned yet. This list fills in by itself as they are.</p>
        }
        else
        {
            <p class="lanes__found" role="status">@FoundText</p>
            @foreach (var squad in _shown)
            {
                <LaneSquad @key="squad.Id" Squad="@squad" Label="@LabelOf(squad)" IsOpen="@IsOpen(squad.Id)"
                           ChangedRows="@_changedRows" OnToggle="@(() => Toggle(squad.Id))" />
            }
        }
    </section>
}
```

#### `LaneAssignments.razor.cs` (new)

```csharp
using Humanizer;

using Microsoft.AspNetCore.Components;

using Neba.Website.Server.LiveUpdates;

namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>The lane assignments section of a tournament's page. It keeps itself up to date.</summary>
public sealed partial class LaneAssignments : ComponentBase, IDisposable
{
    internal static readonly TimeSpan HighlightFor = TimeSpan.FromSeconds(6);

    private readonly CancellationTokenSource _disposed = new();
    private readonly Dictionary<string, bool> _openSquads = [];
    private readonly HashSet<string> _closedInSearch = [];

    private ILaneAssignmentsSubscription? _subscription;
    private LaneAssignmentsSnapshot _snapshot = LaneAssignmentsSnapshot.Initial;
    private DateTimeOffset _openedAt;
    private IReadOnlyList<LaneSquadViewModel> _shown = [];
    private IReadOnlyList<string> _words = [];
    private string _term = string.Empty;

    // The term the count belongs to. While someone types, _term is ahead of it.
    private string _appliedTerm = string.Empty;
    private int _matchCount;
    private string? _updatedText;
    private IReadOnlySet<(string SquadId, LaneRowViewModel Row)> _changedRows = LaneChanges.None.Added;
    private CancellationTokenSource? _debounce;
    private CancellationTokenSource? _highlight;

    [Inject] private ILaneAssignmentsFeed Feed { get; set; } = default!;

    [Inject] private TimeProvider TimeProvider { get; set; } = default!;

    /// <summary>The tournament's ID.</summary>
    [Parameter, EditorRequired]
    public string TournamentId { get; set; } = string.Empty;

    /// <summary>How long typing must pause before the list is filtered.</summary>
    [Parameter]
    public int DebounceMilliseconds { get; set; } = 200;

    private bool HasLanes => _snapshot.Lanes is { HasLanes: true };

    private bool IsSearching => _words.Count > 0;

    // With no lanes yet there is nothing to be live about, unless the page cannot tell.
    private bool ShowStatus => HasLanes || _snapshot.State is LiveState.Reconnecting or LiveState.Off;

    private string FoundText
    {
        get
        {
            if (!IsSearching)
            {
                return string.Empty;
            }

            return _matchCount == 0
                ? $"No bowlers match “{_appliedTerm.Trim()}”."
                : "bowler".ToQuantity(_matchCount, formatProvider: DisplayCulture.English) + (_matchCount == 1 ? " matches" : " match");
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        // The order of the squads is settled now, so that none moves while someone reads.
        _openedAt = TimeProvider.GetUtcNow();
        _subscription = Feed.Subscribe(TournamentId, OnFeedChanged);
        _snapshot = _subscription.Current;
        Arrange();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _subscription?.Dispose();
        _disposed.Cancel();
        _disposed.Dispose();
        Cancel(ref _debounce);
        Cancel(ref _highlight);
    }

    // Runs on the feed's thread, so it only queues the work for this page's circuit.
    private void OnFeedChanged(LaneAssignmentsSnapshot snapshot)
        => _ = InvokeAsync(async () =>
        {
            if (_disposed.IsCancellationRequested)
            {
                return;
            }

            var changes = _snapshot.Lanes is { } before && snapshot.Lanes is { HasEnded: false } after
                ? LaneChanges.Between(before, after)
                : LaneChanges.None;

            _snapshot = snapshot;
            Arrange();

            // Only what the visitor can see: a hidden change says nothing.
            var text = changes.Describe((squadId, row) => IsOpen(squadId) && row.Matches(_words));

            if (text is null)
            {
                StateHasChanged();
                return;
            }

            _updatedText = text;
            _changedRows = changes.Added;
            StateHasChanged();
            await EndHighlightLaterAsync();
        });

    private async Task EndHighlightLaterAsync()
    {
        Cancel(ref _highlight);
        var highlight = _highlight = new CancellationTokenSource();

        try
        {
            await Task.Delay(HighlightFor, TimeProvider, highlight.Token);
        }
        catch (OperationCanceledException)
        {
            return; // A newer change took over, or the visitor left.
        }

        _updatedText = null;
        _changedRows = LaneChanges.None.Added;
        StateHasChanged();
    }

    private async Task SearchAsync()
    {
        Cancel(ref _debounce);

        if (DebounceMilliseconds > 0)
        {
            var search = _debounce = new CancellationTokenSource();

            try
            {
                await Task.Delay(DebounceMilliseconds, search.Token);
            }
            catch (OperationCanceledException)
            {
                return; // A newer keystroke replaced this search.
            }
        }

        _appliedTerm = _term;
        _words = EligibleBowlerSearchTerm.From(_appliedTerm).Words;
        _closedInSearch.Clear();
        Arrange();
    }

    private void Arrange()
    {
        var squads = SquadOrder.Arrange(_snapshot.Lanes?.Squads ?? [], _openedAt);

        _shown = IsSearching
            ? [.. squads
                .Select(squad => squad with { Rows = [.. squad.Rows.Where(row => row.Matches(_words))] })
                .Where(squad => squad.Rows.Count > 0)]
            : squads;

        _matchCount = IsSearching ? _shown.Sum(squad => squad.Rows.Count) : 0;
    }

    // A search opens every squad with a match and leaves what the visitor had opened as it was.
    private bool IsOpen(string squadId)
        => IsSearching
            ? !_closedInSearch.Contains(squadId)
            : _openSquads.TryGetValue(squadId, out var isOpen) ? isOpen : squadId == _shown.FirstOrDefault()?.Id;

    private void Toggle(string squadId)
    {
        if (!IsSearching)
        {
            _openSquads[squadId] = !IsOpen(squadId);
        }
        else if (!_closedInSearch.Remove(squadId))
        {
            _closedInSearch.Add(squadId);
        }
    }

    // Labels follow the clock. A search shows how many match instead.
    private string LabelOf(LaneSquadViewModel squad)
        => IsSearching
            ? "match".ToQuantity(squad.Rows.Count, formatProvider: DisplayCulture.English)
            : SquadOrder.Label(squad, _snapshot.Lanes!.Squads, TimeProvider.GetUtcNow());

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }
}
```

#### `LaneSquad.razor` (new)

```razor
<section class="lane-squad">
    <h3 class="lane-squad__heading">
        <button type="button" class="lane-squad__toggle" aria-expanded="@(IsOpen ? "true" : "false")"
                aria-controls="@BodyId" @onclick="OnToggle">
            <span class="material-symbols-outlined lane-squad__arrow" aria-hidden="true">chevron_right</span>
            <span class="lane-squad__time">@Squad.Heading</span>
            <span class="lane-squad__label">@Label</span>
        </button>
    </h3>
    <div id="@BodyId" hidden="@(!IsOpen)">
        @if (Squad.Rows.Count == 0)
        {
            <p class="lane-squad__none">No lanes assigned yet.</p>
        }
        else if (IsOpen)
        {
            <ul class="lane-squad__pairs">
                @foreach (var pair in Squad.Rows.GroupBy(row => row.PairStart))
                {
                    <li class="lane-squad__pair" @key="pair.Key">
                        <h4><span class="sr-only">Lanes </span>@pair.First().Pair</h4>
                        <ul>
                            @foreach (var row in pair)
                            {
                                <li class="lane-squad__row @(ChangedRows.Contains((Squad.Id, row)) ? "lane-squad__row--new" : null)">
                                    <span class="lane-squad__letter">@row.SpotLetter</span>
                                    <span class="lane-squad__name">@row.BowlerName</span>
                                </li>
                            }
                        </ul>
                    </li>
                }
            </ul>
        }
    </div>
</section>

@code {
    private string BodyId => "lane-squad-" + Squad.Id;

    /// <summary>The squad, with only the rows to show.</summary>
    [Parameter, EditorRequired]
    public LaneSquadViewModel Squad { get; set; } = default!;

    /// <summary>The short text at the right of the heading.</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = string.Empty;

    [Parameter]
    public bool IsOpen { get; set; }

    /// <summary>Rows to highlight because they just changed.</summary>
    [Parameter, EditorRequired]
    public IReadOnlySet<(string SquadId, LaneRowViewModel Row)> ChangedRows { get; set; } = default!;

    [Parameter]
    public EventCallback OnToggle { get; set; }
}
```

#### Styles

`LaneAssignments.razor.css` and `LaneSquad.razor.css` take their rules from the mockup's `lanes.css`: `.lanes`, `.head`, `.title`, `.find`, `.found` and `.empty` for the first; `.squad*`, `.row`, `.letter`, `.name` and the `[data-layout=board]` rules for the second. Leave out the `.mock` rules and the page stand-in. The color variables set on `.lanes` are read by the child component, since custom properties pass down. Dark rules are written `.dark .lanes`: scoped CSS marks only the last part of a selector, so `.dark` on the page's root still matches.

#### `TournamentDetail.razor` (edit)

First in `td-body__main`, above the oil pattern:

```razor
@if (_model.IsScheduled)
{
    <LaneAssignments TournamentId="@_model.Id" />
}
```

with `@using Neba.Website.Server.Tournaments.Detail.Lanes`. Only the section redraws on a change, not the page.

### Tests

All carry the usual traits, display names and section comments.

- **Factories** (`tests/Neba.TestFactory/Tournaments/`): `LaneAssignmentsViewModelFactory`, `LaneSquadViewModelFactory`, `LaneRowViewModelFactory`.
- **`FakeLaneAssignmentsFeed`** (`tests/Neba.Website.Tests/TestSupport/`): holds the subscribers, a `Current` to start from, and `Publish(snapshot)`. A strict mock cannot hand back a callback as clearly.
- **`FakeTournamentChangeSource`**: a channel for each stream opened, which a test writes to, ends or fails.

| Test | Kind | Covers |
| --- | --- | --- |
| `LiveUpdates/TournamentChangeSourceTests` | Unit, stub HTTP handler | The three events from the exact text the API writes, with its empty `id:` and `retry:` lines; a 404 and a 503 throw; no `X-Forwarded-For` or `Authorization` is sent, even when a visitor's circuit started it |
| `LiveUpdates/TournamentChangeStreamsTests` | Unit, `FakeTimeProvider` | Two watches share one stream; a late one hears Listening at once; a normal end opens the next stream and never says Down; a drop, a stream that ends within 10 seconds and 60 silent seconds each say Down and retry after 15; an unknown event is ignored; the last watch to leave stops it |
| `Lanes/LaneAssignmentsFeedTests` | Unit, `FakeTimeProvider` | Two pages cost one read; a change reads once and reaches both; ten messages in a second make two reads; another kind makes none, and a steady flow of them does not put off the 60-second check; checks at 60 and 15 seconds; reads even if the stream never opens; Reconnecting, then Off after five minutes, then Live again; stops 30 seconds after the last page, and not if one comes back; stops when the tournament ends, and a page opened after that reads again; a tournament that is gone counts as ended; still reads every 15 seconds while the stream fails every 15; one page that throws does not stop the others |
| `Lanes/SquadOrderTests` | Unit | An hour before the next squad, to the minute; before the first; after the last; two days; each label; four hours after the start |
| `Lanes/LaneChangesTests`, mapping tests | Unit | Move, addition, removal, no change; one to four pairs; hidden changes; pairs 1-2 and 9-10 from odd and even lanes; AA after E |
| `Lanes/LaneAssignmentsTests`, `LaneSquadTests` | bUnit | Every row of "What the visitor sees"; an update keeps the search, the open squads and the order; a hidden change says nothing; "1 bowler matches" and "2 bowlers match"; while typing, the text keeps the term and count of the last search; the highlight ends; unsubscribes on leaving; an update after leaving does nothing |
| `Components/LiveStatusTests` | bUnit | Each text; the time is outside the status; Eastern time |
| `TournamentDetailTests` (edit) | bUnit | Register the fake feed for every test. The section is there while Scheduled and not for the other three |
| `InfrastructureConfigurationTests` or a new `LiveUpdatesConfigurationTests` | Unit | Services resolve; the client has no time limit |

#### Mock API (`tests/e2e/mock-api/mock-api-server.ts`)

```ts
type MockLane = { laneNumber: number; spotLetter: string; bowlerName: string };
type MockSquad = { squadId: string; startsAt: string; bowlers: MockLane[] };

// LaneAssignments.spec.ts: one tournament for each browser project, because its tests move bowlers.
export const MOCK_TOURNAMENT_LANES_ID = '01JX0000000000000000000074';

const freshLanes = (): MockSquad[] => [
  {
    squadId: '01JX0000000000000000000801',
    startsAt: '2099-01-10T09:00:00-05:00',
    bowlers: [
      { laneNumber: 5, spotLetter: 'A', bowlerName: 'John Smith' },
      { laneNumber: 6, spotLetter: 'C', bowlerName: 'Jane Doe' },
      { laneNumber: 7, spotLetter: 'A', bowlerName: 'Chris Baxter' },
    ],
  },
  { squadId: '01JX0000000000000000000802', startsAt: '2099-01-10T13:00:00-05:00', bowlers: [] },
];

const laneSquads = new Map<string, MockSquad[]>();
const laneStreams = new Map<string, Set<ServerResponse>>();

function sendLaneEvent(res: ServerResponse, name: string, kind = ''): void {
  // The API's own format, empty id and retry lines included.
  res.write(`id: \nevent: ${name}\ndata: ${JSON.stringify({ kind })}\nretry: \n\n`);
}

function tellLanesChanged(tournamentId: string): void {
  laneStreams.get(tournamentId)?.forEach((res) => sendLaneEvent(res, 'changed', 'lanes'));
}

function openLaneStream(req: IncomingMessage, res: ServerResponse, tournamentId: string): void {
  res.writeHead(200, { 'Content-Type': 'text/event-stream', 'Cache-Control': 'no-cache' });
  const open = laneStreams.get(tournamentId) ?? new Set<ServerResponse>();
  laneStreams.set(tournamentId, open.add(res));
  sendLaneEvent(res, 'listening');
  const heartbeat = setInterval(() => sendLaneEvent(res, 'heartbeat'), 25_000);
  req.on('close', () => {
    clearInterval(heartbeat);
    open.delete(res);
  });
}
```

- `resolveGetRoute` answers `/tournaments/{id}/lane-assignments` with `{ hasEnded, squads }`. `hasEnded` is true when the tournament is not Scheduled; `squads` comes from `laneSquads`, or is empty for every other tournament.
- The `GET` branch sends `/tournaments/{id}/changes` to `openLaneStream`, after the forced-error check, so `/__mock/fail` can keep a stream down.
- `POST /__mock/lanes?id=&action=` takes `move` (Jane Doe to lane 9, spot B), `drop` (`res.destroy()` on each stream) and `reset` (`freshLanes()`, then tell). The truncate and cancel handlers, and `/__mock/reschedule`, call `tellLanesChanged`.
- `closeServer` calls `server.closeAllConnections()` first. An open stream would keep the server from closing.
- Check that ID `...074` is still free.

#### `tests/e2e/LaneAssignments.spec.ts` (new)

`useMockLock('lane-assignments')`, a reset before each test, and the per-project tournament:

- A lane move shows on the open page with no reload, and the indicator names lanes 5-6 and 9-10.
- With "smith" in the search box, the same move changes nothing on screen; clearing the box shows Jane Doe on 9-10.
- With the stream failed (`/__mock/fail` with a 400, then `drop`), the page says Reconnecting and keeps the list. It returns to Live after `/__mock/reset`; the test allows 20 seconds, because the web server tries every 15.
- Truncating the tournament takes the section off the open page.
- The search, a squad heading and the help button work by keyboard, and nothing scrolls sideways at phone width.

The existing specs open Scheduled tournaments and will now see a section with no lanes. Run `TournamentDetail`, `TeamEligibility`, `Series` and `TournamentPortal` again.

#### Load test (`tests/load/lane-assignments.mjs`, new)

Real pages, because only a browser opens the connection each page holds. It uses the Playwright package already in the repository, runs by hand against staging and never in CI.

```js
// node tests/load/lane-assignments.mjs <page address> [pages]
// Opens the pages within a minute, waits for you to end the tournament, and times when each page follows.
import { chromium } from '@playwright/test';

const [address, count = '300'] = process.argv.slice(2);
const total = Number(count);
const browser = await chromium.launch();
const open = async (index) => {
  await new Promise((resolve) => setTimeout(resolve, (index * 55_000) / total));
  // A context each, so no two pages share cookies: shared ones would pin every page to one copy of the website.
  const context = await browser.newContext({ viewport: { width: 375, height: 800 } });
  await context.route(/\.(png|jpe?g|webp|woff2?)(\?|$)/, (route) => route.abort());
  const page = await context.newPage();
  await page.goto(address, { timeout: 60_000 });
  await page.locator('#lane-assignments .lane-squad').first().waitFor({ timeout: 60_000 });
  return page;
};

const opened = await Promise.allSettled(Array.from({ length: total }, (_, index) => open(index)));
const pages = opened.filter((result) => result.status === 'fulfilled').map((result) => result.value);
console.log(`${pages.length} of ${total} pages show lanes. End the tournament now.`);

const followed = await Promise.allSettled(pages.map(async (page) => {
  await page.locator('#lane-assignments').waitFor({ state: 'detached', timeout: 10 * 60_000 });
  return Date.now();
}));
const times = followed.filter((result) => result.status === 'fulfilled').map((result) => result.value);
times.sort((a, b) => a - b);
console.log(`${times.length} of ${pages.length} pages followed. Times are UTC.`);
if (times.length > 0) {
  console.log('First:', new Date(times[0]).toISOString());
  console.log('95%:', new Date(times[Math.ceil(times.length * 0.95) - 1]).toISOString());
  console.log('Last:', new Date(times.at(-1)).toISOString());
}
await browser.close();
```

- **Set up:** a test tournament on staging with lanes, open on two or more copies of the website. End it by truncating it from the site.
- **Why ending it:** it is the one change that staff can make on the website and that every open page shows.
- **All 300 come from one address,** which is harder than the target of 200.
- **It passes when** all 300 pages show lanes; no request is answered 429; 95% of pages follow within 2 seconds of the end of the truncate request in the API's log; and that change makes one lane list read for each copy of the website.
- If the computer runs out of memory, split it across two computers and say so in the result.

**By hand before release:** a real iPhone that sleeps for ten minutes and wakes; the load test.

### Docs

- `docs/help/find-your-lane.md`: find the page, find your name, what the letter means, what the indicator's words mean, and what to do when your name is missing. Pictures from `tests/e2e/docs-screenshots/find-your-lane.spec.ts`.
- `docs/architecture/live-updates.md`: the web server's half, and how the next page joins: a new feed beside this one, on the same stream.
- `docs/learnings/blazor-ui.md`: work started from a page carries that visitor's address and token unless the flow is suppressed (`DetachedTask.StartAsync`).

### Not checked

- Nothing has been compiled. Expect small analyzer fixes.
- `RemoveAllResilienceHandlers` on a plain named client. The repository uses it on Refit clients only.
- How a busy hour sounds in a screen reader: each change is read out, and then the Live text again.
- Whether Safari on an iPhone brings a sleeping page back without a tap.

### Not in this phase

- Showing who is on a team for Baker, doubles and trios. It comes with lane assignments for teams on the website.
- A link straight to the lane list, and remembering a bowler between visits.

### Noticed, not part of this ticket

`#blazor-reconnect-modal` in `App.razor` and `app.css` never shows. Blazor looks for `components-reconnect-modal`, finds none, and shows its own overlay. That works in our favor here: its own overlay reloads the page when the server no longer knows it. Renaming the ID would lose that unless the reload is added by hand.

## Commit plan

*(Confirmed 2026-12-23.)* `A` = `src/Neba.Api`, `C` = `src/Neba.Api.Contracts/Tournaments`, `W` = `src/Neba.Website.Server`. Each commit holds its own tests and factories, builds, and passes its own tests.

1. **Plan live lane assignments**
   - This file and `docs/plans/mockups/live-lane-assignments/`.
   - So the work can be picked up from the repository alone.
2. **Track live update streams by tournament**
   - `C/StreamTournamentChanges/` (three files), `A/LiveUpdates/` (`LiveUpdate`, `LiveUpdateMetrics`, `LiveUpdateHub`, `LiveUpdateStream`), `LiveUpdateFactory`; `LiveUpdateTests`, `LiveUpdateHubTests`, `LiveUpdateStreamTests`.
   - No database and no route, so the limits and timings can be reviewed alone.
3. **Listen for live updates from every API copy**
   - `LiveUpdateListener`, `LiveUpdatesConfiguration`, `InfrastructureConfiguration.cs`; `LiveUpdateListenerTests`, and `InfrastructureConfigurationTests` if the new hosted service breaks it.
   - The listener is there before anything sends.
4. **Send a live update when a save changes lanes**
   - `A/Database/Interceptors/LiveUpdateInterceptor.cs`, `DatabaseConfiguration.cs`; `LiveUpdateInterceptorTests`, one test in `RegistrationSyncJobTests`.
   - The riskiest commit: it runs in every save. A failure here must never fail the save.
5. **Let a full bowling center open a tournament's page**
   - `RateLimitingConfiguration.cs`, `appsettings.json`, `GetTournamentEndpoint.cs`, `ListEligibleBowlersEndpoint.cs`; `RateLimitingConfigurationTests`, `TournamentPageRateLimitTests` for these two routes.
   - The limit is 100 a minute for each address today, and one center is one address.
6. **Add an endpoint to list a tournament's lane assignments**
   - `C/ListLaneAssignments/`, `ITournamentsApi.cs`, `A/Features/Tournaments/ListLaneAssignments/`, the six DTO and response factories; its handler, endpoint, exposure, validator and summary tests, and its row in `TournamentPageRateLimitTests`.
7. **Add an endpoint that streams a tournament's changes**
   - `A/Features/Tournaments/StreamTournamentChanges/`; its endpoint, query, validator and summary tests, and its row in `TournamentPageRateLimitTests`.
   - After the list, because a message only tells the reader to ask for it.
8. **Keep each visitor on one copy of the website**
   - `src/Neba.AppHost/AppHost.cs`; `StickySessionTests`.
   - Changes hosting only, so it can be reverted by itself.
9. **Document how live updates reach the web server**
   - `docs/architecture/live-updates.md` (the API's half), `docs/adr/0013-live-updates.md` and `docs/adr/README.md`, `docs/design/tournament-portal/README.md`, `docs/learnings/backend.md`, `CLAUDE.md`.
   - Records why there is no Redis, no job and no domain event.
10. **Read a tournament's change stream on the web server**
    - `W/LiveUpdates/` (all of it), `Program.cs` (`AddLiveUpdates`), `docs/learnings/blazor-ui.md`; `FakeTournamentChangeSource`, `TournamentChangeSourceTests`, `TournamentChangeStreamsTests`, `LiveUpdatesConfigurationTests`.
    - Shared by later live pages, so it lands without lanes.
11. **Work out squad order and lane changes**
    - `W/Tournaments/Detail/Lanes/`: the view models, `LaneAssignmentMappingExtensions`, `SquadOrder`, `LaneChanges`; the three view model factories and their tests.
    - Plain functions only.
12. **Share one lane list among every open page**
    - `W/Tournaments/Detail/Lanes/LaneAssignmentsFeed.cs` and its interfaces and snapshot, `Program.cs` (the feed); `LaneAssignmentsFeedTests`.
    - One read for each change is what keeps a full center from loading the API.
13. **Add an indicator for pages that update by themselves**
    - `W/Components/LiveStatus.razor` and its styles, `W/Time/EasternTime.cs`; `LiveStatusTests`.
14. **Teach the mock API about lanes**
    - `tests/e2e/mock-api/mock-api-server.ts`.
    - Before the page calls these routes. Without them every spec that opens a Scheduled tournament would show a failed section.
15. **Add the lane assignments section**
    - `LaneAssignments.razor`, `.razor.cs` and `.razor.css`, `LaneSquad.razor` and `.razor.css`, `FakeLaneAssignmentsFeed`; `LaneAssignmentsTests`, `LaneSquadTests`.
    - Not on a page yet.
16. **Show lane assignments on the tournament page**
    - `TournamentDetail.razor`, `TournamentDetailTests`, `tests/e2e/LaneAssignments.spec.ts`.
    - Run the `TournamentDetail`, `TeamEligibility`, `Series` and `TournamentPortal` specs too: their Scheduled tournaments now show the section.
17. **Explain how to find your lane**
    - `docs/help/find-your-lane.md`, its pictures, `tests/e2e/docs-screenshots/find-your-lane.spec.ts`.
    - Until this commit the help button says that no help is available.
18. **Record the steps to release live lane assignments**
    - `docs/architecture/live-updates.md` (the web server's half and how to add the next page), `docs/go-live/v1.6.0.md`, `tests/load/lane-assignments.mjs`.
19. **Run dotnet format**
    - Run `dotnet format` at the repository root and commit the files it changed, by name. If nothing changed, tick this off without a commit.

Run the full test suite once, after commit 18 and before the format commit. Run it again only if the format commit changes code.
