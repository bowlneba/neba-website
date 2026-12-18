# Testing learnings

Moved from CLAUDE.md. Read the relevant section before writing integration tests, mutation-testing, or log assertions.

### Process-Wide Static State Leaks Between Integration Tests (MTP Shared-Process Test Runner)

Microsoft.Testing.Platform (MTP) runs the **entire test assembly in one shared process**. Any integration test that mutates a library's process-wide static/global configuration — rather than something scoped to its own DI container — leaks that mutation into every other test for the rest of the run, including tests in completely unrelated feature areas. This class of bug is especially nasty because:

- It only manifests when the polluting test happens to run (or finish initializing) before the affected test, so it's **order/parallelism-dependent** and can look like flakiness that comes and goes between local runs, CI runs, and Debug vs. Release builds (different JIT/thread-scheduling timing changes which interleaving actually occurs).
- The affected test's failure has nothing to do with its own code, making it look like an unrelated regression.

**Confirmed instances found (both fixed by removing/disabling the global mutation in the polluting test's `DisposeAsync()`/setup, not by touching the affected test):**

1. **FastEndpoints `ValidatorOptions.Global.PropertyNameResolver`** — `ApiAuditMiddlewareIntegrationTests` (`tests/Neba.Api.Tests/Auditing/`) called `_app.UseFastEndpoints()`, which — since FastEndpoints' `Config.Validation.UsePropertyNamingPolicy` defaults to `true` — overwrites FluentValidation's static `ValidatorOptions.Global.PropertyNameResolver` to run every validator's `PropertyName` through the app's JSON naming policy. This converted PascalCase property names (e.g. `"SeasonId"`) to camelCase (`"seasonId"`) for every other validator's bare `.Validate()` call in the process for the rest of the run, breaking dozens of unrelated validator tests across the suite. **Fix**: `_app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);` — disable the option at the point of use rather than saving/restoring the resolver in `DisposeAsync()` (restore-after-the-fact still leaves a race window for tests running concurrently during the polluting test's lifetime).
   - **This same bug recurred** in `DeleteArticleEndpointAuthorizationTests` (`tests/Neba.Api.Tests/Features/News/DeleteArticle/`), a new integration test that builds its own real `WebApplication` and called `_app.UseFastEndpoints()` bare, plus a second, related static: FastEndpoints' `Factory.Create<TEndpoint>()` (used by every endpoint unit test's `Configure`/`HandleAsync` tests) lazily sets a process-wide static `ServiceResolver.Instance` the first time any real app calls `UseFastEndpoints()` — decompiling `FastEndpoints.dll` (`Factory.AddTestServices`) confirms it's a `static` set once (`if (ServiceResolver.InstanceNotSet) ...`) and never reset. Disposing that test's `WebApplication` in `DisposeAsync()` (via `_app.DisposeAsync()`) left `ServiceResolver.Instance` pointing at a disposed `IServiceProvider`, so every subsequent unrelated `Factory.Create<TEndpoint>()` call in the process (sponsors, tournaments, awards, bowling centers, hall of fame endpoint tests, etc.) threw `ObjectDisposedException: Cannot access a disposed object. Object name: 'IServiceProvider'`. Symptom was flaky — the failure count varied per run (68, then 35) depending on test interleaving. **Fix**: same as above for the naming-policy half — `_app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);` — plus, in `DisposeAsync()`, stop the host with `await _app.StopAsync();` instead of `await _app.DisposeAsync();` (never dispose the `WebApplication`/its `IServiceProvider`), matching the pattern already used by `ApiAuditMiddlewareIntegrationTests`.
