# Software Backdoor — Architecture Plan

## Purpose

Until the WinForms application ("**the Software**", repo `nebamgmt-v3`) is retired, it stays the system of record for bowler, tournament, and membership data. The website's own database needs to mirror what happens in the Software in near-real time, so that when the Software is finally sunset, the website's data already reflects every action taken in the Software — no one-shot migration required.

This is done with a set of temporary endpoints under the `/legacy` route prefix ("**the backdoor**"). The Software calls these as user actions happen (create bowler, update bowler, etc.), and the website does whatever work is needed to make its own database match.

This document is the standing set of architectural decisions for the backdoor. Individual endpoints get their own branches/PRs; each should follow this doc rather than re-deciding these questions.

### The Software's repository

`nebamgmt-v3` — `https://github.com/bowlneba/nebamgmt-v3.git`, checked out locally at `/Users/kippermand/Projects/bowlneba/nebamgmt-v3`. When building a `/legacy` endpoint, search this repo for every place the mirrored action can happen (e.g. for a new-bowler endpoint: `AddBowlerBO` and any other path that creates a bowler row) so the matching backdoor call is added at each one, not just the obvious entry point.

---

## Payload Shape — Trigger, Not Data

The Software sends a **trigger**, not a full data payload — an id, plus whatever else that specific action needs to disambiguate it (see File Organization below: the action itself is encoded by which route/file is called, not by a shared `eventType` field):

```json
{ "id": 123 }
```

- `id` is the Software's own database identifier for the affected record (the `neba-fwk` primary key).
- The endpoint looks up everything else itself by querying the Software's database.
- Some actions need more than an id — e.g. a bowler merge needs the duplicate's id too (see `Mappers/Merge` in the Software). That extra field lives in that action's own request DTO, not in a shared generic trigger type.
- **Field naming**: `id` above is illustrative shorthand for "the Software's identifier for the affected record." The implemented `NewBowler` action names its field `NewBowlerRequest(int BowlerId)`, not `Id` — `BowlerId` reads more clearly at the call site for a resource-specific DTO. Each action's request DTO should name its identifier field after the resource it identifies (`BowlerId`, not a bare `Id`), and the Software-side adapter for that action must match whatever name the DTO actually uses (e.g. `{"bowlerId": ...}` for `NewBowler`, not `{"id": ...}`).

**Why not send the full record?** A full-payload contract means every time the website's data needs grow, the Software's outbound call has to change too — touching code in an application we've explicitly decided not to modify. An id-only trigger keeps the Software's side fixed forever; all future changes (new fields, new derived data, bug fixes) live entirely on the website side.

**Why not a shared `eventType` field?** Earlier drafts of this plan had one route per resource with an `eventType` enum dispatching internally. Once each action gets its own file and its own route (see below), the route itself *is* the event type — `POST /legacy/bowlers/new` vs. `POST /legacy/bowlers/update` needs no extra field to say which one happened, and each action's request DTO can be shaped exactly to what it needs instead of a lowest-common-denominator trigger type.

---

## Website Side (`/legacy` routes)

### Framework

- **Minimal APIs**, not FastEndpoints. These are throwaway bridge code, not part of the long-term REPR/CQRS architecture — they don't need the ceremony (no separate Endpoint/Command/Handler/Validator files, no `ErrorOr`).
- Live in their own area of the solution, separate from `Features/*` (`src/Neba.Api/Legacy/`), so it's obvious at a glance which endpoints are permanent and which are meant to be deleted wholesale post-sunset.

### File organization — one file per action, true vertical slice

Each Software action gets its **own single file**, named after the action — `Legacy/NewBowler.cs`, `Legacy/UpdateBowler.cs`, `Legacy/DeleteBowler.cs`, `Legacy/MergeBowler.cs`, etc. Everything that action needs lives in that one file: the route-mapping extension method, the request DTO, a validator if the action warrants one, and the background job class that does the real work. Nothing here is split across folders the way `Features/*` splits Endpoint/Command/Handler — the whole slice is one file, top to bottom.

The route itself is what used to be carried by the `eventType` field — one route per file:

```csharp
// Legacy/NewBowler.cs
namespace Neba.Api.Legacy;

internal static class NewBowlerEndpoint
{
    public static void MapNewBowler(this IEndpointRouteBuilder app)
    {
        // Relative to the group prefix — MapNewBowler() is always called from inside the
        // "/legacy" route group (see LegacyConfiguration.MapLegacyGroup()), which already
        // supplies that prefix. Mapping the full "/legacy/bowlers/new" path here would double
        // the segment to "/legacy/legacy/bowlers/new" once wired through the group.
        app.MapPost("/bowlers/new", (
            NewBowlerRequest request,
            IValidator<NewBowlerRequest> validator,
            IBackgroundJobClient jobs) =>
        {
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            jobs.Enqueue<NewBowlerSyncJob>(job => job.SyncAsync(request.Id, CancellationToken.None));

            return Results.Accepted();
        });
    }
}

internal sealed record NewBowlerRequest(int Id);

// Illustrative — most actions won't need real rules beyond "Id > 0", but this is
// where a file-specific validator lives when one is warranted.
internal sealed class NewBowlerRequestValidator : AbstractValidator<NewBowlerRequest>
{
    public NewBowlerRequestValidator() => RuleFor(x => x.Id).GreaterThan(0);
}

internal sealed class NewBowlerSyncJob(AppDbContext db, IDbConnection legacyConnection, ILogger<NewBowlerSyncJob> logger)
{
    public async Task SyncAsync(int legacyBowlerId, CancellationToken ct)
    {
        // Hangfire jobs run with no HttpContext, so CurrentUserService.ActorId would otherwise
        // fall through to "anonymous" for this job's audit events. Setting the ambient actor
        // here attributes them the same way the triggering /legacy request was (LegacyActor.Id).
        using var _ = AmbientActorContext.SetActor(LegacyActor.Id);

        // Dapper query against neba-fwk, map, Bowler.Create(...) via AppDbContext, SaveChangesAsync.
    }
}
```

A small aggregator (`Legacy/LegacyEndpoints.cs`) calls each file's `Map*` extension so they get wired up from one place in startup — minimal APIs don't auto-register the way FastEndpoints does, so this one bit of central bookkeeping is unavoidable:

```csharp
internal static class LegacyEndpoints
{
    public static void MapLegacyEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapNewBowler();
        app.MapUpdateBowler();
        app.MapDeleteBowler();
        app.MapMergeBowler();
        // ...one line per Legacy/*.cs file
    }
}
```

### Route style is a legacy-only exception

Every `/legacy` route is a POST with the action in the path (`/bowlers/new`, `/bowler-memberships/delete`), and the Software's `WebsiteSyncAdapter` sends POST only. That is acceptable only because the whole `Legacy/` folder, the adapter and the API key are deleted at Software sunset. A single resource route with `PUT`/`DELETE` verbs was considered for bowler memberships and set aside for consistency with the existing routes. **Do not copy this shape into the permanent API.** Routes outside `Legacy/` follow standard REST: a resource path with the id in the URL, and the HTTP verb names the action.

### Response model — enqueue, don't wait

The Software should never block a user action on the website's round-trip. Each route does the minimum synchronously — deserialize and validate the request — then **enqueues a Hangfire job and returns immediately** (`202 Accepted`). All the actual sync work (Dapper read, domain write) happens in the background job, off the request thread.

This also covers part of the reconciliation question below for free: Hangfire's global `AutomaticRetryAttribute` (already registered for every job via `AddBackgroundJobs`) retries a failed sync automatically without any extra plumbing.

**Skip the existing job ceremony on purpose.** The codebase's standing background-job pattern (`IBackgroundJob` + `IBackgroundJobHandler<TJob>`, dispatched through `HangfireBackgroundJobScheduler.ExecuteJobAsync` for OpenTelemetry activities and `HangfireMetrics`) is right for permanent, first-class jobs — it's not worth it for bridge code that gets deleted at sunset. Instead, enqueue directly against Hangfire's own API from inside the same file (see `NewBowlerSyncJob` above, enqueued via `IBackgroundJobClient.Enqueue<T>(...)`). No `IBackgroundJob` record type, no separate handler interface. It still picks up the global `[AuditJobExecutionFilter]` audit trail (the global registration only skips jobs that already carry that attribute explicitly), just not the custom activity/metrics wrapping — an acceptable trade here.

