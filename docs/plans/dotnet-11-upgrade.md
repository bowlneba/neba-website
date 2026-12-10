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

Runtime behavior (measure each):

- [ ] **Runtime async** (`runtime-async=on`): trial, compare test times and an API load test, then decide. Opt-out is per project. Write an ADR if adopted.
- [ ] **Native OpenTelemetry tracing**: check whether `OpenTelemetry.Instrumentation.AspNetCore` is still needed in `Neba.ServiceDefaults` (`AddSource("Microsoft.AspNetCore")`). Remove only if traces stay equivalent.
- [ ] **Zstandard response compression**: evaluate for the API.
- [ ] **SignalR re-authentication** on live Blazor circuits, so a role or permission change applies without a reconnect. See [dotnet-11-blazor.md](dotnet-11-blazor.md), Part 2, item 6.
- [ ] **Fetch Metadata CSRF**: decide whether to drop `UseAntiforgery()` and tokens. Today token validation behaves as on .NET 10. If dropping: check ingress passes `Sec-Fetch-Site`, test a forged cross-origin post gets 400, and ship it on its own.
- [ ] **Blazor features**: [dotnet-11-blazor.md](dotnet-11-blazor.md), Part 2.
- [ ] **EF Core features**: [dotnet-11-efcore.md](dotnet-11-efcore.md), Part 2.

Tooling:

- [ ] **Razor tooling**: try `~/` asset paths on one page and check they work with fingerprinted assets.
- [ ] **.NET skills repo** (`github.com/dotnet/skills`): compare with our own `dotnet-aspnet-core` and `dotnet-blazor` skills.

Evaluate only (do not adopt without a decision and an ADR):

- [ ] **Union types**: `ErrorOr<T>` stays our command result type. Candidates are closed sets of unrelated types that use marker interfaces. Value-type cases box, and `default(union)` holds null. Test the FastEndpoints path first.
- [ ] **`closed` hierarchies**: domain type families we own. The subtype list becomes public API. Check the feature-boundary architecture test.
- Skip: extension indexers, async validation (validators stay structural), Entra ID scaffolding, Blazor WebAssembly items.

### Before the PR into `release/v1.5.0`

- [ ] CI green on the PR (not yet run on this work).
- [ ] Click through the signed-in data-entry pages. Check that field errors show and leave no gap when valid.
- [ ] Open the full-standings modals on the stats page and scroll (`Virtualize`).
- [ ] Compare the SQL of the heaviest queries (tournaments, stats, bowler search) with net10.
- [ ] Check that a retried `MigrateAsync` leaves no partial state (EF 11 now retries migrations).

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
- Rollback = activate the previous Container Apps revision (revision mode per ADR-0001) or redeploy the previous release tag's image. The upgrade has no schema change.
- Watch after deploy: container start time and memory (runtime changes can shift both; check the Container Apps scale and cost settings in ADR-0001), health checks, and App Insights for new exceptions.

## Reference links

- Issue: https://github.com/bowlneba/neba-website/issues/132
- Newsletter: "NET 11 and C# 15 is out today!" Anton Dev Tips, 2026-11-10 (antondevtips.com/blog/new-features-in-dotnet-11-and-csharp-15)
- C# 15 skill: `csharp-15` (attached to the planning session; covers `with(...)`, unions, `closed`, extension indexers, labeled jumps, memory-safety preview)
- Microsoft: breaking changes in .NET 11, EF Core 11 breaking changes, What's new in .NET 11 / ASP.NET Core 11 / EF Core 11 / C# 15 / Aspire (learn.microsoft.com/dotnet)
- Video notes (2026-11-12): Daniel Roth, ".NET 11 web development with ASP.NET Core and Blazor", and the Blazor Server session. Notes are in this plan and in [dotnet-11-blazor.md](dotnet-11-blazor.md).
- EF Core 11 session (.NET Conf, 2026-11-13): notes are in [dotnet-11-efcore.md](dotnet-11-efcore.md).
- Issue comment 2026-08-25: Daniel Roth's ASP.NET Core 11 / Blazor session notes (async validation, SSR parity, virtualization, Aspire WASM)