2. **Hangfire `GlobalJobFilters.Filters`/`JobActivator.Current` leaks + `[AuditJobExecutionFilter]` double-application — a CI-only flake that took four rounds of fixes to fully resolve.** `AuditJobExecutionIntegrationTests.Execute_ShouldProduceAuditEvent_WhenJobSucceeds` intermittently failed in CI (never locally reproduced despite 8+ repeated full-suite and targeted-collection runs) with `auditEvent.JobExecution.IsSuccess` `False` for a job whose body provably succeeded. This entry documents all four rounds, in order, because the first three were each real, verified bugs that still weren't the (sole) cause — the actual root cause (d) was only found by adding a temporary diagnostic dump of the raw exception into the test's failure message:
   - **(a) `GlobalJobFilters.Filters` leak — initially fixed incompletely.** `HangfireGlobalAuditFilterIntegrationTests` calls `services.AddBackgroundJobs(configuration)` (production code, `BackgroundJobConfiguration.cs`), which registers **three** filters into Hangfire's static, process-wide `GlobalJobFilters.Filters` in one `AddHangfire(...)` call: `AutomaticRetryAttribute`, `HangfireJobExpirationFilterAttribute`, and (via `.AddAuditJobExecutionFilter(...)` → Hangfire's `UseFilter<T>()`) `AuditJobExecutionFilterAttribute`. None of this is scoped to that test's own storage — it applies to **every** job in the process, including `AuditJobExecutionIntegrationTests`'s `AuditableTestJob` in a different test class. The first fix only removed `AuditJobExecutionFilterAttribute` (`GlobalJobFilters.Filters.Remove<AuditJobExecutionFilterAttribute>();`), which is why the flake persisted through two more rounds of fixes below — the leftover `AutomaticRetryAttribute` was still live, so *any* transient exception from *anything* in the filter chain silently retried the job rather than failing it outright, producing the second/duplicate-event symptoms (b) and (c) were built around. **Final fix**: `GlobalJobFilters.Filters.Clear();` in `DisposeAsync()`'s `finally` block — this test is the *only* one in the suite that ever populates `GlobalJobFilters.Filters`, so clearing the whole collection (rather than removing specific known types one by one) is safe and doesn't risk missing a filter added later by a future change to `AddHangfireInfrastructure`.
   - **(b) Double-filter-application when both a global registration and a method-level `[AuditJobExecutionFilter]` attribute apply to the same job** — `AuditJobExecutionFilterAttribute.OnPerforming`/`OnPerformed` (`Audit.Hangfire`) key their `IAuditScope` into `PerformContext.Items` under **fixed strings**, not per-instance keys, so two simultaneously-active instances clobber each other's entry. Decompiling `Audit.Hangfire`/`Hangfire.Core` with `ilspycmd` showed `HangfireJobExecutionEvent.IsSuccess => Exception == null`, and `Exception` is only set inside `OnPerformed` from `context.Exception` — Hangfire propagates **any** filter's thrown exception to the rest of the chain, so if one filter instance's own write throws, the *other* filter's `OnPerformed` can read that borrowed exception and mark an otherwise-successful job `IsSuccess: false`. This is a real hazard in the production Hangfire config, not just test leakage. **Fix**: added `.AuditWhen(context => context.BackgroundJob.Job.Method.GetCustomAttribute<AuditJobExecutionFilterAttribute>() is null && ...DeclaringType?.GetCustomAttribute<...>() is null)` to the global filter registration in `BackgroundJobConfiguration.cs`, making double-application structurally impossible regardless of test ordering/cleanup timing. Verified locally (3 full-suite runs, all green) — but **CI still failed with the identical symptom afterward**, meaning this specific mechanism, while real and worth fixing, was not the (sole) cause of the observed flake.
   - **(c) `WaitForEventAsync` picks the wrong event on retry** — the polling helper used `.FirstOrDefault(e => e.EventType == eventType && e.EndDate.HasValue)`. Hangfire has automatic retry behavior; if a job's first execution attempt fails for *any* reason (transient storage contention, filter interference, etc.), the retried (successful) attempt produces a **second**, separate completed audit event with the same `EventType` — and `FirstOrDefault` returns the stale first (failed) attempt by insertion order, not the actual final outcome. **Fix**: changed to `.Where(...).MaxBy(e => e.EndDate)` so the poll always resolves to the most recently completed event for that type, regardless of how many attempts occurred.
   - **(c) revealed a fourth, confirmatory bug**: switching to `.MaxBy(...)` (which must fully enumerate) turned up `InvalidOperationException: Collection was modified; enumeration operation may not execute.` on `Execute_ShouldProduceAuditEvent_WhenJobFails`. `Audit.Core.Providers.InMemoryDataProvider.GetAllEvents()` returns `_events.AsReadOnly()` — a **live wrapper over its internal mutable list, not a snapshot**. Enumerating it while the Hangfire worker thread concurrently calls `InsertEvent`/`ReplaceEvent` on a *different* job attempt races the test's own read. This is also **direct proof that (c)'s retry theory is real**: `List<T>`'s enumeration-version check only trips on structural changes (`Add`/`Remove`/`Clear`), not on same-index element replacement (`list[i] = x`) — so hitting this exception means a **new** event was being `Add`ed concurrently, i.e. a genuine retry was in flight, not just a replace. **Fix**: wrapped the query in `try { ... } catch (InvalidOperationException) { match = null; }` inside the poll loop, treating a torn read as "try again next iteration" rather than failing the test.
   - **(d) — the actual root cause, found via the diagnostic dump added in the "Status" note below**: once the dump surfaced the real exception, it was `System.ObjectDisposedException: Cannot access a disposed object. Object name: 'IServiceProvider'` at `Hangfire.AspNetCore.AspNetCoreJobActivator.BeginScope` → `Hangfire.JobActivator.BeginScope` → `CoreBackgroundJobPerformer.Perform`. `Hangfire.AspNetCore`'s DI wiring (triggered by `AddHangfire`/`AddHangfireServer` in `AddBackgroundJobs`) sets a **fourth** piece of Hangfire global state beyond `GlobalJobFilters.Filters`/`JobStorage.Current`/`LogProvider`: the static `JobActivator.Current`, pointed at an `AspNetCoreJobActivator` bound to `HangfireGlobalAuditFilterIntegrationTests`'s own `_serviceProvider`. That provider is disposed in `DisposeAsync()`, but `JobActivator.Current` was never reset — so every job on every Hangfire server in the process afterward calls the ambient (disposed) activator to construct the job instance, throwing **before the job body ever runs**. This is what was actually producing `IsSuccess: false` for `AuditableTestJob.Succeed`: `BeginScope` failed pre-execution, and — before (a) was fixed — the leftover `AutomaticRetryAttribute` retried it, but every retry hit the same disposed provider and failed identically, so even the "final" attempt by `EndDate` recorded a failure. **Fix**: `JobActivator.Current = new JobActivator();` in the same `finally` block, resetting Hangfire back to constructing job instances via `Activator.CreateInstance` instead of the disposed DI container.
   - **Status: resolved and confirmed green in CI.** `HangfireGlobalAuditFilterIntegrationTests.DisposeAsync()` now resets all three Hangfire statics it touches — `GlobalJobFilters.Filters.Clear()`, `Hangfire.Logging.LogProvider.SetCurrentLogProvider(null!)`, and `JobActivator.Current = new JobActivator();` — inside one `try`/`finally`, so none can be skipped by an earlier step throwing. `BackgroundJobConfiguration.cs`'s `AuditWhen` guard stays too, since it defends against a real (if not, here, root-cause) hazard. `AuditJobExecutionIntegrationTests.WaitForEventAsync`'s `MaxBy`/`InvalidOperationException` hardening was also kept — Hangfire's automatic retry is real production behavior, not unique to this bug, so picking the latest completed event and tolerating a torn read on a live in-memory collection are correct regardless of what triggers a retry. The temporary diagnostic dump added to surface the actual exception (which is what broke this investigation open) was removed from `Execute_ShouldProduceAuditEvent_WhenJobSucceeds` once the root cause was confirmed — if a similar unexplained flake shows up elsewhere, embedding the matching events' `Exception`/`EndDate` into the assertion's failure message (via Shouldly's message parameter) is the fastest way to get CI to hand you the actual answer instead of guessing.
   - **Lesson**: when two independently-registered filters/handlers/interceptors of the same library type can apply to the same unit of work (a job, a request, an event), check whether the library scopes its own per-execution state (context items, ambient scope, etc.) by *instance* or by a *fixed key* — a fixed key means at most one such filter can safely be active per execution. Separately: any test that polls for "the" event/record produced by an operation should assume the operation might produce more than one (retries, at-least-once delivery, etc.) and select the most recent/final one rather than the first match — and if the source being polled is a third-party in-memory collection, don't assume `GetAllEvents()`-style accessors return a stable snapshot; a live view enumerated against a concurrently-mutating background thread can throw, so poll loops reading such sources should tolerate a transient `InvalidOperationException` as "read again next iteration," not a real failure.