Two different data sources are in play inside each `*SyncJob`, and they get different treatment:

- **Reading from the Software's database** (`neba-fwk`) — plain **Dapper** against a raw `IDbConnection`. This is a foreign, external data source with no domain model of its own; a lightweight query for exactly the columns needed is appropriate. No repository abstraction, no EF model for the legacy schema.
- **Writing to the website's own database** — still goes through the **website's own `AppDbContext` and domain aggregates** (`Bowler.Create(...)`, `Season.AssignX(...)`, etc.), not raw SQL. Skipping FastEndpoints/CQRS ceremony is about cutting boilerplate for temporary code, not about bypassing the domain's own invariants — the aggregates are what keep the website's data valid, and that doesn't stop mattering just because the trigger came from `/legacy` instead of a normal endpoint.

### Example — `Legacy/NewBowler.cs`

1. `POST /legacy/bowlers/new` receives `{ id }`, validates it, enqueues `NewBowlerSyncJob.SyncAsync(id, ct)`, returns `202 Accepted`.
2. *(in the background job)* Dapper query against `neba-fwk` for the bowler row (and whatever related rows are needed — address, membership, etc.) by `id`.
3. Map the legacy row(s) into whatever the website's domain needs.
4. Look up whether the website already has a record for this Software id via its `LegacyId`/`SoftwareId` column.
5. Call `Bowler.Create(...)` on `AppDbContext` and `SaveChangesAsync`.

### Security

All `/legacy` routes sit behind a single shared **API key**, checked via a Minimal API endpoint filter (or route-group filter) on the `/legacy` group — not the website's normal cookie/policy-based auth, since the caller is a machine, not a logged-in user. Key lives in Key Vault like other secrets.

### Audit attribution

The audit system's actor id normally comes from the caller's `ClaimTypes.NameIdentifier` claim (`CurrentUserService.ActorId`), which falls back to `"anonymous"` when there's none — indistinguishable from a real anonymous public request. `/legacy` calls need to be distinguishable, so:

- `LegacyApiKeyFilter` stamps a `NameIdentifier` claim of `LegacyActor.Id` (`"software-sync"`) onto `HttpContext.User` once the API key checks out, so the HTTP-level audit event for the `/legacy` request itself is attributed correctly.
- The enqueued `*SyncJob` runs on a Hangfire worker thread with no `HttpContext`, so it can't inherit that claim. Each `*SyncJob.SyncAsync` sets the same actor via `AmbientActorContext.SetActor(LegacyActor.Id)` (an `AsyncLocal`-backed ambient value `CurrentUserService.ActorId` checks first, ahead of the claim) so the job's own audit events — including the EF writes it makes via `AppDbContext` — are attributed the same way, not to `"anonymous"`.

---

## Testing

Every `Legacy/*.cs` action file has four distinct things that can be wrong, and each gets tested at the layer where it actually lives — don't collapse them into one giant end-to-end test per action, and don't skip a layer because another layer "probably covers it."

### 1. Request validation

Standard FluentValidation unit test against the action's own validator (e.g. `NewBowlerRequestValidator`), same shape as validator tests anywhere else in the codebase — `[UnitTest]`, `[Component("Legacy")]`, one `Theory`/`Fact` per rule.

### 2. Endpoint + auth (integration)

One integration test class per action (`tests/Neba.Api.Tests/Legacy/{Feature}/{Action}Tests.cs`, etc.), built directly on `Microsoft.AspNetCore.TestHost` (`WebApplication.CreateBuilder()` + `builder.WebHost.UseTestServer()`) — not `Microsoft.AspNetCore.Mvc.Testing`'s `WebApplicationFactory<Program>` — since these are standalone Minimal API delegates with no dependency on the real `Program`, and a bare `TestHost` app avoids standing up the rest of the application's infrastructure just to exercise one route. **Map the route through the real `MapLegacyGroup()` extension (group prefix + `LegacyApiKeyFilter`), not the action's own `Map{Action}()` directly** — mapping the action method alone bypasses both the `/legacy` prefix and the filter, so the test would pass even if the route were unreachable or unsecured as deployed (this exact gap shipped once, in the first `NewBowler` action). Covers:

- Missing/wrong `X-Api-Key` → `401`. (The filter's own logic — missing key, wrong key, matching key — is already covered once, generically, by `LegacyApiKeyFilterTests`; don't re-assert `CryptographicOperations.FixedTimeEquals` behavior per action, just confirm the group filter is actually wired to this route.)
- Invalid body (fails the validator) → `400`.
- Valid request + valid key → `202 Accepted`, and the right job was enqueued with the right argument. Replace the real `IBackgroundJobClient` registration with a `Mock<IBackgroundJobClient>(MockBehavior.Strict)`, `.Verifiable()` on the `Enqueue<TSyncJob>(job => job.SyncAsync(expectedId, It.IsAny<CancellationToken>()))` setup, `VerifyAll()` in the assert.

### 3. Sync job — mapping logic (unit)

The part of a `*SyncJob` that decides *what* to do with a legacy row (map fields, decide create-vs-update via `LegacyId`, call `Bowler.Create(...)`/aggregate methods) is pure logic once it has the row in hand — test it as such. Structure each `*SyncJob` so the Dapper query and the mapping are separably testable: either extract a `private static`/internal pure mapping method taking a plain row DTO (`LegacyBowlerRow` or similar) and returning the domain call's inputs, or test the whole `SyncAsync` against an in-memory/SQLite `AppDbContext` (same `Microsoft.EntityFrameworkCore.Sqlite` package already used elsewhere in this test project) with a **fake `IDbConnection`/query result** standing in for the Dapper read. Either way, this test never touches a real SQL Server — it's asserting "given this legacy row, the website ends up with this aggregate state."

### 4. Sync job — legacy query correctness (integration)

The Dapper query itself (column names, joins, `WHERE` clause matching `neba-fwk`'s actual schema) needs to run against something schema-real, not mocked — an `IDbConnection` can't be usefully mocked for arbitrary SQL text anyway (Dapper's `Query`/`QueryFirstOrDefaultAsync` are extension methods over the raw connection, not an interface seam). Reuse the project's existing Postgres Testcontainers fixture (`Neba.TestFactory.Infrastructure.PostgreSqlFixture`/`AppDbContextFixture`) and open a second, plain `NpgsqlConnection` to it, standing in for the real MSSQL `neba-fwk` connection — Dapper works against any real ADO.NET `IDbConnection`, so the vendor doesn't need to match production for this purpose. Scope the legacy table with a per-connection `CREATE TEMP TABLE` (shaped like the real `neba-fwk` table) rather than a permanent schema addition — it's gone as soon as the connection closes, so it needs no cleanup and can't collide with the shared fixture's own schema/Respawn reset. Seed a handful of known rows and assert the Dapper query returns the expected mapped row(s) for a given id (including the "no such id" / "id belongs to a merged/deleted record" edge cases the query needs to handle). Reach for `Testcontainers.MsSql` instead only if a specific test genuinely needs MSSQL type-fidelity that Postgres can't stand in for — this was tried in the other direction first (SQLite was rejected for dynamic-typing mismatches with Dapper's record-constructor mapping) and a same-Postgres temp table was preferred over adding a second, MSSQL-specific container package.

### 5. Idempotency (integration)

Because Hangfire's global `AutomaticRetryAttribute` retries automatically and the Software has no dedup on its side, every `*SyncJob` needs an explicit test that running `SyncAsync` twice for the same legacy id is safe: first run creates the website record and stamps its `LegacyId`, second run finds it via `LegacyId` and updates (or no-ops) rather than creating a duplicate. This is the one test per action worth writing as genuinely end-to-end (real Testcontainers-backed `AppDbContext` + the mapping logic together), since the whole point is asserting persisted state after two calls, not just the second call's mapped inputs.

### What NOT to test

- Don't write a test asserting `202 Accepted` is returned *and* separately re-verify the job's internal correctness in the same test — layers 2 and 3/4 above are deliberately independent so a broken mapping doesn't also fail the endpoint test (and vice versa).
- Don't build FastEndpoints-style `Factory.Create<TEndpoint>()` tests for these routes — that's a FastEndpoints-specific unit-test harness, and `/legacy` routes are plain Minimal API delegates. Use `TestHost` as described above.

## Software Side (WinForms, `nebamgmt-v3`)

### Where the outbound call is wired in

Each Software `*BO` class (`AddBowlerBO`, `UpdateBowlerBO`, etc.) already funnels through a `DataAccess.Add(...)` / `.Update(...)` call inside a `try`/`catch(DatabaseCommitException)` block (see `BaseAdd.vb`, `AddBowlerBO.cs`). The backdoor call goes **after** that local database commit succeeds — never before, and never in a way that can make the local operation fail because the website was unreachable.

### Failure philosophy

The Software already has a precedent for "call an external HTTP service, don't blow up if it's unreachable": `Adapters/HttpPostAdapter.vb`'s `SmartyStreetsAdapter` checks connectivity first and calls `SetError(...)` (which the BO's existing `Errors`/warning plumbing surfaces to the presenter) rather than throwing. The backdoor call follows the same shape:

- Fire the request after the local commit.
- On failure (network, non-2xx, timeout), log/record it and surface a **non-blocking warning** through the existing `SetWarning`/`Errors` mechanism — the user's action in the Software still succeeded locally.
- No retry queue on the Software side. This is bridge code; a dropped sync is expected to be rare and is a website-side reconciliation problem (see Open Questions), not something worth building durable messaging for on a 4.8 WinForms app that's going away.

### New adapter, not a new pattern

A new small adapter (parallel to `HttpPostAdapter`) wraps the outbound call: builds the JSON body, sets the API key header, posts to the configured `/legacy` base URL (per-environment, same way `App.{Config}.config` already varies other settings), and returns success/failure to the calling `*BO`.

---

## Decisions

- **Legacy DB reachability**: `neba-fwk` is Azure SQL Database, already open to all IP addresses (multiple users connect from different locations). No networking work needed — the website's Dapper connection just needs a connection string in Key Vault.
- **Legacy-id mapping**: each website aggregate that mirrors a Software entity carries a nullable `LegacyId`/`SoftwareId` column holding the `neba-fwk` primary key. A `*SyncJob` uses it to decide create-vs-update against the website's own data. These columns get dropped once the Software is sunset and the mapping is no longer needed.
- **Reconciliation safety net**: no diff/backfill job for now. Hangfire's automatic retry covers transient failures; permanent failures surface in the Hangfire dashboard's failed-jobs list and get handled manually if/when they show up. Revisit only if manual intervention turns out to be frequent enough to be worth automating.

---

## Sunset

When the Software is retired, the entire `src/Neba.Api/Legacy/` folder, the API key, and the Software-side adapter all get deleted together — none of this is meant to outlive the migration.

This is the full list of what goes with it. When a feature adds something that only the Software needs, add it here in the same branch.

### Replace first

The website relies on these today, so build its own version before deleting.

