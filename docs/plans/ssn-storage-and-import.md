# SSN Storage and Import

Store bowlers' SSNs on the website, encrypted with the `BowlerPii` key, taken from the management software (the Software): once for every SSN it holds today (a backfill job), then on every bowler create or update there and in the weekly sync. GitHub issue #296. It carries out Iteration 2 of #143 (`docs/plans/encryption.md`). It sends nothing to anyone and adds no UI.

## Implementing this plan

This file is about 5,600 lines. **Do not read it whole.** Read, in order:

1. This section.
2. "Decisions locked in during scoping" (all of it, about 70 lines).
3. "Phase 1: API" → "Changes the code forced on the functional plan" (about 20 lines).
4. "Commit plan".
5. For the commit you are on, only the sections the map below names. Find them by heading (`grep -n "^#" docs/plans/ssn-storage-and-import.md`), not by line number.

Phase 2 has no UI work; read it once (it is short) and skip it after.

### Precedence

When two parts disagree: "Decisions locked in during scoping" wins, then "Changes the code forced on the functional plan", then the code drafts, then issue #296, ADR-0011 and `docs/plans/encryption.md`. The repo wins over the plan on a name that does not match; fix the plan when you find one.

### State of the drafts

- Nothing was compiled or run while planning. Names were checked by grep, and the Hangfire 1.8.25 and Audit.NET 33 members by reflection; EF Core metadata method names in the model tests are from memory.
- Each phase section ends with "Not verified (Phase 1)". Those are the things to prove while coding; most have a test that settles them.
- The migration body under "Database layer" is the **expected** output for comparison. Generate the real one with the command given there; do not paste the expected one.
- A test can only compile once the commit that adds its production type has landed; the commit plan is ordered so each commit's tests compile with that commit.

### Per-commit procedure

For the next unchecked commit in "Progress":

1. Read its entry in "Commit plan" and the sections the map names.
2. Make the changes yourself, in this session.
3. Build: `dotnet build Neba.Website.slnx`. Show errors, not the whole log.
4. Run only that area's tests, for example:
   - `dotnet test --project tests/Neba.Api.Tests --filter-class "*BowlerSsnStoreTests"`
   - `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Bowlers"`

   This repo runs MTP `dotnet test`, so use `--filter-class`, `--filter-trait` or `--filter-query`, never VSTest's `--filter`. A project with zero matching tests exits 8 ("Zero tests ran"); read each project's summary line. Integration tests need Docker running (Testcontainers). Show failures, not whole logs.
5. Fix failures. If the code had to differ from the plan, update the plan's code or prose in the same commit.
6. Stage the commit's files by name (never `git add -A`) and commit with the entry's subject and the attribution trailer the session gives.
7. Tick its box in "Progress", include that change in the commit, and go to the next.

Before the last commit, run the full unit suite (`dotnet test --filter-trait "Category=Unit"`) and the integration suite (`dotnet test --filter-trait "Category=Integration"`).

### Do not