3. **Audit.NET `AzureTableDataProvider` caches its `TableClient` in a `static` `ConcurrentDictionary` keyed by table name alone** (confirmed by decompiling `Audit.NET.AzureStorageTables`). The first provider to write to a given table name pins its connection for the whole process. Two test classes that each start their own Azurite container and both write to `"JobAuditEvents"` therefore share one client, and whichever container was cached first wins. The other class gets `Connection refused` on a dead port (or its events land in the wrong container). It shows up as a deterministic failure only when both classes are in the run, and it looks like the second test's own bug. **Fix**: give each test a unique table name. `BackgroundJobsConfiguration.CreateJobAuditDataProvider` takes an optional `tableName` for this (see `JobAuditDataProviderTests`). Also note `ResilientAuditDataProvider` swallows storage failures, so a test that writes through it should assert the `FakeLogger` snapshot is empty, with the exception text in the failure message, or the real cause stays hidden.

4. **Only the first `UseFastEndpoints(...)` in the process applies its settings.** Later hosts' settings are ignored without any warning, so a test must not rely on its own host's error or serializer options. `FastEndpointsErrorFormat` (a module initializer in `Neba.Api.Tests`) sets production's error format before any test runs; assert that problem-details shape. Test hosts turn off FluentValidation camel-casing, so compare error field names without regard to case.