- **Creating and editing** bowlers, memberships, tournaments, squad scores and results, which arrive through `/legacy` and the weekly sync.
- **Registrations** arrive only through `/legacy` and the weekly sync.
- **Season completion:** season stats and the season awards run from jobs in `Legacy/`.
- **Placement play source:** `LegacyPlacementPlaySource` implements `IPlacementPlaySource`; read the website's own tables instead.
- **SSN entry:** SSNs reach the website only from the Software. TIN matching (#298) cannot take a new bowler's SSN, and its "No SSN" state tells staff to add it in the Software.
- **Unresolved skipped results:** settle every row in `skipped_tournament_results` before dropping the table. A row with `removed_scholarship` set holds a mark to put back on the result by hand.

### Code

- `src/Neba.Api/Legacy/`, its two calls in `Program.cs` (`AddLegacy`, `MapLegacyGroup`, `MapLegacyHealth`) and two in `InfrastructureConfiguration.cs` (`UseLegacyWeeklySync`, `UseLegacySsnBackfillJobs`).
- **Recurring jobs:** call `RemoveRecurring` for `legacy-weekly-sync`, `legacy-ssn-backfill-dry-run` and `legacy-ssn-backfill`, and delete those calls once every environment has deployed them (CLAUDE.md, Hangfire PostgreSql).
- **Address write-back:** `ISoftwareAddressWriteBack`, `SoftwareAddressStatus`, the "send again" endpoint and the "Not sent to the management software" filter, counts and marks.
- **Legacy factories and ids:** `BowlerMembership.CreateFromLegacy`, `Bowler.AddLegacyMembership`, `MembershipType.FromLegacyId`, `Registration.CreateFromLegacy`, `Registration.UpdateFromLegacy`, the `LegacyId` errors, `BowlerSsnStore.FindLegacyIdsWithoutSsnAsync`, and `legacyId` parameters on `Tournament` and `Squad`.
- **Skipped results:** `SkippedTournamentResult` and its readiness checks, contracts and Earnings page text.
- **Kept scholarship marks:** only a sync removes and re-adds a result, so once the website is the source of truth nothing needs to keep the mark. Delete `RemovedScholarship`, `KeepScholarship`, `TournamentResult.RestoreScholarship` and the `legacyBowlerId` parameter on `UpsertResult` and `AddResult`.
- **Tests:** `tests/Neba.Api.Tests/Legacy/`, `tests/Neba.TestFactory/Legacy/`, and the e2e mock data for anything above.

### TIN matching (#298)

- `bowler_tax_differences`, `BowlerTaxDifference`, `OwnedField`, the difference comparer and its alert, the "Differs from Software" filter and mark, `GetTaxProfileCounts` and the portal Home count.
- Name ownership, since the website then owns every name: `bowler_tax_profiles.owner`, `NameOwner`, the `ReturnToSoftware` endpoint and button, `ISoftwareBowlerRefresh`, and the "Software" wording on the bowler tax record.
- Keep the history table, including past "returned to Software" rows and the value that reads them.

### Wording and names

Remove every mention of the Software that is left: page text, toasts, error messages, Discord alerts, help pages, API summaries, contract fields (`HasSoftwareRecord`, `DiffersFromSoftware`) and class names. Today the text is mostly on the address pages and the bowler tax record. Find it with `grep -rniE "the software|management software|software" src docs/help`.

Open question for that time: the bowler tax record shows "Name comes from". With no Software, that fact may have nothing left to say. Decide then whether to drop it or reword it.

### Database (one migration, after the code stops reading them)

- `legacy_id` on bowlers, bowler memberships, bowling centers, tournaments, squads and registrations.
- `bowlers.legacy_address_text`, `software_address_status`, `software_address_status_at_utc`, `software_previous_address_text`.
- `app.skipped_tournament_results` (holds `legacy_bowler_id` and `software_prize_money`).
- `app.bowler_tax_differences` and `bowler_tax_profiles.owner`.

### Settings and deploy

- Secrets `Legacy--ApiKey`, `Legacy--ConnectionString`, `Legacy--SsnPassphrase`, `Legacy--WriteUsername`, `Legacy--WritePassword`: remove from `AppHost.cs`, from `cd.yml`, `staging.yml` and `hotfix.yml`, from GitHub secrets, from Key Vault and from developer user secrets.
- `.github/scripts/check-ssn-passphrase.sh` and its test, with the steps that run them (find with `grep -rn check-ssn-passphrase .github/workflows`).
- The website's login on the Software's database.

### Docs

- `docs/ubiquitous-language.md`: entries marked "Removed at Software sunset" or "Temporary", and the Software wording in the TIN matching terms.
- `docs/help/`: pages that mention the Software (today `series-advancement.md`, `membership-dashboard.md`, `verify-bowler-address.md`, `verify-bowling-center-address.md` and TIN matching's page).
- `CLAUDE.md` and `docs/learnings/`: rules about `/legacy` and the Software.
