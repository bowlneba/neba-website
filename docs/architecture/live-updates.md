# Live updates

Open pages change within about two seconds of the website saving a change. This page covers the API's half, then the web server's. [ADR-0013](../adr/0013-live-updates.md) says why it is built this way.

"The website" below is `Neba.Website.Server`. It reads the API's stream and updates its open pages; a visitor's phone never reads the API.

## The path of a message

1. A registration job, or any other save, commits a change.
2. `LiveUpdateInterceptor` sends one Postgres notification on the `live_updates` channel, on the save's own connection. It holds the tournament's ID and the kind (`01J…:lanes`), never data. Inside a transaction Postgres sends it on commit.
3. `LiveUpdateListener`, one in each copy of the API, hears it over a connection of its own and hands it to `LiveUpdateHub`.
4. The hub writes the kind to every open stream for that tournament.
5. The website hears `changed` and reads the list again.

Sending can hold a save for two seconds at most, and a failure to send never fails the save.

The interceptor sends for a save that adds, changes or removes a registration, a squad, a tournament's side cut or a tournament. `ExecuteUpdate`, `ExecuteDelete` and the synchronous `SaveChanges` send nothing.

Renaming or deleting a bowler sends nothing either: the list shows names, but the interceptor does not watch bowlers. Open pages catch up at their next regular read, within 60 seconds.

Inside a caller's own transaction the send is wrapped in a savepoint, so a failed send does not stop the commit. The savepoint is released after each send.

## Endpoints

Both are public and share the `tournament-page` rate limit (600 a minute for each address) with the tournament, eligible bowlers and squads routes.

| Route | Gives |
| --- | --- |
| `GET /tournaments/{id}/lane-assignments` | Every squad with its bowlers' names, lanes and spots. No squads once the tournament is Completed, Truncated or Cancelled. Never payment or bowler ID. Not cached |
| `GET /tournaments/{id}/changes` | A server-sent event stream: `listening`, then `changed` with a kind, and `heartbeat` |

A reader loads its data after `listening`, so no change falls between the two. A message can be late, repeated or lost, so the reader also asks again now and then.

## Timings and limits

| Value | Setting |
| --- | --- |
| Heartbeat | 25 seconds |
| A stream ends itself | After 200 seconds, before the ingress's 240-second limit |
| Streams on one copy | 500, then 503 |
| Streams from one address on one copy | 50, then 503 |
| Listener retry after a lost connection | 2 seconds; it then tells every stream that anything may have changed |
| Listener checks its connection | Every 30 seconds |

The meter `Neba.Api.LiveUpdates` counts open streams and messages received.

**Accepted risk:** the stream is open to anyone, though only the website reads it. Ten addresses can take all 500 places on a copy and keep them by opening each stream again. The website then gets 503 for new streams from that copy, including ones it reopens. Its pages show "Reconnecting…" and read the list every 15 seconds, so changes still arrive, later. Limiting streams to the website would need a secret shared by the two, which is not worth it for this loss.

## The web server's half

The web server holds one stream for each tournament, not one for each visitor. A full bowling center therefore costs the API one stream and one read for each change.

| Part | Job |
| --- | --- |
| `LiveUpdates/TournamentChangeSource` | Opens the API's stream and yields its events. Its HTTP client has no retry or timeout handlers, which would cut a long stream |
| `LiveUpdates/TournamentChangeStreams` | One stream for each tournament, shared by every watcher. Opens it again when it ends |
| `LiveUpdates/LiveReader` | Reads one list on `listening` and `changed`, and says whether it is live. Holds the read timing values |
| `Tournaments/Detail/Lanes/LaneAssignmentsFeed` | One lane list for each tournament. Reads it through `LiveReader` and hands it to every open page |
| `Tournaments/Detail/Lanes/LaneAssignments` | The section on the page. Keeps the visitor's search and open squads, and names what changed |
| `Components/LiveStatus` | The note that says whether the page is up to date. Knows nothing about lanes |

Work that outlives one visitor starts through `DetachedTask.StartAsync`, so it does not carry that visitor's address or token.

| Value | Setting |
| --- | --- |
| Time to hear `listening` | 10 seconds |
| Silence that means the stream is dead | 60 seconds |
| Wait before opening a failed stream again | 15 seconds |
| Extra read while all is well | Every 60 seconds |
| Extra read while the stream or the last read has failed | Every 15 seconds |
| Gap between two reads | At least 1 second |
| Page shows Off | After 5 minutes with no good read |
| Feed kept after its last page leaves | 30 seconds |

If a feed stops on an error, it logs it and its open pages show Off at once. The next page to open starts a new one.

## Adding the next live page

1. Add a kind to `TournamentChangeKinds` and to its `All`.
2. Send it: a new rule in `LiveUpdateInterceptor`, or another sender of the same `LiveUpdate` payload.
3. In the web server, add a feed beside `LaneAssignmentsFeed` that watches the same stream through `ITournamentChangeStreams` and reads its own data when it hears that kind. Register it as a singleton.
4. On the page, subscribe to the feed and show `LiveStatus` with the page's own "Live" text.

A page whose read needs a sign-in takes no shared feed: the feed runs outside any person's session. It uses `LiveReader` itself, from the page, and never starts it with `DetachedTask`, which drops the sign-in.

Each stream belongs to one tournament. A live page about something else needs a change to how streams are keyed. `LiveUpdateHub` holds 16 waiting messages for each stream: with a second kind, check that a channel full of one kind cannot drop the other.