**When adding a new integration test that spins up a real host/library configuration (`WebApplication`, `IGlobalConfiguration`, `IHostBuilder`, etc.) for the first time in the test suite**: check whether the library being configured exposes any `static`/global mutable state (options classes reached via a static singleton, `GlobalJobFilters.Filters`, `ValidatorOptions.Global`, `Audit.Core.Configuration`, or Hangfire's static `LogProvider`/`JobActivator.Current`/`JobStorage.Current`, etc.). A single `AddHangfire(...)`/`AddHangfireServer(...)` call can touch *several* of these at once — don't assume you've found them all after fixing the first one; enumerate every static field the library's DI extension methods are documented (or observed via decompilation) to set. If so, either avoid touching the option that mutates it, or explicitly reverse/disable the mutation in `DisposeAsync()` **inside a `try`/`finally`** so the reversal isn't skipped if an earlier teardown step throws. Don't assume `[Collection("...Sequential")]` grouping is sufficient protection — it only serializes tests *within* the same collection; it does nothing to stop the static state leaking into tests in *other* collections/classes, which is where these bugs actually surfaced. If a test's failure cause resists a couple of rounds of source-level theorizing, stop guessing and embed the raw exception/state into the failing assertion's message (e.g. Shouldly's message parameter) — the next CI failure will hand you the actual answer.

### API Layer Mutation Testing — FastEndpoints Unit Test Limitations

When writing Configure tests with `Factory.Create<TEndpoint>()`, several categories of mutations are permanently unkillable:

1. **`Get(...)` calls** — FastEndpoints source generation pre-registers route templates at compile time via `SelfRegisteredExtensions.cs`. Even when `Get(...)` is removed from `Configure()`, `Definition.Routes` still contains the route template. Assert routes using `ShouldContain()`, but the route mutation will always survive. Add `"Get"` to `ignore-methods`.

2. **`Version(...)` calls** — `endpoint.Definition.Version.Current` is always 0 when using `FastEndpoints.AspVersioning` (version is applied via `MapToApiVersion` in an `Options()` delegate, not via direct `Version()` call). Add `"Version"` to `ignore-methods`.

3. **`Description(...)` and `Options(...)` calls** — Both store `Action<RouteHandlerBuilder>` delegates that are only invoked during real app startup (not in `Factory.Create<>()` unit tests). `EndpointMetadata` is always empty in unit tests, so `TagsAttribute` lookups return 0 items. Add `"Description"` and `"Options"` to `ignore-methods`.

4. **`return;` after `Send.NotFoundAsync()`** — FastEndpoints base class swallows exceptions thrown after the response has been set. Even if `result.Value` throws (ErrorOr v2), the 404 status remains and assertions pass. Use `// Stryker disable once Statement` before these `return;` guards.

5. **`await Send.OkAsync(...)` at the end of `HandleAsync`** — When this is the last statement, removing it is equivalent (no assertion fails on a void-like call with no state side-effects visible to unit tests). Use `// Stryker disable once Statement` before the final `Send.OkAsync` call.

6. **`Send.CreatedAtAsync(...)` throws `InvalidOperationException` in `Factory.Create<>()` unit tests** — `CreatedAtAsync` resolves a `LinkGenerator` from the endpoint's `HttpContext.RequestServices` to build the `Location` header, and `Factory.Create<>()` does not register one. Rather than skip testing the success path, assert that the call throws with `"LinkGenerator"` in the message — this proves the success branch was reached (the `ErrorOr` mapping and `Strict` mock setup already verify the command was dispatched with the right arguments before the throw). See `RegisterEndpointTests.HandleAsync_ShouldMapRequestToCommandAndTakeSuccessBranch_WhenRegistrationSucceeds` for the pattern.

**`ignore-methods` for API layer** (all five categories above): `"Description"`, `"Options"`, `"Get"`, `"Version"` — add all four to stryker-config.json. Use `// Stryker disable once Statement` inline for the `return;` and `Send.OkAsync` guards.

### API Layer Mutation Testing — `static readonly Lazy<>` Limitation

When a class uses `private static readonly Lazy<T>` (e.g., for a cached dictionary built via reflection), the MTP runner shares the same process across mutant runs. Once the `Lazy<>` is initialized by the first mutant run, subsequent mutant runs for methods that only execute during initialization never re-trigger the factory. All mutations inside those methods survive regardless of test quality.

**Fix — two-step inline disable required per init-only method**:

1. `// Stryker disable all` **inside** the method body (as its first statement) — disables all inline mutations (logical, equality, boolean, statement, bitwise, etc.) scoped to that method body. Place in EVERY init-only method.
2. `// Stryker disable once Block` **before** the method declaration — disables the block removal mutation, which operates at the declaration level and is NOT covered by the body-level disable. Place before EVERY init-only method declaration.

```csharp
// Stryker disable once Block : see BuildEnumNamesByTypeName
private static IEnumerable<Assembly> GetDomainAssemblies()
{
    // Stryker disable all : see BuildEnumNamesByTypeName
    EnsureNebaAssembliesLoaded();
    return AppDomain.CurrentDomain.GetAssemblies()
        .Where(a => a.GetName().Name?.StartsWith("Neba.Domain", StringComparison.Ordinal) == true);
}
```

**Scope rules for inline disable comments** (confirmed empirically):

- `// Stryker disable all` inside a method body: scoped to that method body only. Does NOT span to sibling methods even if `// Stryker restore all` is in a later method. Both disable and restore must be in the SAME method body, or disable placed before a method declaration only covers that immediate method.
- `// Stryker disable once Block` before a method declaration: covers the NEXT block mutation (the method body block removal). One comment = one method.
- `// Stryker disable all` / `// Stryker restore all` at CLASS scope (between method declarations): only covers the immediately following method declaration, NOT a range.

This applies to any `ISchemaProcessor`, startup-cached registries, or other static initialization patterns.

### Log-Content Testing with FakeLogger

- Use `FakeLogger<T>` from the `Microsoft.Extensions.Diagnostics.Testing` NuGet package (version `10.7.0` in `Directory.Packages.props`) when a class's primary behavior involves logging and you need to assert on log level, message content, or structured attributes.
- Add `using Microsoft.Extensions.Logging.Testing;` — that is the namespace `FakeLogger<T>` lives in (the NuGet package name and the namespace differ).
- `FakeLogger<T>` is a real `ILogger<T>` implementation — not a mock — so it satisfies the "never mock ILogger" rule.
- Assert via `logger.Collector.GetSnapshot()` which returns `IReadOnlyList<FakeLogRecord>`, each with `.Level` and `.Message`.
- Each test project that uses `FakeLogger<T>` needs `<PackageReference Include="Microsoft.Extensions.Diagnostics.Testing" />` in its `.csproj`.

All classes that use `[LoggerMessage]` source-generated log methods have dedicated log-assertion tests using `FakeLogger<T>`. When adding a new class that logs, add `Microsoft.Extensions.Diagnostics.Testing` to its test project (if not already present) and add log-assertion tests covering every log level/path.

### Key Vault keys are mocked, not run in a container

`KeyVaultKeyWrapperTests` mocks `CryptographyClient`, an exception to the rule that services wrapping external SDKs use Testcontainers: Key Vault has no local emulator. The unit tests cover version, URI and error handling; wrap and unwrap against a real vault are checked only in Azure.

### E2E mock API: upcoming tournaments and failure overrides

- `MOCK_UPCOMING_TOURNAMENTS` stays empty on purpose. One upcoming tournament replaces the Tournaments page hero (the h1 becomes that tournament's name) and removes the season eyebrow, which `Tournaments.spec.ts` expects. The upcoming card's team link and defending strip are covered by bUnit; if you want them in e2e, give those tests their own mock path first.
- An e2e test that makes the site's API call fail should use a 4xx (400, 422). A 5xx makes the site's resilience policy retry with a back-off longer than the 5 second `expect` timeout, so the error alert never shows in time.
- Per-test state a spec reads back from the mock (`/__mock/last-request`) must be keyed by something the project owns (the mock records `POST /tournaments:<name>`), because the three Playwright projects run the same spec in parallel against one mock server.

### Running Jest on a Mac: `node_modules` is the Linux install

The repo's `node_modules` comes from a `node:24-slim` container (see the lockfile rule), so it holds the Linux native bindings. `npx jest` on macOS fails with "Module <rootDir>/jest.setup.js ... was not found" because the native resolver binding for macOS is missing. Run the JS tests, and `tsx`-based scripts such as the e2e mock API, in the same image instead:

```bash
docker run --rm -v "$PWD":/app -w /app node:24-slim npx jest src/Neba.Website.Server/Components/FocalPointPicker.razor.tests.js
```


### Endpoint tests: Verify snapshots

Endpoint tests are unit tests. They build the endpoint with `Factory.Create<TEndpoint>(handlerMock.Object)` from FastEndpoints and call `HandleAsync` directly. Copy `tests/Neba.Api.Tests/Features/Sponsors/ListActiveSponsors/ListActiveSponsorsEndpointTests.cs`.

- Use `await Verify(endpoint.Response)` to snapshot the full mapped response for the happy path. This is VerifyXunit (`global using static VerifyXunit.Verifier`), not Moq's `Verify`.
- Always use a fixed seed (`Bogus(count, seed)`) in a snapshot test, so the output is the same each run.
- The first run writes `*.received.txt`. Check it, then copy it over `*.verified.txt` and commit the `.verified.txt`.
- Use explicit Shouldly assertions for edge cases (empty collection, error status codes) where the shape needs no snapshot.
- For a handler that returns `ErrorOr<T>`, add one test per error path and assert `endpoint.HttpContext.Response.StatusCode`.
- For a paged endpoint, assert `PageNumber`, `PageSize` and `TotalItems` explicitly. `WithTotalItems` in `PagedResultExtensions` builds the paged result.
- Each endpoint also gets an authorization test (`CreateSponsorEndpointAuthorizationTests`) and a summary test (`CreateSponsorSummaryTests`).

### Blazor tests: `StubApiResponse<T>` for Refit responses

When a page or component calls a Refit interface through `ApiExecutor`, mock the interface with `Mock<I...Api>(MockBehavior.Strict)`. Build the `IApiResponse<T>` it returns with `StubApiResponse<T>` from `Refit.Testing`, never `Mock<IApiResponse<T>>`.

```csharp
using var response = new StubApiResponse<CollectionResponse<SponsorSummaryResponse>>
{
    IsSuccessStatusCode = true,
    StatusCode = HttpStatusCode.OK,
    Content = new CollectionResponse<SponsorSummaryResponse> { Items = items }
};
_mockApi.Setup(x => x.ListActiveSponsorsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);
```

- Wrap the stub in `using var`. Its `Dispose()` does nothing, but `CA2000` flags a bare `IDisposable`.
- Pass the stub straight to `.ReturnsAsync(response)`. Do not add `.Object`: the stub is the `IApiResponse<T>`, not a wrapper.
- `Task<T>` is invariant. When a lambda returns `Task.FromResult(response)`, the type is `Task<StubApiResponse<T>>`. Write `Task.FromResult<IApiResponse<T>>(response)` or declare `IApiResponse<T> response = ...`. In that case use `#pragma warning disable CA2000` with a reason instead of `using var`, because `using` next to `Task.FromResult` trips `CA2025`.
- Mock only the Refit interface. The response it returns is the stub.

### E2E: when to add a Playwright spec

Playwright covers what bUnit cannot: the real browser and the real HTTP stack together. The rule that a new routable page needs a spec is in `.github/instructions/pull-request-review.instructions.md` ("E2E Coverage for New UI Features").

| Add a Playwright test when | Skip it when |
|---|---|
| A new page renders API data (check the data flow end to end) | The logic is inside one component: use bUnit |
| A link changes the URL (navigation between pages) | The state is pure UI inside one component: use bUnit |
| A URL query parameter drives the page | It is data transformation or business logic: use a unit test |
| A modal or overlay opens and closes (button or backdrop) | The page is static, with no API call or interaction |
| An API 404 triggers a redirect or a not-found state | An existing Playwright test already covers the page |
| State survives navigation (the season stays selected across pages) | |
| Keyboard access for an interactive widget | |

When you add a spec:

- Add a mock route in `tests/e2e/mock-api/mock-api-server.ts` for every new API route the page calls.
- Add the spec under `tests/e2e/`. Group by page, and put closely related pages in one file.
- Anchor structural assertions on stable CSS class selectors (BEM, `.block__element--modifier`), not on text.
- Wait with `page.waitForSelector()` in `beforeEach` for data-driven content. Never sleep.

### Integration tests share containers and run in parallel

`PostgreSqlFixture` (behind `AppDbContextFixture` and `SecurityDbContextFixture`) starts one `postgres:17` container per test process, with up to three start attempts. `LegacySqlServerFixture` does the same with one SQL Server container. Do not start a container per fixture: with over a hundred fixture classes, one slow Docker start failed a whole class at random ("Npgsql.NpgsqlException: The operation has timed out", 0 ms, in `InitializeAsync`). Connections use a 60 second timeout for the same reason. Azurite fixtures still start their own containers.

A new class needs nothing beyond `IClassFixture<AppDbContextFixture>` (or the security or legacy fixture); it gets its own database. **Do not add `[Collection]` for a database fixture.** A collection runs its classes one at a time, and the CI job ran out of time that way (`DatabaseTestParallelismTests` enforces this).

The Postgres fixtures migrate one template database per test process and copy it for each class. A test that needs an empty database uses `PostgreSqlFixture` with no template.

### A test host in `Neba.Website.Tests` must read no settings files

The project builds against the website and the API, so either one's `appsettings` files can land in its output folder, by build order. The API's Development file allows only `localhost` and `*.dev.localhost` hosts, so a host built with `CreateBuilder` or `CreateSlimBuilder` can answer 400 to `127.0.0.1` on one machine and work on another. Use `WebApplication.CreateEmptyBuilder` with `UseKestrelCore()` (see `ManagementPortalPipelineTests`).

### E2E: two causes of flaky tests

- **`pressSequentially` does not wait for the field to show.** `fill` and `click` do. On a field that stays hidden until a script attaches (the Hall of Fame search boxes), the letters can be lost. Assert `toBeVisible()` first.
- **One mock server serves every file, worker and browser project, and `/__mock/fail` and `/__mock/delay` are keyed by path alone.** A reset in one test can clear another's override, an override can break another's request, and stored data (an attached sponsor) carries over. In order of preference: give the failing case its own data (`MOCK_CONFLICT_USER_EMAIL`); use a per-project copy (`perProjectTournamentId`); or call `useMockLock('name')` at the top of the spec, which runs that file's tests one at a time across projects. The lock does not protect other files that read the same path, and two tests in one file that share a per-project copy still need `mode: 'default'`.
- **Typing or clicking before the Blazor circuit attaches is lost.** Open an interactive page with `gotoInteractive` when the first thing a test does is act on it.

## Phone tables: wait for the row, not the table

After a stage or year change, `data-compact` on "the table" can match the old table, and a new row shows every column until `neba-data-table.js` reaches it. A reveal helper then sees the control, the column hides, and the click times out with "element is not visible". Wait for `aria-expanded` on the row itself.
