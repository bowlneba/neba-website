# ADR-0013: Live Updates over Postgres Notifications and Server-Sent Events

## Status

Proposed

## Context

The tournament page shows each squad's lanes, and open pages should change within about two seconds of a save (#310). Squad scores (#311) come next. The API runs as several copies (ADR-0001), so a save on one copy must reach streams held by the others. A bowling center's visitors share one address, and 200 of them can have the page open at once.

## Decision

- **Postgres carries the message between API copies** (`LISTEN` and `NOTIFY`). The message names a tournament and a kind, never data.
- **The save sends it**, from an EF interceptor, right after it commits. No background job, so it does not wait in a queue again. It is a signal, not a domain event, and does not go through `IDomainEventPublisher`.
- **The website reads the API's stream, not the visitor's phone.** Each website copy holds one server-sent event stream for each tournament being watched, reads the list once for each change, and updates its pages over the connection each already has.
- **A lost message is accepted.** Readers ask again every 60 seconds.

### Turned down

- **Redis**, as a backplane: one more paid resource.
- **The phone reading the stream**: the page already holds a connection to the website, and the API's per-address limit would refuse a center full of phones.
- **A background job or an outbox**: a second wait, for a message that is safe to lose.

## Consequences

- No new resource or table. The API holds one more database connection for each copy.
- `ExecuteUpdate`, `ExecuteDelete` and the synchronous save send nothing; the 60-second check covers them.
- The website needs sticky sessions, so a visitor's connection stays on one copy.

## When to look again

- More than about 10 API copies, when one connection each starts to cost.
- A message that must not be lost.
