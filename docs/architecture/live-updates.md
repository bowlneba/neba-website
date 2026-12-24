# Live updates

Open pages change within about two seconds of the website saving a change. This page is the API's half. [ADR-0013](../adr/0013-live-updates.md) says why it is built this way.

"The website" below is `Neba.Website.Server`. It reads the API's stream and updates its open pages; a visitor's phone never reads the API.

## The path of a message

1. A registration job, or any other save, commits a change.
2. `LiveUpdateInterceptor` sends one Postgres notification on the `live_updates` channel, on the save's own connection. It holds the tournament's ID and the kind (`01J…:lanes`), never data. Inside a transaction Postgres sends it on commit.
3. `LiveUpdateListener`, one in each copy of the API, hears it over a connection of its own and hands it to `LiveUpdateHub`.
4. The hub writes the kind to every open stream for that tournament.
5. The website hears `changed` and reads the list again.

Sending can hold a save for two seconds at most, and a failure to send never fails the save.

The interceptor sends for a save that adds, changes or removes a registration, a squad or a tournament. `ExecuteUpdate`, `ExecuteDelete` and the synchronous `SaveChanges` send nothing.

## Endpoints

Both are public and share the `tournament-page` rate limit (600 a minute for each address) with the two other routes the tournament page calls.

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
| Streams from one address on one copy | 100, then 503 |
| Listener retry after a lost connection | 2 seconds; it then tells every stream that anything may have changed |
| Listener checks its connection | Every 30 seconds |

The meter `Neba.Api.LiveUpdates` counts open streams and messages received.

## Adding the next live page

1. Add a kind to `TournamentChangeKinds` and to its `All`.
2. Send it: a new rule in `LiveUpdateInterceptor`, or another sender of the same `LiveUpdate` payload.
3. The page reads its own data again when it hears that kind.

Each stream belongs to one tournament. A live page about something else needs a change to how streams are keyed. `LiveUpdateHub` holds 16 waiting messages for each stream: with a second kind, check that a channel full of one kind cannot drop the other.