- Do not spawn subagents. Agents drafted this plan; the implementing session does every commit itself.
- Do not add an endpoint, Contracts type, Refit method or page that exposes an SSN, its ciphertext or its hash, or says whether one is on file. The "on file" read is deferred to #298.
- Do not store the legacy passphrase as a LINQPad `Util` password or change `data-migration/v1.5.0- Bowler Contact Port.linq`; the port is the backfill job.
- Do not add `BowlerSsn` or its owned type to `AuditingConfiguration.AppDbContextAuditedTypes`.
- Do not pass an exception object, `exception.Message`, an SSN, a ciphertext or a hash to a logger, an alert, a job argument, a cache or an exception message. Log the legacy id and `exception.GetType().Name` only (the self-check's made-up value is the one exception).
- Do not add `SsnFormat` checks beyond nine ASCII digits (ITINs begin with 9).
- Do not require two-factor sign-in for triggering jobs in this ticket.
- Do not use real SSNs anywhere, even locally. Fake SSNs begin with 9.
- Do not touch the Software (nebamgmt-v3); it needs no change.

### Before specific commits

- **Commit 7 (table):** run `dotnet ef migrations add AddBowlerSsns` as the Database layer gives it (from `src/Neba.Api`, with a dummy `ConnectionStrings__bowlneba`). The global tool is 11.x and the packages 10.x: stop and report on any version warning. Compare with the expected Up and Down; reorder columns by hand only (`.claude/skills/add-ef-migration`). Take the owned type's name for the audit snapshot from the Verify diff.
- **Commit 8:** read each handler's constructor before writing its SQL-capture test; the list of handlers is not verified as complete. Grep `Set<Bowler>()` for any path missed.
- **Commit 10 or 11:** (done in commit 10: nothing in `src` or `.github` sets it. `AppDbContextFixture` does, so a leak test on a duplicate hash must build its own context without it.) Grep `src` and the AppHost for `Include Error Detail`. Production must not set it: with it on, a unique-hash error would put the hash into an exception that `DiscordJobFailureFilter` posts.
- **Commit 13:** run the whole `Legacy` component afterwards (`--filter-trait "Component=Legacy"`); several existing strict-mock helpers change.

### After the last commit (tell the user; these are theirs to do)

- **Record the merge requirement on #131:** merge must delete the retired bowler's `bowler_ssns` row. This is a comment on a public GitHub issue: draft it and ask before posting.
- **Deploy order:**
  1. Deploy to staging and trigger `encryption-self-check` from `/background-jobs`; it must pass for both keys.
  2. Deploy to production and trigger `encryption-self-check` again.
  3. Trigger `legacy-ssn-backfill-dry-run`. It proves the passphrase and that the `Legacy:ConnectionString` login can read `dbo.Bowlers.SSN`. Expect about 402 read and no `Undecryptable` rows. Every row `Undecryptable` means a wrong passphrase.
  4. Fix what the dry run reports in the Software (by legacy id), or accept it.
  5. Trigger `legacy-ssn-backfill`. Rerunning it is safe.
- Check whether a signed-in Webmaster sees the dashboard as writable without signing out and back in (claims refresh).
- Check whether `microsoft.keyvault/vaults` is in `.github/scripts/whatif-guard.sh` (`docs/plans/encryption.md`, "After the first production deploy"). If not, it is its own ticket.

### Commit to section map

Sections are named by layer and heading: "DB" = "Database layer", "API" = "API layer", "Tests" = "Tests and factories". Most files have their own `#####` heading.

| Commit | Sections |
| --- | --- |
| 1 | None (the plan file itself) |
| 2 | API → "Dashboard and permission" (`Permission.cs`, `SecurityRoleSeeder.cs`, `HangfireDashboardAuthorizationFilter.cs`, `BackgroundJobConfiguration.cs`); Tests → "1. Permission, dashboard read-only, trigger actor filter" (all but `DashboardTriggerActorFilterTests`), "Edits to existing tests that break" (`SecurityRoleSeederTests`), "E2E mock" |
| 3 | API → `DashboardTriggerActorFilter.cs` and its registration in `BackgroundJobConfiguration.cs`; Tests → `DashboardTriggerActorFilterTests.cs`, and the filter and `TriggeredBy` parts of `HangfireDashboardTriggerTests.cs` |
| 4 | API → "Encryption self-check"; `InfrastructureConfiguration.cs` (the self-check call only); Tests → `TestBowlerPii.cs`, `CountingKeyWrapper.cs`, "9. Encryption self-check" |
| 5 | DB → "3. `EncryptedValueConfiguration.cs`", "Updated `EncryptedValueConfigurationTests`" |
| 6 | API → `SsnFormat.cs`; Tests → `SsnFormatTests.cs` |
| 7 | API → `BowlerSsn.cs`; DB → sections 1, 2, 4, 5, 6, `BowlerSsnConfigurationTests.cs`, `BowlerSsnPersistenceTests.cs`, "8. Snapshot lines expected"; Tests → `BowlerSsnFactory.cs`, `BowlerSsnTests.cs` |
| 8 | Tests → `SsnExposureTests.cs`, `BowlerSsnQueryIsolationTests.cs`, `SensitiveDataLoggingTests.cs`, "Edits to existing tests that break" (`HashExposureTests` → `SsnExposureTests`) |
| 9 | API → "Auditing"; Tests → `RecordingBowlerSsnAuditLog.cs`, `BowlerSsnAuditLogTests.cs` |
| 10 | API → "Store" (`BowlerSsnMatch.cs`, `BowlerSsnStore.cs`, `ApplicationConfiguration.cs`); Tests → `BowlerSsnStoreTests.cs`, `BowlerSsnAccessTests.cs` |
| 11 | API → `LegacyBowlerSsnRow.cs`, `LegacyBowlerSsnImport.cs`, `LegacyBowlerSsnAlerts.cs`, `LegacyConfiguration.cs` (import registration only); Tests → `LegacySsnSamples.cs`, `LegacyBowlerSsnRowFactory.cs`, `SsnLeakAssertions.cs`, "5. Import and alerts" |
| 12 | API → `BowlerSsnSync.cs`; Tests → `LegacySoftwareBowlersTable.cs`, `BowlerSsnSyncJobTests.cs` |
| 13 | API → `NewBowler.cs`, `UpdateBowler.cs`, `BowlerMembershipSyncJob.cs`, `BowlerMembershipWeeklySyncJob.cs`; Tests → `LegacyJobClientMocks.cs`, "6. Per-bowler SSN job and queueing it" (all but `BowlerSsnSyncJobTests`), "Edits to existing tests that break" (the `CreateJob` helpers) |
| 14 | API → `BowlerSsnWeeklySyncJob.cs`, `WeeklyLegacySync.cs`; Tests → "7. Weekly SSN job" |
| 15 | API → `BowlerSsnBackfillJob.cs`, `LegacyConfiguration.cs` (`UseLegacySsnBackfillJobs`), `InfrastructureConfiguration.cs` (that call); Tests → "8. Backfill job and registration" |
| 16 | Tests → `SsnSecretAccessTests.cs`, `SsnJobArgumentTests.cs` |
| 17 | Phase 1 → "Docs" (policies, help, ubiquitous language) |
| 18 | Phase 1 → "Docs" (`docs/plans/encryption.md`); decisions marked *supersedes* |

### Mockups

None: there is no UI.

### Progress

- [x] 1. Add the SSN storage and import plan
- [x] 2. Require a permission to trigger background jobs
- [x] 3. Record who triggers a job from the dashboard
- [x] 4. Add an encryption self-check job
- [x] 5. Drop the filter from the unique hash index
- [x] 6. Add the SSN format rule
- [x] 7. Add the bowler SSN table
- [x] 8. Guard SSN exposure in contracts and bowler queries
- [x] 9. Add the SSN write audit event
- [x] 10. Add the bowler SSN store
- [x] 11. Import SSNs from the Software
- [x] 12. Add the per-bowler SSN sync job
- [x] 13. Queue the SSN job after Software bowler syncs
- [x] 14. Add SSNs to the weekly legacy sync
- [x] 15. Add the SSN backfill job
- [x] 16. Guard who may handle SSN secrets and job arguments
- [x] 17. Document the trigger permission and bowler SSNs
- [x] 18. Revise the encryption plan for iteration 2

## Decisions locked in during scoping

Settled 2026-12-05 with the product owner. Sources: issue #296 (body, tech lead notes, security review), ADR-0011, `docs/plans/encryption.md`.

### What already exists (Iteration 1, merged)

- `piivault`, referenced by `api` only, holds the RSA wrapping key `bowlerpii-key` (wrap and unwrap only, never exportable), the HMAC hash key `Encryption--Keys--BowlerPii--HashKey` and the legacy passphrase `Legacy--SsnPassphrase`.
- `src/Neba.Api/Encryption/`: `IEncryptor<BowlerPii>`, `IHasher<BowlerPii>`, `Encrypted<TKey>`, `Hashed<TKey>`, `EncryptedValue<TKey>` and the `HasEncryptedValue(...)` / `HasUniqueHash()` mapping helpers.
- `src/Neba.Api/Legacy/LegacyDecryptor.cs` reads the Software's SSN format with `LegacySettings.SsnPassphrase`.
- `tests/Neba.Api.Tests/Architecture/HashExposureTests.cs` fails if an SSN hash reaches Contracts or an endpoint response.
- The Software stores SSNs in `dbo.Bowlers.SSN` (`nvarchar(max)`, nullable). On 2026-11-27 there were 402, all 64 characters, all unique.
- `/legacy/bowlers/new` and `/legacy/bowlers/update` receive only a bowler ID and read the row back from the Software database with `LegacyBowlerRow.SelectColumns`. **The Software needs no change** for this ticket.

### Critical feature: NFR targets

1. **Performance.** About 402 SSNs once, then a few a week. No endpoint, and SSN data is never cached. Import compares by **hash**, so it never decrypts and makes no unwrap calls; it wraps (one Key Vault call) only when the SSN is new or changed, so a rerun of the backfill makes about zero vault calls. Saves go in chunks of 50, like `BowlerWeeklySyncJob`.
2. **Concurrency.** Every import path reads the same Software row, so last write wins and no concurrency token is needed. The primary key on `bowler_id` and the unique index on the hash keep the data correct. An insert race fails on the key, and the Hangfire retry finds the row and compares. A duplicate hash on another bowler is reported, never thrown.
3. **Security.**
   - Ciphertext and hash are `[PrivateData]`. `BowlerSsn` is never opted in to change auditing; each write records its own audit event (who, when, which bowler) with no value.
   - Logs, alerts and exceptions carry the bowler ID and exception type only, never the message of an exception thrown around decryption. Job arguments carry IDs and flags only.
   - Plaintext lives only inside one method call: never stored, never passed to a job, cache, event, exception or log.
   - Architecture tests: only `BowlerSsnStore` touches the `BowlerSsn` set; only named classes take `IEncryptor<BowlerPii>`, `IHasher<BowlerPii>` or `LegacyDecryptor`; no SSN, ciphertext or hash in Contracts or an endpoint response. A SQL-capture test fails if an existing bowler query names the SSN table.
   - Sensitive EF logging stays off outside DEBUG. Tests use fake SSNs that begin with 9.
4. **Availability.** The bowler always saves first. The SSN step is its own Hangfire job, queued after the bowler saves, so a Key Vault or Software outage retries without touching the bowler, and the weekly sync catches anything missed. A bad or duplicate value goes to the manual-intervention alert (`IManualInterventionNotifier`) by bowler ID.
5. **Retention.** The SSN row goes with its bowler (cascading foreign key). Merge (#131, not built) must delete the retired bowler's row: **record this as a requirement on #131**. The retention period is decided before the first deletion, not before this ships (issue #296).

### Design decisions

- **Separate table, no navigation** (issue #296 tech lead notes). `BowlerSsn` in `bowler_ssns`, keyed by `BowlerId`, holding `EncryptedValue<BowlerPii>`. No navigation from `Bowler`, so loading it is a deliberate act. All reads and writes go through one class, `BowlerSsnStore`. *Supersedes* `docs/plans/encryption.md` Iteration 2's `ssn_encrypted` and `ssn_hash` columns on `bowlers`; this plan's last commit revises that section.
- **The one-time port is a Hangfire backfill job inside `api`** (2026-12-05). *Supersedes* the request to extend `data-migration/v1.5.0- Bowler Contact Port.linq` or write a new LINQPad script. Reasons: the production `bowlerpii-key` cannot be exported (it only wraps and unwraps inside Key Vault); hashing needs the HMAC key, a `piivault` secret that only `api` can read; neither the product owner nor the deploy principal holds a role on `piivault`; and a script would put all ~402 plaintext SSNs and the hash key on a laptop. Inside `api` the legacy connection, the passphrase and the vault access already exist, and nothing leaves Azure. The `.linq` file is not changed, and the legacy passphrase is **not** stored as a LINQPad `Util` password.
- **Staff start the backfill from the Hangfire dashboard** (2026-12-05). It is a recurring job that never fires on its own (`Cron.Never()`); a user opens `/background-jobs` and clicks Trigger now. It is safe to repeat and reports by bowler ID.
- **Prove the keys before the first write** (2026-12-05): an encryption self-check job (also `Cron.Never()` on the dashboard) round-trips a made-up value through each key, and works in staging, which has no real Software database. The backfill takes a dry-run flag that reads, decrypts, checks and reports in production without writing. *Supersedes* the health check proposed in `docs/plans/encryption.md` ("From the iteration 1 review"), which would add a steady stream of unwraps and make the unwrap-count alert noisier.
- **"On file" read is deferred** (2026-12-05). Issue #296 says staff see only whether an SSN is on file; the existence query and its endpoint come with the first page that shows it (#298 or the tax screens). This ticket adds no endpoint.
- **New permission `BackgroundJobs.TriggerJobs`** ("Trigger Background Jobs") (2026-12-05), granted to Admin (through `Permissions.List`) and Webmaster (explicit entry in `SecurityRoleSeeder`). The dashboard is read-only (`IsReadOnlyFunc`) for a user without it; opening the dashboard still needs `BackgroundJobs.ViewDashboard`. Today the dashboard lets every viewer trigger and delete jobs; after this change only holders of the new permission can. `ViewBackgroundJobsDashboard`'s summary changes from "view and manage" to "view".
- **Compare by hash, write only on change** (issue #296). Decrypt the Software value with `LegacyDecryptor`, drop dashes and spaces, check exactly nine digits, hash, and write only when the stored hash differs. Import never decrypts a stored value. This answers `docs/plans/encryption.md`'s open question about rewriting on every weekly run: no, only when the hash differs.
- **Blank never removes** (issue #296). A blank Software SSN leaves the website's row alone.
- **The SSN saves apart from the bowler** (issue #296), so a duplicate never rolls back the bowler.
- **#298's identity skip is deferred.** Issue #296 says to skip the SSN once a bowler's identity belongs to the website (#298). #298 is not built, so nothing is skipped yet; #298 adds the check.

### Decided while drafting Phase 1 (2026-12-05)

- **Audit actor for dashboard triggers.** A global Hangfire client filter (`DashboardTriggerActorFilter`) stamps the signed-in user's id as a `TriggeredBy` job parameter when a job is created during an authenticated `/background-jobs` request. The same filter, as an `IServerFilter`, makes that user the audit actor while the job runs, so the backfill's records (and Hangfire's own job audit event) name the person who started the run. Every other dashboard trigger gets this too. The backfill falls back to the actor `ssn-backfill` when no user is known.
- **The membership sync jobs queue the SSN job** after each bowler they create (`BowlerMembershipSyncJob`, `BowlerMembershipWeeklySyncJob`). Without it, a bowler created there whose Software row is outside the weekly window gets no SSN until the backfill runs again.
- **Manager and Tournament Director get `BackgroundJobs.ViewDashboard`** (read-only, since they do not get `BackgroundJobs.TriggerJobs`). Checked while planning: every job's arguments are IDs (for example `SendPasswordResetEmailJob` takes a user id), and both roles already hold `Bowlers.ViewAddresses`, so a read-only dashboard shows them nothing new of note. Both roles already reach the Management Portal through other modules; System tools now shows them the dashboard link.
- **No two-factor requirement for triggering** in this ticket. `BackgroundJobs.TriggerJobs` alone makes the dashboard writable. Revisit when staff must use two-factor sign-in.
- **Bad-value legacy samples come from a test-only legacy encryptor** with the fake passphrase. `LegacyDecryptorTests` already proves the decryptor against samples the old code made.

### Defaults taken (the product owner can correct these)

- A deceased bowler's SSN is kept: a 1099 may still be due for the year of death. The deceased mark does not clear it.
- "Valid" means exactly nine ASCII digits after dashes and spaces are dropped, as issue #296 says. No check of area or group numbers: ITINs begin with 9 and are valid for a 1099, and TIN matching (#298) catches the rest.
- The two backfill recurring entries (`legacy-ssn-backfill-dry-run`, `legacy-ssn-backfill`) live in `Legacy/` and go with it at Software sunset; that deletion then needs a `RemoveRecurring` call (see CLAUDE.md, Hangfire PostgreSql). The self-check job lives in `Encryption/` and stays: it checks `AuthenticatorSecrets` too and helps with key rotation.
- `BowlerSsn` gets `{ get; private set; }` on `Ssn` and an `internal void Replace(...)`, so a changed SSN is one tracked UPDATE. A get-only property could only change through delete and insert.
- Both SSN columns are NOT NULL, since a row exists only when an SSN is on file. This meets the iteration 1 review's both-or-neither check. A check constraint `ck_bowler_ssns_ssn_present` (`ssn_encrypted <> '' AND char_length(ssn_hash) = 44`) stops an empty or cut-short value; Base64 of HMAC-SHA256 is always 44 characters.
- `HasUniqueHash()` drops its `IS NOT NULL` filter and becomes `.IsUnique().AreNullsDistinct()`, the pattern `BowlerConfiguration` uses for `LegacyId`. PostgreSQL already treats NULLs as distinct, so the filter never mattered for correctness, and a plain unique index can serve an `ON CONFLICT` later. This settles the review's "quote the column in the filter" item: there is no filter left. No migration uses the helper yet.
- No `DbSet<BowlerSsn>` property on `AppDbContext`; the store uses `Set<BowlerSsn>()`, so the access test can allow only the store, the entity and its configuration.
- The Software's SSN is read by its own row type, `LegacyBowlerSsnRow`, and three SSN queries. It is **not** added to `LegacyBowlerRow`, so the many bowler paths and their tests never carry ciphertext. *Supersedes* `docs/plans/encryption.md` Iteration 2's "Add SSN to `LegacyBowlerRow`".
- "Undecryptable" and "not nine digits" are separate problem reasons, so a wrong passphrase (every row undecryptable) stands out in the dry run.
- Duplicates within one batch: if one of the bowlers already holds the hash, that bowler keeps it and the others are reported. If none holds it, none is stored and all are reported, so the result never depends on row order.
- A save that loses a race (primary key or hash index) throws, and the Hangfire retry re-reads, compares and reports. No row-by-row fallback: the lookup before the save catches the duplicates that matter, and a rerun of the backfill makes about zero vault calls.
- The update job queues the SSN job on every path where the website has the bowler, **including unchanged**: an SSN-only edit in the Software changes no field the bowler sync compares. The new-bowler job also queues it on the "already synced" path, which covers a crash between the save and the queue call.
- The weekly SSN step runs 30 minutes after the weekly sync starts, after the bowler step (at once) and the membership step (15 minutes), which both create bowlers.
- The SSN write audit event goes to the default audit table (`EFAuditEvents`), with event type `Pii:BowlerSsnWritten`. Move it if the retention decision needs a separate table.

### Not verified while planning

- That the login in `Legacy:ConnectionString` can read `dbo.Bowlers.SSN`. Check before deploy with the dry run.
- That a signed-in Webmaster's claims refresh to include `BackgroundJobs.TriggerJobs` without signing out and in.

## Phase 1: API

Code draft. No endpoint and no Contracts or Refit change: the feature is a table, a store, import jobs, a permission and tests. Three layers follow: **Database layer**, **API layer** and **Tests and factories**. Where a test once assumed a production signature, it was aligned with the API layer, which is authoritative for production signatures. For an edit to an existing file, each item gives the exact old and new snippet; a new file is given whole.

### Changes the code forced on the functional plan

These are already reflected in the code below.

1. **`DashboardTriggerActorFilter` is also an `IServerFilter`.** It sets `AmbientActorContext` in `OnPerforming` from `TriggeredBy`, as `CorrelationIdJobFilter` does with its parameter. The backfill and self-check do not read the parameter themselves, and Hangfire's own job audit event also gets the person. The backfill falls back to `ssn-backfill` when no user is known; the self-check needs no actor code.
2. **The in-batch duplicate rule covers the whole import call, not one 50-row chunk.** All rows are hashed first, keeping only hashes; writes are still chunked by 50. Otherwise a duplicate split across two chunks would let the earlier chunk win, which breaks "never depends on row order".
3. **A row with no website bowler is never decrypted.** That check runs first, so an undecryptable value on such a row reports only `NoWebsiteBowler`.
4. **The holder's legacy id is `int?`** in `LegacyBowlerSsnDuplicate` and in `LogSsnDuplicate`, because the holder can be a website-only bowler with no `LegacyId`.
5. **`BowlerSsnStore` refuses to save when anything other than SSN entries is pending** (it throws `InvalidOperationException`). This enforces "never share a SaveChanges with bowler changes". It also rejects duplicate bowler ids in one upsert.
6. **New constant `BackgroundJobsConfiguration.DashboardPath`.** The dashboard mapping and the filter both use it.
7. **`IAuditScopeFactory` is registered with `TryAddSingleton<IAuditScopeFactory, AuditScopeFactory>`.** Tests can replace it.
8. **The weekly membership job queues the SSN job only for a bowler whose row reports `created = true`.** In one case a bowler is created and saved but its row reports `false`: the bowler is created in the chunk, then its row fails on an unmapped membership type. That bowler gets its SSN from the weekly SSN step or the next backfill.
9. **`EncryptionSelfCheckJob` and `BowlerSsnBackfillJob` hold their recurring ids as constants, not properties**, so `SsnJobArgumentTests` is unaffected.
10. **Two database test classes, not one** (`BowlerSsnConfigurationTests`, unit, model; `BowlerSsnPersistenceTests`, integration). A class carries one trait; this matches `BowlerConfigurationTests` / `BowlerContactPersistenceTests`.
11. **`EncryptedValueConfiguration.HashLength` becomes `internal`** so the check constraint reuses the 44.
12. **The check-constraint test catches a raw `PostgresException`.** EntityFramework.Exceptions 10.0.2 has no exception type for check constraints.
13. **`IBackgroundJobClient jobs` is the third constructor parameter** of `NewBowlerSyncJob`, `UpdateBowlerSyncJob`, `BowlerMembershipSyncJob` and `BowlerMembershipWeeklySyncJob`, after `legacyConnection`, as in `CompleteTournamentSyncJob`.
14. **`DashboardTriggerActorFilter` checks `PathBase` plus `Path`.** The dashboard is a mapped branch, so inside it `Request.Path` is `/recurring/trigger` and `/background-jobs` sits in `PathBase`. Checking `Path` alone would never stamp a user.
15. **Import results:** `LegacyBowlerSsnProblem` is an enum, and `LegacyBowlerSsnImportResult` carries `Problems` (reason → legacy ids) and `Duplicates` (`LegacyBowlerSsnDuplicate(LegacyBowlerId, HolderLegacyBowlerId)`). `LegacyBowlerSsnAlerts.Create(result)` reads `result.DryRun`.
16. **Known limit:** two bowlers who swap SSNs in one run are both reported as duplicates and neither changes; staff fix it by hand. Pinned as known behavior.

### Database layer

#### 1. `src/Neba.Api/Database/Configurations/BowlerSsnConfiguration.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Database.Configurations;

/// <summary>
/// One row per bowler with an SSN on file. No navigation from <see cref="Bowler"/>, so loading it is a deliberate act.
/// </summary>
internal sealed class BowlerSsnConfiguration
    : IEntityTypeConfiguration<BowlerSsn>
{
    public void Configure(EntityTypeBuilder<BowlerSsn> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Both columns are NOT NULL; this also stops an empty or cut-short value.
        builder.ToTable("bowler_ssns", AppDbContext.DefaultSchema, table =>
            table.HasCheckConstraint(
                "ck_bowler_ssns_ssn_present",
                $"ssn_encrypted <> '' AND char_length(ssn_hash) = {EncryptedValueConfiguration.HashLength}"));

        // Keyed by the bowler, with no shadow id (as BowlerSeasonStatsConfiguration).
        builder.HasKey(bowlerSsn => bowlerSsn.BowlerId);

        builder.Property(bowlerSsn => bowlerSsn.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName);

        // No navigation at either end, so no bowler query can join this table by accident.
        // The row goes with its bowler.
        builder.HasOne<Bowler>()
            .WithOne()
            .HasForeignKey<BowlerSsn>(bowlerSsn => bowlerSsn.BowlerId)
            .HasPrincipalKey<Bowler>(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasEncryptedValue(bowlerSsn => bowlerSsn.Ssn, "ssn")
            .HasUniqueHash();

        // A row exists only when an SSN is on file. Without this, EF maps an owned type that shares
        // the table to nullable columns.
        builder.Navigation(bowlerSsn => bowlerSsn.Ssn)
            .IsRequired();

    }
}
```

The hidden key name `BowlerSsnBowlerId` follows the snapshot's pattern: the owned `Name` gets `Bowlerdb_id` (`AppDbContextModelSnapshot.cs` line 2383).

#### 2. `AppDbContext.OnModelCreating`

Old (lines 86-87):

```csharp
        modelBuilder.ApplyConfiguration(new BowlerConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerMembershipConfiguration());
```

New:

```csharp
        modelBuilder.ApplyConfiguration(new BowlerConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerSsnConfiguration());
        modelBuilder.ApplyConfiguration(new BowlerMembershipConfiguration());
```

No new `using` is needed (`Neba.Api.Database.Configurations` is already imported), and there is no `DbSet`.

#### 3. `EncryptedValueConfiguration.cs`

Old:

```csharp
    // Base64 of an HMAC-SHA256.
    private const int HashLength = 44;
```

New:

```csharp
    // Base64 of an HMAC-SHA256. Internal so a table's check constraint can use it.
    internal const int HashLength = 44;
```

Old:

```csharp
        /// <summary>
        /// Adds a unique index on the hash, over rows that have one.
        /// </summary>
        public OwnedNavigationBuilder<TOwner, EncryptedValue<TKey>> HasUniqueHash()
        {
            var column = builder.Property(v => v.Hash).Metadata.GetColumnName();

            builder.HasIndex(v => v.Hash)
                .IsUnique()
                .HasFilter($"{column} IS NOT NULL");

            return builder;
        }
```

New:

```csharp
        /// <summary>
        /// Adds a unique index on the hash. NULLs stay distinct, so rows without a value never clash.
        /// </summary>
        public OwnedNavigationBuilder<TOwner, EncryptedValue<TKey>> HasUniqueHash()
        {
            builder.HasIndex(v => v.Hash)
                .IsUnique()
                .AreNullsDistinct();

            return builder;
        }
```

#### 4. Migration `AddBowlerSsns`

##### Command

I confirmed that existing migrations live in `src/Neba.Api/Database/Migrations/` (namespace `Neba.Api.Database.Migrations`) and security migrations in `Database/Migrations/Security/`.

```
cd /Users/kippermand/Projects/bowlneba/neba-website/src/Neba.Api
ConnectionStrings__bowlneba="Host=localhost;Database=design-time;Username=unused" \
  dotnet ef migrations add AddBowlerSsns --context AppDbContext --output-dir Database/Migrations
```

The global tool is 11.0.0 and the packages are 10.0.x. Stop on any version warning.

##### Expected Up and Down

This is modelled on `20261127234239_AddSeriesPayouts.cs` and the `NullsDistinct` annotation in `App_Init`.

```csharp
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bowler_ssns",
                schema: "app",
                columns: table => new
                {
                    bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                    ssn_encrypted = table.Column<string>(type: "text", nullable: false),
                    ssn_hash = table.Column<string>(type: "character varying(44)", maxLength: 44, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bowler_ssns", x => x.bowler_id);
                    table.CheckConstraint("ck_bowler_ssns_ssn_present", "ssn_encrypted <> '' AND char_length(ssn_hash) = 44");
                    table.ForeignKey(
                        name: "fk_bowler_ssns_bowlers_bowler_id",
                        column: x => x.bowler_id,
                        principalSchema: "app",
                        principalTable: "bowlers",
                        principalColumn: "domain_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_bowler_ssns_ssn_hash",
                schema: "app",
                table: "bowler_ssns",
                column: "ssn_hash",
                unique: true)
                .Annotation("Npgsql:NullsDistinct", true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bowler_ssns",
                schema: "app");
        }
```

What to check in the generated file:
- **Column order:** if EF lists `ssn_hash` before `ssn_encrypted`, reorder the columns to key, ciphertext, hash, and touch nothing else.
- **No extra `ix_bowler_ssns_bowler_id`:** the foreign key column is the primary key, so EF should not add one.
- **Owned-type foreign key in the Designer only:** a `fk_bowler_ssns_bowler_ssns_bowler_id` may appear in the Designer and snapshot, like `fk_bowlers_bowlers_id`. It must not appear in `Up`.
- **Existing rows:** none, since this is a new empty table. It cannot ship through `hotfix.yml`.

#### 5. Comment beside `AuditingConfiguration.AppDbContextAuditedTypes`

Add this after the existing comment block, just above the field:

```csharp
    // Not listed, on purpose: BowlerSsn and its owned EncryptedValue<BowlerPii>. A change row would hold the
    // ciphertext and hash. BowlerSsnStore records its own event (Pii:BowlerSsnWritten) with no value instead.
    // AuditClassificationInventoryTests shows both as "not audited"; adding either here is a security change.
```

#### 6. `tests/Neba.TestFactory/Infrastructure/SqlCaptureInterceptor.cs`

```csharp
using System.Collections.Concurrent;
using System.Data.Common;

using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Neba.TestFactory.Infrastructure;

// Records the text of every command a context sends. Attach only to the context under test:
// fixture.CreateDbContext(capture). Reads command text only, never parameter values.
public sealed class SqlCaptureInterceptor : DbCommandInterceptor
{
    private readonly ConcurrentQueue<string> _commands = new();

    public IReadOnlyList<string> Commands => [.. _commands];

    public bool AnyCommandNames(string text)
        => _commands.Any(command => command.Contains(text, StringComparison.OrdinalIgnoreCase));

    public void Clear() => _commands.Clear();

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Record(command);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        Record(command);
        return base.ScalarExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Record(command);
        return base.NonQueryExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void Record(DbCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _commands.Enqueue(command.CommandText);
    }
}
```

`AppDbContextFixture.CreateDbContext(params IReadOnlyList<IInterceptor>)` is `internal`, and `Neba.TestFactory` grants `InternalsVisibleTo` to `Neba.Api.Tests`, so the tests can call it.

#### 7. Tests

##### `tests/Neba.Api.Tests/Database/Configurations/BowlerSsnConfigurationTests.cs` (unit, model)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Database.Configurations;

[UnitTest]
[Component("Bowlers")]
public sealed class BowlerSsnConfigurationTests
{
    private static readonly StoreObjectIdentifier Table = StoreObjectIdentifier.Table("bowler_ssns", AppDbContext.DefaultSchema);

    private readonly IEntityType _ssnType;
    private readonly IEntityType _valueType;

    public BowlerSsnConfigurationTests()
    {
        // The connection is never opened; only the model is read. Npgsql and snake case, so names match the database.
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=unused")
            .UseSnakeCaseNamingConvention()
            .Options);

        // The design-time model: check constraints and index annotations are not in the read-optimized one.
        var model = context.GetService<IDesignTimeModel>().Model;

        _ssnType = model.FindEntityType(typeof(BowlerSsn))!;
        _valueType = _ssnType.FindNavigation(nameof(BowlerSsn.Ssn))!.TargetEntityType;
    }

    [Fact(DisplayName = "BowlerSsn should map to bowler_ssns in the app schema")]
    public void Configure_ShouldMapToBowlerSsnsTable()
    {
        // Arrange

        // Act
        var table = _ssnType.GetTableName();

        // Assert
        table.ShouldBe("bowler_ssns");
        _ssnType.GetSchema().ShouldBe(AppDbContext.DefaultSchema);
    }

    [Fact(DisplayName = "The primary key should be BowlerId alone, with no shadow id")]
    public void Configure_ShouldKeyOnBowlerId()
    {
        // Arrange

        // Act
        var key = _ssnType.FindPrimaryKey()!;

        // Assert
        key.Properties.ShouldHaveSingleItem().Name.ShouldBe(nameof(BowlerSsn.BowlerId));
        key.GetName().ShouldBe("pk_bowler_ssns");
        _ssnType.FindProperty(ShadowIdConfiguration.DefaultPropertyName).ShouldBeNull();
    }

    [Fact(DisplayName = "bowler_id should be character(26), not nullable and never generated")]
    public void Configure_ShouldConfigureBowlerIdColumn()
    {
        // Arrange

        // Act
        var property = _ssnType.FindProperty(nameof(BowlerSsn.BowlerId))!;

        // Assert
        property.GetColumnName(Table).ShouldBe(BowlerConfiguration.ForeignKeyName);
        property.GetMaxLength().ShouldBe(26);
        property.IsFixedLength().ShouldBe(true);
        property.IsNullable.ShouldBeFalse();
        property.ValueGenerated.ShouldBe(ValueGenerated.Never);
    }

    [Fact(DisplayName = "The bowler foreign key should target Bowler.Id, cascade, and have no navigation at either end")]
    public void Configure_ShouldConfigureBowlerForeignKey()
    {
        // Arrange

        // Act
        var foreignKey = _ssnType.GetForeignKeys().ShouldHaveSingleItem();

        // Assert
        foreignKey.PrincipalEntityType.ClrType.ShouldBe(typeof(Bowler));
        foreignKey.PrincipalKey.Properties.ShouldHaveSingleItem().Name.ShouldBe(nameof(Bowler.Id));
        foreignKey.Properties.ShouldHaveSingleItem().Name.ShouldBe(nameof(BowlerSsn.BowlerId));
        foreignKey.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
        foreignKey.IsUnique.ShouldBeTrue();
        foreignKey.DependentToPrincipal.ShouldBeNull();
        foreignKey.PrincipalToDependent.ShouldBeNull();
        foreignKey.GetConstraintName().ShouldBe("fk_bowler_ssns_bowlers_bowler_id");
    }

    [Fact(DisplayName = "The SSN should be required, with NOT NULL ssn_encrypted text and ssn_hash of 44 characters")]
    public void Configure_ShouldMapRequiredSsnColumns()
    {
        // Arrange
        var value = _valueType.FindProperty("Value")!;
        var hash = _valueType.FindProperty("Hash")!;

        // Act
        var ownership = _valueType.FindOwnership()!;

        // Assert
        ownership.IsRequiredDependent.ShouldBeTrue();
        value.GetColumnName(Table).ShouldBe("ssn_encrypted");
        value.GetColumnType().ShouldBe("text");
        value.IsColumnNullable(Table).ShouldBeFalse();
        hash.GetColumnName(Table).ShouldBe("ssn_hash");
        hash.GetMaxLength().ShouldBe(EncryptedValueConfiguration.HashLength);
        hash.IsColumnNullable(Table).ShouldBeFalse();
    }

    [Fact(DisplayName = "The owned SSN's key should share bowler_id as character(26)")]
    public void Configure_ShouldShareBowlerIdColumnWithOwnedKey()
    {
        // Arrange

        // Act
        var ownedKey = _valueType.FindPrimaryKey()!.Properties.ShouldHaveSingleItem();

        // Assert
        ownedKey.GetColumnName(Table).ShouldBe(BowlerConfiguration.ForeignKeyName);
        ownedKey.GetColumnType(Table).ShouldBe("character(26)");
    }

    [Fact(DisplayName = "ssn_hash should have a unique index with no filter and nulls distinct")]
    public void Configure_ShouldIndexHashUniquely()
    {
        // Arrange

        // Act
        var index = _valueType.GetIndexes().ShouldHaveSingleItem();

        // Assert
        index.IsUnique.ShouldBeTrue();
        index.Properties.ShouldHaveSingleItem().Name.ShouldBe("Hash");
        index.GetFilter().ShouldBeNull();
        index.FindAnnotation("Npgsql:NullsDistinct")!.Value.ShouldBe(true);
        index.GetDatabaseName().ShouldBe("ix_bowler_ssns_ssn_hash");
    }

    [Fact(DisplayName = "ck_bowler_ssns_ssn_present should require ciphertext and a 44-character hash")]
    public void Configure_ShouldAddSsnPresentCheckConstraint()
    {
        // Arrange

        // Act
        var constraint = _ssnType.GetCheckConstraints().ShouldHaveSingleItem();

        // Assert
        constraint.Name.ShouldBe("ck_bowler_ssns_ssn_present");
        constraint.Sql.ShouldBe("ssn_encrypted <> '' AND char_length(ssn_hash) = 44");
    }
}
```

##### `tests/Neba.Api.Tests/Database/Configurations/BowlerSsnPersistenceTests.cs` (integration)

```csharp
using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class BowlerSsnPersistenceTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string OtherSsn = "900000002";

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private async Task<Bowler> SaveBowlerAsync(CancellationToken ct)
    {
        var bowler = BowlerFactory.Create();
        await using var context = fixture.CreateDbContext();
        context.Bowlers.Add(bowler);
        await context.SaveChangesAsync(ct);
        return bowler;
    }

    private async Task SaveAsync(BowlerSsn bowlerSsn, CancellationToken ct)
    {
        await using var context = fixture.CreateDbContext();
        context.Set<BowlerSsn>().Add(bowlerSsn);
        await context.SaveChangesAsync(ct);
    }

    private async Task<BowlerSsn?> ReloadAsync(BowlerId bowlerId, CancellationToken ct)
    {
        await using var context = fixture.CreateDbContext();
        return await context.Set<BowlerSsn>().AsNoTracking().SingleOrDefaultAsync(s => s.BowlerId == bowlerId, ct);
    }

    private async Task ReplaceAsync(BowlerId bowlerId, EncryptedValue<BowlerPii> value, SqlCaptureInterceptor capture, CancellationToken ct)
    {
        await using var context = fixture.CreateDbContext(capture);
        var tracked = await context.Set<BowlerSsn>().SingleAsync(s => s.BowlerId == bowlerId, ct);
        capture.Clear();
        tracked.Replace(value);
        await context.SaveChangesAsync(ct);
    }

    private async Task<int> ExecuteAsync(string sql, BowlerId bowlerId, CancellationToken ct, string? encrypted = null, string? hash = null)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(ct);
#pragma warning disable CA2100 // Every caller passes a constant from this file; values go in parameters
        await using var command = new NpgsqlCommand(sql, connection);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("id", bowlerId.Value.ToString());
        if (encrypted is not null)
        {
            command.Parameters.AddWithValue("encrypted", encrypted);
            command.Parameters.AddWithValue("hash", hash ?? string.Empty);
        }

        return await command.ExecuteNonQueryAsync(ct);
    }

    [Fact(DisplayName = "A saved SSN should read back with the same ciphertext and hash")]
    public async Task Save_ShouldRoundTripEncryptedValue()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        var bowlerSsn = BowlerSsnFactory.Create(bowlerId: bowler.Id);

        // Act
        await SaveAsync(bowlerSsn, ct);

        // Assert
        var loaded = await ReloadAsync(bowler.Id, ct);
        loaded.ShouldNotBeNull();
        loaded.Ssn.ShouldBe(bowlerSsn.Ssn);
        loaded.Ssn.ToEncrypted().ShouldBe(bowlerSsn.Ssn.ToEncrypted());
    }

    [Fact(DisplayName = "Replacing an SSN with a different hash should save as one UPDATE and read back the new value")]
    public async Task Replace_ShouldUpdateRow_WhenHashDiffers()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        var original = BowlerSsnFactory.Create(bowlerId: bowler.Id);
        await SaveAsync(original, ct);
        var replacement = BowlerSsnFactory.Create(bowlerId: bowler.Id, ssn: OtherSsn).Ssn;
        var capture = new SqlCaptureInterceptor();

        // Act
        await ReplaceAsync(bowler.Id, replacement, capture, ct);

        // Assert
        var loaded = await ReloadAsync(bowler.Id, ct);
        loaded.ShouldNotBeNull();
        loaded.Ssn.ShouldBe(replacement);
        loaded.Ssn.Hash.ShouldNotBe(original.Ssn.Hash);
        capture.AnyCommandNames("UPDATE").ShouldBeTrue();
        capture.AnyCommandNames("INSERT").ShouldBeFalse();
        capture.AnyCommandNames("DELETE").ShouldBeFalse();
    }

    [Fact(DisplayName = "Replacing an SSN with the same hash and new ciphertext should save without a unique violation")]
    public async Task Replace_ShouldUpdateCiphertext_WhenHashIsTheSame()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        var original = BowlerSsnFactory.Create(bowlerId: bowler.Id);
        await SaveAsync(original, ct);
        var replacement = new EncryptedValue<BowlerPii>(
            new Encrypted<BowlerPii>("re-encrypted-ciphertext"), new Hashed<BowlerPii>(original.Ssn.Hash));
        var capture = new SqlCaptureInterceptor();

        // Act
        await ReplaceAsync(bowler.Id, replacement, capture, ct);

        // Assert
        var loaded = await ReloadAsync(bowler.Id, ct);
        loaded.ShouldNotBeNull();
        loaded.Ssn.ToEncrypted().ShouldBe(new Encrypted<BowlerPii>("re-encrypted-ciphertext"));
        loaded.Ssn.Hash.ShouldBe(original.Ssn.Hash);
        capture.AnyCommandNames("INSERT").ShouldBeFalse();
        capture.AnyCommandNames("DELETE").ShouldBeFalse();
    }

    [Fact(DisplayName = "Deleting a bowler should delete its SSN row")]
    public async Task DeleteBowler_ShouldCascadeToSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        await SaveAsync(BowlerSsnFactory.Create(bowlerId: bowler.Id), ct);

        // Act
        var deleted = await ExecuteAsync("DELETE FROM app.bowlers WHERE domain_id = @id", bowler.Id, ct);

        // Assert
        deleted.ShouldBe(1);
        (await ReloadAsync(bowler.Id, ct)).ShouldBeNull();
    }

    [Fact(DisplayName = "Two bowlers should not share an SSN hash")]
    public async Task Save_ShouldThrow_WhenAnotherBowlerHoldsTheHash()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var holder = await SaveBowlerAsync(ct);
        var other = await SaveBowlerAsync(ct);
        await SaveAsync(BowlerSsnFactory.Create(bowlerId: holder.Id), ct);

        // Act
        var exception = await Should.ThrowAsync<UniqueConstraintException>(
            () => SaveAsync(BowlerSsnFactory.Create(bowlerId: other.Id), ct));

        // Assert
        exception.ConstraintName.ShouldBe("ix_bowler_ssns_ssn_hash");
    }

    [Fact(DisplayName = "A second insert for the same bowler should fail on the primary key")]
    public async Task Save_ShouldThrow_WhenTwoInsertsRaceForOneBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        first.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowlerId: bowler.Id));
        second.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowlerId: bowler.Id, ssn: OtherSsn));
        await first.SaveChangesAsync(ct);

        // Act
        var exception = await Should.ThrowAsync<UniqueConstraintException>(() => second.SaveChangesAsync(ct));

        // Assert
        // EntityFramework.Exceptions names only indexes, so a primary key's name comes from PostgreSQL's error.
        exception.InnerException.ShouldBeOfType<PostgresException>().ConstraintName.ShouldBe("pk_bowler_ssns");
    }

    [Theory(DisplayName = "An empty ciphertext or a hash that is not 44 characters should break ck_bowler_ssns_ssn_present")]
    [InlineData("", 44)]
    [InlineData("ciphertext", 43)]
    [InlineData("ciphertext", 0)]
    public async Task Insert_ShouldBreakCheckConstraint_WhenValueIsEmptyOrCutShort(string encrypted, int hashLength)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SaveBowlerAsync(ct);
        var hash = new string('A', hashLength);

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(
            "INSERT INTO app.bowler_ssns (bowler_id, ssn_encrypted, ssn_hash) VALUES (@id, @encrypted, @hash)",
            bowler.Id, ct, encrypted, hash));

        // Assert
        exception.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
        exception.ConstraintName.ShouldBe("ck_bowler_ssns_ssn_present");
    }

    [Fact(DisplayName = "An SSN for a bowler that does not exist should fail on the foreign key")]
    public async Task Save_ShouldThrow_WhenBowlerDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerSsn = BowlerSsnFactory.Create(bowlerId: BowlerId.New());

        // Act
        var exception = await Should.ThrowAsync<ReferenceConstraintException>(() => SaveAsync(bowlerSsn, ct));

        // Assert
        exception.ConstraintName.ShouldBe("fk_bowler_ssns_bowlers_bowler_id");
    }
}
```

Notes on the persistence tests:
- **`BowlerFactory.Create`** has the real signature `Create(BowlerId? id = null, Name? name = null, ...)`. With no arguments it gives a new ID and a bowler that can be saved.
- **`BowlerSsnFactory.Create(bowlerId:, ssn:)`** is defined under Tests and factories. The duplicate-hash test relies on the factory using the real `TestBowlerPii` hasher, so the same SSN gives the same 44-character hash.
- **Bowlers are saved through `context.Bowlers` and `ResetAsync()`.** Respawn covers the `app` and `staging` schemas apart from the migrations history table, so `bowler_ssns` is cleared too.
- **`BowlerSsnAccessTests` must scan `Neba.Api` only.** These tests call `Set<BowlerSsn>()` directly.

##### Updated `EncryptedValueConfigurationTests`

Comment, old:

```csharp
// No production entity has an encrypted value yet, so these tests map their own.
```

New:

```csharp
// These tests map their own entity so the helper is covered alone, including an optional value.
// BowlerSsnConfigurationTests and BowlerSsnPersistenceTests cover the production mapping.
```

DisplayName, old:

```csharp
    [Fact(DisplayName = "The name should prefix the encrypted and hash columns, with a unique filtered index")]
```

New:

```csharp
    [Fact(DisplayName = "The name should prefix the encrypted and hash columns, with a unique index whose nulls stay distinct")]
```

Assertion, old:

```csharp
        index.GetFilter().ShouldBe("ssn_hash IS NOT NULL");
```

New:

```csharp
        index.GetFilter().ShouldBeNull();
        index.FindAnnotation("Npgsql:NullsDistinct")!.Value.ShouldBe(true);
```

`HasUniqueHash_ShouldRejectADuplicateHash` ("many may have none") still holds unchanged, because NULLs stay distinct.

#### 8. Snapshot lines expected

`AuditClassificationInventoryTests.Inventory_ShouldMatchApprovedClassifications.verified.txt`:

```
  app | Neba.Api.Encryption.EncryptedValue<Neba.Api.Encryption.BowlerPii> | not audited,
  app | Neba.Api.Features.Bowlers.Domain.BowlerSsn | not audited,
```

- The first line sorts after the `Neba.Api.Database.Entities.*` lines.
- The second sorts after the last `...Bowlers.Domain.Bowler | xmin` line and before `...Bowlers.Domain.Name`.
- **The owned type's name is a guess.** Take the exact text from the Verify diff.

`BowlerForeignKeyInventoryTests.Model_ShouldListEveryBowlerForeignKey.verified.txt`:

```
  bowler_ssns.bowler_id (BowlerSsn),
```

It goes after `bowler_season_stats.bowler_id (BowlerSeasonStats),`. The test's comment asks that a new bowler foreign key reach the merge flow first; that is recorded on #131.

### API layer

Library members confirmed by reflection against the restored packages (Context7 was not available while planning):

- `IAuditScope` implements `IDisposable` and `IAsyncDisposable`.
- `IAuditScopeFactory.CreateAsync(AuditScopeOptions, CancellationToken)` returns `Task<IAuditScope>`.
- `AuditScopeFactory` has a parameterless constructor.
- `RecurringJobManagerExtensions.AddOrUpdate<T>(id, Expression, string cron)` exists and is not obsolete.
- `DisableConcurrentExecutionAttribute(int)` exists.
- `DashboardOptions.IsReadOnlyFunc` is a `Func<DashboardContext, bool>`.
- `PerformContext.GetJobParameter<T>(string, bool allowStale)` exists.
- `Cron.Never()` returns `"0 0 31 2 *"`.

#### Domain

##### src/Neba.Api/Features/Bowlers/Domain/BowlerSsn.cs (new)

```csharp
using Neba.Api.Encryption;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>
/// A bowler's SSN, encrypted with <see cref="BowlerPii"/>. Kept apart from <see cref="Bowler"/> with no navigation,
/// so loading it is a deliberate act. Read and written only through <c>BowlerSsnStore</c>.
/// </summary>
internal sealed class BowlerSsn
{
    // For EF Core.
    private BowlerSsn()
    {
    }

    private BowlerSsn(BowlerId bowlerId, EncryptedValue<BowlerPii> ssn)
    {
        BowlerId = bowlerId;
        Ssn = ssn;
    }

    public BowlerId BowlerId { get; }

    public EncryptedValue<BowlerPii> Ssn { get; private set; } = null!;

    internal static BowlerSsn Create(BowlerId bowlerId, EncryptedValue<BowlerPii> ssn)
    {
        ArgumentNullException.ThrowIfNull(ssn);

        return new BowlerSsn(bowlerId, ssn);
    }

    internal void Replace(EncryptedValue<BowlerPii> ssn)
    {
        ArgumentNullException.ThrowIfNull(ssn);

        Ssn = ssn;
    }
}
```

##### src/Neba.Api/Features/Bowlers/Domain/SsnFormat.cs (new)

```csharp
using System.Diagnostics.CodeAnalysis;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>
/// The stored form of an SSN: exactly nine ASCII digits, no dashes.
/// </summary>
internal static class SsnFormat
{
    public const int Length = 9;

    /// <summary>
    /// Drops dashes and spaces, then accepts exactly nine ASCII digits. Callers report a failure by bowler, never
    /// with the input.
    /// </summary>
    public static bool TryNormalize(string? raw, [NotNullWhen(true)] out string? digits)
    {
        digits = null;

        if (string.IsNullOrEmpty(raw))
        {
            return false;
        }

        Span<char> buffer = stackalloc char[Length];
        var count = 0;

        try
        {
            foreach (var c in raw)
            {
                if (c is '-' or ' ')
                {
                    continue;
                }

                if (!char.IsAsciiDigit(c) || count == Length)
                {
                    return false;
                }

                buffer[count++] = c;
            }

            if (count != Length)
            {
                return false;
            }

            digits = new string(buffer);

            return true;
        }
        finally
        {
            buffer.Clear();
        }
    }
}
```

#### Store

##### src/Neba.Api/Features/Bowlers/Domain/BowlerSsnMatch.cs (new)

```csharp
namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>
/// How a candidate SSN hash compares with what the website stores for that bowler.
/// </summary>
internal enum BowlerSsnMatch
{
    /// <summary>The website stores no SSN for the bowler.</summary>
    None,

    /// <summary>The stored SSN has the same hash.</summary>
    Same,

    /// <summary>The stored SSN has a different hash.</summary>
    Different
}
```

##### src/Neba.Api/Features/Bowlers/Domain/BowlerSsnStore.cs (new)

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Auditing;
using Neba.Api.Database;
using Neba.Api.Encryption;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>
/// The only way to read or write <see cref="BowlerSsn"/>. Compares by hash and never decrypts. Each write saves on
/// its own, never with bowler changes, and records a value-free audit event.
/// </summary>
internal sealed class BowlerSsnStore(AppDbContext db, IBowlerSsnAuditLog auditLog)
{
    /// <summary>Per bowler, how <paramref name="candidates"/> compares with the stored hash. One query; no ciphertext read.</summary>
    public async Task<IReadOnlyDictionary<BowlerId, BowlerSsnMatch>> CompareAsync(
        IReadOnlyDictionary<BowlerId, Hashed<BowlerPii>> candidates, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        if (candidates.Count == 0)
        {
            return new Dictionary<BowlerId, BowlerSsnMatch>();
        }

        var ids = candidates.Keys.ToList();

        var stored = await db.Set<BowlerSsn>()
            .AsNoTracking()
            .Where(ssn => ids.Contains(ssn.BowlerId))
            .Select(ssn => new StoredHash(ssn.BowlerId, ssn.Ssn.Hash))
            .ToDictionaryAsync(row => row.BowlerId, row => row.Hash, ct);

        return candidates.ToDictionary(
            candidate => candidate.Key,
            candidate => Match(stored.GetValueOrDefault(candidate.Key), candidate.Value));
    }

    private static BowlerSsnMatch Match(string? stored, Hashed<BowlerPii> candidate)
    {
        if (stored is null)
        {
            return BowlerSsnMatch.None;
        }

        return string.Equals(stored, candidate.Value, StringComparison.Ordinal)
            ? BowlerSsnMatch.Same
            : BowlerSsnMatch.Different;
    }

    /// <summary>For each of <paramref name="hashes"/> already stored, the bowler that holds it. One query on the unique hash index.</summary>
    public async Task<IReadOnlyDictionary<Hashed<BowlerPii>, BowlerId>> FindHoldersAsync(
        IReadOnlyCollection<Hashed<BowlerPii>> hashes, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(hashes);

        if (hashes.Count == 0)
        {
            return new Dictionary<Hashed<BowlerPii>, BowlerId>();
        }

        var values = hashes.Select(hash => hash.Value).Distinct(StringComparer.Ordinal).ToList();

        var holders = await db.Set<BowlerSsn>()
            .AsNoTracking()
            .Where(ssn => values.Contains(ssn.Ssn.Hash))
            .Select(ssn => new StoredHash(ssn.BowlerId, ssn.Ssn.Hash))
            .ToListAsync(ct);

        return holders.ToDictionary(row => new Hashed<BowlerPii>(row.Hash), row => row.BowlerId);
    }

    /// <summary>
    /// Adds or replaces each bowler's SSN in one save, then records one audit event per write. A primary-key or
    /// hash-index race throws (<c>UniqueConstraintException</c>) so the Hangfire retry re-reads and compares.
    /// </summary>
    public async Task UpsertAsync(
        IReadOnlyList<(BowlerId BowlerId, EncryptedValue<BowlerPii> Ssn)> writes, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(writes);

        if (writes.Count == 0)
        {
            return;
        }

        if (writes.Select(write => write.BowlerId).Distinct().Count() != writes.Count)
        {
            throw new ArgumentException("Each bowler may appear once.", nameof(writes));
        }

        EnsureNothingElsePending();

        var ids = writes.Select(write => write.BowlerId).ToList();
        var existing = await db.Set<BowlerSsn>()
            .Where(ssn => ids.Contains(ssn.BowlerId))
            .ToDictionaryAsync(ssn => ssn.BowlerId, ct);

        var changes = new List<(BowlerId BowlerId, BowlerSsnChange Change)>(writes.Count);

        foreach (var (bowlerId, ssn) in writes)
        {
            if (existing.TryGetValue(bowlerId, out var row))
            {
                row.Replace(ssn);
                changes.Add((bowlerId, BowlerSsnChange.Replaced));
            }
            else
            {
                db.Set<BowlerSsn>().Add(BowlerSsn.Create(bowlerId, ssn));
                changes.Add((bowlerId, BowlerSsnChange.Added));
            }
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        finally
        {
            DetachSsnEntries();
        }

        // After the save, so a failed save leaves no false record.
        foreach (var (bowlerId, change) in changes)
        {
            await auditLog.RecordWrittenAsync(bowlerId, change, ct);
        }
    }

    // The SSN never shares a save with bowler changes: a duplicate must not roll back a bowler, nor a bowler error an SSN.
    private void EnsureNothingElsePending()
    {
        var otherPending = db.ChangeTracker.Entries().Any(entry =>
            entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
            && entry.Entity is not (BowlerSsn or EncryptedValue<BowlerPii>));

        if (otherPending)
        {
            throw new InvalidOperationException("BowlerSsnStore saves SSNs on their own; save or clear other changes first.");
        }
    }

    private void DetachSsnEntries()
    {
        foreach (var entry in db.ChangeTracker.Entries()
                     .Where(entry => entry.Entity is BowlerSsn or EncryptedValue<BowlerPii>)
                     .ToList())
        {
            entry.State = EntityState.Detached;
        }
    }

    // Hash is internal on EncryptedValue, so the projection lands here. ToString hides the hash.
    private sealed record StoredHash(BowlerId BowlerId, string Hash)
    {
        public override string ToString() => $"StoredHash {{ BowlerId = {BowlerId} }}";
    }
}
```

##### src/Neba.Api/ApplicationConfiguration.cs (edit)
Old:

```csharp
using Neba.Api.Features.HallOfFame;
```

New:

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.HallOfFame;
```

Old:

```csharp
            services.AddScoped<BowlerTitlesReader>();
```

New:

```csharp
            services.AddScoped<BowlerTitlesReader>();
            services.AddScoped<BowlerSsnStore>();
```

#### Legacy import and jobs

##### src/Neba.Api/Legacy/Bowlers/LegacyBowlerSsnRow.cs (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// A bowler's SSN as the Software stores it (its own encryption). Select it with <see cref="SelectColumns"/> only.
/// </summary>
internal sealed record LegacyBowlerSsnRow(int Id, [property: PrivateData] string? Ssn)
{
    /// <summary>Dapper matches the constructor by name and position, so keep this order.</summary>
    internal const string SelectColumns = """
        Id,
        SSN AS Ssn
        """;

    // A record prints every property; this one must never print the ciphertext.
    public override string ToString() => $"LegacyBowlerSsnRow {{ Id = {Id} }}";
}
```

##### src/Neba.Api/Legacy/Bowlers/LegacyBowlerSsnImport.cs (new)

```csharp
using System.Security.Cryptography;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Imports bowlers' SSNs from the Software. Compares by hash and encrypts only a new or changed value, so a rerun
/// makes about no Key Vault calls. A blank Software value never removes the website's. Plaintext lives only inside
/// <c>HashLegacyValue</c> and <c>EncryptLegacyValueAsync</c>.
/// </summary>
internal sealed class LegacyBowlerSsnImport(
    AppDbContext db,
    BowlerSsnStore store,
    LegacyDecryptor decryptor,
    IHasher<BowlerPii> hasher,
    IEncryptor<BowlerPii> encryptor,
    ILogger<LegacyBowlerSsnImport> logger)
{
    // One save per chunk, as BowlerWeeklySyncJob.
    internal const int SaveBatchSize = 50;

    /// <summary>
    /// Imports <paramref name="rows"/>. A dry run reads, decrypts, checks and compares, but encrypts and saves
    /// nothing; its Added and Replaced counts are what a real run would write.
    /// </summary>
    public async Task<LegacyBowlerSsnImportResult> ImportAsync(
        IReadOnlyList<LegacyBowlerSsnRow> rows, bool dryRun, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var tally = new Tally();
        var present = rows.Where(row => !string.IsNullOrWhiteSpace(row.Ssn)).ToList();
        tally.Blank = rows.Count - present.Count;

        // Hashes for the whole call before any write, so a duplicate is found however the rows are ordered or chunked.
        var hashed = await HashAllAsync(present, tally, ct);
        var sharedHashes = hashed
            .GroupBy(row => row.Hash)
            .Where(group => group.Count() > 1)
            .ToDictionary(group => group.Key, group => group.Select(row => row.Row.Id).ToList());

        foreach (var chunk in hashed.Chunk(SaveBatchSize))
        {
            await ImportChunkAsync(chunk, sharedHashes, dryRun, tally, ct);
        }

        var result = tally.ToResult(dryRun, rows.Count);

        logger.LogSsnImportCompleted(
            dryRun, result.Read, result.Blank, result.Unchanged, result.Added, result.Replaced, result.ProblemCount);

        return result;
    }

    private async Task<List<HashedRow>> HashAllAsync(List<LegacyBowlerSsnRow> rows, Tally tally, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var legacyIds = rows.Select(row => (int?)row.Id).ToList();
        var bowlerIds = await db.Set<Bowler>()
            .Where(bowler => legacyIds.Contains(bowler.LegacyId))
            .Select(bowler => new { bowler.LegacyId, bowler.Id })
            .ToDictionaryAsync(bowler => bowler.LegacyId!.Value, bowler => bowler.Id, ct);

        var hashed = new List<HashedRow>(rows.Count);

        foreach (var row in rows)
        {
            // Checked first, so a row the website cannot hold is never decrypted.
            if (!bowlerIds.TryGetValue(row.Id, out var bowlerId))
            {
                logger.LogSsnNoWebsiteBowler(row.Id);
                tally.Report(LegacyBowlerSsnProblem.NoWebsiteBowler, row.Id);
                continue;
            }

            var (hash, problem) = HashLegacyValue(row);

            if (hash is null)
            {
                tally.Report(problem!.Value, row.Id);
                continue;
            }

            hashed.Add(new HashedRow(row, bowlerId, hash));
        }

        return hashed;
    }

    private async Task ImportChunkAsync(
        HashedRow[] chunk,
        Dictionary<Hashed<BowlerPii>, List<int>> sharedHashes,
        bool dryRun,
        Tally tally,
        CancellationToken ct)
    {
        var matches = await store.CompareAsync(chunk.ToDictionary(row => row.BowlerId, row => row.Hash), ct);
        var holders = await store.FindHoldersAsync([.. chunk.Select(row => row.Hash).Distinct()], ct);
        var holderLegacyIds = await LegacyIdsOfAsync([.. holders.Values.Distinct()], ct);

        var writes = new List<(BowlerId BowlerId, EncryptedValue<BowlerPii> Ssn)>();

        foreach (var row in chunk)
        {
            var match = matches[row.BowlerId];

            if (match == BowlerSsnMatch.Same)
            {
                tally.Unchanged++;
                continue;
            }

            // The bowler that already holds the hash keeps it.
            if (holders.TryGetValue(row.Hash, out var holder) && holder != row.BowlerId)
            {
                ReportDuplicate(row.Row.Id, holderLegacyIds.GetValueOrDefault(holder), tally);
                continue;
            }

            // No bowler holds it yet, so none of them gets it: the result must not depend on row order.
            if (sharedHashes.TryGetValue(row.Hash, out var sharers))
            {
                ReportDuplicate(row.Row.Id, sharers.First(id => id != row.Row.Id), tally);
                continue;
            }

            if (match == BowlerSsnMatch.None)
            {
                tally.Added++;
            }
            else
            {
                tally.Replaced++;
            }

            if (!dryRun)
            {
                writes.Add((row.BowlerId, await EncryptLegacyValueAsync(row.Row, ct)));
            }
        }

        if (writes.Count > 0)
        {
            await store.UpsertAsync(writes, ct);
        }
    }

    // Decrypt, normalize, hash. The plaintext is a local here and goes nowhere else.
    private (Hashed<BowlerPii>? Hash, LegacyBowlerSsnProblem? Problem) HashLegacyValue(LegacyBowlerSsnRow row)
    {
        string plaintext;

        try
        {
            plaintext = decryptor.Decrypt(row.Ssn!);
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            // Logged by type only, never the exception object: its message or stack can quote the input, and
            // HangfireConsoleLoggerProvider writes whole exceptions to the dashboard.
            logger.LogSsnUndecryptable(row.Id, exception.GetType().Name);

            return (null, LegacyBowlerSsnProblem.Undecryptable);
        }

        if (!SsnFormat.TryNormalize(plaintext, out var digits))
        {
            logger.LogSsnNotNineDigits(row.Id);

            return (null, LegacyBowlerSsnProblem.NotNineDigits);
        }

        return (hasher.Hash(digits), null);
    }

    // Decrypted a second time on purpose, so no plaintext is held across the database round trips above. One Key
    // Vault wrap call per value.
    private async Task<EncryptedValue<BowlerPii>> EncryptLegacyValueAsync(LegacyBowlerSsnRow row, CancellationToken ct)
    {
        if (!SsnFormat.TryNormalize(decryptor.Decrypt(row.Ssn!), out var digits))
        {
            // It read the first time, so this is a bug, not bad data. The message names the bowler only.
            throw new InvalidOperationException($"Legacy bowler {row.Id}'s SSN read differently the second time.");
        }

        var encrypted = await encryptor.EncryptAsync(digits, ct);

        return new EncryptedValue<BowlerPii>(encrypted, hasher.Hash(digits));
    }

    private async Task<Dictionary<BowlerId, int?>> LegacyIdsOfAsync(List<BowlerId> bowlerIds, CancellationToken ct)
        => bowlerIds.Count == 0
            ? []
            : await db.Set<Bowler>()
                .Where(bowler => bowlerIds.Contains(bowler.Id))
                .Select(bowler => new { bowler.Id, bowler.LegacyId })
                .ToDictionaryAsync(bowler => bowler.Id, bowler => bowler.LegacyId, ct);

    private void ReportDuplicate(int legacyBowlerId, int? holderLegacyBowlerId, Tally tally)
    {
        logger.LogSsnDuplicate(legacyBowlerId, holderLegacyBowlerId);
        tally.Report(LegacyBowlerSsnProblem.DuplicateOfAnotherBowler, legacyBowlerId);
        tally.Duplicates.Add(new LegacyBowlerSsnDuplicate(legacyBowlerId, holderLegacyBowlerId));
    }

    private sealed record HashedRow(LegacyBowlerSsnRow Row, BowlerId BowlerId, Hashed<BowlerPii> Hash);

    private sealed class Tally
    {
        private readonly Dictionary<LegacyBowlerSsnProblem, List<int>> _problems = [];

        public int Blank { get; set; }

        public int Unchanged { get; set; }

        public int Added { get; set; }

        public int Replaced { get; set; }

        public List<LegacyBowlerSsnDuplicate> Duplicates { get; } = [];

        public void Report(LegacyBowlerSsnProblem problem, int legacyBowlerId)
        {
            if (!_problems.TryGetValue(problem, out var ids))
            {
                ids = [];
                _problems[problem] = ids;
            }

            ids.Add(legacyBowlerId);
        }

        public LegacyBowlerSsnImportResult ToResult(bool dryRun, int read)
            => new(
                dryRun, read, Blank, Unchanged, Added, Replaced,
                _problems.ToDictionary(
                    pair => pair.Key,
                    pair => (IReadOnlyList<int>)[.. pair.Value.Distinct().Order()]),
                [.. Duplicates.OrderBy(duplicate => duplicate.LegacyBowlerId)]);
    }
}

/// <summary>Why a legacy SSN was not stored. The website keeps what it had.</summary>
internal enum LegacyBowlerSsnProblem
{
    Undecryptable,
    NotNineDigits,
    DuplicateOfAnotherBowler,
    NoWebsiteBowler
}

/// <summary>A legacy bowler whose SSN matches another bowler's. The holder's legacy id is null for a website-only bowler.</summary>
internal sealed record LegacyBowlerSsnDuplicate(int LegacyBowlerId, int? HolderLegacyBowlerId);

/// <summary>
/// What an import did. In a dry run, <see cref="Added"/> and <see cref="Replaced"/> are what a real run would write.
/// Holds legacy ids and counts only.
/// </summary>
internal sealed record LegacyBowlerSsnImportResult(
    bool DryRun,
    int Read,
    int Blank,
    int Unchanged,
    int Added,
    int Replaced,
    IReadOnlyDictionary<LegacyBowlerSsnProblem, IReadOnlyList<int>> Problems,
    IReadOnlyList<LegacyBowlerSsnDuplicate> Duplicates)
{
    public int ProblemCount => Problems.Values.Sum(ids => ids.Count);

    public bool HasProblems => ProblemCount > 0;
}

internal static partial class LegacyBowlerSsnImportLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId}'s SSN could not be decrypted ({ExceptionType}); the website kept what it had.")]
    public static partial void LogSsnUndecryptable(this ILogger<LegacyBowlerSsnImport> logger, int legacyBowlerId, string exceptionType);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId}'s SSN is not nine digits; the website kept what it had.")]
    public static partial void LogSsnNotNineDigits(this ILogger<LegacyBowlerSsnImport> logger, int legacyBowlerId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId}'s SSN matches another bowler's (legacy id {HolderLegacyBowlerId}; blank for a website-only bowler); not saved.")]
    public static partial void LogSsnDuplicate(this ILogger<LegacyBowlerSsnImport> logger, int legacyBowlerId, int? holderLegacyBowlerId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId} has an SSN in the Software but no website record; not saved.")]
    public static partial void LogSsnNoWebsiteBowler(this ILogger<LegacyBowlerSsnImport> logger, int legacyBowlerId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "SSN import finished (dry run: {DryRun}): {Read} read, {Blank} blank, {Unchanged} already current, {Added} added, {Replaced} replaced, {Problems} with problems.")]
    public static partial void LogSsnImportCompleted(this ILogger<LegacyBowlerSsnImport> logger, bool dryRun, int read, int blank, int unchanged, int added, int replaced, int problems);
}
```

##### src/Neba.Api/Legacy/Bowlers/LegacyBowlerSsnAlerts.cs (new)

```csharp
using System.Globalization;

using Neba.Api.Discord;

namespace Neba.Api.Legacy.Bowlers;

// The staff alert for SSN problems. Names legacy bowler ids and the reason only, never a value.
internal static class LegacyBowlerSsnAlerts
{
    public const string Title = "Bowler SSNs need a person";

    public const string DryRunTitle = "SSN backfill dry run found problems";

    public const string Body =
        "These legacy bowlers' SSNs were not saved on the website; it kept what it had. "
        + "Undecryptable: the Software's value could not be read (if nearly every bowler is listed, check the SSN passphrase). "
        + "NotNineDigits: the value is not nine digits once dashes and spaces are dropped. "
        + "DuplicateOfAnotherBowler: another bowler has the same SSN; check which record is right. "
        + "NoWebsiteBowler: the bowler is not on the website yet; the next sync or backfill run picks it up. "
        + "Fix the SSN in the Software; the next sync picks it up.";

    /// <summary>The alert for <paramref name="result"/>, or null when it found no problems.</summary>
    public static DiscordAlert? Create(LegacyBowlerSsnImportResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (!result.HasProblems)
        {
            return null;
        }

        var fields = new Dictionary<string, string>();

        foreach (var problem in result.Problems.Keys.Order())
        {
            fields[problem.ToString()] = DiscordFieldFormatter.JoinLines(Lines(result, problem));
        }

        return new DiscordAlert(DiscordAlertSeverity.Warning, result.DryRun ? DryRunTitle : Title, Body, fields);
    }

    /// <summary>One line per legacy bowler with <paramref name="problem"/>; duplicates name the bowler they match.</summary>
    public static IReadOnlyList<string> Lines(LegacyBowlerSsnImportResult result, LegacyBowlerSsnProblem problem)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (problem == LegacyBowlerSsnProblem.DuplicateOfAnotherBowler)
        {
            return [.. result.Duplicates.Select(duplicate => duplicate.HolderLegacyBowlerId is { } holder
                ? string.Create(CultureInfo.InvariantCulture, $"{duplicate.LegacyBowlerId} (matches {holder})")
                : string.Create(CultureInfo.InvariantCulture, $"{duplicate.LegacyBowlerId} (matches a website-only bowler)"))];
        }

        return result.Problems.TryGetValue(problem, out var ids)
            ? [.. ids.Select(id => id.ToString(CultureInfo.InvariantCulture))]
            : [];
    }
}
```

##### src/Neba.Api/Legacy/Bowlers/BowlerSsnSync.cs (new)

```csharp
using System.Data;

using Dapper;

using Neba.Api.Discord;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Imports one bowler's SSN from the Software. Queued after the bowler saves (new, update and membership jobs), so a
/// Key Vault or Software outage retries without touching the bowler. Arguments are ids only.
/// </summary>
internal sealed class BowlerSsnSyncJob(
    IDbConnection legacyConnection,
    LegacyBowlerSsnImport import,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<BowlerSsnSyncJob> logger)
{
    public async Task SyncAsync(int legacyBowlerId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        const string sql = $"""
            SELECT
                {LegacyBowlerSsnRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Id = @Id
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var row = await legacyConnection.QuerySingleOrDefaultAsync<LegacyBowlerSsnRow>(
            new CommandDefinition(sql, new { Id = legacyBowlerId }, cancellationToken: ct));
#pragma warning restore DAP005

        if (row is null)
        {
            logger.LogLegacyBowlerNotFoundForSsn(legacyBowlerId);
            return;
        }

        var result = await import.ImportAsync([row], dryRun: false, ct);

        if (LegacyBowlerSsnAlerts.Create(result) is { } alert)
        {
            await manualInterventionNotifier.NotifyAsync(alert, ct);
        }
    }
}

internal static partial class BowlerSsnSyncJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "No bowler found in neba-fwk for legacy id {LegacyBowlerId}; skipping SSN sync.")]
    public static partial void LogLegacyBowlerNotFoundForSsn(this ILogger<BowlerSsnSyncJob> logger, int legacyBowlerId);
}
```

##### src/Neba.Api/Legacy/Sync/BowlerSsnWeeklySyncJob.cs (new)

```csharp
using System.Data;

using Dapper;

using Neba.Api.Discord;
using Neba.Api.Legacy.Bowlers;

namespace Neba.Api.Legacy.Sync;

/// <summary>
/// Imports the SSNs of bowlers the Software changed in the window, catching per-bowler calls that never landed.
/// </summary>
internal sealed class BowlerSsnWeeklySyncJob(
    IDbConnection legacyConnection,
    LegacyBowlerSsnImport import,
    IManualInterventionNotifier manualInterventionNotifier)
{
    // After the bowler step (at once) and the membership step (15 minutes), which both create bowlers.
    public static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(30);

    public async Task SyncAsync(DateTime since, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        const string sql = $"""
            SELECT
                {LegacyBowlerSsnRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Audit_UpdatedTimestamp >= @Since
                AND SSN IS NOT NULL
            ORDER BY
                Id
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var rows = (await legacyConnection.QueryAsync<LegacyBowlerSsnRow>(
            new CommandDefinition(sql, new { Since = since }, cancellationToken: ct))).ToList();
#pragma warning restore DAP005

        // The import logs the summary.
        var result = await import.ImportAsync(rows, dryRun: false, ct);

        if (LegacyBowlerSsnAlerts.Create(result) is { } alert)
        {
            await manualInterventionNotifier.NotifyAsync(alert, ct);
        }
    }
}
```

##### src/Neba.Api/Legacy/Bowlers/BowlerSsnBackfillJob.cs (new)

```csharp
using System.ComponentModel;
using System.Data;

using Dapper;

using Hangfire;

using Neba.Api.Discord;
using Neba.Api.Identity;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Imports every SSN the Software holds. Staff start it from the dashboard (Trigger now); it never fires on its own.
/// Safe to repeat: unchanged values make no Key Vault call. Deleted with Legacy/ at Software sunset, which then needs
/// a RemoveRecurring call for both ids.
/// </summary>
internal sealed class BowlerSsnBackfillJob(
    IDbConnection legacyConnection,
    LegacyBowlerSsnImport import,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<BowlerSsnBackfillJob> logger)
{
    // Two ids because a recurring job stores fixed arguments.
    public const string DryRunRecurringJobId = "legacy-ssn-backfill-dry-run";
    public const string RecurringJobId = "legacy-ssn-backfill";

    // Audit actor when DashboardTriggerActorFilter knew no user (for example, a job started outside the dashboard).
    public const string FallbackActorId = "ssn-backfill";

    [DisableConcurrentExecution(10 * 60)]
    [DisplayName("SSN backfill (dry run: {0})")]
    public async Task RunAsync(bool dryRun, CancellationToken ct)
    {
        // DashboardTriggerActorFilter has set the person who clicked Trigger now; keep it.
        using var _ = AmbientActorContext.ActorId is null ? AmbientActorContext.SetActor(FallbackActorId) : null;

        const string sql = $"""
            SELECT
                {LegacyBowlerSsnRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                SSN IS NOT NULL
            ORDER BY
                Id
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var rows = (await legacyConnection.QueryAsync<LegacyBowlerSsnRow>(
            new CommandDefinition(sql, cancellationToken: ct))).ToList();
#pragma warning restore DAP005

        logger.LogSsnBackfillStarted(dryRun, rows.Count, AmbientActorContext.ActorId ?? FallbackActorId);

        var result = await import.ImportAsync(rows, dryRun, ct);

        // The full lists go to the job console; the Discord alert truncates.
        foreach (var problem in result.Problems.Keys.Order())
        {
            var lines = LegacyBowlerSsnAlerts.Lines(result, problem);

            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogSsnBackfillProblem(problem, lines.Count, string.Join(", ", lines));
            }
        }

        if (LegacyBowlerSsnAlerts.Create(result) is { } alert)
        {
            await manualInterventionNotifier.NotifyAsync(alert, ct);
        }
    }
}

internal static partial class BowlerSsnBackfillJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "SSN backfill started by {ActorId} (dry run: {DryRun}): {RowCount} Software rows with an SSN.")]
    public static partial void LogSsnBackfillStarted(this ILogger<BowlerSsnBackfillJob> logger, bool dryRun, int rowCount, string actorId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "SSN backfill: {Count} legacy bowlers with {Problem}: {LegacyBowlerIds}.")]
    public static partial void LogSsnBackfillProblem(this ILogger<BowlerSsnBackfillJob> logger, LegacyBowlerSsnProblem problem, int count, string legacyBowlerIds);
}
```

##### src/Neba.Api/Legacy/Sync/WeeklyLegacySync.cs (edit)
Old:

```csharp
        (jobs, since) => jobs.Schedule<BowlerMembershipWeeklySyncJob>(
            job => job.SyncAsync(since, CancellationToken.None), BowlerMembershipWeeklySyncJob.StartDelay),
    ];
```

New:

```csharp
        (jobs, since) => jobs.Schedule<BowlerMembershipWeeklySyncJob>(
            job => job.SyncAsync(since, CancellationToken.None), BowlerMembershipWeeklySyncJob.StartDelay),

        // 30 minutes after the bowler step, after the membership step too: both create bowlers.
        (jobs, since) => jobs.Schedule<BowlerSsnWeeklySyncJob>(
            job => job.SyncAsync(since, CancellationToken.None), BowlerSsnWeeklySyncJob.StartDelay),
    ];
```

##### src/Neba.Api/Legacy/Bowlers/NewBowler.cs (edit)
Old:

```csharp
internal sealed class NewBowlerSyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<NewBowlerSyncJob> logger)
```

New:

```csharp
internal sealed class NewBowlerSyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IBackgroundJobClient jobs,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<NewBowlerSyncJob> logger)
```

Old:

```csharp
            logger.LogLegacyBowlerAlreadySynced(legacyBowlerId, existing.Id);
            return;
```

New:

```csharp
            logger.LogLegacyBowlerAlreadySynced(legacyBowlerId, existing.Id);

            // Also queued here: a crash between the save and the queue call leaves a retry that only reaches this line.
            QueueSsnSync(legacyBowlerId);
            return;
```

Old:

```csharp
        await db.Set<Bowler>().AddAsync(created.Value.Bowler, ct);
        await db.SaveChangesAsync(ct);
    }
}
```

New:

```csharp
        await db.Set<Bowler>().AddAsync(created.Value.Bowler, ct);
        await db.SaveChangesAsync(ct);

        QueueSsnSync(legacyBowlerId);
    }

    // After the bowler's own save, so the SSN job finds it, and as its own job, so an SSN problem never touches the bowler.
    private void QueueSsnSync(int legacyBowlerId)
        => jobs.Enqueue<BowlerSsnSyncJob>(job => job.SyncAsync(legacyBowlerId, CancellationToken.None));
}
```

##### src/Neba.Api/Legacy/Bowlers/UpdateBowler.cs (edit)
Old:

```csharp
internal sealed class UpdateBowlerSyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IFusionCache cache,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<UpdateBowlerSyncJob> logger)
```

New:

```csharp
internal sealed class UpdateBowlerSyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IBackgroundJobClient jobs,
    IFusionCache cache,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<UpdateBowlerSyncJob> logger)
```

Old (the fallback create):

```csharp
            await db.Set<Bowler>().AddAsync(created.Value.Bowler, ct);
            await db.SaveChangesAsync(ct);

            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);

            return;
        }
```

New:

```csharp
            await db.Set<Bowler>().AddAsync(created.Value.Bowler, ct);
            await db.SaveChangesAsync(ct);

            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);

            QueueSsnSync(legacyBowlerId);

            return;
        }
```

Old (rejected name):

```csharp
            if (existing.ApplyLegacyDeceasedMark(row))
            {
                await db.SaveChangesAsync(ct);
            }

            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);

            return;
```

New:

```csharp
            if (existing.ApplyLegacyDeceasedMark(row))
            {
                await db.SaveChangesAsync(ct);
            }

            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);

            // The bowler exists; a rejected name says nothing about the SSN.
            QueueSsnSync(legacyBowlerId);

            return;
```

Old (end of SyncAsync):

```csharp
        // Cleared even when nothing changed: a retry after a save that never reached this line finds nothing to change.
        await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);
    }
```

New:

```csharp
        // Cleared even when nothing changed: a retry after a save that never reached this line finds nothing to change.
        await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);

        // Queued even when nothing changed: an SSN-only edit in the Software changes no field this job compares.
        QueueSsnSync(legacyBowlerId);
    }
```

Old:

```csharp
            : manualInterventionNotifier.NotifyAsync(LegacyContactAlerts.Create(legacyBowlerId, problems), ct);
}
```

New:

```csharp
            : manualInterventionNotifier.NotifyAsync(LegacyContactAlerts.Create(legacyBowlerId, problems), ct);

    // After the bowler's own save, so the SSN job finds it, and as its own job, so an SSN problem never touches the bowler.
    private void QueueSsnSync(int legacyBowlerId)
        => jobs.Enqueue<BowlerSsnSyncJob>(job => job.SyncAsync(legacyBowlerId, CancellationToken.None));
}
```

##### src/Neba.Api/Legacy/BowlerMemberships/BowlerMembershipSyncJob.cs (edit)
Old:

```csharp
using ErrorOr;

using Microsoft.EntityFrameworkCore;
```

New:

```csharp
using ErrorOr;

using Hangfire;

using Microsoft.EntityFrameworkCore;
```

Old:

```csharp
internal sealed class BowlerMembershipSyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IFusionCache cache,
    ILogger<BowlerMembershipSyncJob> logger)
```

New:

```csharp
internal sealed class BowlerMembershipSyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IBackgroundJobClient jobs,
    IFusionCache cache,
    ILogger<BowlerMembershipSyncJob> logger)
```

Old:

```csharp
        await db.SaveChangesAsync(ct);

        if (bowlerCreated)
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);
        }
    }
```

New:

```csharp
        await db.SaveChangesAsync(ct);

        if (bowlerCreated)
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);

            // A bowler created here may sit outside the weekly SSN window, so queue its SSN now.
            jobs.Enqueue<BowlerSsnSyncJob>(job => job.SyncAsync(row.BowlerId, CancellationToken.None));
        }
    }
```

##### src/Neba.Api/Legacy/Sync/BowlerMembershipWeeklySyncJob.cs (edit)
Old:

```csharp
using Dapper;

using Microsoft.EntityFrameworkCore;
```

New:

```csharp
using Dapper;

using Hangfire;

using Microsoft.EntityFrameworkCore;
```

Old:

```csharp
internal sealed class BowlerMembershipWeeklySyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IFusionCache cache,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<BowlerMembershipWeeklySyncJob> logger)
```

New:

```csharp
internal sealed class BowlerMembershipWeeklySyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IBackgroundJobClient jobs,
    IFusionCache cache,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<BowlerMembershipWeeklySyncJob> logger)
```

Old:

```csharp
        var counts = new UpsertCounts();
        var bowlerCreated = false;

        foreach (var chunk in rows.Chunk(SaveBatchSize))
        {
            foreach (var (row, outcome, created) in await SaveChunkAsync(chunk, ct))
            {
                bowlerCreated |= created;
```

New:

```csharp
        var counts = new UpsertCounts();
        var createdLegacyBowlerIds = new HashSet<int>();

        foreach (var chunk in rows.Chunk(SaveBatchSize))
        {
            foreach (var (row, outcome, created) in await SaveChunkAsync(chunk, ct))
            {
                if (created)
                {
                    createdLegacyBowlerIds.Add(row.BowlerId);
                }
```

Old:

```csharp
        if (bowlerCreated)
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);
        }

        return counts;
```

New:

```csharp
        if (createdLegacyBowlerIds.Count > 0)
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);
        }

        // A bowler created here may sit outside the weekly SSN window, so queue its SSN now.
        foreach (var legacyBowlerId in createdLegacyBowlerIds)
        {
            jobs.Enqueue<BowlerSsnSyncJob>(job => job.SyncAsync(legacyBowlerId, CancellationToken.None));
        }

        return counts;
```

##### src/Neba.Api/Legacy/LegacyConfiguration.cs (edit)
Old:

```csharp
            builder.Services.AddSingleton<LegacyDecryptor>();
```

New:

```csharp
            builder.Services.AddSingleton<LegacyDecryptor>();
            builder.Services.AddScoped<LegacyBowlerSsnImport>();
```

Old:

```csharp
            recurringJobs.AddOrUpdate<WeeklyLegacySyncJob>(
                WeeklyLegacySync.RecurringJobId,
                job => job.RunAsync(),
                WeeklyLegacySync.Cron,
                new RecurringJobOptions { TimeZone = LegacyTimeZones.Eastern });
        }
    }
```

New:

```csharp
            recurringJobs.AddOrUpdate<WeeklyLegacySyncJob>(
                WeeklyLegacySync.RecurringJobId,
                job => job.RunAsync(),
                WeeklyLegacySync.Cron,
                new RecurringJobOptions { TimeZone = LegacyTimeZones.Eastern });
        }

        /// <summary>
        /// Registers the SSN backfill for staff to start from the dashboard; it never fires on its own. Kept apart
        /// from <see cref="UseLegacyWeeklySync"/> so that method's tests are unchanged.
        /// </summary>
        public void UseLegacySsnBackfillJobs()
        {
            using var scope = app.Services.CreateScope();
            var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

            // Same gate as the weekly sync: with no Software database it could only fail.
            if (!HasConnectionString(app.Configuration))
            {
                recurringJobs.RemoveIfExists(BowlerSsnBackfillJob.DryRunRecurringJobId);
                recurringJobs.RemoveIfExists(BowlerSsnBackfillJob.RecurringJobId);
                return;
            }

            recurringJobs.AddOrUpdate<BowlerSsnBackfillJob>(
                BowlerSsnBackfillJob.DryRunRecurringJobId,
                job => job.RunAsync(true, CancellationToken.None),
                Cron.Never());

            recurringJobs.AddOrUpdate<BowlerSsnBackfillJob>(
                BowlerSsnBackfillJob.RecurringJobId,
                job => job.RunAsync(false, CancellationToken.None),
                Cron.Never());
        }
    }
```

##### src/Neba.Api/InfrastructureConfiguration.cs (edit)
Old:

```csharp
            app.UseLegacyWeeklySync();
            app.UseApiAuditMiddleware();
```

New (the self-check call landed in commit 4, before `UseLegacyWeeklySync`):

```csharp
            app.UseLegacyWeeklySync();
            app.UseLegacySsnBackfillJobs();
            app.UseApiAuditMiddleware();
```

#### Encryption self-check

##### src/Neba.Api/Encryption/EncryptionSelfCheckJob.cs (new)

```csharp
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

using Neba.Api.BackgroundJobs;

namespace Neba.Api.Encryption;

/// <summary>
/// Proves each key works: encrypt, decrypt and hash a made-up value. Staff start it from the dashboard; it never
/// fires on its own and works in staging, which has no Software database.
/// </summary>
internal sealed record EncryptionSelfCheckJob
    : IBackgroundJob
{
    public const string RecurringJobId = "encryption-self-check";

    public string JobName
        => "Encryption Self-Check Job";
}

internal sealed class EncryptionSelfCheckJobHandler(
    IEncryptor<BowlerPii> bowlerPiiEncryptor,
    IHasher<BowlerPii> bowlerPiiHasher,
    IEncryptor<AuthenticatorSecrets> authenticatorSecretsEncryptor,
    IHasher<AuthenticatorSecrets> authenticatorSecretsHasher,
    ILogger<EncryptionSelfCheckJobHandler> logger)
    : IBackgroundJobHandler<EncryptionSelfCheckJob>
{
    public async Task ExecuteAsync(EncryptionSelfCheckJob job, CancellationToken cancellationToken)
    {
        var failed = new List<string>();

        // Every key is checked before the job fails, so one run reports them all.
        if (!await CheckAsync(bowlerPiiEncryptor, bowlerPiiHasher, cancellationToken))
        {
            failed.Add(BowlerPii.Name);
        }

        if (!await CheckAsync(authenticatorSecretsEncryptor, authenticatorSecretsHasher, cancellationToken))
        {
            failed.Add(AuthenticatorSecrets.Name);
        }

        if (failed.Count > 0)
        {
            // Thrown so DiscordJobFailureFilter alerts.
            throw new InvalidOperationException($"Encryption self-check failed for: {string.Join(", ", failed)}.");
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "Any failure of one key (Key Vault access, a bad setting) must be reported by name and must not stop the check of the others.")]
    private async Task<bool> CheckAsync<TKey>(IEncryptor<TKey> encryptor, IHasher<TKey> hasher, CancellationToken ct)
        where TKey : IEncryptionKey
    {
        // Made up and not SSN-shaped, so nothing about it is worth hiding.
        var value = "self-check-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

        try
        {
            var decrypted = await encryptor.DecryptAsync(await encryptor.EncryptAsync(value, ct), ct);
            var first = hasher.Hash(value);
            var second = hasher.Hash(value);

            if (!string.Equals(decrypted, value, StringComparison.Ordinal) || first != second || string.IsNullOrEmpty(first.Value))
            {
                logger.LogEncryptionSelfCheckMismatch(TKey.Name);
                return false;
            }

            logger.LogEncryptionSelfCheckPassed(TKey.Name);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The full exception is fine here: the value is made up, and the error is what shows an RBAC problem.
            logger.LogEncryptionSelfCheckFailed(exception, TKey.Name);
            return false;
        }
    }
}

internal static partial class EncryptionSelfCheckJobHandlerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Encryption self-check passed for key {KeyName}.")]
    public static partial void LogEncryptionSelfCheckPassed(this ILogger<EncryptionSelfCheckJobHandler> logger, string keyName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Encryption self-check failed for key {KeyName}: the value did not round-trip or the hash was not stable.")]
    public static partial void LogEncryptionSelfCheckMismatch(this ILogger<EncryptionSelfCheckJobHandler> logger, string keyName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Encryption self-check failed for key {KeyName}.")]
    public static partial void LogEncryptionSelfCheckFailed(this ILogger<EncryptionSelfCheckJobHandler> logger, Exception exception, string keyName);
}
```

##### src/Neba.Api/Encryption/EncryptionConfiguration.cs (edit)
Old:

```csharp
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
```

New:

```csharp
using Hangfire;

using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Neba.Api.BackgroundJobs;
```

Old:

```csharp
                sp.GetRequiredService<IOptionsMonitor<EncryptionKeySettings>>().Get(TKey.Name).HashKey)));
        }
    }

    // The validator has already rejected
```

New:

```csharp
                sp.GetRequiredService<IOptionsMonitor<EncryptionKeySettings>>().Get(TKey.Name).HashKey)));
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// Registers the self-check for staff to start from the dashboard; it never fires on its own. Not gated, so
        /// it runs in staging.
        /// </summary>
        public void UseEncryptionSelfCheckJob()
        {
            using var scope = app.Services.CreateScope();
            var scheduler = scope.ServiceProvider.GetRequiredService<IBackgroundJobScheduler>();

            scheduler.AddOrUpdateRecurring(EncryptionSelfCheckJob.RecurringJobId, new EncryptionSelfCheckJob(), Cron.Never());
        }
    }

    // The validator has already rejected
```

The handler needs no DI line: `AddBackgroundJobs` scans for `IBackgroundJobHandler<>`.

#### Dashboard and permission

##### src/Neba.Api.Contracts/Security/Permission.cs (edit)
Old:

```csharp
    /// <summary>
    /// Permission to view and manage the background jobs dashboard.
    /// </summary>
    public static readonly Permissions ViewBackgroundJobsDashboard = new("BackgroundJobs.ViewDashboard", "View Background Jobs Dashboard");
```

New:

```csharp
    /// <summary>
    /// Permission to view the background jobs dashboard. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ViewBackgroundJobsDashboard = new("BackgroundJobs.ViewDashboard", "View Background Jobs Dashboard");

    /// <summary>
    /// Permission to trigger, requeue and delete jobs on the background jobs dashboard. Opening the dashboard still
    /// needs <see cref="ViewBackgroundJobsDashboard"/>. Held by Admin and Webmaster.
    /// </summary>
    public static readonly Permissions TriggerBackgroundJobs = new("BackgroundJobs.TriggerJobs", "Trigger Background Jobs");
```

##### src/Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs (edit)
Old (Webmaster):

```csharp
            Permissions.ViewBackgroundJobsDashboard,

            Permissions.RefreshDocument,
```

New:

```csharp
            Permissions.ViewBackgroundJobsDashboard,
            Permissions.TriggerBackgroundJobs,

            Permissions.RefreshDocument,
```

Old (end of Manager):

```csharp
            Permissions.ViewBowlingCenters,
            Permissions.VerifyBowlingCenterAddress
        ],

        [Roles.TournamentDirector] =
```

New:

```csharp
            Permissions.ViewBowlingCenters,
            Permissions.VerifyBowlingCenterAddress,

            Permissions.ViewBackgroundJobsDashboard
        ],

        [Roles.TournamentDirector] =
```

Old (end of TournamentDirector):

```csharp
            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses
        ],

        [Roles.Journalist] =
```

New:

```csharp
            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses,

            Permissions.ViewBackgroundJobsDashboard
        ],

        [Roles.Journalist] =
```

##### src/Neba.Api/BackgroundJobs/HangfireDashboardAuthorizationFilter.cs (edit)
Old:

```csharp
    internal static bool Authorize(ClaimsPrincipal user)
        => user.HasAnyPermission([Permissions.ViewBackgroundJobsDashboard]);
}
```

New:

```csharp
    internal static bool Authorize(ClaimsPrincipal user)
        => user.HasAnyPermission([Permissions.ViewBackgroundJobsDashboard]);

    /// <summary>
    /// Whether <paramref name="user"/> may trigger, requeue or delete jobs. Without it the dashboard is read-only.
    /// A static on a <see cref="ClaimsPrincipal"/> for the same testing reason as <see cref="Authorize(ClaimsPrincipal)"/>.
    /// </summary>
    internal static bool CanTrigger(ClaimsPrincipal user)
        => user.HasAnyPermission([Permissions.TriggerBackgroundJobs]);
}
```

##### src/Neba.Api/BackgroundJobs/DashboardTriggerActorFilter.cs (new)

```csharp
using Hangfire.Client;
using Hangfire.Server;

using Neba.Api.Identity;
using Neba.Api.Security;

namespace Neba.Api.BackgroundJobs;

/// <summary>
/// Records who started a job from the dashboard, and makes that person the audit actor while it runs. Hangfire
/// stores no user, and the API audit skips the dashboard path. Same capture-then-restore pattern as
/// <see cref="CorrelationIdJobFilter"/>. A job that sets its own actor (<c>LegacyActor.EnterActorScope</c>) still
/// overrides it inside the job.
/// </summary>
internal sealed class DashboardTriggerActorFilter(IHttpContextAccessor httpContextAccessor)
    : IClientFilter, IServerFilter
{
    internal const string ParameterName = "TriggeredBy";
    private const string ScopeItemKey = "DashboardTriggerActorFilter.Scope";

    public void OnCreating(CreatingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (TriggeredBy(httpContextAccessor.HttpContext) is { } userId)
        {
            context.SetJobParameter(ParameterName, userId);
        }
    }

    public void OnCreated(CreatedContext context)
    {
        // No-op: nothing left to do once the job has been created.
    }

    public void OnPerforming(PerformingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var userId = context.GetJobParameter<string>(ParameterName, allowStale: true);
        if (!string.IsNullOrWhiteSpace(userId))
        {
            context.Items[ScopeItemKey] = AmbientActorContext.SetActor(userId);
        }
    }

    public void OnPerformed(PerformedContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Items.TryGetValue(ScopeItemKey, out var scope) && scope is IDisposable disposable)
        {
            disposable.Dispose();
            context.Items.Remove(ScopeItemKey);
        }
    }

    /// <summary>The signed-in user's id for a dashboard request; otherwise null. Split out for tests.</summary>
    internal static string? TriggeredBy(HttpContext? httpContext)
        => httpContext is not null
            // The dashboard is a mapped branch: PathBase holds /background-jobs and Path the rest, so check both.
            && httpContext.Request.PathBase.Add(httpContext.Request.Path)
                .StartsWithSegments(BackgroundJobsConfiguration.DashboardPath, StringComparison.OrdinalIgnoreCase)
            && httpContext.User.Identity?.IsAuthenticated == true
                ? httpContext.User.CallerUserId?.ToString()
                : null;
}
```

##### src/Neba.Api/BackgroundJobs/BackgroundJobConfiguration.cs (edit)
Old:

```csharp
using Hangfire;
using Hangfire.Console;
using Hangfire.PostgreSql;
```

New:

```csharp
using Hangfire;
using Hangfire.Console;
using Hangfire.Dashboard;
using Hangfire.PostgreSql;
```

Old:

```csharp
    internal const string JobAuditTableName = "JobAuditEvents";
```

New:

```csharp
    internal const string JobAuditTableName = "JobAuditEvents";

    /// <summary>Where the dashboard is mapped. <see cref="DashboardTriggerActorFilter"/> reads it too.</summary>
    internal const string DashboardPath = "/background-jobs";
```

Also add `services.AddHttpContextAccessor();` in `AddBackgroundJobs`, just before `AddHangfireInfrastructure`: some tests build a container with `AddBackgroundJobs` alone, and the filter resolves the accessor there. The test in `HangfireGlobalAuditFilterIntegrationTests` also asserts that this filter runs before the audit filter (that class can hold only one test: `UseConsole()` runs once per process).

Old:

```csharp
                    .UseFilter(new CorrelationIdJobFilter())
```

New:

```csharp
                    .UseFilter(new CorrelationIdJobFilter())
                    // Before the audit filter, so the job's own audit event carries the dashboard user.
                    .UseFilter(new DashboardTriggerActorFilter(serviceProvider.GetRequiredService<IHttpContextAccessor>()))
```

Old:

```csharp
                app.UseHangfireDashboard("/background-jobs", new DashboardOptions
```

New:

```csharp
                app.UseHangfireDashboard(DashboardPath, new DashboardOptions
```

Old:

```csharp
                    IsReadOnlyFunc = _ => false
```

New:

```csharp
                    // Viewing needs ViewDashboard (the Authorization filter); triggering, requeueing and deleting need TriggerJobs.
                    IsReadOnlyFunc = context => !HangfireApiDashboardAuthorizationFilter.CanTrigger(context.GetHttpContext().User)
```

#### Auditing

##### src/Neba.Api/Auditing/BowlerSsnAuditLog.cs (new)

```csharp
using Audit.Core;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Auditing;

/// <summary>What a write did to a bowler's stored SSN.</summary>
internal enum BowlerSsnChange
{
    Added,
    Replaced
}

/// <summary>
/// Records each SSN write: who (the ambient actor), when, and which bowler. Never the value, ciphertext or hash.
/// <c>BowlerSsn</c> is not change-audited, so this is its only audit trail.
/// </summary>
internal interface IBowlerSsnAuditLog
{
    Task RecordWrittenAsync(BowlerId bowlerId, BowlerSsnChange change, CancellationToken cancellationToken);
}

internal sealed class BowlerSsnAuditLog(IAuditScopeFactory auditScopeFactory)
    : IBowlerSsnAuditLog
{
    internal const string EventType = "Pii:BowlerSsnWritten";

    public async Task RecordWrittenAsync(BowlerId bowlerId, BowlerSsnChange change, CancellationToken cancellationToken)
    {
        // Saved at once through the global data provider (the default table). AuditEnrichmentAction adds ActorId
        // and CorrelationId; ResilientAuditDataProvider turns a storage failure into a warning.
        await using var scope = await auditScopeFactory.CreateAsync(
            new AuditScopeOptions
            {
                EventType = EventType,
                ExtraFields = new { BowlerId = bowlerId.ToString(), Change = change.ToString() },
                IsCreateAndSave = true
            },
            cancellationToken);
    }
}
```

##### src/Neba.Api/Auditing/AuditingConfiguration.cs (edit)
Old:

```csharp
using Microsoft.AspNetCore.Identity;
```

New:

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;
```

The "not listed on purpose" comment beside `AppDbContextAuditedTypes` landed with commit 7.

Old:

```csharp
            builder.Services.AddSingleton<ApiAuditPayloadScrubbingAction>();
```

New:

```csharp
            builder.Services.AddSingleton<ApiAuditPayloadScrubbingAction>();
            builder.Services.TryAddSingleton<IAuditScopeFactory, AuditScopeFactory>();
            builder.Services.AddSingleton<IBowlerSsnAuditLog, BowlerSsnAuditLog>();
```

### Tests and factories

Fake SSNs begin with 9 and share no digits with the legacy ids used, so leak checks mean something. `AppDbContextFixture` runs with `EnableSensitiveDataLogging()` and `IncludeErrorDetail = true`, the worst case for leaks.

#### 0. Shared factories and helpers

##### tests/Neba.TestFactory/Encryption/TestBowlerPii.cs (new)

```csharp
using System.Security.Cryptography;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Encryption;

namespace Neba.TestFactory.Encryption;

/// <summary>
/// The <see cref="BowlerPii"/> encryptor and hasher for tests. The keys are fixed for the test process, so a value
/// sealed or hashed through one context reads back, or matches, through another on the same database.
/// </summary>
internal static class TestBowlerPii
{
    private static readonly string PrivateKey = CreatePrivateKey();

    // Not TestAuthenticatorSecrets' bytes, so a BowlerPii hash never equals an authenticator hash.
    private static readonly byte[] HashKey = [.. Enumerable.Repeat((byte)9, 32)];

    /// <summary>The wrapper every encryptor here uses. Wrap it in <see cref="CountingKeyWrapper"/> to count vault calls.</summary>
    public static IKeyWrapper CreateKeyWrapper() => new LocalKeyWrapper(PrivateKey);

    public static IEncryptor<BowlerPii> CreateEncryptor(IKeyWrapper? keyWrapper = null)
        => new Encryptor<BowlerPii>(keyWrapper ?? CreateKeyWrapper(), NullLogger<Encryptor<BowlerPii>>.Instance);

    /// <summary>An encryptor that fails every wrap and unwrap, as when Key Vault cannot be reached.</summary>
    public static IEncryptor<BowlerPii> CreateUnavailableEncryptor() => CreateEncryptor(new UnavailableKeyWrapper());

    public static IHasher<BowlerPii> CreateHasher() => new Hasher<BowlerPii>(HashKey);

    /// <summary>The stored hash of nine digits, as the import computes it.</summary>
    public static Hashed<BowlerPii> Hash(string digits) => CreateHasher().Hash(digits);

    extension(IServiceCollection services)
    {
        /// <summary>Registers both. Pass <paramref name="encryptor"/> to replace the encryptor.</summary>
        public IServiceCollection AddTestBowlerPii(IEncryptor<BowlerPii>? encryptor = null)
            => services
                .AddSingleton(encryptor ?? CreateEncryptor())
                .AddSingleton(CreateHasher());
    }

    private static string CreatePrivateKey()
    {
        using var rsa = RSA.Create(2048);

        return Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
    }

    private sealed class UnavailableKeyWrapper : IKeyWrapper
    {
        private const string Message = "Key Vault is unavailable (test).";

        public Task<WrappedKey> WrapAsync(byte[] key, CancellationToken ct)
            => Task.FromException<WrappedKey>(new InvalidOperationException(Message));

        public Task<byte[]> UnwrapAsync(string keyVersion, byte[] wrappedKey, CancellationToken ct)
            => Task.FromException<byte[]>(new InvalidOperationException(Message));
    }
}
```

##### tests/Neba.TestFactory/Encryption/CountingKeyWrapper.cs (new)

```csharp
using Neba.Api.Encryption;

namespace Neba.TestFactory.Encryption;

/// <summary>Counts wraps and unwraps, each of which is a Key Vault call in production.</summary>
internal sealed class CountingKeyWrapper(IKeyWrapper inner) : IKeyWrapper
{
    private int _wraps;
    private int _unwraps;

    public int Wraps => Volatile.Read(ref _wraps);

    public int Unwraps => Volatile.Read(ref _unwraps);

    public Task<WrappedKey> WrapAsync(byte[] key, CancellationToken ct)
    {
        Interlocked.Increment(ref _wraps);

        return inner.WrapAsync(key, ct);
    }

    public Task<byte[]> UnwrapAsync(string keyVersion, byte[] wrappedKey, CancellationToken ct)
    {
        Interlocked.Increment(ref _unwraps);

        return inner.UnwrapAsync(keyVersion, wrappedKey, ct);
    }
}
```

##### tests/Neba.TestFactory/Bowlers/BowlerSsnFactory.cs (new)

```csharp
using System.Globalization;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Encryption;

namespace Neba.TestFactory.Bowlers;

/// <summary>
/// Builds a <see cref="BowlerSsn"/> through <c>BowlerSsn.Create</c>. The hash is real (<see cref="TestBowlerPii"/>), so
/// compare and duplicate tests work. The ciphertext is an opaque stand-in that never holds the SSN: the store and the
/// import never decrypt. A test that must decrypt seals with <see cref="TestBowlerPii.CreateEncryptor"/>.
/// Saving needs a saved bowler's id (foreign key), as with <see cref="Stats.BowlerSeasonStatsFactory"/>.
/// </summary>
internal static class BowlerSsnFactory
{
    public const string ValidCiphertext = "test-ciphertext-not-decryptable";

    public static BowlerSsn Create(BowlerId? bowlerId = null, string? ssn = null, string? ciphertext = null)
        => BowlerSsn.Create(bowlerId ?? BowlerId.New(), CreateValue(ssn, ciphertext));

    public static EncryptedValue<BowlerPii> CreateValue(string? ssn = null, string? ciphertext = null)
        => new(
            new Encrypted<BowlerPii>(ciphertext ?? ValidCiphertext),
            TestBowlerPii.Hash(ssn ?? SsnFactory.ValidSsn));

    internal static IReadOnlyCollection<BowlerSsn> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        // Distinct SSNs, since the hash index is unique; all begin with 9 while i * 7,919 stays under 100,000,000.
        var ssnPool = UniquePool.Create(
            Enumerable.Range(0, Math.Max(count, 1) * 2)
                .Select(i => (900_000_000 + (i * 7_919)).ToString(CultureInfo.InvariantCulture)),
            faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new BowlerId(Ulid.BogusString(faker)),
            ssnPool.GetNext()))];
    }

    public static IReadOnlyCollection<BowlerSsn> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/Bowlers/RecordingBowlerSsnAuditLog.cs (new)

```csharp
using System.Collections.Concurrent;

using Neba.Api.Auditing;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.TestFactory.Bowlers;

/// <summary>An <see cref="IBowlerSsnAuditLog"/> that keeps what it was told, for store and import tests.</summary>
internal sealed class RecordingBowlerSsnAuditLog : IBowlerSsnAuditLog
{
    private readonly ConcurrentQueue<(BowlerId BowlerId, BowlerSsnChange Change)> _records = new();

    public IReadOnlyList<(BowlerId BowlerId, BowlerSsnChange Change)> Records => [.. _records];

    public Task RecordWrittenAsync(BowlerId bowlerId, BowlerSsnChange change, CancellationToken cancellationToken)
    {
        _records.Enqueue((bowlerId, change));

        return Task.CompletedTask;
    }
}
```

##### tests/Neba.TestFactory/Legacy/LegacySsnSamples.cs (new; the samples move here from LegacyDecryptorTests)

```csharp
using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Options;

using Neba.Api.Legacy;

namespace Neba.TestFactory.Legacy;

/// <summary>
/// Legacy (Software) SSN values for tests. The passphrase and every SSN are made up; the real passphrase never goes
/// in the repo.
/// </summary>
internal static class LegacySsnSamples
{
    public const string FakePassphrase = "fake-legacy-passphrase-for-tests";

    // Made by the Software's Encrypt code in LINQPad 5 on .NET Framework 4.8.9363.0, with the fake passphrase above
    // and made-up SSNs. Do not replace them with output from Encrypt below: that would only test the decryptor
    // against itself.
    public const string NineDigits = "2Rm1YVVEhWqEp24DJPOrjxYo0ic5GuWmtn4VWRLwClRLSwTstCRifzT2qXnsfxIh";
    public const string NineDigitsPlaintext = "900123456";
    public const string Dashes = "D2TMFxn4jVylfBAG40STSYQMjKYc3frJx+0My3nxn5kvBet367H3ZSxFsDrC5KmQ";
    public const string DashesPlaintext = "900-12-3456";
    public const string OtherDigits = "qkHKD2Z88hY1kF8woMT+J/YtgLAnHrsZqUT0bxG87/FjYEpEmfELCTJuX+jGQFVa";
    public const string OtherDigitsPlaintext = "987654321";
    public const string Spaces = "XWOVIkH2Ruh4pCv+cwKH4KeDN/Sv2Aqh5krVA34mzFIDuoY86k9t3rGOUE8z7IGa";
    public const string SpacesPlaintext = "900 12 3456";
    public const string LongerThanOneBlock = "9vaBaNm9D1GShGzEw+B7EunA/cCEyIInv2bR+3kf4zq7h4Zt33PKrpglitQasGCJ0w6VNiEo/IIjIyhv6ExQqo8cZjp5GqJm8zFCbvfQ4nE=";
    public const string LongerThanOneBlockPlaintext = "made-up value longer than one AES block";

    public static LegacyDecryptor CreateDecryptor(string passphrase = FakePassphrase)
        => new(Options.Create(new LegacySettings { SsnPassphrase = passphrase }));

    /// <summary>
    /// A test-only copy of the Software's Encrypt: Base64 of a 16-byte salt, a 16-byte IV and AES-128-CBC ciphertext,
    /// keyed by PBKDF2 (SHA-1, 1,000 iterations). For values the old-code samples do not cover (8 or 10 digits,
    /// letters). The salt and IV are random, so the output differs on every call.
    /// </summary>
    public static string Encrypt(string plaintext, string passphrase = FakePassphrase)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var iv = RandomNumberGenerator.GetBytes(16);

#pragma warning disable CA5379, CA5387, S4790, S5344 // The Software's weak key derivation, copied on purpose
        var key = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(passphrase), salt, 1000, HashAlgorithmName.SHA1, 16);
#pragma warning restore CA5379, CA5387, S4790, S5344

        using var aes = Aes.Create();
        aes.Key = key;

#pragma warning disable CA5401, S5542 // CBC without authentication is the legacy format
        var cipher = aes.EncryptCbc(Encoding.UTF8.GetBytes(plaintext), iv, PaddingMode.PKCS7);
#pragma warning restore CA5401, S5542

        return Convert.ToBase64String([.. salt, .. iv, .. cipher]);
    }
}
```

##### tests/Neba.TestFactory/Legacy/LegacyBowlerSsnRowFactory.cs (new)

```csharp
using System.Globalization;

using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

internal static class LegacyBowlerSsnRowFactory
{
    public const int ValidId = LegacyBowlerRowFactory.ValidId;
    public const string ValidSsn = LegacySsnSamples.NineDigits;

    public static LegacyBowlerSsnRow Create(int? id = null, string? ssn = null)
        => new(id ?? ValidId, ssn ?? ValidSsn);

    /// <summary>A row whose SSN is blank in the Software; <see cref="Create"/> cannot give one, since null means default.</summary>
    public static LegacyBowlerSsnRow CreateBlank(int? id = null, string? blank = null)
        => new(id ?? ValidId, blank);

    // Ciphertext is not seeded: the legacy format uses a random salt and IV.
    internal static IReadOnlyCollection<LegacyBowlerSsnRow> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => new LegacyBowlerSsnRow(
            ValidId + i,
            LegacySsnSamples.Encrypt((900_000_000 + (i * 7_919)).ToString(CultureInfo.InvariantCulture))))];
    }

    public static IReadOnlyCollection<LegacyBowlerSsnRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/Legacy/LegacySoftwareBowlersTable.cs (edit `InsertAsync`)
Old:

```csharp
    public static async Task InsertAsync(
        SqlConnection connection,
        int id = LegacyBowlerRowFactory.ValidId,
        LegacySoftwareAddressRow? address = null,
        DateTime? updatedAt = null)
    {
        await using (var insert = connection.CreateCommand())
        {
            insert.CommandText = """
                INSERT INTO Bowlers (Id, FirstName, LastName, Gender, SSN, Audit_UpdatedTimestamp)
                VALUES (@Id, @FirstName, @LastName, 0, N'not-a-real-ssn', @UpdatedAt)
                """;
            insert.Parameters.AddWithValue("@Id", id);
```

New:

```csharp
    // ssn is the Software's ciphertext (LegacySsnSamples). Null leaves the column empty, as for most bowlers.
    public static async Task InsertAsync(
        SqlConnection connection,
        int id = LegacyBowlerRowFactory.ValidId,
        LegacySoftwareAddressRow? address = null,
        DateTime? updatedAt = null,
        string? ssn = null)
    {
        await using (var insert = connection.CreateCommand())
        {
            insert.CommandText = """
                INSERT INTO Bowlers (Id, FirstName, LastName, Gender, SSN, Audit_UpdatedTimestamp)
                VALUES (@Id, @FirstName, @LastName, 0, @Ssn, @UpdatedAt)
                """;
            insert.Parameters.AddWithValue("@Ssn", (object?)ssn ?? DBNull.Value);
            insert.Parameters.AddWithValue("@Id", id);
```

Nothing else reads the old `'not-a-real-ssn'` value (grepped). The grants tests only need the SSN column to exist.

##### tests/Neba.Api.Tests/Encryption/SsnLeakAssertions.cs (new)
This goes in `Neba.Api.Tests`, not TestFactory, because only `Neba.Api.Tests` references `Microsoft.Extensions.Diagnostics.Testing` (for `FakeLogRecord`). This is a change from the plan.

```csharp
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Discord;
using Neba.TestFactory.Encryption;

namespace Neba.Api.Tests.Encryption;

/// <summary>Proves text that leaves a class (logs, alerts, problems, exceptions) holds no form of an SSN.</summary>
internal static class SsnLeakAssertions
{
    /// <summary>The nine digits, the dashed and spaced forms, the Base64 hash, and every ciphertext given.</summary>
    public static IReadOnlyList<string> SecretsFor(string digits, params IEnumerable<string> ciphertexts)
        => [
            digits,
            $"{digits[..3]}-{digits[3..5]}-{digits[5..]}",
            $"{digits[..3]} {digits[3..5]} {digits[5..]}",
            TestBowlerPii.Hash(digits).Value,
            .. ciphertexts.Where(c => !string.IsNullOrEmpty(c))
        ];

    public static void ShouldHoldNone(string? text, IReadOnlyCollection<string> secrets)
    {
        foreach (var secret in secrets)
        {
            (text ?? string.Empty).ShouldNotContain(secret, Case.Sensitive, $"Text leaked a secret: {text}");
        }
    }

    public static void ShouldHoldNone(IEnumerable<FakeLogRecord> records, IReadOnlyCollection<string> secrets)
    {
        foreach (var record in records)
        {
            ShouldHoldNone(record.Message, secrets);
            ShouldHoldNone(record.Exception?.ToString(), secrets);

            foreach (var pair in record.StructuredState ?? [])
            {
                ShouldHoldNone(pair.Value, secrets);
            }

            foreach (var scope in record.Scopes)
            {
                ShouldHoldNone(scope?.ToString(), secrets);
            }
        }
    }

    public static void ShouldHoldNone(DiscordAlert? alert, IReadOnlyCollection<string> secrets)
        => ShouldHoldNone(
            alert is null ? null : alert.Title + " " + alert.Body + " " + string.Join(" ", alert.Metadata?.Values ?? []),
            secrets);
}
```

##### tests/Neba.Api.Tests/Legacy/LegacyJobClientMocks.cs (new)

```csharp
using Hangfire;
using Hangfire.Common;
using Hangfire.States;

namespace Neba.Api.Tests.Legacy;

internal static class LegacyJobClientMocks
{
    /// <summary>A strict client that accepts every job, records it, and runs <paramref name="onQueue"/> at queue time.</summary>
    public static Mock<IBackgroundJobClient> Accepting(List<Job>? queued = null, Action<Job>? onQueue = null)
    {
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        jobs
            .Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, _) =>
            {
                onQueue?.Invoke(job);
                queued?.Add(job);
            })
            .Returns("job-1");

        return jobs;
    }
}
```

---

#### 1. Permission, dashboard read-only, trigger actor filter

##### tests/Neba.Api.Tests/Contracts/Security/PermissionsTests.cs (add)

```csharp
[Fact(DisplayName = "TriggerBackgroundJobs should have the value BackgroundJobs.TriggerJobs and the name Trigger Background Jobs")]
public void TriggerBackgroundJobs_ShouldHaveExpectedValueAndName()
{
    // Arrange
    var permission = Permissions.TriggerBackgroundJobs;

    // Act
    var (value, name) = (permission.Value, permission.Name);

    // Assert
    value.ShouldBe("BackgroundJobs.TriggerJobs");
    name.ShouldBe("Trigger Background Jobs");
}

[Fact(DisplayName = "Permissions.List should contain TriggerBackgroundJobs, which gives Admin the permission")]
public void PermissionsList_ShouldContainTriggerBackgroundJobs()
// Arrange/Act: Permissions.List. Assert: ShouldContain(Permissions.TriggerBackgroundJobs).
```

##### tests/Neba.Api.Tests/Security/Infrastructure/SecurityRoleSeederTests.cs (edits are under "Edits to existing tests"; two new theories)

```csharp
[Theory(DisplayName = "SeedAsync should add the TriggerBackgroundJobs claim only to Admin and Webmaster")]
[InlineData(Roles.Admin, true, TestDisplayName = "Admin holds it")]
[InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds it")]
[InlineData(Roles.Manager, false, TestDisplayName = "Manager does not hold it")]
[InlineData(Roles.TournamentDirector, false, TestDisplayName = "Tournament Director does not hold it")]
[InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold it")]
[InlineData(Roles.Member, false, TestDisplayName = "Member does not hold it")]
public async Task SeedAsync_ShouldAddTriggerBackgroundJobsClaimOnlyToAdminAndWebmaster(string roleName, bool expectedToHold)
// Body: copy SeedAsync_ShouldAddManageAdvancementClaimOnlyToAdminAndWebmaster (line 602), checking Permissions.TriggerBackgroundJobs.Value.

[Theory(DisplayName = "SeedAsync should add the ViewBackgroundJobsDashboard claim to Admin, Webmaster, Manager and Tournament Director only")]
[InlineData(Roles.Admin, true, TestDisplayName = "Admin holds it")]
[InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds it")]
[InlineData(Roles.Manager, true, TestDisplayName = "Manager holds it")]
[InlineData(Roles.TournamentDirector, true, TestDisplayName = "Tournament Director holds it")]
[InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold it")]
[InlineData(Roles.Member, false, TestDisplayName = "Member does not hold it")]
public async Task SeedAsync_ShouldAddViewBackgroundJobsDashboardClaimToStaffRolesOnly(string roleName, bool expectedToHold)
// Body: same shape, checking Permissions.ViewBackgroundJobsDashboard.Value.
```

##### tests/Neba.Api.Tests/BackgroundJobs/HangfireApiDashboardAuthorizationFilterTests.cs (add; `[UnitTest]`, `[Component("Infrastructure.BackgroundJobs")]` as today)

```csharp
[Fact(DisplayName = "CanTrigger should return true when the user holds TriggerBackgroundJobs")]
public void CanTrigger_ShouldReturnTrue_WhenUserHasTriggerPermission()
// Arrange: principal with View and Trigger claims (authenticationType "TestAuth"). Act: CanTrigger(user). Assert: true.

[Fact(DisplayName = "CanTrigger should return false for a dashboard viewer without TriggerBackgroundJobs")]
public void CanTrigger_ShouldReturnFalse_WhenUserOnlyViews()
// Arrange: View claim only. Act/Assert: false.

[Fact(DisplayName = "CanTrigger should return false when the user is not signed in")]
public void CanTrigger_ShouldReturnFalse_WhenUserIsUnauthenticated()
// Arrange: new ClaimsPrincipal(new ClaimsIdentity()). Act/Assert: false.

[Fact(DisplayName = "Authorize should return false for a user who holds TriggerBackgroundJobs but not ViewBackgroundJobsDashboard")]
public void Authorize_ShouldReturnFalse_WhenUserHasOnlyTriggerPermission()
// Arrange: Trigger claim only. Act: Authorize(user). Assert: false.
```

##### tests/Neba.Api.Tests/BackgroundJobs/DashboardTriggerActorFilterTests.cs (new)

```csharp
using System.Security.Claims;

using Hangfire.Client;
using Hangfire.Common;
using Hangfire.InMemory;
using Hangfire.States;
using Hangfire.Storage;

using Microsoft.AspNetCore.Http;

using Neba.Api.BackgroundJobs;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.BackgroundJobs;

[UnitTest]
[Component("Infrastructure.BackgroundJobs")]
public sealed class DashboardTriggerActorFilterTests
{
    private const string UserId = "01JX0000000000000000000777";

    // Under app.Map("/background-jobs"), the dashboard sees PathBase "/background-jobs" and Path "/recurring/trigger".
    private static HttpContext Request(string pathBase, string path, bool signedIn)
    {
        var context = new DefaultHttpContext();
        context.Request.PathBase = pathBase;
        context.Request.Path = path;
        context.User = signedIn
            ? new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, UserId)], "TestAuth"))
            : new ClaimsPrincipal(new ClaimsIdentity());

        return context;
    }

    [Fact(DisplayName = "OnCreating should stamp TriggeredBy with the user id for a job created by a signed-in dashboard request")]
    public void OnCreating_ShouldStampTriggeredBy_WhenDashboardRequestIsSignedIn()
    {
        // Arrange
        var filter = new DashboardTriggerActorFilter(new HttpContextAccessor { HttpContext = Request("/background-jobs", "/recurring/trigger", signedIn: true) });
        using var scope = new TestCreatingContextScope();

        // Act
        filter.OnCreating(scope.Context);

        // Assert
        scope.Context.GetJobParameter<string>("TriggeredBy").ShouldBe(UserId);
    }

    [Fact(DisplayName = "OnCreating should not stamp TriggeredBy for a dashboard request that is not signed in")]
    public void OnCreating_ShouldNotStamp_WhenDashboardRequestIsAnonymous()
    {
        // Arrange
        var filter = new DashboardTriggerActorFilter(new HttpContextAccessor { HttpContext = Request("/background-jobs", "/recurring/trigger", signedIn: false) });
        using var scope = new TestCreatingContextScope();

        // Act
        filter.OnCreating(scope.Context);

        // Assert
        scope.Context.GetJobParameter<string>("TriggeredBy").ShouldBeNull();
    }

    [Theory(DisplayName = "OnCreating should not stamp TriggeredBy for a signed-in request outside the dashboard")]
    [InlineData("", "/legacy/bowlers/new", TestDisplayName = "A legacy endpoint")]
    [InlineData("", "/background-jobs-report", TestDisplayName = "A path that only starts with the same letters")]
    [InlineData("", "/users/reset-password", TestDisplayName = "An API endpoint that queues a job")]
    public void OnCreating_ShouldNotStamp_WhenRequestIsOutsideTheDashboard(string pathBase, string path)
    {
        // Arrange
        var filter = new DashboardTriggerActorFilter(new HttpContextAccessor { HttpContext = Request(pathBase, path, signedIn: true) });
        using var scope = new TestCreatingContextScope();

        // Act
        filter.OnCreating(scope.Context);

        // Assert
        scope.Context.GetJobParameter<string>("TriggeredBy").ShouldBeNull();
    }

    [Fact(DisplayName = "OnCreating should not stamp TriggeredBy for a job created with no request, such as by another job")]
    public void OnCreating_ShouldNotStamp_WhenThereIsNoRequest()
    {
        // Arrange
        var filter = new DashboardTriggerActorFilter(new HttpContextAccessor { HttpContext = null });
        using var scope = new TestCreatingContextScope();

        // Act
        filter.OnCreating(scope.Context);

        // Assert
        scope.Context.GetJobParameter<string>("TriggeredBy").ShouldBeNull();
    }

    // Same shape as CorrelationIdJobFilterTests' private helper.
    private sealed class TestCreatingContextScope : IDisposable
    {
        private readonly InMemoryStorage _storage = new();
        private readonly IStorageConnection _connection;

        public TestCreatingContextScope()
        {
            _connection = _storage.GetConnection();
            Context = new CreatingContext(new CreateContext(
                _storage, _connection, Job.FromExpression(() => Console.WriteLine("noop")), new EnqueuedState()));
        }

        public CreatingContext Context { get; }

        public void Dispose()
        {
            _connection.Dispose();
            _storage.Dispose();
        }
    }
}
```

Inside `app.Map("/background-jobs")`, `Request.Path` loses the prefix; the production filter checks `PathBase.Add(Path)` (see the API layer), and these tests pin that.

Add the server half of the filter to the same class. Build a `PerformingContext` and `PerformedContext` the way `CorrelationIdJobFilterTests` does, on a job whose `TriggeredBy` parameter is set:

```csharp
[Fact(DisplayName = "OnPerforming should make the TriggeredBy user the audit actor, and OnPerformed should restore the previous actor")]
public void OnPerforming_ShouldSetActor_AndOnPerformedShouldRestoreIt()
// Arrange: a job with TriggeredBy = UserId; AmbientActorContext.ActorId is null. Act: OnPerforming, read ActorId, then OnPerformed.
// Assert: ActorId was UserId during the job and is null after.

[Fact(DisplayName = "OnPerforming should leave the actor alone when the job has no TriggeredBy parameter")]
public void OnPerforming_ShouldNotSetActor_WhenParameterIsMissing()
// Arrange: a job without the parameter. Act: OnPerforming. Assert: ActorId unchanged; OnPerformed does not throw.
```

##### tests/Neba.Api.Tests/BackgroundJobs/HangfireDashboardTriggerTests.cs (new, integration)

```csharp
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;

using Hangfire;
using Hangfire.Common;
using Hangfire.Dashboard;
using Hangfire.InMemory;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Neba.Api.BackgroundJobs;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.BackgroundJobs;

// Runs the production UseBackgroundJobsDashboard, so the real IsReadOnlyFunc is under test.
// Hangfire 1.8.25's CommandDispatcher/BatchCommandDispatcher return 401 when IsReadOnly (decompiled).
[IntegrationTest]
[Component("Infrastructure.BackgroundJobs")]
public sealed class HangfireDashboardTriggerTests : IAsyncLifetime
{
    private const string RecurringJobId = "dashboard-trigger-test";
    private const string UserId = "01JX0000000000000000000777";

    private readonly InMemoryStorage _storage = new();
    private WebApplication _app = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddHttpContextAccessor();
        builder.Services
            .AddAuthentication(HeaderAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(HeaderAuthenticationHandler.SchemeName, null);

        // What AddHangfire registers, without AddHangfire: its IGlobalConfiguration factory sets Hangfire's static
        // LogProvider and JobActivator.Current when first resolved (docs/learnings/testing.md). Reading
        // GlobalConfiguration.Configuration changes nothing.
        builder.Services.AddSingleton<IGlobalConfiguration>(GlobalConfiguration.Configuration);
        builder.Services.AddSingleton<JobStorage>(_storage);
        builder.Services.AddSingleton(DashboardRoutes.Routes);
        // Its own filter list, not the global one, with the production client filter in it.
        builder.Services.AddSingleton<IRecurringJobManager>(services => new RecurringJobManager(
            _storage,
            new JobFilterCollection { new DashboardTriggerActorFilter(services.GetRequiredService<IHttpContextAccessor>()) }));

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseBackgroundJobsDashboard();
        await _app.StartAsync(TestContext.Current.CancellationToken);

        new RecurringJobManager(_storage, new JobFilterCollection())
            .AddOrUpdate(RecurringJobId, Job.FromExpression(() => Console.WriteLine("noop")), Cron.Never());
    }

    public async ValueTask DisposeAsync()
    {
        // Stopped, never disposed (docs/learnings/testing.md).
        await _app.StopAsync(TestContext.Current.CancellationToken);
        _storage.Dispose();
    }

    private HttpClient CreateClient(params Permissions[] permissions)
    {
        var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add(HeaderAuthenticationHandler.UserHeader, UserId);
        client.DefaultRequestHeaders.Add(HeaderAuthenticationHandler.PermissionsHeader, string.Join(",", permissions.Select(p => p.Value)));
        return client;
    }

    private static FormUrlEncodedContent TriggerForm()
        => new([new KeyValuePair<string, string>("jobs[]", RecurringJobId)]);

    [Fact(DisplayName = "A dashboard viewer without TriggerBackgroundJobs should be refused when triggering a recurring job, and nothing should be queued")]
    public async Task TriggerRecurringJob_ShouldReturn401AndQueueNothing_WhenViewerCannotTrigger()
    {
        // Arrange
        using var client = CreateClient(Permissions.ViewBackgroundJobsDashboard);
        using var form = TriggerForm();

        // Act
        using var response = await client.PostAsync("/background-jobs/recurring/trigger", form, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        _storage.GetMonitoringApi().EnqueuedCount("default").ShouldBe(0);
    }

    [Fact(DisplayName = "A dashboard user with TriggerBackgroundJobs should queue the job, stamped with who triggered it")]
    public async Task TriggerRecurringJob_ShouldQueueStampedJob_WhenUserCanTrigger()
    {
        // Arrange
        using var client = CreateClient(Permissions.ViewBackgroundJobsDashboard, Permissions.TriggerBackgroundJobs);
        using var form = TriggerForm();

        // Act
        using var response = await client.PostAsync("/background-jobs/recurring/trigger", form, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var jobId = _storage.GetMonitoringApi().EnqueuedJobs("default", 0, 10).ShouldHaveSingleItem().Key;
        using var connection = _storage.GetConnection();
        connection.GetJobParameter(jobId, "TriggeredBy").ShouldBe($"\"{UserId}\"");
    }

    internal sealed class HeaderAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "TestHeader";
        public const string UserHeader = "X-Test-User";
        public const string PermissionsHeader = "X-Test-Permissions";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(UserHeader, out var user))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            Claim[] claims =
            [
                new(ClaimTypes.NameIdentifier, user.ToString()),
                .. Request.Headers[PermissionsHeader].ToString()
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(permission => new Claim(Permissions.ClaimType, permission))
            ];
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));

            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
        }
    }
}
```

---

#### 2. Domain

##### tests/Neba.Api.Tests/Features/Bowlers/Domain/SsnFormatTests.cs (`[UnitTest]`, `[Component("Bowlers")]`)

```csharp
[Theory(DisplayName = "TryNormalize should return the nine digits when the value has nine digits after dashes and spaces are dropped")]
[InlineData("923456789", "923456789", TestDisplayName = "Digits only")]
[InlineData("923-45-6789", "923456789", TestDisplayName = "Dashes")]
[InlineData("923 45 6789", "923456789", TestDisplayName = "Spaces")]
[InlineData(" 923-45 6789 ", "923456789", TestDisplayName = "Mixed, with padding")]
public void TryNormalize_ShouldReturnDigits_WhenNineDigitsRemain(string raw, string expected)
// Act: TryNormalize(raw, out var digits). Assert: true, digits == expected.

[Theory(DisplayName = "TryNormalize should fail when the value is not exactly nine ASCII digits")]
[InlineData("92345678", TestDisplayName = "Eight digits")]
[InlineData("9234567890", TestDisplayName = "Ten digits")]
[InlineData("92345678A", TestDisplayName = "A letter")]
[InlineData("", TestDisplayName = "Empty")]
[InlineData("923.45.6789", TestDisplayName = "Dots")]
[InlineData("٩٢٣٤٥٦٧٨٩", TestDisplayName = "Arabic-Indic digits")]
public void TryNormalize_ShouldFail_WhenNotNineAsciiDigits(string raw)
// Act: TryNormalize. Assert: false, digits is empty or null (pin whichever the code returns).
```

`#nullable disable` null test: `TryNormalize should throw or fail when the value is null`. Pin the chosen behavior.

##### tests/Neba.Api.Tests/Features/Bowlers/Domain/BowlerSsnTests.cs (`[UnitTest]`, `[Component("Bowlers")]`)

```csharp
[Fact(DisplayName = "Create should keep the bowler id and the encrypted value")]
public void Create_ShouldKeepBowlerIdAndValue()
// Arrange: id, BowlerSsnFactory.CreateValue(). Act: BowlerSsn.Create. Assert: both properties equal the inputs.

[Fact(DisplayName = "Replace should swap the encrypted value and keep the bowler id")]
public void Replace_ShouldSwapValue()
// Arrange: Create(); new value for another SSN. Act: Replace(new). Assert: Ssn == new; BowlerId unchanged.

#nullable disable
[Fact(DisplayName = "Create should throw when the encrypted value is null")]
public void Create_ShouldThrow_WhenValueIsNull()
// Act: () => BowlerSsn.Create(BowlerId.New(), null). Assert: ShouldThrow<ArgumentNullException>() (pin it; the plan has no ErrorOr).
#nullable enable
```

---

#### 3. Mapping and migration

These tests and `SqlCaptureInterceptor` are under Database layer (`BowlerSsnConfigurationTests`, `BowlerSsnPersistenceTests`). Snapshot changes that fall in this commit are under "Edits to existing tests".

---

#### 4. Audit log and store

##### tests/Neba.Api.Tests/Auditing/BowlerSsnAuditLogTests.cs (`[UnitTest]`, `[Component("Auditing")]`)
Pass a test subclass of Audit.NET's `AuditScopeFactory` (verified: `public virtual void OnConfiguring(AuditScopeOptions)`) that sets `options.DataProvider = new InMemoryDataProvider()`. This touches no static configuration.

```csharp
[Theory(DisplayName = "RecordWrittenAsync should write one Pii:BowlerSsnWritten event naming the bowler and the change")]
[InlineData("Added", TestDisplayName = "Added")]
[InlineData("Replaced", TestDisplayName = "Replaced")]
public async Task RecordWrittenAsync_ShouldWriteOneEvent(string change)   // the enum is internal
// Act: RecordWrittenAsync(id, change). Assert: provider.GetAllEvents() has one; EventType "Pii:BowlerSsnWritten"; custom fields BowlerId and Change.

[Fact(DisplayName = "The audit event should hold no field beyond the bowler id and the change")]
public async Task RecordWrittenAsync_ShouldHoldNoValue()
// Assert: event.CustomFields keys are exactly {BowlerId, Change}; event.Target is null.
```

##### tests/Neba.Api.Tests/Features/Bowlers/Domain/BowlerSsnStoreTests.cs
Integration: `[IntegrationTest]`, `[Component("Bowlers")]`, `IClassFixture<AppDbContextFixture>`, `IAsyncLifetime` (reset in Initialize and Dispose). Factories: BowlerFactory, BowlerSsnFactory, RecordingBowlerSsnAuditLog.

```csharp
[Fact(DisplayName = "CompareAsync should return None for a bowler with no SSN on file")]
public async Task CompareAsync_ShouldReturnNone_WhenNoRow()
// Arrange: saved bowler, no row. Act: CompareAsync({id: Hash(x)}). Assert: [id] == None.

[Fact(DisplayName = "CompareAsync should return Same when the stored hash matches")]
public async Task CompareAsync_ShouldReturnSame_WhenHashMatches()
// Arrange: row for ssn A. Act: compare Hash(A). Assert: Same.

[Fact(DisplayName = "CompareAsync should return Different when the stored hash differs")]
public async Task CompareAsync_ShouldReturnDifferent_WhenHashDiffers()
// Arrange: row for A. Act: compare Hash(B). Assert: Different.

[Fact(DisplayName = "CompareAsync should answer for every bowler asked, in one call")]
public async Task CompareAsync_ShouldAnswerEveryBowler()
// Arrange: three bowlers (none / same / different). Act: one call. Assert: three matches.

[Fact(DisplayName = "FindHoldersAsync should map each stored hash to its bowler and leave unknown hashes out")]
public async Task FindHoldersAsync_ShouldMapStoredHashesOnly()
// Arrange: rows for A (bowler 1) and B (bowler 2). Act: find [A, B, C]. Assert: {A: 1, B: 2}, no C.

[Fact(DisplayName = "UpsertAsync should add a row for a bowler with none and record Added after the save")]
public async Task UpsertAsync_ShouldAddRow_AndRecordAdded()
// Act: UpsertAsync([(id, CreateValue(A))]). Assert: reload with a new context: hash == Hash(A); audit == [(id, Added)].

[Fact(DisplayName = "UpsertAsync should replace both parts of an existing row and record Replaced")]
public async Task UpsertAsync_ShouldReplaceRow_AndRecordReplaced()
// Arrange: row A. Act: upsert B with ciphertext "c2". Assert: reload: hash B, ciphertext "c2"; audit Replaced.

[Fact(DisplayName = "UpsertAsync should leave no SSN entry tracked after it saves")]
public async Task UpsertAsync_ShouldClearTracker()
// Assert: db.ChangeTracker.Entries<BowlerSsn>() is empty after the call.

[Fact(DisplayName = "UpsertAsync should throw and record no audit event when another bowler already holds the hash")]
public async Task UpsertAsync_ShouldThrowAndRecordNothing_WhenHashIsTaken()
// Arrange: bowler 1 holds A. Act: upsert (bowler 2, A). Assert: ShouldThrowAsync<UniqueConstraintException>; audit empty; exception.ToString() holds no secret (SsnLeakAssertions).

[Fact(DisplayName = "UpsertAsync should throw when another writer added this bowler's row after it loaded")]
public async Task UpsertAsync_ShouldThrow_WhenInsertRaceLoses()
// Arrange: a DbCommandInterceptor (as UpdateBowlerTests' BeforeFirstReadInterceptor) inserts the same bowler's row from a second context after the load. Act: upsert. Assert: throws; audit empty.
```

The "report a duplicate instead of throwing" test from my first draft is dropped, as settled.

---

#### 5. Import and alerts

##### tests/Neba.Api.Tests/Legacy/Bowlers/LegacyBowlerSsnImportTests.cs

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Auditing;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Legacy;

namespace Neba.Api.Tests.Legacy.Bowlers;

[IntegrationTest]
[Component("Legacy")]
public sealed class LegacyBowlerSsnImportTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const int LegacyId = 100_001;
    private const int OtherLegacyId = 100_002;
    private const string Digits = "923456789";      // shares no run with the legacy ids
    private const string OtherDigits = "934567892";

    private readonly CountingKeyWrapper _wrapper = new(TestBowlerPii.CreateKeyWrapper());
    private readonly RecordingBowlerSsnAuditLog _audit = new();
    private readonly FakeLogger<LegacyBowlerSsnImport> _logger = new();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private LegacyBowlerSsnImport CreateImport(AppDbContext db)
        => new(db, new BowlerSsnStore(db, _audit), LegacySsnSamples.CreateDecryptor(),
            TestBowlerPii.CreateHasher(), TestBowlerPii.CreateEncryptor(_wrapper), _logger);

    private async Task<BowlerId> SeedBowlerAsync(int legacyId, string? storedSsn = null)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var db = fixture.CreateDbContext();
        var bowler = BowlerFactory.Create(legacyId: legacyId);
        db.Set<Bowler>().Add(bowler);
        if (storedSsn is not null)
        {
            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowler.Id, storedSsn));
        }

        await db.SaveChangesAsync(ct);
        return bowler.Id;
    }

    private async Task<BowlerSsn?> ReadSsnAsync(BowlerId id)
    {
        await using var db = fixture.CreateDbContext();
        return await db.Set<BowlerSsn>().AsNoTracking().SingleOrDefaultAsync(s => s.BowlerId == id, TestContext.Current.CancellationToken);
    }

    private sealed class SaveCounter : SaveChangesInterceptor
    {
        private int _saves;

        public int Saves => Volatile.Read(ref _saves);

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _saves);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    [Theory(DisplayName = "ImportAsync should skip a blank SSN with no write, no problem and no vault call")]
    [InlineData(null, TestDisplayName = "Null")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Whitespace")]
    public async Task ImportAsync_ShouldSkipBlank(string? blank)
    // Arrange: seed bowler. Act: import [CreateBlank(LegacyId, blank)]. Assert: Blank == 1; no problems; no row; Wraps == 0.

    [Fact(DisplayName = "ImportAsync should save a new SSN for the matching website bowler")]
    public async Task ImportAsync_ShouldSaveNewSsn()
    // Arrange: seed; row Encrypt(Digits). Act. Assert: Added == 1; stored hash == Hash(Digits); decrypting the stored value with TestBowlerPii.CreateEncryptor() gives Digits; audit [(id, Added)].

    [Theory(DisplayName = "ImportAsync should store the hash of the nine digits whatever separators the Software holds")]
    [InlineData(LegacySsnSamples.NineDigits, TestDisplayName = "Digits only")]
    [InlineData(LegacySsnSamples.Dashes, TestDisplayName = "Dashes")]
    [InlineData(LegacySsnSamples.Spaces, TestDisplayName = "Spaces")]
    public async Task ImportAsync_ShouldNormalize(string softwareValue)
    // Assert: stored hash == Hash("900123456") for all three old-code samples.

    [Fact(DisplayName = "ImportAsync should write nothing, wrap nothing and audit nothing when the SSN is unchanged")]
    public async Task ImportAsync_ShouldDoNothing_WhenUnchanged()
    // Arrange: seed with storedSsn Digits; row Encrypt(Digits). Assert: Unchanged == 1; Wraps == 0; Unwraps == 0; audit empty; stored ciphertext still BowlerSsnFactory.ValidCiphertext.

    [Fact(DisplayName = "ImportAsync should replace a changed SSN and write one audit event")]
    public async Task ImportAsync_ShouldReplace_WhenChanged()
    // Arrange: stored OtherDigits; row Digits. Assert: Replaced == 1; hash == Hash(Digits); audit [(id, Replaced)]; Wraps == 1.

    [Theory(DisplayName = "ImportAsync should report a value that will not decrypt as Undecryptable, logging only the id and exception type")]
    [InlineData("not base64!", "FormatException", TestDisplayName = "Not Base64")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=", "CryptographicException", TestDisplayName = "Too short")]
    public async Task ImportAsync_ShouldReportUndecryptable_AndLogIdAndTypeOnly(string softwareValue, string exceptionType)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = await SeedBowlerAsync(LegacyId);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).ImportAsync([LegacyBowlerSsnRowFactory.Create(LegacyId, softwareValue)], dryRun: false, ct);

        // Assert
        var problem = result.Problems.ShouldHaveSingleItem();
        problem.Key.ShouldBe(LegacyBowlerSsnProblem.Undecryptable);
        problem.Value.ShouldBe([LegacyId]);
        (await ReadSsnAsync(bowlerId)).ShouldBeNull();
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem(r => r.Level == LogLevel.Warning);
        record.Exception.ShouldBeNull();
        record.Message.ShouldContain(LegacyId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        record.Message.ShouldContain(exceptionType);
    }
    // ShouldHaveSingleItem(predicate) is not a Shouldly overload: write .Where(...).ShouldHaveSingleItem().

    [Theory(DisplayName = "ImportAsync should report a value that decrypts to anything but nine digits as NotNineDigits")]
    [InlineData("92345678", TestDisplayName = "Eight digits")]
    [InlineData("9234567890", TestDisplayName = "Ten digits")]
    [InlineData("92345678A", TestDisplayName = "A letter")]
    public async Task ImportAsync_ShouldReportNotNineDigits(string plaintext)
    // Arrange: row LegacySsnSamples.Encrypt(plaintext) (test-only encryptor). Assert: one problem NotNineDigits by id; no row; Wraps == 0.

    [Fact(DisplayName = "ImportAsync should report a long non-digit value from the old code as NotNineDigits")]
    public async Task ImportAsync_ShouldReportNotNineDigits_ForOldCodeSample()
    // Arrange: row LegacySsnSamples.LongerThanOneBlock. Assert: NotNineDigits.

    [Fact(DisplayName = "ImportAsync should report an SSN another bowler holds as a duplicate naming the holder, and leave the holder's row alone")]
    public async Task ImportAsync_ShouldReportDuplicate_WhenAnotherBowlerHoldsIt()
    // Arrange: bowler A (OtherLegacyId) stored Digits; bowler B (LegacyId) none; row B Digits. Assert: problem (LegacyId, Duplicate, Holder OtherLegacyId); B no row; A unchanged.

    [Theory(DisplayName = "ImportAsync should store none and report both rows when two rows in one batch share an SSN no bowler holds, in either order")]
    [InlineData(false, TestDisplayName = "Given order")]
    [InlineData(true, TestDisplayName = "Reversed order")]
    public async Task ImportAsync_ShouldStoreNoneAndReportAll_WhenRowsInOneBatchShareAnUnheldSsn(bool reversed)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var first = await SeedBowlerAsync(LegacyId);
        var second = await SeedBowlerAsync(OtherLegacyId);
        LegacyBowlerSsnRow[] rows =
        [
            LegacyBowlerSsnRowFactory.Create(LegacyId, LegacySsnSamples.Encrypt(Digits)),
            LegacyBowlerSsnRowFactory.Create(OtherLegacyId, LegacySsnSamples.Encrypt("923-45-6789"))
        ];
        if (reversed)
        {
            Array.Reverse(rows);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).ImportAsync(rows, dryRun: false, ct);

        // Assert
        result.Problems.ShouldHaveSingleItem().Key.ShouldBe(LegacyBowlerSsnProblem.DuplicateOfAnotherBowler);
        result.Problems[LegacyBowlerSsnProblem.DuplicateOfAnotherBowler].ShouldBe([LegacyId, OtherLegacyId], ignoreOrder: true);
        (await ReadSsnAsync(first)).ShouldBeNull();
        (await ReadSsnAsync(second)).ShouldBeNull();
        _wrapper.Wraps.ShouldBe(0);
        _audit.Records.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ImportAsync should let the bowler who already holds an SSN keep it and report the other row in the same batch")]
    public async Task ImportAsync_ShouldKeepHolder_WhenOneRowInBatchAlreadyHoldsIt()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var holder = await SeedBowlerAsync(LegacyId, storedSsn: Digits);
        var other = await SeedBowlerAsync(OtherLegacyId);
        LegacyBowlerSsnRow[] rows =
        [
            LegacyBowlerSsnRowFactory.Create(OtherLegacyId, LegacySsnSamples.Encrypt(Digits)),
            LegacyBowlerSsnRowFactory.Create(LegacyId, LegacySsnSamples.Encrypt(Digits))
        ];
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).ImportAsync(rows, dryRun: false, ct);

        // Assert
        result.Problems.ShouldHaveSingleItem().Key.ShouldBe(LegacyBowlerSsnProblem.DuplicateOfAnotherBowler);
        result.Problems[LegacyBowlerSsnProblem.DuplicateOfAnotherBowler].ShouldBe([OtherLegacyId]);
        result.Duplicates.ShouldHaveSingleItem().ShouldBe(new LegacyBowlerSsnDuplicate(OtherLegacyId, LegacyId));
        result.Unchanged.ShouldBe(1);
        (await ReadSsnAsync(holder)).ShouldNotBeNull().Ssn.Hash.ShouldBe(TestBowlerPii.Hash(Digits).Value);
        (await ReadSsnAsync(other)).ShouldBeNull();
    }

    [Fact(DisplayName = "ImportAsync should report a legacy id with no website bowler as NoWebsiteBowler")]
    public async Task ImportAsync_ShouldReportNoWebsiteBowler()
    // Arrange: no seed. Assert: one problem NoWebsiteBowler; zero rows in the set; Wraps == 0.

    [Fact(DisplayName = "ImportAsync should save the good rows when one row is bad")]
    public async Task ImportAsync_ShouldSaveRest_WhenOneRowIsBad()
    // Arrange: three bowlers; rows good, "not base64!", good. Assert: Added == 2; one Undecryptable.

    [Fact(DisplayName = "ImportAsync should save 120 SSNs in three saves of up to 50")]
    public async Task ImportAsync_ShouldSaveInChunksOf50()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Set<Bowler>().AddRange(Enumerable.Range(1, 120).Select(i => BowlerFactory.Create(legacyId: i)));
            await seed.SaveChangesAsync(ct);
        }

        var rows = Enumerable.Range(1, 120)
            .Select(i => LegacyBowlerSsnRowFactory.Create(i, LegacySsnSamples.Encrypt($"9{i:D8}")))
            .ToList();
        var counter = new SaveCounter();
        await using var db = fixture.CreateDbContext(counter);

        // Act
        var result = await CreateImport(db).ImportAsync(rows, dryRun: false, ct);

        // Assert
        result.Added.ShouldBe(120);
        counter.Saves.ShouldBe(3);
        _wrapper.Wraps.ShouldBe(120);
        _audit.Records.Count.ShouldBe(120);
        await using var reading = fixture.CreateDbContext();
        (await reading.Set<BowlerSsn>().CountAsync(ct)).ShouldBe(120);
    }

    [Fact(DisplayName = "A dry run should report what it would do and write, wrap and audit nothing")]
    public async Task ImportAsync_ShouldWriteNothing_WhenDryRun()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var fresh = await SeedBowlerAsync(LegacyId);
        var changed = await SeedBowlerAsync(OtherLegacyId, storedSsn: OtherDigits);
        await SeedBowlerAsync(100_003);
        LegacyBowlerSsnRow[] rows =
        [
            LegacyBowlerSsnRowFactory.Create(LegacyId, LegacySsnSamples.Encrypt(Digits)),
            LegacyBowlerSsnRowFactory.Create(OtherLegacyId, LegacySsnSamples.Encrypt("945678923")),
            LegacyBowlerSsnRowFactory.Create(100_003, LegacySsnSamples.Encrypt("92345678"))
        ];
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).ImportAsync(rows, dryRun: true, ct);

        // Assert
        result.Added.ShouldBe(1);
        result.Replaced.ShouldBe(1);
        result.Problems.ShouldHaveSingleItem().Key.ShouldBe(LegacyBowlerSsnProblem.NotNineDigits);
        (await ReadSsnAsync(fresh)).ShouldBeNull();
        (await ReadSsnAsync(changed)).ShouldNotBeNull().Ssn.Hash.ShouldBe(TestBowlerPii.Hash(OtherDigits).Value);
        _wrapper.Wraps.ShouldBe(0);
        _audit.Records.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ImportAsync should never unwrap, since it compares by hash and never decrypts a stored value")]
    public async Task ImportAsync_ShouldNeverUnwrap()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedBowlerAsync(LegacyId);
        await SeedBowlerAsync(OtherLegacyId, storedSsn: OtherDigits);
        await SeedBowlerAsync(100_003, storedSsn: "945678923");
        LegacyBowlerSsnRow[] rows =
        [
            LegacyBowlerSsnRowFactory.Create(LegacyId, LegacySsnSamples.Encrypt(Digits)),        // new
            LegacyBowlerSsnRowFactory.Create(OtherLegacyId, LegacySsnSamples.Encrypt("956789234")), // changed
            LegacyBowlerSsnRowFactory.Create(100_003, LegacySsnSamples.Encrypt("945678923"))      // unchanged
        ];
        await using var db = fixture.CreateDbContext();

        // Act
        await CreateImport(db).ImportAsync(rows, dryRun: false, ct);

        // Assert
        _wrapper.Unwraps.ShouldBe(0);
        _wrapper.Wraps.ShouldBe(2);
    }

    [Fact(DisplayName = "ImportAsync should still import a deceased bowler's SSN")]
    public async Task ImportAsync_ShouldImport_WhenBowlerIsDeceased()
    // Arrange: BowlerFactory.Create(legacyId, isDeceased: true). Assert: Added == 1.

    [Fact(DisplayName = "ImportAsync should count read, blank, unchanged, added and replaced rows")]
    public async Task ImportAsync_ShouldCountEveryOutcome()
    // Arrange: one of each, plus one problem. Assert: each count and Read == total.

    [Fact(DisplayName = "No log, problem, alert or audit record should hold the SSN, its ciphertexts or its hash")]
    public async Task ImportAsync_ShouldLeakNoSecret()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var written = await SeedBowlerAsync(LegacyId);
        await SeedBowlerAsync(OtherLegacyId, storedSsn: OtherDigits);   // holder for the duplicate
        await SeedBowlerAsync(100_003);
        var writtenCipher = LegacySsnSamples.Encrypt(Digits);
        var duplicateCipher = LegacySsnSamples.Encrypt(OtherDigits);
        var badCipher = LegacySsnSamples.Encrypt("92345678");
        LegacyBowlerSsnRow[] rows =
        [
            LegacyBowlerSsnRowFactory.Create(LegacyId, writtenCipher),
            LegacyBowlerSsnRowFactory.Create(100_003, duplicateCipher),
            LegacyBowlerSsnRowFactory.Create(100_004, badCipher)      // no website bowler
        ];
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).ImportAsync(rows, dryRun: false, ct);

        // Assert
        var stored = (await ReadSsnAsync(written)).ShouldNotBeNull();
        IReadOnlyCollection<string> secrets =
        [
            .. SsnLeakAssertions.SecretsFor(Digits, writtenCipher, stored.Ssn.Value),
            .. SsnLeakAssertions.SecretsFor(OtherDigits, duplicateCipher),
            .. SsnLeakAssertions.SecretsFor("923456780", badCipher)    // ciphertext only; the digits are not a real hash input
        ];
        SsnLeakAssertions.ShouldHoldNone(_logger.Collector.GetSnapshot(), secrets);
        SsnLeakAssertions.ShouldHoldNone(string.Join(" ", result.Duplicates.Select(d => d.ToString())), secrets);
        SsnLeakAssertions.ShouldHoldNone(result.ToString(), secrets);
        SsnLeakAssertions.ShouldHoldNone(LegacyBowlerSsnAlerts.Create(result), secrets);
        SsnLeakAssertions.ShouldHoldNone(string.Join(" ", _audit.Records.Select(r => r.ToString())), secrets);
        _logger.Collector.GetSnapshot().ShouldAllBe(r => r.Exception == null);
    }
}
```

The audit record's shape is value-free by signature, `(BowlerId, BowlerSsnChange)`. The audit log tests above pin what the real log writes.

##### tests/Neba.Api.Tests/Legacy/Bowlers/LegacyBowlerSsnAlertsTests.cs (`[UnitTest]`, `[Component("Legacy")]`)

```csharp
[Fact(DisplayName = "Create should return no alert when the import has no problems")]
public void Create_ShouldReturnNull_WhenClean()
// Act: Create(result with no problems, DryRun false). Assert: null.

[Fact(DisplayName = "Create should give one field per reason, listing legacy ids, with the holder named for duplicates")]
public void Create_ShouldGroupByReason()
// Arrange: two Undecryptable, one Duplicate (holder 7), one NoWebsiteBowler. Assert: Metadata keys match the reasons; duplicate entry reads "id (matches 7)".

[Fact(DisplayName = "Create should say the website kept what it had and ask staff to fix the Software")]
public void Create_ShouldTellStaffWhatToDo()
// Assert: Body contains both points (pin the exact wording once written).

[Fact(DisplayName = "Create should say so in the title for a dry run")]
public void Create_ShouldMarkDryRun()
// Assert: Title contains "dry run" (case-insensitive) when result.DryRun is true, and not when false.
```

##### tests/Neba.Api.Tests/Legacy/LegacyDecryptorTests.cs (edit: use the moved samples)
- `CreateSut(string passphrase = FakePassphrase)` becomes `=> LegacySsnSamples.CreateDecryptor(passphrase)`, with the default `LegacySsnSamples.FakePassphrase`. Delete the private `FakePassphrase` constant.
- In the five `InlineData` rows, replace the cipher literals with `LegacySsnSamples.NineDigits`, `.Dashes`, `.OtherDigits`, `.Spaces` and `.LongerThanOneBlock`, and the expected values with the matching `*Plaintext` constants.
- `Decrypt_ShouldThrow_WhenPassphraseIsWrong` uses `LegacySsnSamples.NineDigits`.
- Keep the "do not replace with newer code" comment in `LegacySsnSamples`.

---

#### 6. Per-bowler SSN job and queueing it

##### tests/Neba.Api.Tests/Legacy/Bowlers/BowlerSsnSyncJobTests.cs
Integration: `[IntegrationTest]`, `[Component("Legacy")]`, `[Collection(nameof(LegacyDatabasesTestScope))]`, `(AppDbContextFixture fixture, LegacySqlServerFixture legacyFixture)`, `IAsyncLifetime`. The legacy schema is `LegacySoftwareBowlersTable.CreateAsync`, through `legacyFixture.GetOrCreateDatabaseAsync(nameof(BowlerSsnSyncJobTests), LegacySoftwareBowlersTable.CreateAsync)`.

```csharp
[Fact(DisplayName = "SyncAsync should read the Software SSN and save it for the matching website bowler")]
public async Task SyncAsync_ShouldSaveSsn()
// Arrange: LegacySoftwareBowlersTable.InsertAsync(conn, LegacyId, ssn: Encrypt(Digits)); seed website bowler. Act: SyncAsync(LegacyId). Assert: stored hash == Hash(Digits).

[Fact(DisplayName = "SyncAsync should log a warning and write nothing when the legacy id is not in the Software")]
public async Task SyncAsync_ShouldWarn_WhenRowMissing()
// Assert: one Warning naming the id; no rows; strict notifier with no setup (not called).

[Fact(DisplayName = "SyncAsync should send one alert naming only the legacy id and reason when the SSN is bad")]
public async Task SyncAsync_ShouldAlert_WhenSsnIsBad()
// Arrange: ssn Encrypt("92345678"); CapturingNotifier (copy NewBowlerTests line 391). Assert: one alert; SsnLeakAssertions.ShouldHoldNone(alert, secrets); alert text contains the id.

[Fact(DisplayName = "SyncAsync should throw when Key Vault is unavailable, save nothing, and the exception should hold no SSN")]
public async Task SyncAsync_ShouldThrowWithoutSecret_WhenVaultIsDown()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    var cipher = LegacySsnSamples.Encrypt(Digits);
    await LegacySoftwareBowlersTable.InsertAsync(_legacyConnection, LegacyId, ssn: cipher);
    var bowlerId = await SeedBowlerAsync(LegacyId);
    var job = CreateJob(encryptor: TestBowlerPii.CreateUnavailableEncryptor());

    // Act
    var act = () => job.SyncAsync(LegacyId, ct);

    // Assert
    var exception = await act.ShouldThrowAsync<InvalidOperationException>();
    SsnLeakAssertions.ShouldHoldNone(exception.ToString(), SsnLeakAssertions.SecretsFor(Digits, cipher));
    (await ReadSsnAsync(bowlerId)).ShouldBeNull();
}

[Fact(DisplayName = "BowlerSsnSyncJob should round-trip through Hangfire's invocation data with only the int argument")]
public void BowlerSsnSyncJob_ShouldRoundTripThroughHangfire()
{
    // Arrange
    var job = Hangfire.Common.Job.FromExpression<BowlerSsnSyncJob>(j => j.SyncAsync(LegacyId, CancellationToken.None));

    // Act
    var data = Hangfire.Storage.InvocationData.SerializeJob(job);
    var back = data.DeserializeJob();

    // Assert
    back.Type.ShouldBe(typeof(BowlerSsnSyncJob));
    back.Method.Name.ShouldBe(nameof(BowlerSsnSyncJob.SyncAsync));
    back.Args[0].ShouldBe(LegacyId);
    data.Arguments.ShouldNotContain("Ssn", Case.Insensitive);
}
```

The serialization test needs no database. Put it in a separate `[UnitTest]` class in the same file (`BowlerSsnSyncJobSerializationTests`) so it does not wait on the fixtures. `InvocationData.SerializeJob` and `DeserializeJob` are verified public.

##### tests/Neba.Api.Tests/Legacy/Bowlers/NewBowlerTests.cs (`NewBowlerSyncJobTests`: helper edit, new tests)

```csharp
[Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob with the legacy id only after the bowler is saved")]
public async Task SyncAsync_ShouldQueueSsnJobAfterSave_WhenBowlerIsCreated()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    await InsertLegacyBowlerAsync(1);
    var savedAtQueueTime = new List<bool>();
    var queued = new List<Job>();
    var jobs = LegacyJobClientMocks.Accepting(queued, _ =>
    {
        using var check = fixture.CreateDbContext();
        savedAtQueueTime.Add(check.Set<Bowler>().Any(b => b.LegacyId == 1));
    });
    var job = CreateJob(jobs: jobs);

    // Act
    await job.SyncAsync(1, ct);

    // Assert
    var ssnJob = queued.ShouldHaveSingleItem();
    ssnJob.Type.ShouldBe(typeof(BowlerSsnSyncJob));
    ssnJob.Method.Name.ShouldBe(nameof(BowlerSsnSyncJob.SyncAsync));
    ssnJob.Args[0].ShouldBe(1);
    savedAtQueueTime.ShouldBe([true]);
}

[Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob when the bowler was already synced")]
public async Task SyncAsync_ShouldQueueSsnJob_WhenAlreadySynced()
// Arrange: seed website bowler legacyId 1 and the legacy row; capture queued. Act. Assert: one BowlerSsnSyncJob with arg 1.

[Fact(DisplayName = "SyncAsync should not queue the SSN job when the legacy id is not found")]
public async Task SyncAsync_ShouldNotQueue_WhenRowMissing()
// Arrange: jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict). Act: SyncAsync(999). Assert: jobs.Invocations.ShouldBeEmpty().

[Fact(DisplayName = "SyncAsync should not queue the SSN job when the bowler cannot be created")]
public async Task SyncAsync_ShouldNotQueue_WhenNameIsInvalid()
// Arrange: legacy row with blank first name (as the existing invalid-name test); strict jobs. Assert: no invocations.

[Fact(DisplayName = "SyncAsync should not queue the SSN job when the bowler save throws")]
public async Task SyncAsync_ShouldNotQueue_WhenSaveThrows()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    await InsertLegacyBowlerAsync(1);
    var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
    await using var failing = fixture.CreateDbContext(new ThrowingSaveInterceptor());
    var job = CreateJob(jobs: jobs, dbContext: failing);

    // Act
    var act = () => job.SyncAsync(1, ct);

    // Assert
    await act.ShouldThrowAsync<DbUpdateException>();
    jobs.Invocations.ShouldBeEmpty();
}

private sealed class ThrowingSaveInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        => throw new DbUpdateException("Save refused (test).");
}
```

`ThrowingSaveInterceptor` lives in `LegacyJobClientMocks.cs`, since both the New Bowler and Update Bowler tests use it.

##### tests/Neba.Api.Tests/Legacy/Bowlers/UpdateBowlerTests.cs (`UpdateBowlerSyncJobTests`: helper edit, new tests)

```csharp
[Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob after saving a changed bowler")]
public async Task SyncAsync_ShouldQueueSsnJobAfterSave_WhenBowlerChanged()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    await SeedExistingBowlerAsync(1, name: NameFactory.Create(lastName: "Jones"));
    await InsertLegacyBowlerAsync(1, lastName: "Smith");
    var lastNameAtQueueTime = new List<string>();
    var queued = new List<Job>();
    var jobs = LegacyJobClientMocks.Accepting(queued, _ =>
    {
        using var check = fixture.CreateDbContext();
        lastNameAtQueueTime.Add(check.Set<Bowler>().AsNoTracking().Single(b => b.LegacyId == 1).Name.LastName);
    });

    // Act
    await CreateJob(jobs: jobs).SyncAsync(1, ct);

    // Assert
    var ssnJob = queued.ShouldHaveSingleItem();
    ssnJob.Type.ShouldBe(typeof(BowlerSsnSyncJob));
    ssnJob.Args[0].ShouldBe(1);
    lastNameAtQueueTime.ShouldBe(["Smith"]);
}

[Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob when nothing on the bowler changed, since only the SSN may have")]
public async Task SyncAsync_ShouldQueueSsnJob_WhenUnchanged()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    await SeedExistingBowlerAsync(1);
    await InsertLegacyBowlerAsync(1);
    await CreateJob().SyncAsync(1, ct);       // first run brings the bowler level with the Software
    _dbContext.ChangeTracker.Clear();
    var queued = new List<Job>();

    // Act
    await CreateJob(jobs: LegacyJobClientMocks.Accepting(queued)).SyncAsync(1, ct);

    // Assert
    queued.ShouldHaveSingleItem().Type.ShouldBe(typeof(BowlerSsnSyncJob));
}

[Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob after creating a bowler the website did not have")]
public async Task SyncAsync_ShouldQueueSsnJob_WhenFallbackCreates()
// Arrange: legacy row only; capture with a DB check as above. Assert: one job; the bowler existed at queue time.

[Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob when the legacy name is rejected but the website has the bowler")]
public async Task SyncAsync_ShouldQueueSsnJob_WhenNameRejected()
// Arrange: existing bowler; legacy row with blank first name. Assert: one job.

[Fact(DisplayName = "SyncAsync should not queue the SSN job when the legacy id is not found")]
public async Task SyncAsync_ShouldNotQueue_WhenRowMissing()
// Strict jobs, no setup. Assert: no invocations.

[Fact(DisplayName = "SyncAsync should not queue the SSN job when the save throws")]
public async Task SyncAsync_ShouldNotQueue_WhenSaveThrows()
// Same ThrowingSaveInterceptor pattern. The existing SaveUpdateAsync catch rethrows, so assert throw plus no invocations.
```

##### tests/Neba.Api.Tests/Legacy/BowlerMemberships/BowlerMembershipTests.cs (`BowlerMembershipSyncJobTests`: helper edit, new tests)

```csharp
[Fact(DisplayName = "UpsertAsync should queue BowlerSsnSyncJob after it creates and saves a missing bowler")]
public async Task UpsertAsync_ShouldQueueSsnJobAfterSave_WhenItCreatesTheBowler()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    await InsertLegacyBowlerAsync(1);
    await InsertLegacyMembershipAsync(10, bowlerId: 1);
    var savedAtQueueTime = new List<bool>();
    var queued = new List<Job>();
    var jobs = LegacyJobClientMocks.Accepting(queued, _ =>
    {
        using var check = fixture.CreateDbContext();
        savedAtQueueTime.Add(check.Set<Bowler>().Any(b => b.LegacyId == 1));
    });

    // Act
    await CreateJob(jobs: jobs).UpsertAsync(10, ct);

    // Assert
    var ssnJob = queued.ShouldHaveSingleItem();
    ssnJob.Type.ShouldBe(typeof(BowlerSsnSyncJob));
    ssnJob.Args[0].ShouldBe(1);
    savedAtQueueTime.ShouldBe([true]);
}

[Fact(DisplayName = "UpsertAsync should not queue the SSN job when the bowler already exists")]
public async Task UpsertAsync_ShouldNotQueue_WhenBowlerExists()
// Arrange: SeedWebsiteBowlerAsync(1); strict jobs, no setup. Assert: no invocations.
```

Checked: `BowlerMembershipSyncJob.UpsertAsync` returns without saving when the outcome is `Unchanged`, but a bowler it has just created holds no memberships, so `Apply` can only return `Created` or `Failed` for it. Every created bowler is saved before the job is queued.

##### tests/Neba.Api.Tests/Legacy/Sync/BowlerMembershipWeeklySyncTests.cs (`BowlerMembershipWeeklySyncJobTests`: helper edit, new test)

```csharp
[Fact(DisplayName = "SyncAsync should queue BowlerSsnSyncJob for each bowler it creates, after the save")]
public async Task SyncAsync_ShouldQueueSsnJobPerCreatedBowler()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    await InsertLegacyBowlerAsync(1);
    await InsertLegacyBowlerAsync(2);
    await InsertLegacyMembershipAsync(10, Since.AddDays(1), bowlerId: 1);
    await InsertLegacyMembershipAsync(11, Since.AddDays(1), bowlerId: 2);
    var savedAtQueueTime = new List<bool>();
    var queued = new List<Job>();
    var jobs = LegacyJobClientMocks.Accepting(queued, job =>
    {
        using var check = fixture.CreateDbContext();
        var legacyId = (int)job.Args[0]!;
        savedAtQueueTime.Add(check.Set<Bowler>().Any(b => b.LegacyId == legacyId));
    });

    // Act
    await CreateJob(jobs: jobs).SyncAsync(Since, ct);

    // Assert
    queued.ShouldAllBe(j => j.Type == typeof(BowlerSsnSyncJob));
    queued.Select(j => (int)j.Args[0]!).ShouldBe([1, 2], ignoreOrder: true);
    savedAtQueueTime.ShouldAllBe(saved => saved);
}
// Plus: "SyncAsync should not queue the SSN job for a bowler that already exists" (seed both; strict jobs; no invocations).
```

---

#### 7. Weekly SSN job

##### tests/Neba.Api.Tests/Legacy/Sync/BowlerSsnWeeklySyncJobTests.cs
Integration: both fixtures, `[Collection(nameof(LegacyDatabasesTestScope))]`, `LegacySoftwareBowlersTable` schema with the `updatedAt` and `ssn` parameters.

```csharp
[Fact(DisplayName = "SyncAsync should read only rows updated at or after the since value")]
public async Task SyncAsync_ShouldReadWindowOnly()
// Arrange: rows at since-1s, since, since+1d, each with an SSN; three website bowlers. Assert: two rows saved, the first not.

[Fact(DisplayName = "SyncAsync should skip rows with no SSN")]
public async Task SyncAsync_ShouldSkipNullSsn()
// Arrange: row with ssn null in the window. Assert: no row; no alert.

[Fact(DisplayName = "SyncAsync should send one alert grouping problems by reason, with legacy ids only")]
public async Task SyncAsync_ShouldSendOneAlert()
// Arrange: one bad, one undecryptable, one good. Assert: one alert; leak check on it.

[Fact(DisplayName = "SyncAsync should send no alert when there are no problems")]
public async Task SyncAsync_ShouldNotAlert_WhenClean()
// Strict notifier, no setup.

[Fact(DisplayName = "A second run should write nothing and make no wrap calls")]
public async Task SyncAsync_ShouldBeIdempotent()
// Run twice with one CountingKeyWrapper; Wraps after the second run == Wraps after the first; audit count unchanged.
```

##### tests/Neba.Api.Tests/Legacy/Sync/WeeklyLegacySyncTests.cs (add to `WeeklyLegacySyncJobTests`)

```csharp
[Fact(DisplayName = "RunAsync should schedule the SSN step 30 minutes later with the same since value")]
public async Task RunAsync_ShouldScheduleSsnStep()
// Copy BowlerMembershipWeeklySyncScheduleTests: capture (Job, IState); the BowlerSsnWeeklySyncJob entry has Args[0] == now - 8 days; ScheduledState delay is over 29 min and at most StartDelay; StartDelay == 30 min.
```

---

#### 8. Backfill job and registration

##### tests/Neba.Api.Tests/Legacy/Bowlers/BowlerSsnBackfillJobTests.cs (integration, both fixtures)

```csharp
[Fact(DisplayName = "RunAsync with dryRun should report problems by legacy id and write nothing")]
public async Task RunAsync_ShouldWriteNothing_WhenDryRun()
// Arrange: three Software rows (good, bad, no website bowler). Assert: no rows; Wraps == 0; one alert whose title marks the dry run.

[Fact(DisplayName = "RunAsync should save every valid Software SSN")]
public async Task RunAsync_ShouldSaveAllValid()
// Arrange: 3 good, 1 bad. Assert: 3 rows.

[Fact(DisplayName = "A second run should write nothing and make no wrap calls")]
public async Task RunAsync_ShouldMakeNoVaultCalls_WhenRerun()
// Run twice with one CountingKeyWrapper; Wraps after the second run equal Wraps after the first; Unwraps == 0.

[Fact(DisplayName = "The report should hold legacy ids and counts only")]
public async Task RunAsync_ShouldReportIdsAndCountsOnly()
// FakeLogger + CapturingNotifier; SsnLeakAssertions over logs and alert.

[Fact(DisplayName = "RunAsync should read every row with an SSN, whatever its update time")]
public async Task RunAsync_ShouldIgnoreUpdateTime()
// Arrange: a row updated years ago. Assert: saved.
```

`DashboardTriggerActorFilter.OnPerforming` sets the actor before `RunAsync` runs (tested in `DashboardTriggerActorFilterTests`); the backfill keeps an actor already set and otherwise uses `BowlerSsnBackfillJob.FallbackActorId`. Two tests, through a `RecordingBowlerSsnAuditLog` variant that reads `AmbientActorContext.ActorId` at audit time: `RunAsync should keep the actor already set` (call `AmbientActorContext.SetActor("user-1")` before `RunAsync`, dispose after) and `RunAsync should audit as ssn-backfill when no actor is set`. `AmbientActorContext` is AsyncLocal, not process-wide, so this is safe.

##### tests/Neba.Api.Tests/Legacy/LegacyConfigurationTests.cs (add)

```csharp
[Fact(DisplayName = "UseLegacySsnBackfillJobs should register the dry-run and real backfill jobs, neither firing on its own")]
public void UseLegacySsnBackfillJobs_ShouldRegisterBothNeverFiring()
// Copy the UseLegacyWeeklySync test (line 260), capturing every AddOrUpdate into a list. Assert: two entries; ids legacy-ssn-backfill-dry-run and legacy-ssn-backfill; cron == Cron.Never(); Job.Type BowlerSsnBackfillJob; Args[0] true and false.

[Fact(DisplayName = "UseLegacySsnBackfillJobs should remove both backfill jobs when the connection string is blank")]
public void UseLegacySsnBackfillJobs_ShouldRemoveBoth_WhenNoConnectionString()
// Strict manager with RemoveIfExists set up for both ids. Assert: two RemoveIfExists invocations, no AddOrUpdate.
```

---

#### 9. Encryption self-check

##### tests/Neba.Api.Tests/Encryption/EncryptionSelfCheckJobHandlerTests.cs (`[UnitTest]`, `[Component("Encryption")]`)

```csharp
private static EncryptionSelfCheckJobHandler CreateSut(
    IEncryptor<BowlerPii>? bowlerPii = null,
    IEncryptor<AuthenticatorSecrets>? authenticator = null,
    FakeLogger<EncryptionSelfCheckJobHandler>? logger = null)
    => new(
        bowlerPii ?? TestBowlerPii.CreateEncryptor(), TestBowlerPii.CreateHasher(),
        authenticator ?? TestAuthenticatorSecrets.CreateEncryptor(), TestAuthenticatorSecrets.CreateHasher(),
        logger ?? new FakeLogger<EncryptionSelfCheckJobHandler>());

[Fact(DisplayName = "ExecuteAsync should pass and log a pass for each key when every key works")]
public async Task ExecuteAsync_ShouldLogPassPerKey_WhenKeysWork()
// Assert: no throw; two Information records, one naming "BowlerPii" and one "AuthenticatorSecrets".

[Fact(DisplayName = "ExecuteAsync should log a failing key by name, still check the others, then throw")]
public async Task ExecuteAsync_ShouldCheckAllThenThrow_WhenOneKeyFails()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    var logger = new FakeLogger<EncryptionSelfCheckJobHandler>();
    var failing = new RecordingEncryptor<BowlerPii>(TestBowlerPii.CreateUnavailableEncryptor());
    var working = new RecordingEncryptor<AuthenticatorSecrets>(TestAuthenticatorSecrets.CreateEncryptor());
    var sut = CreateSut(failing, working, logger);

    // Act
    var act = () => sut.ExecuteAsync(new EncryptionSelfCheckJob(), ct);

    // Assert
    await act.ShouldThrowAsync<InvalidOperationException>();       // the handler throws InvalidOperationException after checking every key
    var records = logger.Collector.GetSnapshot();
    records.ShouldContain(r => r.Level == LogLevel.Error && r.Message.Contains(BowlerPii.Name, StringComparison.Ordinal));
    records.ShouldContain(r => r.Level == LogLevel.Information && r.Message.Contains(AuthenticatorSecrets.Name, StringComparison.Ordinal));
    working.Plaintexts.ShouldNotBeEmpty();                           // the second key was still checked
    IReadOnlyCollection<string> madeUp = [.. failing.Plaintexts, .. working.Plaintexts];
    foreach (var record in records)
    {
        foreach (var value in madeUp)
        {
            record.Message.ShouldNotContain(value);
            (record.Exception?.ToString() ?? string.Empty).ShouldNotContain(value);
        }
    }
}

[Fact(DisplayName = "The handler should take an encryptor and a hasher for every encryption key the API defines")]
public void Constructor_ShouldCoverEveryKey()
{
    // Arrange
    var keys = typeof(BowlerPii).Assembly.GetTypes()
        .Where(t => t is { IsAbstract: false, IsInterface: false } && typeof(IEncryptionKey).IsAssignableFrom(t))
        .ToList();

    // Act
    var parameterTypes = typeof(EncryptionSelfCheckJobHandler).GetConstructors().Single()
        .GetParameters().Select(p => p.ParameterType).ToHashSet();

    // Assert
    keys.ShouldNotBeEmpty();
    foreach (var key in keys)
    {
        parameterTypes.ShouldContain(typeof(IEncryptor<>).MakeGenericType(key));
        parameterTypes.ShouldContain(typeof(IHasher<>).MakeGenericType(key));
    }
}

[Fact(DisplayName = "The made-up value should not look like an SSN")]
public async Task ExecuteAsync_ShouldNotUseSsnShapedValue()
// RecordingEncryptor over both; assert every recorded plaintext starts with "self-check-" (SsnFormat arrives in commit 6).

private sealed class RecordingEncryptor<TKey>(IEncryptor<TKey> inner) : IEncryptor<TKey> where TKey : IEncryptionKey
{
    public System.Collections.Concurrent.ConcurrentBag<string> Plaintexts { get; } = [];

    public Task<Encrypted<TKey>> EncryptAsync(string plaintext, CancellationToken ct)
    {
        Plaintexts.Add(plaintext);
        return inner.EncryptAsync(plaintext, ct);
    }

    public Task<string> DecryptAsync(Encrypted<TKey> value, CancellationToken ct) => inner.DecryptAsync(value, ct);

    public Task<ErrorOr.ErrorOr<string>> DecryptFromClientAsync(string wireValue, CancellationToken ct)
        => inner.DecryptFromClientAsync(wireValue, ct);
}
```

##### tests/Neba.Api.Tests/Encryption/EncryptionConfigurationTests.cs (add)

```csharp
[Fact(DisplayName = "UseEncryptionSelfCheckJob should register the self-check as a recurring job that never fires on its own")]
public void UseEncryptionSelfCheckJob_ShouldRegisterNeverFiring()
// Copy StorageConfigurationTests: strict IBackgroundJobScheduler, Setup(AddOrUpdateRecurring("encryption-self-check", It.IsAny<EncryptionSelfCheckJob>(), Cron.Never())).Verifiable(); no Legacy settings; VerifyAll.
```

---

#### 10. Architecture and sensitive logging

##### tests/Neba.Api.Tests/Architecture/BowlerSsnAccessTests.cs (new)

```csharp
using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

[UnitTest]
[Component("Architecture")]
public sealed class BowlerSsnAccessTests
{
    private static readonly ArchUnitNET.Domain.Architecture Api =
        new ArchLoader().LoadAssemblies(typeof(AppDbContext).Assembly).Build();

    private static readonly Lazy<ArchUnitNET.Domain.Architecture> Tests =
        new(() => new ArchLoader().LoadAssemblies(typeof(BowlerSsnAccessTests).Assembly).Build());

    // Nested and compiler-generated types count as the type that declares them.
    private static List<string> FindUsers(IEnumerable<IType> types, string target)
        => [.. types
            .Where(type => type.Dependencies.Any(dependency => dependency.Target.FullName == target))
            .Select(type => type.FullName.Split('+')[0])
            .Where(name => name != target)
            .Distinct()
            .Order()];

    // AppDbContext is listed only for ApplyConfiguration(new BowlerSsnConfiguration()), whose generic argument
    // names the type. It has no DbSet for it.
    [Fact(DisplayName = "Only BowlerSsnStore and the BowlerSsn EF mapping should depend on BowlerSsn")]
    public void OnlyTheStoreAndConfiguration_ShouldDependOnBowlerSsn()
    {
        // Arrange
        var target = typeof(BowlerSsn).FullName!;

        // Act
        var users = FindUsers(Api.Types, target);

        // Assert
        users.ShouldBe(
            [typeof(BowlerSsnStore).FullName!, typeof(BowlerSsnConfiguration).FullName!, typeof(AppDbContext).FullName!],
            ignoreOrder: true);
    }

    [Fact(DisplayName = "The check should find a made-up class that names BowlerSsn inside a nested type")]
    public void FindUsers_ShouldCatchAMadeUpOffender()
    {
        // Arrange
        var testTypes = Tests.Value.Types.Where(t => t.FullName.StartsWith(typeof(MadeUpOffender).FullName!, StringComparison.Ordinal));

        // Act
        var users = FindUsers(testTypes, typeof(BowlerSsn).FullName!);

        // Assert
        users.ShouldBe([typeof(MadeUpOffender).FullName!.Split('+')[0]]);
    }

    internal static class MadeUpOffender
    {
        internal static class Nested
        {
            internal static BowlerSsn? Pick(IEnumerable<BowlerSsn> all) => all.FirstOrDefault();
        }
    }
}
```

FLAG: `MadeUpOffender` is nested in the test class, so its parent name is `BowlerSsnAccessTests` after `Split('+')`. The self-test expects that parent name. Make `MadeUpOffender` a top-level `file` class if you want its own name instead.

FLAG: `AppDbContext.OnModelCreating` calls `ApplyConfiguration(new BowlerSsnConfiguration())`. The generic argument may give `AppDbContext` an ArchUnit dependency on `BowlerSsn`. If it shows up, allow it with that reason.

##### tests/Neba.Api.Tests/Architecture/SsnSecretAccessTests.cs (new)

```csharp
using System.Reflection;

using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Legacy;
using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

// Reflection over constructors, not ArchUnit: reflection tells IEncryptor<BowlerPii> apart from IEncryptor<AuthenticatorSecrets>.
[UnitTest]
[Component("Architecture")]
public sealed class SsnSecretAccessTests
{
    private static readonly Type[] BowlerPiiSecrets =
    [
        typeof(IEncryptor<BowlerPii>), typeof(IHasher<BowlerPii>), typeof(Encryptor<BowlerPii>), typeof(Hasher<BowlerPii>)
    ];

    private static List<string> FindTakers(IEnumerable<Type> types, IReadOnlyCollection<Type> secrets)
        => [.. types
            .Where(type => !type.IsGenericTypeDefinition)
            .Where(type => type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .SelectMany(constructor => constructor.GetParameters())
                .Any(parameter => secrets.Contains(parameter.ParameterType)))
            .Select(Outermost)
            .Select(type => type.FullName!)
            .Distinct()
            .Order()];

    private static Type Outermost(Type type)
    {
        while (type.DeclaringType is not null)
        {
            type = type.DeclaringType;
        }

        return type;
    }

    [Fact(DisplayName = "Only the SSN import and the encryption self-check should take the BowlerPii encryptor or hasher")]
    public void OnlyNamedClasses_ShouldTakeBowlerPiiSecrets()
    {
        // Arrange
        var types = typeof(AppDbContext).Assembly.GetTypes();

        // Act
        var takers = FindTakers(types, BowlerPiiSecrets);

        // Assert
        takers.ShouldBe([typeof(LegacyBowlerSsnImport).FullName!, typeof(EncryptionSelfCheckJobHandler).FullName!], ignoreOrder: true);
    }

    [Fact(DisplayName = "Only the SSN import should take the legacy decryptor")]
    public void OnlyTheImport_ShouldTakeLegacyDecryptor()
    {
        // Arrange
        var types = typeof(AppDbContext).Assembly.GetTypes();

        // Act
        var takers = FindTakers(types, [typeof(LegacyDecryptor)]);

        // Assert
        takers.ShouldBe([typeof(LegacyBowlerSsnImport).FullName!]);
    }

    [Fact(DisplayName = "The check should find a made-up class that takes the BowlerPii encryptor, even in a nested type")]
    public void FindTakers_ShouldCatchAMadeUpOffender()
    {
        // Arrange
        Type[] types = [typeof(MadeUpOffender.Nested)];

        // Act
        var takers = FindTakers(types, BowlerPiiSecrets);

        // Assert
        takers.ShouldBe([typeof(SsnSecretAccessTests).FullName!]);
    }

    [Fact(DisplayName = "The check should not flag a class that takes another key's encryptor")]
    public void FindTakers_ShouldIgnoreOtherKeys()
    {
        // Arrange
        Type[] types = [typeof(OtherKeyUser)];

        // Act
        var takers = FindTakers(types, BowlerPiiSecrets);

        // Assert
        takers.ShouldBeEmpty();
    }

    internal static class MadeUpOffender
    {
        internal sealed class Nested(IEncryptor<BowlerPii> encryptor)
        {
            public IEncryptor<BowlerPii> Encryptor { get; } = encryptor;
        }
    }

    internal sealed class OtherKeyUser(IEncryptor<AuthenticatorSecrets> encryptor)
    {
        public IEncryptor<AuthenticatorSecrets> Encryptor { get; } = encryptor;
    }
}
```

##### tests/Neba.Api.Tests/Architecture/SsnExposureTests.cs (new; replaces HashExposureTests.cs, which is deleted)

```csharp
using System.Reflection;
using System.Text.RegularExpressions;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

/// <summary>An SSN, its ciphertext or its hash must never leave the API.</summary>
[UnitTest]
[Component("Architecture")]
public sealed partial class SsnExposureTests
{
    // PascalCase words, so "ClassName" does not match but "Ssn", "SsnHash", "HashOfSsn" and "HasSsnOnFile" do.
    [GeneratedRegex(@"(?:^|(?<=[a-z0-9]))(?:Ssn|SSN|SocialSecurity|TaxId|TaxID)(?=$|[A-Z0-9_])")]
    private static partial Regex SsnName();

    private static readonly Type[] SecretTypeDefinitions = [typeof(Encrypted<>), typeof(Hashed<>), typeof(EncryptedValue<>)];

    // (declaring type, property) pairs allowed to match. Empty; the future "SSN on file" flag will need an entry.
    private static readonly (Type Type, string Property)[] Allowed = [];

    private static bool IsSecretType(Type type)
        => type == typeof(BowlerSsn)
            || (type.IsGenericType && SecretTypeDefinitions.Contains(type.GetGenericTypeDefinition()));

    // The given types and everything reachable from their public properties.
    private static List<string> FindExposures(IEnumerable<Type> roots)
    {
        var offenders = new List<string>();
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>(roots);

        while (queue.TryDequeue(out var type))
        {
            if (!seen.Add(type))
            {
                continue;
            }

            foreach (var argument in type.IsGenericType ? type.GetGenericArguments() : [])
            {
                queue.Enqueue(argument);
            }

            if (type.IsArray)
            {
                queue.Enqueue(type.GetElementType()!);
            }

            if (type.Namespace?.StartsWith("Neba.", StringComparison.Ordinal) != true)
            {
                continue;
            }

            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public))
            {
                var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

                if ((IsSecretType(propertyType) || SsnName().IsMatch(property.Name))
                    && !Allowed.Contains((type, property.Name)))
                {
                    offenders.Add($"{type.FullName}.{property.Name}");
                }

                queue.Enqueue(propertyType);
            }
        }

        return offenders;
    }

    private static IEnumerable<Type> EndpointResponseTypes()
    {
        foreach (var type in typeof(AppDbContext).Assembly.GetTypes().Where(t => !t.IsAbstract))
        {
            for (var parent = type.BaseType; parent is not null; parent = parent.BaseType)
            {
                if (!parent.IsGenericType)
                {
                    continue;
                }

                var definition = parent.GetGenericTypeDefinition();
                if (definition == typeof(Endpoint<,>))
                {
                    yield return parent.GetGenericArguments()[1];
                }
                else if (definition == typeof(EndpointWithoutRequest<>))
                {
                    yield return parent.GetGenericArguments()[0];
                }
            }
        }
    }

    [Fact(DisplayName = "No contract type should carry an SSN, its ciphertext or its hash")]
    public void Contracts_ShouldNotExposeAnSsn()
    {
        // Arrange
        var types = typeof(CollectionResponse<>).Assembly.GetTypes();

        // Act
        var offenders = FindExposures(types);

        // Assert
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "No endpoint response should carry an SSN, its ciphertext or its hash")]
    public void EndpointResponses_ShouldNotExposeAnSsn()
    {
        // Arrange
        var types = EndpointResponseTypes().ToList();

        // Act
        var offenders = FindExposures(types);

        // Assert
        types.ShouldNotBeEmpty();
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The check should catch an SSN by type or by name however deeply nested, and ignore look-alike names")]
    public void FindExposures_ShouldReportOffenders()
    {
        // Arrange
        Type[] types = [typeof(Outer)];

        // Act
        var offenders = FindExposures(types);

        // Assert
        // "Ssn" twice: Inner.Ssn, and BowlerSsn.Ssn reached through Row.
        offenders.Select(o => o[(o.LastIndexOf('.') + 1)..]).ShouldBe(
            ["Fingerprint", "Sealed", "Cipher", "Row", "Ssn", "Ssn", "SsnHash", "HashOfSsn", "TaxId", "HasSsnOnFile"],
            ignoreOrder: true);
    }

    // Public properties, so the check (which reads public properties) can see them.
    internal sealed class Outer
    {
        public IReadOnlyCollection<Inner> Items { get; init; } = [];
    }

    internal sealed class Inner
    {
        public Hashed<BowlerPii>? Fingerprint { get; init; }

        public EncryptedValue<BowlerPii>? Sealed { get; init; }

        public Encrypted<BowlerPii>? Cipher { get; init; }

        public BowlerSsn? Row { get; init; }

        public string? Ssn { get; init; }

        public string? SsnHash { get; init; }

        public string? HashOfSsn { get; init; }

        public string? TaxId { get; init; }

        public bool HasSsnOnFile { get; init; }

        public string? ClassName { get; init; }
    }
}
```

##### tests/Neba.Api.Tests/Architecture/SsnJobArgumentTests.cs (new)

```csharp
using System.Reflection;

using Neba.Api.Encryption;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.Sync;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

[UnitTest]
[Component("Architecture")]
public sealed class SsnJobArgumentTests
{
    private static readonly Type[] AllowedArgumentTypes = [typeof(int), typeof(bool), typeof(DateTime), typeof(CancellationToken)];

    private static List<string> FindDisallowedParameters(Type jobType)
        => [.. jobType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .SelectMany(method => method.GetParameters().Select(parameter => (method, parameter)))
            .Where(pair => !AllowedArgumentTypes.Contains(pair.parameter.ParameterType))
            .Select(pair => $"{jobType.Name}.{pair.method.Name}({pair.parameter.ParameterType.Name} {pair.parameter.Name})")];

    [Theory(DisplayName = "An SSN job's public methods should take only ids, flags, a date and a cancellation token")]
    [InlineData(typeof(BowlerSsnSyncJob), TestDisplayName = "BowlerSsnSyncJob")]
    [InlineData(typeof(BowlerSsnWeeklySyncJob), TestDisplayName = "BowlerSsnWeeklySyncJob")]
    [InlineData(typeof(BowlerSsnBackfillJob), TestDisplayName = "BowlerSsnBackfillJob")]
    public void SsnJob_ShouldTakeOnlyIdsAndFlags(Type jobType)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(jobType);
        var publicMethods = jobType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);

        // Act
        var offenders = FindDisallowedParameters(jobType);

        // Assert
        publicMethods.ShouldNotBeEmpty();
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "EncryptionSelfCheckJob should carry no property except JobName")]
    public void EncryptionSelfCheckJob_ShouldCarryOnlyJobName()
    {
        // Arrange
        var type = typeof(EncryptionSelfCheckJob);

        // Act
        var names = type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Select(p => p.Name);

        // Assert
        names.ShouldBe(["JobName"]);
    }

    [Fact(DisplayName = "The check should catch a made-up job that takes a string")]
    public void FindDisallowedParameters_ShouldCatchAMadeUpOffender()
    {
        // Arrange
        var type = typeof(MadeUpJob);

        // Act
        var offenders = FindDisallowedParameters(type);

        // Assert
        offenders.ShouldHaveSingleItem().ShouldContain("String ssn");
    }

    internal sealed class MadeUpJob
    {
#pragma warning disable CA1822 // The check reads instance methods, as Hangfire jobs have.
        public Task RunAsync(string ssn, CancellationToken ct) => Task.CompletedTask;
#pragma warning restore CA1822
    }
}
```

##### tests/Neba.Api.Tests/Architecture/BowlerSsnQueryIsolationTests.cs (new, integration)

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.SearchBowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Architecture;

[IntegrationTest]
[Component("Architecture")]
public sealed class BowlerSsnQueryIsolationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        await using var db = fixture.CreateDbContext();
        var bowlers = Enumerable.Range(1, 3).Select(i => BowlerFactory.Create(legacyId: 100_000 + i)).ToList();
        db.Set<Bowler>().AddRange(bowlers);
        db.Set<BowlerSsn>().AddRange(bowlers.Select((b, i) => BowlerSsnFactory.Create(b.Id, $"92345678{i}")));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "No entity should navigate to BowlerSsn, and its foreign key should have no navigation at either end")]
    public void Model_ShouldHaveNoNavigationToBowlerSsn()
    {
        // Arrange
        using var db = fixture.CreateDbContext();
        var ssn = db.Model.FindEntityType(typeof(BowlerSsn)).ShouldNotBeNull();

        // Act
        var navigations = db.Model.GetEntityTypes()
            .SelectMany(e => e.GetNavigations().Cast<Microsoft.EntityFrameworkCore.Metadata.INavigationBase>().Concat(e.GetSkipNavigations()))
            .Where(n => n.TargetEntityType.ClrType == typeof(BowlerSsn))
            .Select(n => $"{n.DeclaringEntityType.ShortName()}.{n.Name}")
            .ToList();
        var foreignKey = ssn.GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType == typeof(Bowler));

        // Assert
        navigations.ShouldBeEmpty();
        foreignKey.DependentToPrincipal.ShouldBeNull();
        foreignKey.PrincipalToDependent.ShouldBeNull();
        ssn.GetDeclaredQueryFilters().ShouldBeEmpty();   // EF 10 named filters; method name not verified
    }

    [Fact(DisplayName = "Searching bowlers should never name bowler_ssns in its SQL")]
    public async Task SearchBowlers_ShouldNotNameSsnTable()
    {
        // Arrange
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var handler = new SearchBowlersQueryHandler(db);

        // Act
        var results = await handler.HandleAsync(new SearchBowlersQuery { Name = NameFactory.ValidLastName }, TestContext.Current.CancellationToken);

        // Assert
        results.ShouldNotBeEmpty();
        capture.Commands.ShouldNotBeEmpty();
        capture.Commands.ShouldAllBe(sql => !sql.Contains("bowler_ssns", StringComparison.OrdinalIgnoreCase));
    }

    // One [Fact] each, same shape. Constructors and inputs not verified; read each handler before writing:
    // "Listing bowler addresses should never name bowler_ssns in its SQL"          ListBowlerAddressesQueryHandler
    // "Getting a bowler's address should never name bowler_ssns in its SQL"         GetBowlerAddressQueryHandler
    // "Counting bowler addresses should never name bowler_ssns in its SQL"          GetBowlerAddressCountsQueryHandler
    // "Getting a bowler's titles should never name bowler_ssns in its SQL"          GetBowlerTitlesQueryHandler
    // "Saving a bowler's address should never name bowler_ssns in its SQL"          SaveBowlerAddressCommandHandler
    // "Resending a bowler's address should never name bowler_ssns in its SQL"       ResendBowlerAddressCommandHandler
}
```

Other bowler queries (series, tournament eligibility, awards and stats jobs) are not captured one by one: with no navigation to `BowlerSsn` (first test here) and only the store touching its set (`BowlerSsnAccessTests`), they cannot reach the table.

`SqlCaptureInterceptor` (Database layer) exposes `IReadOnlyList<string> Commands`, `AnyCommandNames(text)` and `Clear()`. For the job paths (`NewBowlerSyncJob`, `UpdateBowlerSyncJob`, `BowlerWeeklySyncJob`, `SendBowlerAddressToSoftware`), add one test in each existing job test class. Pass `fixture.CreateDbContext(capture)` to `CreateJob(dbContext: …)` and assert the same, after seeding an SSN row for the bowler.

##### tests/Neba.Api.Tests/Database/SensitiveDataLoggingTests.cs (new, integration)

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database;

[IntegrationTest]
[Component("Encryption")]
public sealed class SensitiveDataLoggingTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string Digits = "923456789";

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "With sensitive logging off, EF's logs for an SSN write should hold no ciphertext or hash")]
    public async Task SsnWrite_ShouldLogNoSecret_WhenSensitiveLoggingIsOff()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create(legacyId: 100_001);
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Set<Bowler>().Add(bowler);
            await seed.SaveChangesAsync(ct);
        }

        using var provider = new FakeLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(logging => logging.AddProvider(provider).SetMinimumLevel(LogLevel.Debug));
        // As production builds it, minus pooling and interceptors, and without EnableSensitiveDataLogging.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.ConnectionString, npgsql => npgsql.MigrationsHistoryTable(AppDbContext.MigrationsHistoryTableName, AppDbContext.DefaultSchema))
            .UseSnakeCaseNamingConvention()
            .EnableDetailedErrors()
            .UseLoggerFactory(loggerFactory)
            .Options;
        await using var db = new AppDbContext(options);
        var value = new EncryptedValue<BowlerPii>(
            await TestBowlerPii.CreateEncryptor().EncryptAsync(Digits, ct), TestBowlerPii.Hash(Digits));

        // Act
        await new BowlerSsnStore(db, new RecordingBowlerSsnAuditLog()).UpsertAsync([(bowler.Id, value)], ct);

        // Assert
        var records = provider.Collector.GetSnapshot();
        records.ShouldContain(r => r.Message.Contains("bowler_ssns", StringComparison.Ordinal));   // EF did log the command
        SsnLeakAssertions.ShouldHoldNone(records, SsnLeakAssertions.SecretsFor(Digits, value.Value));
    }

    [Fact(DisplayName = "The production AppDbContext should turn on sensitive logging only in a Debug build")]
    public void ProductionOptions_ShouldEnableSensitiveLoggingOnlyInDebug()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:bowlneba"] = "Host=localhost;Database=unused;Username=unused"
        });
        builder.AddDatabase();
        // The options factory resolves every interceptor; these are their dependencies. Not verified as a complete list.
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<PooledAuditSaveChangesInterceptor>();
        builder.Services.AddSingleton(new Mock<IDomainEventPublisher>(MockBehavior.Strict).Object);
        using var services = builder.Services.BuildServiceProvider();

        // Act
        var options = services.GetRequiredService<DbContextOptions<AppDbContext>>();
        var enabled = options.FindExtension<CoreOptionsExtension>()!.IsSensitiveDataLoggingEnabled;

        // Assert
#if DEBUG
        enabled.ShouldBeTrue();
#else
        enabled.ShouldBeFalse();   // CI runs Release (ci.yml lines 139 and 150), so CI pins the production setting
#endif
    }
}
```

`fixture.ConnectionString` is public (AppDbContextFixture line 21). Not verified: the namespace of `IDomainEventPublisher` (taken as `Neba.Api.BackgroundJobs`), and whether `AddAzureNpgsqlDataSource` builds offline with a password in the string.

---

#### Edits to existing tests that break

**1. SecurityRoleSeederTests.cs**

`SetupOtherRolesAlreadySynced`, Webmaster list. Old last line:

```csharp
                Permissions.ViewBackgroundJobsDashboard, Permissions.RefreshDocument, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses, Permissions.ViewBowlingCenters, Permissions.VerifyBowlingCenterAddress]);
```

New:

```csharp
                Permissions.ViewBackgroundJobsDashboard, Permissions.TriggerBackgroundJobs, Permissions.RefreshDocument, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses, Permissions.ViewBowlingCenters, Permissions.VerifyBowlingCenterAddress]);
```

Manager list. Old tail: `..., Permissions.ManageFinale, Permissions.ViewBowlerAddresses, ...`. New tail: `..., Permissions.ManageFinale, Permissions.ViewBackgroundJobsDashboard, Permissions.ViewBowlerAddresses, ...`

Tournament Director list. Old: `[..., Permissions.ManageFinale, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses]`. New: `[..., Permissions.ManageFinale, Permissions.ViewBackgroundJobsDashboard, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses]`

The three creation tests:
- **Webmaster** (line 231): add `Permissions.TriggerBackgroundJobs,` after `Permissions.ViewBackgroundJobsDashboard,` in `expectedPermissions`. In the DisplayName, "ViewBackgroundJobsDashboard, RefreshDocument" becomes "ViewBackgroundJobsDashboard, TriggerBackgroundJobs, RefreshDocument".
- **Manager** (line 298): add `Permissions.ViewBackgroundJobsDashboard,` after `Permissions.ManageFinale,`. In the DisplayName, "ManageFinale, ViewBowlerAddresses" becomes "ManageFinale, ViewBackgroundJobsDashboard, ViewBowlerAddresses".
- **Tournament Director** (line 412): the same insertion after `Permissions.ManageFinale,`. In the DisplayName, "ManageFinale, ViewBowlerAddresses, and VerifyBowlerAddresses" becomes "ManageFinale, ViewBackgroundJobsDashboard, ViewBowlerAddresses, and VerifyBowlerAddresses".

The stale-claim tests for Manager and TD (lines 357 and 458) build "expected" lists too. Read them and add the permission wherever they spell out the role's list.

**2. NewBowlerTests.cs, `NewBowlerSyncJobTests.CreateJob` (line 364)**

Old:

```csharp
    private NewBowlerSyncJob CreateJob(
        FakeLogger<NewBowlerSyncJob>? logger = null,
        Mock<IManualInterventionNotifier>? notifier = null) =>
        new(
            _dbContext,
            _legacyConnection,
            (notifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            logger ?? new FakeLogger<NewBowlerSyncJob>());
```

New:

```csharp
    private NewBowlerSyncJob CreateJob(
        FakeLogger<NewBowlerSyncJob>? logger = null,
        Mock<IManualInterventionNotifier>? notifier = null,
        Mock<IBackgroundJobClient>? jobs = null,
        AppDbContext? dbContext = null) =>
        new(
            dbContext ?? _dbContext,
            _legacyConnection,
            (jobs ?? LegacyJobClientMocks.Accepting()).Object,
            (notifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            logger ?? new FakeLogger<NewBowlerSyncJob>());
```

Add `using Neba.Api.Tests.Legacy;` and `using Microsoft.EntityFrameworkCore.Diagnostics;` (for the interceptor).

**3. BowlerMembershipTests.cs, lines 920 and 937**

Old: `new NewBowlerSyncJob(_dbContext, _legacyConnection, new Mock<IManualInterventionNotifier>(MockBehavior.Strict).Object, new FakeLogger<NewBowlerSyncJob>())`
New: `new NewBowlerSyncJob(_dbContext, _legacyConnection, LegacyJobClientMocks.Accepting().Object, new Mock<IManualInterventionNotifier>(MockBehavior.Strict).Object, new FakeLogger<NewBowlerSyncJob>())`

The same file's `CreateJob` (line 649). Old:

```csharp
    private BowlerMembershipSyncJob CreateJob(FakeLogger<BowlerMembershipSyncJob>? logger = null, AppDbContext? dbContext = null) =>
        new(
            dbContext ?? _dbContext,
            _legacyConnection,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            logger ?? new FakeLogger<BowlerMembershipSyncJob>());
```

New:

```csharp
    private BowlerMembershipSyncJob CreateJob(
        FakeLogger<BowlerMembershipSyncJob>? logger = null,
        AppDbContext? dbContext = null,
        Mock<IBackgroundJobClient>? jobs = null) =>
        new(
            dbContext ?? _dbContext,
            _legacyConnection,
            (jobs ?? LegacyJobClientMocks.Accepting()).Object,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            logger ?? new FakeLogger<BowlerMembershipSyncJob>());
```

**4. UpdateBowlerTests.cs, `CreateJob` (line 511)**

Old:

```csharp
    private UpdateBowlerSyncJob CreateJob(
        FakeLogger<UpdateBowlerSyncJob>? logger = null,
        Mock<IManualInterventionNotifier>? notifier = null,
        AppDbContext? dbContext = null) =>
        new(
            dbContext ?? _dbContext,
            _legacyConnection,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            (notifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            logger ?? new FakeLogger<UpdateBowlerSyncJob>());
```

New:

```csharp
    private UpdateBowlerSyncJob CreateJob(
        FakeLogger<UpdateBowlerSyncJob>? logger = null,
        Mock<IManualInterventionNotifier>? notifier = null,
        AppDbContext? dbContext = null,
        Mock<IBackgroundJobClient>? jobs = null) =>
        new(
            dbContext ?? _dbContext,
            _legacyConnection,
            (jobs ?? LegacyJobClientMocks.Accepting()).Object,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            (notifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            logger ?? new FakeLogger<UpdateBowlerSyncJob>());
```

**5. BowlerNameChangeAuditIntegrationTests.cs, line 164**

Insert `Neba.Api.Tests.Legacy.LegacyJobClientMocks.Accepting().Object,` after `_legacyConnection,`.

**6. BowlerMembershipWeeklySyncTests.cs, `CreateJob` (line 227)**

Add a parameter `Mock<IBackgroundJobClient>? jobs = null`. Insert `(jobs ?? LegacyJobClientMocks.Accepting()).Object,` after `_legacyConnection,`.

**7. HashExposureTests.cs → SsnExposureTests.cs**

Delete `tests/Neba.Api.Tests/Architecture/HashExposureTests.cs` and add the file above. Its three tests carry over as the first three of `SsnExposureTests`, renamed and broadened.

**8. LegacyDecryptorTests.cs**

As in group 5.

**9. Snapshots and the database-layer files**

`AuditClassificationInventoryTests…verified.txt` and `BowlerForeignKeyInventoryTests…verified.txt` gain the new lines. Take the owned type's name from the Verify diff. `EncryptedValueConfigurationTests` filter assertion and stale comment: the database commit (see Database layer).

**10. Website tests**

Not affected. `SystemToolsTests`, `ManagementModuleCatalogTests`, `ManagementPortalPolicyTests` and `PermissionOverridesSectionTests` key on permission strings or `Permissions.List`, never on role names (grepped).

---

#### E2E mock: tests/e2e/mock-api/mock-api-server.ts

`ALL_PERMISSION_VALUES` (line 2846). Old:

```ts
const ALL_PERMISSION_VALUES = [
  'BackgroundJobs.ViewDashboard',
  'Bowlers.VerifyAddresses',
```

New:

```ts
const ALL_PERMISSION_VALUES = [
  'BackgroundJobs.TriggerJobs',
  'BackgroundJobs.ViewDashboard',
  'Bowlers.VerifyAddresses',
```

Manager. Old:

```ts
      name: 'Manager',
      permissions: [
        'Bowlers.VerifyAddresses',
```

New:

```ts
      name: 'Manager',
      permissions: [
        'BackgroundJobs.ViewDashboard',
        'Bowlers.VerifyAddresses',
```

Tournament Director. Old:

```ts
      name: 'Tournament Director',
      permissions: [
        'Bowlers.VerifyAddresses',
```

New:

```ts
      name: 'Tournament Director',
      permissions: [
        'BackgroundJobs.ViewDashboard',
        'Bowlers.VerifyAddresses',
```

Webmaster. Old:

```ts
      name: 'Webmaster',
      permissions: [
        'BackgroundJobs.ViewDashboard',
```

New:

```ts
      name: 'Webmaster',
      permissions: [
        'BackgroundJobs.TriggerJobs',
        'BackgroundJobs.ViewDashboard',
```

No spec depends on these lists (grepped `MOCK_ROLES`, 'Manager' and 'Tournament Director' in specs). They stay sorted.

---

### Docs

- [ ] `docs/policies/README.md` (it had no `ViewDashboard` row, so one was added too): a `Permission:BackgroundJobs.TriggerJobs` row (Admin through `List`, Webmaster seeded, checked by the dashboard's `IsReadOnlyFunc` rather than an ASP.NET policy, needs `BackgroundJobs.ViewDashboard` to open the dashboard); update the `BackgroundJobs.ViewDashboard` holders to Admin, Webmaster, Manager and Tournament Director (also in `docs/policies/can-access-management-portal.md` if it lists holders).
- [ ] `docs/help/management-portal.md` (line 36 area): only staff with Trigger Background Jobs can run, retry or delete jobs.
- [ ] `docs/ubiquitous-language.md`: a "Bowler SSN" entry under Bowlers; update "Encrypted Value" (drop "No entity uses it yet"; fix the text naming columns on `bowlers`). "SSN on file" waits for #298.
- [ ] `docs/plans/encryption.md` Iteration 2: the `bowler_ssns` table replaces the columns on `bowlers`; `LegacyBowlerSsnRow` replaces "add SSN to `LegacyBowlerRow`"; compare by hash replaces "always overwrite"; NOT NULL plus `ck_bowler_ssns_ssn_present` replaces the both-or-null check; the filter is gone; the self-check job replaces the health check; answer both open questions (merge is a requirement on #131; rewrite only when the hash differs).

### Deferred or out of scope

- The "on file" query and endpoint (with #298 or the tax screens).
- The #298 identity skip.
- The SSN retention period (decided before the first deletion).
- Merge (#131) deleting the retired bowler's SSN row.
- Adding `microsoft.keyvault/vaults` to `.github/scripts/whatif-guard.sh` (`docs/plans/encryption.md`, "After the first production deploy"). Check whether it was done; if not, it is its own ticket.

### Not verified (Phase 1)

Prove each of these while coding; most have a test that settles it.

**From the functional draft**

- That Hangfire 1.8.25's `IsReadOnlyFunc` refuses dashboard POSTs on the server, not only hides the buttons. The dashboard POST integration test proves it.
- That `IAuditScopeFactory` events run the global `AuditEnrichmentAction`, so `ActorId` is added.
- That EF carries `character(26)` onto the owned type's hidden key on the shared `bowler_id` column. If `migrations add` reports two column types, set the length on the owned key.
- That replacing the owned instance emits a single UPDATE (the replace test proves it).
- That `UniqueConstraintException` exposes the constraint name for an index on an owned type.
- That production's Npgsql connection has no `Include Error Detail`. With it on, a unique-hash error would put the hash in an exception that `DiscordJobFailureFilter` posts. Grep `src` and the AppHost when coding.
- The `dotnet ef` 11.x tool against EF 10.x packages: stop on any version warning.

**Database layer**

1. **The owned type's hidden key length.** I don't know whether EF carries `character(26)` onto it. `Configure_ShouldShareBowlerIdColumnWithOwnedKey` will show it, and the commented fallback in section 1 fixes it.
2. **The owned type's name in the audit inventory.**
3. **Unique-violation exception output.** Settled in commit 7: `UniqueConstraintException.ConstraintName` is filled for the index on the owned type and **null for the primary key** (read it from the inner `PostgresException`). `ReferenceConstraintException.ConstraintName` is assumed the same way.
4. **EF API names.** `IsColumnNullable(in StoreObjectIdentifier)`, `GetColumnType(in StoreObjectIdentifier)`, `GetCheckConstraints()` and `ICheckConstraint.Name`/`Sql` are from memory of EF's relational extensions; no existing test here uses them.
5. **Replacement emits a single UPDATE.** The two replace tests prove it.
6. **The migration.** The expected Up and Down are my best guess at EF's output: column order, the `NullsDistinct` annotation, and no extra foreign-key index. `migrations add` has not been run with the 11.x tool against the 10.x packages.
7. **Unchecked Npgsql test details.**
   - Comparing a `text` parameter with `character(26)` in the raw SQL, as `ConflictInjectingInterceptor` already does.
   - `PostgresException.ConstraintName` being set for a check violation.
8. **No database access.** The postgres MCP server was down, and I ran no build or tests.

**API layer**

- **Hangfire behavior:**
  - That `IsReadOnlyFunc` refuses dashboard POSTs on the server. The planned integration test covers it.
  - That the dashboard's Trigger now creates the job through the global client filters, so `OnCreating` sees the request's `HttpContext`.
  - That filters registered with the same order run in registration order, so the job audit event's first insert already has the actor.
  - That `[DisplayName("SSN backfill (dry run: {0})")]` renders the bool as written.
- **Audit.NET:** (settled in commit 9 by a throwaway script: global `OnEventSaving` actions do run) that `AuditEnrichmentAction` (a global custom action) runs for scopes made by a fresh `AuditScopeFactory`. Also that Audit.WebApi and Audit.EntityFramework register no `IAuditScopeFactory` of their own; `TryAdd` keeps theirs if they do.
- **EF:**
  - That the projections of the internal `Ssn.Hash` on the owned type translate.
  - That `ids.Contains(ssn.BowlerId)` translates for a `List<BowlerId>`. The precedent is `tournamentIds.Contains(tournament.Id)`.
- **Repo rule:** the auto-memory note "always log a caught exception before swallowing" is met by logging the exception's type only, on purpose. Reviewers should not "fix" it by passing the exception.
- **Build and tests:** nothing was built or run while planning.

**Tests**

**Verified by decompiling:**
- Hangfire 1.8.25 returns 401 for a command when `IsReadOnly`, 204 on success, and reads the form field "jobs[]".
- `AspNetCoreDashboardContext` has a public constructor.
- `UseHangfireDashboard` needs `IGlobalConfiguration`, `JobStorage` and `RouteCollection` services.
- `AddHangfire`'s `IGlobalConfiguration` factory sets the static `LogProvider` and `JobActivator.Current`. That is why the dashboard host registers the services by hand.
- `CreatingContext.GetJobParameter` returns default when the parameter is missing.
- Audit.NET 33's `AuditScopeFactory.OnConfiguring` is virtual.

**Production behavior to check:**
- The dashboard path check must use `PathBase` (see the filter tests).
- Which claim holds the user id in the website cookie the dashboard reads. The tests use `ClaimTypes.NameIdentifier`, which `CallerUserId` falls back to after `sub`.
- The created-bowler `Unchanged` path in `BowlerMembershipSyncJob` never saves.
- `AppDbContext.ApplyConfiguration(new BowlerSsnConfiguration())` may make `AppDbContext` an ArchUnit dependent of `BowlerSsn`.

**Not verified:** the EF 10 method name `GetDeclaredQueryFilters()` used in the query-isolation model test.

**Test mechanics to check:**
- The exception type a throwing `SaveChangesInterceptor` surfaces after `UseExceptionProcessor()`.
- The service list the production DbContext options factory needs, in the Debug/Release test.
- `RecurringJobManager.Trigger` through the dashboard runs the client filters in the given `JobFilterCollection`. The positive dashboard test proves it.

**Not drafted, on purpose:** a bad-padding Undecryptable case. Encrypting with a wrong passphrase and a random salt sometimes produces valid padding, so the test would flake. A fixed sample needs one run to confirm it throws.

**Placement change:** `SsnLeakAssertions` sits in `Neba.Api.Tests/Encryption`, not TestFactory, because only `Neba.Api.Tests` has the `Diagnostics.Testing` package.

## Phase 2: UI

**No UI work in this ticket.** Issue #296 says nobody can view, search, export or type an SSN on the website, and the one staff-facing display it names ("on file") is deferred (see "Decisions locked in during scoping"). Staff start the backfill and the self-check from the existing Hangfire dashboard (`/background-jobs`), which is Hangfire's own UI, served by `api`. So there are no new pages, components, Refit methods, mockups or bUnit tests.

What the website shows differently after Phase 1, with no Blazor change:

- **User permission overrides.** `PermissionOverridesSection.razor` builds its switches from `Permissions.List`, so "Trigger Background Jobs" appears under "Background Jobs" automatically.
- **System tools.** Manager and Tournament Director now hold `BackgroundJobs.ViewDashboard`, so `SystemTools.razor` shows them the dashboard link. Both roles already reach the Management Portal through other modules, so `CanAccessManagementPortal` and the sidebar do not change for them. `SystemToolsTests`, `ManagementModuleCatalogTests`, `ManagementPortalPolicyTests` and `PermissionOverridesSectionTests` key on permission strings or `Permissions.List`, never on role names, so none change. The Phase 1 test draft confirmed this by grep.
- **The dashboard.** It is read-only for anyone without `BackgroundJobs.TriggerJobs`: Hangfire hides the trigger, requeue and delete buttons, and its server refuses those commands (proven by `HangfireDashboardTriggerTests` in Phase 1).
- **E2E mock.** The `tests/e2e/mock-api/mock-api-server.ts` permission lines are in Phase 1 ("E2E mock"). No spec changes.

Deferred UI, for the ticket that adds it (#298 or the tax screens): the "SSN on file" indicator, its endpoint and permission, and its entry in the `SsnExposureTests` allowlist.

## Commit plan

One commit per idea, in this order. Each commit holds its code and the tests for it, builds, and passes its own tests plus the existing tests it touches before the next one starts. Stage files by name (never `git add -A`). Every commit message ends with the attribution lines the implementing session is given. File paths and code for each entry are in Phase 1 under the named file headings.

1. **Add the SSN storage and import plan**
   - `docs/plans/ssn-storage-and-import.md`
   - Why: the plan is the source for every later commit.

2. **Require a permission to trigger background jobs**
   - `src/Neba.Api.Contracts/Security/Permission.cs` (`TriggerBackgroundJobs`, `ViewBackgroundJobsDashboard` summary), `src/Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs` (Webmaster gets `TriggerBackgroundJobs`; Manager and TournamentDirector get `ViewBackgroundJobsDashboard`), `src/Neba.Api/BackgroundJobs/HangfireDashboardAuthorizationFilter.cs` (`CanTrigger`), `src/Neba.Api/BackgroundJobs/BackgroundJobConfiguration.cs` (`IsReadOnlyFunc`, `DashboardPath` constant).
   - Tests: `PermissionsTests`, `SecurityRoleSeederTests` (list edits and the two new theories), `HangfireApiDashboardAuthorizationFilterTests`, `HangfireDashboardTriggerTests`.
   - `tests/e2e/mock-api/mock-api-server.ts` permission lines.
   - Why: the SSN backfill must not be startable by every dashboard viewer, and this lands before any job worth guarding exists.

3. **Record who triggers a job from the dashboard**
   - `src/Neba.Api/BackgroundJobs/DashboardTriggerActorFilter.cs`, its registration in `BackgroundJobConfiguration.cs`.
   - Tests: `DashboardTriggerActorFilterTests`; `HangfireDashboardTriggerTests` gains the filter in its `RecurringJobManager` and the `TriggeredBy` assertion (commit 2 lands it without them, since the filter does not exist yet).
   - Why: Hangfire stores no user, so without it the audit trail of the backfill could not name the person who started it.

4. **Add an encryption self-check job**
   - `src/Neba.Api/Encryption/EncryptionSelfCheckJob.cs`, `src/Neba.Api/Encryption/EncryptionConfiguration.cs` (`UseEncryptionSelfCheckJob`), `src/Neba.Api/InfrastructureConfiguration.cs` (that call only).
   - Factories: `tests/Neba.TestFactory/Encryption/TestBowlerPii.cs`, `tests/Neba.TestFactory/Encryption/CountingKeyWrapper.cs`.
   - Tests: `EncryptionSelfCheckJobHandlerTests`, `EncryptionConfigurationTests` (registration).
   - Why: wrap and unwrap must be proven in staging and production before the first SSN is written; staging has no real Software database to dry-run against.

5. **Drop the filter from the unique hash index**
   - `src/Neba.Api/Database/Configurations/EncryptedValueConfiguration.cs` (`HasUniqueHash`, `HashLength` internal).
   - Tests: `EncryptedValueConfigurationTests` (assertion, DisplayName, comment).
   - Why: NULLs are already distinct in PostgreSQL, the filter left the column unquoted, and no migration uses the helper yet.

6. **Add the SSN format rule**
   - `src/Neba.Api/Features/Bowlers/Domain/SsnFormat.cs`.
   - Tests: `SsnFormatTests`.
   - Why: a pure rule the import and the future browser path share; reviewable on its own.

7. **Add the bowler SSN table**
   - `src/Neba.Api/Features/Bowlers/Domain/BowlerSsn.cs`, `src/Neba.Api/Database/Configurations/BowlerSsnConfiguration.cs`, `src/Neba.Api/Database/AppDbContext.cs`, migration `AddBowlerSsns` (+ Designer, snapshot), `src/Neba.Api/Auditing/AuditingConfiguration.cs` (the "not listed on purpose" comment only).
   - Factories: `tests/Neba.TestFactory/Bowlers/BowlerSsnFactory.cs`, `tests/Neba.TestFactory/Infrastructure/SqlCaptureInterceptor.cs`.
   - Tests: `BowlerSsnTests`, `BowlerSsnConfigurationTests`, `BowlerSsnPersistenceTests`; accepted snapshots `AuditClassificationInventoryTests…verified.txt` and `BowlerForeignKeyInventoryTests…verified.txt`.
   - Why: the schema alone, so a reviewer can check keys, cascade, constraints and the audit exclusion before any code writes to it. Cannot ship through `hotfix.yml`.

8. **Guard SSN exposure in contracts and bowler queries**
   - Tests only: `SsnExposureTests` (replaces `HashExposureTests.cs`, which is deleted), `BowlerSsnQueryIsolationTests`, `SensitiveDataLoggingTests` (the production-options test only; the write-log test needs the store and lands in commit 10), and the SQL-capture additions to the existing `NewBowlerTests`, `UpdateBowlerTests`, `WeeklyLegacySyncTests` and `SendBowlerAddressToSoftwareTests` setups.
   - Why: once the table exists, prove that no response carries SSN data and that no existing bowler query reads the table, before any writer lands.

9. **Add the SSN write audit event**
   - `src/Neba.Api/Auditing/BowlerSsnAuditLog.cs`, `src/Neba.Api/Auditing/AuditingConfiguration.cs` (registration, `IAuditScopeFactory`).
   - Factory: `tests/Neba.TestFactory/Bowlers/RecordingBowlerSsnAuditLog.cs`.
   - Tests: `BowlerSsnAuditLogTests`.
   - Why: the repo's first custom audit event; the store depends on it.

10. **Add the bowler SSN store**
    - `src/Neba.Api/Features/Bowlers/Domain/BowlerSsnStore.cs`, `src/Neba.Api/Features/Bowlers/Domain/BowlerSsnMatch.cs`, `src/Neba.Api/ApplicationConfiguration.cs`.
    - Tests: `BowlerSsnStoreTests`, `BowlerSsnAccessTests`, and the write-log test in `SensitiveDataLoggingTests` (that class becomes an integration test then). `tests/Neba.Api.Tests/Encryption/SsnLeakAssertions.cs` lands here, not in commit 11, since both use it.
    - Why: the one door to the table, with the test that keeps it the only door.

11. **Import SSNs from the Software**
    - `src/Neba.Api/Legacy/Bowlers/LegacyBowlerSsnRow.cs`, `src/Neba.Api/Legacy/Bowlers/LegacyBowlerSsnImport.cs`, `src/Neba.Api/Legacy/Bowlers/LegacyBowlerSsnAlerts.cs`, `src/Neba.Api/Legacy/LegacyConfiguration.cs` (register the import only).
    - Factories: `tests/Neba.TestFactory/Legacy/LegacySsnSamples.cs` (samples moved out of `LegacyDecryptorTests`, plus the test-only legacy encryptor), `tests/Neba.TestFactory/Legacy/LegacyBowlerSsnRowFactory.cs`.
    - Tests: `LegacyBowlerSsnImportTests`, `LegacyBowlerSsnAlertsTests`, `LegacyDecryptorTests` (use the moved samples).
    - Why: the decrypt, check, hash, compare and encrypt logic, tested with rows passed in, before any job feeds it.

12. **Add the per-bowler SSN sync job**
    - `src/Neba.Api/Legacy/Bowlers/BowlerSsnSync.cs`.
    - Factory edit: `tests/Neba.TestFactory/Legacy/LegacySoftwareBowlersTable.cs` (`ssn` parameter).
    - Tests: `BowlerSsnSyncJobTests` (including Hangfire serialization).
    - Why: the job must exist before anything queues it.

13. **Queue the SSN job after Software bowler syncs**
    - `src/Neba.Api/Legacy/Bowlers/NewBowler.cs`, `src/Neba.Api/Legacy/Bowlers/UpdateBowler.cs`, `src/Neba.Api/Legacy/BowlerMemberships/BowlerMembershipSyncJob.cs`, `src/Neba.Api/Legacy/Sync/BowlerMembershipWeeklySyncJob.cs`.
    - Test helper: `tests/Neba.Api.Tests/Legacy/LegacyJobClientMocks.cs`.
    - Tests: new tests and `CreateJob` edits in `NewBowlerTests`, `UpdateBowlerTests`, `BowlerMembershipTests`, `BowlerMembershipWeeklySyncTests`, `BowlerNameChangeAuditIntegrationTests`.
    - Why: later Software changes arrive; the helper edits keep the existing strict-mock tests green.

14. **Add SSNs to the weekly legacy sync**
    - `src/Neba.Api/Legacy/Sync/BowlerSsnWeeklySyncJob.cs`, `src/Neba.Api/Legacy/Sync/WeeklyLegacySync.cs`.
    - Tests: `BowlerSsnWeeklySyncJobTests`, `WeeklyLegacySyncTests` (the new table entry).
    - Why: catches any per-bowler call that never landed.

15. **Add the SSN backfill job**
    - `src/Neba.Api/Legacy/Bowlers/BowlerSsnBackfillJob.cs`, `src/Neba.Api/Legacy/LegacyConfiguration.cs` (`UseLegacySsnBackfillJobs`), `src/Neba.Api/InfrastructureConfiguration.cs` (that call).
    - Tests: `BowlerSsnBackfillJobTests`, `LegacyConfigurationTests` (registration, removal without a connection string).
    - Why: the one-time port of every existing SSN, last of the writers, after everything it relies on.

16. **Guard who may handle SSN secrets and job arguments**
    - Tests only: `SsnSecretAccessTests`, `SsnJobArgumentTests`.
    - Why: these name the import, the self-check and the three SSN jobs, so they land once all of them exist.

17. **Document the trigger permission and bowler SSNs**
    - `docs/policies/README.md`, `docs/policies/can-access-management-portal.md` (if it lists holders), `docs/help/management-portal.md`, `docs/ubiquitous-language.md`.
    - Why: policy, help and glossary docs must match the shipped permission and the new term.

18. **Revise the encryption plan for iteration 2**
    - `docs/plans/encryption.md`.
    - Why: its Iteration 2 section describes the superseded design (columns on `bowlers`, the filtered index, the health check, SSN on `LegacyBowlerRow`); see "Docs" in Phase 1 for each change.
