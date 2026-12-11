# .NET 11 / EF Core 11 / C# 15 Upgrade Plan

Tracks issue [#132](https://github.com/bowlneba/neba-website/issues/132). Updated 2026-12-10. This file lists what is left; the original plan is in git history.

## Decisions

| Topic | Decision |
| --- | --- |
| Policy | NEBA tracks every annual .NET release. |
| Support | .NET 11 is STS: 24 months, through November 2028. |
| Target release | **v1.5.0** (`release/v1.5.0`). |
| Branches | The upgrade is on `dotnet11`. Feature work branches from `dotnet11` and merges back into it. Then one PR takes `dotnet11` into `release/v1.5.0`. |
| Out of scope | Preview or experimental features (unsafe memory-safety preview, vector search, DBSC), and non-upgrade refactors. |

## Done

- net11.0, EF Core 11 and Npgsql 11, in one step. No `sdk` block in `global.json`.
- CI and deploy workflows on the .NET 11 SDK.
- Fixed three behavior changes: `double` to `decimal` precision, the hidden `ValidationMessage` element, and dropped OpenAPI schemas (see `docs/learnings/backend.md`).
- Full staging deploy with migrations against PostgreSQL Flexible Server (2026-12-10).
- C# 15 collection expression arguments, `MinBy`/`MaxBy` where a single-key sort took the first item, and `.config/dotnet-ef.json`.
- Labeled `break`/`continue`: nothing to change (no IDE0410 hits).

## Outstanding

### Feature branch (from `dotnet11`)

Picked 2026-12-10. One item per commit, in this order.

- [x] **.NET skills repo** (`github.com/dotnet/skills`): compared. We have no Blazor skill of our own: `dotnet-blazor` is that repo's plugin, already enabled. Upstream has no match for our `dotnet-aspnet-core` skill, so it stays; updated it for .NET 11. Upstream added `add-aspire-to-blazor` and small edits since our copy: `/marketplace-refresh` picks them up.
- [x] **Double load on pre-render**: fixed by turning pre-rendering off on the two pages that still loaded twice, as `docs/learnings/blazor-ui.md` already requires. `[PersistentState]` not adopted.
- [x] **Zstandard response compression**: adopted for anonymous `GET`s. Local API, 2026-12-10: `/stats` 2,345,794 to 91,180 bytes (median 28.6 to 15.7 ms), `/tournaments/champions` 341,674 to 55,713 bytes, `/hall-of-fame/points` 118,794 to 17,303 bytes. Signed-in and `POST` responses stay plain.

### Skipped (checked 2026-12-10)

| Item | Why we skipped it | Revisit |
| --- | --- | --- |
| Runtime async (`runtime-async=on`) | Microsoft's [runtime async page](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/runtime-async) calls it a preview, and preview features are out of scope. No load tool to measure a gain. | When Microsoft drops the preview label, or at the .NET 12 upgrade. |
| Built-in OpenTelemetry tracing | `Azure.Monitor.OpenTelemetry.AspNetCore` still depends on `OpenTelemetry.Instrumentation.AspNetCore`, so removing our reference gains little and risks the health check filter and span tags. | When the Azure Monitor package drops that dependency. |
| Drop `UseAntiforgery()` for Fetch Metadata checks | Tokens work today; removing them weakens a defense for little gain. | If tokens cause real failures, or Blazor stops supporting them. Own PR. |
| Sign-in refresh on live circuits | Trialed: never fires with our 7-day cookie. Capping the lifetime works, but a removed permission can wipe a half-filled form, and the API already enforces the change within 15 minutes. | If staff on shared computers need other tabs to clear after sign-out, or permissions must change on open pages. First test whether `/_blazor/refresh` extends the sliding cookie. |
| Union types | No candidate: our empty interfaces (`IDomainEvent`, `ICommand<T>`, `IQuery<T>`) are open sets. `ErrorOr<T>` stays. | When a feature needs a fixed set of unrelated types. |
| `closed` hierarchies | Only two abstract classes (`AggregateRoot`, `LogoUploadEndpoint<T>`), and nothing switches over their subtypes. | When a domain type family appears that code switches over. |
| `~/` asset paths | Found no such feature for `.razor` files. `App.razor` already uses `@Assets`. | Only if Microsoft documents it for components. |

Never in scope: extension indexers, async validation (validators stay structural), Entra ID scaffolding, Blazor WebAssembly items.

Blazor and EF Core skips are in their own files.

### Before the PR into `release/v1.5.0`

- [ ] CI green on the PR (not yet run on this work).
- [ ] Click through the signed-in data-entry pages by hand. Checked 2026-12-11 without a hand pass: Playwright (mock API) passes, and a valid field renders nothing on interactive pages, so no gap can appear there.
- [x] Full-standings modals scroll (`Virtualize`): `Stats.spec.ts` scrolls to the last bowler in all three browsers (2026-12-11).
- [x] SQL compared with net10 (2026-12-11, 273 query tests on both): only the tournament list and detail queries changed. EF 11 drops redundant ID columns and `ORDER BY` keys. Not timed on real data.
- [x] A retried `MigrateAsync` leaves no partial state (2026-12-11): an injected transient error at each of 487 points, both contexts, always ended with the same schema and row counts as a clean run. Not tried against a restarted server.

### Later, when something else allows it

- [ ] Review the BL0012, BL0013 and BL0016 suggestions (`.globalconfig`). Start with BL0013, stale sign-in state.
- [ ] Turn BL0014 back on when an SDK update stops its analyzer crashing.
- [ ] Remove the upper bounds on `Microsoft.AspNetCore.OpenApi` and `Microsoft.OpenApi` when `Asp.Versioning.OpenApi` accepts `Microsoft.OpenApi` 3.x.
- [ ] `MessagePack` stays below 4.0 while StreamJsonRpc depends on 2.x. Decide whether to keep the direct reference.
- `Verify.XunitV3` stays below 33 (paid tier).
- `OwnedNavigationComplexPropertyExtension` stays: earlier migration files call it.

## Rollout and rollback

- Keep the last net10 release tag. A hotfix for production in the meantime cuts from that tag and deploys on net10 (see `docs/learnings/hotfix.md`).
- Hotfixes never run migrations. A phase 2 release with a model change ships by the normal release path only.
- Rollback = revert on a `hotfix/*` branch cut from the production tag and deploy it with `hotfix.yml` (see `docs/learnings/hotfix.md`). Container Apps run in single-revision mode, so there is no instant switch. The upgrade has no schema change.
- Watch after deploy: container start time and memory (runtime changes can shift both; check the Container Apps scale and cost settings in ADR-0001), health checks, and App Insights for new exceptions.

## Reference links

- Issue: https://github.com/bowlneba/neba-website/issues/132
- Newsletter: "NET 11 and C# 15 is out today!" Anton Dev Tips, 2026-11-10 (antondevtips.com/blog/new-features-in-dotnet-11-and-csharp-15)
- C# 15 skill: `csharp-15` (attached to the planning session; covers `with(...)`, unions, `closed`, extension indexers, labeled jumps, memory-safety preview)
- Microsoft: breaking changes in .NET 11, EF Core 11 breaking changes, What's new in .NET 11 / ASP.NET Core 11 / EF Core 11 / C# 15 / Aspire (learn.microsoft.com/dotnet)
- Video notes (2026-11-12): Daniel Roth, ".NET 11 web development with ASP.NET Core and Blazor", and the Blazor Server session. Notes are in this plan and in [dotnet-11-blazor.md](dotnet-11-blazor.md).
- EF Core 11 session (.NET Conf, 2026-11-13): notes are in [dotnet-11-efcore.md](dotnet-11-efcore.md).
- Issue comment 2026-08-25: Daniel Roth's ASP.NET Core 11 / Blazor session notes (async validation, SSR parity, virtualization, Aspire WASM)
