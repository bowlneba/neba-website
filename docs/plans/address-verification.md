# Address verification for bowlers and bowling centers

Let staff check bowler and bowling center addresses against Azure Maps, pick a match and save it with its coordinates, and send a verified US bowler address back to the management software (the Software). GitHub issue #295 (parent #291, milestone v1.5.0). Branch `295-feature-address-verification-for-bowlers-and-bowling-centers`; the pull request targets `release/v1.5.0`.

## Implementing this plan

### Read first

This file is about 15,500 lines. **Do not read it all.** Read, in this order:

1. This section.
2. "Decisions locked in during scoping", including "Confirmed UI flow".
3. The "Commit plan".
4. For the commit you are on, only the sections in the map below. Find them by heading, and find a file's draft by searching for its path in a heading.

Also follow the repository's `CLAUDE.md` and `.github/instructions/pull-request-review.instructions.md`.

### When parts disagree

1. Decisions locked in during scoping (a later date wins over an earlier one).
2. The commit plan, for what lands when.
3. The notes under each code draft, then the code drafts. In Phase 2, "UI code" and "Where the code differs from the functional draft or mockups" win over the functional draft and the mockups. `ApiServicesConfiguration.cs` is drafted twice; the Phase 2 version is current.
4. The functional drafts, for behaviour the code does not settle.
5. GitHub issue #295, its tech lead notes, earlier plans and the glossary. Where a decision says *supersedes*, the old text is wrong.

When a name in the plan does not match the repository, the repository wins: fix the plan as you go.

### State of the drafts

- **None of the code has been compiled, linted or run.** Expect compile errors, analyzer findings and wrong details, especially in the lists headed "not checked" or "not verified".
- A spot check on 2026-12-03 found that the main existing types and helpers the drafts rely on are in the repository.
- Files such as `Bowler.cs`, `BowlingCenter.cs`, `BowlingCenterErrors.cs`, `LegacyConfiguration.cs`, `AppHost.cs`, `appsettings.json`, `IBowlersApi.cs`, `IBowlingCentersApi.cs`, `ManagementGroups.cs`, `ManagementModuleCatalog.cs`, `ManagementPortalConfiguration.cs`, `CacheDescriptors.cs` and `mock-api-server.ts` appear in more than one commit. Take only the part the commit needs.
- Verified snapshot files are not drafted. Review each received file before accepting it.
- The new bUnit and Playwright suites are listed but mostly not written; write them from the test lists. The risk specs, the API content type test, the rewritten portal spec, hosts, factories and the mock are drafted in full.
- Help text and the two new screenshot specs are outlines.

### For every commit

1. Read the commit's entry and its mapped sections.
2. Make the changes yourself, in this session.
3. Build: `dotnet build`.
4. Run that area's tests, not the whole suite. Examples:
   - `dotnet test --project tests/Neba.Api.Tests/Neba.Api.Tests.csproj --filter-class "*BowlerAddress*"`
   - `dotnet test --project tests/Neba.Website.Tests/Neba.Website.Tests.csproj --filter-class "*DirtyFormGuard*"`
   - `npm run test:e2e -- tests/e2e/BowlerAddresses.spec.ts`

   Integration tests need Docker. Report failures, not whole logs.
5. Fix failures. If the code drifted from the plan, update the plan, including its commit entry.
6. Stage this commit's files by name (never `git add -A`) and commit with the entry's subject line and the attribution lines your session gives.
7. Tick the box under "Progress".

Commit 1 includes this file. Include later plan edits and ticks in the commit that caused them.

### Do not

- Do not use subagents. Agents drafted this plan; the session that builds it does the work itself.
- Do not push, open a pull request, run the grant script, change Azure or GitHub secrets, or touch a real Software database without asking.
- Do not log, put in a URL, or send in an alert any address. Do not put the Software write login's name in commit or pull request text.
- Do not let staging write to the live Software database.
- Do not add an int version column, a new index, a new role, a fake geocoder, a Maps subscription key, or an outbox (#56).
- Do not add "never checked" or "changed in the software" notes to list rows.
- Do not weaken or skip the tests for the two biggest risks.

### Before specific commits

| Commit | Before or during it |
| --- | --- |
| 3 | Follow `.claude/skills/add-ef-migration`. Check the migration script adds no `xmin` column; if the tool's output looks odd, stop and tell the product owner. Read `docs/learnings/backend.md`. |
| 5 | Do the Maps role spike ("API layer: verify before relying on it" and "Part A code: not checked"). It needs the real Azure account, so ask the product owner. If the search-only role is refused for `geocode:batch`, ask before granting more. If the API identity cannot be exposed safely, use the one-time role assignment. |
| 6 | Ask the product owner to add `LEGACY_DB_WEBSITE_USERNAME` and `LEGACY_DB_WEBSITE_PASSWORD` for Production and Staging before the next deploy. (Done: both exist in both environments, checked 2026-12-03.) |
| 7 | Read `docs/learnings/hangfire-postgres.md`. The Software column types in the test table helper came from the Software's model, not the live database. |
| 12 | Check early that the body-less resend call works from Refit. |
| 15 | Confirm the redactor runs before `ApiExecutor` reads content through the real registered client. |
| 16 | Write the failing guard test first. |
| 19 | Before building the rest of the page, try the guard in a real browser against a sidebar link, a list row and Back. If it misses one, stop, change the design and tell the product owner. Also check that the sample-era lock and pipeline tests still pass with a real module registered. |
| 21 | Retake the portal help images. Run the full .NET and Playwright suites. |

### Commit to section map

"API" sections are under Phase 1, "UI" sections under Phase 2. Test groups A to I are in "Tests (API)" section 3; UI groups 1 to 9 are in "Tests (UI)". Factories and helpers are in the two "Test support code" sections. Check "Existing tests that will break" (API) and "Existing tests that break" (UI) on each commit.

| Commit | Read |
| --- | --- |
| 1 | Nothing more |
| 2 | "API code: contracts, endpoints, handlers and permissions" (`docs/ubiquitous-language.md`) |
| 3 | "Database layer" 1, 2, 4, 6; "Database code"; "API code: domain, lookup, write-back and configuration" (domain files); groups A, B, F |
| 4 | "Database layer" 3; "API code: domain, lookup, write-back and configuration" (legacy mapping and alerts); group F |
| 5 | "API layer" 3 and 7; "API code: domain, lookup, write-back and configuration" (geography, Azure Maps, AppHost, Bicep); groups E, I |
| 6 | "API layer" 4 and 7; same code section (settings, connection factory, AppHost, workflows, grant script); group I |
| 7 | "API layer" 4; "Database layer" 1 (write-back job); same code section (job and rows); groups A, G; test infrastructure |
| 8 | "Permissions" (decisions); "API layer" 6; "API code: contracts, endpoints, handlers and permissions"; group H |
| 9 | "Database layer" 5; "API layer" 2 and 5; "Database code"; "API code: contracts, endpoints, handlers and permissions"; groups C, D |
| 10 | As commit 9, center files |
| 11 | "API layer" 2, 3; "API code: contracts, endpoints, handlers and permissions"; groups D, H |
| 12 | "API layer" 1, 2; "API code: contracts, endpoints, handlers and permissions"; group D |
| 13 | As commit 12, center files; "Tests for the two biggest risks" (API test) |
| 14 | "API addition: Canadian provinces"; "API addition code: Canadian provinces"; "UI code" E; UI group 1; mock route in "Test support code (UI)" |
| 15 | "API calls, titles, help, authorization"; "UI code" E; API code for `ApiServicesConfiguration.cs`; UI group 2 |
| 16 | "Bowler addresses page" (dirty tracking); "UI code" A; "Guard bug test (write first)"; UI group 3 |
| 17 | "E2E mock"; "Playwright" under "Tests (UI)" |
| 18 | "Shared pieces"; "UI code" A; UI group 5; "Tests added by the code draft"; "Test list additions from the code draft"; factories |
| 19 | "Module registration"; "Bowler addresses page"; "API calls, titles, help, authorization"; "UI code" B and C; UI group 6; bUnit hosts; "Playwright"; "Tests for the two biggest risks"; mockup `bowler-addresses.html` |
| 20 | "Module registration"; "Bowling Centers"; "UI code" B and D; UI groups 4, 7, 8; center hosts; "Tests for the two biggest risks"; mockups `centers.html`, `center-record.html` |
| 21 | "Deleting the samples"; "UI code" B and F; UI group 9; "Fixes to existing tests"; "Playwright" under "Test support code (UI)" |

### Mockups

In `docs/plans/mockups/address-verification/`, all confirmed: `bowler-addresses.html` (commit 19), `centers.html` and `center-record.html` (commit 20). `center-icons.html` records the icon choice (option 6). Open them in a browser. The dark bar at the bottom switches between situations and is not part of the page.

### Progress

- [x] 1. Add address verification plan
- [x] 2. Add address verification terms to the ubiquitous language
- [x] 3. Add address state and row versions
- [x] 4. Keep verified addresses through the Software sync
- [x] 5. Add the Azure Maps address lookup
- [x] 6. Add the Software write login settings
- [x] 7. Send verified bowler addresses to the Software
- [x] 8. Add bowler and center address permissions
- [x] 9. Add bowler address read endpoints
- [x] 10. Add bowling center record endpoints
- [x] 11. Add the address lookup endpoint
- [x] 12. Add bowler address save and resend endpoints
- [x] 13. Add the bowling center address save endpoint
- [x] 14. Add a Canadian provinces list
- [x] 15. Keep address bodies out of website errors and stop unsafe retries
- [x] 16. Re-arm the unsaved-changes guard after a confirmed leave
- [x] 17. Add address routes to the e2e mock
- [x] 18. Add shared address form parts
- [x] 19. Add the bowler addresses page
- [x] 20. Add the bowling center pages
- [x] 21. Remove the sample management modules

## Decisions locked in during scoping

Dated 2026-12-02 unless a heading says otherwise, and confirmed by the product owner. Where a decision departs from #295, its tech lead notes or an earlier plan, it says *supersedes*.

### Scope

- **Critical feature.** It writes personal data into the Software's live database.
- **One pull request, many commits.** Lookup, save and the write-back all ship together. The write-back is off when no write login is configured.
- **First real portal module.** The two sample modules (`src/Neba.Website.Server/Management/Samples/`) are deleted here, with both `Management/Samples` entries in `.github/workflows/sonarcloud.yml` and `SampleExclusionTests`. *Supersedes* #303 and `docs/plans/management-portal.md`, which left this to #303. The placeholder group names "People" and "Tax" go with them.
- **Local lookup** uses the developer's own Azure sign-in (`DefaultAzureCredential`) against the real Maps account, with a role grant. With no account ID configured, the page says lookup is not available. No fake geocoder and no subscription key.
- Not in scope, as #295 says: sponsor addresses (#100), suggestions while typing (#99), importing centers (#37), updating centers in the Software. Also not in scope: editing a center's lanes or status. Its page is where those go later; the portal rule that edits to public things stay on the public page must be settled then.

### Navigation

- Sidebar: **Home**, a **Bowlers** heading with **Addresses**, a dividing line, then **Bowling Centers** as a link of its own with no heading. This needs a module without a group. *Supersedes* the mockups' "People" group and the #293 rule that every module sits in a group.
- Icons: Addresses `home_pin`; Bowling Centers `domain` (office block; changed 2026-12-02, *supersedes* the earlier `storefront` choice). A drawn bowling pin (see `docs/plans/mockups/address-verification/center-icons.html`, option 1) is set aside for tournament work later and is not built here.

### Targets (NFR checkpoint)

- **Performance:** fewer than 20 staff, a few thousand bowlers, a few hundred centers. Lists are paged, filtered and searched in the database. No caching of the portal lists. One map lookup per click, none in bulk, giving up after about 10 seconds.
- **Concurrency:** a save is refused if the record changed since it was opened (optimistic concurrency), and the page reloads it. The write to the Software happens only if its address is still the one last synced.
- **Privacy:** addresses never appear in URLs, logs, telemetry or alerts. Responses are `no-store`. The write login reads and updates only the listed columns, and only `api` can read its password. The existing audit records who changed what.
- **Map service down:** lookup says it is not available. A typed bowler address can still be saved as unverified. A center cannot.
- **Software down:** the website save still succeeds. The write is retried automatically. If it still fails, staff get a Discord alert, and Home and the list show it as not sent, with a way to retry.
- **Retention:** nothing new to delete. Before release, confirm that the Azure Maps terms allow storing results.

### Sync rule

- The sync takes the Software's address only when **the Software's own text has changed since the last sync** (`Bowler.LegacyAddressText`). *Supersedes* #294's rule that any difference replaces the website's address, which would undo a verified address that was never sent (outside the US, too long for the Software, or waiting for a retry).

### Permissions

No new role and no existing policy fits. Four new permissions, two per module:

| Permission | Lets a person | Admin | Webmaster | Manager | Tournament Director |
| --- | --- | --- | --- | --- | --- |
| `Bowlers.ViewAddresses` | Open Bowlers > Addresses and see its Home counts | Yes | Yes | Yes | Yes |
| `Bowlers.VerifyAddresses` | Look up and save a bowler's address, and resend one to the Software | Yes | Yes | Yes | Yes |
| `BowlingCenters.ViewCenters` | Open Bowling Centers and a center's details | Yes | Yes | Yes | No |
| `BowlingCenters.VerifyAddress` | Check and save a center's address | Yes | Yes | Yes | No |

Journalist and Member get none. The public bowling centers page stays anonymous. No two-factor sign-in.

### Confirmed UI flow

1. **Home.** Two lines: "N bowler addresses are not verified" and "N addresses could not be sent to the software", each opening the list with that filter. Centers have no Home line.
2. **Bowlers > Addresses** (list beside the work; mockup `bowler-addresses.html`).
   - Paged list, search by name. Filter drop-down with counts: **Unverified** (default), **No address**, **Can't be verified**, **Not sent to the software**, **Verified**, **All**. Deceased bowlers are left out.
   - Rows show name, the **USBC ID** when the bowler has one (lighter and italic, to tell same-named bowlers apart; nothing when there is none), and city and state. The panel heading shows the ID beside the name. The ID shows on its own, with no "USBC" before it. Only **Not sent** rows carry a note (the reason). No "never checked" or "changed in the software" notes, so no "last address change" date or source is stored.
   - The panel shows the current address and fields: street, unit, city, country, state or province, ZIP or postal code. **Look up** shows matches with confidence. A partial match shows but cannot be picked, with the reason.
   - Staff pick a match (verified) or **Keep what I typed** (unverified). The unit carries over and can be corrected. The button says **Save**; **Skip** moves on without saving. A saved bowler leaves the filtered list and the next one opens.
   - **Can't be verified** is a checkbox under **Keep what I typed**, offered only after a lookup has run (so not when the map service is down). It takes the bowler out of the unverified count into its own filter. A change to that bowler's address from the Software puts it back to unverified.
   - A bowler with no address is not in the unverified count. Under **No address**, staff can type one and look it up.
   - A verified US address is sent to the Software in the background. If it is not sent, the panel says why (failed, with the time and **Try again**; too long; changed in the Software). Addresses outside the US say they are not sent.
   - View only: the address and status, with no fields or buttons.
3. **Bowling Centers.** A paged grid of every center, closed ones marked, searchable by name. Columns: name, city, state, status.
4. **One center.** Name, certification number, status, address and coordinates, phone numbers, email, website, lane ranges. **Check address**: edit fields, **Look up**, pick a match, **Save**. No "keep what I typed", because a center must have coordinates. The public centers page then shows the new address.

### Bowling center verification

- The database requires coordinates on every center, so every center counts as verified. Staff can **check any center's address again** and save a better match (a move, or a wrong map pin). No verified filter and no Home count for centers. *Supersedes* #295's "filter by verified or not" for centers.

### Sending to the Software, storage and map terms

- **A send that never ran** (crash between save and enqueue; no outbox): a send still pending after about 1 hour counts as **Not sent**, with Try again, and no Discord alert. The cutoff must exceed the full automatic retry span.
- **A blank Software address** (including a bowler who never had one there) is written over.
- **A verified US address for a bowler the Software marks with ZIP 99999 is sent.** The mark goes, so the bowler re-enters the Software's 1099 report.
- **Picking a match saves the match's address and coordinates**, as #295 says. **Release blocker:** the product owner reads the Azure Maps section of the Microsoft Product Terms (or gets advice) before release. Planning read only a partial summary: coordinates may be kept while the Azure account is active; other results have storage limits.
  - **Confirmed 2026-12-03:** the product owner keeps this as built, after weighing saving only the coordinates with the typed address. The website's and the Software's databases are both in Azure. The terms check still blocks release; also ask whether sending a center's coordinates in the existing Google Maps directions link is allowed.

### Defaults taken (correct any of these)

- The Software address a write-back replaced is kept (normalized) until the Software shows it again, a new send replaces it, or the bowler is marked deceased.
- The write login also gets SELECT on `Deceased`, so the job refuses a bowler marked deceased in the Software but not yet synced.
- One keyed lock per bowler around the write-back job.

### Lookup and save

- **Coordinates are trusted only from a signed token.** Each pickable match carries a protected token (address and coordinates, one hour). Save sends the token and the unit. A bad or old token is a 422, so the API itself refuses partial matches. It is a short-lived token, not a stored sensitive value, so ADR-0011 does not apply.
- **Pickable matches:** results of type `Address`, without `UpHierarchy`, that form a valid US or Canadian address. Low confidence and `Ambiguous` stay pickable, with the label shown.
- **Keep what I typed with unchanged text on a verified address changes nothing.** Ticking "can't be verified" then is refused (422).
- **Units in Software street lines:** staff move them to the Unit field. The page warns when the typed street has a unit marker that the picked match's street lacks (rule changed in Phase 2, below). No automatic split.

### Technical defaults taken (correct any of these)

- A Software row that cannot be read ends a send as "changed in the Software"; the panel says to fix it there.
- Staff center routes are `GET /bowling-centers/records` and `/bowling-centers/records/{certificationNumber}`. The public `GET /bowling-centers` does not change.
- An unavailable lookup answers 200 with `isAvailable: false`, so nothing retries it.
- The API's Maps role is granted in Bicep after a short spike; if Aspire cannot expose the API identity safely, by a one-time `az role assignment create` per environment. **Spike done 2026-12-03:** the search-only role is refused (403) for `geocode:batch`; the product owner approved **Azure Maps Data Read and Batch Role** (`d6470a16-71bd-43ab-86b3-6f3a73f4e787`), which returned 200 on a non-production account. `aspire publish` before and after shows `api-identity` and every API role assignment unchanged, so it is granted in `maps.bicep`. A what-if against a deployed environment has not been run.
- A bowler with no Software record is never marked as waiting to be sent; the panel says it is not in the Software.
- Supersedes the learnings rule, `BowlerContactExposureTests` and the glossary line that say no endpoint returns a bowler address: the permission-guarded address responses are a named exception. The deceased mark and email are still never returned.

### Defaults added by the code draft (correct any of these)

- Saving a bowling center with a match outside the United States is refused (422, `BowlingCenter.Address.MustBeInUnitedStates`): centers are US only.
- Staff lists show names as "Last, First[, Suffix]" with the legal first name; no nickname.
- Staff list pages default to 25 rows. The address search is debounced on the page rather than given its own rate-limit policy.

### Confirmed with the Phase 1 code

- US-only centers and "Last, First" staff names are confirmed.
- **Fix the website's api client resilience** in this work: a client that passes its own resilience handler replaces the default one, so saves and lookups are not retried. This also lets the documents client's own timeouts apply; test it.
- The address search is debounced on the page.

### Confirmed during Phase 2 (2026-12-02)

- **Unit warning:** warn only when the typed street has a unit marker (apt, unit, `#`, suite, bldg, lot) that the picked match's street lacks. *Supersedes* the earlier "match street is shorter" rule, which would fire on "Street" matched as "St".
- **Canadian provinces** come from a new reference data endpoint. *Supersedes* the Phase 1 route list, which has none.
- **Skip** asks "Discard unsaved changes?" only when field text changed; a mere choice is dropped silently.

Defaults taken in the Phase 2 draft (correct any):

- The open bowler is in the address (`?bowler=`), beside `?filter=` and `?page=`. Search terms stay out, since names would reach request logs.
- Rows are links, not toggle buttons. A blocked Save uses `BlockableButton` with a reason, not `disabled`.
- Hidden "USBC ID" text for screen readers.
- The center grid keeps name, city, state, status; on phones a style override gives Name the width and a "Closed" tag sits beside the name.
- Staff may see a placeholder certification number (`x...`) in a record's URL; the page itself shows it blank.
- Send times show in the viewer's own time zone.

### Confirmed with the Phase 2 code draft (2026-12-02)

- **Try again** (resend) is blocked while the bowler form has unsaved changes, and says why.
- **Skip** shows only after a lookup.
- **State and province drop-downs** show full names; the saved value is the code.
- **Required markers** are the same on both address forms.

### Confirmed with Phase 2 (2026-12-03)

- Phase 2 code is confirmed.
- The two biggest risks (the unsaved-changes guard in a real browser, and refused saves keeping their reason) must have tests: see "Tests for the two biggest risks" under Phase 2.

### Confirmed commit plan (2026-12-03)

- The 21-commit plan under "Commit plan" is confirmed.

### Confirmed while building (2026-12-03)

- **A save or skip that then navigates must not rely on `StateHasChanged()` to update the guard.** Blazor holds the
  render until the event handler first yields, and `NavigationLock` runs before that, so the guard still saw a dirty
  form: Save and Skip prompted "Discard unsaved changes?". The page passes `KeepsForm` a method that reads its edit
  state when asked. Do the same on any center page that navigates after clearing its edit state (commit 20).
- **A portal page still hears the next page's address before it is removed.** With no `?bowler=` in it, the bowler page
  opened the first row and pulled the person back after **Leave**. `OnParametersSetAsync` and any automatic
  `NavigateTo` first check that the path is still the page's own. The center pages need the same check (commit 20).

- A real browser showed that `NavigationLock` misses link clicks (list rows, sidebar, plain links) and browser Back and Forward, on this page and on existing pages such as `/news/new`, because the router renders on the server only. The product owner chose to fix the shared guard with a script, over an interactive router on portal pages (which broke the refusal and no-access tests and would skip the server's permission lock on clicks inside the portal). *Supersedes* the drafts that rely on `NavigationLock` alone.
- The fix is `DirtyFormGuard.razor.js`, `wwwroot/js/navigation-hold.js` (loaded before `blazor.web.js`, since Chrome runs window `popstate` listeners in the order added), `DirtyFormGuard.MayFollow`, and `UnsavedChangesGuard.spec.ts`. It landed as its own commit before commit 19.

## Phase 1: API

### Database layer

#### 1. Optimistic concurrency

**Recommendation: Postgres `xmin` on both `Bowler` and `BowlingCenter`.**

Why not an int column like `Series.Version`:

- `BowlerWeeklySyncJob.Updated` and `UpdateBowlerSyncJob.SaveUpdateAsync` set `EntityState.Modified`, so the sync writes **every** bowler column from what it loaded. Without a token that every writer moves, a sync can undo a website save or wipe the write-back state.
- `xmin` moves on any row update: sync, write-back job, `ExecuteUpdate`, hand SQL, and the LINQPad port, whose scaffolded model would never bump an int.
- An int needs a bump in every mutator, and `ApplyLegacyUpdate` sets properties directly.
- `Series` chose an int because child-only changes leave `xmin` alone. Here the address, mark and send state all sit on the owner's row. Center phones and lanes are child rows, but #295 does not edit them. Whoever adds lane editing must revisit this (say so in a configuration comment).

Cost: unrelated updates (a name sync, the write-back job setting its status) also refuse a stale page once. The page reloads, so this is acceptable.

**Changes**

- `Features/Bowlers/Domain/Bowler.cs`, `Features/BowlingCenters/Domain/BowlingCenter.cs`: add `uint Version { get; private set; }`.
- `BowlerConfiguration.cs`, `BowlingCenterConfiguration.cs`: map it as a row version on `xmin` (`IsRowVersion()`). Name the column `xmin`, type `xid`, explicitly if the snake-case convention renames it.
- Save handlers: compare the loaded `Version` with the page's and return `Error.Conflict`, as `Series.EnsureVersion` does. Catch `DbUpdateConcurrencyException` for the gap between load and save and return the same error (pattern: `Features/Series/SeriesConcurrency.cs`).
- Detail DTOs carry `Version` as `uint`.
- "Try again" (resend) needs no page version: it checks the current state, and the token covers races.

**Existing writers on a conflict**

| Writer | Today | Change |
|---|---|---|
| `UpdateBowlerSyncJob.SaveUpdateAsync` | Catches `DbUpdateException` (base of the concurrency one), saves the deceased mark alone, rethrows; Hangfire retries and reloads | None needed. Contact alerts post before the save, so a retry may repeat one |
| `UpdateBowlerSyncJob`, rejected-name branch | Throws; retry | None |
| `BowlerWeeklySyncJob.SaveChunkAsync` | Chunk fails, then each row reloads and saves alone | **Add one more reload and retry for `DbUpdateConcurrencyException` in the per-row loop.** Otherwise a second clash is alerted as "fix the data in the Software" |
| `BowlerWeeklySyncJob.TrySaveDeceasedMarkAsync` | Logs and moves on | None; next run rereads deceased rows |
| `BowlerMembershipSyncJob`, `BowlerMembershipWeeklySyncJob` | Insert or change membership rows, or create bowlers; the existing bowler row is not updated | None. Prove with a test |
| `NewBowlerSyncJob` | Insert only | None |
| Hall of Fame, tournament, stats and award jobs | Read bowlers; found no bowler update | None |
| New write-back job | n/a | See below |

**Write-back job (Legacy)**

- After the Software `UPDATE` succeeds, the website save must survive a conflict: reload, reapply, retry a few times, then throw. A rerun is safe because the Software row already holds the new address.
- If staff saved a newer address in between, still record what was **written** as `LegacyAddressText`, leave the status `Pending`, and let the newer job send it.
- Marking `Failed` after the last retry needs the same reload and retry.
- Take a keyed lock per bowler (`IKeyedLockProvider`) around the job, so two sends cannot interleave. A sync landing between the Software write and the website save is harmless unless the website address changed again in that gap; the lock does not close that gap, which is very small.

#### 2. New stored state on Bowler

Smallest shape: four scalar columns plus one SmartEnum. A nullable owned or complex type adds EF risk for no gain.

| Property | Column | Type | Meaning |
|---|---|---|---|
| `AddressCannotBeVerified` | `address_cannot_be_verified` | `boolean not null default false` | Staff mark |
| `SoftwareAddressStatus` | `software_address_status` | `integer null` | Null: nothing outstanding. `Pending`, `Failed`, `TooLong`, `ChangedInSoftware` |
| `SoftwareAddressStatusAt` | `software_address_status_at_utc` | `timestamptz null` | When the status was set; for `Failed`, the last attempt |
| `SoftwarePreviousAddressText` | `software_previous_address_text` | `varchar(150) null` | Normalized Software text that the last successful write-back replaced; `''` if it was blank |

- New SmartEnum in `Features/Bowlers/Domain` (queries filter on it, so it cannot live in `Legacy`).
- Check constraint: status and its time are both null or both set.
- No "sent" value, no attempt count, no "last address change" date or source.

**State changes (domain methods)**

| Event | Cannot-verify | Status | Previous text |
|---|---|---|---|
| Website saves any new address | cleared | cleared; `Pending` if verified, US, the bowler has a `LegacyId` and write-back is configured | kept |
| Staff mark "can't be verified" | set (only with a street and no coordinates) | n/a | kept |
| Sync **replaces** the address | cleared | cleared | per revert rule below |
| Software text changes but matches the website address | kept | cleared | per revert rule |
| Write-back succeeds | n/a | cleared | old `LegacyAddressText` (or `''`), only if it differs from the written text, so a retry cannot overwrite it |
| Write-back fails for good / too long / Software changed | n/a | `Failed` / `TooLong` / `ChangedInSoftware` | unchanged |
| `MarkDeceased()` | cleared | cleared | cleared |

- Non-US addresses never get a status, so they are never "not sent". The panel derives "not sent outside the US" from the country.
- Retry is offered for `Failed` (and stale `Pending`) only. `TooLong` needs a shorter address. `ChangedInSoftware` waits for the sync.
- **Revert alert:** when a row's normalized text (or blank, against `''`) equals `SoftwarePreviousAddressText` and differs from `LegacyAddressText`, add a new `LegacyContactProblem.OldAddressReturned`, then clear the previous text. Check this **before** the switch on address kind, so unreadable, stand-in and blank rows count. The sync then applies the row by the normal rule. The alert carries the legacy ID only. In the weekly job, an alert can be lost if the post fails after the save (already accepted for stand-ins).
- Locally, with no write connection, do not set `Pending` (the handler passes this in).

#### 3. Sync rule (`Legacy/Bowlers/LegacyBowlerMapping.ApplyAddress`)

New rule for a readable row: if its text equals `LegacyAddressText` **and** the website has an address, do nothing. Otherwise save the text; if the website's normalized address equals it, keep the website address and coordinates; if not, replace it (no coordinates).

| Case | Behaviour |
|---|---|
| `LegacyAddressText` null | No Software address ever seen, so any readable one counts as changed. A matching website address is kept; a different one is replaced. This covers a bowler whose Software row was blank and whose address staff typed: blank rows change nothing, and a later Software entry wins |
| Blank row | Unchanged: nothing applied, saved text kept (plus the revert check) |
| Unreadable row | Unchanged: reported, saved text not updated, address, mark and status kept |
| Stand-in row | Already compares text. Never replaces the address; alerts when changed (or when there is no website address); saves the text. Mark kept; status cleared only if the text changed |
| Deceased bowler or row | Returns early as now; `MarkDeceased` clears all new state; nothing is sent |
| Software A, blank, A | No change; the website keeps its own |

Any change to status or previous text must set `Changed = true`, or the jobs skip the save.

**After a successful write-back,** `LegacyAddressText` must equal `LegacyContactMapping.Normalize` of the **row values actually written** (joined street and unit, city, state, ZIP), not of what the Software held before. Build one set of row values and use it for both the `UPDATE` and the text, so any trimming or cutting cannot make the next sync read a change. The "row already holds the new address" path sets it the same way.

The `UPDATE ... WHERE` needs raw column values, and we store only normalized text. So the job reads the row, compares normalized text with `LegacyAddressText`, then updates with the raw values just read in the `WHERE`.

No backfill: `data-migration/v1.5.0- Bowler Contact Port.linq` (in the repository) sets `legacy_address_text` for every readable and stand-in row. **Confirm it has run in an environment before staff use the page there.**

#### 4. BowlingCenter

- `BowlingCenter.Address`: `init` becomes `{ get; internal set; }`, so `BowlingCenterFactory`'s initializer still compiles. Change it only through `VerifyAddress` (domain), which requires coordinates.
- Configuration: coordinates stay `.IsRequired()`. Only the row version is added.
- The load for save must call `IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])`, or closed centers read as not found.
- Cache: evict tag `neba:bowling-centers` (the public list is cached 7 days). `GetTournament`, `ListTournamentsInSeason`, `GetSeries` and `ListSeriesFinales` also read center city and state; check which are cached and evict their tags.

#### 5. Query shapes

All: `AsNoTracking`, project to a DTO owned by its use case, no cache. Paged queries implement `IPaginationQuery`, return `PagedResult<T>` and use `ApplyPagination`; the response is `PaginationResponse<T>`.

**Shared predicates** (bowlers, always `!IsDeceased`). Put them in one place in the `Features/Bowlers` root namespace, so list and counts cannot drift.

| Filter | Predicate |
|---|---|
| has address | `Address != null && Address.Street != ""` |
| Unverified | has address, no coordinates, not marked |
| No address | not has address (null **or** empty street) |
| Can't be verified | has address, no coordinates, marked |
| Verified | has address, coordinates |
| Not sent | status in (`Failed`, `TooLong`, `ChangedInSoftware`), or `Pending` older than the cutoff (about 1 hour; see Decisions) |
| All | living |

- Unverified + No address + Can't be verified + Verified = All. Not sent is a subset of Verified (the mockup totals agree: 1,550).
- **Region-only counts as No address.** Only deceased bowlers should have one, and they are excluded, but the empty-street test also covers a stray one.
- Pass "now" from `TimeProvider` for the pending cutoff.

**Address list:** filter, then search; `CountAsync`; order by last name, first name, then ID as tie-break; page; project ID, `Name`, `UsbcId`, city, region, status and status time. No street, since rows show name, USBC ID, city and state.

**Search:** `ILike` with the escape character `"\\"`, with `\`, `%` and `_` escaped. `SearchBowlersQueryHandler` already matches "first last" and "nickname last" with suffixes. The new slice cannot depend on that use-case folder, so move the pattern building (and ideally the predicate) to a shared spot in `Features/Bowlers`. Also match "last, first", since the rows show names that way.

**Counts:** one round trip over living bowlers: project each to booleans (has address, has coordinates, marked, not sent), then group by a constant and count each. An empty result means all zeros. Counts ignore the search text. The two Home counts (Unverified, Not sent) reuse this query and project down; no second query.

**One bowler's address:** by `BowlerId`, living only (deceased reads as not found): name, USBC ID, the address fields, coordinates, status, status time, `Version`. Never `LegacyAddressText` or the previous text.

**Center list:** ignore `OpenCentersFilter` by name; optional `ILike` on `Name` with the escape; order by name then certification number; page; project certification number, name, city, region, status as a string. The public `ListBowlingCentersQuery` already has that name, so name this one for the staff use (`ListBowlingCenterRecords`).

**One center:** ignore the filter; by certification number: name, number, status, address with coordinates, phones, email, website, lane ranges, `Version`. Two small child collections in one query are fine at these sizes.

**Indexes: add none.** At a few thousand bowlers and a few hundred centers, scans take milliseconds; a leading-wildcard `ILike` cannot use a B-tree; the filters are low-selectivity. The existing `(LastName, FirstName)` index helps ordering. Revisit with `pg_trgm` only at tens of thousands of rows (as `docs/learnings/backend.md` says).

#### 6. Migration

**Name:** `AddAddressVerification` (`AppDbContext`, `Database/Migrations/`).

- `app.bowlers`, in this order (reorder by hand): `address_cannot_be_verified`, `software_address_status`, `software_address_status_at_utc`, `software_previous_address_text`; then the check constraint. `Down` drops them.
- `xmin` on `bowlers` and `bowling_centers`: a system column, so **no DDL should run**. The model snapshot will change. Check `migrations script` output for any `ADD ... xmin` and stop if present.
- Defaults: `false` for the mark; the rest nullable. **No backfill.** Existing rows keep all data.
- Add a new migration; do not edit `20261202004524_AddBowlerContactAndDeceased`.
- It cannot ship through `hotfix.yml`.
- The Software write login and its `GRANT` script are not part of this migration. The user must run the script before deploy.

**Personal data:** `[PersonalData]` on `SoftwarePreviousAddressText`. The mark, status and time stay unclassified (public in audit): they hold no address. `Address` on bowlers is already `[PersonalData]`; center addresses stay public. `SlowQueryInterceptor` logs SQL text, not parameter values.

**Audit inventory:** `AuditClassificationInventoryTests...verified.txt` gains four bowler rows (one Personal, three Public), an `xmin` row for `Bowler` and `BowlingCenter`, and possibly one for owned `Name` (see Not checked). No new audited types. The bowler foreign-key inventory does not change.

#### 7. Tests

**Integration, Postgres**
- Bowler configuration: new columns round-trip, including each status and null; check constraint rejects a half-set pair.
- Concurrency, bowler and center: two contexts, second save throws; the token changes after save; a stale page version is detectable; a change to `Name` alone saves cleanly with the table split.
- Adding a membership to a loaded bowler succeeds after the bowler row changed elsewhere, and leaves `Version` alone.
- `ExecuteUpdate` or raw SQL on the row moves the token.
- Center: address replacement round-trips, on a closed center too; saving without coordinates fails.
- Migration test (copy `AddArticleAnnouncedAtMigrationTests`): existing bowlers and centers survive with defaults; `xmin` reads.
- List and counts: every filter, including null address, region-only, deceased excluded, non-US verified, each status, pending on both sides of the cutoff; the sum identity; empty table; paging with equal names; wildcard characters in search, bowler and center.
- Center queries include closed centers; detail loads phones and lanes.

**Sync and write-back**
- Unchanged text keeps a verified or unsent website address; changed text replaces it and clears mark and status; changed text that matches keeps coordinates.
- Null saved text; blank, unreadable, stand-in and deceased rows.
- Revert alert, once, for readable, unreadable and blank old text.
- Round trip: write back, then weekly sync changes nothing.
- A conflict in the update job retries cleanly; a conflict in the weekly job retries without a failure alert.
- Write-back website save survives a concurrent change.
- The grants and SQL Server cases in the tech lead notes.

**Unit / inventory:** add the previous text to `BowlerColumnClassificationTests`; accept the new inventory snapshot; domain tests for the state table; `MarkDeceased` clears the new fields.

#### Where the database design differs from the code before this work

- `ApplyAddress` today replaces the website address on any difference from it. The new rule changes this, and existing tests in `LegacyBowlerMappingTests`, `UpdateBowlerTests` and `WeeklyLegacySyncTests` may assert the old one.
- **`BowlerContactExposureTests` and `docs/learnings/backend.md` ("The website returns no address...") conflict with #295.** The test needs a narrow, named allow list for the permission-protected address responses; deceased marks stay banned. The plan should say so.
- `BowlingCenter.Address` is `init`, and its coordinates are required only by configuration.
- Neither entity has a concurrency token, and both sync jobs write all bowler columns.
- The `Bowler` class and property comments say addresses come from the Software through `/legacy`; they need updating.
- The tech lead grant list (ID plus written columns) has no `Deceased`. The job refuses a row deceased in the Software but not yet synced, so the login also gets SELECT on it.
- "Update only if the Software still equals the one last synced" needs the read, compare, raw-value `WHERE` steps in section 3.

#### Not checked

- Nothing built, tested or run against a database. The EF and Npgsql points below rest on memory, not current docs.
- Npgsql 10 mapping of `uint` row version to `xmin` with the snake-case convention, and what `dotnet ef` 11 generates against EF 10 for it (the known version mismatch: stop and report if output looks odd).
- Whether EF needs or adds a shadow token on the table-split owned `Name`.
- EF translation of null checks on the optional complex `Address` and nested `Coordinates`, including inside the grouped counts. A fallback is to test `Street` and `Latitude` for null.
- Software column lengths for city and ZIP, and its coordinate and verified columns beyond what the earlier plan lists (since checked against the Software's model; see "Test support code: not checked"). City over the Software's limit would need its own "too long" case.
- Whether the Software's save always stamps `Audit_UpdatedTimestamp` or calls `/legacy/bowlers/update`; the revert alert depends on one of them.
- Which tournament and series cache tags hold center city and state.
- LINQPad scripts beyond a search for bowler and center writes.
- `docs/learnings/hangfire-postgres.md` was not read; read it before drafting the write-back job. No child entity is added.

### API layer

#### 1. Domain

**Edit `Api/Features/Bowlers/Domain/Bowler.cs`** (state from the database draft; fix the class and property comments):

| Method | Does |
|---|---|
| `ChangeAddress` (exists; sync and website) | Also clears the mark, status and status time |
| `VerifyAddress(address, writeBackAvailable, now)` | Needs coordinates; changes the address; if write-back is available, US and `LegacyId` set: `Pending`, time, raises the event |
| `KeepTypedAddress(address, cannotBeVerified)` | Address without coordinates; optional mark (needs a street); the same text as a verified address changes nothing |
| `RetrySoftwareSend(writeBackAvailable, now)` | Only from `Failed` or stale `Pending`; sets `Pending` and raises the event |
| `RecordSoftwareAddressWritten(writtenText, stillCurrent)` | Saves previous text (only if different, `''` for blank) and `LegacyAddressText`; clears status only if `stillCurrent` |
| `MarkSoftwareSendFailed / TooLong / ChangedInSoftware(now)` | Set status and time |
| Sync-only internals | Clear status; clear previous text |
| `MarkDeceased` | Clears all new state |

- The stale-pending cutoff (1 hour) is one constant in the domain, used by `RetrySoftwareSend` and the query predicates.
- "Now" and "write-back available" are passed in. The domain never reads configuration.
- **New** `Domain/SoftwareAddressStatus.cs` (SmartEnum) and `Domain/BowlerAddressSendRequested.cs` (event, `BowlerId` only).

**Edit `BowlingCenters/Domain/BowlingCenter.cs`:** `VerifyAddress(address)` requires coordinates. **New** `BowlingCenterErrors.cs`.

**Errors**

| Code | Type |
|---|---|
| `Bowler.NotFound` (also deceased) | 404 |
| `Bowler.Address.ConcurrentChange` | 409 |
| `Bowler.Address.SendNotRetryable` (wrong state, or write-back off) | 409 |
| `Bowler.Address.CoordinatesRequired`, `Bowler.Address.CannotBeVerifiedHasCoordinates` | 422 |
| `BowlingCenter.NotFound` | 404 |
| `BowlingCenter.Address.ConcurrentChange` | 409 |
| `BowlingCenter.Address.CoordinatesRequired` | 422 |
| `Address.MatchNotValid` (bad or expired token) | 422 |
| existing `Address.*` | 422 |

**Units.** The lookup sends `Street` only. `Unit` never goes to the map. Save joins the request's unit onto the token's address in `Address.Unit`. `LegacyContactMapping.Normalize` and the write-back join street and unit with one space.

#### 2. Use cases and endpoints

Every endpoint is `internal sealed`, version 1.0, with `WithName`, `WithTags("Admin")`, all codes declared (plus the group's 429 and 500) and an explicit policy. None uses an `ICachedQuery`.

**`no-store`:** the API has no mechanism for it today. Add one small shared endpoint pre-processor (for example `Api/NoStorePreProcessor.cs`) that sets `Cache-Control: no-store`, and apply it to all endpoints below, centers included.

**Audit bodies (important).** `Audit.WebApi` stores request and response bodies of every non-GET call. Mark every street, unit, city, region, postal code, formatted address, coordinate and token property in the lookup and bowler save contracts `[PrivateData]`, so the scrubber drops them. The EF audit still records who changed what (masked). `[PersonalData]` would keep first characters, which breaks "never in logs".

| Use case folder | Route | Policy | Success | Errors |
|---|---|---|---|---|
| `Bowlers/ListBowlerAddresses` | `GET /bowlers/addresses?filter=&search=&page=&pageSize=` | `Bowlers.ViewAddresses` | 200 paged | 400, 401, 403 |
| `Bowlers/GetBowlerAddressCounts` | `GET /bowlers/addresses/counts` | `Bowlers.ViewAddresses` | 200 (zeros) | 401, 403 |
| `Bowlers/GetBowlerAddress` | `GET /bowlers/{bowlerId}/address` | `Bowlers.ViewAddresses` | 200 | 400, 401, 403, 404 |
| `Bowlers/SaveBowlerAddress` | `PUT /bowlers/{bowlerId}/address` | `Bowlers.VerifyAddresses` | 204 | 400, 401, 403, 404, 409, 422 |
| `Bowlers/ResendBowlerAddress` | `POST /bowlers/{bowlerId}/address/software-sends` | `Bowlers.VerifyAddresses` | 202 | 400, 401, 403, 404, 409 |
| `AddressLookups/LookUpAddress` | `POST /address-lookups` | `CanLookUpAddresses` | 200 | 400, 401, 403 |
| `BowlingCenters/ListBowlingCenterRecords` | `GET /bowling-centers/records?search=&page=&pageSize=` | `BowlingCenters.ViewCenters` | 200 paged | 400, 401, 403 |
| `BowlingCenters/GetBowlingCenterRecord` | `GET /bowling-centers/records/{certificationNumber}` | `BowlingCenters.ViewCenters` | 200 | 400, 401, 403, 404 |
| `BowlingCenters/SaveBowlingCenterAddress` | `PUT /bowling-centers/{certificationNumber}/address` | `BowlingCenters.VerifyAddress` | 204 | 400, 401, 403, 404, 409, 422 |

Each folder holds Endpoint, Summary, Query or Command, Handler and its own DTO; a `RequestValidator` wherever 400 is listed. GETs with parameters use an internal `[BindFrom]` request class. New `Features/AddressLookups/AddressLookupsEndpointGroup.cs`. The center list query is `ListBowlingCenterRecords`.

**Shared files in the `Features/Bowlers` root**
- `BowlerAddressFilter.cs`: SmartEnum with `unverified` (default), `noAddress`, `cannotBeVerified`, `notSent`, `verified`, `all`.
- `BowlerAddressPredicates.cs`: used by list and counts, so they cannot drift.
- `BowlerNameSearch.cs`: LIKE escaping and name expressions, taken from `SearchBowlersQueryHandler` (edit it to use this). Add "last, first" for the address list only, so public search does not change.
- `ISoftwareAddressWriteBack.cs`: `IsEnabled` only. Implemented in `Legacy`, like `IPlacementPlaySource`.

**Behaviour**
- **List:** rows carry bowler ID, name, USBC ID (nullable), city, region, send status and time. Validator: known filter, page at least 1, page size 1 to 100, search length cap.
- **Counts:** one endpoint serves both the filter drop-down and Home, which picks `unverified` and `notSent`. Numbers only. The list response carries no counts.
- **One address:** name, USBC ID (nullable), address fields, coordinates, `cannotBeVerified`, `softwareSendStatus` (SmartEnum `.Name`), status time, `isNotSent`, `canRetrySend`, `version`. The API computes the two flags so the website needs no cutoff. Never the Software texts.
- **Save bowler:** input is `version`, `unit`, `cannotBeVerified`, and exactly one of `matchToken` or typed fields. Validator: exactly one; the mark only with typed; lengths street 100, unit 50, city 50, region 2, postal 10; country `US`/`CA` and region by `.Value`; messages never echo values. The handler loads the living bowler, compares `Version`, unprotects the token or builds `Address.Create`, calls the domain, saves, and turns `DbUpdateConcurrencyException` into the same 409. No cache eviction: no cached public read of bowler addresses was found.
- **Resend:** no body or version. Domain decides; the concurrency exception gives 409.
- **Event publish fails after commit:** the request returns 500 although the save held. A resend of the save gets 409, the page reloads, and after 1 hour the row shows Not sent. This matches the "never ran" decision.
- **Center save:** input is `version`, `matchToken`, `unit`. No typed path. Load with `IgnoreQueryFilters([OpenCentersFilter])`.
- **Center cache:** evict `neba:bowling-centers` and add that tag to `Tournaments.ListForSeason` and `Tournaments.TournamentDetail` in `Api/Caching/CacheDescriptors.cs`. They embed center city and state and lack it; `Series.Detail` and `ListFinales` already carry it. Entries cached before the deploy age out (or evict `neba:tournaments` on center save instead, which needs no descriptor change but clears more).

#### 3. Address lookup (geocoder)

**New**
- `Api/Geography/IAddressGeocoder.cs`: one method, search a query (street, city, region, postal, country), returns `ErrorOr` of matches; "not available" is an error. Types `AddressSearch`, `AddressMatch` beside it, so #100 and #37 can reuse them.
- `Api/Geography/AddressMatchProtector.cs` plus interface (takes `TimeProvider` and checks the one-hour expiry itself).
- `Api/AzureMaps/`: `AzureMapsGeocoder`, `AzureMapsGeocodingSettings` (`AzureMaps:AccountId`), `AzureMapsAuthorizationHandler` (adds `x-ms-client-id` and a bearer token for scope `https://atlas.microsoft.com/.default` from one singleton `DefaultAzureCredential`), wire records, `AzureMapsConfiguration` (`AddAzureMaps()`, called from `InfrastructureConfiguration`).

**HttpClient, not a package.** NuGet lists `Azure.Maps.Search` only as betas (newest `2.0.0-beta.5`). Whether a beta targets `2026-01-01` was not checked.

**Request and mapping**
- `POST geocode:batch?api-version=2026-01-01`, one `batchItems` entry: `addressLine` (street without unit), `locality`, `adminDistrict`, `postalCode`, `countryRegion`, `top` 5.
- Swap `[longitude, latitude]` into `Coordinates.Create`.
- Street from `addressLine` (else number plus name), city from `locality`, region from `adminDistricts[0].shortName`.
- `isPartial` when `matchCodes` holds `UpHierarchy`. Pickable per the decisions (street addresses only); only pickable matches get a token.
- Item `error`, non-success status, timeout, unreadable body, token failure or no account ID: unavailable. No features: available, empty list.

**Resilience.** `AddServiceDefaults` gives every client the standard handler (30 s total, retries including POST). Remove it with `RemoveAllResilienceHandlers()` (see `DiscordConfiguration`) and add one: about 4 s per attempt, 1 retry, 10 s total.

**Logging and telemetry**
- OpenTelemetry HttpClient instrumentation and client factory logs record method, URL and status. The URL holds only the API version. Neither records bodies. Trace-level client logging can list headers; keep this client at the default level.
- Never log bodies, the map's `error.message`, or exception text from parsing. Log status, error code and exception type.
- The handler tracing decorators record type names, error codes and descriptions, not query contents.

**LookUpAddress use case.** A query returning `ErrorOr`. Input: street, unit (echoed back, never sent to the map), city, region, postal code, country. Validator: street and region required, city or postal code required, lengths as above. Response: `isAvailable`, `matches[]` with formatted address, street, city, region, postal code, country, latitude, longitude, confidence, `isPartial`, `canBeSelected`, `matchToken`. The endpoint answers "unavailable" with 200 and `isAvailable: false`. No new rate limit: one call per click, fewer than 20 staff.

#### 4. Write-back

**Enqueue.** `VerifyAddress` or `RetrySoftwareSend` raises `BowlerAddressSendRequested`; the interceptor publishes it through `IDomainEventPublisher`. Nothing else enqueues. With write-back off, no `Pending` and no event.

**New in `Api/Legacy/`**
- `LegacyWriteConnectionFactory.cs`: builds from `Legacy:ConnectionString` with `SqlConnectionStringBuilder`; sets user and password; clears integrated security and `Authentication`. Its own type, never registered as `IDbConnection`.
- `LegacySoftwareAddressWriteBack.cs`: `IsEnabled` = connection string, write user and password all set.
- `Bowlers/SendBowlerAddressToSoftware.cs`: the one `IDomainEventJob<BowlerAddressSendRequested>`, under `LegacyActor`.
- `Bowlers/LegacyAddressWriteRow.cs` (the one set of values used for both `UPDATE` and text) and a sanitized `LegacyAddressWriteException`.

**Job steps**
1. Take lock `bowler-address-send:{bowlerId}` (job wait 60 s); then load.
2. Stop unless living, `Pending`, verified, US, with `LegacyId`.
3. Build values: street plus unit, city, state, ZIP digits, verified 1, coordinates rounded to 5 places.
4. Street over 50 or city over 50: `TooLong`; no Software call.
5. Read the row through the **write** login.
6. Outcomes:

| Row | Result |
|---|---|
| Missing | `Failed`, alert, no further retry |
| `Deceased` | `ChangedInSoftware`; the sync mark then clears it |
| Already equals the target text **and** coordinates and verified mark | Success, no write |
| Blank (street, city, ZIP all blank), or text equals `LegacyAddressText`, or text equals the target but coordinates or mark differ | `UPDATE` |
| Anything else | `ChangedInSoftware` |

A 99999 row follows the same rules: written over when it matches the saved text.

7. `UPDATE` with the raw street, city, state and ZIP just read, plus `Id` and `Deceased = 0`, in the `WHERE`. One row: success. None: read once more; target already there means success, else `ChangedInSoftware`.
8. Success: `LegacyAddressText` = `Normalize` of the values written. `stillCurrent` is false if the website address moved on; then status stays for the newer job. Save with reload and retry on concurrency (3 tries), for every status save.

**Retries and the alert**
- Global retry (3 attempts, a few minutes in all, well under the 1 hour cutoff). A per-method `AutomaticRetry` would stack with the global wrapper, and attributes on the implementation are not seen for an interface job.
- **New** `Api/BackgroundJobs/IJobAttempt.cs` (is this the last attempt?), read from `AmbientJobConsole.Context`'s `RetryCount` and `HangfireSettings`.
- Earlier attempts rethrow. On the last: mark `Failed`, post through `IManualInterventionNotifier`, and return, so the generic filter posts no second alert. Hangfire then shows the job as succeeded. If marking or posting throws, the generic alert and the stale-pending rule cover it.
- Catch every `SqlException` and rethrow with the error number only, without the inner exception. SQL Server messages can quote values, and Hangfire, logs and the generic Discord alert would keep them.
- Alerts name the legacy bowler ID and reason only. Alert on `Failed`, a missing row and `TooLong` (tech lead: "alert staff"). Not on `ChangedInSoftware`.

**Settings and deploy**
- Edit `LegacySettings` (`WriteUsername`, `WritePassword`) and `LegacyConfiguration`: required outside Development; write user must differ from the read user in the connection string; validate on start.
- Edit `AppHost.cs`: both go in `piiSecrets` (`legacyWriteUsername`, `legacyWritePassword`). Map `LEGACY_DB_WEBSITE_USERNAME` / `LEGACY_DB_WEBSITE_PASSWORD` in `cd.yml`, `hotfix.yml`, `staging.yml`; update the table and secret count in `docs/learnings/aspire-deploy.md`. Staging's connection string must stay a copy or the placeholder.

**Architecture test:** only the job depends on `LegacyWriteConnectionFactory` (registration excepted).

**Grant script** (product owner runs it on every copy, before deploy; keep the real login name out of public text):

```sql
GRANT SELECT ON dbo.Bowlers (Id, MailingAddress_Street, MailingAddress_City, MailingAddress_State,
    MailingAddress_Zip, MailingAddress_Latitude, MailingAddress_Longitude, MailingAddress_Verified, Deceased)
    TO [<write-user>];
GRANT UPDATE ON dbo.Bowlers (MailingAddress_Street, MailingAddress_City, MailingAddress_State,
    MailingAddress_Zip, MailingAddress_Latitude, MailingAddress_Longitude, MailingAddress_Verified)
    TO [<write-user>];
```

Add user creation if it does not exist, no role membership, and the checks from `docs/learnings/backend.md` (including a refused SSN read and name update).

**Sync changes**
- `LegacyBowlerMapping.ApplyAddress`: the new rule and table in the database draft; the revert check before the switch on kind; every status or previous-text change sets `Changed`.
- Add `LegacyContactProblem.OldAddressReturned`. Edit `LegacyContactAlerts.Body`: its opening "the website kept its own" is untrue for this one, since the website takes the old address. Say staff should check and verify again.
- `LegacyContactMapping`: expose `Normalize` for the written values, and the blank test.
- `BowlerWeeklySyncJob.SaveChunkAsync`: one more reload and retry on `DbUpdateConcurrencyException`.

#### 5. Contracts and Refit

New folders under `Contracts/`, records with XML `<summary>` and `<example>`:

| Interface | Methods | Types |
|---|---|---|
| `IBowlersApi` | list, counts, get, save, resend | `BowlerAddressListItemResponse`, `BowlerAddressCountsResponse`, `BowlerAddressResponse`, `SaveBowlerAddressRequest`/`Input`, `TypedAddressInput` |
| `IBowlingCentersApi` | list records, get record, save address | `BowlingCenterRecordSummaryResponse`, `BowlingCenterRecordResponse` (name, number, status, address, coordinates, phones, email, website, lane ranges, version), lane range response, `SaveBowlingCenterAddressRequest`/`Input` |
| new `AddressLookups/IAddressLookupsApi` | look up | `LookUpAddressRequest`, `LookUpAddressResponse`, `AddressMatchResponse` |

Also `BowlerAddressFilterValues` constants, `PaginationResponse<T>` for both lists, 204 methods as `Task<IApiResponse>`, and `version` as `uint`.

#### 6. Permissions and policies

- `Contracts/Security/Permission.cs`: `ViewBowlerAddresses` (`Bowlers.ViewAddresses`), `VerifyBowlerAddresses` (`Bowlers.VerifyAddresses`), `ViewBowlingCenters` (`BowlingCenters.ViewCenters`), `VerifyBowlingCenterAddress` (`BowlingCenters.VerifyAddress`); `AddressLookupPermissions` (both verify ones) and `CanLookUpAddressesPolicyName`.
- `PolicyExtensions.AddNebaPolicies()`: register it. Never the portal policy.
- `SecurityRoleSeeder`: Admin automatic; Webmaster and Manager all four; Tournament Director the two bowler ones.
- `docs/policies/README.md`: four `Permission:` rows and `CanLookUpAddresses`; new `docs/policies/can-look-up-addresses.md`.
- `BowlerContactExposureTests`: allow exact type and property pairs only, for `BowlerAddressListItemResponse.City`, `BowlerAddressResponse` address fields, `SaveBowlerAddressRequest`/`Input` fields, and `BowlerAddressCountsResponse.NoAddress` (the name matches "address"). `IsDeceased`/deceased stays banned everywhere, email stays banned. Test that each allowed response is served only behind `Bowlers.ViewAddresses`.
- Rewrite the "returns no address" sentence in `docs/learnings/backend.md` ("Deceased bowlers"), add the new list, counts, get, save and resend to its table (all leave deceased out), and update `docs/ubiquitous-language.md` ("Never returned by an endpoint").

#### 7. Configuration

- api `appsettings.json`: `AzureMaps:AccountId` empty. Local: user secret plus a role grant for the developer's sign-in.
- `AppHost.cs`: `api.WithEnvironment("AzureMaps__AccountId", maps.GetOutput("mapsAccountUniqueId"))`.
- Role: "Azure Maps Data Read and Batch Role" (see Decisions; the search-only role is refused). Grant it in Bicep after a short spike, or by hand (see Decisions). The what-if guard will see the change; it cannot go by hotfix without care.
- Website subscription key stays untouched (#115).

#### Design choices
- One counts endpoint serves Home and the filters: portal rules bar a Home-shaped one.
- Address lookup is its own small feature: two modules use it, and neither use case may depend on the other.
- A domain event with one job, as asked; final failure is handled inside the job.
- Resend is a POST to a `software-sends` collection: no action verb in the path.
- Centers also get `no-store`, for one rule across the portal pages.

#### Where the API design differs from the ticket and the repo
- **Added rule:** `Pending` must also require `LegacyId`. A bowler with no Software row cannot be sent. The state table omits this, and the panel needs wording for it.
- **Added rule:** "row already holds the new address" must compare coordinates and the verified mark, not just text. Otherwise verifying an unchanged text never writes coordinates.
- **Gap:** unreadable rows leave `ChangedInSoftware` stuck (accepted; see Decisions). Also, if the website save after a Software write fails and staff change the address before the retry, the retry reports `ChangedInSoftware` until the next sync.
- City over 50 also means `TooLong`. Column sizes come from `docs/plans/bowler-addresses-emails-deceased.md` (street 50, state 2, ZIP 9 stated; city 50 only in a test schema there).
- The tournament detail and season list caches lack the bowling center tag.
- `ApiAuditPayloadScrubbingAction` makes contract classification part of the privacy rule; the plan does not mention it.
- `maps.bicep` has no role grant and only `web` gets the account ID today.
- Service defaults' retry handler conflicts with "about 10 seconds" unless removed.
- The API cannot enforce "can't be verified only after a lookup"; that is a page rule.
- `BowlerContactExposureTests`, the backend learnings and the glossary forbid what #295 needs.

#### Not checked
- Nothing built, tested or run.
- The Maps role, Aspire identity output, `RetryCount` parameter name, client header redaction and stacked resilience handler behaviour rest on memory.
- Software edmx (city size, triggers, whether anything needs `Audit_UpdatedTimestamp` stamped on write), and whether the write login already has a user, role or deny.
- Whether test hosts start the api outside Development and would now need write settings.
- Whether `Permissions.List` and the website's permission lists pick up new values with no further edit.
- Azure Maps storage terms (still the release blocker).
- `docs/learnings/backend.md` was read only in part, and `permission-based-security.md` not at all.

#### API layer: verify before relying on it

- **Maps role (settled 2026-12-03).** "Azure Maps Search and Render Data Reader" (`6be48352-...`) is refused for `geocode:batch`, which needs `accounts/services/batch/action`. Use "Azure Maps Data Read and Batch Role" `d6470a16-71bd-43ab-86b3-6f3a73f4e787` (`accounts/services/*/read` and `batch/action`).
- **Batch API shape** was read from the 2026-01-01 reference on 2026-12-02: up to 100 items, structured fields are ignored when `query` is set, coordinates are `[longitude, latitude]`, scope `https://atlas.microsoft.com/.default`, header `x-ms-client-id` is the account's unique ID.

### Database code

Changes from the functional text: LIKE escaping lives in `Neba.Api.Database.LikePattern` (feature boundaries); the list item DTO adds `IsNotSent` and the detail DTO adds `IsInSoftware`; the cache choice is to add the `neba:bowling-centers` tag to `Tournaments.ListForSeason` and `Tournaments.TournamentDetail`, so a center save evicts one tag. A pending send is stale when its time is strictly before now minus `Bowler.PendingSendCutoff`.

##### `src/Neba.Api/Database/Configurations/BowlerConfiguration.cs` (edit)

```csharp
    public void Configure(EntityTypeBuilder<Bowler> builder)
    {
        builder.ToTable("bowlers", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint(
                "ck_bowlers_software_address_status_time",
                "(software_address_status IS NULL) = (software_address_status_at_utc IS NULL)");
        });

        // ...

        // Normalized Software address text. Never displayed or returned; dropped with /legacy at Software sunset.
        builder.Property(bowler => bowler.LegacyAddressText)
            .HasMaxLength(150)
            .IsRequired(false);

        // False is the CLR default, so existing rows fill themselves.
        builder.Property(bowler => bowler.AddressCannotBeVerified)
            .HasDefaultValue(false)
            .IsRequired();

        // Null means nothing is outstanding.
        builder.Property(bowler => bowler.SoftwareAddressStatus)
            .IsRequired(false);

        builder.Property(bowler => bowler.SoftwareAddressStatusAt)
            .HasColumnName("software_address_status_at_utc")
            .IsRequired(false);

        // The normalized Software text a write-back replaced; empty when it was blank. Never displayed or returned.
        builder.Property(bowler => bowler.SoftwarePreviousAddressText)
            .HasMaxLength(150)
            .IsRequired(false);

        // Optimistic concurrency token: PostgreSQL's xmin. Not an int like Series.Version, because the sync writes
        // every bowler column and every writer (jobs, hand SQL, LINQPad) must move the token. xmin does not change
        // when only child rows change; nothing edited under this token lives in a child row.
        builder.Property(bowler => bowler.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();
    }
```

##### `src/Neba.Api/Database/Configurations/BowlingCenterConfiguration.cs` (edit)

```csharp
    public void Configure(EntityTypeBuilder<BowlingCenter> builder)
    {
        // ...

        // Optimistic concurrency token: PostgreSQL's xmin. It does not change when only phone numbers or lane
        // ranges change (child tables), so whoever adds editing for those must revisit this.
        builder.Property(bowlingCenter => bowlingCenter.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        // ...
    }
```

##### `src/Neba.Api/Database/Migrations/<timestamp>_AddAddressVerification.cs` (new)

This is the expected output of `dotnet ef migrations add AddAddressVerification --context AppDbContext --output-dir Database/Migrations`, reordered by hand. Keep the generated `.Designer.cs` and snapshot. The `xmin` calls should produce no SQL because it is a system column; check with `migrations script`. If the generator omits them, that is fine. If the script contains `ADD ... xmin`, remove the calls.

```csharp
using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddAddressVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "address_cannot_be_verified",
                schema: "app",
                table: "bowlers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "software_address_status",
                schema: "app",
                table: "bowlers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "software_address_status_at_utc",
                schema: "app",
                table: "bowlers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "software_previous_address_text",
                schema: "app",
                table: "bowlers",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                schema: "app",
                table: "bowlers",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                schema: "app",
                table: "bowling_centers",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddCheckConstraint(
                name: "ck_bowlers_software_address_status_time",
                schema: "app",
                table: "bowlers",
                sql: "(software_address_status IS NULL) = (software_address_status_at_utc IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_bowlers_software_address_status_time",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "address_cannot_be_verified",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "software_address_status",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "software_address_status_at_utc",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "software_previous_address_text",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "xmin",
                schema: "app",
                table: "bowlers");

            migrationBuilder.DropColumn(
                name: "xmin",
                schema: "app",
                table: "bowling_centers");
        }
    }
}
```

##### `src/Neba.Api/Database/LikePattern.cs` (new)

```csharp
namespace Neba.Api.Database;

/// <summary>Builds patterns for <c>EF.Functions.ILike</c>. Always pass <see cref="EscapeCharacter"/> with them.</summary>
internal static class LikePattern
{
    // Said out loud in each query so the escaping does not depend on the database's default.
    public const string EscapeCharacter = "\\";

    /// <summary>A pattern matching any value that contains the trimmed text, with LIKE wildcards matching themselves.</summary>
    public static string Contains(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return "%"
            + text.Trim()
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal)
            + "%";
    }
}
```

##### `src/Neba.Api/Features/Bowlers/BowlerNameSearch.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers;

internal static class BowlerNameSearch
{
    extension(IQueryable<Bowler> bowlers)
    {
        /// <summary>
        /// Bowlers found by "first last" or "nickname last", followed by the suffix if any, with or without the
        /// comma. <paramref name="includeLastFirst"/> also matches "last, first" and "last, nickname", the way
        /// staff lists show names.
        /// </summary>
        public IQueryable<Bowler> WhereNameContains(string text, bool includeLastFirst)
        {
            var pattern = LikePattern.Contains(text);

            return bowlers.Where(bowler =>
                EF.Functions.ILike(
                    bowler.Name.FirstName + " " + bowler.Name.LastName
                    + (bowler.Name.Suffix == null ? "" : ", " + (string)(object)bowler.Name.Suffix), pattern, LikePattern.EscapeCharacter)
                || EF.Functions.ILike(
                    bowler.Name.FirstName + " " + bowler.Name.LastName
                    + (bowler.Name.Suffix == null ? "" : " " + (string)(object)bowler.Name.Suffix), pattern, LikePattern.EscapeCharacter)
                || (bowler.Name.Nickname != null
                    && (EF.Functions.ILike(
                            bowler.Name.Nickname + " " + bowler.Name.LastName
                            + (bowler.Name.Suffix == null ? "" : ", " + (string)(object)bowler.Name.Suffix), pattern, LikePattern.EscapeCharacter)
                        || EF.Functions.ILike(
                            bowler.Name.Nickname + " " + bowler.Name.LastName
                            + (bowler.Name.Suffix == null ? "" : " " + (string)(object)bowler.Name.Suffix), pattern, LikePattern.EscapeCharacter)))
                || (includeLastFirst
                    && (EF.Functions.ILike(
                            bowler.Name.LastName + ", " + bowler.Name.FirstName, pattern, LikePattern.EscapeCharacter)
                        || (bowler.Name.Nickname != null
                            && EF.Functions.ILike(
                                bowler.Name.LastName + ", " + bowler.Name.Nickname, pattern, LikePattern.EscapeCharacter)))));
        }
    }
}
```

##### `src/Neba.Api/Features/Bowlers/SearchBowlers/SearchBowlersQueryHandler.cs` (edit)

The private `EscapeCharacter` constant and the local pattern go away.

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.SearchBowlers;

internal sealed class SearchBowlersQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<SearchBowlersQuery, IReadOnlyCollection<BowlerSearchSummary>>
{
    internal const int MaxResults = 20;

    public async Task<IReadOnlyCollection<BowlerSearchSummary>> HandleAsync(
        SearchBowlersQuery query, CancellationToken cancellationToken)
        => await appDbContext.Bowlers
            .AsNoTracking()
            // Deceased bowlers cannot be picked (docs/learnings/backend.md, "Deceased bowlers").
            .Where(bowler => !bowler.IsDeceased)
            .WhereNameContains(query.Name, includeLastFirst: false)
            .OrderBy(bowler => bowler.Name.LastName)
            .ThenBy(bowler => bowler.Name.FirstName)
            .Take(MaxResults)
            .Select(bowler => new BowlerSearchSummary
            {
                Id = bowler.Id,
                Name = bowler.Name,
                UsbcId = bowler.UsbcId
            })
            .ToListAsync(cancellationToken);
}
```

##### `src/Neba.Api/Features/Bowlers/BowlerAddressFilter.cs` (new)

```csharp
using Ardalis.SmartEnum;

namespace Neba.Api.Features.Bowlers;

/// <summary>Which living bowlers the staff address list shows.</summary>
internal sealed class BowlerAddressFilter
    : SmartEnum<BowlerAddressFilter>
{
    /// <summary>Has an address without coordinates, not marked as impossible to verify. The default.</summary>
    public static readonly BowlerAddressFilter Unverified = new("unverified", 0);

    /// <summary>Has no address, or only a region.</summary>
    public static readonly BowlerAddressFilter NoAddress = new("noAddress", 1);

    /// <summary>Has an address that staff marked as impossible to verify.</summary>
    public static readonly BowlerAddressFilter CannotBeVerified = new("cannotBeVerified", 2);

    /// <summary>A verified address that has not reached the management software.</summary>
    public static readonly BowlerAddressFilter NotSent = new("notSent", 3);

    /// <summary>Has an address with coordinates.</summary>
    public static readonly BowlerAddressFilter Verified = new("verified", 4);

    /// <summary>Every living bowler.</summary>
    public static readonly BowlerAddressFilter All = new("all", 5);

    private BowlerAddressFilter(string name, int value)
        : base(name, value)
    { }
}
```

##### `src/Neba.Api/Features/Bowlers/BowlerAddressPredicates.cs` (new)

```csharp
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers;

/// <summary>A living bowler with each address filter worked out. Query use only.</summary>
internal sealed record BowlerAddressState
{
    public required Bowler Bowler { get; init; }

    public required bool IsUnverified { get; init; }

    public required bool HasNoAddress { get; init; }

    public required bool IsMarkedCannotBeVerified { get; init; }

    public required bool IsVerified { get; init; }

    public required bool IsNotSent { get; init; }
}

// The one place the address filters are defined, so the list, the counts and the detail cannot drift.
internal static class BowlerAddressPredicates
{
    extension(IQueryable<Bowler> bowlers)
    {
        /// <summary>Leaves out deceased bowlers and classifies the rest as of <paramref name="now"/>.</summary>
        public IQueryable<BowlerAddressState> ClassifyAddresses(DateTimeOffset now)
        {
            // A send still pending this long never ran, so it counts as not sent.
            var staleBefore = now - Bowler.PendingSendCutoff;

            return bowlers
                .Where(bowler => !bowler.IsDeceased)
                .Select(bowler => new
                {
                    Bowler = bowler,
                    // A region-only address has an empty street and counts as no address.
                    HasAddress = bowler.Address != null && bowler.Address.Street != "",
                    HasCoordinates = bowler.Address != null && bowler.Address.Coordinates != null
                })
                .Select(row => new BowlerAddressState
                {
                    Bowler = row.Bowler,
                    HasNoAddress = !row.HasAddress,
                    IsUnverified = row.HasAddress && !row.HasCoordinates && !row.Bowler.AddressCannotBeVerified,
                    IsMarkedCannotBeVerified = row.HasAddress && !row.HasCoordinates && row.Bowler.AddressCannotBeVerified,
                    IsVerified = row.HasAddress && row.HasCoordinates,
                    IsNotSent = row.Bowler.SoftwareAddressStatus == SoftwareAddressStatus.Failed
                        || row.Bowler.SoftwareAddressStatus == SoftwareAddressStatus.TooLong
                        || row.Bowler.SoftwareAddressStatus == SoftwareAddressStatus.ChangedInSoftware
                        || (row.Bowler.SoftwareAddressStatus == SoftwareAddressStatus.Pending
                            && row.Bowler.SoftwareAddressStatusAt < staleBefore)
                });
        }
    }

    extension(IQueryable<BowlerAddressState> states)
    {
        public IQueryable<BowlerAddressState> Matching(BowlerAddressFilter filter)
        {
            ArgumentNullException.ThrowIfNull(filter);

            return filter switch
            {
                _ when filter == BowlerAddressFilter.Unverified => states.Where(state => state.IsUnverified),
                _ when filter == BowlerAddressFilter.NoAddress => states.Where(state => state.HasNoAddress),
                _ when filter == BowlerAddressFilter.CannotBeVerified => states.Where(state => state.IsMarkedCannotBeVerified),
                _ when filter == BowlerAddressFilter.NotSent => states.Where(state => state.IsNotSent),
                _ when filter == BowlerAddressFilter.Verified => states.Where(state => state.IsVerified),
                _ => states
            };
        }
    }
}
```

##### `src/Neba.Api/Features/Bowlers/ListBowlerAddresses/ListBowlerAddressesQuery.cs` (new)

```csharp
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

/// <summary>Asks for one page of living bowlers for the staff address list. Not cached.</summary>
internal sealed record ListBowlerAddressesQuery
    : IQuery<PagedResult<BowlerAddressListItemDto>>, IPaginationQuery
{
    public required BowlerAddressFilter Filter { get; init; }

    public string? Search { get; init; }

    /// <inheritdoc />
    public required int Page { get; init; }

    /// <inheritdoc />
    public required int PageSize { get; init; }
}
```

##### `src/Neba.Api/Features/Bowlers/ListBowlerAddresses/BowlerAddressListItemDto.cs` (new)

```csharp
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed record BowlerAddressListItemDto
{
    public required BowlerId Id { get; init; }

    public required Name Name { get; init; }

    public string? UsbcId { get; init; }

    public string? City { get; init; }

    public string? Region { get; init; }

    public string? SoftwareSendStatus { get; init; }

    public DateTimeOffset? SoftwareSendStatusAt { get; init; }

    public required bool IsNotSent { get; init; }
}
```

##### `src/Neba.Api/Features/Bowlers/ListBowlerAddresses/ListBowlerAddressesQueryHandler.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesQueryHandler(AppDbContext appDbContext, TimeProvider timeProvider)
    : IQueryHandler<ListBowlerAddressesQuery, PagedResult<BowlerAddressListItemDto>>
{
    public async Task<PagedResult<BowlerAddressListItemDto>> HandleAsync(
        ListBowlerAddressesQuery query, CancellationToken cancellationToken)
    {
        var bowlers = appDbContext.Bowlers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            bowlers = bowlers.WhereNameContains(query.Search, includeLastFirst: true);
        }

        var matching = bowlers
            .ClassifyAddresses(timeProvider.GetUtcNow())
            .Matching(query.Filter);

        var totalItems = await matching.CountAsync(cancellationToken);

        var rows = await matching
            .OrderBy(state => state.Bowler.Name.LastName)
            .ThenBy(state => state.Bowler.Name.FirstName)
            // Unique tie-break, so equal names never move between pages.
            .ThenBy(state => state.Bowler.Id)
            .ApplyPagination(query)
            .Select(state => new
            {
                state.Bowler.Id,
                state.Bowler.Name,
                state.Bowler.UsbcId,
                City = state.Bowler.Address != null ? state.Bowler.Address.City : null,
                Region = state.Bowler.Address != null ? state.Bowler.Address.Region : null,
                state.Bowler.SoftwareAddressStatus,
                state.Bowler.SoftwareAddressStatusAt,
                state.IsNotSent
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<BowlerAddressListItemDto>(
            [.. rows.Select(row => new BowlerAddressListItemDto
            {
                Id = row.Id,
                Name = row.Name,
                UsbcId = row.UsbcId,
                City = row.City,
                Region = row.Region,
                SoftwareSendStatus = row.SoftwareAddressStatus?.Name,
                SoftwareSendStatusAt = row.SoftwareAddressStatusAt,
                IsNotSent = row.IsNotSent
            })],
            totalItems);
    }
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddressCounts/GetBowlerAddressCountsQuery.cs` (new)

```csharp
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

/// <summary>Asks how many living bowlers each address filter holds. Not cached.</summary>
internal sealed record GetBowlerAddressCountsQuery
    : IQuery<BowlerAddressCountsDto>;
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddressCounts/BowlerAddressCountsDto.cs` (new)

```csharp
namespace Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

internal sealed record BowlerAddressCountsDto
{
    public required int Unverified { get; init; }

    public required int NoAddress { get; init; }

    public required int CannotBeVerified { get; init; }

    public required int NotSent { get; init; }

    public required int Verified { get; init; }

    public required int All { get; init; }
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddressCounts/GetBowlerAddressCountsQueryHandler.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

internal sealed class GetBowlerAddressCountsQueryHandler(AppDbContext appDbContext, TimeProvider timeProvider)
    : IQueryHandler<GetBowlerAddressCountsQuery, BowlerAddressCountsDto>
{
    public async Task<BowlerAddressCountsDto> HandleAsync(
        GetBowlerAddressCountsQuery query, CancellationToken cancellationToken)
    {
        // One round trip. No row comes back when there is no living bowler.
        var counts = await appDbContext.Bowlers
            .AsNoTracking()
            .ClassifyAddresses(timeProvider.GetUtcNow())
            .Select(state => new
            {
                state.IsUnverified,
                state.HasNoAddress,
                state.IsMarkedCannotBeVerified,
                state.IsNotSent,
                state.IsVerified
            })
            .GroupBy(_ => 1)
            .Select(group => new BowlerAddressCountsDto
            {
                Unverified = group.Count(state => state.IsUnverified),
                NoAddress = group.Count(state => state.HasNoAddress),
                CannotBeVerified = group.Count(state => state.IsMarkedCannotBeVerified),
                NotSent = group.Count(state => state.IsNotSent),
                Verified = group.Count(state => state.IsVerified),
                All = group.Count()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return counts ?? new BowlerAddressCountsDto
        {
            Unverified = 0,
            NoAddress = 0,
            CannotBeVerified = 0,
            NotSent = 0,
            Verified = 0,
            All = 0
        };
    }
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddress/GetBowlerAddressQuery.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

/// <summary>Asks for one living bowler's address. Not cached.</summary>
internal sealed record GetBowlerAddressQuery
    : IQuery<ErrorOr<BowlerAddressDto>>
{
    public required BowlerId BowlerId { get; init; }
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddress/BowlerAddressDto.cs` (new)

```csharp
using Neba.Api.Contacts;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed record BowlerAddressDto
{
    public required BowlerId Id { get; init; }

    public required Name Name { get; init; }

    public string? UsbcId { get; init; }

    public AddressDto? Address { get; init; }

    public required bool CannotBeVerified { get; init; }

    public string? SoftwareSendStatus { get; init; }

    public DateTimeOffset? SoftwareSendStatusAt { get; init; }

    public required bool IsNotSent { get; init; }

    public required bool CanRetrySend { get; init; }

    /// <summary>False when the bowler has no record in the management software, so nothing can be sent.</summary>
    public required bool IsInSoftware { get; init; }

    public required uint Version { get; init; }
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddress/GetBowlerAddressQueryHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressQueryHandler(
    AppDbContext appDbContext,
    ISoftwareAddressWriteBack writeBack,
    TimeProvider timeProvider)
    : IQueryHandler<GetBowlerAddressQuery, ErrorOr<BowlerAddressDto>>
{
    public async Task<ErrorOr<BowlerAddressDto>> HandleAsync(
        GetBowlerAddressQuery query, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        // A deceased bowler is classified out, so reads as not found. The Software texts are never selected.
        var row = await appDbContext.Bowlers
            .AsNoTracking()
            .Where(bowler => bowler.Id == query.BowlerId)
            .ClassifyAddresses(now)
            .Select(state => new
            {
                state.Bowler.Id,
                state.Bowler.Name,
                state.Bowler.UsbcId,
                state.Bowler.Address,
                state.Bowler.AddressCannotBeVerified,
                state.Bowler.SoftwareAddressStatus,
                state.Bowler.SoftwareAddressStatusAt,
                IsInSoftware = state.Bowler.LegacyId != null,
                state.IsNotSent,
                state.Bowler.Version
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return BowlerErrors.NotFound(query.BowlerId);
        }

        return new BowlerAddressDto
        {
            Id = row.Id,
            Name = row.Name,
            UsbcId = row.UsbcId,
            Address = row.Address is null
                ? null
                : new AddressDto
                {
                    Street = row.Address.Street,
                    Unit = row.Address.Unit,
                    City = row.Address.City,
                    Region = row.Address.Region,
                    Country = row.Address.Country.Value,
                    PostalCode = row.Address.PostalCode,
                    Latitude = row.Address.Coordinates?.Latitude,
                    Longitude = row.Address.Coordinates?.Longitude
                },
            CannotBeVerified = row.AddressCannotBeVerified,
            SoftwareSendStatus = row.SoftwareAddressStatus?.Name,
            SoftwareSendStatusAt = row.SoftwareAddressStatusAt,
            IsNotSent = row.IsNotSent,
            CanRetrySend = writeBack.IsEnabled
                  && Bowler.IsSoftwareSendRetryable(row.SoftwareAddressStatus, row.SoftwareAddressStatusAt, now),
            IsInSoftware = row.IsInSoftware,
            Version = row.Version
        };
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/ListBowlingCenterRecords/ListBowlingCenterRecordsQuery.cs` (new)

```csharp
using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

/// <summary>Asks for one page of every bowling center, closed ones included, for staff. Not cached.</summary>
internal sealed record ListBowlingCenterRecordsQuery
    : IQuery<PagedResult<BowlingCenterRecordSummaryDto>>, IPaginationQuery
{
    public string? Search { get; init; }

    /// <inheritdoc />
    public required int Page { get; init; }

    /// <inheritdoc />
    public required int PageSize { get; init; }
}
```

##### `src/Neba.Api/Features/BowlingCenters/ListBowlingCenterRecords/BowlingCenterRecordSummaryDto.cs` (new)

```csharp
namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed record BowlingCenterRecordSummaryDto
{
    public required string CertificationNumber { get; init; }

    public required string Name { get; init; }

    public required string City { get; init; }

    public required string Region { get; init; }

    public required string Status { get; init; }
}
```

##### `src/Neba.Api/Features/BowlingCenters/ListBowlingCenterRecords/ListBowlingCenterRecordsQueryHandler.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListBowlingCenterRecordsQuery, PagedResult<BowlingCenterRecordSummaryDto>>
{
    public async Task<PagedResult<BowlingCenterRecordSummaryDto>> HandleAsync(
        ListBowlingCenterRecordsQuery query, CancellationToken cancellationToken)
    {
        var centers = appDbContext.BowlingCenters
            .AsNoTracking()
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter]);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = LikePattern.Contains(query.Search);
            centers = centers.Where(center => EF.Functions.ILike(center.Name, pattern, LikePattern.EscapeCharacter));
        }

        var totalItems = await centers.CountAsync(cancellationToken);

        var items = await centers
            .OrderBy(center => center.Name)
            .ThenBy(center => center.CertificationNumber)
            .ApplyPagination(query)
            .Select(center => new BowlingCenterRecordSummaryDto
            {
                CertificationNumber = center.CertificationNumber.Value,
                Name = center.Name,
                City = center.Address.City,
                Region = center.Address.Region,
                Status = center.Status.Name
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<BowlingCenterRecordSummaryDto>(items, totalItems);
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/GetBowlingCenterRecord/GetBowlingCenterRecordQuery.cs` (new)

The number is a string here because uncertified centers carry placeholder numbers (`x...`) that `CertificationNumber.Create` rejects. The validator must allow them.

```csharp
using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

/// <summary>Asks for one bowling center, open or not, for staff. Not cached.</summary>
internal sealed record GetBowlingCenterRecordQuery
    : IQuery<ErrorOr<BowlingCenterRecordDto>>
{
    public required string CertificationNumber { get; init; }
}
```

##### `src/Neba.Api/Features/BowlingCenters/GetBowlingCenterRecord/BowlingCenterRecordDto.cs` (new)

```csharp
using Neba.Api.Contacts;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed record BowlingCenterRecordDto
{
    public required string CertificationNumber { get; init; }

    public required string Name { get; init; }

    public required string Status { get; init; }

    public required AddressDto Address { get; init; }

    public required IReadOnlyCollection<PhoneNumberDto> PhoneNumbers { get; init; }

    public string? EmailAddress { get; init; }

    public string? Website { get; init; }

    public required IReadOnlyCollection<BowlingCenterRecordLaneRangeDto> LaneRanges { get; init; }

    public required uint Version { get; init; }
}
```

##### `src/Neba.Api/Features/BowlingCenters/GetBowlingCenterRecord/BowlingCenterRecordLaneRangeDto.cs` (new)

```csharp
namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed record BowlingCenterRecordLaneRangeDto
{
    public required int StartLane { get; init; }

    public required int EndLane { get; init; }

    public required string PinFallType { get; init; }
}
```

##### `src/Neba.Api/Features/BowlingCenters/GetBowlingCenterRecord/GetBowlingCenterRecordQueryHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts;
using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<GetBowlingCenterRecordQuery, ErrorOr<BowlingCenterRecordDto>>
{
    public async Task<ErrorOr<BowlingCenterRecordDto>> HandleAsync(
        GetBowlingCenterRecordQuery query, CancellationToken cancellationToken)
    {
        var certificationNumber = new CertificationNumber { Value = query.CertificationNumber };

        var record = await appDbContext.BowlingCenters
            .AsNoTracking()
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .Where(center => center.CertificationNumber == certificationNumber)
            .Select(center => new BowlingCenterRecordDto
            {
                CertificationNumber = center.CertificationNumber.Value,
                Name = center.Name,
                Status = center.Status.Name,
                Address = new AddressDto
                {
                    Street = center.Address.Street,
                    Unit = center.Address.Unit,
                    City = center.Address.City,
                    Region = center.Address.Region,
                    Country = center.Address.Country.Value,
                    PostalCode = center.Address.PostalCode,
                    Latitude = center.Address.Coordinates!.Latitude,
                    Longitude = center.Address.Coordinates.Longitude
                },
                PhoneNumbers = center.PhoneNumbers.Select(phoneNumber => new PhoneNumberDto
                {
                    PhoneNumberType = phoneNumber.Type.Name,
                    Number = phoneNumber.ToCanonical()
                }).ToList(),
                EmailAddress = center.EmailAddress != null ? center.EmailAddress.Value : null,
                Website = center.Website,
                LaneRanges = center.Lanes.Ranges
                    .OrderBy(range => range.StartLane)
                    .Select(range => new BowlingCenterRecordLaneRangeDto
                    {
                        StartLane = range.StartLane,
                        EndLane = range.EndLane,
                        PinFallType = range.PinFallType.Name
                    }).ToList(),
                Version = center.Version
            })
            .SingleOrDefaultAsync(cancellationToken);

        return record is null
            ? BowlingCenterErrors.NotFound(query.CertificationNumber)
            : record;
    }
}
```

##### `src/Neba.Api/Legacy/Sync/BowlerWeeklySyncJob.cs` (edit)

```csharp
    // Saves the chunk in one call. If the database rejects it (a unique-key race with NewBowlerSyncJob,
    // a concurrency conflict), retry row by row so one bad bowler goes to the alert and the rest still
    // save, instead of the whole run failing and retrying.
    private async Task<List<Applied>> SaveChunkAsync(PendingRow[] chunk, CancellationToken ct)
    {
        try
        {
            var outcomes = await ApplyAsync(chunk, ct);
            await db.SaveChangesAsync(ct);
            return outcomes;
        }
        catch (DbUpdateException exception)
        {
            logger.LogBowlerWeeklySyncChunkFailed(exception, chunk.Length);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }

        var results = new List<Applied>(chunk.Length);

        foreach (var pending in chunk)
        {
            results.Add(await SaveRowAsync(pending, ct));
        }

        return results;
    }

    // A row changed on the website while it was being applied is reloaded and applied once more: the clash says
    // nothing about the Software's data, so it must not reach the "fix it in the Software" alert.
    private async Task<Applied> SaveRowAsync(PendingRow pending, CancellationToken ct)
    {
        var row = pending.Row;
        var retried = false; // A `for` with no condition fails the build (S1994).

        while (true)
        {
            try
            {
                var outcome = (await ApplyAsync([pending], ct)).Single();
                await db.SaveChangesAsync(ct);
                return outcome;
            }
            catch (DbUpdateConcurrencyException exception) when (!retried)
            {
                retried = true;
                logger.LogBowlerWeeklySyncRowConflict(exception, row.Id);
            }
            catch (DbUpdateException exception)
            {
                logger.LogBowlerWeeklySyncRowSaveFailed(exception, row.Id);
                await TrySaveDeceasedMarkAsync(row, ct);
                return new Applied(row, Outcome.Failed, []);
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    // ...

internal static partial class BowlerWeeklySyncJobLogMessages
{
    // ...

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId} changed on the website during the weekly sync; reloading and applying it again.")]
    public static partial void LogBowlerWeeklySyncRowConflict(this ILogger<BowlerWeeklySyncJob> logger, Exception exception, int legacyBowlerId);
}
```

##### `src/Neba.Api/Caching/CacheDescriptors.cs` (edit)

Inside `Tournaments`. Both entries embed the center's city and state. Entries cached before the deploy age out.

```csharp
        public static CacheDescriptor ListForSeason(SeasonId seasonId, bool callerIsAuthenticated, bool callerHasTournamentManagementPermission)
            => new()
            {
                Key = $"{Tag}:{seasonId}:list:scope:{ResolveScope(callerIsAuthenticated, callerHasTournamentManagementPermission)}",
                // The bowling centers tag, because it embeds each host center's city and state.
                Tags = ["neba", Tag, $"{Tag}:{seasonId}", "neba:bowling-centers"]
            };

        // ...

        public static CacheDescriptor TournamentDetail(TournamentId id, bool callerIsAuthenticated, bool callerHasTournamentManagementPermission)
            => new()
            {
                Key = $"{Tag}:{id}:scope:{ResolveScope(callerIsAuthenticated, callerHasTournamentManagementPermission)}",
                // The bowling centers tag, because it embeds the host center's city and state.
                Tags = ["neba", Tag, $"{Tag}:{id}", "neba:bowling-centers"]
            };
```

##### Database code: not checked

- Nothing compiled, tested or generated. No `dotnet ef`, no database.
- `uint` to `xmin`: the explicit column name and type with `IsRowVersion()`, the exact scaffolded migration, and that Npgsql emits no SQL for it. This rests on memory; I had no docs tool.
- Whether EF adds or demands a shadow `xmin` on the table-split owned `Name`. If model validation fails or the snapshot shows one, the audit inventory snapshot changes too.
- EF translation of: `Address != null` and `Address.Coordinates != null` on the optional complex type (fallback: test `Address.Street` and `(double?)Address.Coordinates!.Latitude` for null); the two-step projection that carries the `Bowler` entity into `Where`, `OrderBy` and the grouped counts; selecting the optional complex `Address` whole; `OrderBy` on the converted `BowlerId` and `CertificationNumber`. The query integration tests must prove each. If the carried-entity projection fails to translate, the fallback is plain predicates in `BowlerAddressPredicates` and one count query per filter.
- Counts use the shared flags rather than separately written conditions; same single round trip as the plan.
- Analyzer results (for example on `!= ""`, the loop with no condition in `SaveRowAsync`, and `[PersonalData]` namespaces, which the domain draft owns).
- Whether public `SearchBowlers` SQL changes in any way that matters from the added `false &&` branch. Results should not change; existing tests must stay green.
- Tests to adjust beyond the plan's list: the escaping tests target `LikePattern`; any exact tag-count test on `ListTournamentsInSeason` as well as `GetTournament`.
- The plan text should record: `LikePattern`, the two added DTO flags (`IsNotSent` on list items, `IsInSoftware` on the detail), the string certification number in the query, and the cache option chosen.
- `docs/learnings/hangfire-postgres.md` not read; the weekly job edit adds no job, schedule or Hangfire setting.

### API code: domain, lookup, write-back and configuration

##### `src/Neba.Api/Features/Bowlers/Domain/Bowler.cs` (edit)

```csharp
// existing usings; no new ones needed (Neba.Api.Contacts.Domain and Neba.Api.Contracts.Compliance are there)

/// <summary>
/// Represents a bowler in the NEBA system. This is an aggregate root entity that encapsulates all information and behavior related to a bowler.
/// </summary>
/// <remarks>
/// The bowler owns its memberships (see <see cref="AddMembership"/>). Addresses are verified by staff on the website or
/// come from the organization management software through the <c>/legacy</c> sync; a verified US address is sent back
/// to it. Email and the deceased mark come from the software. A deceased bowler stays in history but is left out of
/// searches and pickers.
/// </remarks>
public sealed class Bowler
    : AggregateRoot
{
    /// <summary>A send to the software still pending after this long counts as not sent.</summary>
    public static readonly TimeSpan PendingSendCutoff = TimeSpan.FromHours(1);

    // ... existing properties up to Address, EmailAddress, IsDeceased, LegacyAddressText

    /// <summary>Gets whether staff marked the unverified address as one the map service cannot verify.</summary>
    public bool AddressCannotBeVerified { get; private set; }

    /// <summary>Gets the state of an outstanding send of the address to the software; null when nothing is outstanding.</summary>
    public SoftwareAddressStatus? SoftwareAddressStatus { get; private set; }

    /// <summary>Gets when <see cref="SoftwareAddressStatus"/> was set; null when it is null.</summary>
    public DateTimeOffset? SoftwareAddressStatusAt { get; private set; }

    /// <summary>Gets the normalized software address text the last write-back replaced; empty when it was blank. Removed at Software sunset.</summary>
    [PersonalData]
    public string? SoftwarePreviousAddressText { get; private set; }

    /// <summary>Gets the row version used to refuse a save based on an old read. Set by the database.</summary>
    public uint Version { get; private set; }

    /// <summary>Whether a send with this status counts as not sent.</summary>
    public static bool IsNotSentToSoftware(SoftwareAddressStatus? status, DateTimeOffset? statusAt, DateTimeOffset now)
        => status is not null
            && (status != Domain.SoftwareAddressStatus.Pending || statusAt < now - PendingSendCutoff);

    /// <summary>Whether staff may send again: a failed send, or one pending past <see cref="PendingSendCutoff"/>.</summary>
    public static bool IsSoftwareSendRetryable(SoftwareAddressStatus? status, DateTimeOffset? statusAt, DateTimeOffset now)
        => status == Domain.SoftwareAddressStatus.Failed
            || (status == Domain.SoftwareAddressStatus.Pending && statusAt < now - PendingSendCutoff);

    /// <summary>
    /// Marks the bowler deceased: clears the email, keeps only the address's region and country (no coordinates),
    /// clears the synced address text and everything about verification and sending. Does nothing when already marked.
    /// </summary>
    public void MarkDeceased()
    {
        if (IsDeceased)
        {
            return;
        }

        IsDeceased = true;
        EmailAddress = null;
        Address = Address?.ToRegionOnly();
        LegacyAddressText = null;
        AddressCannotBeVerified = false;
        SoftwarePreviousAddressText = null;
        ClearSoftwareAddressStatus();
    }

    /// <summary>
    /// Sets the mailing address and clears the cannot-be-verified mark and any outstanding send. A deceased bowler
    /// keeps only its region and country.
    /// </summary>
    internal void ChangeAddress(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        Address = IsDeceased ? address.ToRegionOnly() : address;
        AddressCannotBeVerified = false;
        ClearSoftwareAddressStatus();
    }

    /// <summary>Saves a map match. A US address of a bowler the software knows is queued to be sent to it.</summary>
    internal ErrorOr<Success> VerifyAddress(Address address, bool writeBackAvailable, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (IsDeceased)
        {
            return BowlerErrors.NotFound(Id);
        }

        if (address.Coordinates is null)
        {
            return BowlerErrors.AddressCoordinatesRequired;
        }

        ChangeAddress(address);

        if (writeBackAvailable && address.Country == Country.UnitedStates && LegacyId is not null)
        {
            QueueSoftwareSend(now);
        }

        return Result.Success;
    }

    /// <summary>
    /// Saves an address as typed, without coordinates. The same text as the verified address changes nothing.
    /// </summary>
    internal ErrorOr<Success> KeepTypedAddress(Address address, bool cannotBeVerified)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (IsDeceased)
        {
            return BowlerErrors.NotFound(Id);
        }

        if (Address?.Coordinates is not null && Address.HasSameText(address))
        {
            return cannotBeVerified ? BowlerErrors.CannotBeVerifiedHasCoordinates : Result.Success;
        }

        if (cannotBeVerified && string.IsNullOrWhiteSpace(address.Street))
        {
            return AddressErrors.StreetIsRequired;
        }

        ChangeAddress(address with { Coordinates = null });
        AddressCannotBeVerified = cannotBeVerified;

        return Result.Success;
    }

    /// <summary>Queues a failed or stale send again.</summary>
    internal ErrorOr<Success> RetrySoftwareSend(bool writeBackAvailable, DateTimeOffset now)
    {
        if (IsDeceased)
        {
            return BowlerErrors.NotFound(Id);
        }

        if (!writeBackAvailable
            || LegacyId is null
            || Address is not { Coordinates: not null }
            || Address.Country != Country.UnitedStates
            || !IsSoftwareSendRetryable(SoftwareAddressStatus, SoftwareAddressStatusAt, now))
        {
            return BowlerErrors.AddressSendNotRetryable;
        }

        QueueSoftwareSend(now);

        return Result.Success;
    }

    /// <summary>
    /// Records the text written to the software. The status is cleared only when what was written is still the
    /// website's address; otherwise a newer send owns it.
    /// </summary>
    internal void RecordSoftwareAddressWritten(string writtenText, bool stillCurrent)
    {
        ArgumentNullException.ThrowIfNull(writtenText);

        if (IsDeceased)
        {
            return;
        }

        var replaced = LegacyAddressText ?? string.Empty;

        // Only when different, so a repeated run cannot overwrite the real previous text.
        if (!string.Equals(replaced, writtenText, StringComparison.Ordinal))
        {
            SoftwarePreviousAddressText = replaced;
        }

        LegacyAddressText = writtenText;

        if (stillCurrent)
        {
            ClearSoftwareAddressStatus();
        }
    }

    /// <summary>Records that the send failed for good.</summary>
    internal void MarkSoftwareSendFailed(DateTimeOffset now)
        => SetSoftwareAddressStatus(Domain.SoftwareAddressStatus.Failed, now);

    /// <summary>Records that the address does not fit the software's columns.</summary>
    internal void MarkSoftwareSendTooLong(DateTimeOffset now)
        => SetSoftwareAddressStatus(Domain.SoftwareAddressStatus.TooLong, now);

    /// <summary>Records that the software's address is no longer the one last synced.</summary>
    internal void MarkSoftwareSendChangedInSoftware(DateTimeOffset now)
        => SetSoftwareAddressStatus(Domain.SoftwareAddressStatus.ChangedInSoftware, now);

    /// <summary>Clears any outstanding send.</summary>
    internal void ClearSoftwareAddressStatus()
    {
        SoftwareAddressStatus = null;
        SoftwareAddressStatusAt = null;
    }

    /// <summary>Forgets the replaced software text, once it has been reported as returned.</summary>
    internal void ClearSoftwarePreviousAddressText()
        => SoftwarePreviousAddressText = null;

    // ... ChangeEmailAddress, ChangeLegacyAddressText and the rest unchanged

    private void QueueSoftwareSend(DateTimeOffset now)
    {
        SetSoftwareAddressStatus(Domain.SoftwareAddressStatus.Pending, now);
        AddDomainEvent(new BowlerAddressSendRequested { BowlerId = Id });
    }

    private void SetSoftwareAddressStatus(SoftwareAddressStatus status, DateTimeOffset now)
    {
        if (IsDeceased)
        {
            return;
        }

        SoftwareAddressStatus = status;
        SoftwareAddressStatusAt = now;
    }
}
```

##### `src/Neba.Api/Features/Bowlers/Domain/SoftwareAddressStatus.cs` (new)

```csharp
using Ardalis.SmartEnum;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>The state of an outstanding send of a bowler's address to the organization management software.</summary>
public sealed class SoftwareAddressStatus
    : SmartEnum<SoftwareAddressStatus>
{
    /// <summary>Queued and not yet finished.</summary>
    public static readonly SoftwareAddressStatus Pending = new(nameof(Pending), 1);

    /// <summary>Failed after the last retry.</summary>
    public static readonly SoftwareAddressStatus Failed = new(nameof(Failed), 2);

    /// <summary>Does not fit the software's columns.</summary>
    public static readonly SoftwareAddressStatus TooLong = new(nameof(TooLong), 3);

    /// <summary>The software's address is no longer the one last synced.</summary>
    public static readonly SoftwareAddressStatus ChangedInSoftware = new(nameof(ChangedInSoftware), 4);

    private SoftwareAddressStatus(string name, int value)
        : base(name, value)
    { }
}
```

##### `src/Neba.Api/Features/Bowlers/Domain/BowlerAddressSendRequested.cs` (new)

```csharp
using Neba.Api.Domain;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>Raised when a bowler's verified address is queued to be sent to the organization management software.</summary>
public sealed record BowlerAddressSendRequested
    : IDomainEvent
{
    /// <summary>The bowler whose address is to be sent.</summary>
    public required BowlerId BowlerId { get; init; }
}
```

##### `src/Neba.Api/Features/Bowlers/Domain/BowlerErrors.cs` (edit)

```csharp
internal static class BowlerErrors
{
    // ... NotFound unchanged

    public static readonly Error AddressConcurrentChange =
        Error.Conflict(
            code: "Bowler.Address.ConcurrentChange",
            description: "The bowler changed since it was opened. Reload and try again.");

    public static readonly Error AddressSendNotRetryable =
        Error.Conflict(
            code: "Bowler.Address.SendNotRetryable",
            description: "This address cannot be sent to the software again right now.");

    public static readonly Error AddressCoordinatesRequired =
        Error.Validation(
            code: "Bowler.Address.CoordinatesRequired",
            description: "A verified address needs coordinates.");

    public static readonly Error CannotBeVerifiedHasCoordinates =
        Error.Validation(
            code: "Bowler.Address.CannotBeVerifiedHasCoordinates",
            description: "A verified address cannot be marked as one that cannot be verified.");
}
```

##### `src/Neba.Api/Contacts/Domain/Address.cs` (edit)

```csharp
public sealed partial record Address
{
    // ... existing members

    /// <summary>
    /// Creates an address from a country and a region code. Trims the street, city and unit; a blank unit becomes null.
    /// </summary>
    internal static ErrorOr<Address> CreateInRegion(
        string street,
        string? unit,
        string city,
        Country country,
        string region,
        string postalCode,
        Coordinates? coordinates = null)
    {
        ArgumentNullException.ThrowIfNull(street);
        ArgumentNullException.ThrowIfNull(city);
        ArgumentNullException.ThrowIfNull(country);
        ArgumentNullException.ThrowIfNull(region);
        ArgumentNullException.ThrowIfNull(postalCode);

        var cleanUnit = string.IsNullOrWhiteSpace(unit) ? null : unit.Trim();

        if (country == Country.UnitedStates && UsState.TryFromValue(region, out var state))
        {
            return Create(street.Trim(), cleanUnit, city.Trim(), state, postalCode.Trim(), coordinates);
        }

        if (country == Country.Canada && CanadianProvince.TryFromValue(region, out var province))
        {
            return Create(street.Trim(), cleanUnit, city.Trim(), province, postalCode.Trim(), coordinates);
        }

        return AddressErrors.InvalidRegion;
    }

    /// <summary>Whether every text part matches, ignoring case and outer spaces. Coordinates are not compared.</summary>
    internal bool HasSameText(Address other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Country == other.Country
            && Same(Street, other.Street)
            && Same(Unit, other.Unit)
            && Same(City, other.City)
            && Same(Region, other.Region)
            && Same(PostalCode, other.PostalCode);

        static bool Same(string? left, string? right)
            => string.Equals(left?.Trim() ?? string.Empty, right?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}

internal static class AddressErrors
{
    // ... existing errors

    public static readonly Error InvalidRegion =
        Error.Validation(
            code: "Address.InvalidRegion",
            description: "The state or province is not valid for the country.");

    public static readonly Error MatchNotValid =
        Error.Validation(
            code: "Address.MatchNotValid",
            description: "The picked match is no longer valid. Look the address up again.");
}
```

##### `src/Neba.Api/Features/BowlingCenters/Domain/BowlingCenter.cs` (edit)

```csharp
using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contacts.Domain;
using Neba.Api.Domain;

// ...

    /// <summary>
    /// The address of the bowling center. Change it only through <see cref="VerifyAddress"/>.
    /// </summary>
    public Address Address { get; internal set; } = Address.Empty;

    // ...

    /// <summary>Gets the row version used to refuse a save based on an old read. Set by the database.</summary>
    public uint Version { get; private set; }

    /// <summary>Replaces the address with a map match. A center must always have coordinates.</summary>
    internal ErrorOr<Success> VerifyAddress(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.Coordinates is null)
        {
            return BowlingCenterErrors.AddressCoordinatesRequired;
        }

        Address = address;

        return Result.Success;
    }
```

##### `src/Neba.Api/Features/BowlingCenters/Domain/BowlingCenterErrors.cs` (new)

```csharp
using ErrorOr;

namespace Neba.Api.Features.BowlingCenters.Domain;

internal static class BowlingCenterErrors
{
    public static Error NotFound(string certificationNumber)
        => Error.NotFound(
            code: "BowlingCenter.NotFound",
            description: "The specified bowling center was not found.",
            metadata: new Dictionary<string, object>
            {
                { "CertificationNumber", certificationNumber }
            });

    public static readonly Error AddressConcurrentChange =
        Error.Conflict(
            code: "BowlingCenter.Address.ConcurrentChange",
            description: "The bowling center changed since it was opened. Reload and try again.");

    public static readonly Error AddressCoordinatesRequired =
        Error.Validation(
            code: "BowlingCenter.Address.CoordinatesRequired",
            description: "A bowling center address needs coordinates.");
}
```

##### `src/Neba.Api/Geography/IAddressGeocoder.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Contacts.Domain;

namespace Neba.Api.Geography;

/// <summary>Looks an address up on a map service.</summary>
internal interface IAddressGeocoder
{
    /// <summary>
    /// Returns the possible matches, which may be none. Returns <see cref="GeocodingErrors.NotAvailable"/> when the
    /// service is not configured or cannot answer.
    /// </summary>
    Task<ErrorOr<IReadOnlyList<AddressMatch>>> SearchAsync(AddressSearch search, CancellationToken cancellationToken);
}

/// <summary>The address to look up. The street carries no unit.</summary>
internal sealed record AddressSearch
{
    public required string Street { get; init; }

    public string? City { get; init; }

    public required string Region { get; init; }

    public string? PostalCode { get; init; }

    public required Country Country { get; init; }
}

/// <summary>One possible match.</summary>
internal sealed record AddressMatch
{
    private const string StreetAddressType = "Address";
    private const string PartialMatchCode = "UpHierarchy";

    // The website's column sizes.
    private const int MaxStreetLength = 100;
    private const int MaxCityLength = 50;

    public required string FormattedAddress { get; init; }

    public required string Street { get; init; }

    public required string City { get; init; }

    public required string Region { get; init; }

    public required string PostalCode { get; init; }

    public required string CountryCode { get; init; }

    public required Coordinates Coordinates { get; init; }

    public required string Confidence { get; init; }

    public IReadOnlyCollection<string> MatchCodes { get; init; } = [];

    public required string Type { get; init; }

    public bool IsPartial
        => MatchCodes.Contains(PartialMatchCode, StringComparer.OrdinalIgnoreCase);

    /// <summary>Only a full street address that forms a valid US or Canadian address may be picked.</summary>
    public bool CanBeSelected
        => !IsPartial
            && string.Equals(Type, StreetAddressType, StringComparison.OrdinalIgnoreCase)
            && Street.Length <= MaxStreetLength
            && City.Length <= MaxCityLength
            && !ToAddress().IsError;

    public ErrorOr<Address> ToAddress()
        => Country.TryFromValue(CountryCode, out var country)
            ? Address.CreateInRegion(Street, null, City, country, Region, PostalCode, Coordinates)
            : AddressErrors.InvalidRegion;
}

internal static class GeocodingErrors
{
    public static readonly Error NotAvailable =
        Error.Failure(
            code: "AddressLookup.NotAvailable",
            description: "Address lookup is not available.");
}
```

##### `src/Neba.Api/Geography/IAddressMatchProtector.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Contacts.Domain;

namespace Neba.Api.Geography;

/// <summary>Issues and reads the short-lived token that carries a pickable match back to the API.</summary>
internal interface IAddressMatchProtector
{
    /// <summary>Protects a matched address, which must have coordinates. The unit is not carried.</summary>
    string Protect(Address address);

    /// <summary>Returns the address, or <see cref="AddressErrors.MatchNotValid"/> for a bad or expired token.</summary>
    ErrorOr<Address> Unprotect(string token);
}
```

##### `src/Neba.Api/Geography/AddressMatchProtector.cs` (new)

```csharp
using System.Security.Cryptography;
using System.Text.Json;

using ErrorOr;

using Microsoft.AspNetCore.DataProtection;

using Neba.Api.Contacts.Domain;

namespace Neba.Api.Geography;

internal sealed class AddressMatchProtector(
    IDataProtectionProvider dataProtectionProvider,
    TimeProvider timeProvider,
    ILogger<AddressMatchProtector> logger)
    : IAddressMatchProtector
{
    internal const string Purpose = "Neba.Api.Geography.AddressMatch.v1";

    internal static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector(Purpose);

    public string Protect(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.Coordinates is not { } coordinates)
        {
            throw new ArgumentException("A match must have coordinates.", nameof(address));
        }

        var payload = new Payload(
            address.Street,
            address.City,
            address.Region,
            address.Country.Value,
            address.PostalCode,
            coordinates.Latitude,
            coordinates.Longitude,
            timeProvider.GetUtcNow() + Lifetime);

        return _protector.Protect(JsonSerializer.Serialize(payload));
    }

    public ErrorOr<Address> Unprotect(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return AddressErrors.MatchNotValid;
        }

        Payload? payload;

        try
        {
            payload = JsonSerializer.Deserialize<Payload>(_protector.Unprotect(token));
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException or FormatException)
        {
            // The type only: parser text could quote the payload.
            logger.LogAddressMatchTokenRejected(exception.GetType().Name);
            return AddressErrors.MatchNotValid;
        }

        if (payload is null
            || payload.ExpiresAt <= timeProvider.GetUtcNow()
            || !Country.TryFromValue(payload.Country, out var country))
        {
            return AddressErrors.MatchNotValid;
        }

        var coordinates = Coordinates.Create(payload.Latitude, payload.Longitude);

        if (coordinates.IsError)
        {
            return AddressErrors.MatchNotValid;
        }

        var address = Address.CreateInRegion(
            payload.Street, null, payload.City, country, payload.Region, payload.PostalCode, coordinates.Value);

        return address.IsError ? AddressErrors.MatchNotValid : address;
    }

    private sealed record Payload(
        string Street,
        string City,
        string Region,
        string Country,
        string PostalCode,
        double Latitude,
        double Longitude,
        DateTimeOffset ExpiresAt);
}

internal static partial class AddressMatchProtectorLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "An address match token was rejected ({ExceptionType}).")]
    public static partial void LogAddressMatchTokenRejected(
        this ILogger<AddressMatchProtector> logger, string exceptionType);
}
```

##### `src/Neba.Api/AzureMaps/AzureMapsGeocodingSettings.cs` (new)

```csharp
namespace Neba.Api.AzureMaps;

internal sealed class AzureMapsGeocodingSettings
{
    internal const string SectionName = "AzureMaps";

    /// <summary>The Maps account's unique ID. Blank means address lookup is not available.</summary>
    public string AccountId { get; init; } = string.Empty;
}
```

##### `src/Neba.Api/AzureMaps/AzureMapsAuthorizationHandler.cs` (new)

```csharp
using System.Net.Http.Headers;

using Azure.Core;

using Microsoft.Extensions.Options;

namespace Neba.Api.AzureMaps;

internal sealed class AzureMapsAuthorizationHandler(
    TokenCredential credential,
    IOptions<AzureMapsGeocodingSettings> settings)
    : DelegatingHandler
{
    internal const string Scope = "https://atlas.microsoft.com/.default";
    internal const string ClientIdHeaderName = "x-ms-client-id";

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var token = await credential.GetTokenAsync(new TokenRequestContext([Scope]), cancellationToken);

        request.Headers.Remove(ClientIdHeaderName);
        request.Headers.Add(ClientIdHeaderName, settings.Value.AccountId);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        return await base.SendAsync(request, cancellationToken);
    }
}
```

##### `src/Neba.Api/AzureMaps/GeocodeBatchMessages.cs` (new)

```csharp
using System.Text.Json.Serialization;

namespace Neba.Api.AzureMaps;

// The parts of POST geocode:batch (api-version 2026-01-01) this app reads and writes. The error message is left out
// on purpose, so it can never be logged.
internal sealed record GeocodeBatchRequest(IReadOnlyList<GeocodeBatchRequestItem> BatchItems);

internal sealed record GeocodeBatchRequestItem(
    string AddressLine,
    string? Locality,
    string AdminDistrict,
    string? PostalCode,
    string CountryRegion,
    int Top);

internal sealed record GeocodeBatchResponse(IReadOnlyList<GeocodeBatchResponseItem>? BatchItems);

internal sealed record GeocodeBatchResponseItem(IReadOnlyList<GeocodeFeature>? Features, GeocodeError? Error);

internal sealed record GeocodeError(string? Code);

internal sealed record GeocodeFeature(GeocodeGeometry? Geometry, GeocodeProperties? Properties);

// Longitude first, then latitude.
internal sealed record GeocodeGeometry(IReadOnlyList<double>? Coordinates);

internal sealed record GeocodeProperties(
    string? Confidence,
    IReadOnlyList<string>? MatchCodes,
    string? Type,
    GeocodeAddress? Address);

internal sealed record GeocodeAddress(
    string? AddressLine,
    string? StreetNumber,
    string? StreetName,
    string? Locality,
    string? PostalCode,
    IReadOnlyList<GeocodeAdminDistrict>? AdminDistricts,
    GeocodeCountryRegion? CountryRegion,
    string? FormattedAddress);

internal sealed record GeocodeAdminDistrict(string? ShortName);

internal sealed record GeocodeCountryRegion([property: JsonPropertyName("ISO")] string? Iso);
```

##### `src/Neba.Api/AzureMaps/AzureMapsGeocoder.cs` (new)

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;

using Azure.Identity;

using ErrorOr;

using Microsoft.Extensions.Options;

using Neba.Api.Geography;

using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Neba.Api.AzureMaps;

internal sealed class AzureMapsGeocoder(
    HttpClient httpClient,
    IOptions<AzureMapsGeocodingSettings> settings,
    ILogger<AzureMapsGeocoder> logger)
    : IAddressGeocoder
{
    private const int MaxMatches = 5;

    // The leading slash matters: "geocode:batch" alone parses as a URI with the scheme "geocode".
    private static readonly Uri BatchUri = new("/geocode:batch?api-version=2026-01-01", UriKind.Relative);

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<ErrorOr<IReadOnlyList<AddressMatch>>> SearchAsync(
        AddressSearch search, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(search);

        if (string.IsNullOrWhiteSpace(settings.Value.AccountId))
        {
            logger.LogAddressLookupNotConfigured();
            return GeocodingErrors.NotAvailable;
        }

        var request = new GeocodeBatchRequest(
        [
            new GeocodeBatchRequestItem(
                search.Street,
                NullIfBlank(search.City),
                search.Region,
                NullIfBlank(search.PostalCode),
                search.Country.Value,
                MaxMatches)
        ]);

        try
        {
            using var response = await httpClient.PostAsJsonAsync(BatchUri, request, SerializerOptions, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogAddressLookupRefused((int)response.StatusCode);
                return GeocodingErrors.NotAvailable;
            }

            var body = await response.Content.ReadFromJsonAsync<GeocodeBatchResponse>(SerializerOptions, cancellationToken);

            if (body?.BatchItems is not [var item, ..])
            {
                logger.LogAddressLookupEmptyResponse();
                return GeocodingErrors.NotAvailable;
            }

            if (item.Error is { } error)
            {
                logger.LogAddressLookupItemFailed(error.Code);
                return GeocodingErrors.NotAvailable;
            }

            IReadOnlyList<AddressMatch> matches = [.. (item.Features ?? []).Select(ToMatch).OfType<AddressMatch>()];

            return matches.ToErrorOr(); // ErrorOrFactory.From fails the build (S6966).
        }
        catch (Exception exception) when (IsUnavailable(exception, cancellationToken))
        {
            // The type only: exception text could quote the request or response.
            logger.LogAddressLookupFailed(exception.GetType().Name);
            return GeocodingErrors.NotAvailable;
        }
    }

    private static bool IsUnavailable(Exception exception, CancellationToken cancellationToken)
        => exception is HttpRequestException
            or TimeoutRejectedException
            or BrokenCircuitException
            or AuthenticationFailedException
            or JsonException
            or NotSupportedException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    private static AddressMatch? ToMatch(GeocodeFeature feature)
    {
        if (feature.Geometry?.Coordinates is not [var longitude, var latitude, ..]
            || feature.Properties is not { Address: { } address } properties)
        {
            return null;
        }

        var coordinates = Coordinates.Create(latitude, longitude);

        if (coordinates.IsError)
        {
            return null;
        }

        return new AddressMatch
        {
            FormattedAddress = address.FormattedAddress ?? string.Empty,
            Street = NullIfBlank(address.AddressLine) ?? $"{address.StreetNumber} {address.StreetName}".Trim(),
            City = address.Locality ?? string.Empty,
            Region = address.AdminDistricts is [var district, ..] ? district.ShortName ?? string.Empty : string.Empty,
            PostalCode = address.PostalCode ?? string.Empty,
            CountryCode = address.CountryRegion?.Iso ?? string.Empty,
            Coordinates = coordinates.Value,
            Confidence = properties.Confidence ?? string.Empty,
            MatchCodes = [.. properties.MatchCodes ?? []],
            Type = properties.Type ?? string.Empty
        };
    }

    private static string? NullIfBlank(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value;
}

internal static partial class AzureMapsGeocoderLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Address lookup is not configured: no Azure Maps account ID.")]
    public static partial void LogAddressLookupNotConfigured(this ILogger<AzureMapsGeocoder> logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Address lookup was refused with status {StatusCode}.")]
    public static partial void LogAddressLookupRefused(this ILogger<AzureMapsGeocoder> logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Address lookup returned no batch item.")]
    public static partial void LogAddressLookupEmptyResponse(this ILogger<AzureMapsGeocoder> logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Address lookup item failed with code {ErrorCode}.")]
    public static partial void LogAddressLookupItemFailed(this ILogger<AzureMapsGeocoder> logger, string? errorCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Address lookup failed ({ExceptionType}).")]
    public static partial void LogAddressLookupFailed(this ILogger<AzureMapsGeocoder> logger, string exceptionType);
}
```

##### `src/Neba.Api/AzureMaps/AzureMapsConfiguration.cs` (new)

```csharp
using Azure.Core;
using Azure.Identity;

using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

using Neba.Api.Geography;

namespace Neba.Api.AzureMaps;

internal static class AzureMapsConfiguration
{
    internal const string CredentialKey = "azure-maps";

    private static readonly Uri BaseAddress = new("https://atlas.microsoft.com/");

    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddAzureMaps()
        {
            builder.Services
                .AddOptions<AzureMapsGeocodingSettings>()
                .Bind(builder.Configuration.GetSection(AzureMapsGeocodingSettings.SectionName));

            // Keyed, so tests can swap it and no other client picks it up.
            builder.Services.AddKeyedSingleton<TokenCredential>(CredentialKey, (_, _) => new DefaultAzureCredential());

            builder.Services.AddTransient(sp => new AzureMapsAuthorizationHandler(
                sp.GetRequiredKeyedService<TokenCredential>(CredentialKey),
                sp.GetRequiredService<IOptions<AzureMapsGeocodingSettings>>()));

            var client = builder.Services.AddHttpClient<IAddressGeocoder, AzureMapsGeocoder>(
                http => http.BaseAddress = BaseAddress);

            // AddServiceDefaults gives every client the standard handler (30 seconds in all). Replace it. The API is
            // marked experimental (EXTEXP0001).
#pragma warning disable EXTEXP0001
            client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
            client.AddStandardResilienceHandler(ConfigureResilience);

            // Added after resilience, so getting a token counts against the time limit.
            client.AddHttpMessageHandler<AzureMapsAuthorizationHandler>();

            builder.Services.AddSingleton<IAddressMatchProtector, AddressMatchProtector>();

            return builder;
        }
    }

    private static void ConfigureResilience(HttpStandardResilienceOptions options)
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(4);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
        options.Retry.MaxRetryAttempts = 1;
        options.Retry.Delay = TimeSpan.FromMilliseconds(500);
    }
}
```

##### `src/Neba.Api/InfrastructureConfiguration.cs` (edit)

```csharp
using Neba.Api.AzureMaps;
// ...

            builder.Services.AddSeries();
            builder.AddAzureMaps();

            builder.Services.AddSingleton(TimeProvider.System);
            // ...
```

##### `src/Neba.Api/Features/Bowlers/ISoftwareAddressWriteBack.cs` (new)

```csharp
namespace Neba.Api.Features.Bowlers;

/// <summary>
/// Whether verified addresses can be sent to the organization management software. Implemented in <c>Legacy</c>;
/// removed at Software sunset.
/// </summary>
internal interface ISoftwareAddressWriteBack
{
    bool IsEnabled { get; }
}
```

##### `src/Neba.Api/Legacy/LegacySoftwareAddressWriteBack.cs` (new)

```csharp
using Microsoft.Extensions.Options;

using Neba.Api.Features.Bowlers;

namespace Neba.Api.Legacy;

internal sealed class LegacySoftwareAddressWriteBack(IOptions<LegacySettings> settings)
    : ISoftwareAddressWriteBack
{
    public bool IsEnabled => settings.Value.CanWrite;
}
```

##### `src/Neba.Api/Legacy/LegacyWriteConnectionFactory.cs` (new)

```csharp
using System.Data.Common;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace Neba.Api.Legacy;

// The only way to a connection that can write to the Software's database. Only SendBowlerAddressToSoftware may take it
// (architecture test). Not an IDbConnection registration, which is what the read jobs take.
internal sealed class LegacyWriteConnectionFactory(IOptions<LegacySettings> settings)
{
    public DbConnection Create()
        => new SqlConnection(BuildConnectionString(settings.Value));

    // The server and database always come from the read connection string.
    internal static string BuildConnectionString(LegacySettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!settings.CanWrite)
        {
            throw new InvalidOperationException("The Software write connection is not configured.");
        }

        var builder = new SqlConnectionStringBuilder(settings.ConnectionString);

        // So the write login is the one used.
        builder.Remove("Integrated Security");
        builder.Remove("Authentication");
        builder.UserID = settings.WriteUsername;
        builder.Password = settings.WritePassword;

        return builder.ConnectionString;
    }

    // The read login without any "@server" suffix; empty when the connection string names none.
    internal static string ReadUsername(string connectionString)
        => string.IsNullOrWhiteSpace(connectionString)
            ? string.Empty
            : LoginName(new SqlConnectionStringBuilder(connectionString).UserID);

    internal static string LoginName(string username)
        => username.Trim().Split('@')[0];
}
```

##### `src/Neba.Api/Legacy/LegacySettings.cs` (edit)

```csharp
    // ...

    /// <summary>Login that writes addresses to the Software's database. Required outside Development.</summary>
    public string WriteUsername { get; init; } = string.Empty;

    /// <summary>Password of <see cref="WriteUsername"/>. Required outside Development.</summary>
    public string WritePassword { get; init; } = string.Empty;

    public bool CanWrite
        => !string.IsNullOrWhiteSpace(ConnectionString)
            && !string.IsNullOrWhiteSpace(WriteUsername)
            && !string.IsNullOrWhiteSpace(WritePassword);
```

##### `src/Neba.Api/Legacy/LegacyConfiguration.cs` (edit)

```csharp
using Neba.Api.Features.Bowlers;
// ...

            builder.Services
                .AddOptions<LegacySettings>()
                .Bind(builder.Configuration.GetSection("Legacy"))
                .Validate<IHostEnvironment>(
                    (settings, environment) => environment.IsDevelopment() || !string.IsNullOrWhiteSpace(settings.SsnPassphrase),
                    "Legacy:SsnPassphrase is required outside Development.")
                .Validate<IHostEnvironment>(
                    (settings, environment) => environment.IsDevelopment()
                        || (!string.IsNullOrWhiteSpace(settings.WriteUsername) && !string.IsNullOrWhiteSpace(settings.WritePassword)),
                    "Legacy:WriteUsername and Legacy:WritePassword are required outside Development.")
                .Validate(
                    settings => string.IsNullOrWhiteSpace(settings.WriteUsername)
                        || !string.Equals(
                            LegacyWriteConnectionFactory.LoginName(settings.WriteUsername),
                            LegacyWriteConnectionFactory.ReadUsername(settings.ConnectionString),
                            StringComparison.OrdinalIgnoreCase),
                    "Legacy:WriteUsername must not be the read login in Legacy:ConnectionString.")
                .ValidateOnStart();

            builder.Services.AddSingleton<LegacyDecryptor>();
            builder.Services.AddSingleton<LegacyWriteConnectionFactory>();
            builder.Services.AddSingleton<ISoftwareAddressWriteBack, LegacySoftwareAddressWriteBack>();
            // ...
```

##### `src/Neba.Api/BackgroundJobs/IJobAttempt.cs` (new)

```csharp
namespace Neba.Api.BackgroundJobs;

/// <summary>Tells a running job whether Hangfire will retry it if it fails.</summary>
internal interface IJobAttempt
{
    /// <summary>True when a failure now is final. False outside a job.</summary>
    bool IsFinal { get; }
}
```

##### `src/Neba.Api/BackgroundJobs/HangfireJobAttempt.cs` (new)

```csharp
using System.Globalization;

namespace Neba.Api.BackgroundJobs;

// AutomaticRetryAttribute counts earlier retries in the RetryCount job parameter. Not for jobs marked
// [NoAutomaticRetry].
internal sealed class HangfireJobAttempt(HangfireSettings settings)
    : IJobAttempt
{
    private const string RetryCountParameter = "RetryCount";

    public bool IsFinal
    {
        get
        {
            if (AmbientJobConsole.Context is not { } context)
            {
                return false;
            }

            var stored = context.Connection.GetJobParameter(context.BackgroundJob.Id, RetryCountParameter);
            var retries = int.TryParse(stored, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count)
                ? count
                : 0;

            return retries >= settings.AutomaticRetryAttempts;
        }
    }
}
```

##### `src/Neba.Api/BackgroundJobs/BackgroundJobConfiguration.cs` (edit)

```csharp
            // ...
            services.AddScoped<IKeyedLockProvider, HangfireKeyedLockProvider>();
            services.AddSingleton<IJobAttempt, HangfireJobAttempt>();
            // ...
```

##### `src/Neba.Api/Legacy/Bowlers/LegacyAddressWriteRow.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;

namespace Neba.Api.Legacy.Bowlers;

// The values written to the Software. The UPDATE and the saved synced text both come from this one set.
internal sealed record LegacyAddressWriteRow(
    string Street,
    string City,
    string State,
    string Zip,
    decimal Latitude,
    decimal Longitude)
{
    internal const int MaxStreetLength = 50;
    internal const int MaxCityLength = 50;
    private const int CoordinateDecimals = 5;

    internal const bool Verified = true;

    public bool FitsSoftwareColumns
        => Street.Length <= MaxStreetLength && City.Length <= MaxCityLength;

    public string Text
        => LegacyContactMapping.Normalize(Street, City, State, Zip);

    /// <summary>Null unless the address is a verified US address, the only kind that is sent.</summary>
    public static LegacyAddressWriteRow? FromAddress(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.Coordinates is not { } coordinates || address.Country != Country.UnitedStates)
        {
            return null;
        }

        return new LegacyAddressWriteRow(
            $"{address.Street.Trim()} {address.Unit?.Trim()}".Trim(),
            address.City.Trim(),
            address.Region,
            address.PostalCode,
            Round(coordinates.Latitude),
            Round(coordinates.Longitude));
    }

    /// <summary>Whether the Software already holds this address, its coordinates and the verified mark.</summary>
    public bool IsHeldBy(LegacySoftwareAddressRow current)
    {
        ArgumentNullException.ThrowIfNull(current);

        return string.Equals(current.Text, Text, StringComparison.Ordinal)
            && current.Latitude == Latitude
            && current.Longitude == Longitude
            && current.Verified == Verified;
    }

    private static decimal Round(double value)
        => decimal.Round((decimal)value, CoordinateDecimals, MidpointRounding.AwayFromZero);
}
```

##### `src/Neba.Api/Legacy/Bowlers/LegacySoftwareAddressRow.cs` (new)

```csharp
namespace Neba.Api.Legacy.Bowlers;

// A Software bowler's address as read through the write login. Dapper matches the constructor by name and position.
internal sealed record LegacySoftwareAddressRow(
    string Street,
    string City,
    string State,
    string Zip,
    decimal? Latitude,
    decimal? Longitude,
    bool Verified,
    bool Deceased)
{
    internal const string SelectColumns = """
        MailingAddress_Street AS Street,
        MailingAddress_City AS City,
        MailingAddress_State AS State,
        MailingAddress_Zip AS Zip,
        MailingAddress_Latitude AS Latitude,
        MailingAddress_Longitude AS Longitude,
        MailingAddress_Verified AS Verified,
        Deceased
        """;

    public string Text
        => LegacyContactMapping.Normalize(Street, City, State, Zip);

    public bool IsBlank
        => LegacyContactMapping.IsBlank(Street, City, Zip);
}
```

##### `src/Neba.Api/Legacy/Bowlers/LegacyAddressWriteException.cs` (new)

```csharp
using Microsoft.Data.SqlClient;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Replaces whatever a call to the organization management software threw. Those messages can quote values, and
/// Hangfire, the logs and the job failure alert would keep them, so <see cref="Sanitize"/> adds no inner exception.
/// </summary>
public sealed class LegacyAddressWriteException
    : Exception
{
    /// <summary>Creates the exception.</summary>
    public LegacyAddressWriteException()
    { }

    /// <summary>Creates the exception with a message.</summary>
    public LegacyAddressWriteException(string message)
        : base(message)
    { }

    /// <summary>Creates the exception with a message and a cause.</summary>
    public LegacyAddressWriteException(string message, Exception innerException)
        : base(message, innerException)
    { }

    /// <summary>The SQL Server error number, when the cause was a SQL error.</summary>
    public int? ErrorNumber { get; private init; }

    /// <summary>A replacement that carries only the error number or the type name of <paramref name="exception"/>.</summary>
    public static LegacyAddressWriteException Sanitize(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception is SqlException sql
            ? new LegacyAddressWriteException($"Writing an address to the Software failed (SQL error {sql.Number}).")
            {
                ErrorNumber = sql.Number
            }
            : new LegacyAddressWriteException($"Writing an address to the Software failed ({exception.GetType().Name}).");
    }
}
```

##### `src/Neba.Api/Legacy/Bowlers/SendBowlerAddressToSoftware.cs` (new)

```csharp
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Dapper;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Writes a bowler's verified address to the Software, only while the Software still holds the address last synced.
/// Safe to repeat. Removed at Software sunset.
/// </summary>
internal sealed class SendBowlerAddressToSoftware(
    AppDbContext db,
    LegacyWriteConnectionFactory connectionFactory,
    IKeyedLockProvider lockProvider,
    IManualInterventionNotifier manualInterventionNotifier,
    IJobAttempt jobAttempt,
    TimeProvider timeProvider,
    ILogger<SendBowlerAddressToSoftware> logger)
    : IDomainEventJob<BowlerAddressSendRequested>
{
    internal const string AlertTitle = "Bowler address not sent to the Software";

    internal static readonly TimeSpan LockWait = TimeSpan.FromSeconds(60);

    private const int SaveAttempts = 3;

    internal static string LockKey(BowlerId bowlerId)
        => $"bowler-address-send:{bowlerId}";

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Every Software failure must be sanitized: its message can quote an address.")]
    public async Task HandleAsync(BowlerAddressSendRequested domainEvent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        using var actor = LegacyActor.EnterActorScope();
        using var handle = await lockProvider.TryAcquireAsync(LockKey(domainEvent.BowlerId), LockWait, ct)
            ?? throw new InvalidOperationException("Another address send for this bowler holds the lock.");

        // Loaded after the lock, so a run that queued behind another sees what it saved.
        var bowler = await LoadAsync(domainEvent.BowlerId, ct);

        if (bowler is not { IsDeceased: false, LegacyId: { } legacyId, Address: { } address }
            || bowler.SoftwareAddressStatus != SoftwareAddressStatus.Pending
            || LegacyAddressWriteRow.FromAddress(address) is not { } target)
        {
            logger.LogAddressSendNotNeeded(domainEvent.BowlerId);
            return;
        }

        if (!target.FitsSoftwareColumns)
        {
            // Alert before saving: once the status is saved, a retry stops above and would never alert.
            await NotifyAsync(legacyId, "TooLong", errorNumber: null, ct);
            await MarkIfCurrentAsync(bowler.Id, target, (current, now) => current.MarkSoftwareSendTooLong(now), ct);
            return;
        }

        WriteOutcome outcome;

        try
        {
            outcome = await WriteAsync(legacyId, bowler.LegacyAddressText, target, ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var failure = LegacyAddressWriteException.Sanitize(exception);
            logger.LogAddressSendFailed(legacyId, exception.GetType().Name, failure.ErrorNumber);

            if (!jobAttempt.IsFinal)
            {
                throw failure;
            }

            // Returns instead of throwing, so this alert is the only one.
            if (await MarkIfCurrentAsync(bowler.Id, target, (current, now) => current.MarkSoftwareSendFailed(now), ct))
            {
                await NotifyAsync(legacyId, "Failed", failure.ErrorNumber, ct);
            }

            return;
        }

        switch (outcome)
        {
            case WriteOutcome.Written:
                await RecordWrittenAsync(bowler.Id, target, ct);
                logger.LogAddressSent(legacyId);
                break;
            case WriteOutcome.Missing:
                await NotifyAsync(legacyId, "MissingRow", errorNumber: null, ct);
                await MarkIfCurrentAsync(bowler.Id, target, (current, now) => current.MarkSoftwareSendFailed(now), ct);
                break;
            default:
                logger.LogAddressChangedInSoftware(legacyId);
                await MarkIfCurrentAsync(
                    bowler.Id, target, (current, now) => current.MarkSoftwareSendChangedInSoftware(now), ct);
                break;
        }
    }

    private async Task<WriteOutcome> WriteAsync(
        int legacyId, string? syncedText, LegacyAddressWriteRow target, CancellationToken ct)
    {
        await using var connection = connectionFactory.Create();

        var current = await ReadAsync(connection, legacyId, ct);

        if (current is null)
        {
            return WriteOutcome.Missing;
        }

        if (current.Deceased)
        {
            return WriteOutcome.ChangedInSoftware;
        }

        if (target.IsHeldBy(current))
        {
            return WriteOutcome.Written;
        }

        var mayWrite = current.IsBlank
            || string.Equals(current.Text, syncedText, StringComparison.Ordinal)
            // Same text, different coordinates or verified mark.
            || string.Equals(current.Text, target.Text, StringComparison.Ordinal);

        if (!mayWrite)
        {
            return WriteOutcome.ChangedInSoftware;
        }

        // The raw values just read are in the WHERE, so a change in between writes nothing.
        const string updateSql = """
            UPDATE
                Bowlers
            SET
                MailingAddress_Street = @Street,
                MailingAddress_City = @City,
                MailingAddress_State = @State,
                MailingAddress_Zip = @Zip,
                MailingAddress_Latitude = @Latitude,
                MailingAddress_Longitude = @Longitude,
                MailingAddress_Verified = @Verified
            WHERE
                Id = @Id
                AND MailingAddress_Street = @CurrentStreet
                AND MailingAddress_City = @CurrentCity
                AND MailingAddress_State = @CurrentState
                AND MailingAddress_Zip = @CurrentZip
                AND Deceased = 0
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            updateSql,
            new
            {
                Id = legacyId,
                target.Street,
                target.City,
                target.State,
                target.Zip,
                target.Latitude,
                target.Longitude,
                LegacyAddressWriteRow.Verified,
                CurrentStreet = current.Street,
                CurrentCity = current.City,
                CurrentState = current.State,
                CurrentZip = current.Zip
            },
            cancellationToken: ct));
#pragma warning restore DAP005

        if (updated == 1)
        {
            return WriteOutcome.Written;
        }

        var after = await ReadAsync(connection, legacyId, ct);

        return after is { Deceased: false } && target.IsHeldBy(after)
            ? WriteOutcome.Written
            : WriteOutcome.ChangedInSoftware;
    }

    private static async Task<LegacySoftwareAddressRow?> ReadAsync(DbConnection connection, int legacyId, CancellationToken ct)
    {
#pragma warning disable DAP005
        return await connection.QuerySingleOrDefaultAsync<LegacySoftwareAddressRow>(new CommandDefinition(
            $"""
            SELECT
                {LegacySoftwareAddressRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Id = @Id
            """,
            new { Id = legacyId },
            cancellationToken: ct));
#pragma warning restore DAP005
    }

    private Task<bool> RecordWrittenAsync(BowlerId bowlerId, LegacyAddressWriteRow written, CancellationToken ct)
        => SaveAsync(
            bowlerId,
            bowler =>
            {
                // Recorded even when the website moved on: the Software now holds this text.
                bowler.RecordSoftwareAddressWritten(written.Text, IsStillCurrent(bowler, written));
                return true;
            },
            ct);

    private Task<bool> MarkIfCurrentAsync(
        BowlerId bowlerId, LegacyAddressWriteRow target, Action<Bowler, DateTimeOffset> mark, CancellationToken ct)
        => SaveAsync(
            bowlerId,
            bowler =>
            {
                // A newer save owns the status.
                if (!IsStillCurrent(bowler, target))
                {
                    return false;
                }

                mark(bowler, timeProvider.GetUtcNow());
                return true;
            },
            ct);

    private static bool IsStillCurrent(Bowler bowler, LegacyAddressWriteRow target)
        => bowler.SoftwareAddressStatus == SoftwareAddressStatus.Pending
            && bowler.Address is { } address
            && LegacyAddressWriteRow.FromAddress(address) == target;

    // Reloads and applies again when another writer moved the row version. False when there was nothing to save.
    private async Task<bool> SaveAsync(BowlerId bowlerId, Func<Bowler, bool> apply, CancellationToken ct)
    {
        var attempt = 0;

        while (true)
        {
            attempt++;
            db.ChangeTracker.Clear();
            var bowler = await LoadAsync(bowlerId, ct);

            if (bowler is null || !apply(bowler))
            {
                return false;
            }

            try
            {
                await db.SaveChangesAsync(ct);
                return true;
            }
            catch (DbUpdateConcurrencyException exception) when (attempt < SaveAttempts)
            {
                logger.LogAddressSendSaveConflict(exception, bowlerId, attempt);
            }
        }
    }

    private Task<Bowler?> LoadAsync(BowlerId bowlerId, CancellationToken ct)
        => db.Bowlers.SingleOrDefaultAsync(bowler => bowler.Id == bowlerId, ct);

    // Legacy ID and reason only, never an address.
    private Task NotifyAsync(int legacyId, string reason, int? errorNumber, CancellationToken ct)
    {
        var fields = new Dictionary<string, string>
        {
            ["LegacyBowlerId"] = legacyId.ToString(CultureInfo.InvariantCulture),
            ["Reason"] = reason
        };

        if (errorNumber is { } number)
        {
            fields["SqlErrorNumber"] = number.ToString(CultureInfo.InvariantCulture);
        }

        return manualInterventionNotifier.NotifyAsync(
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                AlertTitle,
                "A verified address was saved on the website but not in the Software. "
                + "Failed: use Try again under Bowlers > Addresses. TooLong: shorten the address there. "
                + "MissingRow: the Software has no bowler with this ID.",
                fields),
            ct);
    }

    private enum WriteOutcome
    {
        Written,
        Missing,
        ChangedInSoftware
    }
}

internal static partial class SendBowlerAddressToSoftwareLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "No address send needed for bowler {BowlerId}.")]
    public static partial void LogAddressSendNotNeeded(this ILogger<SendBowlerAddressToSoftware> logger, BowlerId bowlerId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Address written to the Software for legacy bowler {LegacyBowlerId}.")]
    public static partial void LogAddressSent(this ILogger<SendBowlerAddressToSoftware> logger, int legacyBowlerId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Address not written: the Software's address changed for legacy bowler {LegacyBowlerId}.")]
    public static partial void LogAddressChangedInSoftware(this ILogger<SendBowlerAddressToSoftware> logger, int legacyBowlerId);

    // No exception parameter: its message can quote an address.
    [LoggerMessage(Level = LogLevel.Error, Message = "Writing the address of legacy bowler {LegacyBowlerId} failed ({ExceptionType}, SQL error {ErrorNumber}).")]
    public static partial void LogAddressSendFailed(
        this ILogger<SendBowlerAddressToSoftware> logger, int legacyBowlerId, string exceptionType, int? errorNumber);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bowler {BowlerId} changed while saving its send state (attempt {Attempt}); reloading.")]
    public static partial void LogAddressSendSaveConflict(
        this ILogger<SendBowlerAddressToSoftware> logger, Exception exception, BowlerId bowlerId, int attempt);
}
```

##### `src/Neba.Api/Legacy/Bowlers/LegacyBowlerMapping.cs` (edit)

```csharp
internal enum LegacyContactProblem
{
    AddressUnreadable,
    EmailInvalid,
    StandInChanged,
    StandInWithoutAddress,
    OldAddressReturned
}

// ...

    // The Software's address is taken only when its own text changed since the last sync.
    private static bool ApplyAddress(Bowler bowler, LegacyBowlerRow row, List<LegacyContactProblem> problems)
    {
        var read = LegacyContactMapping.ReadAddress(row);

        // Before the switch on kind, so blank, unreadable and stand-in rows count too.
        var changed = ReportOldAddressReturned(bowler, read.Text ?? string.Empty, problems);

        if (read.Kind == LegacyAddressKind.Blank)
        {
            return changed;
        }

        if (read.Kind == LegacyAddressKind.Unreadable)
        {
            // The saved text stays as the last address applied, so it is not updated here.
            problems.Add(LegacyContactProblem.AddressUnreadable);
            return changed;
        }

        var textChanged = !string.Equals(bowler.LegacyAddressText, read.Text, StringComparison.Ordinal);

        if (read.Kind == LegacyAddressKind.StandIn)
        {
            // A stand-in never replaces the website's address; staff update the website by hand.
            if (bowler.Address is null)
            {
                problems.Add(LegacyContactProblem.StandInWithoutAddress);
            }
            else if (textChanged)
            {
                problems.Add(LegacyContactProblem.StandInChanged);
            }

            if (textChanged)
            {
                changed |= SetLegacyAddressText(bowler, read.Text);
                changed |= ClearSoftwareAddressStatus(bowler);
            }

            return changed;
        }

        // Same text as last time: the website keeps its own, which may be verified or not yet sent.
        if (!textChanged && bowler.Address is not null)
        {
            return changed;
        }

        changed |= SetLegacyAddressText(bowler, read.Text);

        if (bowler.Address is not null
            && string.Equals(LegacyContactMapping.Normalize(bowler.Address), read.Text, StringComparison.Ordinal))
        {
            // Both systems agree, so nothing is outstanding. Coordinates and the mark stay.
            changed |= ClearSoftwareAddressStatus(bowler);
            return changed;
        }

        // A new Address carries no coordinates, so a changed address is no longer verified.
        bowler.ChangeAddress(read.Address!);
        return true;
    }

    // The Software saves every column at once, so an old screen saved there can bring back the replaced address.
    private static bool ReportOldAddressReturned(Bowler bowler, string text, List<LegacyContactProblem> problems)
    {
        if (bowler.SoftwarePreviousAddressText is not { } previous
            || !string.Equals(previous, text, StringComparison.Ordinal)
            || string.Equals(bowler.LegacyAddressText ?? string.Empty, text, StringComparison.Ordinal))
        {
            return false;
        }

        problems.Add(LegacyContactProblem.OldAddressReturned);
        bowler.ClearSoftwarePreviousAddressText();
        return true;
    }

    private static bool ClearSoftwareAddressStatus(Bowler bowler)
    {
        if (bowler.SoftwareAddressStatus is null)
        {
            return false;
        }

        bowler.ClearSoftwareAddressStatus();
        return true;
    }

// ...

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId} has contact problem {Problem}.")]
    public static partial void LogLegacyContactProblem(this ILogger logger, int legacyBowlerId, LegacyContactProblem problem);
```

##### `src/Neba.Api/Legacy/Bowlers/LegacyContactAlerts.cs` (edit)

```csharp
    public const string Body =
        "These legacy bowlers need a person to check their contact details; the rest of each bowler saved. "
        + "AddressUnreadable: the website kept its own address; fix it in the Software. "
        + "EmailInvalid: the website kept its own email; fix it in the Software. "
        + "StandInChanged: the ZIP 99999 address changed in the Software; update the website by hand. "
        + "StandInWithoutAddress: the Software has a ZIP 99999 address and the website has none; enter it by hand. "
        + "OldAddressReturned: the Software shows again an address the website had replaced, perhaps from an old screen "
        + "saved there; check which is right and verify the address again.";
```

##### `src/Neba.Api/Legacy/Bowlers/LegacyContactMapping.cs` (edit)

```csharp
    public static LegacyAddressRead ReadAddress(LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (IsBlank(row.Street, row.City, row.Zip))
        {
            return BlankAddress;
        }

        // ... unchanged
    }

    /// <summary>
    /// Blank means street, city and ZIP all blank. A state alone is blank too: the Software leaves only the state on a
    /// deceased bowler. Any other gap (a street with no city, say) is unreadable.
    /// </summary>
    public static bool IsBlank(string? street, string? city, string? zip)
        => string.IsNullOrWhiteSpace(street) && string.IsNullOrWhiteSpace(city) && string.IsNullOrWhiteSpace(zip);

    // ...

    /// <summary>
    /// The one-line form of the Software's four address columns. Upper case, single spaces, postal code letters and
    /// digits only, so case, spacing and ZIP punctuation never read as a change. Each part is cleaned before joining,
    /// so a trailing space cannot shift a separator.
    /// </summary>
    public static string Normalize(string? street, string? city, string? region, string? postalCode)
        => $"{Clean(street)}, {Clean(city)}, {Clean(region)} {PostalCharacters(postalCode)}".TrimEnd();
```

##### `src/Neba.Api/appsettings.json` (edit)

```json
  "Legacy": {
    "ApiKey": "",
    "ConnectionString": "",
    "WriteUsername": "",
    "WritePassword": ""
  },

  "AzureMaps": {
    "AccountId": ""
  },
```

##### `src/Neba.AppHost/AppHost.cs` (edit)

```csharp
    // inside if (builder.ExecutionContext.IsPublishMode)
    (string SecretName, string ParameterName)[] piiSecrets =
    [
        ("Encryption--Keys--BowlerPii--HashKey", "bowlerPiiHashKey"),
        ("Legacy--SsnPassphrase", "legacySsnPassphrase"),
        // The login that writes to the Software's database. Only api may read it.
        ("Legacy--WriteUsername", "legacyWriteUsername"),
        ("Legacy--WritePassword", "legacyWritePassword"),
    ];

    // ...

    // The api's identity, declared so maps.bicep can grant it a role. It keeps the name Aspire gives the identity it
    // would otherwise create, so the deploy must not replace it. Check the what-if before the first deploy.
    var apiIdentity = builder.AddAzureUserAssignedIdentity("api-identity");

    api
        .WithAzureUserAssignedIdentity(apiIdentity)
        .WithReference(appInsights)
        // ... existing chain unchanged

    // No Aspire.Hosting.Azure.Maps / Azure.Provisioning.Maps package exists, so the Maps
    // account is provisioned via a handwritten Bicep template. The website uses the subscription
    // key (via Key Vault, issue #115); the api uses its managed identity and a role on the account.
    var maps = builder.AddBicepTemplate("maps", "maps.bicep")
        .WithParameter(keyVaultNameParameter, keyVault.Resource.NameOutputReference)
        .WithParameter("apiPrincipalId", apiIdentity.Resource.PrincipalId);

    api.WithEnvironment("AzureMaps__AccountId", maps.GetOutput("mapsAccountUniqueId"));
```

##### `src/Neba.AppHost/maps.bicep` (edit)

```bicep
// ... existing params

@description('Principal id of the api managed identity, which looks addresses up.')
param apiPrincipalId string

// Azure Maps Data Read and Batch Role. The search-only role is refused for geocode:batch (tested 2026-12-03): the
// batch call needs services/batch/action. This is the smallest built-in role with it, and it cannot write or delete.
var dataReadAndBatchRoleId = 'd6470a16-71bd-43ab-86b3-6f3a73f4e787'

// ... existing keyVault, mapsAccount and mapsSubscriptionKeySecret

resource apiMapsRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: mapsAccount
  name: guid(mapsAccount.id, apiPrincipalId, dataReadAndBatchRoleId)
  properties: {
    principalId: apiPrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', dataReadAndBatchRoleId)
  }
}

// ... existing output
```

##### `.github/workflows/cd.yml` (edit)

```yaml
          # in the deploy step's env, after Parameters__legacySsnPassphrase
          Parameters__legacyWriteUsername: ${{ secrets.LEGACY_DB_WEBSITE_USERNAME }}
          Parameters__legacyWritePassword: ${{ secrets.LEGACY_DB_WEBSITE_PASSWORD }}
```

##### `.github/workflows/hotfix.yml` (edit)

```yaml
          # in the deploy step's env, after Parameters__legacySsnPassphrase
          Parameters__legacyWriteUsername: ${{ secrets.LEGACY_DB_WEBSITE_USERNAME }}
          Parameters__legacyWritePassword: ${{ secrets.LEGACY_DB_WEBSITE_PASSWORD }}
```

##### `.github/workflows/staging.yml` (edit)

```yaml
          # in the deploy step's env, after Parameters__legacySsnPassphrase
          Parameters__legacyWriteUsername: ${{ secrets.LEGACY_DB_WEBSITE_USERNAME }}
          Parameters__legacyWritePassword: ${{ secrets.LEGACY_DB_WEBSITE_PASSWORD }}
```

##### `docs/learnings/aspire-deploy.md` (edit)

```markdown
<!-- "How values reach the AppHost" table: add after the bowlerPiiHashKey row. "Ten secret parameters" stays. -->
| `legacyWriteUsername`, `legacyWritePassword` | `LEGACY_DB_WEBSITE_USERNAME`, `LEGACY_DB_WEBSITE_PASSWORD` | Written to `piivault`. The login that writes bowler addresses to the Software; it must differ from the user in `LEGACY_DB_CONNECTION_STRING`, or the api fails at startup. Run the grant script on the database first. |

<!-- "Things that bite": add after the LEGACY_DB_CONNECTION_STRING bullet. -->
- Staging must never write to the live Software database: its `LEGACY_DB_CONNECTION_STRING` is a copy or the placeholder. It still needs both write secrets, non-blank and not `none`.
- The api finds the Maps account by `AzureMaps__AccountId` and uses its managed identity. Locally, set `AzureMaps:AccountId` in the api's user secrets and give your own Azure sign-in the same role on the account.
```

##### `data-migration/v1.5.0- Software Write Grants.sql` (new)

```sql
-- Grants for the website's write login on the Software's database (issue #295).
-- The product owner runs this as an administrator on every copy of the database, before the code deploys.
-- Replace <write-user>, <password> and <ssn-column>. Keep the real names out of the repository.

IF DATABASE_PRINCIPAL_ID(N'<write-user>') IS NULL
    CREATE USER [<write-user>] WITH PASSWORD = N'<password>';  -- or: FOR LOGIN [<write-login>]
GO

GRANT SELECT ON dbo.Bowlers (Id, MailingAddress_Street, MailingAddress_City, MailingAddress_State,
    MailingAddress_Zip, MailingAddress_Latitude, MailingAddress_Longitude, MailingAddress_Verified, Deceased)
    TO [<write-user>];

GRANT UPDATE ON dbo.Bowlers (MailingAddress_Street, MailingAddress_City, MailingAddress_State,
    MailingAddress_Zip, MailingAddress_Latitude, MailingAddress_Longitude, MailingAddress_Verified)
    TO [<write-user>];
GO

-- Checks. Expect only the column grants above (and CONNECT), no DENY and no role.
SELECT permission_name, state_desc, OBJECT_NAME(major_id) AS object_name, COL_NAME(major_id, minor_id) AS column_name
FROM sys.database_permissions
WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID(N'<write-user>');

SELECT USER_NAME(role_principal_id) AS role_name
FROM sys.database_role_members
WHERE member_principal_id = DATABASE_PRINCIPAL_ID(N'<write-user>');

EXECUTE AS USER = N'<write-user>';
SELECT
    HAS_PERMS_BY_NAME(N'dbo.Bowlers', N'OBJECT', N'UPDATE', N'MailingAddress_Street', N'COLUMN') AS update_street,  -- 1
    HAS_PERMS_BY_NAME(N'dbo.Bowlers', N'OBJECT', N'SELECT', N'<ssn-column>', N'COLUMN') AS read_ssn,                -- 0
    HAS_PERMS_BY_NAME(N'dbo.Bowlers', N'OBJECT', N'UPDATE', N'LastName', N'COLUMN') AS update_name,                 -- 0
    HAS_PERMS_BY_NAME(N'dbo.Bowlers', N'OBJECT', N'UPDATE', N'Deceased', N'COLUMN') AS update_deceased;             -- 0
REVERT;
```

##### Part A code: public signatures

```csharp
// Neba.Api.Features.Bowlers.Domain.Bowler
static readonly TimeSpan PendingSendCutoff;
bool AddressCannotBeVerified { get; private set; }
SoftwareAddressStatus? SoftwareAddressStatus { get; private set; }
DateTimeOffset? SoftwareAddressStatusAt { get; private set; }
string? SoftwarePreviousAddressText { get; private set; }            // [PersonalData]
uint Version { get; private set; }
public static bool IsNotSentToSoftware(SoftwareAddressStatus? status, DateTimeOffset? statusAt, DateTimeOffset now);
public static bool IsSoftwareSendRetryable(SoftwareAddressStatus? status, DateTimeOffset? statusAt, DateTimeOffset now);
// stale Pending: statusAt < now - PendingSendCutoff (exactly on the cutoff is not stale). Queries must match:
// compute staleBefore = now - Bowler.PendingSendCutoff outside the expression.
internal void ChangeAddress(Address address);
internal ErrorOr<Success> VerifyAddress(Address address, bool writeBackAvailable, DateTimeOffset now);
internal ErrorOr<Success> KeepTypedAddress(Address address, bool cannotBeVerified);
internal ErrorOr<Success> RetrySoftwareSend(bool writeBackAvailable, DateTimeOffset now);
internal void RecordSoftwareAddressWritten(string writtenText, bool stillCurrent);
internal void MarkSoftwareSendFailed(DateTimeOffset now);
internal void MarkSoftwareSendTooLong(DateTimeOffset now);
internal void MarkSoftwareSendChangedInSoftware(DateTimeOffset now);
internal void ClearSoftwareAddressStatus();
internal void ClearSoftwarePreviousAddressText();

// SoftwareAddressStatus : SmartEnum<SoftwareAddressStatus>   Pending=1, Failed=2, TooLong=3, ChangedInSoftware=4
// BowlerAddressSendRequested : IDomainEvent { required BowlerId BowlerId }

// BowlingCenter
uint Version { get; private set; }
Address Address { get; internal set; }
internal ErrorOr<Success> VerifyAddress(Address address);

// Errors
BowlerErrors.NotFound(BowlerId)                    // 404
BowlerErrors.AddressConcurrentChange               // 409
BowlerErrors.AddressSendNotRetryable               // 409
BowlerErrors.AddressCoordinatesRequired            // 422
BowlerErrors.CannotBeVerifiedHasCoordinates        // 422
BowlingCenterErrors.NotFound(string certificationNumber)  // 404
BowlingCenterErrors.AddressConcurrentChange        // 409
BowlingCenterErrors.AddressCoordinatesRequired     // 422
AddressErrors.InvalidRegion                        // 422 (new, not in the plan table)
AddressErrors.MatchNotValid                        // 422
GeocodingErrors.NotAvailable                       // Failure; endpoint answers 200, isAvailable false

// Address
internal static ErrorOr<Address> CreateInRegion(string street, string? unit, string city, Country country,
    string region, string postalCode, Coordinates? coordinates = null);
internal bool HasSameText(Address other);

// Neba.Api.Geography
IAddressGeocoder.SearchAsync(AddressSearch, CancellationToken) : Task<ErrorOr<IReadOnlyList<AddressMatch>>>
AddressSearch { Street, City?, Region, PostalCode?, Country Country }
AddressMatch { FormattedAddress, Street, City, Region, PostalCode, CountryCode, Coordinates, Confidence,
    MatchCodes, Type; IsPartial; CanBeSelected; ToAddress() }
IAddressMatchProtector.Protect(Address) : string          // call only when CanBeSelected, with ToAddress().Value
IAddressMatchProtector.Unprotect(string) : ErrorOr<Address>   // Unit null; add with: address with { Unit = ... }

// Neba.Api.Features.Bowlers
ISoftwareAddressWriteBack { bool IsEnabled }

// Neba.Api.BackgroundJobs
IJobAttempt { bool IsFinal }

// Neba.Api.Legacy
LegacySettings.WriteUsername, WritePassword, CanWrite
LegacyWriteConnectionFactory.Create() : DbConnection
SendBowlerAddressToSoftware(AppDbContext, LegacyWriteConnectionFactory, IKeyedLockProvider,
    IManualInterventionNotifier, IJobAttempt, TimeProvider, ILogger<SendBowlerAddressToSoftware>)
SendBowlerAddressToSoftware.LockKey(BowlerId), LockWait, AlertTitle
LegacyAddressWriteRow(Street, City, State, Zip, decimal Latitude, decimal Longitude) { Verified, Text,
    FitsSoftwareColumns, FromAddress(Address), IsHeldBy(LegacySoftwareAddressRow) }
LegacySoftwareAddressRow(Street, City, State, Zip, decimal? Latitude, decimal? Longitude, bool Verified, bool Deceased)
LegacyAddressWriteException.Sanitize(Exception), ErrorNumber
LegacyContactMapping.IsBlank(street, city, zip), Normalize(street, city, region, postalCode)
LegacyContactProblem.OldAddressReturned
```

##### Part A code: not checked

Nothing was built, tested or run, and no file changed.

Maps role spike (done 2026-12-03; steps 1 to 3 settled, the staging what-if in step 2 not run, step 4 not needed):
1. The Aspire 17 XML docs show that `AddAzureUserAssignedIdentity`, `WithAzureUserAssignedIdentity` and `PrincipalId` exist. That the implicit identity is also named `api-identity`, so nothing is replaced, is from memory.
2. Run `aspire publish` before and after, and compare the identity module name, the identity's Azure resource name and every api role assignment (storage, both vaults, App Insights, Postgres). Then run a what-if on staging. `whatif-guard.sh` protects only Postgres and storage, so read the identity lines by hand. Check `PiiVaultAccessTests` still passes.
3. Test `geocode:batch` with role `6be48352-4f82-47c9-ad5e-0acacefdb005` against the real account.
4. Fallback if the identity would change: drop `apiIdentity`, the `apiPrincipalId` parameter and the role resource; keep the `AzureMaps__AccountId` line; once per environment run `az role assignment create --assignee-object-id <api principal id> --assignee-principal-type ServicePrincipal --role 6be48352-4f82-47c9-ad5e-0acacefdb005 --scope <maps account resource id>`.

From memory, not verified:
- The behaviour of `RemoveAllResilienceHandlers` followed by `AddStandardResilienceHandler`, and handler order.
- `RetryCount` is the right parameter (the repo's `OptOutAutomaticRetryAttributeTests` uses it); that final means `RetryCount >= Attempts`; that `AmbientJobConsole.Context` flows into the job.
- `SqlConnectionStringBuilder.Remove` on those two keywords; Dapper constructor mapping for `LegacySoftwareAddressRow`.
- Software column types (latitude, longitude, verified) and city length 50; the SSN column name; whether the write user already exists. The grant script was not run.
- Analyzer results (SonarAnalyzer, CA rules) on all drafts, including the three unused constructors on the exception and `Polly` namespaces resolving through the current package references.

Choices made in this code:
- `AddressErrors.InvalidRegion` and `Address.CreateInRegion` are new; part B uses the latter for typed saves.
- "Unchanged text" ignores case and outer spaces and compares field by field, so moving a unit from Street to Unit counts as a change. A case-only fix on a verified address is dropped.
- `CanBeSelected` also refuses a street over 100 or city over 50, the website's column sizes.
- The job alerts before saving for `TooLong` and a missing row (a retry may repeat the alert), and after saving for the final failure.
- The job sanitizes every exception from the Software call, not only `SqlException`, and no log takes that exception. This departs from the usual "log the exception before swallowing" habit, for privacy.
- The contact problem log message lost "the website kept its own value", which is untrue for `OldAddressReturned`.
- The grant script lives under `data-migration/`.
- The secret count in `aspire-deploy.md` stays "Ten": the new two go to `piivault`.

Depends on: `db.Bowlers`, the `Version` mapping and the new columns from the database code, and the test updates in the plan (`LegacyConfigurationTests` needs write settings outside Development).

### API code: contracts, endpoints, handlers and permissions

##### `src/Neba.Api.Contracts/Bowlers/BowlerAddressFilterValues.cs` (new)

```csharp
namespace Neba.Api.Contracts.Bowlers;

/// <summary>The values the staff bowler address list accepts as its filter.</summary>
public static class BowlerAddressFilterValues
{
    /// <summary>Has an address that is not verified. The default.</summary>
    public const string Unverified = "unverified";

    /// <summary>Has no address, or only a region.</summary>
    public const string NoAddress = "noAddress";

    /// <summary>Marked as impossible to verify.</summary>
    public const string CannotBeVerified = "cannotBeVerified";

    /// <summary>A verified address that has not reached the management software.</summary>
    public const string NotSent = "notSent";

    /// <summary>Has a verified address.</summary>
    public const string Verified = "verified";

    /// <summary>Every living bowler.</summary>
    public const string All = "all";
}
```

##### `src/Neba.Api.Contracts/Bowlers/ListBowlerAddresses/BowlerAddressListItemResponse.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.Bowlers.ListBowlerAddresses;

/// <summary>One bowler on the staff address list.</summary>
public sealed record BowlerAddressListItemResponse
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name, last name first.</summary>
    /// <example>Pell, Marcus</example>
    public required string BowlerName { get; init; }

    /// <summary>The bowler's USBC ID, when known.</summary>
    /// <example>1234-5678</example>
    public string? UsbcId { get; init; }

    /// <summary>The city of the address.</summary>
    /// <example>Woburn</example>
    [PrivateData]
    public string? City { get; init; }

    /// <summary>The state or province code of the address.</summary>
    /// <example>MA</example>
    [PrivateData]
    public string? Region { get; init; }

    /// <summary>The state of an outstanding send to the management software; null when nothing is outstanding.</summary>
    /// <example>Failed</example>
    [OpenApiSmartEnum("SoftwareAddressStatus")]
    public string? SoftwareSendStatus { get; init; }

    /// <summary>When the send status was set.</summary>
    /// <example>2026-12-02T15:00:00+00:00</example>
    public DateTimeOffset? SoftwareSendStatusAt { get; init; }

    /// <summary>Whether the address counts as not sent to the management software.</summary>
    /// <example>true</example>
    public required bool IsNotSent { get; init; }
}
```

##### `src/Neba.Api.Contracts/Bowlers/GetBowlerAddressCounts/BowlerAddressCountsResponse.cs` (new)

```csharp
namespace Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;

/// <summary>How many living bowlers each address filter holds.</summary>
public sealed record BowlerAddressCountsResponse
{
    /// <summary>Not verified.</summary>
    /// <example>120</example>
    public required int Unverified { get; init; }

    /// <summary>No address.</summary>
    /// <example>40</example>
    public required int NoAddress { get; init; }

    /// <summary>Marked as impossible to verify.</summary>
    /// <example>3</example>
    public required int CannotBeVerified { get; init; }

    /// <summary>Not sent to the management software.</summary>
    /// <example>2</example>
    public required int NotSent { get; init; }

    /// <summary>Verified.</summary>
    /// <example>2500</example>
    public required int Verified { get; init; }

    /// <summary>Every living bowler.</summary>
    /// <example>2663</example>
    public required int All { get; init; }
}
```

##### `src/Neba.Api.Contracts/Bowlers/GetBowlerAddress/BowlerAddressResponse.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.Bowlers.GetBowlerAddress;

/// <summary>One living bowler's address, for staff.</summary>
public sealed record BowlerAddressResponse
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name, last name first.</summary>
    /// <example>Pell, Marcus</example>
    public required string BowlerName { get; init; }

    /// <summary>The bowler's USBC ID, when known.</summary>
    /// <example>1234-5678</example>
    public string? UsbcId { get; init; }

    /// <summary>Street line; null when there is no address.</summary>
    /// <example>12 Main St</example>
    [PrivateData]
    public string? Street { get; init; }

    /// <summary>Unit.</summary>
    /// <example>2B</example>
    [PrivateData]
    public string? Unit { get; init; }

    /// <summary>City.</summary>
    /// <example>Woburn</example>
    [PrivateData]
    public string? City { get; init; }

    /// <summary>State or province code.</summary>
    /// <example>MA</example>
    [PrivateData]
    public string? Region { get; init; }

    /// <summary>Country code, US or CA; null when there is no address.</summary>
    /// <example>US</example>
    [OpenApiSmartEnum("Country")]
    [PrivateData]
    public string? Country { get; init; }

    /// <summary>ZIP or postal code.</summary>
    /// <example>01801</example>
    [PrivateData]
    public string? PostalCode { get; init; }

    /// <summary>Latitude; present only on a verified address.</summary>
    /// <example>42.4793</example>
    [PrivateData]
    public double? Latitude { get; init; }

    /// <summary>Longitude; present only on a verified address.</summary>
    /// <example>-71.1523</example>
    [PrivateData]
    public double? Longitude { get; init; }

    /// <summary>Whether staff marked the address as impossible to verify.</summary>
    /// <example>false</example>
    public required bool CannotBeVerified { get; init; }

    /// <summary>The state of an outstanding send to the management software; null when nothing is outstanding.</summary>
    /// <example>Failed</example>
    [OpenApiSmartEnum("SoftwareAddressStatus")]
    public string? SoftwareSendStatus { get; init; }

    /// <summary>When the send status was set.</summary>
    /// <example>2026-12-02T15:00:00+00:00</example>
    public DateTimeOffset? SoftwareSendStatusAt { get; init; }

    /// <summary>Whether the address counts as not sent.</summary>
    /// <example>true</example>
    public required bool IsNotSent { get; init; }

    /// <summary>Whether staff may send the address again now.</summary>
    /// <example>true</example>
    public required bool CanRetrySend { get; init; }

    /// <summary>False when the bowler has no record in the management software, so nothing can be sent.</summary>
    /// <example>true</example>
    public required bool IsInSoftware { get; init; }

    /// <summary>Send this back when saving.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }
}
```

##### `src/Neba.Api.Contracts/Bowlers/SaveBowlerAddress/SaveBowlerAddressRequest.cs` (new)

```csharp
namespace Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

/// <summary>Saves a bowler's address.</summary>
public sealed record SaveBowlerAddressRequest
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The address to save.</summary>
    public required SaveBowlerAddressInput Address { get; init; }
}
```

##### `src/Neba.Api.Contracts/Bowlers/SaveBowlerAddress/SaveBowlerAddressInput.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

/// <summary>A picked match or a typed address. Exactly one of <see cref="MatchToken"/> and <see cref="Typed"/>.</summary>
public sealed record SaveBowlerAddressInput
{
    /// <summary>The version read with the address.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }

    /// <summary>Unit, saved with either kind of address.</summary>
    /// <example>2B</example>
    [PrivateData]
    public string? Unit { get; init; }

    /// <summary>Marks a typed address as impossible to verify.</summary>
    /// <example>false</example>
    public bool CannotBeVerified { get; init; }

    /// <summary>The token of the picked match.</summary>
    /// <example>CfDJ8...</example>
    [PrivateData]
    public string? MatchToken { get; init; }

    /// <summary>The address as typed, saved unverified.</summary>
    public TypedAddressInput? Typed { get; init; }
}
```

##### `src/Neba.Api.Contracts/Bowlers/SaveBowlerAddress/TypedAddressInput.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

/// <summary>An address as staff typed it.</summary>
public sealed record TypedAddressInput
{
    /// <summary>Street line.</summary>
    /// <example>12 Main St</example>
    [PrivateData]
    public required string Street { get; init; }

    /// <summary>City.</summary>
    /// <example>Woburn</example>
    [PrivateData]
    public required string City { get; init; }

    /// <summary>State or province code.</summary>
    /// <example>MA</example>
    [PrivateData]
    public required string Region { get; init; }

    /// <summary>Country code, US or CA.</summary>
    /// <example>US</example>
    [PrivateData]
    public required string Country { get; init; }

    /// <summary>ZIP or postal code.</summary>
    /// <example>01801</example>
    [PrivateData]
    public required string PostalCode { get; init; }
}
```

##### `src/Neba.Api.Contracts/Bowlers/IBowlersApi.cs` (edit)

```csharp
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
// ... existing usings

public interface IBowlersApi
{
    // ... existing methods

    /// <summary>Lists living bowlers by address state. Requires Bowlers.ViewAddresses.</summary>
    [Get("/bowlers/addresses")]
    Task<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>> ListBowlerAddressesAsync(
        string? filter = null,
        string? search = null,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default);

    /// <summary>Counts living bowlers by address state. Requires Bowlers.ViewAddresses.</summary>
    [Get("/bowlers/addresses/counts")]
    Task<IApiResponse<BowlerAddressCountsResponse>> GetBowlerAddressCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets one living bowler's address. Requires Bowlers.ViewAddresses.</summary>
    [Get("/bowlers/{bowlerId}/address")]
    Task<IApiResponse<BowlerAddressResponse>> GetBowlerAddressAsync(string bowlerId, CancellationToken cancellationToken = default);

    /// <summary>Saves a bowler's address. Requires Bowlers.VerifyAddresses.</summary>
    [Put("/bowlers/{bowlerId}/address")]
    Task<IApiResponse> SaveBowlerAddressAsync(string bowlerId, SaveBowlerAddressRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sends a bowler's address to the management software again. Requires Bowlers.VerifyAddresses.</summary>
    [Post("/bowlers/{bowlerId}/address/software-sends")]
    Task<IApiResponse> ResendBowlerAddressAsync(string bowlerId, CancellationToken cancellationToken = default);
}
```

##### `src/Neba.Api.Contracts/BowlingCenters/ListBowlingCenterRecords/BowlingCenterRecordSummaryResponse.cs` (new)

```csharp
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;

/// <summary>One bowling center on the staff list.</summary>
public sealed record BowlingCenterRecordSummaryResponse
{
    /// <summary>The certification number. A value starting with x is an internal placeholder; do not show it.</summary>
    /// <example>12345</example>
    public required string CertificationNumber { get; init; }

    /// <summary>Name.</summary>
    /// <example>Example Lanes</example>
    public required string Name { get; init; }

    /// <summary>City.</summary>
    /// <example>Woburn</example>
    public required string City { get; init; }

    /// <summary>State code.</summary>
    /// <example>MA</example>
    [OpenApiSmartEnum("UsState")]
    public required string Region { get; init; }

    /// <summary>Status name.</summary>
    /// <example>Open</example>
    [OpenApiSmartEnum("BowlingCenterStatus")]
    public required string Status { get; init; }
}
```

##### `src/Neba.Api.Contracts/BowlingCenters/GetBowlingCenterRecord/BowlingCenterRecordLaneRangeResponse.cs` (new)

```csharp
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;

/// <summary>A run of lanes with one pin fall type.</summary>
public sealed record BowlingCenterRecordLaneRangeResponse
{
    /// <summary>First lane.</summary>
    /// <example>1</example>
    public required int StartLane { get; init; }

    /// <summary>Last lane.</summary>
    /// <example>24</example>
    public required int EndLane { get; init; }

    /// <summary>Pin fall type name.</summary>
    /// <example>Free Fall</example>
    [OpenApiSmartEnum("PinFallType")]
    public required string PinFallType { get; init; }
}
```

##### `src/Neba.Api.Contracts/BowlingCenters/GetBowlingCenterRecord/BowlingCenterRecordResponse.cs` (new)

```csharp
using Neba.Api.Contracts.Contact;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;

/// <summary>One bowling center, open or not, for staff.</summary>
public sealed record BowlingCenterRecordResponse
{
    /// <summary>The certification number. A value starting with x is an internal placeholder; do not show it.</summary>
    /// <example>12345</example>
    public required string CertificationNumber { get; init; }

    /// <summary>Name.</summary>
    /// <example>Example Lanes</example>
    public required string Name { get; init; }

    /// <summary>Status name.</summary>
    /// <example>Open</example>
    [OpenApiSmartEnum("BowlingCenterStatus")]
    public required string Status { get; init; }

    /// <summary>Street line.</summary>
    /// <example>12 Main St</example>
    public required string Street { get; init; }

    /// <summary>Unit.</summary>
    /// <example>2B</example>
    public string? Unit { get; init; }

    /// <summary>City.</summary>
    /// <example>Woburn</example>
    public required string City { get; init; }

    /// <summary>State code.</summary>
    /// <example>MA</example>
    [OpenApiSmartEnum("UsState")]
    public required string Region { get; init; }

    /// <summary>Country code.</summary>
    /// <example>US</example>
    [OpenApiSmartEnum("Country")]
    public required string Country { get; init; }

    /// <summary>ZIP code.</summary>
    /// <example>01801</example>
    public required string PostalCode { get; init; }

    /// <summary>Latitude.</summary>
    /// <example>42.4793</example>
    public required double Latitude { get; init; }

    /// <summary>Longitude.</summary>
    /// <example>-71.1523</example>
    public required double Longitude { get; init; }

    /// <summary>Phone numbers.</summary>
    public required IReadOnlyCollection<PhoneNumberResponse> PhoneNumbers { get; init; }

    /// <summary>Email address.</summary>
    /// <example>info@example.com</example>
    public string? EmailAddress { get; init; }

    /// <summary>Website.</summary>
    /// <example>https://example.com</example>
    public string? Website { get; init; }

    /// <summary>Lane ranges.</summary>
    public required IReadOnlyCollection<BowlingCenterRecordLaneRangeResponse> LaneRanges { get; init; }

    /// <summary>Send this back when saving.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }
}
```

##### `src/Neba.Api.Contracts/BowlingCenters/SaveBowlingCenterAddress/SaveBowlingCenterAddressRequest.cs` (new)

```csharp
namespace Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

/// <summary>Saves a picked match as a bowling center's address.</summary>
public sealed record SaveBowlingCenterAddressRequest
{
    /// <summary>The center's certification number.</summary>
    /// <example>12345</example>
    public required string CertificationNumber { get; init; }

    /// <summary>The address to save.</summary>
    public required SaveBowlingCenterAddressInput Address { get; init; }
}
```

##### `src/Neba.Api.Contracts/BowlingCenters/SaveBowlingCenterAddress/SaveBowlingCenterAddressInput.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

/// <summary>The picked match and unit.</summary>
public sealed record SaveBowlingCenterAddressInput
{
    /// <summary>The version read with the center.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }

    /// <summary>The token of the picked match.</summary>
    /// <example>CfDJ8...</example>
    [PrivateData]
    public required string MatchToken { get; init; }

    /// <summary>Unit.</summary>
    /// <example>2B</example>
    [PrivateData]
    public string? Unit { get; init; }
}
```

##### `src/Neba.Api.Contracts/BowlingCenters/IBowlingCentersApi.cs` (edit)

```csharp
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;
// ... existing usings

public interface IBowlingCentersApi
{
    // ... existing method

    /// <summary>Lists every bowling center for staff. Requires BowlingCenters.ViewCenters.</summary>
    [Get("/bowling-centers/records")]
    Task<IApiResponse<PaginationResponse<BowlingCenterRecordSummaryResponse>>> ListBowlingCenterRecordsAsync(
        string? search = null,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default);

    /// <summary>Gets one bowling center for staff. Requires BowlingCenters.ViewCenters.</summary>
    [Get("/bowling-centers/records/{certificationNumber}")]
    Task<IApiResponse<BowlingCenterRecordResponse>> GetBowlingCenterRecordAsync(
        string certificationNumber, CancellationToken cancellationToken = default);

    /// <summary>Saves a bowling center's address. Requires BowlingCenters.VerifyAddress.</summary>
    [Put("/bowling-centers/{certificationNumber}/address")]
    Task<IApiResponse> SaveBowlingCenterAddressAsync(
        string certificationNumber, SaveBowlingCenterAddressRequest request, CancellationToken cancellationToken = default);
}
```

##### `src/Neba.Api.Contracts/AddressLookups/IAddressLookupsApi.cs` (new)

```csharp
using Neba.Api.Contracts.AddressLookups.LookUpAddress;

using Refit;

namespace Neba.Api.Contracts.AddressLookups;

/// <summary>Defines the address lookup API contract.</summary>
public interface IAddressLookupsApi
{
    /// <summary>Looks an address up on the map service. Requires either address verify permission.</summary>
    [Post("/address-lookups")]
    Task<IApiResponse<LookUpAddressResponse>> LookUpAddressAsync(
        LookUpAddressRequest request, CancellationToken cancellationToken = default);
}
```

##### `src/Neba.Api.Contracts/AddressLookups/LookUpAddress/LookUpAddressRequest.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.AddressLookups.LookUpAddress;

/// <summary>The address to look up.</summary>
public sealed record LookUpAddressRequest
{
    /// <summary>Street line, without the unit.</summary>
    /// <example>12 Main St</example>
    [PrivateData]
    public required string Street { get; init; }

    /// <summary>Unit. Returned as sent; never sent to the map service.</summary>
    /// <example>2B</example>
    [PrivateData]
    public string? Unit { get; init; }

    /// <summary>City. Required when there is no postal code.</summary>
    /// <example>Woburn</example>
    [PrivateData]
    public string? City { get; init; }

    /// <summary>State or province code.</summary>
    /// <example>MA</example>
    [PrivateData]
    public required string Region { get; init; }

    /// <summary>ZIP or postal code. Required when there is no city.</summary>
    /// <example>01801</example>
    [PrivateData]
    public string? PostalCode { get; init; }

    /// <summary>Country code, US or CA.</summary>
    /// <example>US</example>
    [PrivateData]
    public required string Country { get; init; }
}
```

##### `src/Neba.Api.Contracts/AddressLookups/LookUpAddress/LookUpAddressResponse.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.AddressLookups.LookUpAddress;

/// <summary>The result of an address lookup.</summary>
public sealed record LookUpAddressResponse
{
    /// <summary>False when the map service could not answer.</summary>
    /// <example>true</example>
    public required bool IsAvailable { get; init; }

    /// <summary>The unit as sent.</summary>
    /// <example>2B</example>
    [PrivateData]
    public string? Unit { get; init; }

    /// <summary>Possible matches; empty when none or unavailable.</summary>
    public required IReadOnlyCollection<AddressMatchResponse> Matches { get; init; }
}
```

##### `src/Neba.Api.Contracts/AddressLookups/LookUpAddress/AddressMatchResponse.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.AddressLookups.LookUpAddress;

/// <summary>One possible match.</summary>
public sealed record AddressMatchResponse
{
    /// <summary>The match on one line.</summary>
    /// <example>12 Main St, Woburn, MA 01801</example>
    [PrivateData]
    public required string FormattedAddress { get; init; }

    /// <summary>Street line.</summary>
    /// <example>12 Main St</example>
    [PrivateData]
    public required string Street { get; init; }

    /// <summary>City.</summary>
    /// <example>Woburn</example>
    [PrivateData]
    public required string City { get; init; }

    /// <summary>State or province code.</summary>
    /// <example>MA</example>
    [PrivateData]
    public required string Region { get; init; }

    /// <summary>ZIP or postal code.</summary>
    /// <example>01801</example>
    [PrivateData]
    public required string PostalCode { get; init; }

    /// <summary>Country code.</summary>
    /// <example>US</example>
    [PrivateData]
    public required string Country { get; init; }

    /// <summary>Latitude.</summary>
    /// <example>42.4793</example>
    [PrivateData]
    public required double Latitude { get; init; }

    /// <summary>Longitude.</summary>
    /// <example>-71.1523</example>
    [PrivateData]
    public required double Longitude { get; init; }

    /// <summary>The map service's confidence.</summary>
    /// <example>High</example>
    public required string Confidence { get; init; }

    /// <summary>Whether only part of the address was found.</summary>
    /// <example>false</example>
    public required bool IsPartial { get; init; }

    /// <summary>Whether this match may be saved.</summary>
    /// <example>true</example>
    public required bool CanBeSelected { get; init; }

    /// <summary>Send this back to save the match. Null when it cannot be selected. Good for one hour.</summary>
    /// <example>CfDJ8...</example>
    [PrivateData]
    public string? MatchToken { get; init; }
}
```

##### `src/Neba.Website.Server/Services/ApiServicesConfiguration.cs` (edit)

```csharp
using Neba.Api.Contracts.AddressLookups;
// ... existing usings

            // replaces: services.RegisterApiEndpoint<IBowlingCentersApi>();
            services.RegisterApiEndpoint<IBowlingCentersApi>(resilience: DisableUnsafeRetries);

            // replaces: services.RegisterApiEndpoint<IBowlersApi>();
            services.RegisterApiEndpoint<IBowlersApi>(resilience: DisableUnsafeRetries);

            services.RegisterApiEndpoint<IAddressLookupsApi>(resilience: options =>
            {
                // The API gives the map service about 10 seconds, so wait longer than that.
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(15);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(20);
                // Circuit breaker sampling duration must be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(40);
                DisableUnsafeRetries(options);
            });

// ...

        private void RegisterApiEndpoint<TApi>(Action<HttpStandardResilienceOptions>? resilience = null)
            where TApi : class
        {
            var builder = services
                // ... existing chain unchanged
                .AddHttpMessageHandler<BearerTokenHandler>();

            if (resilience is not null)
            {
                // AddServiceDefaults already gave this client the standard handler. A second one stacks on it and the
                // outer one keeps its own timeouts and retries, so replace it. The API is marked experimental.
#pragma warning disable EXTEXP0001
                builder.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
                builder.AddStandardResilienceHandler(resilience);
            }
        }
    }

    // A save or a send that timed out may have succeeded, so only safe methods retry.
    private static void DisableUnsafeRetries(HttpStandardResilienceOptions options)
        => options.Retry.DisableForUnsafeHttpMethods();
}
```

##### `src/Neba.Api/NoStorePreProcessor.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api;

/// <summary>Tells every cache not to keep the response.</summary>
internal sealed class NoStorePreProcessor<TRequest>
    : IPreProcessor<TRequest>
    where TRequest : notnull
{
    public Task PreProcessAsync(IPreProcessorContext<TRequest> context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.HttpContext.Response.Headers.CacheControl = "no-store";

        return Task.CompletedTask;
    }
}
```

##### `src/Neba.Api/Contacts/AddressRegions.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;

namespace Neba.Api.Contacts;

// Structural checks shared by the request validators that take a country and region.
internal static class AddressRegions
{
    public static bool IsCountry(string? country)
        => country is not null && Country.TryFromValue(country, out _);

    public static bool IsRegionOf(string? country, string? region)
    {
        if (country is null || region is null || !Country.TryFromValue(country, out var known))
        {
            return false;
        }

        return known == Country.UnitedStates
            ? UsState.TryFromValue(region, out _)
            : CanadianProvince.TryFromValue(region, out _);
    }
}
```

##### `src/Neba.Api/Features/Bowlers/Domain/Name.cs` (edit)

```csharp
    // ... existing members

    /// <summary>Returns the name for staff lists: LastName, FirstName[, Suffix].</summary>
    public string ToListName()
        => Suffix is null
            ? $"{LastName}, {FirstName}"
            : $"{LastName}, {FirstName}, {Suffix.Value}";
```

##### `src/Neba.Api/Features/BowlingCenters/Domain/BowlingCenter.cs` (edit)

```csharp
    // replaces VerifyAddress from part A
    /// <summary>Replaces the address with a US map match. A center must always have coordinates.</summary>
    internal ErrorOr<Success> VerifyAddress(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.Country != Country.UnitedStates)
        {
            return BowlingCenterErrors.AddressMustBeInUnitedStates;
        }

        if (address.Coordinates is null)
        {
            return BowlingCenterErrors.AddressCoordinatesRequired;
        }

        Address = address;

        return Result.Success;
    }
```

##### `src/Neba.Api/Features/BowlingCenters/Domain/BowlingCenterErrors.cs` (edit)

```csharp
    // ... existing errors from part A

    public static readonly Error AddressMustBeInUnitedStates =
        Error.Validation(
            code: "BowlingCenter.Address.MustBeInUnitedStates",
            description: "A bowling center address must be in the United States.");
```

##### `src/Neba.Api/Features/Bowlers/BowlerAddressResultSender.cs` (new)

```csharp
using ErrorOr;

namespace Neba.Api.Features.Bowlers;

// Maps a failed address command onto 404, 409 or 422. Takes the endpoint's own senders, which are only reachable
// from inside it.
internal static class BowlerAddressResultSender
{
    public static async Task SendAsync(
        IReadOnlyCollection<Error> errors,
        Action<string> addError,
        Func<int, CancellationToken, Task> sendErrorsAsync,
        Func<CancellationToken, Task> sendNotFoundAsync,
        CancellationToken ct)
    {
        var first = errors.First();

        if (first.Type == ErrorType.NotFound)
        {
            await sendNotFoundAsync(ct);
            return;
        }

        foreach (var error in errors)
        {
            addError(error.Description);
        }

        await sendErrorsAsync(
            first.Type == ErrorType.Conflict
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status422UnprocessableEntity,
            ct);
    }
}
```

##### `src/Neba.Api/Features/Bowlers/BowlerAddressSaving.cs` (new)

```csharp
using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers;

internal static class BowlerAddressSaving
{
    /// <summary>Saves, turning a lost race on the row version into a 409.</summary>
    public static async Task<ErrorOr<Success>> SaveOrConflictAsync(
        AppDbContext appDbContext, BowlerId bowlerId, ILogger logger, CancellationToken cancellationToken)
    {
        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
            return Result.Success;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogBowlerAddressSaveConflict(exception, bowlerId);
            return BowlerErrors.AddressConcurrentChange;
        }
    }
}

internal static partial class BowlerAddressSavingLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Bowler {BowlerId} changed while its address was being saved.")]
    public static partial void LogBowlerAddressSaveConflict(this ILogger logger, Exception exception, BowlerId bowlerId);
}
```

##### `src/Neba.Api/Features/Bowlers/ListBowlerAddresses/ListBowlerAddressesRequest.cs` (new)

```csharp
using FastEndpoints;

using Neba.Api.Contracts.Bowlers;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesRequest
{
    [BindFrom("filter")]
    public string Filter { get; set; } = BowlerAddressFilterValues.Unverified;

    [BindFrom("search")]
    public string? Search { get; set; }

    [BindFrom("page")]
    public int Page { get; set; } = 1;

    [BindFrom("pageSize")]
    public int PageSize { get; set; } = 25;
}
```

##### `src/Neba.Api/Features/Bowlers/ListBowlerAddresses/ListBowlerAddressesRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesRequestValidator
    : Validator<ListBowlerAddressesRequest>
{
    public ListBowlerAddressesRequestValidator()
    {
        RuleFor(r => r.Filter)
            .Must(filter => filter is not null && BowlerAddressFilter.TryFromName(filter, out _))
            .WithErrorCode("ListBowlerAddressesRequest.FilterInvalid")
            .WithMessage("Filter is not known.");

        RuleFor(r => r.Search)
            .MaximumLength(100)
            .WithErrorCode("ListBowlerAddressesRequest.SearchTooLong")
            .WithMessage("Search must be 100 characters or fewer.");

        RuleFor(r => r.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("ListBowlerAddressesRequest.PageInvalid")
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(r => r.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("ListBowlerAddressesRequest.PageSizeInvalid")
            .WithMessage("Page size must be between 1 and 100.");
    }
}
```

##### `src/Neba.Api/Features/Bowlers/ListBowlerAddresses/ListBowlerAddressesEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesEndpoint(
    IQueryHandler<ListBowlerAddressesQuery, PagedResult<BowlerAddressListItemDto>> queryHandler)
    : Endpoint<ListBowlerAddressesRequest, PaginationResponse<BowlerAddressListItemResponse>>
{
    public override void Configure()
    {
        Get("addresses");
        Group<BowlersEndpointGroup>();

        Options(options => options
            .WithVersionSet("Bowlers")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewBowlerAddresses.PolicyName);
        PreProcessor<NoStorePreProcessor<ListBowlerAddressesRequest>>();

        Description(description => description
            .WithName("ListBowlerAddresses")
            .WithTags("Admin")
            .Produces<PaginationResponse<BowlerAddressListItemResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(ListBowlerAddressesRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListBowlerAddressesQuery
            {
                Filter = BowlerAddressFilter.FromName(req.Filter),
                Search = req.Search,
                Page = req.Page,
                PageSize = req.PageSize
            }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new PaginationResponse<BowlerAddressListItemResponse>
        {
            Items = [.. result.Items.Select(item => new BowlerAddressListItemResponse
            {
                BowlerId = item.Id.Value.ToString(),
                BowlerName = item.Name.ToListName(),
                UsbcId = item.UsbcId,
                City = item.City,
                Region = item.Region,
                SoftwareSendStatus = item.SoftwareSendStatus,
                SoftwareSendStatusAt = item.SoftwareSendStatusAt,
                IsNotSent = item.IsNotSent
            })],
            TotalItems = result.TotalItems,
            PageNumber = req.Page,
            PageSize = req.PageSize
        }, ct);
    }
}
```

##### `src/Neba.Api/Features/Bowlers/ListBowlerAddresses/ListBowlerAddressesSummary.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesSummary
    : Summary<ListBowlerAddressesEndpoint>
{
    public ListBowlerAddressesSummary()
    {
        Summary = "Lists bowlers by address state.";
        Description = "Returns one page of living bowlers, filtered by address state and searched by name. Requires the Bowlers.ViewAddresses permission.";

        Response(200, "The page of bowlers.");
        Response(400, "The filter, search, page or page size is invalid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.ViewAddresses permission.");
    }
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddressCounts/GetBowlerAddressCountsEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

internal sealed class GetBowlerAddressCountsEndpoint(
    IQueryHandler<GetBowlerAddressCountsQuery, BowlerAddressCountsDto> queryHandler)
    : EndpointWithoutRequest<BowlerAddressCountsResponse>
{
    public override void Configure()
    {
        Get("addresses/counts");
        Group<BowlersEndpointGroup>();

        Options(options => options
            .WithVersionSet("Bowlers")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewBowlerAddresses.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("GetBowlerAddressCounts")
            .WithTags("Admin")
            .Produces<BowlerAddressCountsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var counts = await queryHandler.HandleAsync(new GetBowlerAddressCountsQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new BowlerAddressCountsResponse
        {
            Unverified = counts.Unverified,
            NoAddress = counts.NoAddress,
            CannotBeVerified = counts.CannotBeVerified,
            NotSent = counts.NotSent,
            Verified = counts.Verified,
            All = counts.All
        }, ct);
    }
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddressCounts/GetBowlerAddressCountsSummary.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

internal sealed class GetBowlerAddressCountsSummary
    : Summary<GetBowlerAddressCountsEndpoint>
{
    public GetBowlerAddressCountsSummary()
    {
        Summary = "Counts bowlers by address state.";
        Description = "Returns how many living bowlers each address filter holds. Requires the Bowlers.ViewAddresses permission.";

        Response(200, "The counts, zero where a filter holds nobody.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.ViewAddresses permission.");
    }
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddress/GetBowlerAddressRequest.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressRequest
{
    [BindFrom("bowlerId")]
    public string BowlerId { get; set; } = string.Empty;
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddress/GetBowlerAddressRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressRequestValidator
    : Validator<GetBowlerAddressRequest>
{
    public GetBowlerAddressRequestValidator()
    {
        RuleFor(r => r.BowlerId)
            .Must(id => id is { Length: 26 } && Ulid.TryParse(id, out _))
            .WithErrorCode("GetBowlerAddressRequest.BowlerIdInvalid")
            .WithMessage("Bowler ID must be a 26-character ULID.");
    }
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddress/GetBowlerAddressEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressEndpoint(
    IQueryHandler<GetBowlerAddressQuery, ErrorOr<BowlerAddressDto>> queryHandler)
    : Endpoint<GetBowlerAddressRequest, BowlerAddressResponse>
{
    public override void Configure()
    {
        Get("{bowlerId}/address");
        Group<BowlersEndpointGroup>();

        Options(options => options
            .WithVersionSet("Bowlers")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewBowlerAddresses.PolicyName);
        PreProcessor<NoStorePreProcessor<GetBowlerAddressRequest>>();

        Description(description => description
            .WithName("GetBowlerAddress")
            .WithTags("Admin")
            .Produces<BowlerAddressResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetBowlerAddressRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetBowlerAddressQuery { BowlerId = new BowlerId(req.BowlerId) }, ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new BowlerAddressResponse
        {
            BowlerId = dto.Id.Value.ToString(),
            BowlerName = dto.Name.ToListName(),
            UsbcId = dto.UsbcId,
            Street = dto.Address?.Street,
            Unit = dto.Address?.Unit,
            City = dto.Address?.City,
            Region = dto.Address?.Region,
            Country = dto.Address?.Country,
            PostalCode = dto.Address?.PostalCode,
            Latitude = dto.Address?.Latitude,
            Longitude = dto.Address?.Longitude,
            CannotBeVerified = dto.CannotBeVerified,
            SoftwareSendStatus = dto.SoftwareSendStatus,
            SoftwareSendStatusAt = dto.SoftwareSendStatusAt,
            IsNotSent = dto.IsNotSent,
            CanRetrySend = dto.CanRetrySend,
            IsInSoftware = dto.IsInSoftware,
            Version = dto.Version
        }, ct);
    }
}
```

##### `src/Neba.Api/Features/Bowlers/GetBowlerAddress/GetBowlerAddressSummary.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressSummary
    : Summary<GetBowlerAddressEndpoint>
{
    public GetBowlerAddressSummary()
    {
        Summary = "Gets a bowler's address.";
        Description = "Returns one living bowler's address and send state. Requires the Bowlers.ViewAddresses permission.";

        Response(200, "The address.");
        Response(400, "The bowler ID is not a ULID.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.ViewAddresses permission.");
        Response(404, "No such bowler.");
    }
}
```

##### `src/Neba.Api/Features/Bowlers/SaveBowlerAddress/TypedBowlerAddress.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

internal sealed record TypedBowlerAddress
{
    public required string Street { get; init; }

    public required string City { get; init; }

    public required string Region { get; init; }

    public required Country Country { get; init; }

    public required string PostalCode { get; init; }
}
```

##### `src/Neba.Api/Features/Bowlers/SaveBowlerAddress/SaveBowlerAddressCommand.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

/// <summary>Saves a picked match or, when <see cref="Typed"/> is set, an address as typed.</summary>
internal sealed record SaveBowlerAddressCommand
    : ICommand<Updated>
{
    public required BowlerId BowlerId { get; init; }

    public required uint Version { get; init; }

    public string? Unit { get; init; }

    public bool CannotBeVerified { get; init; }

    public string? MatchToken { get; init; }

    public TypedBowlerAddress? Typed { get; init; }
}
```

##### `src/Neba.Api/Features/Bowlers/SaveBowlerAddress/SaveBowlerAddressCommandHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Geography;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

internal sealed class SaveBowlerAddressCommandHandler(
    AppDbContext appDbContext,
    IAddressMatchProtector matchProtector,
    ISoftwareAddressWriteBack writeBack,
    TimeProvider timeProvider,
    ILogger<SaveBowlerAddressCommandHandler> logger)
    : ICommandHandler<SaveBowlerAddressCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(SaveBowlerAddressCommand command, CancellationToken cancellationToken)
    {
        var bowler = await appDbContext.Bowlers
            .SingleOrDefaultAsync(candidate => candidate.Id == command.BowlerId, cancellationToken);

        if (bowler is null || bowler.IsDeceased)
        {
            return BowlerErrors.NotFound(command.BowlerId);
        }

        if (bowler.Version != command.Version)
        {
            return BowlerErrors.AddressConcurrentChange;
        }

        var applied = command.Typed is { } typed
            ? KeepTyped(bowler, typed, command)
            : SaveMatch(bowler, command);

        if (applied.IsError)
        {
            return applied.Errors;
        }

        var saved = await BowlerAddressSaving.SaveOrConflictAsync(appDbContext, bowler.Id, logger, cancellationToken);

        return saved.IsError ? saved.Errors : Result.Updated;
    }

    private ErrorOr<Success> SaveMatch(Bowler bowler, SaveBowlerAddressCommand command)
    {
        var match = matchProtector.Unprotect(command.MatchToken ?? string.Empty);

        if (match.IsError)
        {
            return match.Errors;
        }

        var unit = string.IsNullOrWhiteSpace(command.Unit) ? null : command.Unit.Trim();

        return bowler.VerifyAddress(match.Value with { Unit = unit }, writeBack.IsEnabled, timeProvider.GetUtcNow());
    }

    private static ErrorOr<Success> KeepTyped(Bowler bowler, TypedBowlerAddress typed, SaveBowlerAddressCommand command)
    {
        var address = Address.CreateInRegion(
            typed.Street, command.Unit, typed.City, typed.Country, typed.Region, typed.PostalCode);

        return address.IsError
            ? address.Errors
            : bowler.KeepTypedAddress(address.Value, command.CannotBeVerified);
    }
}
```

##### `src/Neba.Api/Features/Bowlers/SaveBowlerAddress/SaveBowlerAddressRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using FluentValidation;

using Neba.Api.Contacts;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

// No message may repeat a submitted value.
internal sealed class SaveBowlerAddressRequestValidator
    : Validator<SaveBowlerAddressRequest>
{
    public SaveBowlerAddressRequestValidator()
    {
        RuleFor(r => r.BowlerId)
            .Must(id => id is { Length: 26 } && Ulid.TryParse(id, out _))
            .WithErrorCode("SaveBowlerAddressRequest.BowlerIdInvalid")
            .WithMessage("Bowler ID must be a 26-character ULID.");

        RuleFor(r => r.Address)
            .NotNull()
            .WithErrorCode("SaveBowlerAddressRequest.AddressRequired")
            .WithMessage("Address is required.");

        When(r => r.Address is not null, () =>
        {
            RuleFor(r => r.Address)
                .Must(input => string.IsNullOrWhiteSpace(input.MatchToken) != (input.Typed is null))
                .WithErrorCode("SaveBowlerAddressRequest.ExactlyOneAddress")
                .WithMessage("Send either a picked match or a typed address.");

            RuleFor(r => r.Address.CannotBeVerified)
                .Must((request, marked) => !marked || request.Address.Typed is not null)
                .WithErrorCode("SaveBowlerAddressRequest.CannotBeVerifiedNeedsTyped")
                .WithMessage("Only a typed address can be marked as one that cannot be verified.");

            RuleFor(r => r.Address.Unit)
                .MaximumLength(50)
                .WithErrorCode("SaveBowlerAddressRequest.UnitTooLong")
                .WithMessage("Unit must be 50 characters or fewer.");

            RuleFor(r => r.Address.MatchToken)
                .MaximumLength(4096)
                .WithErrorCode("SaveBowlerAddressRequest.MatchTokenTooLong")
                .WithMessage("The match token is too long.");
        });

        When(r => r.Address?.Typed is not null, () =>
        {
            RuleFor(r => r.Address.Typed!.Street)
                .NotEmpty()
                .WithErrorCode("SaveBowlerAddressRequest.StreetRequired")
                .WithMessage("Street is required.")
                .MaximumLength(100)
                .WithErrorCode("SaveBowlerAddressRequest.StreetTooLong")
                .WithMessage("Street must be 100 characters or fewer.");

            RuleFor(r => r.Address.Typed!.City)
                .NotEmpty()
                .WithErrorCode("SaveBowlerAddressRequest.CityRequired")
                .WithMessage("City is required.")
                .MaximumLength(50)
                .WithErrorCode("SaveBowlerAddressRequest.CityTooLong")
                .WithMessage("City must be 50 characters or fewer.");

            RuleFor(r => r.Address.Typed!.Country)
                .Must(AddressRegions.IsCountry)
                .WithErrorCode("SaveBowlerAddressRequest.CountryInvalid")
                .WithMessage("Country must be US or CA.");

            RuleFor(r => r.Address.Typed!.Region)
                .Must((request, region) => AddressRegions.IsRegionOf(request.Address.Typed!.Country, region))
                .WithErrorCode("SaveBowlerAddressRequest.RegionInvalid")
                .WithMessage("State or province is not valid for the country.");

            RuleFor(r => r.Address.Typed!.PostalCode)
                .NotEmpty()
                .WithErrorCode("SaveBowlerAddressRequest.PostalCodeRequired")
                .WithMessage("ZIP or postal code is required.")
                .MaximumLength(10)
                .WithErrorCode("SaveBowlerAddressRequest.PostalCodeTooLong")
                .WithMessage("ZIP or postal code must be 10 characters or fewer.");
        });
    }
}
```

##### `src/Neba.Api/Features/Bowlers/SaveBowlerAddress/SaveBowlerAddressEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Features.Bowlers.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

internal sealed class SaveBowlerAddressEndpoint(Messaging.ICommandHandler<SaveBowlerAddressCommand, Updated> commandHandler)
    : Endpoint<SaveBowlerAddressRequest>
{
    public override void Configure()
    {
        Put("{bowlerId}/address");
        Group<BowlersEndpointGroup>();

        Options(options => options
            .WithVersionSet("Bowlers")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.VerifyBowlerAddresses.PolicyName);
        PreProcessor<NoStorePreProcessor<SaveBowlerAddressRequest>>();

        Description(description => description
            .WithName("SaveBowlerAddress")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(SaveBowlerAddressRequest req, CancellationToken ct)
    {
        var input = req.Address;

        var result = await commandHandler.HandleAsync(
            new SaveBowlerAddressCommand
            {
                BowlerId = new BowlerId(req.BowlerId),
                Version = input.Version,
                Unit = input.Unit,
                CannotBeVerified = input.CannotBeVerified,
                MatchToken = input.Typed is null ? input.MatchToken : null,
                Typed = input.Typed is null
                    ? null
                    : new TypedBowlerAddress
                    {
                        Street = input.Typed.Street,
                        City = input.Typed.City,
                        Region = input.Typed.Region,
                        Country = Country.FromValue(input.Typed.Country),
                        PostalCode = input.Typed.PostalCode
                    }
            }, ct);

        if (result.IsError)
        {
            await BowlerAddressResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
```

##### `src/Neba.Api/Features/Bowlers/SaveBowlerAddress/SaveBowlerAddressSummary.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

internal sealed class SaveBowlerAddressSummary
    : Summary<SaveBowlerAddressEndpoint>
{
    public SaveBowlerAddressSummary()
    {
        Summary = "Saves a bowler's address.";
        Description = "Saves a picked map match (verified) or the address as typed (unverified). A verified US address is queued for the management software. Requires the Bowlers.VerifyAddresses permission.";

        Response(204, "Address saved.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.VerifyAddresses permission.");
        Response(404, "No such bowler.");
        Response(409, "The bowler changed since it was opened.");
        Response(422, "The match is no longer valid, or the address failed a domain rule.");
    }
}
```

##### `src/Neba.Api/Features/Bowlers/ResendBowlerAddress/ResendBowlerAddressRequest.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressRequest
{
    [BindFrom("bowlerId")]
    public string BowlerId { get; set; } = string.Empty;
}
```

##### `src/Neba.Api/Features/Bowlers/ResendBowlerAddress/ResendBowlerAddressRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressRequestValidator
    : Validator<ResendBowlerAddressRequest>
{
    public ResendBowlerAddressRequestValidator()
    {
        RuleFor(r => r.BowlerId)
            .Must(id => id is { Length: 26 } && Ulid.TryParse(id, out _))
            .WithErrorCode("ResendBowlerAddressRequest.BowlerIdInvalid")
            .WithMessage("Bowler ID must be a 26-character ULID.");
    }
}
```

##### `src/Neba.Api/Features/Bowlers/ResendBowlerAddress/ResendBowlerAddressCommand.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed record ResendBowlerAddressCommand
    : ICommand<Success>
{
    public required BowlerId BowlerId { get; init; }
}
```

##### `src/Neba.Api/Features/Bowlers/ResendBowlerAddress/ResendBowlerAddressCommandHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressCommandHandler(
    AppDbContext appDbContext,
    ISoftwareAddressWriteBack writeBack,
    TimeProvider timeProvider,
    ILogger<ResendBowlerAddressCommandHandler> logger)
    : ICommandHandler<ResendBowlerAddressCommand, Success>
{
    public async Task<ErrorOr<Success>> HandleAsync(ResendBowlerAddressCommand command, CancellationToken cancellationToken)
    {
        var bowler = await appDbContext.Bowlers
            .SingleOrDefaultAsync(candidate => candidate.Id == command.BowlerId, cancellationToken);

        if (bowler is null || bowler.IsDeceased)
        {
            return BowlerErrors.NotFound(command.BowlerId);
        }

        var queued = bowler.RetrySoftwareSend(writeBack.IsEnabled, timeProvider.GetUtcNow());

        return queued.IsError
            ? queued.Errors
            : await BowlerAddressSaving.SaveOrConflictAsync(appDbContext, bowler.Id, logger, cancellationToken);
    }
}
```

##### `src/Neba.Api/Features/Bowlers/ResendBowlerAddress/ResendBowlerAddressEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Bowlers.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressEndpoint(Messaging.ICommandHandler<ResendBowlerAddressCommand, Success> commandHandler)
    : Endpoint<ResendBowlerAddressRequest>
{
    public override void Configure()
    {
        Post("{bowlerId}/address/software-sends");
        Group<BowlersEndpointGroup>();

        Options(options => options
            .WithVersionSet("Bowlers")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.VerifyBowlerAddresses.PolicyName);
        PreProcessor<NoStorePreProcessor<ResendBowlerAddressRequest>>();

        Description(description =>
        {
            // The request has no body, so it must not need a content type.
            description.ClearDefaultAccepts();
            description
                .WithName("ResendBowlerAddress")
                .WithTags("Admin")
                .Produces(StatusCodes.Status202Accepted)
                .ProducesProblemDetails(StatusCodes.Status400BadRequest)
                .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
                .ProducesProblemDetails(StatusCodes.Status403Forbidden)
                .ProducesProblemDetails(StatusCodes.Status404NotFound)
                .ProducesProblemDetails(StatusCodes.Status409Conflict);
        });
    }

    public override async Task HandleAsync(ResendBowlerAddressRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new ResendBowlerAddressCommand { BowlerId = new BowlerId(req.BowlerId) }, ct);

        if (result.IsError)
        {
            await BowlerAddressResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.StatusCodeAsync(StatusCodes.Status202Accepted, ct);
    }
}
```

##### `src/Neba.Api/Features/Bowlers/ResendBowlerAddress/ResendBowlerAddressSummary.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed class ResendBowlerAddressSummary
    : Summary<ResendBowlerAddressEndpoint>
{
    public ResendBowlerAddressSummary()
    {
        Summary = "Sends a bowler's address to the management software again.";
        Description = "Queues a failed or stale send again. Requires the Bowlers.VerifyAddresses permission.";

        Response(202, "Send queued.");
        Response(400, "The bowler ID is not a ULID.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Bowlers.VerifyAddresses permission.");
        Response(404, "No such bowler.");
        Response(409, "The address cannot be sent again now, or the bowler just changed.");
    }
}
```

##### `src/Neba.Api/Features/AddressLookups/AddressLookupsEndpointGroup.cs` (new)

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.AddressLookups;

internal sealed class AddressLookupsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public AddressLookupsEndpointGroup()
    {
        VersionSets.CreateApi("AddressLookups", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("address-lookups", endpoint => endpoint
            .Description(description => description
                .WithTags("AddressLookups")
                .ProducesProblemDetails(500)));
    }
}
```

##### `src/Neba.Api/Features/AddressLookups/LookUpAddress/LookUpAddressQuery.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Contacts.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

/// <summary>Asks the map service for possible matches. Not cached.</summary>
internal sealed record LookUpAddressQuery
    : IQuery<ErrorOr<AddressLookupDto>>
{
    public required string Street { get; init; }

    public string? City { get; init; }

    public required string Region { get; init; }

    public string? PostalCode { get; init; }

    public required Country Country { get; init; }
}
```

##### `src/Neba.Api/Features/AddressLookups/LookUpAddress/AddressLookupDto.cs` (new)

```csharp
namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed record AddressLookupDto
{
    public required IReadOnlyCollection<AddressLookupMatchDto> Matches { get; init; }
}
```

##### `src/Neba.Api/Features/AddressLookups/LookUpAddress/AddressLookupMatchDto.cs` (new)

```csharp
namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed record AddressLookupMatchDto
{
    public required string FormattedAddress { get; init; }

    public required string Street { get; init; }

    public required string City { get; init; }

    public required string Region { get; init; }

    public required string PostalCode { get; init; }

    public required string Country { get; init; }

    public required double Latitude { get; init; }

    public required double Longitude { get; init; }

    public required string Confidence { get; init; }

    public required bool IsPartial { get; init; }

    public required bool CanBeSelected { get; init; }

    public string? MatchToken { get; init; }
}
```

##### `src/Neba.Api/Features/AddressLookups/LookUpAddress/LookUpAddressQueryHandler.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Geography;
using Neba.Api.Messaging;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed class LookUpAddressQueryHandler(IAddressGeocoder geocoder, IAddressMatchProtector matchProtector)
    : IQueryHandler<LookUpAddressQuery, ErrorOr<AddressLookupDto>>
{
    public async Task<ErrorOr<AddressLookupDto>> HandleAsync(LookUpAddressQuery query, CancellationToken cancellationToken)
    {
        var matches = await geocoder.SearchAsync(
            new AddressSearch
            {
                Street = query.Street,
                City = query.City,
                Region = query.Region,
                PostalCode = query.PostalCode,
                Country = query.Country
            }, cancellationToken);

        if (matches.IsError)
        {
            return matches.Errors;
        }

        return new AddressLookupDto { Matches = [.. matches.Value.Select(ToDto)] };
    }

    private AddressLookupMatchDto ToDto(AddressMatch match)
    {
        var canBeSelected = match.CanBeSelected;

        return new AddressLookupMatchDto
        {
            FormattedAddress = match.FormattedAddress,
            Street = match.Street,
            City = match.City,
            Region = match.Region,
            PostalCode = match.PostalCode,
            Country = match.CountryCode,
            Latitude = match.Coordinates.Latitude,
            Longitude = match.Coordinates.Longitude,
            Confidence = match.Confidence,
            IsPartial = match.IsPartial,
            CanBeSelected = canBeSelected,
            // Only a pickable match gets a token, so save refuses the rest by itself.
            MatchToken = canBeSelected ? matchProtector.Protect(match.ToAddress().Value) : null
        };
    }
}
```

##### `src/Neba.Api/Features/AddressLookups/LookUpAddress/LookUpAddressRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using FluentValidation;

using Neba.Api.Contacts;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

// No message may repeat a submitted value.
internal sealed class LookUpAddressRequestValidator
    : Validator<LookUpAddressRequest>
{
    public LookUpAddressRequestValidator()
    {
        RuleFor(r => r.Street)
            .NotEmpty()
            .WithErrorCode("LookUpAddressRequest.StreetRequired")
            .WithMessage("Street is required.")
            .MaximumLength(100)
            .WithErrorCode("LookUpAddressRequest.StreetTooLong")
            .WithMessage("Street must be 100 characters or fewer.");

        RuleFor(r => r.Unit)
            .MaximumLength(50)
            .WithErrorCode("LookUpAddressRequest.UnitTooLong")
            .WithMessage("Unit must be 50 characters or fewer.");

        RuleFor(r => r.City)
            .MaximumLength(50)
            .WithErrorCode("LookUpAddressRequest.CityTooLong")
            .WithMessage("City must be 50 characters or fewer.");

        RuleFor(r => r.City)
            .NotEmpty()
            .When(r => string.IsNullOrWhiteSpace(r.PostalCode))
            .WithErrorCode("LookUpAddressRequest.CityOrPostalCodeRequired")
            .WithMessage("Enter a city or a ZIP or postal code.");

        RuleFor(r => r.PostalCode)
            .MaximumLength(10)
            .WithErrorCode("LookUpAddressRequest.PostalCodeTooLong")
            .WithMessage("ZIP or postal code must be 10 characters or fewer.");

        RuleFor(r => r.Country)
            .Must(AddressRegions.IsCountry)
            .WithErrorCode("LookUpAddressRequest.CountryInvalid")
            .WithMessage("Country must be US or CA.");

        RuleFor(r => r.Region)
            .Must((request, region) => AddressRegions.IsRegionOf(request.Country, region))
            .WithErrorCode("LookUpAddressRequest.RegionInvalid")
            .WithMessage("State or province is not valid for the country.");
    }
}
```

##### `src/Neba.Api/Features/AddressLookups/LookUpAddress/LookUpAddressEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed class LookUpAddressEndpoint(
    IQueryHandler<LookUpAddressQuery, ErrorOr<AddressLookupDto>> queryHandler)
    : Endpoint<LookUpAddressRequest, LookUpAddressResponse>
{
    public override void Configure()
    {
        // POST so the address stays out of the URL.
        Post(string.Empty);
        Group<AddressLookupsEndpointGroup>();

        Options(options => options
            .WithVersionSet("AddressLookups")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.CanLookUpAddressesPolicyName);
        PreProcessor<NoStorePreProcessor<LookUpAddressRequest>>();

        Description(description => description
            .WithName("LookUpAddress")
            .WithTags("Admin")
            .Produces<LookUpAddressResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(LookUpAddressRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new LookUpAddressQuery
            {
                Street = req.Street,
                City = req.City,
                Region = req.Region,
                PostalCode = req.PostalCode,
                Country = Country.FromValue(req.Country)
            }, ct);

        // The only failure is an unavailable service. A 200 keeps clients from retrying it.
        var response = result.IsError
            ? new LookUpAddressResponse { IsAvailable = false, Unit = req.Unit, Matches = [] }
            : new LookUpAddressResponse
            {
                IsAvailable = true,
                Unit = req.Unit,
                Matches = [.. result.Value.Matches.Select(match => new AddressMatchResponse
                {
                    FormattedAddress = match.FormattedAddress,
                    Street = match.Street,
                    City = match.City,
                    Region = match.Region,
                    PostalCode = match.PostalCode,
                    Country = match.Country,
                    Latitude = match.Latitude,
                    Longitude = match.Longitude,
                    Confidence = match.Confidence,
                    IsPartial = match.IsPartial,
                    CanBeSelected = match.CanBeSelected,
                    MatchToken = match.MatchToken
                })]
            };

        // Stryker disable once Statement
        await Send.OkAsync(response, ct);
    }
}
```

##### `src/Neba.Api/Features/AddressLookups/LookUpAddress/LookUpAddressSummary.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed class LookUpAddressSummary
    : Summary<LookUpAddressEndpoint>
{
    public LookUpAddressSummary()
    {
        Summary = "Looks an address up.";
        Description = "Returns possible map matches. Requires Bowlers.VerifyAddresses or BowlingCenters.VerifyAddress.";

        Response(200, "The matches, or isAvailable false when the map service cannot answer.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user holds neither address verify permission.");
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/ListBowlingCenterRecords/ListBowlingCenterRecordsRequest.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsRequest
{
    [BindFrom("search")]
    public string? Search { get; set; }

    [BindFrom("page")]
    public int Page { get; set; } = 1;

    [BindFrom("pageSize")]
    public int PageSize { get; set; } = 25;
}
```

##### `src/Neba.Api/Features/BowlingCenters/ListBowlingCenterRecords/ListBowlingCenterRecordsRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsRequestValidator
    : Validator<ListBowlingCenterRecordsRequest>
{
    public ListBowlingCenterRecordsRequestValidator()
    {
        RuleFor(r => r.Search)
            .MaximumLength(100)
            .WithErrorCode("ListBowlingCenterRecordsRequest.SearchTooLong")
            .WithMessage("Search must be 100 characters or fewer.");

        RuleFor(r => r.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("ListBowlingCenterRecordsRequest.PageInvalid")
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(r => r.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("ListBowlingCenterRecordsRequest.PageSizeInvalid")
            .WithMessage("Page size must be between 1 and 100.");
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/ListBowlingCenterRecords/ListBowlingCenterRecordsEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsEndpoint(
    IQueryHandler<ListBowlingCenterRecordsQuery, PagedResult<BowlingCenterRecordSummaryDto>> queryHandler)
    : Endpoint<ListBowlingCenterRecordsRequest, PaginationResponse<BowlingCenterRecordSummaryResponse>>
{
    public override void Configure()
    {
        Get("records");
        Group<BowlingCentersEndpointGroup>();

        Options(options => options
            .WithVersionSet("BowlingCenters")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewBowlingCenters.PolicyName);
        PreProcessor<NoStorePreProcessor<ListBowlingCenterRecordsRequest>>();

        Description(description => description
            .WithName("ListBowlingCenterRecords")
            .WithTags("Admin")
            .Produces<PaginationResponse<BowlingCenterRecordSummaryResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(ListBowlingCenterRecordsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListBowlingCenterRecordsQuery { Search = req.Search, Page = req.Page, PageSize = req.PageSize }, ct);

        // Stryker disable once Statement
        await Send.OkAsync(new PaginationResponse<BowlingCenterRecordSummaryResponse>
        {
            Items = [.. result.Items.Select(item => new BowlingCenterRecordSummaryResponse
            {
                CertificationNumber = item.CertificationNumber,
                Name = item.Name,
                City = item.City,
                Region = item.Region,
                Status = item.Status
            })],
            TotalItems = result.TotalItems,
            PageNumber = req.Page,
            PageSize = req.PageSize
        }, ct);
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/ListBowlingCenterRecords/ListBowlingCenterRecordsSummary.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsSummary
    : Summary<ListBowlingCenterRecordsEndpoint>
{
    public ListBowlingCenterRecordsSummary()
    {
        Summary = "Lists every bowling center for staff.";
        Description = "Returns one page of bowling centers, closed ones included, searched by name. Requires the BowlingCenters.ViewCenters permission.";

        Response(200, "The page of centers.");
        Response(400, "The search, page or page size is invalid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the BowlingCenters.ViewCenters permission.");
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/GetBowlingCenterRecord/GetBowlingCenterRecordRequest.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordRequest
{
    [BindFrom("certificationNumber")]
    public string CertificationNumber { get; set; } = string.Empty;
}
```

##### `src/Neba.Api/Features/BowlingCenters/GetBowlingCenterRecord/GetBowlingCenterRecordRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordRequestValidator
    : Validator<GetBowlingCenterRecordRequest>
{
    public GetBowlingCenterRecordRequestValidator()
    {
        // Letters are allowed: centers without a known number carry a placeholder starting with x.
        RuleFor(r => r.CertificationNumber)
            .NotEmpty()
            .WithErrorCode("GetBowlingCenterRecordRequest.CertificationNumberRequired")
            .WithMessage("Certification number is required.")
            .MaximumLength(6)
            .WithErrorCode("GetBowlingCenterRecordRequest.CertificationNumberTooLong")
            .WithMessage("Certification number must be 6 characters or fewer.");
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/GetBowlingCenterRecord/GetBowlingCenterRecordEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.Contact;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordEndpoint(
    IQueryHandler<GetBowlingCenterRecordQuery, ErrorOr<BowlingCenterRecordDto>> queryHandler)
    : Endpoint<GetBowlingCenterRecordRequest, BowlingCenterRecordResponse>
{
    public override void Configure()
    {
        Get("records/{certificationNumber}");
        Group<BowlingCentersEndpointGroup>();

        Options(options => options
            .WithVersionSet("BowlingCenters")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewBowlingCenters.PolicyName);
        PreProcessor<NoStorePreProcessor<GetBowlingCenterRecordRequest>>();

        Description(description => description
            .WithName("GetBowlingCenterRecord")
            .WithTags("Admin")
            .Produces<BowlingCenterRecordResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetBowlingCenterRecordRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetBowlingCenterRecordQuery { CertificationNumber = req.CertificationNumber }, ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new BowlingCenterRecordResponse
        {
            CertificationNumber = dto.CertificationNumber,
            Name = dto.Name,
            Status = dto.Status,
            Street = dto.Address.Street,
            Unit = dto.Address.Unit,
            City = dto.Address.City,
            Region = dto.Address.Region,
            Country = dto.Address.Country,
            PostalCode = dto.Address.PostalCode,
            // The database requires coordinates on every center.
            Latitude = dto.Address.Latitude!.Value,
            Longitude = dto.Address.Longitude!.Value,
            PhoneNumbers = [.. dto.PhoneNumbers.Select(phone => new PhoneNumberResponse
            {
                PhoneNumberType = phone.PhoneNumberType,
                PhoneNumber = phone.Number
            })],
            EmailAddress = dto.EmailAddress,
            Website = dto.Website,
            LaneRanges = [.. dto.LaneRanges.Select(range => new BowlingCenterRecordLaneRangeResponse
            {
                StartLane = range.StartLane,
                EndLane = range.EndLane,
                PinFallType = range.PinFallType
            })],
            Version = dto.Version
        }, ct);
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/GetBowlingCenterRecord/GetBowlingCenterRecordSummary.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordSummary
    : Summary<GetBowlingCenterRecordEndpoint>
{
    public GetBowlingCenterRecordSummary()
    {
        Summary = "Gets one bowling center for staff.";
        Description = "Returns a bowling center, open or not. Requires the BowlingCenters.ViewCenters permission.";

        Response(200, "The center.");
        Response(400, "The certification number is missing or too long.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the BowlingCenters.ViewCenters permission.");
        Response(404, "No such center.");
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/SaveBowlingCenterAddress/SaveBowlingCenterAddressCommand.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

internal sealed record SaveBowlingCenterAddressCommand
    : ICommand<Updated>
{
    public required string CertificationNumber { get; init; }

    public required uint Version { get; init; }

    public required string MatchToken { get; init; }

    public string? Unit { get; init; }
}
```

##### `src/Neba.Api/Features/BowlingCenters/SaveBowlingCenterAddress/SaveBowlingCenterAddressCommandHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Geography;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

internal sealed class SaveBowlingCenterAddressCommandHandler(
    AppDbContext appDbContext,
    IAddressMatchProtector matchProtector,
    IFusionCache cache,
    ILogger<SaveBowlingCenterAddressCommandHandler> logger)
    : ICommandHandler<SaveBowlingCenterAddressCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        SaveBowlingCenterAddressCommand command, CancellationToken cancellationToken)
    {
        var certificationNumber = new CertificationNumber { Value = command.CertificationNumber };

        var center = await appDbContext.BowlingCenters
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .SingleOrDefaultAsync(candidate => candidate.CertificationNumber == certificationNumber, cancellationToken);

        if (center is null)
        {
            return BowlingCenterErrors.NotFound(command.CertificationNumber);
        }

        if (center.Version != command.Version)
        {
            return BowlingCenterErrors.AddressConcurrentChange;
        }

        var match = matchProtector.Unprotect(command.MatchToken);

        if (match.IsError)
        {
            return match.Errors;
        }

        var unit = string.IsNullOrWhiteSpace(command.Unit) ? null : command.Unit.Trim();
        var verified = center.VerifyAddress(match.Value with { Unit = unit });

        if (verified.IsError)
        {
            return verified.Errors;
        }

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogBowlingCenterAddressSaveConflict(exception, command.CertificationNumber);
            return BowlingCenterErrors.AddressConcurrentChange;
        }

        // The public center list, and the tournament and Series entries that embed a center, carry this tag.
        await cache.RemoveByTagAsync("neba:bowling-centers", token: cancellationToken);

        return Result.Updated;
    }
}

internal static partial class SaveBowlingCenterAddressLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Bowling center {CertificationNumber} changed while its address was being saved.")]
    public static partial void LogBowlingCenterAddressSaveConflict(
        this ILogger<SaveBowlingCenterAddressCommandHandler> logger, Exception exception, string certificationNumber);
}
```

##### `src/Neba.Api/Features/BowlingCenters/SaveBowlingCenterAddress/SaveBowlingCenterAddressRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

internal sealed class SaveBowlingCenterAddressRequestValidator
    : Validator<SaveBowlingCenterAddressRequest>
{
    public SaveBowlingCenterAddressRequestValidator()
    {
        RuleFor(r => r.CertificationNumber)
            .NotEmpty()
            .WithErrorCode("SaveBowlingCenterAddressRequest.CertificationNumberRequired")
            .WithMessage("Certification number is required.")
            .MaximumLength(6)
            .WithErrorCode("SaveBowlingCenterAddressRequest.CertificationNumberTooLong")
            .WithMessage("Certification number must be 6 characters or fewer.");

        RuleFor(r => r.Address)
            .NotNull()
            .WithErrorCode("SaveBowlingCenterAddressRequest.AddressRequired")
            .WithMessage("Address is required.");

        When(r => r.Address is not null, () =>
        {
            RuleFor(r => r.Address.MatchToken)
                .NotEmpty()
                .WithErrorCode("SaveBowlingCenterAddressRequest.MatchTokenRequired")
                .WithMessage("A picked match is required.")
                .MaximumLength(4096)
                .WithErrorCode("SaveBowlingCenterAddressRequest.MatchTokenTooLong")
                .WithMessage("The match token is too long.");

            RuleFor(r => r.Address.Unit)
                .MaximumLength(50)
                .WithErrorCode("SaveBowlingCenterAddressRequest.UnitTooLong")
                .WithMessage("Unit must be 50 characters or fewer.");
        });
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/SaveBowlingCenterAddress/SaveBowlingCenterAddressEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

internal sealed class SaveBowlingCenterAddressEndpoint(
    Messaging.ICommandHandler<SaveBowlingCenterAddressCommand, Updated> commandHandler)
    : Endpoint<SaveBowlingCenterAddressRequest>
{
    public override void Configure()
    {
        Put("{certificationNumber}/address");
        Group<BowlingCentersEndpointGroup>();

        Options(options => options
            .WithVersionSet("BowlingCenters")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.VerifyBowlingCenterAddress.PolicyName);
        PreProcessor<NoStorePreProcessor<SaveBowlingCenterAddressRequest>>();

        Description(description => description
            .WithName("SaveBowlingCenterAddress")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(SaveBowlingCenterAddressRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new SaveBowlingCenterAddressCommand
            {
                CertificationNumber = req.CertificationNumber,
                Version = req.Address.Version,
                MatchToken = req.Address.MatchToken,
                Unit = req.Address.Unit
            }, ct);

        if (result.IsError)
        {
            if (result.FirstError.Type == ErrorType.NotFound)
            {
                await Send.NotFoundAsync(ct);
                // Stryker disable once Statement
                return;
            }

            foreach (var error in result.Errors)
            {
                AddError(error.Description);
            }

            await Send.ErrorsAsync(
                result.FirstError.Type == ErrorType.Conflict
                    ? StatusCodes.Status409Conflict
                    : StatusCodes.Status422UnprocessableEntity,
                ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
```

##### `src/Neba.Api/Features/BowlingCenters/SaveBowlingCenterAddress/SaveBowlingCenterAddressSummary.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

internal sealed class SaveBowlingCenterAddressSummary
    : Summary<SaveBowlingCenterAddressEndpoint>
{
    public SaveBowlingCenterAddressSummary()
    {
        Summary = "Saves a bowling center's address.";
        Description = "Saves a picked map match as the center's address. Requires the BowlingCenters.VerifyAddress permission.";

        Response(204, "Address saved.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the BowlingCenters.VerifyAddress permission.");
        Response(404, "No such center.");
        Response(409, "The center changed since it was opened.");
        Response(422, "The match is no longer valid, or it is outside the United States.");
    }
}
```

##### `src/Neba.Api.Contracts/Security/Permission.cs` (edit)

```csharp
    // ... after the Cache region, before the constructor

    #region Bowler addresses

    /// <summary>
    /// Permission to see bowler addresses and their counts. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ViewBowlerAddresses = new("Bowlers.ViewAddresses", "View Bowler Addresses");

    /// <summary>
    /// Permission to look up and save a bowler's address, and to send one to the management software again.
    /// Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions VerifyBowlerAddresses = new("Bowlers.VerifyAddresses", "Verify Bowler Addresses");

    #endregion

    #region Bowling Centers

    /// <summary>
    /// Permission to see the staff bowling center pages. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions ViewBowlingCenters = new("BowlingCenters.ViewCenters", "View Bowling Center Records");

    /// <summary>
    /// Permission to check and save a bowling center's address. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions VerifyBowlingCenterAddress = new("BowlingCenters.VerifyAddress", "Verify Bowling Center Address");

    #endregion

    #region Address lookup

    /// <summary>
    /// Permissions that let a caller look an address up.
    /// </summary>
    public static readonly IReadOnlyCollection<Permissions> AddressLookupPermissions =
    [
        VerifyBowlerAddresses,
        VerifyBowlingCenterAddress
    ];

    /// <summary>
    /// Policy name satisfied when the caller holds any permission in <see cref="AddressLookupPermissions"/>.
    /// </summary>
    public const string CanLookUpAddressesPolicyName = "CanLookUpAddresses";

    #endregion
```

##### `src/Neba.Api.Contracts/Security/PolicyExtensions.cs` (edit)

```csharp
            // ... existing policies

            builder.AddPolicy(Permissions.CanLookUpAddressesPolicyName, policy => policy
                .RequireAssertion(context => context.User.HasAnyPermission(Permissions.AddressLookupPermissions)));

            return builder;
```

##### `src/Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs` (edit)

```csharp
        // Admin is unchanged: it takes Permissions.List.

        [Roles.Webmaster] =
        [
            // ... existing

            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses,
            Permissions.ViewBowlingCenters,
            Permissions.VerifyBowlingCenterAddress
        ],

        [Roles.Manager] =
        [
            // ... existing

            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses,
            Permissions.ViewBowlingCenters,
            Permissions.VerifyBowlingCenterAddress
        ],

        [Roles.TournamentDirector] =
        [
            // ... existing

            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses
        ],
```

##### `docs/policies/README.md` (edit)

```markdown
<!-- add to the Policies table -->
| `CanLookUpAddresses` | Static, OR-of-many | Any permission in `Permissions.AddressLookupPermissions` (`Bowlers.VerifyAddresses` or `BowlingCenters.VerifyAddress`) | Registered via `AddNebaPolicies()`; gates `LookUpAddressEndpoint` (`POST /address-lookups`) | [can-look-up-addresses.md](can-look-up-addresses.md) |
| `Permission:Bowlers.ViewAddresses` | Dynamic (single permission) | Caller holds `Bowlers.ViewAddresses`; Admin (through `Permissions.List`), Webmaster, Manager and Tournament Director (seeded) | `ListBowlerAddressesEndpoint` (`GET /bowlers/addresses`), `GetBowlerAddressCountsEndpoint` (`GET /bowlers/addresses/counts`), `GetBowlerAddressEndpoint` (`GET /bowlers/{bowlerId}/address`) | — |
| `Permission:Bowlers.VerifyAddresses` | Dynamic (single permission) | Caller holds `Bowlers.VerifyAddresses`; Admin (through `Permissions.List`), Webmaster, Manager and Tournament Director (seeded) | `SaveBowlerAddressEndpoint` (`PUT /bowlers/{bowlerId}/address`), `ResendBowlerAddressEndpoint` (`POST /bowlers/{bowlerId}/address/software-sends`); also passes `CanLookUpAddresses` | — |
| `Permission:BowlingCenters.ViewCenters` | Dynamic (single permission) | Caller holds `BowlingCenters.ViewCenters`; Admin (through `Permissions.List`), Webmaster and Manager (seeded) | `ListBowlingCenterRecordsEndpoint` (`GET /bowling-centers/records`), `GetBowlingCenterRecordEndpoint` (`GET /bowling-centers/records/{certificationNumber}`). The public center list stays anonymous | — |
| `Permission:BowlingCenters.VerifyAddress` | Dynamic (single permission) | Caller holds `BowlingCenters.VerifyAddress`; Admin (through `Permissions.List`), Webmaster and Manager (seeded) | `SaveBowlingCenterAddressEndpoint` (`PUT /bowling-centers/{certificationNumber}/address`); also passes `CanLookUpAddresses` | — |
```

##### `docs/policies/can-look-up-addresses.md` (new)

```markdown
# CanLookUpAddresses

**Status: registered and enforced.** `Permissions.CanLookUpAddressesPolicyName` and `Permissions.AddressLookupPermissions` are defined in `Permission.cs`, and `AddNebaPolicies()` (`PolicyExtensions.cs`) registers the policy for both the API and the website.

## What it means

Succeeds when the caller holds **any** of `Bowlers.VerifyAddresses` or `BowlingCenters.VerifyAddress`.

## Why it is its own policy

Bowler addresses and bowling center addresses use one lookup. A Tournament Director verifies bowler addresses but not centers, so neither permission alone fits.

## Who satisfies it

- `Roles.Admin`, `Roles.Webmaster`, `Roles.Manager`: hold both.
- `Roles.TournamentDirector`: holds `Bowlers.VerifyAddresses`.
- Other roles: do not.

## Where it's enforced

- `LookUpAddressEndpoint` (`POST /address-lookups`).

A lookup saves nothing. Saving needs the module's own verify permission.

## Related

- [ADR-0008](../adr/0008-policy-documentation-structure.md): why this file exists.
```

##### `docs/learnings/backend.md` (edit)

```markdown
<!-- "Deceased bowlers": replace the last two sentences of the first paragraph -->
The website returns no email or deceased mark from any endpoint, and no bowler address except from the address endpoints behind `Bowlers.ViewAddresses` (`BowlerContactExposureTests` lists the allowed type and property pairs). A staff-only read may say that a bowler cannot be chosen, without the reason.

<!-- table: replace the "Future: #295 address check, #304 not renewed" row with these -->
| `ListBowlerAddresses`, `GetBowlerAddressCounts` (behind `Bowlers.ViewAddresses`) | No | Filtered in `BowlerAddressPredicates.ClassifyAddresses` |
| `GetBowlerAddress`, `SaveBowlerAddress`, `ResendBowlerAddress` | No | 404, the same as an unknown bowler |
| `SendBowlerAddressToSoftware` job | No | Stops; also refuses a row the Software marks deceased |
| Future: #304 not renewed | No | A region-only address can never be renewed |

<!-- new section after "Writing to the Software's database" -->
## Address verification

- Coordinates are trusted only from the protected match token (`IAddressMatchProtector`, one hour). Never accept coordinates from a request.
- Addresses never appear in URLs, logs, telemetry or alerts. Audit stores non-GET bodies, so mark address and token properties in those contracts `[PrivateData]` (`[PersonalData]` keeps the first character). Validation messages never repeat a value.
- Every address response uses `NoStorePreProcessor<TRequest>`.
- An unavailable lookup answers 200 with `isAvailable: false`, so nothing retries it.
- A per-client resilience handler on the website must replace the default one (`RemoveAllResilienceHandlers`); a second handler only stacks on it.
```

##### `docs/ubiquitous-language.md` (edit)

```markdown
<!-- Contact > Address: replace the Coordinates row -->
| Coordinates | No | Set only from a picked [Address Match](#address-match), never entered by hand |

<!-- add after the Address entry -->
### Verified Address

**Definition**: An Address with Coordinates, taken from an [Address Match](#address-match) a staff member picked, or already held with coordinates. An address saved as typed is unverified.

**Business Rule**: Any new address text from the organization management software replaces a verified address with an unverified one.

---

### Address Match

**Definition**: One possible address the map service returns for a lookup. Only a full street address that is a valid US or Canadian address can be picked.

**In Code**: `Neba.Api.Geography.AddressMatch`

---

### Partial Match

**Definition**: An [Address Match](#address-match) where the map service found only part of what was asked, such as the city but not the street. It is shown and cannot be picked.

---

### Can't Be Verified

**Definition**: A staff mark on an unverified bowler address that the map service cannot confirm. It takes the bowler out of the unverified count. A change of that address from the organization management software removes the mark.

**In Code**: `Bowler.AddressCannotBeVerified`

---

### Software Send Status

**Definition**: The state of an outstanding copy of a verified US bowler address to the organization management software: Pending, Failed, Too Long (it does not fit the software's fields) or Changed in Software (the software's address is no longer the one last synced). Nothing outstanding has no status.

**Not Sent**: Failed, Too Long, Changed in Software, or Pending for more than one hour.

**In Code**: `SoftwareAddressStatus`, `Bowler.SoftwareAddressStatus`. Removed at Software sunset.

---

<!-- Geography > Coordinates: replace Source and Lifecycle -->
- **Source**: Geocoded via Azure Maps; never entered manually by staff or users
- **Lifecycle**: Set when staff pick an [Address Match](#address-match). An address that changes any other way has none

<!-- Bowling Centers > BowlingCenter > Business Rules: add -->
- Staff may verify the address again at any time. The new address must be a US [Address Match](#address-match)

<!-- Bowlers > Bowler identity table: replace the Address, EmailAddress, IsDeceased and LegacyAddressText rows, and add -->
| `Address` | `Address?` | The bowler's mailing address. Null until known. A [Verified Address](#verified-address) has coordinates. A [Deceased](#deceased) bowler keeps only region and country. Returned only by the staff address endpoints |
| `EmailAddress` | `EmailAddress?` | The bowler's email. Null until known. Cleared when the bowler is marked [Deceased](#deceased). Never returned by an endpoint |
| `IsDeceased` | `bool` | Whether the bowler is [Deceased](#deceased). Never returned by an endpoint |
| `LegacyAddressText` | `string?` | The last address text synced from or written to the organization management software, normalized. Removed at Software sunset |
| `AddressCannotBeVerified` | `bool` | The [Can't Be Verified](#cant-be-verified) mark |
| `SoftwareAddressStatus` | `SoftwareAddressStatus?` | The [Software Send Status](#software-send-status). Removed at Software sunset |
| `SoftwarePreviousAddressText` | `string?` | The software address text the last write-back replaced, kept to notice if it returns. Removed at Software sunset |

<!-- Bowlers > Deceased: replace the "Marking removes..." sentence -->
Marking removes the email, cuts the address to region and country, and clears the saved address texts, the [Can't Be Verified](#cant-be-verified) mark and the [Software Send Status](#software-send-status).
```

##### Part B code: contract shapes for the website

```text
IBowlersApi
  ListBowlerAddressesAsync(string? filter = null, string? search = null, int page = 1, int pageSize = 25, ct)
      GET /bowlers/addresses -> IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>
  GetBowlerAddressCountsAsync(ct)                     GET /bowlers/addresses/counts -> BowlerAddressCountsResponse
  GetBowlerAddressAsync(string bowlerId, ct)          GET /bowlers/{bowlerId}/address -> BowlerAddressResponse
  SaveBowlerAddressAsync(string bowlerId, SaveBowlerAddressRequest, ct)   PUT /bowlers/{bowlerId}/address -> 204
  ResendBowlerAddressAsync(string bowlerId, ct)       POST /bowlers/{bowlerId}/address/software-sends -> 202

IBowlingCentersApi
  ListBowlingCenterRecordsAsync(string? search = null, int page = 1, int pageSize = 25, ct)
      GET /bowling-centers/records -> PaginationResponse<BowlingCenterRecordSummaryResponse>
  GetBowlingCenterRecordAsync(string certificationNumber, ct)
      GET /bowling-centers/records/{certificationNumber} -> BowlingCenterRecordResponse
  SaveBowlingCenterAddressAsync(string certificationNumber, SaveBowlingCenterAddressRequest, ct)
      PUT /bowling-centers/{certificationNumber}/address -> 204

IAddressLookupsApi
  LookUpAddressAsync(LookUpAddressRequest, ct)        POST /address-lookups -> LookUpAddressResponse

BowlerAddressFilterValues: unverified (default), noAddress, cannotBeVerified, notSent, verified, all

BowlerAddressListItemResponse: string BowlerId, string BowlerName, string? UsbcId, string? City, string? Region,
  string? SoftwareSendStatus, DateTimeOffset? SoftwareSendStatusAt, bool IsNotSent
BowlerAddressCountsResponse: int Unverified, NoAddress, CannotBeVerified, NotSent, Verified, All
BowlerAddressResponse: string BowlerId, BowlerName, string? UsbcId, Street, Unit, City, Region, Country, PostalCode,
  double? Latitude, Longitude, bool CannotBeVerified, string? SoftwareSendStatus, DateTimeOffset? SoftwareSendStatusAt,
  bool IsNotSent, CanRetrySend, IsInSoftware, uint Version
SaveBowlerAddressRequest: string BowlerId, SaveBowlerAddressInput Address
SaveBowlerAddressInput: uint Version, string? Unit, bool CannotBeVerified, string? MatchToken, TypedAddressInput? Typed
TypedAddressInput: string Street, City, Region, Country, PostalCode
BowlingCenterRecordSummaryResponse: string CertificationNumber, Name, City, Region, Status
BowlingCenterRecordResponse: string CertificationNumber, Name, Status, Street, string? Unit, string City, Region,
  Country, PostalCode, double Latitude, Longitude, IReadOnlyCollection<PhoneNumberResponse> PhoneNumbers,
  string? EmailAddress, Website, IReadOnlyCollection<BowlingCenterRecordLaneRangeResponse> LaneRanges, uint Version
BowlingCenterRecordLaneRangeResponse: int StartLane, EndLane, string PinFallType
SaveBowlingCenterAddressRequest: string CertificationNumber, SaveBowlingCenterAddressInput Address
SaveBowlingCenterAddressInput: uint Version, string MatchToken, string? Unit
LookUpAddressRequest: string Street, string? Unit, City, string Region, string? PostalCode, string Country
LookUpAddressResponse: bool IsAvailable, string? Unit, IReadOnlyCollection<AddressMatchResponse> Matches
AddressMatchResponse: string FormattedAddress, Street, City, Region, PostalCode, Country, double Latitude, Longitude,
  string Confidence, bool IsPartial, CanBeSelected, string? MatchToken

Status codes: 400 shape, 404 unknown or deceased, 409 changed since opened (reload) or not resendable,
  422 bad or old match token or domain rule.
SoftwareSendStatus values: Pending, Failed, TooLong, ChangedInSoftware.
```

##### Part B code: not checked

Nothing was built, tested or run, and no file changed.

Choices made in this code (all confirmed or defaults the product owner accepted):

- The address list keeps the group rate limit; the page debounces its search. Add a staff search policy only if staff can still reach the limit; do not reuse `bowler-search`, which shares its 60 a minute with public search.
- US-only centers: `BowlingCenter.Address.MustBeInUnitedStates` (422), because the glossary says centers are US only and the shared lookup can return a Canadian match.
- Staff responses show names as "Last, First[, Suffix]" with the legal first name (`Name.ToListName`); no nickname.
- `BowlerAddressResponse` and `BowlingCenterRecordResponse` are flat. Default page size 25.
- Added beyond the functional breakdown: `AddressRegions`, `BowlerAddressSaving`, `BowlerAddressResultSender`, `AddressLookupDto`, `AddressLookupMatchDto`.
- GET bowler responses and the list's city and region also carry `[PrivateData]`. Center contracts mark only the token and unit.
- `RegisterApiEndpoint` removes the default resilience handler whenever a client passes its own. This also changes `IDocumentsApi` (its 30 s attempt timeout starts to apply) and moves resilience inside the token handler for `IBowlersApi`, `IBowlingCentersApi` and `IDocumentsApi`.

Not verified (surfaces in the commit shown):

- `ClearDefaultAccepts()` lets the body-less resend POST through without a content type. Test the call from Refit (commit 12, again in 19). Confirmed in commit 12: `BowlerAddressWriteAuthorizationTests` gets a 202 through the generated Refit client.
- `PreProcessor<...>` sets the header on 400 responses too, but not on 401, 403 or a body that fails to parse (commit 9).
- `ConfigureHttpClientDefaults` plus a per-client handler stack, and `RemoveAllResilienceHandlers` fixing it; whether `DisableForUnsafeHttpMethods` needs the same pragma (commit 15). Confirmed in commit 15: one handler per client with its own timeouts; only `RemoveAllResilienceHandlers` needs the `EXTEXP0001` pragma.
- `OpenApiSmartEnum("PinFallType")` and `("SoftwareAddressStatus")` resolve by type name (commits 9 and 10).
- A 400 from a JSON parse error does not repeat submitted values (commit 12).
- `AddressErrors.InvalidPostalCode` keeps the postal code in error metadata. Responses and tracing use only code and description; confirm nothing logs metadata (commit 12).
- Analyzers and `FeatureBoundaryTests` on the new `AddressLookups` feature and root-level helpers (commit 11).

### Tests (API)

#### 0. Rules these tests assume

1. `BowlerAddressSendRequested`, the code that raises it, and its one job `SendBowlerAddressToSoftware` land in the same commit: `FeatureBoundaryTests` requires exactly one handler per event.
2. `AddressMatchProtector` takes `TimeProvider` and checks expiry itself, so expiry can be tested. It does not rely on `ITimeLimitedDataProtector`'s clock.
3. `Version` is set by the database. Entity factories take no `version`; integration tests read it from the saved entity. DTO and response factories carry `uint Version`.
4. Contracts, permissions and the exposure-test allow list land no later than the endpoints.

#### 1. Factories (`Neba.TestFactory/`)

| Factory | Change or key defaults |
|---|---|
| `Bowlers/BowlerFactory` (change) | Add `addressCannotBeVerified`, `softwareAddressStatus`, `softwareAddressStatusAt`, `softwarePreviousAddressText`. `Create()` leaves all false or null, so the check constraint holds. Reach state through domain methods. A status with no time takes `ValidSoftwareAddressStatusAt`. `Pending` needs a verified US address and `LegacyId`, so supply both. Call `ClearDomainEvents()` so seeding enqueues nothing. Leave `Bogus` output unchanged (seeded tests). |
| `Bowlers/` list item DTO and response (new) | New bowler ID, valid name, city `Hartford`, region `CT`, status and time both null. `Bogus` sets the two together. |
| `Bowlers/` counts DTO and response (new) | Constants. Four main filters sum to All; Not sent <= Verified. |
| `Bowlers/` address DTO and response (new) | Verified US address with coordinates; mark false, status null, `isNotSent` false, `canRetrySend` false; fixed version. |
| `Bowlers/SaveBowlerAddressRequestFactory`, `...InputFactory`, `TypedAddressInputFactory` (new) | Input defaults to `matchToken` only, so exactly one holds. Passing typed drops the token. Typed default is a valid US address. |
| `Bowlers/` command, query and internal GET request factories (new) | Valid ID; filter `unverified`, page 1, size 25. |
| `BowlingCenters/` record summary and record DTO and response, lane range DTO and response (new) | Reuse `BowlingCenterFactory` constants; coordinates present; one Work phone; one valid lane range. |
| `BowlingCenters/SaveBowlingCenterAddressRequest`/`Input`, command (new) | Version, non-empty token, unit null. |
| `AddressLookups/` request, query, DTO, response, match response (new) | Street, city, region `CT`, ZIP, `US`. `isAvailable` true. Match: High, not partial, selectable, token set. Partial implies not selectable and no token. |
| `Geography/AddressSearchFactory`, `AddressMatchFactory` (new) | US street address, `ValidCoordinates`, High, `Good`, type `Address`. |
| `Legacy/LegacyAddressWriteRowFactory` (new) | Street <= 50, city <= 50, 2-letter state, ZIP digits, verified, coordinates at 5 places. |
| `BowlerAddressSendRequested` | One-line factory only if used in more than a couple of places. |

`Bogus` methods use `Ulid.Bogus*(faker)`; each snapshot gets its own seed.

#### 2. Test infrastructure first

- `Infrastructure/StubHttpMessageHandler` (new, shared): records method, URL, headers and body; scripted responses in sequence; can throw or hang. Existing stubs are all private.
- Fake credential: strict `Mock<TokenCredential>`. This needs the handler to take `TokenCredential` by injection.
- `EphemeralDataProtectionProvider` plus `FakeTimeProvider` (package already referenced) for the protector.
- `LegacySqlServerDatabase` (change): expose a connection string with a usable password. `Connection.ConnectionString` likely drops it after open.
- `Legacy/LegacySoftwareBowlersTable` (new): schema with `MailingAddress_Latitude`, `_Longitude`, `_Verified`, `Deceased`, an SSN column and name columns; insert and read helpers.
- Restricted-login helper (new): unique server login and database user, runs the exact grant script, drops both on dispose (the container is shared and Respawn does not remove principals).
- Conflict injector (new): a `SaveChangesInterceptor` that touches the row with raw SQL before the first N saves. Used by the weekly job, update job and write-back tests.
- `PerformContext` setup for `IJobAttempt` (see `HangfireConsoleLoggerProviderTests`).
- Real host for authorization tests: `SecurityDbContextFixture`, `UsePropertyNamingPolicy = false`, stop and do not dispose.
- Test hosts and settings: `LegacyConfigurationTests` needs write settings (section 4). No existing host should need `AzureMaps` settings as long as a blank account ID is allowed. `SecurityApiHost` does not call `AddLegacy`.

#### 3. Test groups by commit

##### A. Domain (U)
- `Neba.Api.Tests/Features/Bowlers/Domain/BowlerAddressTests.cs` (new): `VerifyAddress` needs coordinates; `Pending` and event only when write-back is on, country US and `LegacyId` set (one case each missing); clears mark, status and time.
- Same file: `KeepTypedAddress` drops coordinates; mark needs a street; same text on a verified address changes nothing; mark on that is a 422 error; `ChangeAddress` clears mark and status; website saves keep previous text.
- Same file: `RetrySoftwareSend` from `Failed` and stale `Pending` only (both sides of the cutoff and exactly on it), refused for null, `TooLong`, `ChangedInSoftware` and write-back off.
- Same file: `RecordSoftwareAddressWritten` (previous text only if different, `''` for blank, retry does not overwrite, status kept when not current); the three `Mark*` methods set status and time; sync-only clears.
- `Features/Bowlers/Domain/BowlerDeceasedTests.cs`: `MarkDeceased` clears all four new fields.
- `Features/Bowlers/Domain/SoftwareAddressStatusTests.cs` (new): names and values pinned.
- `Features/BowlingCenters/Domain/BowlingCenterTests.cs`: `VerifyAddress` replaces the address and refuses one without coordinates.
- `BackgroundJobs/DomainEventSerializationTests.cs`: `BowlerAddressSendRequested` round-trips with a non-empty ID (same commit as the event).

##### B. Database and migration
- `Database/Configurations/BowlerConfigurationTests.cs` (I): new columns round-trip with null and each status; half-set status/time pair rejected; `Name`-only change saves with the table split.
- `Database/Configurations/BowlerConcurrencyTests.cs` (new, I): second context save throws; token moves on save, `ExecuteUpdate` and raw SQL; adding a membership after the bowler row changed succeeds and leaves `Version` alone.
- `Database/Configurations/BowlingCenterConfigurationTests.cs` (I): same conflict and token cases; address replacement round-trips, on a closed center too; no coordinates fails.
- `Database/Migrations/AddAddressVerificationMigrationTests.cs` (new, I): existing bowlers and centers survive with defaults; `xmin` reads; Down drops the four columns.
- `Compliance/BowlerColumnClassificationTests.cs` (U): `software_previous_address_text` is Personal; the other three Public.

##### C. Queries (handlers on Postgres, I)
- `Features/Bowlers/ListBowlerAddresses/...QueryHandlerTests.cs`: each filter (null address, region-only, deceased excluded, non-US verified, each status, pending both sides of cutoff via `FakeTimeProvider`); order with equal names; paging and total; search by "first last", nickname, suffix, "last, first"; `%`, `_`, `\`.
- `Features/Bowlers/GetBowlerAddressCounts/...QueryHandlerTests.cs`: each count; sum identity; Not sent matches the list; empty table gives zeros.
- `Features/Bowlers/GetBowlerAddress/...QueryHandlerTests.cs`: all fields and `Version`; flags per status; deceased and unknown not found; no Software texts.
- `Features/Bowlers/BowlerNameSearchTests.cs` (new, U): escaping; existing `SearchBowlersQueryHandlerTests` stay green and public search does not gain "last, first".
- `Features/BowlingCenters/ListBowlingCenterRecords/...QueryHandlerTests.cs`: closed included; order; paging; name search with wildcards.
- `Features/BowlingCenters/GetBowlingCenterRecord/...QueryHandlerTests.cs`: closed center; phones and lanes; not found.

##### D. Save, resend, lookup handlers and endpoints
- `Features/Bowlers/SaveBowlerAddress/...CommandHandlerTests.cs` (I): token save (unit joined, verified, event enqueued only when eligible); typed save and mark; stale version 409; change between load and save 409; bad or expired token 422; invalid typed address 422; deceased and unknown 404; refused save writes nothing.
- `Features/Bowlers/ResendBowlerAddress/...CommandHandlerTests.cs` (I): retry from `Failed` and stale `Pending`; other states and write-back off 409; 404; concurrency 409.
- `Features/BowlingCenters/SaveBowlingCenterAddress/...CommandHandlerTests.cs` (I): saves with unit, on a closed center; stale version and race 409; bad token 422; 404; evicts `neba:bowling-centers` (real FusionCache) and the public list shows the new address.
- `Features/AddressLookups/LookUpAddress/...QueryHandlerTests.cs` (U): unit echoed and never sent; tokens only on pickable matches; unavailable maps to `isAvailable: false`; empty result stays available.
- `...EndpointTests.cs` for all nine use cases (U, Verify on the five reads and lookup): mapping, each error status, 204 and 202 for writes, paged fields asserted, `Configure` route, policy and no-store pre-processor.
- `...EndpointAuthorizationTests.cs` for all nine (I): 401; 403 for the wrong permission (view cannot save; other module cannot read); success. Assert `Cache-Control: no-store` on a success here.
- `...RequestValidatorTests.cs` (U): list (filter, page, size 1-100, search length); ID and certification routes; save bowler (exactly one of token or typed, mark only with typed, lengths, country and region, messages never echo values); save center; lookup (street, region, city or postal, lengths).
- `...SummaryTests.cs` (U) for all nine.
- `NoStorePreProcessorTests.cs` (new, U).
- `Auditing/AddressContractRedactionTests.cs` (new, U): every address, coordinate, formatted address and token property in lookup and bowler save contracts is `[PrivateData]`, and the scrubber drops it from a real request body.

##### E. Geocoder
- `AzureMaps/AzureMapsGeocoderTests.cs` (new, U with stub handler; plan hosts have no Maps emulator, so record this as an exception to the container rule like Key Vault): POST to `geocode:batch`, api-version, body fields, no address in URL, `top` 5; coordinate swap; street, city, region mapping and fallback; `UpHierarchy` partial; pickable rules (type, US/CA valid, Low and `Ambiguous` stay pickable); unavailable for item error, non-success, timeout, bad body, token failure, blank account ID; empty features.
- Same folder, log test with `FakeLogger<T>`: no address, map error message or parser exception text on any failure path.
- `AzureMaps/AzureMapsAuthorizationHandlerTests.cs` (new, U): client ID header, bearer token, scope.
- `AzureMaps/AzureMapsConfigurationTests.cs` (new, U/I): binding; blank ID starts; one retry then success; no third attempt; standard handler removed (see `DiscordConfigurationTests`).
- `Geography/AddressMatchProtectorTests.cs` (new, U): round trip; expiry both sides of one hour; tampered, empty and foreign-purpose tokens refused.

##### F. Sync rule
- `Legacy/Bowlers/LegacyBowlerMappingTests.cs` (U): unchanged text keeps a differing website address; unchanged text with no website address applies it; changed text replaces and clears mark and status; changed-but-matching keeps coordinates and mark, clears status; null saved text; blank, unreadable, stand-in (status cleared only if text changed), deceased; A, blank, A; `Changed` true on any status or previous-text change.
- Same file: revert alert for readable, unreadable, stand-in and blank-against-`''` rows, once only, then previous text cleared.
- `Legacy/Bowlers/LegacyContactMappingTests.cs` (U): `Normalize` of written values (street plus unit); blank test.
- `Legacy/Bowlers/LegacyContactAlertsTests.cs` (new, U): `OldAddressReturned` wording, ID only. The log message "website kept its own value" is also wrong for this problem.
- `Legacy/Sync/WeeklyLegacySyncTests.cs` (I): one concurrency clash reloads and saves with no failure alert; a second clash in the per-row loop recovers; revert alert posted once.
- `Legacy/Bowlers/UpdateBowlerTests.cs` (I): conflict throws, rerun saves cleanly; unsent verified address survives unchanged text.
- `Legacy/BowlerMemberships/BowlerMembershipTests.cs` and `Legacy/Sync/BowlerMembershipWeeklySyncTests.cs` (I): membership sync succeeds after the bowler row changed and does not update it.

##### G. Write-back job
- `Legacy/Bowlers/SendBowlerAddressToSoftwareTests.cs` (new, I, `LegacyDatabasesTestScope`, strict notifier and lock mocks): stops unless living, `Pending`, verified, US, `LegacyId`; street (with unit) over 50 gives `TooLong`, alert, no Software call (the website city column is also 50, so a long city is only tested on `LegacyAddressWriteRow`); exactly 50 writes; unit joined; verified and rounded coordinates.
- Same file, row outcomes: missing (`Failed`, alert, no rethrow); deceased; already target (no write); target text with different coordinates or mark (update); blank; matches saved text, including 99999; other (`ChangedInSoftware`, no alert); change between read and update, both re-read outcomes.
- Same file, after success: `LegacyAddressText` and previous text; newer website address leaves `Pending`; concurrent website change reloads and reapplies; three conflicts throw; same for status saves; rerun is a no-op; lock key and wait.
- Same file, failures: earlier attempts rethrow; last marks `Failed`, alerts, returns; mark or notify failure throws; sanitized exception has number only, no inner; logs and alerts carry legacy ID and reason only.
- `Legacy/Bowlers/SoftwareAddressRoundTripTests.cs` (new, I): verify, write, weekly sync changes nothing; stale Software save restores old text, sync clears verification and alerts.
- `Legacy/SoftwareWriteLoginGrantsTests.cs` (new, I): with exactly the grants, the job succeeds; refused: SSN read, `SELECT *`, name read and update, `Deceased` and `Id` update, insert, delete, another table.
- `Legacy/LegacyWriteConnectionFactoryTests.cs` (new, U): same server and database; user and password replaced (awkward characters); integrated security and `Authentication` cleared; not an `IDbConnection`.
- `Legacy/Bowlers/LegacyAddressWriteRowTests.cs` (new, U): unit joined, rounding, null for unverified or Canadian, column limits, `IsHeldBy`.
- `Legacy/LegacySoftwareAddressWriteBackTests.cs` (new, U): `IsEnabled` only with all three settings.
- `BackgroundJobs/JobAttemptTests.cs` (new, U): first, last, no context.
- `Legacy/LegacyActorTests.cs` or the job file (I): the job's save is audited under `LegacyActor`.

##### H. Permissions and architecture
- `Contracts/Security/PermissionsTests.cs` (U): four values; `AddressLookupPermissions` is the two verify ones; policy name.
- `Security/PolicyExtensionsTests.cs` (U): `CanLookUpAddresses` passes for either verify permission, fails for view only; portal policy still not registered.
- `Security/Infrastructure/SecurityRoleSeederTests.cs` (U): Webmaster and Manager get four, Tournament Director two, Journalist and Member none.
- `Architecture/BowlerContactExposureTests.cs` (U): exact type and property allow list; self-test that other properties, email and deceased still fail; allowed responses served only behind `Bowlers.ViewAddresses` (the save request sits behind Verify). `TypedAddressInput` is not "bowler-shaped" by name, so the check will not see it.
- `Architecture/LegacyWriteConnectionTests.cs` (new, U): only the job and registration depend on the factory.

##### I. AppHost and config
- `Legacy/LegacyConfigurationTests.cs` (I): bind write settings; required outside Development; write user differing from read user (case-insensitive); fails at `IStartupValidator`; Development without them passes; write-back and factory registrations.
- `InfrastructureConfigurationTests.cs` (U): geocoder and protector registered.
- `AppHost/PiiVaultAccessTests.cs` (I): both write secrets sit in `piivault`, not `keyvault`.
- `AppHost/AzureMapsWiringTests.cs` (new, I): api gets `AzureMaps__AccountId`; role assignment if done in Bicep.
- `Caching/` or `Features/Tournaments/TournamentCacheTagTests.cs` (U): list and detail carry `neba:bowling-centers` (skip if center save evicts `neba:tournaments`).

#### 4. Existing tests that will break (repair in the same commit)

| Test | Why | Commit |
|---|---|---|
| `Auditing/AuditClassificationInventoryTests...verified.txt` | Four bowler rows, `xmin` on both (done; no owned `Name` token) | B |
| `Database/Configurations/HallOfFameInductionConfigurationTests` | Its own small model must ignore `Bowler.SoftwareAddressStatus` (done) | B |
| `Features/Tournaments/GetTournament/GetTournamentQueryTests` ("exactly 3 tags") | Becomes 4 if the descriptor option is taken | D |
| `Architecture/BowlerContactExposureTests` (both exposure facts) | New address contracts and `NoAddress` | Contracts |
| `Security/Infrastructure/SecurityRoleSeederTests` | Hard-coded role lists under a strict mock | H |
| `Legacy/LegacyConfigurationTests`: `...ShouldRequireSsnPassphrase...` ("Production with it") and `...ShouldBindLegacySettings...` | Write settings now required outside Development | I |
| `Architecture/FeatureBoundaryTests` (one handler per event) | If the event lands without the job | A/G |

**Sync assertions:** none was found that must change. The replace cases that were read (`LegacyBowlerMappingTests` "replace a different address", `UpdateBowlerTests` "replace a changed address", `WeeklyLegacySyncTests` "count a changed address") all use changed or null saved text. Not every sync test was read, so rerun `Component=Legacy` (commit 4). `NewBowlerTests` and `WeeklyLegacySyncTests` compare against `LegacyContactAlerts.Body`; they hold if it stays a constant.

**Watch, likely fine:** `BowlerNameChangeAuditIntegrationTests` and `EfAuditIntegrationTests` (new properties in audit output); any test that `Update`s a detached bowler or center with `Version` 0; `PermissionOverridesSectionTests` in `Neba.Website.Tests` (new areas, names must be unique); `DomainEventSerializationTests` (add only); `GetCurrentUser` snapshot (fixed values, not affected).

**Also:** deleting the sample modules removes `SampleExclusionTests` in `Neba.Website.Tests` (commit 21).

#### Not checked

- No build, test, `dotnet ef` or Docker run.
- `uint` to `xmin` mapping, any `Name` shadow token, and EF translation of the grouped counts.
- Software column types for latitude, longitude, verified and city length; the grant script against real SQL Server.
- Whether the api's existing Data Protection setup (`Storage/StorageConfiguration.cs`) suits the match token across replicas.
- Whether the new AppHost parameters are publish-only and leave `AspireFixture` alone.
- `RetryCount` source for `IJobAttempt`; `docs/learnings/hangfire-postgres.md` and `backend.md` not read.
- Maps role against `geocode:batch`: only checkable against the real account.
- No automated check was found for the workflow `Parameters__` mappings; review those by hand (commit 6).

### Test support code (API)

##### `tests/Neba.TestFactory/Bowlers/BowlerFactory.cs` (edit)

```csharp
public static class BowlerFactory
{
    public const int ValidSoftwareLegacyId = 100_001;
    public const string ValidWrittenAddressText = "123 MAIN ST, HARTFORD, CT 06103";
    public static readonly DateTimeOffset ValidSoftwareAddressStatusAt = new(2026, 12, 2, 15, 0, 0, TimeSpan.Zero);

    // A status gives the bowler a verified US address and a legacy ID unless passed; seed several with distinct
    // legacyId values. A status time without a status is ignored. A combination the domain refuses (Pending with an
    // unverified or non-US address) leaves the status null.
    public static Bowler Create(
        BowlerId? id = null,
        Name? name = null,
        int? websiteId = null,
        int? legacyId = null,
        Gender? gender = null,
        DateOnly? dateOfBirth = null,
        string? usbcId = null,
        Address? address = null,
        EmailAddress? emailAddress = null,
        string? legacyAddressText = null,
        bool? isDeceased = null,
        bool? addressCannotBeVerified = null,
        SoftwareAddressStatus? softwareAddressStatus = null,
        DateTimeOffset? softwareAddressStatusAt = null,
        string? softwarePreviousAddressText = null)
    {
        var bowler = new Bowler
        {
            Id = id ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            WebsiteId = websiteId,
            LegacyId = legacyId ?? (softwareAddressStatus is null ? null : ValidSoftwareLegacyId),
            Gender = gender ?? Gender.Male,
            DateOfBirth = dateOfBirth ?? new DateOnly(2000, 5, 1),
            UsbcId = usbcId
        };

        if (addressCannotBeVerified ?? false)
        {
            bowler.KeepTypedAddress(address ?? AddressFactory.CreateUsAddress(), cannotBeVerified: true);
        }
        else if (address is not null || softwareAddressStatus is not null)
        {
            bowler.ChangeAddress(address ?? AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates));
        }

        if (emailAddress is not null)
        {
            bowler.ChangeEmailAddress(emailAddress);
        }

        if (softwarePreviousAddressText is null)
        {
            bowler.ChangeLegacyAddressText(legacyAddressText);
        }
        else
        {
            // The previous text is only set by recording a write over it.
            bowler.ChangeLegacyAddressText(softwarePreviousAddressText);
            bowler.RecordSoftwareAddressWritten(legacyAddressText ?? ValidWrittenAddressText, stillCurrent: false);
        }

        if (softwareAddressStatus is not null)
        {
            var statusAt = softwareAddressStatusAt ?? ValidSoftwareAddressStatusAt;

            if (softwareAddressStatus == SoftwareAddressStatus.Pending && bowler.Address is { } current)
            {
                bowler.VerifyAddress(current, writeBackAvailable: true, statusAt);
            }
            else if (softwareAddressStatus == SoftwareAddressStatus.Failed)
            {
                bowler.MarkSoftwareSendFailed(statusAt);
            }
            else if (softwareAddressStatus == SoftwareAddressStatus.TooLong)
            {
                bowler.MarkSoftwareSendTooLong(statusAt);
            }
            else if (softwareAddressStatus == SoftwareAddressStatus.ChangedInSoftware)
            {
                bowler.MarkSoftwareSendChangedInSoftware(statusAt);
            }
        }

        // Last: marking clears everything a deceased bowler cannot have.
        if (isDeceased ?? false)
        {
            bowler.MarkDeceased();
        }

        // Seeding must not enqueue a send.
        bowler.ClearDomainEvents();

        return bowler;
    }

    // Bogus members unchanged.
}
```

##### `tests/Neba.TestFactory/Bowlers/BowlerAddressListItemDtoFactory.cs` (new)

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

internal static class BowlerAddressListItemDtoFactory
{
    public static BowlerAddressListItemDto Create(
        BowlerId? id = null,
        Name? name = null,
        string? usbcId = null,
        string? city = null,
        string? region = null,
        string? softwareSendStatus = null,
        DateTimeOffset? softwareSendStatusAt = null,
        bool? isNotSent = null)
        => new()
        {
            Id = id ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            UsbcId = usbcId,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            SoftwareSendStatus = softwareSendStatus,
            SoftwareSendStatusAt = softwareSendStatusAt
                ?? (softwareSendStatus is null ? null : BowlerFactory.ValidSoftwareAddressStatusAt),
            IsNotSent = isNotSent ?? (softwareSendStatus is not null && softwareSendStatus != SoftwareAddressStatus.Pending.Name)
        };

    internal static IReadOnlyCollection<BowlerAddressListItemDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        string?[] statuses = [null, SoftwareAddressStatus.Failed.Name, SoftwareAddressStatus.TooLong.Name, SoftwareAddressStatus.ChangedInSoftware.Name];

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            id: new BowlerId(Ulid.BogusString(faker)),
            name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
            city: faker.Address.City(),
            region: faker.Address.StateAbbr(),
            softwareSendStatus: faker.PickRandom(statuses)))];
    }

    public static IReadOnlyCollection<BowlerAddressListItemDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### `tests/Neba.TestFactory/Bowlers/BowlerAddressListItemResponseFactory.cs` (new)

```csharp
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

public static class BowlerAddressListItemResponseFactory
{
    public const string ValidBowlerName = "Doe, John";

    public static BowlerAddressListItemResponse Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        string? usbcId = null,
        string? city = null,
        string? region = null,
        SoftwareAddressStatus? softwareSendStatus = null,
        DateTimeOffset? softwareSendStatusAt = null,
        bool? isNotSent = null)
        => new()
        {
            BowlerId = (bowlerId ?? Neba.Api.Features.Bowlers.Domain.BowlerId.New()).Value.ToString(),
            BowlerName = bowlerName ?? ValidBowlerName,
            UsbcId = usbcId,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            SoftwareSendStatus = softwareSendStatus?.Name,
            SoftwareSendStatusAt = softwareSendStatusAt
                ?? (softwareSendStatus is null ? null : BowlerFactory.ValidSoftwareAddressStatusAt),
            IsNotSent = isNotSent ?? (softwareSendStatus is not null && softwareSendStatus != SoftwareAddressStatus.Pending)
        };

    internal static IReadOnlyCollection<BowlerAddressListItemResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        SoftwareAddressStatus?[] statuses = [null, SoftwareAddressStatus.Failed, SoftwareAddressStatus.TooLong, SoftwareAddressStatus.ChangedInSoftware];

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
            city: faker.Address.City(),
            region: faker.Address.StateAbbr(),
            softwareSendStatus: faker.PickRandom(statuses)))];
    }

    public static IReadOnlyCollection<BowlerAddressListItemResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### `tests/Neba.TestFactory/Bowlers/BowlerAddressCountsDtoFactory.cs` (new)

```csharp
using Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

namespace Neba.TestFactory.Bowlers;

internal static class BowlerAddressCountsDtoFactory
{
    public const int ValidUnverified = 120;
    public const int ValidNoAddress = 40;
    public const int ValidCannotBeVerified = 3;
    public const int ValidNotSent = 2;
    public const int ValidVerified = 2500;

    public static BowlerAddressCountsDto Create(
        int? unverified = null,
        int? noAddress = null,
        int? cannotBeVerified = null,
        int? notSent = null,
        int? verified = null,
        int? all = null)
        => new()
        {
            Unverified = unverified ?? ValidUnverified,
            NoAddress = noAddress ?? ValidNoAddress,
            CannotBeVerified = cannotBeVerified ?? ValidCannotBeVerified,
            NotSent = notSent ?? ValidNotSent,
            Verified = verified ?? ValidVerified,
            All = all ?? ((unverified ?? ValidUnverified) + (noAddress ?? ValidNoAddress)
                + (cannotBeVerified ?? ValidCannotBeVerified) + (verified ?? ValidVerified))
        };
}
```

##### `tests/Neba.TestFactory/Bowlers/BowlerAddressCountsResponseFactory.cs` (new)

```csharp
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;

namespace Neba.TestFactory.Bowlers;

public static class BowlerAddressCountsResponseFactory
{
    public const int ValidUnverified = 120;
    public const int ValidNoAddress = 40;
    public const int ValidCannotBeVerified = 3;
    public const int ValidNotSent = 2;
    public const int ValidVerified = 2500;

    public static BowlerAddressCountsResponse Create(
        int? unverified = null,
        int? noAddress = null,
        int? cannotBeVerified = null,
        int? notSent = null,
        int? verified = null,
        int? all = null)
        => new()
        {
            Unverified = unverified ?? ValidUnverified,
            NoAddress = noAddress ?? ValidNoAddress,
            CannotBeVerified = cannotBeVerified ?? ValidCannotBeVerified,
            NotSent = notSent ?? ValidNotSent,
            Verified = verified ?? ValidVerified,
            All = all ?? ((unverified ?? ValidUnverified) + (noAddress ?? ValidNoAddress)
                + (cannotBeVerified ?? ValidCannotBeVerified) + (verified ?? ValidVerified))
        };
}
```

##### `tests/Neba.TestFactory/Bowlers/BowlerAddressDtoFactory.cs` (new)

```csharp
using Neba.Api.Contacts;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.GetBowlerAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

internal static class BowlerAddressDtoFactory
{
    public const bool ValidCannotBeVerified = false;
    public const bool ValidIsNotSent = false;
    public const bool ValidCanRetrySend = false;
    public const bool ValidIsInSoftware = true;
    public const uint ValidVersion = 1234;

    // For a bowler with no address, use `with { Address = null }`.
    public static BowlerAddressDto Create(
        BowlerId? id = null,
        Name? name = null,
        string? usbcId = null,
        AddressDto? address = null,
        bool? cannotBeVerified = null,
        string? softwareSendStatus = null,
        DateTimeOffset? softwareSendStatusAt = null,
        bool? isNotSent = null,
        bool? canRetrySend = null,
        bool? isInSoftware = null,
        uint? version = null)
        => new()
        {
            Id = id ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            UsbcId = usbcId,
            Address = address ?? AddressDtoFactory.Create(
                latitude: AddressFactory.ValidCoordinates.Latitude,
                longitude: AddressFactory.ValidCoordinates.Longitude),
            CannotBeVerified = cannotBeVerified ?? ValidCannotBeVerified,
            SoftwareSendStatus = softwareSendStatus,
            SoftwareSendStatusAt = softwareSendStatusAt
                ?? (softwareSendStatus is null ? null : BowlerFactory.ValidSoftwareAddressStatusAt),
            IsNotSent = isNotSent ?? ValidIsNotSent,
            CanRetrySend = canRetrySend ?? ValidCanRetrySend,
            IsInSoftware = isInSoftware ?? ValidIsInSoftware,
            Version = version ?? ValidVersion
        };

    internal static IReadOnlyCollection<BowlerAddressDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => Create(
            id: new BowlerId(Ulid.BogusString(faker)),
            name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
            address: AddressDtoFactory.Bogus(1, faker).Single(),
            version: faker.Random.UInt(1, 100_000)))];
    }

    public static IReadOnlyCollection<BowlerAddressDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### `tests/Neba.TestFactory/Bowlers/BowlerAddressResponseFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

public static class BowlerAddressResponseFactory
{
    public const bool ValidCannotBeVerified = false;
    public const bool ValidIsNotSent = false;
    public const bool ValidCanRetrySend = false;
    public const bool ValidIsInSoftware = true;
    public const uint ValidVersion = 1234;

    // Defaults to a verified US address. For unverified or no address, null the fields with `with`.
    public static BowlerAddressResponse Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        string? usbcId = null,
        string? street = null,
        string? unit = null,
        string? city = null,
        string? region = null,
        Country? country = null,
        string? postalCode = null,
        double? latitude = null,
        double? longitude = null,
        bool? cannotBeVerified = null,
        SoftwareAddressStatus? softwareSendStatus = null,
        DateTimeOffset? softwareSendStatusAt = null,
        bool? isNotSent = null,
        bool? canRetrySend = null,
        bool? isInSoftware = null,
        uint? version = null)
        => new()
        {
            BowlerId = (bowlerId ?? Neba.Api.Features.Bowlers.Domain.BowlerId.New()).Value.ToString(),
            BowlerName = bowlerName ?? BowlerAddressListItemResponseFactory.ValidBowlerName,
            UsbcId = usbcId,
            Street = street ?? AddressFactory.ValidStreet,
            Unit = unit,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Latitude = latitude ?? AddressFactory.ValidCoordinates.Latitude,
            Longitude = longitude ?? AddressFactory.ValidCoordinates.Longitude,
            CannotBeVerified = cannotBeVerified ?? ValidCannotBeVerified,
            SoftwareSendStatus = softwareSendStatus?.Name,
            SoftwareSendStatusAt = softwareSendStatusAt
                ?? (softwareSendStatus is null ? null : BowlerFactory.ValidSoftwareAddressStatusAt),
            IsNotSent = isNotSent ?? ValidIsNotSent,
            CanRetrySend = canRetrySend ?? ValidCanRetrySend,
            IsInSoftware = isInSoftware ?? ValidIsInSoftware,
            Version = version ?? ValidVersion
        };
}
```

##### `tests/Neba.TestFactory/Bowlers/TypedAddressInputFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

public static class TypedAddressInputFactory
{
    public static TypedAddressInput Create(
        string? street = null,
        string? city = null,
        string? region = null,
        Country? country = null,
        string? postalCode = null)
        => new()
        {
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode
        };
}
```

##### `tests/Neba.TestFactory/Bowlers/SaveBowlerAddressInputFactory.cs` (new)

```csharp
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

namespace Neba.TestFactory.Bowlers;

public static class SaveBowlerAddressInputFactory
{
    public const uint ValidVersion = 1234;
    public const bool ValidCannotBeVerified = false;
    public const string ValidMatchToken = "valid-match-token";

    // Exactly one of token and typed: passing typed drops the default token.
    public static SaveBowlerAddressInput Create(
        uint? version = null,
        string? unit = null,
        bool? cannotBeVerified = null,
        string? matchToken = null,
        TypedAddressInput? typed = null)
        => new()
        {
            Version = version ?? ValidVersion,
            Unit = unit,
            CannotBeVerified = cannotBeVerified ?? ValidCannotBeVerified,
            MatchToken = matchToken ?? (typed is null ? ValidMatchToken : null),
            Typed = typed
        };
}
```

##### `tests/Neba.TestFactory/Bowlers/SaveBowlerAddressRequestFactory.cs` (new)

```csharp
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.TestFactory.Bowlers;

public static class SaveBowlerAddressRequestFactory
{
    public static SaveBowlerAddressRequest Create(
        BowlerId? bowlerId = null,
        SaveBowlerAddressInput? address = null)
        => new()
        {
            BowlerId = (bowlerId ?? Neba.Api.Features.Bowlers.Domain.BowlerId.New()).Value.ToString(),
            Address = address ?? SaveBowlerAddressInputFactory.Create()
        };
}
```

##### `tests/Neba.TestFactory/Bowlers/TypedBowlerAddressFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

internal static class TypedBowlerAddressFactory
{
    public static TypedBowlerAddress Create(
        string? street = null,
        string? city = null,
        string? region = null,
        Country? country = null,
        string? postalCode = null)
        => new()
        {
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            Country = country ?? Neba.Api.Contacts.Domain.Country.UnitedStates,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode
        };
}
```

##### `tests/Neba.TestFactory/Bowlers/SaveBowlerAddressCommandFactory.cs` (new)

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;

namespace Neba.TestFactory.Bowlers;

internal static class SaveBowlerAddressCommandFactory
{
    // The default token is a placeholder. Handler tests that unprotect for real must pass a protected one.
    public static SaveBowlerAddressCommand Create(
        BowlerId? bowlerId = null,
        uint? version = null,
        string? unit = null,
        bool? cannotBeVerified = null,
        string? matchToken = null,
        TypedBowlerAddress? typed = null)
        => new()
        {
            BowlerId = bowlerId ?? Neba.Api.Features.Bowlers.Domain.BowlerId.New(),
            Version = version ?? SaveBowlerAddressInputFactory.ValidVersion,
            Unit = unit,
            CannotBeVerified = cannotBeVerified ?? SaveBowlerAddressInputFactory.ValidCannotBeVerified,
            MatchToken = matchToken ?? (typed is null ? SaveBowlerAddressInputFactory.ValidMatchToken : null),
            Typed = typed
        };
}
```

##### `tests/Neba.TestFactory/Bowlers/ResendBowlerAddressCommandFactory.cs` (new)

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.ResendBowlerAddress;

namespace Neba.TestFactory.Bowlers;

internal static class ResendBowlerAddressCommandFactory
{
    public static ResendBowlerAddressCommand Create(BowlerId? bowlerId = null)
        => new() { BowlerId = bowlerId ?? BowlerId.New() };
}
```

##### `tests/Neba.TestFactory/Bowlers/ResendBowlerAddressRequestFactory.cs` (new)

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.ResendBowlerAddress;

namespace Neba.TestFactory.Bowlers;

internal static class ResendBowlerAddressRequestFactory
{
    public static ResendBowlerAddressRequest Create(BowlerId? bowlerId = null)
        => new() { BowlerId = (bowlerId ?? BowlerId.New()).Value.ToString() };
}
```

##### `tests/Neba.TestFactory/Bowlers/GetBowlerAddressQueryFactory.cs` (new)

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.GetBowlerAddress;

namespace Neba.TestFactory.Bowlers;

internal static class GetBowlerAddressQueryFactory
{
    public static GetBowlerAddressQuery Create(BowlerId? bowlerId = null)
        => new() { BowlerId = bowlerId ?? BowlerId.New() };
}
```

##### `tests/Neba.TestFactory/Bowlers/GetBowlerAddressRequestFactory.cs` (new)

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.GetBowlerAddress;

namespace Neba.TestFactory.Bowlers;

internal static class GetBowlerAddressRequestFactory
{
    public static GetBowlerAddressRequest Create(BowlerId? bowlerId = null)
        => new() { BowlerId = (bowlerId ?? BowlerId.New()).Value.ToString() };
}
```

##### `tests/Neba.TestFactory/Bowlers/ListBowlerAddressesQueryFactory.cs` (new)

```csharp
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;

namespace Neba.TestFactory.Bowlers;

internal static class ListBowlerAddressesQueryFactory
{
    public const int ValidPage = 1;
    public const int ValidPageSize = 25;

    public static ListBowlerAddressesQuery Create(
        BowlerAddressFilter? filter = null,
        string? search = null,
        int? page = null,
        int? pageSize = null)
        => new()
        {
            Filter = filter ?? BowlerAddressFilter.Unverified,
            Search = search,
            Page = page ?? ValidPage,
            PageSize = pageSize ?? ValidPageSize
        };
}
```

##### `tests/Neba.TestFactory/Bowlers/ListBowlerAddressesRequestFactory.cs` (new)

```csharp
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;

namespace Neba.TestFactory.Bowlers;

internal static class ListBowlerAddressesRequestFactory
{
    public static ListBowlerAddressesRequest Create(
        BowlerAddressFilter? filter = null,
        string? search = null,
        int? page = null,
        int? pageSize = null)
        => new()
        {
            Filter = (filter ?? BowlerAddressFilter.Unverified).Name,
            Search = search,
            Page = page ?? ListBowlerAddressesQueryFactory.ValidPage,
            PageSize = pageSize ?? ListBowlerAddressesQueryFactory.ValidPageSize
        };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/BowlingCenterRecordSummaryDtoFactory.cs` (new)

```csharp
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.BowlingCenters;

internal static class BowlingCenterRecordSummaryDtoFactory
{
    public static BowlingCenterRecordSummaryDto Create(
        string? certificationNumber = null,
        string? name = null,
        string? city = null,
        string? region = null,
        BowlingCenterStatus? status = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Name = name ?? BowlingCenterFactory.ValidName,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            Status = (status ?? BowlingCenterFactory.ValidStatus).Name
        };

    internal static IReadOnlyCollection<BowlingCenterRecordSummaryDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(index => Create(
            certificationNumber: (10_000 + index).ToString(System.Globalization.CultureInfo.InvariantCulture),
            name: faker.Company.CompanyName(),
            city: faker.Address.City(),
            region: faker.Address.StateAbbr(),
            status: faker.PickRandom(BowlingCenterStatus.List.ToArray())))];
    }

    public static IReadOnlyCollection<BowlingCenterRecordSummaryDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### `tests/Neba.TestFactory/BowlingCenters/BowlingCenterRecordSummaryResponseFactory.cs` (new)

```csharp
using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.BowlingCenters;

public static class BowlingCenterRecordSummaryResponseFactory
{
    public static BowlingCenterRecordSummaryResponse Create(
        string? certificationNumber = null,
        string? name = null,
        string? city = null,
        string? region = null,
        BowlingCenterStatus? status = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Name = name ?? BowlingCenterFactory.ValidName,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            Status = (status ?? BowlingCenterFactory.ValidStatus).Name
        };

    internal static IReadOnlyCollection<BowlingCenterRecordSummaryResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(index => Create(
            certificationNumber: (10_000 + index).ToString(System.Globalization.CultureInfo.InvariantCulture),
            name: faker.Company.CompanyName(),
            city: faker.Address.City(),
            region: faker.Address.StateAbbr(),
            status: faker.PickRandom(BowlingCenterStatus.List.ToArray())))];
    }

    public static IReadOnlyCollection<BowlingCenterRecordSummaryResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### `tests/Neba.TestFactory/BowlingCenters/BowlingCenterRecordLaneRangeDtoFactory.cs` (new)

```csharp
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

namespace Neba.TestFactory.BowlingCenters;

internal static class BowlingCenterRecordLaneRangeDtoFactory
{
    public static BowlingCenterRecordLaneRangeDto Create(int? startLane = null, int? endLane = null, PinFallType? pinFallType = null)
        => new()
        {
            StartLane = startLane ?? LaneRangeFactory.ValidStartLane,
            EndLane = endLane ?? LaneRangeFactory.ValidEndLane,
            PinFallType = (pinFallType ?? LaneRangeFactory.ValidPinFallType).Name
        };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/BowlingCenterRecordLaneRangeResponseFactory.cs` (new)

```csharp
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Features.BowlingCenters.Domain;

namespace Neba.TestFactory.BowlingCenters;

public static class BowlingCenterRecordLaneRangeResponseFactory
{
    public static BowlingCenterRecordLaneRangeResponse Create(int? startLane = null, int? endLane = null, PinFallType? pinFallType = null)
        => new()
        {
            StartLane = startLane ?? LaneRangeFactory.ValidStartLane,
            EndLane = endLane ?? LaneRangeFactory.ValidEndLane,
            PinFallType = (pinFallType ?? LaneRangeFactory.ValidPinFallType).Name
        };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/BowlingCenterRecordDtoFactory.cs` (new)

```csharp
using Neba.Api.Contacts;
using Neba.Api.Contacts.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.BowlingCenters;

internal static class BowlingCenterRecordDtoFactory
{
    public const uint ValidVersion = 1234;

    public static BowlingCenterRecordDto Create(
        string? certificationNumber = null,
        string? name = null,
        BowlingCenterStatus? status = null,
        AddressDto? address = null,
        IReadOnlyCollection<PhoneNumberDto>? phoneNumbers = null,
        string? emailAddress = null,
        string? website = null,
        IReadOnlyCollection<BowlingCenterRecordLaneRangeDto>? laneRanges = null,
        uint? version = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Name = name ?? BowlingCenterFactory.ValidName,
            Status = (status ?? BowlingCenterFactory.ValidStatus).Name,
            Address = address ?? AddressDtoFactory.Create(
                latitude: AddressFactory.ValidCoordinates.Latitude,
                longitude: AddressFactory.ValidCoordinates.Longitude),
            PhoneNumbers = phoneNumbers ?? [PhoneNumberDtoFactory.Create(type: PhoneNumberType.Work)],
            EmailAddress = emailAddress,
            Website = website,
            LaneRanges = laneRanges ?? [BowlingCenterRecordLaneRangeDtoFactory.Create()],
            Version = version ?? ValidVersion
        };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/BowlingCenterRecordResponseFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.Contact;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.BowlingCenters;

public static class BowlingCenterRecordResponseFactory
{
    public const uint ValidVersion = 1234;

    public static BowlingCenterRecordResponse Create(
        string? certificationNumber = null,
        string? name = null,
        BowlingCenterStatus? status = null,
        string? street = null,
        string? unit = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        double? latitude = null,
        double? longitude = null,
        IReadOnlyCollection<PhoneNumberResponse>? phoneNumbers = null,
        string? emailAddress = null,
        string? website = null,
        IReadOnlyCollection<BowlingCenterRecordLaneRangeResponse>? laneRanges = null,
        uint? version = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Name = name ?? BowlingCenterFactory.ValidName,
            Status = (status ?? BowlingCenterFactory.ValidStatus).Name,
            Street = street ?? AddressFactory.ValidStreet,
            Unit = unit,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            Country = Neba.Api.Contacts.Domain.Country.UnitedStates.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Latitude = latitude ?? AddressFactory.ValidCoordinates.Latitude,
            Longitude = longitude ?? AddressFactory.ValidCoordinates.Longitude,
            PhoneNumbers = phoneNumbers ?? [PhoneNumberResponseFactory.Create(type: PhoneNumberType.Work)],
            EmailAddress = emailAddress,
            Website = website,
            LaneRanges = laneRanges ?? [BowlingCenterRecordLaneRangeResponseFactory.Create()],
            Version = version ?? ValidVersion
        };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/SaveBowlingCenterAddressInputFactory.cs` (new)

```csharp
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

namespace Neba.TestFactory.BowlingCenters;

public static class SaveBowlingCenterAddressInputFactory
{
    public const uint ValidVersion = 1234;
    public const string ValidMatchToken = "valid-match-token";

    public static SaveBowlingCenterAddressInput Create(uint? version = null, string? matchToken = null, string? unit = null)
        => new()
        {
            Version = version ?? ValidVersion,
            MatchToken = matchToken ?? ValidMatchToken,
            Unit = unit
        };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/SaveBowlingCenterAddressRequestFactory.cs` (new)

```csharp
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

namespace Neba.TestFactory.BowlingCenters;

public static class SaveBowlingCenterAddressRequestFactory
{
    public static SaveBowlingCenterAddressRequest Create(
        string? certificationNumber = null,
        SaveBowlingCenterAddressInput? address = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Address = address ?? SaveBowlingCenterAddressInputFactory.Create()
        };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/SaveBowlingCenterAddressCommandFactory.cs` (new)

```csharp
using Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

namespace Neba.TestFactory.BowlingCenters;

internal static class SaveBowlingCenterAddressCommandFactory
{
    public static SaveBowlingCenterAddressCommand Create(
        string? certificationNumber = null,
        uint? version = null,
        string? matchToken = null,
        string? unit = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Version = version ?? SaveBowlingCenterAddressInputFactory.ValidVersion,
            MatchToken = matchToken ?? SaveBowlingCenterAddressInputFactory.ValidMatchToken,
            Unit = unit
        };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/ListBowlingCenterRecordsQueryFactory.cs` (new)

```csharp
using Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

namespace Neba.TestFactory.BowlingCenters;

internal static class ListBowlingCenterRecordsQueryFactory
{
    public const int ValidPage = 1;
    public const int ValidPageSize = 25;

    public static ListBowlingCenterRecordsQuery Create(string? search = null, int? page = null, int? pageSize = null)
        => new() { Search = search, Page = page ?? ValidPage, PageSize = pageSize ?? ValidPageSize };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/ListBowlingCenterRecordsRequestFactory.cs` (new)

```csharp
using Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

namespace Neba.TestFactory.BowlingCenters;

internal static class ListBowlingCenterRecordsRequestFactory
{
    public static ListBowlingCenterRecordsRequest Create(string? search = null, int? page = null, int? pageSize = null)
        => new()
        {
            Search = search,
            Page = page ?? ListBowlingCenterRecordsQueryFactory.ValidPage,
            PageSize = pageSize ?? ListBowlingCenterRecordsQueryFactory.ValidPageSize
        };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/GetBowlingCenterRecordQueryFactory.cs` (new)

```csharp
using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

namespace Neba.TestFactory.BowlingCenters;

internal static class GetBowlingCenterRecordQueryFactory
{
    public static GetBowlingCenterRecordQuery Create(string? certificationNumber = null)
        => new() { CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber };
}
```

##### `tests/Neba.TestFactory/BowlingCenters/GetBowlingCenterRecordRequestFactory.cs` (new)

```csharp
using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

namespace Neba.TestFactory.BowlingCenters;

internal static class GetBowlingCenterRecordRequestFactory
{
    public static GetBowlingCenterRecordRequest Create(string? certificationNumber = null)
        => new() { CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber };
}
```

##### `tests/Neba.TestFactory/Geography/AddressSearchFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Geography;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Geography;

internal static class AddressSearchFactory
{
    public static AddressSearch Create(
        string? street = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        Country? country = null)
        => new()
        {
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Country = country ?? Neba.Api.Contacts.Domain.Country.UnitedStates
        };
}
```

##### `tests/Neba.TestFactory/Geography/AddressMatchFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Geography;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Geography;

internal static class AddressMatchFactory
{
    public const string ValidFormattedAddress = "123 Main St, Hartford, CT 06103";
    public const string ValidConfidence = "High";
    public const string ValidMatchCode = "Good";
    public const string ValidType = "Address";

    public static AddressMatch Create(
        string? formattedAddress = null,
        string? street = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        Country? country = null,
        Coordinates? coordinates = null,
        string? confidence = null,
        IReadOnlyCollection<string>? matchCodes = null,
        string? type = null)
        => new()
        {
            FormattedAddress = formattedAddress ?? ValidFormattedAddress,
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            CountryCode = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            Coordinates = coordinates ?? AddressFactory.ValidCoordinates,
            Confidence = confidence ?? ValidConfidence,
            MatchCodes = matchCodes ?? [ValidMatchCode],
            Type = type ?? ValidType
        };

    internal static IReadOnlyCollection<AddressMatch> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var street = faker.Address.StreetAddress();
            var city = faker.Address.City();

            return Create(
                formattedAddress: $"{street}, {city}",
                street: street,
                city: city,
                postalCode: faker.Address.ZipCode("#####"),
                coordinates: Neba.Api.Geography.Coordinates.Create(faker.Address.Latitude(), faker.Address.Longitude()).Value,
                confidence: faker.PickRandom("High", "Medium", "Low"));
        })];
    }

    public static IReadOnlyCollection<AddressMatch> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### `tests/Neba.TestFactory/AddressLookups/LookUpAddressRequestFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.AddressLookups;

public static class LookUpAddressRequestFactory
{
    public static LookUpAddressRequest Create(
        string? street = null,
        string? unit = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        Country? country = null)
        => new()
        {
            Street = street ?? AddressFactory.ValidStreet,
            Unit = unit,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value
        };
}
```

##### `tests/Neba.TestFactory/AddressLookups/LookUpAddressQueryFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Features.AddressLookups.LookUpAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.AddressLookups;

internal static class LookUpAddressQueryFactory
{
    public static LookUpAddressQuery Create(
        string? street = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        Country? country = null)
        => new()
        {
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Country = country ?? Neba.Api.Contacts.Domain.Country.UnitedStates
        };
}
```

##### `tests/Neba.TestFactory/AddressLookups/AddressLookupMatchDtoFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Features.AddressLookups.LookUpAddress;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Geography;

namespace Neba.TestFactory.AddressLookups;

internal static class AddressLookupMatchDtoFactory
{
    public const string ValidMatchToken = "valid-match-token";

    // A partial match cannot be picked and carries no token.
    public static AddressLookupMatchDto Create(
        string? formattedAddress = null,
        string? street = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        Country? country = null,
        double? latitude = null,
        double? longitude = null,
        string? confidence = null,
        bool? isPartial = null,
        bool? canBeSelected = null,
        string? matchToken = null)
    {
        var selectable = canBeSelected ?? !(isPartial ?? false);

        return new()
        {
            FormattedAddress = formattedAddress ?? AddressMatchFactory.ValidFormattedAddress,
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            Latitude = latitude ?? AddressFactory.ValidCoordinates.Latitude,
            Longitude = longitude ?? AddressFactory.ValidCoordinates.Longitude,
            Confidence = confidence ?? AddressMatchFactory.ValidConfidence,
            IsPartial = isPartial ?? false,
            CanBeSelected = selectable,
            MatchToken = matchToken ?? (selectable ? ValidMatchToken : null)
        };
    }

    internal static IReadOnlyCollection<AddressLookupMatchDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var street = faker.Address.StreetAddress();
            var city = faker.Address.City();
            var isPartial = faker.Random.Bool(0.2f);

            return Create(
                formattedAddress: $"{street}, {city}",
                street: street,
                city: city,
                postalCode: faker.Address.ZipCode("#####"),
                latitude: faker.Address.Latitude(),
                longitude: faker.Address.Longitude(),
                confidence: faker.PickRandom("High", "Medium", "Low"),
                isPartial: isPartial,
                matchToken: isPartial ? null : faker.Random.AlphaNumeric(32));
        })];
    }

    public static IReadOnlyCollection<AddressLookupMatchDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### `tests/Neba.TestFactory/AddressLookups/AddressLookupDtoFactory.cs` (new)

```csharp
using Neba.Api.Features.AddressLookups.LookUpAddress;

namespace Neba.TestFactory.AddressLookups;

internal static class AddressLookupDtoFactory
{
    public static AddressLookupDto Create(IReadOnlyCollection<AddressLookupMatchDto>? matches = null)
        => new() { Matches = matches ?? [AddressLookupMatchDtoFactory.Create()] };
}
```

##### `tests/Neba.TestFactory/AddressLookups/AddressMatchResponseFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.AddressLookups;

public static class AddressMatchResponseFactory
{
    public const string ValidFormattedAddress = "123 Main St, Hartford, CT 06103";
    public const string ValidConfidence = "High";
    public const string ValidMatchToken = "valid-match-token";

    public static AddressMatchResponse Create(
        string? formattedAddress = null,
        string? street = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        Country? country = null,
        double? latitude = null,
        double? longitude = null,
        string? confidence = null,
        bool? isPartial = null,
        bool? canBeSelected = null,
        string? matchToken = null)
    {
        var selectable = canBeSelected ?? !(isPartial ?? false);

        return new()
        {
            FormattedAddress = formattedAddress ?? ValidFormattedAddress,
            Street = street ?? AddressFactory.ValidStreet,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            Latitude = latitude ?? AddressFactory.ValidCoordinates.Latitude,
            Longitude = longitude ?? AddressFactory.ValidCoordinates.Longitude,
            Confidence = confidence ?? ValidConfidence,
            IsPartial = isPartial ?? false,
            CanBeSelected = selectable,
            MatchToken = matchToken ?? (selectable ? ValidMatchToken : null)
        };
    }

    internal static IReadOnlyCollection<AddressMatchResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var street = faker.Address.StreetAddress();
            var city = faker.Address.City();
            var isPartial = faker.Random.Bool(0.2f);

            return Create(
                formattedAddress: $"{street}, {city}",
                street: street,
                city: city,
                postalCode: faker.Address.ZipCode("#####"),
                latitude: faker.Address.Latitude(),
                longitude: faker.Address.Longitude(),
                confidence: faker.PickRandom("High", "Medium", "Low"),
                isPartial: isPartial,
                matchToken: isPartial ? null : faker.Random.AlphaNumeric(32));
        })];
    }

    public static IReadOnlyCollection<AddressMatchResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### `tests/Neba.TestFactory/AddressLookups/LookUpAddressResponseFactory.cs` (new)

```csharp
using Neba.Api.Contracts.AddressLookups.LookUpAddress;

namespace Neba.TestFactory.AddressLookups;

public static class LookUpAddressResponseFactory
{
    public const bool ValidIsAvailable = true;

    public static LookUpAddressResponse Create(
        bool? isAvailable = null,
        string? unit = null,
        IReadOnlyCollection<AddressMatchResponse>? matches = null)
        => new()
        {
            IsAvailable = isAvailable ?? ValidIsAvailable,
            Unit = unit,
            Matches = matches ?? ((isAvailable ?? ValidIsAvailable) ? [AddressMatchResponseFactory.Create()] : [])
        };
}
```

##### `tests/Neba.TestFactory/Legacy/LegacyAddressWriteRowFactory.cs` (new)

```csharp
using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

internal static class LegacyAddressWriteRowFactory
{
    public const decimal ValidLatitude = 41.76370m;
    public const decimal ValidLongitude = -72.68510m;

    public static LegacyAddressWriteRow Create(
        string? street = null,
        string? city = null,
        string? state = null,
        string? zip = null,
        decimal? latitude = null,
        decimal? longitude = null)
        => new(
            Street: street ?? LegacyBowlerRowFactory.ValidStreet,
            City: city ?? LegacyBowlerRowFactory.ValidCity,
            State: state ?? LegacyBowlerRowFactory.ValidState,
            Zip: zip ?? LegacyBowlerRowFactory.ValidZip,
            Latitude: latitude ?? ValidLatitude,
            Longitude: longitude ?? ValidLongitude);
}
```

##### `tests/Neba.TestFactory/Legacy/LegacySoftwareAddressRowFactory.cs` (new)

```csharp
using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

internal static class LegacySoftwareAddressRowFactory
{
    public const bool ValidVerified = true;
    public const bool ValidDeceased = false;

    // For missing coordinates, use `with { Latitude = null, Longitude = null }`.
    public static LegacySoftwareAddressRow Create(
        string? street = null,
        string? city = null,
        string? state = null,
        string? zip = null,
        decimal? latitude = null,
        decimal? longitude = null,
        bool? verified = null,
        bool? deceased = null)
        => new(
            Street: street ?? LegacyBowlerRowFactory.ValidStreet,
            City: city ?? LegacyBowlerRowFactory.ValidCity,
            State: state ?? LegacyBowlerRowFactory.ValidState,
            Zip: zip ?? LegacyBowlerRowFactory.ValidZip,
            Latitude: latitude ?? LegacyAddressWriteRowFactory.ValidLatitude,
            Longitude: longitude ?? LegacyAddressWriteRowFactory.ValidLongitude,
            Verified: verified ?? ValidVerified,
            Deceased: deceased ?? ValidDeceased);
}
```

##### `tests/Neba.TestFactory/Infrastructure/StubHttpMessageHandler.cs` (new)

```csharp
using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace Neba.TestFactory.Infrastructure;

public sealed record RecordedHttpRequest(
    HttpMethod Method, Uri? Uri, IReadOnlyDictionary<string, string> Headers, string? Body);

// Records each request and answers from a script, one entry per request. An unscripted request throws; code under
// test may catch that, so assert Requests.Count too.
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly ConcurrentQueue<Func<CancellationToken, Task<HttpResponseMessage>>> _script = new();
    private readonly ConcurrentQueue<RecordedHttpRequest> _requests = new();

    public IReadOnlyList<RecordedHttpRequest> Requests => [.. _requests];

    public StubHttpMessageHandler Respond(HttpStatusCode statusCode, string? json = null)
    {
        _script.Enqueue(_ =>
        {
            var response = new HttpResponseMessage(statusCode);

            if (json is not null)
            {
                response.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            return Task.FromResult(response);
        });

        return this;
    }

    public StubHttpMessageHandler Throw(Exception exception)
    {
        _script.Enqueue(_ => Task.FromException<HttpResponseMessage>(exception));
        return this;
    }

    // Waits until the caller gives up.
    public StubHttpMessageHandler Hang()
    {
        _script.Enqueue(async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("A hung request ended without cancellation.");
        });

        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var headers = request.Headers
            .Concat(request.Content?.Headers.AsEnumerable() ?? [])
            .ToDictionary(header => header.Key, header => string.Join(",", header.Value), StringComparer.OrdinalIgnoreCase);
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

        _requests.Enqueue(new RecordedHttpRequest(request.Method, request.RequestUri, headers, body));

        return _script.TryDequeue(out var next)
            ? await next(cancellationToken)
            : throw new InvalidOperationException("No response was scripted for this request.");
    }
}
```

##### `tests/Neba.TestFactory/Infrastructure/ConflictInjectingInterceptor.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore.Diagnostics;

using Neba.Api.Features.Bowlers.Domain;

using Npgsql;

namespace Neba.TestFactory.Infrastructure;

// Changes a row from another connection just before the first N saves, so those saves lose the race on xmin.
// Attach only to the context under test: fixture.CreateDbContext(interceptor).
// The weekly job saves a chunk and then each row, so times: 2 hits the chunk and the first row attempt.
public sealed class ConflictInjectingInterceptor(Func<CancellationToken, Task> interfere, int times = 1)
    : SaveChangesInterceptor
{
    private int _remaining = times;

    public int Injected { get; private set; }

    public static ConflictInjectingInterceptor ForBowler(string connectionString, BowlerId bowlerId, int times = 1)
        => new(cancellationToken => TouchBowlerAsync(connectionString, bowlerId, cancellationToken), times);

    // Setting a column to itself still makes a new row version.
    public static async Task TouchBowlerAsync(string connectionString, BowlerId bowlerId, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "UPDATE app.bowlers SET last_name = last_name WHERE domain_id = @id", connection);
        command.Parameters.AddWithValue("id", bowlerId.Value.ToString());

        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            throw new InvalidOperationException("The bowler to change was not found.");
        }
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (_remaining > 0)
        {
            _remaining--;
            await interfere(cancellationToken);
            Injected++;
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
```

##### `tests/Neba.TestFactory/Infrastructure/LegacySqlServerFixture.cs` (edit)

```csharp
// Inside LegacySqlServerDatabase, after the Connection property:

    // Built from the container's string: an opened SqlConnection drops the password from its own.
    public string ConnectionString
        => new SqlConnectionStringBuilder(masterConnectionString) { InitialCatalog = databaseName }.ConnectionString;
```

##### `tests/Neba.TestFactory/Legacy/LegacySoftwareBowlersTable.cs` (new)

```csharp
using System.Diagnostics.CodeAnalysis;

using Microsoft.Data.SqlClient;

using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

// The slice of the Software's Bowlers table the write-back, grants and round-trip tests need: the weekly sync's
// columns plus the coordinates, the verified mark and a stand-in for the SSN.
internal static class LegacySoftwareBowlersTable
{
    public const string SsnColumn = "SSN";

    private const string CreateSql = """
        CREATE TABLE Bowlers (
            Id int PRIMARY KEY,
            FirstName nvarchar(100) NOT NULL,
            MiddleInitial nvarchar(10) NULL,
            LastName nvarchar(100) NOT NULL,
            Suffix nvarchar(10) NULL,
            Gender int NOT NULL,
            DateOfBirth datetime NULL,
            UsbcId nvarchar(20) NULL,
            SSN nvarchar(max) NULL,
            MailingAddress_Street nvarchar(50) NOT NULL DEFAULT '',
            MailingAddress_City nvarchar(50) NOT NULL DEFAULT '',
            MailingAddress_State nvarchar(2) NOT NULL DEFAULT '',
            MailingAddress_Zip nvarchar(9) NOT NULL DEFAULT '',
            MailingAddress_Latitude decimal(7, 5) NULL,
            MailingAddress_Longitude decimal(8, 5) NULL,
            MailingAddress_Verified bit NOT NULL DEFAULT 0,
            Email nvarchar(50) NOT NULL DEFAULT '',
            Deceased bit NOT NULL DEFAULT 0,
            Audit_UpdatedTimestamp datetime NOT NULL
        )
        """;

    private const string SetAddressSql = """
        UPDATE Bowlers SET
            MailingAddress_Street = @Street, MailingAddress_City = @City, MailingAddress_State = @State,
            MailingAddress_Zip = @Zip, MailingAddress_Latitude = @Latitude, MailingAddress_Longitude = @Longitude,
            MailingAddress_Verified = @Verified, Deceased = @Deceased, Audit_UpdatedTimestamp = @UpdatedAt
        WHERE Id = @Id
        """;

    private static readonly DateTime ValidUpdatedAt = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Unspecified);

    // Pass to LegacySqlServerFixture.GetOrCreateDatabaseAsync.
    public static async Task CreateAsync(SqlConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = CreateSql;
        await command.ExecuteNonQueryAsync();
    }

    // Defaults to an unverified row with no coordinates, holding the factory's default address.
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
            insert.Parameters.AddWithValue("@FirstName", LegacyBowlerRowFactory.ValidFirstName);
            insert.Parameters.AddWithValue("@LastName", LegacyBowlerRowFactory.ValidLastName);
            insert.Parameters.AddWithValue("@UpdatedAt", updatedAt ?? ValidUpdatedAt);
            await insert.ExecuteNonQueryAsync();
        }

        await SetAddressAsync(
            connection,
            id,
            address ?? LegacySoftwareAddressRowFactory.Create(verified: false) with { Latitude = null, Longitude = null },
            updatedAt);
    }

    // Stands in for a save in the Software.
    public static async Task SetAddressAsync(
        SqlConnection connection,
        int id,
        LegacySoftwareAddressRow address,
        DateTime? updatedAt = null,
        SqlTransaction? transaction = null)
    {
        await using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = SetAddressSql;
        update.Parameters.AddWithValue("@Id", id);
        update.Parameters.AddWithValue("@Street", address.Street);
        update.Parameters.AddWithValue("@City", address.City);
        update.Parameters.AddWithValue("@State", address.State);
        update.Parameters.AddWithValue("@Zip", address.Zip);
        update.Parameters.AddWithValue("@Latitude", address.Latitude.HasValue ? (object)address.Latitude.Value : DBNull.Value);
        update.Parameters.AddWithValue("@Longitude", address.Longitude.HasValue ? (object)address.Longitude.Value : DBNull.Value);
        update.Parameters.AddWithValue("@Verified", address.Verified);
        update.Parameters.AddWithValue("@Deceased", address.Deceased);
        update.Parameters.AddWithValue("@UpdatedAt", updatedAt ?? ValidUpdatedAt);
        await update.ExecuteNonQueryAsync();
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Built from a constant column list.")]
    public static async Task<LegacySoftwareAddressRow?> ReadAsync(SqlConnection connection, int id = LegacyBowlerRowFactory.ValidId)
    {
        await using var select = connection.CreateCommand();
        select.CommandText = $"SELECT {LegacySoftwareAddressRow.SelectColumns} FROM Bowlers WHERE Id = @Id";
        select.Parameters.AddWithValue("@Id", id);
        await using var reader = await select.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new LegacySoftwareAddressRow(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            await reader.IsDBNullAsync(4) ? null : reader.GetDecimal(4),
            await reader.IsDBNullAsync(5) ? null : reader.GetDecimal(5),
            reader.GetBoolean(6),
            reader.GetBoolean(7));
    }
}
```

##### `tests/Neba.TestFactory/Legacy/LegacySoftwareRowHold.cs` (new)

```csharp
using System.Globalization;

using Microsoft.Data.SqlClient;

using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

// For "the row changed between the job's read and its UPDATE". An update lock lets the job read but blocks its
// UPDATE; change the row, commit, and the UPDATE then matches nothing. Relies on READ_COMMITTED_SNAPSHOT being off,
// the container default.
internal sealed class LegacySoftwareRowHold : IAsyncDisposable
{
    private readonly SqlConnection _connection;
    private readonly SqlTransaction _transaction;
    private readonly int _id;
    private readonly int _sessionId;

    private LegacySoftwareRowHold(SqlConnection connection, SqlTransaction transaction, int id, int sessionId)
    {
        _connection = connection;
        _transaction = transaction;
        _id = id;
        _sessionId = sessionId;
    }

    public static async Task<LegacySoftwareRowHold> AcquireAsync(string connectionString, int id, CancellationToken ct)
    {
        var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT Id FROM Bowlers WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id; SELECT CAST(@@SPID AS int);";
        command.Parameters.AddWithValue("@Id", id);

        await using var reader = await command.ExecuteReaderAsync(ct);
        await reader.NextResultAsync(ct);
        await reader.ReadAsync(ct);

        return new LegacySoftwareRowHold(connection, transaction, id, reader.GetInt32(0));
    }

    // The observer must be an administrator connection, such as LegacySqlServerDatabase.Connection.
    public async Task WaitForBlockedWriterAsync(SqlConnection observer, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));

        while (true)
        {
            await using var command = observer.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id = @Session";
            command.Parameters.AddWithValue("@Session", _sessionId);

            if (Convert.ToInt32(await command.ExecuteScalarAsync(timeout.Token), CultureInfo.InvariantCulture) > 0)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), timeout.Token);
        }
    }

    public async Task ChangeAndReleaseAsync(LegacySoftwareAddressRow address, CancellationToken ct)
    {
        await LegacySoftwareBowlersTable.SetAddressAsync(_connection, _id, address, transaction: _transaction);
        await _transaction.CommitAsync(ct);
    }

    public async ValueTask DisposeAsync()
    {
        // Disposing an uncommitted transaction rolls it back.
        await _transaction.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
```

##### `tests/Neba.TestFactory/Legacy/LegacyRestrictedLogin.cs` (new)

```csharp
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

using Microsoft.Data.SqlClient;

using Neba.Api.Legacy;
using Neba.TestFactory.Infrastructure;

namespace Neba.TestFactory.Legacy;

// A login with exactly the grants in the script the product owner runs, read from that file so the two cannot
// drift. Logins are server-wide and Respawn leaves them, so each gets a unique name and is dropped on dispose.
internal sealed partial class LegacyRestrictedLogin : IAsyncDisposable
{
    private const string ScriptPath = "data-migration/v1.5.0- Software Write Grants.sql";

    private readonly LegacySqlServerDatabase _database;
    private readonly string _name;

    private LegacyRestrictedLogin(LegacySqlServerDatabase database, string name, string password)
    {
        _database = database;
        _name = name;
        Settings = new LegacySettings
        {
            ConnectionString = database.ConnectionString,
            WriteUsername = name,
            WritePassword = password
        };
    }

    // Give these to LegacyWriteConnectionFactory through Options.Create.
    public LegacySettings Settings { get; }

    // The Bowlers table must exist first.
    public static async Task<LegacyRestrictedLogin> CreateAsync(LegacySqlServerDatabase database, CancellationToken ct)
    {
        var name = $"web_write_{Guid.NewGuid():N}";
        // The semicolon and equals sign prove the connection string builder quotes the password.
        var password = $"Aa1!;={Guid.NewGuid():N}";
        var login = new LegacyRestrictedLogin(database, name, password);

        await login.ExecuteAsync(
            $"CREATE LOGIN [{name}] WITH PASSWORD = N'{password}', CHECK_POLICY = OFF; CREATE USER [{name}] FOR LOGIN [{name}];",
            ct);

        try
        {
            await login.ExecuteAsync(await ReadGrantsAsync(name, ct), ct);
        }
        catch
        {
            await login.DisposeAsync();
            throw;
        }

        return login;
    }

    public async Task<SqlConnection> OpenAsync(CancellationToken ct)
    {
        var connection = new SqlConnection(LegacyWriteConnectionFactory.BuildConnectionString(Settings));
        await connection.OpenAsync(ct);
        return connection;
    }

    public async ValueTask DisposeAsync()
    {
        // A pooled session would keep the login from being dropped.
        await using (var connection = new SqlConnection(LegacyWriteConnectionFactory.BuildConnectionString(Settings)))
        {
            SqlConnection.ClearPool(connection);
        }

        await ExecuteAsync($"DROP USER [{_name}]; DROP LOGIN [{_name}];", CancellationToken.None);
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Generated names and a script from the repository.")]
    private async Task ExecuteAsync(string sql, CancellationToken ct)
    {
        await using var command = _database.Connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(ct);
    }

    // Only the batch holding the grants: the script's user creation and checks are for a person to run.
    private static async Task<string> ReadGrantsAsync(string name, CancellationToken ct)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, ScriptPath)))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new FileNotFoundException("The grant script was not found above the test output folder.", ScriptPath);
        }

        var script = await File.ReadAllTextAsync(Path.Combine(directory.FullName, ScriptPath), ct);
        var grants = BatchSeparator().Split(script)
            .Single(batch => batch.Contains("GRANT SELECT", StringComparison.Ordinal));

        return grants.Replace("<write-user>", name, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex BatchSeparator();
}
```

##### `tests/Neba.Api.Tests/Architecture/BowlerContactExposureTests.cs` (edit)

```csharp
// 1. Add usings
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

// 2. Replace the class summary
/// <summary>
/// A bowler's email and deceased mark never leave the API. A bowler's address leaves it only through the
/// permission-protected staff address contracts listed here.
/// </summary>

// 3. Add inside the class, after ContactName()
    // Exact type and property pairs: a new property is refused until someone adds it here on purpose.
    // The deceased check ignores this list.
    private static readonly HashSet<(Type Type, string Property)> AllowedContactProperties =
    [
        (typeof(BowlerAddressListItemResponse), nameof(BowlerAddressListItemResponse.City)),
        (typeof(BowlerAddressCountsResponse), nameof(BowlerAddressCountsResponse.NoAddress)),
        (typeof(BowlerAddressResponse), nameof(BowlerAddressResponse.Street)),
        (typeof(BowlerAddressResponse), nameof(BowlerAddressResponse.City)),
        (typeof(BowlerAddressResponse), nameof(BowlerAddressResponse.PostalCode)),
        (typeof(SaveBowlerAddressRequest), nameof(SaveBowlerAddressRequest.Address))
    ];

// 4. In FindOffenders, replace the if condition
                if (DeceasedName().IsMatch(property.Name)
                    || (bowlerShaped
                        && (isContactType || ContactName().IsMatch(property.Name))
                        && !AllowedContactProperties.Contains((type, property.Name))))

// 5. Replace the two DisplayName values
    [Fact(DisplayName = "No contract type should carry a deceased mark, or a bowler's email or address outside the staff address contracts")]
    [Fact(DisplayName = "No endpoint response should carry a deceased mark, or a bowler's email or address outside the staff address contracts")]

// FindOffenders_ShouldReportOffenders is unchanged (still 4 offenders).
```

##### `tests/Neba.Api.Tests/Security/Infrastructure/SecurityRoleSeederTests.cs` (edit)

```csharp
// 1. SetupOtherRolesAlreadySynced
// Webmaster list: replace the last line
                Permissions.ViewBackgroundJobsDashboard, Permissions.RefreshDocument,
                Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses, Permissions.ViewBowlingCenters, Permissions.VerifyBowlingCenterAddress]);
// Manager list: replace "Permissions.ManageFinale]);" with
Permissions.ManageFinale, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses, Permissions.ViewBowlingCenters, Permissions.VerifyBowlingCenterAddress]);
// Tournament Director list: replace "Permissions.ManageFinale]);" with
Permissions.ManageFinale, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses]);

// 2. SeedAsync_ShouldCreateWebmasterRoleAndAddExpectedClaims_WhenRoleDoesNotExist: expectedPermissions ends
            Permissions.RefreshDocument,
            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses,
            Permissions.ViewBowlingCenters,
            Permissions.VerifyBowlingCenterAddress
// DisplayName: replace "ViewBackgroundJobsDashboard, and RefreshDocument permission claims" with
//   "ViewBackgroundJobsDashboard, RefreshDocument, ViewBowlerAddresses, VerifyBowlerAddresses, ViewBowlingCenters, and VerifyBowlingCenterAddress permission claims"

// 3. SeedAsync_ShouldCreateManagerRoleAndAddExpectedClaims_WhenRoleDoesNotExist (expectedPermissions)
//    and SeedAsync_ShouldRemoveStalePermissionClaim_WhenClaimIsNotInManagerPermissionsList (existingClaims): both arrays end
            Permissions.ManageFinale,
            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses,
            Permissions.ViewBowlingCenters,
            Permissions.VerifyBowlingCenterAddress
// Create test DisplayName: replace "ManagePayouts, and ManageFinale permission claims" with
//   "ManagePayouts, ManageFinale, ViewBowlerAddresses, VerifyBowlerAddresses, ViewBowlingCenters, and VerifyBowlingCenterAddress permission claims"

// 4. SeedAsync_ShouldCreateTournamentDirectorRoleAndAddExpectedClaims_WhenRoleDoesNotExist: expectedPermissions ends
            Permissions.ManageFinale,
            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses
// DisplayName: replace "MakeStageOfficial, and ManageFinale permission claims" with
//   "MakeStageOfficial, ManageFinale, ViewBowlerAddresses, and VerifyBowlerAddresses permission claims"

// 5. SeedAsync_ShouldRemoveStalePermissionClaim_WhenClaimIsNotInTournamentDirectorPermissionsList: existingClaims line
        var existingClaims = new[] { Permissions.CreateTournament, Permissions.EditTournament, Permissions.EditTournamentLogo, Permissions.ManageTournamentSponsors, Permissions.ManageTournamentStatus, Permissions.MakeStageOfficial, Permissions.ManageFinale, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses }
```

##### `tests/Neba.Api.Tests/Legacy/LegacyConfigurationTests.cs` (edit)

```csharp
// 1. AddLegacy_ShouldBindLegacySettings_FromConfiguration: replace the dictionary and add two assertions
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Legacy:ApiKey"] = "config-api-key",
            ["Legacy:ConnectionString"] = "data source=test;initial catalog=neba",
            ["Legacy:SsnPassphrase"] = "config-passphrase",
            ["Legacy:WriteUsername"] = "config-writer",
            ["Legacy:WritePassword"] = "config-write-password"
        });
        // ...
        settings.WriteUsername.ShouldBe("config-writer");
        settings.WritePassword.ShouldBe("config-write-password");

// 2. AddLegacy_ShouldRequireSsnPassphrase_OutsideDevelopment: replace the AddInMemoryCollection line
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Legacy:SsnPassphrase"] = passphrase,
            // Present in every case, so only the passphrase decides the result.
            ["Legacy:WriteUsername"] = "writer",
            ["Legacy:WritePassword"] = "write-password"
        });

// 3. AddLegacy_ShouldUseEmptyDefaults_WhenSectionIsAbsent (does not break; add)
        settings.WriteUsername.ShouldBe(string.Empty);
        settings.WritePassword.ShouldBe(string.Empty);
```

##### `tests/Neba.Api.Tests/Features/Tournaments/GetTournament/GetTournamentQueryTests.cs` (edit)

```csharp
// Replace Cache_Tags_ShouldContainExactly3Tags with:
    [Fact(DisplayName = "Cache tags should contain exactly 4 tags")]
    public void Cache_Tags_ShouldContainExactly4Tags()
    {
        // Arrange

        // Act
        var query = new GetTournamentQuery { Id = TournamentId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true };

        // Assert
        query.Cache.Tags.Count.ShouldBe(4);
        query.Cache.Tags.ShouldContain("neba:bowling-centers");
    }
```

##### `tests/Neba.Api.Tests/Features/Tournaments/ListTournamentsInSeason/ListTournamentsInSeasonQueryTests.cs` (edit)

```csharp
// Nothing breaks: this file has no tag count. Add, so the new tag is pinned:
    [Fact(DisplayName = "Cache tags should contain the bowling centers tag")]
    public void Cache_Tags_ShouldContainBowlingCentersTag()
    {
        // Arrange

        // Act
        var query = new ListTournamentsInSeasonQuery { SeasonId = SeasonId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true };

        // Assert
        query.Cache.Tags.ShouldContain("neba:bowling-centers");
    }
```

##### Test list additions

```text
- `Features/Bowlers/Domain/NameTests.cs` (U): `ToListName` gives "Last, First" and "Last, First, Suffix"; legal first name, no nickname or middle name.
- `Features/BowlingCenters/Domain/BowlingCenterTests.cs` and `Features/BowlingCenters/SaveBowlingCenterAddress/...CommandHandlerTests.cs` (U, I): a Canadian match gives `BowlingCenter.Address.MustBeInUnitedStates` (422), with or without coordinates, and the address does not change.
- `Contacts/AddressRegionsTests.cs` (new, U): `IsCountry` and `IsRegionOf` for US and CA; a state under CA and a province under US refused; null and unknown values refused.
- `Neba.Website.Tests/Services/ApiServicesConfigurationTests.cs` (U): with service-default resilience also registered and `StubHttpMessageHandler` as primary handler, a failed POST or PUT through the bowlers, centers and lookup clients is sent once and a failed GET retries (no stacked handler); lookup attempt 15 s and total 20 s; the documents client keeps its own timeouts; the bearer token handler still runs.
```

##### Test support code: not checked

```text
- Nothing compiled or run; no file changed. Analyzer results (CA2000, CA2100, CA5394, Dapper and Sonar rules) on all drafts.
- Software column types were checked on 2026-12-02 against `nebamgmt-v3/Data/NEBA.Data/NEBADataModel.edmx.sql`: street and city `nvarchar(50)`, state `nvarchar(2)`, ZIP `nvarchar(9)`, all `NOT NULL`; verified `bit NOT NULL`; latitude `decimal(7,5) NULL`; longitude `decimal(8,5) NULL`; `SSN nvarchar(max) NULL`; `Deceased bit NOT NULL`. The production database itself was not read.
- The grant batch is cut out of the script by its "GRANT SELECT" text; the script's user creation and check queries are never exercised.
- `LegacySoftwareRowHold` (U lock blocks the UPDATE but not the read, `sys.dm_exec_requests` visibility, READ_COMMITTED_SNAPSHOT off) is from memory.
- `ConflictInjectingInterceptor` SQL assumes `app.bowlers.domain_id` compares with a text parameter and `last_name` is the column name (both seen in config or the audit snapshot, not run).
- `BowlerFactory`: relies on the drafted domain methods. A refused combination is silent; `softwarePreviousAddressText` equal to `legacyAddressText` leaves the previous text null.
- The BowlerContactExposureTests allow list comes from applying the two regexes to the drafted contracts by eye. Region, Country, Unit and coordinates do not match them; TypedAddressInput and SaveBowlerAddressInput report nothing.
- Response factories build a new bowler ID each call; snapshot tests must pass an ID or use `Bogus(count, seed)`. Factories without `Bogus` are deterministic except for IDs.
- No factory for `BowlerAddressSendRequested` or the empty `GetBowlerAddressCountsQuery`.
- `AuditClassificationInventoryTests` snapshot: accept the received file after review; not hand-written here.
- The escaping tests in the main list should target `LikePattern` (`Database/LikePatternTests.cs`) as the database draft notes.
- The `PerformContext` setup for `JobAttemptTests` and the real authorization host are not drafted.
```

## Phase 2: UI

All pages go in `src/Neba.Website.Server`. This is the functional breakdown; paths are relative to the repository root.

### Functional draft

#### Module registration

| Module | Group | Route | Icon | Permission |
|---|---|---|---|---|
| Addresses | Bowlers | `/management/bowlers/addresses` | `home_pin` | `Bowlers.ViewAddresses` |
| Bowling Centers | none | `/management/bowling-centers` (record: `/management/bowling-centers/{CertificationNumber}`) | `domain` | `BowlingCenters.ViewCenters` |

- `/management/bowlers` alone is owned by no module, so it is refused.
- `ManagementModule.Group` becomes optional. Its consumers:
  - `ManagementModule` (remove `required`, fix the doc comment).
  - `ManagementSidebar`: a null group renders no heading and an `<hr>` before it. Style it in the scoped CSS. Draw the line even when Home is all that precedes it.
  - `ManagementModuleCatalogTests`: the completeness test requires a group.
  - `ManagementSidebarTests`.
  - `ManagementModuleFactory`: `group ?? ValidGroup` cannot express "no group", so it needs a separate way.
- `ManagementGroups`: only `Bowlers` remains.
- `ManagementModuleCatalog.Registered` lists Addresses, then Bowling Centers. Catalog order is sidebar order.
- Policies: no new website-only policy. The lock uses each module's permission policy. Each page declares the same policy from a constant. Actions use `VerifyAddresses` or `VerifyAddress`. The `CanLookUpAddresses` policy is the API's.
- Home: one `IWaitingWorkSource` for Addresses, registered scoped. It reads the counts endpoint once and returns two lines:
  - "bowler address is not verified" / "bowler addresses are not verified", to `?filter=unverified`.
  - "address could not be sent to the software" / "addresses could not be sent to the software", to `?filter=notSent`.
  - It passes the cancellation token on. Zero lines hide as today. Centers have no source.

#### Deleting the samples

- Delete `src/Neba.Website.Server/Management/Samples/` (seven files).
- `ManagementModuleCatalog`: drop the `using` and the environment switch.
- `ManagementPortalConfiguration`: drop the `using` and the Development block, and register the real source always. `AddManagementPortal` then needs no environment for modules. Callers: `Program.cs`, `ManagementPortalPipelineTests`, `ManagementPortalPolicyTests`. Check whether anything else in the method uses the parameter before removing it.
- No Development-only behaviour remains in the portal's module list or Home. Test sign-in endpoints are separate and stay.
- `.github/workflows/sonarcloud.yml`: remove the comment (line 68) and both `Management/Samples` entries (lines 81 and 82).
- `tests/Neba.Website.Tests/Management/SampleExclusionTests.cs`: delete.
- `ManagementModuleCatalogTests`: delete "sample modules should exist in Development only". Replace with "the two real modules are registered with these routes, groups, icons and permissions".
- `ManagementPortalLockTests`: delete "sample pages refused outside Development". `DevelopmentCatalog` becomes the real catalog.
- `tests/e2e/ManagementPortal.spec.ts`, rewrite on real pages:

| Sample behaviour | Replacement |
|---|---|
| Two permissions, one module visible or both | `Bowlers.ViewAddresses` and `BowlingCenters.ViewCenters`; also assert the dividing line and no second heading |
| Home opens a filtered list; zero line hidden | Addresses lines, with mocked counts |
| Login return URL, skip link, refused pages, drawer | The two real routes |
| View but not act | View permission only on either page |
| Blocked button | Save on the address page through `BlockableButton` |

- `tests/e2e/docs-screenshots/management-portal.spec.ts`: new sign-in permissions and texts. `sample-nothing-waiting` and `sample-cannot-check` user IDs go. Force those states through the mock API with `useMockLock`.
- `docs/help/management-portal.md`: retake all seven images in `docs/help/images/management-portal/`. Replace the sample wording ("12 addresses need verification").
- Docs: `docs/architecture/management-portal.md` (remove "The sample modules"; say a module may have no group); `docs/policies/can-access-management-portal.md` (sample sentence); check the `CanAccessManagementPortal` row in `docs/policies/README.md`. Leave `docs/plans/management-portal.md` as history.

#### Bowler addresses page

**Components** (`Management/Bowlers/Addresses/`)
- Page: URL, API calls, list, counts, selected bowler, dirty state, guard.
- Bowler list: filter drop-down with counts, search, rows, pager.
- Bowler panel, keyed by bowler: heading, status pill, current address, send note, form or view-only facts. It gets data by parameter and raises look up, save, skip, retry and dirty changed.
- Shared address fields and match list (see Shared pieces).

**Address bar**
- `?filter=` (default `unverified`), `?page=`, `?bowler={id}`. The search term stays out, since names would reach request logs.
- An unknown filter falls back to `unverified`. A page past the end goes to the last page.
- With no `bowler`, open the first row and write it with `replace`.
- Rows are links with `aria-current`, not the mockup's `aria-pressed` buttons.

**List**
- 25 rows. Name, USBC ID when present (lighter italic span, not `<em>`, no visible prefix), city and region or "No city".
- Only Not sent rows carry a reason, from `SoftwareSendStatus`.
- Filter labels show counts; "All" too. If counts fail, show labels without numbers. Counts ignore the search. The header line always gives the unverified count.
- Search is debounced in C# with a cancel token, following `Tournaments/Detail/EligibleBowlers.razor` (delay as a parameter so tests can set 0). It resets to page 1. Each new list load cancels the last, and a "Cancelled" result from our own token is ignored.
- Search and paging keep the open bowler. A filter change opens the first row of the new filter.
- Empty: "No bowlers match." With no search on Unverified or Not sent, say nothing is waiting. The panel then says to pick a bowler, unless the address names one.

**Panel states**

| State | Shows |
|---|---|
| Loading | Skeleton |
| Not found (404, includes deceased) | "This bowler is no longer here"; reload list |
| Load failed | Alert with Try again |
| Before lookup | Fields, primary Look up |
| Matches | Radio list with confidence; Keep what I typed; Skip; Save blocked until a choice, reason beside it |
| Partial or not selectable | Disabled radio, reason in its label text |
| None | "No matches. Check the spelling and look up again."; Keep what I typed |
| Unavailable (`isAvailable: false` or failed call) | Alert; Keep what I typed; no checkbox. Look up is the retry |
| Lookup 400/422 | The API's reason; no choices |
| Keep typed picked after a lookup that ran | "Can't be verified" checkbox |
| Failed send | Note with date and time; Try again only when `CanRetrySend` and the person may verify |
| Pending past cutoff (`IsNotSent`) | "Not sent. The send did not run."; Try again |
| Pending, recent | "Waiting to be sent to the software." |
| Too long | "Street and unit, or city, is too long for the software." (the city counts too) |
| Changed in the software | "The address there changed first. If the next sync does not bring it here, fix it in the software." |
| Outside the US | "Addresses outside the US are not sent to the software." |
| Not in the software (US) | "This bowler is not in the software, so the address is not sent." |
| View only | Status, send note without actions or advice, facts list |
| No address | "None on file", blank fields, country US; any partial data prefilled |
| Conflict (409 on save or resend) | Message, reload bowler, clear matches and dirty state |

**Form rules**
- Country change swaps the region list (states or provinces, both from the reference data API) and clears the region.
- Required markers: mark street, city, country, state or province and ZIP or postal code, since Save of typed text needs them. Check each action's own needs in code: Look up needs street, state or province, and city or postal code.
- Editing street, city, country, region or ZIP after a lookup clears matches, choice and checkbox. Editing the unit does not, and the unit goes with Save.
- A bowler already marked can't be verified shows the box ticked when Keep what I typed is chosen. Otherwise saving would silently clear the mark.
- On a verified address with unchanged text, hide the checkbox (the API answers 422) and say Keep what I typed changes nothing.
- A bad or expired match token (422) shows the reason, clears matches and asks for a new lookup.
- A save that fails without an answer: say it may or may not have saved, and offer reload. Saves, resends and lookups are not retried.
- Unit warning: warn only when the typed street has a unit marker (apt, unit, `#`, suite, bldg, lot) that the picked match's street lacks. Match markers as whole words, ignoring case and punctuation. It is worked out when a match is picked, shown under the Unit field and announced. No automatic split. The typed unit stays in the Unit field (the lookup echoes it and never sends it to the map).

**After actions**
- Save: toast, reload list and counts, open the row now at the same position (or the next one if the saved bowler stays, as under All or Verified). If the page empties, load the right page. At the end of the filter, say so.
- Skip: next row, then next page; wrap to the start at the end, as the mockup does.
- Try again (resend): stay on the bowler, reload it, the list and counts.

**Dirty tracking**
- Dirty means: a field differs from what was loaded, or a match or Keep what I typed is chosen, or the checkbox changed. A lookup alone is not dirty.
- Each loaded bowler gets a new `EditContext`; unsubscribe the old one. Radios and the checkbox call `MarkDirty()`.
- `DirtyFormGuard` needs two changes for this page:
  - **Bug:** after one confirmed leave it sets `_allowNextNavigation` and never clears it, because it relies on disposal. Moving between bowlers keeps the same page, so the guard would stay off. Replace the flag with the confirmed target: let navigations to that target pass, and forget it as soon as the handler sees a different one. One confirmed navigation can call the handler more than once, as the code comment says, and the existing test for that stays unchanged. Write the failing test first.
  - It prompts on every navigation. Add an optional "this navigation keeps the form" test so paging and search (same `bowler`) pass without a prompt.
- Switching bowler, changing filter, the sidebar and refresh all prompt when dirty. Title "Discard unsaved changes?".
- **Skip** prompts only when the person edited field text. A picked match, Keep what I typed or the checkbox alone is dropped without a prompt, so the page must let that Skip navigation past the guard.
- Clear dirty, and let it render, before navigating after a save.

**Keystrokes**
- No key filtering, auto-advance or formatting, so no `.razor.js` is needed. No `@onkeydown`.
- Fields bind on change. Enter submits the form, and submit means Look up, never Save.

**Accessibility**
- Labels on search and filter ("Show"). Matches in a fieldset with a legend.
- Lookup results announced through a polite live region ("2 possible matches"); unavailable uses `role="alert"`; send notes use `role="status"`.
- Move focus to the panel heading after the person picks a bowler, saves or skips; not on first load or while searching. `FocusAsync` is fine here.
- Look up and Try again show a busy state and ignore a second click.
- USBC ID gets hidden text "USBC ID" for screen readers. Nothing extra shows on screen.

**Phone** (at 900px and below)
- List stacks above the panel with a capped scrolling height, fields full width, as the mockup shows. Picking a row scrolls and focuses the panel. This is not a table, so `neba-data-table` does not apply.

**Prerender and circuit**
- `prerender: false`.
- Cancel list, panel and lookup calls on switch and dispose, so a late lookup never lands on another bowler.
- Permissions come from the cookie at connect time; the API is the gate.
- Match tokens and addresses live only in circuit memory. A reconnect failure loses typed input; accepted.

#### Bowling Centers

**Grid**
- `neba-table neba-data-table`. Columns name, city, state, status; name links to the record. Status badges Open, Closed, Uncertified; closed rows are marked by badge text, not colour alone.
- Phone: four columns, so `neba-data-table` applies, but its convention puts a short ID in a 3rem column 1. Override `--neba-data-table-first-col` on this table so Name gets the width; Status moves into the tapped detail. Add a small "Closed" tag beside the name so it shows on phones. Check an open row, as the CSS comment asks.
- `?page=` in the address, 25 rows, search debounced and kept out of the address (same as bowlers). Empty and failed states.

**Record page** (facts beside the work, `detail-1.html`)
- Header: center name, help, "Back to Bowling Centers" link.
- Facts: certification number (blank when it starts with `x`, any case of the value as sent), status, phones (`PhoneNumberFormatter`), email, website (link only for http/https, as `BowlingCenterMappingExtensions` does).
- Work: address (`PostalCodeFormatter`), coordinates, lane ranges (a three-column table, so no phone class).
- Check address opens the form in place, prefilled. Country fixed to US and not shown. Look up, pick, Save, Cancel. No Keep what I typed, no checkbox, no Skip.
- Save blocked through `BlockableButton` until a match is picked.
- None: "No matches". Only partial: say a center needs a full match. Unavailable: "Lookup isn't available right now", try again only.
- 409 reloads and closes matches. 422 shows the reason. Success: toast, reload, close the form.
- View only: no Check address.
- 404: "Bowling center not found" with the back link.
- `DirtyFormGuard` on field edits and a picked match; Cancel with changes asks first. This form closes without navigating, so Cancel needs its own confirm (`ConfirmActionModal`). If the guard keeps its flag after a leave, the fix above covers this page too.

#### Shared pieces

- Extract: an address form model plus address fields component (street, unit, city, country optional, region, ZIP); a match list (fieldset, radios, confidence, disabled reason, optional extra choice as child content); a small `ManagementPager` (Previous, "1–25 of 312", Next, with the caller building the link). `Components/Pagination.razor` only writes `?page=N`, drops the filter, and would draw over 40 page links.
- Keep in place: send notes, view-only facts, status pill, search box. No generic "lookup workflow" component.

#### API calls, titles, help, authorization

- All calls go through `ApiExecutor` with API names `Bowlers`, `BowlingCenters`, `AddressLookups`. Resend (202) and saves (204) use the non-generic overload.
- Map errors: `Conflict` reloads; `Validation` shows the description; `NotFound` shows not found; `Failure` shows fixed wording, never `Description`, which can be a raw exception message.
- This phase also needs the `ApiServicesConfiguration` changes listed under Phase 1: register `IAddressLookupsApi`, replace the stacked resilience handlers, no retries of unsafe calls, and a test with the documents client.
- Privacy check before build: `ApiException` can hold a response body with addresses, and `ExceptionRedactor` strips headers only. For these three clients' paths, `ExceptionRedactor` also clears content, except 4xx problem-details bodies: `ApiExecutor` reads those to build `Validation` and `Conflict` reasons, and the API's messages never repeat an address. A 2xx body that fails to parse, and a 5xx body, are cleared. The public `/bowling-centers` route must not match. No address goes into a log, toast title or URL.
- Loading: skeletons, following the delay and minimum-time rules in `docs/architecture/blazor.md`.
- Send times (`SoftwareSendStatusAt`) show date and time in the person's own time zone through `IClientTimeZoneService.ToLocalAsync`.

| Page | Route | `PageTitle` | Render mode | `DirtyFormGuard` | Policy |
|---|---|---|---|---|---|
| Addresses | `/management/bowlers/addresses` | `Bowler Addresses - BowlNEBA` | InteractiveServer, no prerender | Yes | `Bowlers.ViewAddresses` |
| Bowling Centers | `/management/bowling-centers` | `Bowling Centers - BowlNEBA` | same | No | `BowlingCenters.ViewCenters` |
| Center record | `/management/bowling-centers/{CertificationNumber}` | `{Name} - BowlNEBA` (`Bowling Center - BowlNEBA` until loaded) | same | Yes | `BowlingCenters.ViewCenters` |

- Each page has `@attribute [Authorize(Policy = ...)]` (a constant per module), which `ManagementPortalLockTests` requires, and takes the layout from `Management/_Imports.razor`.
- Help: `ManagementPageHeader` `HelpDocName`. New `docs/help/verify-bowler-address.md` and `docs/help/verify-bowling-center-address.md` (the second serves grid and record), each with a screenshot spec under `tests/e2e/docs-screenshots/`, made-up data only, permissions and policy links named. Update `management-portal.md`. No help text names the write login. Embedding is by glob.

#### API addition: Canadian provinces

- A provinces list beside the states list: `GET /reference-data/canadian-provinces`, anonymous like `/reference-data/us-states`, built from the `CanadianProvince` SmartEnum. Follow `src/Neba.Api/ReferenceData/ListUsStates/` (endpoint, summary, query, handler, DTO), the cache descriptor in `CacheDescriptors.cs`, `IReferenceDataApi`, and the website's `ReferenceDataService`. Tests follow the states ones; the e2e mock gets the route.

#### Tests (UI)

Groups below are sized like commits; the commit plan sets the final order. Playwright and screenshot specs land with their page. New page, panel and component names are placeholders until the code draft.

Traits: bUnit and API unit tests are `[UnitTest]`. Website components use `Website.<Area>.<Name>`. Paths are under `tests/Neba.Website.Tests/` unless shown.

##### Group 1: API, Canadian provinces (`tests/Neba.Api.Tests/ReferenceData/ListCanadianProvinces/`, Component `ReferenceData`)
- `ListCanadianProvincesQueryHandlerTests`: returns all 13; maps name and postal code.
- `ListCanadianProvincesQueryTests`: expiry 30 days; key; tags contain `neba:reference-data` and `neba`; exactly 2 tags.
- `ListCanadianProvincesEndpointTests`: anonymous GET at `/reference-data/canadian-provinces`; Verify snapshot of mapped result; empty collection.
- Website `ReferenceData/ReferenceDataServiceTests.cs` (new; none exists): provinces returned and cached, second call does not hit the API; error returned and not cached; states and provinces use separate cache keys.
- Mock: add `/reference-data/canadian-provinces`.

##### Group 2: website API client and privacy (`Services/ApiServicesConfigurationTests.cs`)
- Phase 1 already lists the retry, timeout, documents-client and bearer-handler tests. Not repeated.
- `AddApiServices` resolves `IBowlersApi`, `IBowlingCentersApi`, `IAddressLookupsApi` with the base URL (extend the resolve test).
- Redactor, theory over bowler, center and lookup paths: content cleared for a 2xx body that fails to parse, and for 5xx.
- Redactor: a 4xx problem-details body is kept; another client's content is kept (documents path, and the public `/bowling-centers` route, which shares a prefix with the record routes).
- Through the real Refit client, `StubHttpMessageHandler` and `ApiExecutor`: 422 on a bowler save is still `Validation` with the reason; 409 on a center save is still `Conflict` with the reason.
- Same pipeline, `FakeLogger<ApiExecutor>`: a response carrying a made-up street leaves it out of the message, exception text and `ErrorOr` description.
- `ApiExecutorTests`: no new tests. The plan changes no mapping, and 404, 409, 422, 5xx, exceptions and both overloads are covered. Page tests below pin what each page does with each error type.

##### Group 3: `DirtyFormGuard` (`Components/DirtyFormGuardTests.cs`)
- **Write first, must fail today:** after one confirmed leave on the same instance, a later navigation to another target while dirty prompts again.
- Re-fire for the confirmed target still does not prompt (existing test, unchanged).
- After a confirmed leave, a navigation to a different target forgets the confirmed one.
- Cancel, then navigate again: prompts.
- "Keeps the form" test returns true while dirty: navigates with no prompt; returns false: prompts; not supplied: prompts as today (existing).
- Passing a kept navigation does not switch the guard off for the next one.

##### Group 4: optional group and sidebar
- `Layout/ManagementSidebarTests`: module with no group has no `h2` and an `hr` before its link; line drawn when only Home precedes it; no `hr` or heading for an ungrouped module the person may not open; grouped then ungrouped gives one heading, one line, links in catalog order.
- `Management/ManagementModuleCatalogTests`: completeness test stops requiring a group; `Owns` and `VisibleTo` need nothing new.

##### Group 5: shared pieces
- Address fields: street, unit, city, region, ZIP bound with labels; required markers on street, city, country, state or province, ZIP; unit unmarked.
- Address fields: country shown or hidden; changing country swaps the region list and clears region; labels switch state/province and ZIP/postal code.
- Address fields: change callback tells a unit edit from other edits; values bind on change.
- Match list: fieldset and legend; one radio per match with confidence; partial or not selectable is disabled with the reason in its label; picking raises the match; extra-choice content renders and can be picked.
- `ManagementPager`: "1–25 of 312"; last partial page; Previous absent or disabled on first, Next on last; links come from the caller's builder; empty total.
- Address form model: only if it holds logic (prefill from response, changed-from-loaded, lookup-needs check, to `TypedAddressInput` and lookup request).
- Unit warning (theory, wherever the rule lives): warns for apt, unit, `#`, suite, bldg, lot in typed street and missing from the match; ignores case and punctuation; whole words only ("Lotus", "Unity"); no warning when the match has it or the street has none.

##### Group 6: Addresses page (`Management/Bowlers/Addresses/`), module and Home source
Registration:
- Catalog: Addresses registered with group Bowlers, route, `home_pin`, `ViewAddresses`; `/management/bowlers` has no owner.
- Lock: the page declares the module policy (existing reflection test covers it); `/management/bowlers` is refused (add a theory row).
- Waiting-work source: calls counts once and returns two lines with `?filter=unverified` and `?filter=notSent`; singular and plural wording; zero counts passed through as zero lines; API error becomes an error; cancellation token reaches the call; owner is the Addresses module.
- `ManagementPortalPolicyTests`: `AddManagementPortal` registers the source, scoped.

List and address bar:
- Default and unknown filter load `unverified`; `?filter=` and `?page=` reach the API; page past end goes to last page.
- No `?bowler=` opens first row and writes it with replace; `?bowler=` opens that bowler even when not on the page.
- Row shows name, USBC ID with hidden "USBC ID" text and no `em`, city and region, "No city", no ID span when none.
- Not sent rows show a reason per `SoftwareSendStatus` (theory, including Pending past cutoff); other rows none.
- Rows are links; only the open one has `aria-current`; links keep filter and page.
- Filter labels carry counts including All; counts failure gives plain labels; header gives unverified count; counts unchanged by search.
- Search: debounced (delay 0), resets to page 1, keeps the open bowler, term never in the URL; newer search cancels the older and its late or "Cancelled" result is ignored.
- Paging keeps the open bowler; filter change opens the first row of the new filter.
- Empty: "No bowlers match."; unsearched Unverified and Not sent say nothing is waiting; panel says pick a bowler unless the URL names one.
- List load failure: fixed wording, retry, no `Description` text.
- Loading skeleton, with delay and minimum time per `docs/architecture/blazor.md`.

Panel states:
- Loading skeleton; 404 "This bowler is no longer here" and list reload; other failure gives alert with Try again that reloads.
- No address: "None on file", blank fields, country US; partial data prefilled.
- Before lookup: primary Look up; Look up sends the fields; busy and a second click sends nothing.
- Lookup needs street, region, and city or postal code (theory).
- Matches: radios, confidence, Keep what I typed, Skip; Save blocked with reason until a choice; polite live region "2 possible matches" (and singular).
- Partial only and mixed: disabled radio cannot enable Save.
- No matches: text and Keep what I typed.
- Unavailable, theory `isAvailable: false` and failed call: `role=alert`, Keep what I typed, no checkbox, Look up retries.
- Lookup 400/422: API reason, no choices.
- "Can't be verified": shown only for Keep typed after a lookup that ran; ticked for an already marked bowler; hidden on a verified unchanged address, with the "changes nothing" text.
- Send note theory, one row per state in the plan's table, with `role=status`: Failed (date, time), Pending past cutoff, recent Pending, TooLong, ChangedInSoftware, outside US, US not in software, none.
- Send time converted through `IClientTimeZoneService` (strict mock).
- Try again only when `CanRetrySend` and may verify.
- View only: status, facts list, no form, no Look up or Save, send note without actions or advice.
- With verify permission the form shows (pair of the above).

Form rules:
- Editing street, city, country, region or ZIP after lookup clears matches, choice and checkbox (theory); editing unit keeps them.
- Country change loads that country's regions; a region list failure is shown and can be retried.
- Unit warning appears under Unit on pick, is announced, clears on another pick; Unit value untouched.
- Enter (form submit) runs Look up and never Save.

Save, skip, resend:
- Save with match sends token, version, unit, no typed fields; Keep typed sends typed fields and the mark, no token.
- Save busy ignores a second click.
- After save: toast with no address in it; list and counts reloaded; opens same position; opens next when the saved row stays; empty page loads the right page; end of filter says so.
- Save clears dirty before navigating (no prompt).
- 409: message, bowler reloaded, matches and dirty cleared.
- 422 token: reason, matches cleared, asks for new lookup. 404 on save: not found state.
- `Failure` on save: "may or may not have saved" and reload; never `Description`; one call only.
- Skip: next row; next page; wraps to start.
- Resend: calls once, stays on bowler, reloads bowler, list, counts; 409 shows message and reloads; failure fixed wording; busy ignores second click.

Dirty, focus, cancellation:
- Not dirty after load or lookup alone; dirty after field edit, match pick, Keep typed, checkbox (theory); reverting a field clears it.
- Dirty: row click, filter change and outside navigation prompt, title "Discard unsaved changes?"; Stay keeps input; Leave moves.
- Dirty: paging and search with same bowler do not prompt.
- Skip: prompts when field text edited; not for pick, Keep typed or checkbox alone.
- New bowler starts clean; edits still tracked on the second bowler (new `EditContext`).
- Focus to panel heading after row pick, save, skip; not on first load or search (`JSInterop` focus verification).
- Switching bowler cancels the lookup token; a late lookup result never shows on the new bowler; dispose cancels list, panel and lookup calls.
- Expired session needs nothing new (covered in `ApiExecutorTests`).

Page metadata: title `Bowler Addresses - BowlNEBA`; InteractiveServer with prerender off; labels on search and "Show"; `HelpDocName` set.

##### Group 7: Bowling Centers grid (`Management/BowlingCenters/`) and module
- Catalog: registered second, no group, route, `domain`, `ViewCenters`; owns the record route.
- Classes `neba-table neba-data-table`; columns name, city, state, status; name links to record.
- Status badge text for Open, Closed, Uncertified (theory); closed row has the "Closed" tag by the name.
- `?page=` read and sent with size 25; pager keeps it; page past end goes to last.
- Search debounced, resets page, not in URL, cancels the earlier call.
- Skeleton; empty; failure with retry and fixed wording.
- Title `Bowling Centers - BowlNEBA`; no guard; help.

##### Group 8: Center record page
- Title `Bowling Center - BowlNEBA` before load, `{Name} - BowlNEBA` after; back link; help.
- Facts: status, formatted phones, email; certification number blank for `x...` and `X...`, shown otherwise.
- Website: link for http and https; plain text or nothing for other schemes and bad values (theory).
- Formatted address, coordinates, lane range table without `neba-data-table`; missing optional values.
- 404 "Bowling center not found" with back link; load failure with retry; skeleton.
- View only: no Check address. With `VerifyAddress`: button opens prefilled form; no country field; lookup sends US.
- Look up, matches, Save blocked (through `BlockableButton`, with reason) until a pick; no Keep typed, checkbox or Skip.
- None: "No matches"; only partial: full match needed; unavailable: message, retry only; 400/422 reason.
- Edit after lookup clears matches and pick; unit edit does not; unit warning.
- Save sends token, version, unit; success toast, reload, form closed; busy ignores second click.
- 409 reloads and closes matches; 422 reason; 404 not found; failure fixed wording, may or may not have saved.
- Guard prompts on field edit or pick, not on lookup alone; Cancel with changes opens `ConfirmActionModal` (confirm closes, cancel keeps); Cancel without changes closes; reopen is clean and prefilled.
- Dispose cancels load and lookup.

##### Group 9: delete samples; portal tests
- `ManagementModuleCatalogTests`: delete the sample theory; add "the two real modules are registered with these routes, groups, icons and permissions" (exact list, in order).
- `ManagementPortalLockTests`: delete the sample refusal test; `DevelopmentCatalog` becomes the real catalog.
- `ManagementPortalPolicyTests` and `ManagementPortalPipelineTests`: new `AddManagementPortal` signature; sign in with `Bowlers.ViewAddresses`; add policy row that `ViewCenters` alone passes.
- Delete `SampleExclusionTests.cs` with the `sonarcloud.yml` lines.

##### Existing tests that break
| File (under `tests/`) | Why |
|---|---|
| `Neba.Website.Tests/Management/ManagementModuleCatalogTests.cs` | Sample theory (lines 108-129); completeness test requires a group; `For(environment)` if its signature changes |
| `Neba.Website.Tests/Management/ManagementPortalLockTests.cs` | Sample refusal test fails on `routes.ShouldNotBeEmpty()`; `DevelopmentCatalog` uses `For(...)` |
| `Neba.Website.Tests/Management/ManagementPortalPolicyTests.cs` | "A person with one module's permission should pass" uses `GetUsers` on the default catalog; helper passes an environment |
| `Neba.Website.Tests/Management/ManagementPortalPipelineTests.cs` | "Home should open for a person with one module" signs in `System.GetUsers` and would get 403; two header rows still pass but no longer test what they name; line 54 signature |
| `Neba.Website.Tests/Management/SampleExclusionTests.cs` | Delete |
| `e2e/ManagementPortal.spec.ts` | Sample routes, permissions and texts |
| `e2e/docs-screenshots/management-portal.spec.ts` | Same, plus both `sample-*` user IDs |

Not expected to break (read or grepped): `ManagementSidebarTests` and `ManagementHomeTests` (own factory modules, literal group names), `RoutesTests` and `ManagementLayoutTests` (empty catalog), `NavMenuTests` and `AccountMenuTests` (set policies directly). `PermissionOverridesSectionTests` counts `Permissions.List` and is listed under Phase 1.

##### Playwright

`ManagementPortal.spec.ts` rewrite:
- Entry (wide and phone link, no link without module), login return URL with Cancel, Back to BowlNEBA, Back button after sign-out, skip link, title and robots: same tests on real routes and permissions.
- One permission shows Home and that module only; both show the dividing line and exactly one heading.
- Refusals: no module at `/management`, the addresses route, a center record, an unknown address; other module at the other route and `/management/bowlers`.
- Link to a page whose permission was just lost shows no-access and drops the link.
- View only on each page: data shown, no action.
- Blocked Save on the address page is focusable, described, does nothing, then works after a pick.
- Drawer tests on real routes.

`ManagementPortalHome.spec.ts` (new, `useMockLock('bowler-address-counts')`): Home lines open the filtered list; a zero line is hidden; nothing waiting; counts 400 gives "Could not check Addresses" and Try again recovers.

`BowlerAddresses.spec.ts` (new):
- Opens first row and writes `?bowler=`; filter change; search keeps term out of URL; pager keeps filter.
- Look up, pick, Save: sent body checked by `last-request`; next row opens.
- Keep typed with "Can't be verified": sent body.
- Unsaved changes (sidebar, list row, plain link, Back, reload, paging and search, leaving twice) are in `AddressUnsavedChanges.spec.ts`, given in full under Test support code.
- No matches, unavailable, partial (chosen by street keyword).
- Save 409 and 422 are in `AddressSaveRefusals.spec.ts`, given in full under Test support code.
- Failed send: Try again leads to waiting note.
- Country switch to Canada lists provinces.
- Keyboard only: Enter looks up; focus lands on panel heading after pick.
- Phone: list above panel, picking a row scrolls and focuses panel, no sideways scroll.

`BowlingCenterRecords.spec.ts` (new):
- Grid to record and back; search; page in URL.
- Phone: name has width, "Closed" tag visible, tapping a row shows status; check an open row.
- Check address, pick, Save: body checked, new address shown.
- Partial only, unavailable, 409.
- Cancel with changes confirms. (The sidebar prompt and the 409 are in the two specs given in full.)
- 404 record.

Docs screenshots: new `docs-screenshots/verify-bowler-address.spec.ts` and `verify-bowling-center-address.spec.ts` (made-up data); rework `management-portal.spec.ts` (seven images; nothing-waiting and could-not-check forced through the mock under `useMockLock`; blocked button on the address page).

##### `tests/e2e/mock-api/mock-api-server.ts`
- Add the four permissions to `ALL_PERMISSION_VALUES`; all four to `MOCK_ROLES` Admin, Webmaster, Manager; the two bowler ones to Tournament Director (as in Phase 1).
- GET: `/bowlers/addresses` (honors filter, search, page, pageSize; more than 25 unverified rows), `/bowlers/addresses/counts`, `/bowlers/{id}/address`, `/bowling-centers/records` (same query handling), `/bowling-centers/records/{cert}`, canadian provinces. Unknown ID gives 404. Public `/bowling-centers` stays as is.
- Writes: `PUT /bowlers/{id}/address` (204), `POST /bowlers/{id}/address/software-sends` (202), `PUT /bowling-centers/{cert}/address` (204), `POST /address-lookups`. All honor `sendMockOverrideErrorIfSet` and record the body.
- Counts override: a new `/__mock/bowler-addresses/counts` set and reset (`/__mock/fail` cannot return zeros). Use a 400 for the failure case.

Avoiding shared mutable data (`__test/login` gives the mock no caller identity, so isolate by data):
- Bowler IDs and certification numbers that a spec writes get a copy per project. Use a helper that keeps three digits, as `perProjectAdvancementSeriesId` does.
- The two lists and the default counts never change. A save or resend changes only that record's own GET. The "saved row stays, open next" path then works; removal from a filtered list stays in bUnit.
- Lookup outcome is picked by a keyword in the typed street, with no override. Save errors are picked by dedicated conflict, bad-token and 404 records. No `/__mock/fail` or `/__mock/delay` on shared paths outside a locked file.
- `last-request` keys: path includes the owned ID; lookups key as `POST /address-lookups:{street}` with a per-project street.
- Only the counts spec and the portal docs spec change counts. Any other spec that asserts counts must take the same lock.

##### Factories and helpers beyond Phase 1's list
- `ReferenceData/CanadianProvinceResponseFactory`, `CanadianProvinceDtoFactory` (names follow the new types).
- `ManagementModuleFactory`: add `CreateWithoutGroup(...)`; consider `ValidGroup = "Bowlers"`.
- Factories for the UI address form model, and any view model Phase 2 adds.
- `PaginationResponse<T>`: no factory found; the Phase 1 item factories plus a small page builder in the host will do.
- Website test hosts (in `Neba.Website.Tests`, like `SeriesDetailHost`): `BowlerAddressesHost` (strict APIs, reference data, time zone, toast, auth, debounce 0), `CenterRecordHost`; a helper for `StubApiResponse` problem-details 404, 409, 422.
- E2E: `perProjectBowlerId` and certification-number helper; fixtures for each send status, view data, partial-only and closed or `x...` centers.

#### Checks to make early

- Settled in commit 19: `NavigationLock` does not catch clicks on links, or Back (see "Confirmed while building"). Query-only navigation keeps the page and updates its query parameters.
- The guard bug was found by reading `Components/DirtyFormGuard.razor`; it has not been reproduced.
- Whether Refit exception content reaches logs or traces.
- Phone behaviour of the `neba-data-table` first-column width override.
- That the redactor runs before `ApiExecutor` reads the content (taken from Refit's XML docs, not a run).
- Whether user, role or permission screenshots change now that there are four more permissions.
- Any test that walks all cache descriptors, endpoints or help docs, once the new ones exist.

### API addition code: Canadian provinces

#### `src/Neba.Api/ReferenceData/ListCanadianProvinces/CanadianProvinceDto.cs` (new)

```csharp
namespace Neba.Api.ReferenceData.ListCanadianProvinces;

/// <summary>
/// Represents a single Canadian province or territory as a display name / postal-code pair.
/// </summary>
public sealed record CanadianProvinceDto
{
    /// <summary>
    /// The province's full display name (e.g. "Ontario").
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// The province's postal abbreviation (e.g. "ON").
    /// </summary>
    public required string Code { get; init; }
}
```

#### `src/Neba.Api/ReferenceData/ListCanadianProvinces/ListCanadianProvincesQuery.cs` (new)

```csharp
using Neba.Api.Caching;
using Neba.Api.Messaging;

namespace Neba.Api.ReferenceData.ListCanadianProvinces;

internal sealed record ListCanadianProvincesQuery
    : ICachedQuery<IReadOnlyCollection<CanadianProvinceDto>>
{
    public CacheDescriptor Cache => CacheDescriptors.ReferenceData.CanadianProvinces;

    public TimeSpan Expiry => TimeSpan.FromDays(30);
}
```

#### `src/Neba.Api/ReferenceData/ListCanadianProvinces/ListCanadianProvincesQueryHandler.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.ReferenceData.ListCanadianProvinces;

internal sealed class ListCanadianProvincesQueryHandler
    : IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>>
{
    public Task<IReadOnlyCollection<CanadianProvinceDto>> HandleAsync(
        ListCanadianProvincesQuery query, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyCollection<CanadianProvinceDto>>(
            [.. CanadianProvince.List.Select(province => new CanadianProvinceDto { Name = province.Name, Code = province.Value })]);
}
```

#### `src/Neba.Api/ReferenceData/ListCanadianProvinces/ListCanadianProvincesEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.ReferenceData;
using Neba.Api.Messaging;

namespace Neba.Api.ReferenceData.ListCanadianProvinces;

internal sealed class ListCanadianProvincesEndpoint(
    IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>> queryHandler)
    : EndpointWithoutRequest<CollectionResponse<CanadianProvinceResponse>>
{
    private readonly IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>> _queryHandler = queryHandler;

    public override void Configure()
    {
        Get("canadian-provinces");
        Group<ReferenceDataEndpointGroup>();

        Options(options => options
            .WithVersionSet("ReferenceData")
            .MapToApiVersion(new ApiVersion(1, 0)));

        AllowAnonymous();

        Description(description => description
            .WithName("ListCanadianProvinces")
            .WithTags("Public")
            .Produces<CollectionResponse<CanadianProvinceResponse>>(StatusCodes.Status200OK));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await _queryHandler.HandleAsync(new ListCanadianProvincesQuery(), ct);

        var response = new CollectionResponse<CanadianProvinceResponse>
        {
            Items = [.. result
                .Select(province => new CanadianProvinceResponse { Name = province.Name, Code = province.Code })],
        };

        await Send.OkAsync(response, ct);
    }
}
```

#### `src/Neba.Api/ReferenceData/ListCanadianProvinces/ListCanadianProvincesSummary.cs` (new)

```csharp
using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.ReferenceData;

namespace Neba.Api.ReferenceData.ListCanadianProvinces;

internal sealed class ListCanadianProvincesSummary
    : Summary<ListCanadianProvincesEndpoint>
{
    public ListCanadianProvincesSummary()
    {
        Summary = "Lists all Canadian provinces.";
        Description = "Retrieves the full list of Canadian provinces and territories, for populating province dropdowns.";

        Response(200, "The list of Canadian provinces and territories.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<CanadianProvinceResponse>
            {
                Items =
                [
                    new CanadianProvinceResponse { Name = "Ontario", Code = "ON" }
                ],
            });
    }
}
```

#### `src/Neba.Api/Caching/CacheDescriptors.cs` (edit)

```csharp
    public static class ReferenceData
    {
        // ... UsStates

        /// <summary>
        /// Returns a cache descriptor for the list of Canadian provinces, with a key and tags that allow for efficient caching and invalidation of reference data.
        /// </summary>
        public static CacheDescriptor CanadianProvinces
            => new()
            {
                Key = "neba:reference-data:canadian-provinces:list",
                Tags = ["neba", "neba:reference-data"]
            };

        // ... PhoneNumberTypes
    }
```

#### `src/Neba.Api.Contracts/ReferenceData/CanadianProvinceResponse.cs` (new)

```csharp
namespace Neba.Api.Contracts.ReferenceData;

/// <summary>
/// Represents a single Canadian province or territory as a display name / postal-code pair, for populating province dropdowns.
/// </summary>
public sealed record CanadianProvinceResponse
{
    /// <summary>
    /// The province's full display name (e.g. "Ontario").
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// The province's postal abbreviation (e.g. "ON").
    /// </summary>
    public required string Code { get; init; }
}
```

#### `src/Neba.Api.Contracts/ReferenceData/IReferenceDataApi.cs` (edit)

```csharp
    // ... after ListUsStatesAsync

    /// <summary>
    /// Lists all Canadian provinces and territories.
    /// </summary>
    /// <param name="cancellationToken">
    /// A token to cancel the operation.
    /// </param>
    /// <returns>
    /// A collection of Canadian provinces and territories.
    /// </returns>
    [Get("/reference-data/canadian-provinces")]
    Task<IApiResponse<CollectionResponse<CanadianProvinceResponse>>> ListCanadianProvincesAsync(CancellationToken cancellationToken = default);
```

#### `tests/Neba.TestFactory/ReferenceData/CanadianProvinceDtoFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.ReferenceData.ListCanadianProvinces;

namespace Neba.TestFactory.ReferenceData;

public static class CanadianProvinceDtoFactory
{
    public static CanadianProvinceDto Create(
        string? name = null,
        string? code = null)
        => new()
        {
            Name = name ?? CanadianProvince.Ontario.Name,
            Code = code ?? CanadianProvince.Ontario.Value
        };

    public static IReadOnlyCollection<CanadianProvinceDto> CreateAll()
        => [.. CanadianProvince.List.Select(province => new CanadianProvinceDto { Name = province.Name, Code = province.Value })];
}
```

#### `tests/Neba.TestFactory/ReferenceData/CanadianProvinceResponseFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.ReferenceData;

namespace Neba.TestFactory.ReferenceData;

public static class CanadianProvinceResponseFactory
{
    public static CanadianProvinceResponse Create(
        string? name = null,
        string? code = null)
        => new()
        {
            Name = name ?? CanadianProvince.Ontario.Name,
            Code = code ?? CanadianProvince.Ontario.Value
        };

    public static IReadOnlyCollection<CanadianProvinceResponse> CreateAll()
        => [.. CanadianProvince.List.Select(province => new CanadianProvinceResponse { Name = province.Name, Code = province.Value })];
}
```

#### `tests/Neba.Api.Tests/ReferenceData/ListCanadianProvinces/ListCanadianProvincesQueryHandlerTests.cs` (new)

```csharp
using Neba.Api.ReferenceData.ListCanadianProvinces;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.ReferenceData.ListCanadianProvinces;

[UnitTest]
[Component("ReferenceData")]
public sealed class ListCanadianProvincesQueryHandlerTests
{
    [Fact(DisplayName = "HandleAsync should return all 13 Canadian provinces and territories")]
    public async Task HandleAsync_ShouldReturnAll13Provinces()
    {
        // Arrange
        var handler = new ListCanadianProvincesQueryHandler();

        // Act
        var result = await handler.HandleAsync(new ListCanadianProvincesQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.Count.ShouldBe(13);
    }

    [Fact(DisplayName = "HandleAsync should map name and postal code correctly")]
    public async Task HandleAsync_ShouldMapNameAndCode_Correctly()
    {
        // Arrange
        var handler = new ListCanadianProvincesQueryHandler();

        // Act
        var result = await handler.HandleAsync(new ListCanadianProvincesQuery(), TestContext.Current.CancellationToken);

        // Assert
        var ontario = result.Single(province => province.Code == "ON");
        ontario.Name.ShouldBe("Ontario");
    }
}
```

#### `tests/Neba.Api.Tests/ReferenceData/ListCanadianProvinces/ListCanadianProvincesQueryTests.cs` (new)

```csharp
using Neba.Api.ReferenceData.ListCanadianProvinces;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.ReferenceData.ListCanadianProvinces;

[UnitTest]
[Component("ReferenceData")]
public sealed class ListCanadianProvincesQueryTests
{
    [Fact(DisplayName = "Expiry should be 30 days")]
    public void Expiry_ShouldBe30Days()
    {
        // Arrange & Act
        var query = new ListCanadianProvincesQuery();

        // Assert
        query.Expiry.ShouldBe(TimeSpan.FromDays(30));
    }

    [Fact(DisplayName = "Cache key should be neba:reference-data:canadian-provinces:list")]
    public void Cache_Key_ShouldBeExpectedValue()
    {
        // Arrange & Act
        var query = new ListCanadianProvincesQuery();

        // Assert
        query.Cache.Key.ShouldBe("neba:reference-data:canadian-provinces:list");
    }

    [Fact(DisplayName = "Cache tags should contain neba:reference-data")]
    public void Cache_Tags_ShouldContainCategoryTag()
    {
        // Arrange & Act
        var query = new ListCanadianProvincesQuery();

        // Assert
        query.Cache.Tags.ShouldContain("neba:reference-data");
    }

    [Fact(DisplayName = "Cache tags should contain neba")]
    public void Cache_Tags_ShouldContainNebaTag()
    {
        // Arrange & Act
        var query = new ListCanadianProvincesQuery();

        // Assert
        query.Cache.Tags.ShouldContain("neba");
    }

    [Fact(DisplayName = "Cache tags should contain exactly 2 tags")]
    public void Cache_Tags_ShouldContainExactly2Tags()
    {
        // Arrange & Act
        var query = new ListCanadianProvincesQuery();

        // Assert
        query.Cache.Tags.Count.ShouldBe(2);
    }
}
```

#### `tests/Neba.Api.Tests/ReferenceData/ListCanadianProvinces/ListCanadianProvincesEndpointTests.cs` (new)

```csharp
using FastEndpoints;

using Neba.Api.Messaging;
using Neba.Api.ReferenceData.ListCanadianProvinces;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.ReferenceData;

namespace Neba.Api.Tests.ReferenceData.ListCanadianProvinces;

[UnitTest]
[Component("ReferenceData")]
public sealed class ListCanadianProvincesEndpointTests
{
    [Fact(DisplayName = "HandleAsync should return OK with mapped provinces when query succeeds")]
    public async Task HandleAsync_ShouldReturnOkWithMappedProvinces_WhenQuerySucceeds()
    {
        // Arrange
        IReadOnlyCollection<CanadianProvinceDto> dtos =
        [
            CanadianProvinceDtoFactory.Create(name: "Ontario", code: "ON"),
            CanadianProvinceDtoFactory.Create(name: "Quebec", code: "QC")
        ];

        var cancellationToken = TestContext.Current.CancellationToken;

        var queryHandlerMock = new Mock<IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>>>(MockBehavior.Strict);
        queryHandlerMock
            .Setup(handler => handler.HandleAsync(
                It.IsAny<ListCanadianProvincesQuery>(),
                cancellationToken))
            .ReturnsAsync(dtos);

        var endpoint = Factory.Create<ListCanadianProvincesEndpoint>(queryHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(cancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "Configure should register anonymous GET route at /reference-data/canadian-provinces")]
    public void Configure_ShouldRegisterAnonymousGetRoute_AtExpectedPath()
    {
        // Arrange
        var queryHandlerMock = new Mock<IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>>>(MockBehavior.Strict);

        // Act
        var endpoint = Factory.Create<ListCanadianProvincesEndpoint>(queryHandlerMock.Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain(route => route.Contains("canadian-provinces"), "should be under the /reference-data group");
        endpoint.Definition.AnonymousVerbs.ShouldNotBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should return OK with empty collection when no provinces are returned")]
    public async Task HandleAsync_ShouldReturnOkWithEmptyCollection_WhenNoProvincesReturned()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var queryHandlerMock = new Mock<IQueryHandler<ListCanadianProvincesQuery, IReadOnlyCollection<CanadianProvinceDto>>>(MockBehavior.Strict);
        queryHandlerMock
            .Setup(handler => handler.HandleAsync(
                It.IsAny<ListCanadianProvincesQuery>(),
                cancellationToken))
            .ReturnsAsync([]);

        var endpoint = Factory.Create<ListCanadianProvincesEndpoint>(queryHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(cancellationToken);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        endpoint.Response.ShouldNotBeNull();
        endpoint.Response.TotalItems.ShouldBe(0);
        endpoint.Response.Items.ShouldBeEmpty();
    }
}
```

#### Provinces: notes

- Nothing built or run. The list has 13 entries (10 provinces, 3 territories); "Quebec" has no accent, as in the enum. The API keeps the enum's order; the website sorts by name.
- The factories mirror `UsStateResponseFactory` (`Create`, `CreateAll`) with no `Bogus` method, since the values are a fixed list.

### UI code

New files are given in full; edits show the changed members. Where this code and the functional draft differ on a name, a signature or markup, the code is current. Nothing here has been compiled or run.

#### A. Shared styles and components


##### `src/Neba.Website.Server/wwwroot/neba_theme.css` (edit, append)
These classes are used by two or more components, so they go here (`docs/architecture/blazor.md`, "Stylesheets").

```css
/* ==========================================================================
   Management Portal address pages (#295)
   ========================================================================== */
.mgmt-sheet { background: var(--neba-surface); border: 1px solid var(--neba-border); border-radius: var(--neba-radius-lg); }
.mgmt-pad { padding: 1rem 1.125rem; }
.mgmt-muted { color: var(--neba-text-muted); }
.mgmt-small { font-size: 0.8125rem; }

.mgmt-pill { display: inline-flex; gap: 0.375rem; align-items: center; padding: 0.3125rem 0.5625rem; border-radius: 99px; font: 600 0.78125rem/1 var(--neba-font-base); white-space: nowrap; background: #eceff4; color: #3f4857; }
.mgmt-pill::before { content: ""; width: 7px; height: 7px; border-radius: 50%; background: currentColor; }
.mgmt-pill-good { background: #e3f4e8; color: #15803d; }
.mgmt-pill-warn { background: #fdf0dd; color: #b45309; }

.mgmt-usbc { color: var(--neba-text-muted); font-size: 0.8125rem; font-style: italic; font-weight: 400; font-variant-numeric: tabular-nums; }

.mgmt-note { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; justify-content: space-between; margin: 0 0 1rem; padding: 0.625rem 0.875rem; border: 1px solid var(--neba-border); border-left-width: 4px; border-radius: var(--neba-radius); font-size: 0.875rem; }
.mgmt-note-warn { border-color: #e8c488; border-left-color: #b45309; background: #fffaf1; color: #1f2937; }
.mgmt-note-bad { border-color: #eab4b4; border-left-color: #b00608; background: #fdf5f5; color: #1f2937; }

.mgmt-actions { display: flex; flex-wrap: wrap; gap: 0.625rem; align-items: center; margin-top: 1.125rem; }
/* Mockup order is button, second button, reason. */
div.mgmt-actions > .blockable { display: contents; }
div.mgmt-actions > .blockable > .blockable-reason { order: 1; }

.mgmt-facts { display: grid; grid-template-columns: max-content 1fr; gap: 0.375rem 1.125rem; margin: 0; font-size: 0.875rem; }
.mgmt-facts dt { color: var(--neba-text-muted); }
.mgmt-facts dd { margin: 0; font-variant-numeric: tabular-nums; }

.mgmt-matches { margin: 0; padding: 0; border: 0; }
.mgmt-matches legend { padding: 0; font: 700 0.9375rem var(--neba-font-display); }
.mgmt-match { display: grid; grid-template-columns: auto minmax(0, 1fr) auto; gap: 0.75rem; align-items: start; margin-top: 0.5rem; padding: 0.75rem; border: 1px solid var(--neba-border); border-radius: var(--neba-radius); cursor: pointer; }
.mgmt-match:has(input:checked) { border-color: var(--neba-blue-700); background: rgba(62, 79, 217, 0.05); }
.mgmt-match-off { cursor: not-allowed; background: var(--neba-surface-high); color: var(--neba-text-muted); }
.mgmt-choice-aside { display: flex; gap: 0.5rem; align-items: flex-start; margin: 0.5rem 0 0 2.25rem; font-size: 0.84375rem; cursor: pointer; }
```

##### `src/Neba.Website.Server/Components/DirtyFormGuard.razor` (edit, `@code` replaced; markup unchanged)

```razor
@code {
    private string? _pendingLocation;
    private string? _confirmedTarget;
    private bool _isConfirmOpen;

    // IsDirty, Title, Message, ConfirmLabel, CancelLabel unchanged

    /// <summary>
    /// Returns true for a navigation that keeps the form on screen with its input, such as paging a list beside it.
    /// Such a navigation passes without a prompt. Receives the absolute target.
    /// </summary>
    [Parameter]
    public Func<Uri, bool>? KeepsForm { get; set; }

    private void HandleBeforeInternalNavigation(LocationChangingContext context)
    {
        var target = NavigationManager.ToAbsoluteUri(context.TargetLocation);

        if (_confirmedTarget is not null)
        {
            // One confirmed navigation can call this more than once, so its target keeps passing. Any other target
            // means that navigation is over, and a page that stays mounted must be guarded again.
            if (string.Equals(target.AbsoluteUri, _confirmedTarget, StringComparison.Ordinal))
            {
                return;
            }

            _confirmedTarget = null;
        }

        if (!IsDirty || KeepsForm?.Invoke(target) == true)
        {
            return;
        }

        _pendingLocation = context.TargetLocation;
        _isConfirmOpen = true;
        context.PreventNavigation();
    }

    private void ConfirmNavigation()
    {
        _isConfirmOpen = false;

        var target = _pendingLocation;
        _pendingLocation = null;

        if (target is not null)
        {
            _confirmedTarget = NavigationManager.ToAbsoluteUri(target).AbsoluteUri;
            NavigationManager.NavigateTo(target);
        }
    }

    private void CancelNavigation()
    {
        _isConfirmOpen = false;
        _pendingLocation = null;
    }
}
```

##### `src/Neba.Website.Server/Components/DelayedSkeleton.razor` (new)

```razor
@implements IDisposable

@if (_isShown)
{
    <div role="status" aria-busy="true" aria-label="@Label">@Skeleton</div>
}
else if (!IsLoading)
{
    @ChildContent
}

@code {
    private CancellationTokenSource? _wait;
    private bool _wasLoading;
    private bool _isShown;
    private long _shownAt;

    [Parameter, EditorRequired]
    public bool IsLoading { get; set; }

    /// <summary>What a screen reader hears while the skeleton shows.</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public RenderFragment? Skeleton { get; set; }

    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public int DelayMs { get; set; } = 100;

    [Parameter]
    public int MinimumDisplayMs { get; set; } = 500;

    protected override void OnParametersSet()
    {
        if (IsLoading == _wasLoading)
        {
            return;
        }

        _wasLoading = IsLoading;
        CancelWait();
        _wait = new CancellationTokenSource();

        _ = IsLoading ? ShowAsync(_wait.Token) : HideAsync(_wait.Token);
    }

    private async Task ShowAsync(CancellationToken token)
    {
        if (_isShown || !await WaitAsync(DelayMs, token))
        {
            return;
        }

        _isShown = true;
        _shownAt = Environment.TickCount64;
        StateHasChanged();
    }

    private async Task HideAsync(CancellationToken token)
    {
        if (!_isShown || !await WaitAsync(MinimumDisplayMs - (int)(Environment.TickCount64 - _shownAt), token))
        {
            return;
        }

        _isShown = false;
        StateHasChanged();
    }

    private static async Task<bool> WaitAsync(int milliseconds, CancellationToken token)
    {
        if (milliseconds <= 0)
        {
            return true;
        }

        try
        {
            await Task.Delay(milliseconds, token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private void CancelWait()
    {
        _wait?.Cancel();
        _wait?.Dispose();
        _wait = null;
    }

    public void Dispose() => CancelWait();
}
```

##### `src/Neba.Website.Server/Management/ManagementPager.razor` (new)

```razor
<nav class="mgmt-pager @(ShowPageNumber ? "mgmt-pager-start" : null)" aria-label="@AriaLabel">
    @if (PageNumber > 1 && TotalItems > 0)
    {
        <a class="neba-btn neba-btn-sm neba-btn-secondary" href="@PageHref(PageNumber - 1)">Previous</a>
    }
    else
    {
        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" disabled>Previous</button>
    }

    <span>@Middle</span>

    @if (PageNumber < TotalPages)
    {
        <a class="neba-btn neba-btn-sm neba-btn-secondary" href="@PageHref(PageNumber + 1)">Next</a>
    }
    else
    {
        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" disabled>Next</button>
    }
</nav>

@code {
    [Parameter, EditorRequired]
    public int PageNumber { get; set; }

    [Parameter, EditorRequired]
    public int PageSize { get; set; }

    [Parameter, EditorRequired]
    public int TotalItems { get; set; }

    [Parameter, EditorRequired]
    public Func<int, string> PageHref { get; set; } = default!;

    /// <summary>Shows "Page 1 of 2" between the buttons in place of the range.</summary>
    [Parameter]
    public bool ShowPageNumber { get; set; }

    [Parameter]
    public string AriaLabel { get; set; } = "Pages";

    private int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalItems / (double)PageSize);

    private string Middle
    {
        get
        {
            if (TotalItems == 0)
            {
                return string.Empty;
            }

            return ShowPageNumber
                ? "Page " + Number(PageNumber) + " of " + Number(TotalPages)
                : RangeText(PageNumber, PageSize, TotalItems);
        }
    }

    /// <summary>"1–25 of 312", or empty when there is nothing.</summary>
    internal static string RangeText(int pageNumber, int pageSize, int totalItems)
    {
        if (totalItems == 0)
        {
            return string.Empty;
        }

        var first = ((pageNumber - 1) * pageSize) + 1;
        var last = Math.Min(pageNumber * pageSize, totalItems);

        return Number(first) + "–" + Number(last) + " of " + Number(totalItems);
    }

    private static string Number(int value) => value.ToString("N0", DisplayCulture.English);
}
```

##### `src/Neba.Website.Server/Management/ManagementPager.razor.css` (new)

```css
.mgmt-pager {
    display: flex;
    gap: 0.5rem;
    align-items: center;
    justify-content: space-between;
    font-size: 0.8125rem;
    color: var(--neba-text-muted);
}

.mgmt-pager-start {
    justify-content: flex-start;
    gap: 0.625rem;
}
```

##### `src/Neba.Website.Server/Management/AddressChecking/AddressFormModel.cs` (new)

```csharp
using System.ComponentModel.DataAnnotations;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;

namespace Neba.Website.Server.Management.AddressChecking;

/// <summary>One reason a field stops an action.</summary>
public sealed record AddressFieldError(string FieldName, string Message);

/// <summary>
/// The address fields as staff edit them. The Required attributes drive the "(required)" labels; each action checks its
/// own needs, so nothing runs DataAnnotations validation over this model.
/// </summary>
public sealed class AddressFormModel
{
    public const string UnitedStates = "US";
    public const string Canada = "CA";

    [Required]
    public string Street { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    [Required]
    public string City { get; set; } = string.Empty;

    [Required]
    public string Country { get; set; } = UnitedStates;

    [Required]
    public string Region { get; set; } = string.Empty;

    [Required]
    public string PostalCode { get; set; } = string.Empty;

    public string? UnitOrNull => string.IsNullOrWhiteSpace(Unit) ? null : Unit.Trim();

    public static AddressFormModel From(BowlerAddressResponse bowler)
    {
        ArgumentNullException.ThrowIfNull(bowler);

        return new()
        {
            Street = bowler.Street ?? string.Empty,
            Unit = bowler.Unit ?? string.Empty,
            City = bowler.City ?? string.Empty,
            Country = bowler.Country ?? UnitedStates,
            Region = bowler.Region ?? string.Empty,
            PostalCode = bowler.PostalCode ?? string.Empty,
        };
    }

    public static AddressFormModel From(BowlingCenterRecordResponse center)
    {
        ArgumentNullException.ThrowIfNull(center);

        return new()
        {
            Street = center.Street,
            Unit = center.Unit ?? string.Empty,
            City = center.City,
            Country = UnitedStates,
            Region = center.Region,
            PostalCode = center.PostalCode,
        };
    }

    public AddressFormModel Copy() => (AddressFormModel)MemberwiseClone();

    /// <summary>Every field is exactly the same. Drives dirty tracking.</summary>
    public bool Matches(AddressFormModel other) => Compare(other, value => value, StringComparison.Ordinal);

    /// <summary>The same address as the API compares it: outer spaces and case ignored.</summary>
    public bool HasSameAddressText(AddressFormModel other)
        => Compare(other, value => value.Trim(), StringComparison.OrdinalIgnoreCase);

    public IReadOnlyList<AddressFieldError> ValidateForLookUp()
    {
        List<AddressFieldError> errors = [];
        Need(errors, Street, nameof(Street), "Enter a street.");
        Need(errors, Region, nameof(Region), "Choose a state or province.");

        if (string.IsNullOrWhiteSpace(City) && string.IsNullOrWhiteSpace(PostalCode))
        {
            errors.Add(new(nameof(City), "Enter a city, or a ZIP or postal code."));
        }

        return errors;
    }

    public IReadOnlyList<AddressFieldError> ValidateForKeepTyped()
    {
        List<AddressFieldError> errors = [];
        Need(errors, Street, nameof(Street), "Enter a street.");
        Need(errors, City, nameof(City), "Enter a city.");
        Need(errors, Region, nameof(Region), "Choose a state or province.");
        Need(errors, PostalCode, nameof(PostalCode), "Enter a ZIP or postal code.");

        return errors;
    }

    public LookUpAddressRequest ToLookUpRequest()
        => new()
        {
            Street = Street.Trim(),
            Unit = UnitOrNull,
            City = string.IsNullOrWhiteSpace(City) ? null : City.Trim(),
            Region = Region,
            PostalCode = string.IsNullOrWhiteSpace(PostalCode) ? null : PostalCode.Trim(),
            Country = Country,
        };

    public TypedAddressInput ToTypedInput()
        => new()
        {
            Street = Street.Trim(),
            City = City.Trim(),
            Region = Region,
            Country = Country,
            PostalCode = PostalCode.Trim(),
        };

    private bool Compare(AddressFormModel other, Func<string, string> clean, StringComparison comparison)
    {
        ArgumentNullException.ThrowIfNull(other);

        return string.Equals(clean(Street), clean(other.Street), comparison)
            && string.Equals(clean(Unit), clean(other.Unit), comparison)
            && string.Equals(clean(City), clean(other.City), comparison)
            && string.Equals(clean(Country), clean(other.Country), comparison)
            && string.Equals(clean(Region), clean(other.Region), comparison)
            && string.Equals(clean(PostalCode), clean(other.PostalCode), comparison);
    }

    private static void Need(List<AddressFieldError> errors, string value, string field, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(new(field, message));
        }
    }
}
```

##### `src/Neba.Website.Server/Management/AddressChecking/AddressEditState.cs` (new)

```csharp
namespace Neba.Website.Server.Management.AddressChecking;

/// <summary>What an address form holds that a navigation would lose.</summary>
public enum AddressEditState
{
    Clean,

    /// <summary>A picked match, Keep what I typed or the checkbox, with no field edited.</summary>
    ChoiceOnly,

    TextEdited,
}
```

##### `src/Neba.Website.Server/Management/AddressChecking/AddressNotice.cs` (new)

```csharp
namespace Neba.Website.Server.Management.AddressChecking;

/// <summary>Why the last save or send did not finish.</summary>
public sealed record AddressNotice(string? Heading, string Text, bool OfferReload = false);
```

##### `src/Neba.Website.Server/Management/AddressChecking/AddressLookupState.cs` (new)

```csharp
using ErrorOr;

using Humanizer;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;

namespace Neba.Website.Server.Management.AddressChecking;

public enum AddressLookupStatus
{
    NotRun,
    Running,
    Completed,
    Unavailable,
    Rejected,
}

/// <summary>Where one lookup stands. A new instance means a new answer, so a form drops its choice.</summary>
public sealed record AddressLookupState
{
    public required AddressLookupStatus Status { get; init; }

    public IReadOnlyCollection<AddressMatchResponse> Matches { get; init; } = [];

    /// <summary>The API's reason, when <see cref="Status"/> is Rejected.</summary>
    public string? Message { get; init; }

    public static AddressLookupState NotRun { get; } = new() { Status = AddressLookupStatus.NotRun };

    public static AddressLookupState Running { get; } = new() { Status = AddressLookupStatus.Running };

    /// <summary>Text for the polite live region.</summary>
    public string Announcement
    {
        get
        {
            if (Status != AddressLookupStatus.Completed)
            {
                return string.Empty;
            }

            return Matches.Count == 0
                ? "No matches"
                : "possible match".ToQuantity(Matches.Count, formatProvider: DisplayCulture.English);
        }
    }

    public static AddressLookupState From(ErrorOr<LookUpAddressResponse> result)
    {
        if (result.IsError)
        {
            return result.FirstError.Type == ErrorType.Validation
                ? new() { Status = AddressLookupStatus.Rejected, Message = result.FirstError.Description }
                : new() { Status = AddressLookupStatus.Unavailable };
        }

        return result.Value.IsAvailable
            ? new() { Status = AddressLookupStatus.Completed, Matches = result.Value.Matches }
            : new() { Status = AddressLookupStatus.Unavailable };
    }
}
```

##### `src/Neba.Website.Server/Management/AddressChecking/AddressText.cs` (new)

```csharp
using Neba.Website.Server.Contact;

namespace Neba.Website.Server.Management.AddressChecking;

internal static class AddressText
{
    public const string None = "None on file";

    public static string PostalCode(string? postalCode)
        => string.IsNullOrWhiteSpace(postalCode) ? string.Empty : PostalCodeFormatter.FormatForDisplay(postalCode);

    public static string StreetLine(string? street, string? unit)
        => string.Join(' ', Present(street, unit));

    public static string Locality(string? city, string? region, string? postalCode)
        => string.Join(", ", Present(city, string.Join(' ', Present(region, PostalCode(postalCode)))));

    public static string OneLine(string? street, string? unit, string? city, string? region, string? postalCode)
        => string.IsNullOrWhiteSpace(street)
            ? None
            : string.Join(", ", Present(StreetLine(street, unit), Locality(city, region, postalCode)));

    private static IEnumerable<string> Present(params string?[] parts)
        => parts.Where(part => !string.IsNullOrWhiteSpace(part))!;
}
```

##### `src/Neba.Website.Server/Management/AddressChecking/UnitMarkers.cs` (new)

```csharp
using System.Text.RegularExpressions;

namespace Neba.Website.Server.Management.AddressChecking;

internal static partial class UnitMarkers
{
    private static readonly HashSet<string> Markers = new(["apt", "unit", "#", "suite", "bldg", "lot"], StringComparer.OrdinalIgnoreCase);

    /// <summary>The typed street has a unit marker that the match's street lacks.</summary>
    public static bool IsMissingFromMatch(string typedStreet, string matchStreet)
    {
        var inMatch = Find(matchStreet);

        return Find(typedStreet).Any(marker => !inMatch.Contains(marker));
    }

    private static HashSet<string> Find(string street)
        => new(Words().Matches(street).Select(word => word.Value).Where(Markers.Contains), StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"[\p{L}\p{N}]+|#")]
    private static partial Regex Words();
}
```

##### `src/Neba.Website.Server/Management/AddressChecking/RegionOption.cs` (new)

```csharp
namespace Neba.Website.Server.Management.AddressChecking;

/// <summary>A state or province choice: staff see the name, the address keeps the code.</summary>
public sealed record RegionOption(string Code, string Name);
```

##### `src/Neba.Website.Server/Management/BlockableButton.razor` (edit)
The existing component renders only a primary button with no busy state, so it gains two optional parameters. Defaults keep today's behavior. Its `.razor.css` is unchanged.

```razor
<span class="blockable">
    @if (IsBlocked)
    {
        <span id="@_reasonId" class="blockable-reason">@BlockedReason</span>
    }
    <button type="button" class="neba-btn @ButtonClass @(IsBlocked ? "blockable-off" : null)"
            aria-disabled="@(IsBlocked ? "true" : null)" aria-describedby="@(IsBlocked ? _reasonId : null)"
            aria-busy="@(IsBusy ? "true" : null)" @onclick="ClickAsync">
        @ChildContent
    </button>
</span>

@code {
    private readonly string _reasonId = "blocked-" + Guid.NewGuid().ToString("N");

    /// <summary>
    /// Why the state of the data blocks this action, or null when it does not. Someone without the permission to act
    /// does not get this button at all.
    /// </summary>
    [Parameter]
    public string? BlockedReason { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnClick { get; set; }

    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Classes beside <c>neba-btn</c>.</summary>
    [Parameter]
    public string ButtonClass { get; set; } = "neba-btn-primary";

    /// <summary>The action is running: the button says so to a screen reader and ignores clicks.</summary>
    [Parameter]
    public bool IsBusy { get; set; }

    private bool IsBlocked => !string.IsNullOrWhiteSpace(BlockedReason);

    // aria-disabled and not disabled: a disabled button takes no focus, so keyboard and screen reader users would never
    // reach it or hear the reason. That leaves the click to be ignored here.
    private Task ClickAsync() => IsBlocked || IsBusy ? Task.CompletedTask : OnClick.InvokeAsync();
}
```

##### `src/Neba.Website.Server/Management/AddressChecking/AddressFields.razor` (new)

```razor
@using Neba.Website.Server.Management.AddressChecking

<div class="address-fields @(ShowCountry ? null : "address-fields-no-country")">
    <div class="address-field address-field-wide">
        <FormLabel TargetId="@Id("street")" For="@(() => Model.Street)">Street</FormLabel>
        <InputText id="@Id("street")" class="neba-input" maxlength="100" autocomplete="off"
                   aria-describedby="@Id("street-error")"
                   @bind-Value="Model.Street" @bind-Value:after="NotifyLookupFieldAsync" />
        <NebaValidationMessage For="@(() => Model.Street)" Id="@Id("street-error")" />
    </div>
    <div class="address-field">
        <label for="@Id("unit")" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Unit</label>
        <InputText id="@Id("unit")" class="neba-input" maxlength="50" autocomplete="off"
                   aria-describedby="@Id("unit-warning")"
                   @bind-Value="Model.Unit" @bind-Value:after="NotifyUnitAsync" />
        <span id="@Id("unit-warning")" class="address-warning" role="status">@UnitWarning</span>
    </div>
    <div class="address-field address-field-half">
        <FormLabel TargetId="@Id("city")" For="@(() => Model.City)">City</FormLabel>
        <InputText id="@Id("city")" class="neba-input" maxlength="50" autocomplete="off"
                   aria-describedby="@Id("city-error")"
                   @bind-Value="Model.City" @bind-Value:after="NotifyLookupFieldAsync" />
        <NebaValidationMessage For="@(() => Model.City)" Id="@Id("city-error")" />
    </div>
    @if (ShowCountry)
    {
        <div class="address-field address-field-half">
            <FormLabel TargetId="@Id("country")" For="@(() => Model.Country)">Country</FormLabel>
            <InputSelect id="@Id("country")" class="neba-select"
                         @bind-Value="Model.Country" @bind-Value:after="ChangeCountryAsync">
                <option value="@AddressFormModel.UnitedStates">United States</option>
                <option value="@AddressFormModel.Canada">Canada</option>
            </InputSelect>
        </div>
    }
    <div class="address-field address-field-half">
        <FormLabel TargetId="@Id("region")" For="@(() => Model.Region)">@(ShowCountry ? "State or province" : "State")</FormLabel>
        <InputSelect id="@Id("region")" class="neba-select" aria-describedby="@Id("region-error")"
                     @bind-Value="Model.Region" @bind-Value:after="NotifyLookupFieldAsync">
            <option value=""></option>
            @foreach (var region in Regions)
            {
                <option @key="region.Code" value="@region.Code">@region.Name</option>
            }
        </InputSelect>
        <NebaValidationMessage For="@(() => Model.Region)" Id="@Id("region-error")" />
    </div>
    <div class="address-field address-field-half">
        <FormLabel TargetId="@Id("postal-code")" For="@(() => Model.PostalCode)">@(ShowCountry ? "ZIP or postal code" : "ZIP")</FormLabel>
        <InputText id="@Id("postal-code")" class="neba-input" maxlength="10" autocomplete="off"
                   aria-describedby="@Id("postal-code-error")"
                   @bind-Value="Model.PostalCode" @bind-Value:after="NotifyLookupFieldAsync" />
        <NebaValidationMessage For="@(() => Model.PostalCode)" Id="@Id("postal-code-error")" />
    </div>
</div>

@code {
    [CascadingParameter]
    private EditContext EditContext { get; set; } = default!;

    [Parameter, EditorRequired]
    public AddressFormModel Model { get; set; } = default!;

    [Parameter, EditorRequired]
    public string IdPrefix { get; set; } = string.Empty;

    /// <summary>Null until loaded. Any order; the list shows them by name.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<RegionOption>? UsStates { get; set; }

    /// <summary>Null until loaded. Not needed without a country.</summary>
    [Parameter]
    public IReadOnlyList<RegionOption>? CanadianProvinces { get; set; }

    [Parameter]
    public bool ShowCountry { get; set; } = true;

    [Parameter]
    public string? UnitWarning { get; set; }

    [Parameter]
    public EventCallback OnUnitChanged { get; set; }

    /// <summary>Raised when a field a lookup depends on changes: any but the unit.</summary>
    [Parameter]
    public EventCallback OnLookupFieldChanged { get; set; }

    private IEnumerable<RegionOption> Regions
    {
        get
        {
            var loaded = Model.Country == AddressFormModel.Canada ? CanadianProvinces : UsStates;

            if (loaded is not null)
            {
                return loaded.OrderBy(region => region.Name, StringComparer.Create(DisplayCulture.English, ignoreCase: true));
            }

            // The current value stays as an option, by its code, while its list is still loading.
            return string.IsNullOrEmpty(Model.Region) ? [] : [new RegionOption(Model.Region, Model.Region)];
        }
    }

    private string Id(string field) => IdPrefix + "-" + field;

    private Task NotifyUnitAsync() => OnUnitChanged.InvokeAsync();

    private Task NotifyLookupFieldAsync() => OnLookupFieldChanged.InvokeAsync();

    private Task ChangeCountryAsync()
    {
        Model.Region = string.Empty;
        EditContext.NotifyFieldChanged(EditContext.Field(nameof(AddressFormModel.Region)));

        return OnLookupFieldChanged.InvokeAsync();
    }
}
```

##### `src/Neba.Website.Server/Management/AddressChecking/AddressFields.razor.css` (new)

```css
.address-fields {
    display: grid;
    grid-template-columns: repeat(6, minmax(0, 1fr));
    gap: 0.625rem;
    align-items: start;
}

.address-field { grid-column: span 2; }
.address-field-wide { grid-column: span 4; }
.address-field-half { grid-column: span 3; }
.address-fields-no-country .address-field-half { grid-column: span 2; }

.address-warning {
    display: block;
    font-size: 0.8125rem;
    color: #b45309;
}

@media (max-width: 900px) {
    .address-fields .address-field { grid-column: span 6; }
}
```

##### `src/Neba.Website.Server/Management/AddressChecking/AddressMatchList.razor` (new)

```razor
@using Neba.Api.Contracts.AddressLookups.LookUpAddress
@using Neba.Website.Server.Management.AddressChecking

<fieldset class="mgmt-matches">
    <legend>@Legend</legend>
    @if (Matches.Count == 0 && EmptyText is not null)
    {
        <p class="mgmt-muted mt-2">@EmptyText</p>
    }
    @* Keyed by position: two unselectable results can be equal records, and Blazor rejects duplicate keys. *@
    @foreach (var (match, position) in Matches.Select((match, position) => (match, position)))
    {
        <label @key="position" class="mgmt-match @(match.CanBeSelected ? null : "mgmt-match-off")">
            <input type="radio" name="@Name" disabled="@(!match.CanBeSelected)"
                   checked="@(match.MatchToken is not null && match.MatchToken == SelectedToken)"
                   @onchange="@(() => OnSelected.InvokeAsync(match))" />
            <span>
                <b>@AddressText.StreetLine(match.Street, match.CanBeSelected ? Unit : null)</b><br />
                <span class="mgmt-muted">@AddressText.Locality(match.City, match.Region, match.PostalCode)</span>
                @if (!match.CanBeSelected)
                {
                    <br />
                    <span class="mgmt-small">@(match.IsPartial ? PartialReason : NotSelectableReason)</span>
                }
            </span>
            <span class="mgmt-pill @PillClass(match)">@(match.IsPartial ? "Partial" : match.Confidence)</span>
        </label>
    }
    @ChildContent
</fieldset>

@code {
    [Parameter, EditorRequired]
    public string Legend { get; set; } = string.Empty;

    /// <summary>The radio group name. Extra choices in <see cref="ChildContent"/> use the same one.</summary>
    [Parameter, EditorRequired]
    public string Name { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public IReadOnlyCollection<AddressMatchResponse> Matches { get; set; } = [];

    [Parameter]
    public string? SelectedToken { get; set; }

    [Parameter]
    public string? Unit { get; set; }

    [Parameter, EditorRequired]
    public string PartialReason { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string NotSelectableReason { get; set; } = string.Empty;

    [Parameter]
    public string? EmptyText { get; set; }

    [Parameter, EditorRequired]
    public EventCallback<AddressMatchResponse> OnSelected { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private static string? PillClass(AddressMatchResponse match)
    {
        if (match.IsPartial)
        {
            return "mgmt-pill-warn";
        }

        return match.Confidence == "High" ? "mgmt-pill-good" : null;
    }
}
```

#### B. Registration, sidebar, portal


##### `src/Neba.Website.Server/Management/ManagementModule.cs` (edit)

```csharp
    /// <summary>One of <see cref="ManagementGroups"/>, or null for a link of its own below a dividing line.</summary>
    public string? Group { get; init; }
```

##### `src/Neba.Website.Server/Management/ManagementGroups.cs` (edit, whole class)

```csharp
/// <summary>
/// The sidebar's group names.
/// </summary>
internal static class ManagementGroups
{
    public const string Bowlers = "Bowlers";
}
```

##### `src/Neba.Website.Server/Management/ManagementModuleCatalog.cs` (edit)

```csharp
using System.Security.Claims;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management.BowlingCenters;
using Neba.Website.Server.Management.Bowlers.Addresses;

// ...
    // Every real module goes here, in sidebar order. Anything under /management that no module owns is refused.
    private static readonly IReadOnlyCollection<ManagementModule> Registered =
        [BowlerAddressesModule.Module, BowlingCentersModule.Module];

    public IReadOnlyCollection<ManagementModule> Modules => modules;

    // replaces For(IHostEnvironment)
    public static ManagementModuleCatalog Create() => new(Registered);
```

##### `src/Neba.Website.Server/Management/ManagementPortalConfiguration.cs` (edit)
Remove `using ...Management.Samples;`, add `using Neba.Website.Server.Management.Bowlers.Addresses;`.

```csharp
        /// <summary>
        /// Call after <c>AddAccountServices</c>, which sets up the cookie. Only tests pass
        /// <paramref name="catalog"/>.
        /// </summary>
        public IServiceCollection AddManagementPortal(ManagementModuleCatalog? catalog = null)
        {
            catalog ??= ManagementModuleCatalog.Create();

            services.AddSingleton(catalog);
            services.AddScoped<WaitingWorkLoader>();
            services.AddScoped<IWaitingWorkSource, BowlerAddressWaitingWork>();

            // ... AddAuthorizationBuilder and Configure<CookieAuthenticationOptions> unchanged;
            // delete the `if (environment.IsDevelopment())` block

            return services;
        }
```

##### `src/Neba.Website.Server/Program.cs` (edit)

```csharp
builder.Services.AddManagementPortal();
```

##### `src/Neba.Website.Server/Layout/ManagementSidebar.razor` (edit, group loop)

```razor
        @foreach (var group in _groups)
        {
            if (group.Key is null)
            {
                <hr class="side-divider" />
            }
            else
            {
                <h2 class="side-group">@group.Key</h2>
            }

            @foreach (var module in group)
            {
                @* NavLink unchanged *@
            }
        }
```
```razor
    private IReadOnlyCollection<IGrouping<string?, ManagementModule>> _groups = [];
```

##### `src/Neba.Website.Server/Layout/ManagementSidebar.razor.css` (edit)

```css
.side-divider {
    margin: 0.875rem 0.625rem;
    border: 0;
    border-top: 1px solid rgba(255, 255, 255, 0.24);
}
```

##### `src/Neba.Website.Server/Management/Bowlers/Addresses/BowlerAddressesModule.cs` (new)

```csharp
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Bowlers.Addresses;

internal static class BowlerAddressesModule
{
    public const string Route = "/management/bowlers/addresses";

    public const string Policy = "Permission:Bowlers.ViewAddresses";

    public static readonly ManagementModule Module = new()
    {
        Name = "Addresses",
        Group = ManagementGroups.Bowlers,
        Route = Route,
        Icon = "home_pin",
        Permission = Permissions.ViewBowlerAddresses,
    };

    /// <summary>The page's address. The search term is never part of it.</summary>
    public static string Href(string filter = BowlerAddressFilterValues.Unverified, int page = 1, string? bowlerId = null)
    {
        var href = Route + "?filter=" + Uri.EscapeDataString(filter);

        if (page > 1)
        {
            href += "&page=" + page.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return bowlerId is null ? href : href + "&bowler=" + Uri.EscapeDataString(bowlerId);
    }
}
```

##### `src/Neba.Website.Server/Management/Bowlers/Addresses/BowlerAddressWaitingWork.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Contracts.Bowlers;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.Bowlers.Addresses;

internal sealed class BowlerAddressWaitingWork(ApiExecutor executor, IBowlersApi bowlersApi) : IWaitingWorkSource
{
    public ManagementModule Owner => BowlerAddressesModule.Module;

    public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        var result = await executor.ExecuteAsync(
            "Bowlers", "GetBowlerAddressCounts", bowlersApi.GetBowlerAddressCountsAsync, cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        IReadOnlyCollection<WaitingWork> lines =
        [
            new(result.Value.Unverified,
                "bowler address is not verified",
                "bowler addresses are not verified",
                BowlerAddressesModule.Href()),
            new(result.Value.NotSent,
                "address could not be sent to the software",
                "addresses could not be sent to the software",
                BowlerAddressesModule.Href(BowlerAddressFilterValues.NotSent)),
        ];

        return lines.ToErrorOr();
    }
}
```

##### `src/Neba.Website.Server/Management/BowlingCenters/BowlingCentersModule.cs` (new)

```csharp
using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.BowlingCenters;

internal static class BowlingCentersModule
{
    public const string Route = "/management/bowling-centers";

    public const string Policy = "Permission:BowlingCenters.ViewCenters";

    public static readonly ManagementModule Module = new()
    {
        Name = "Bowling Centers",
        Route = Route,
        Icon = "domain",
        Permission = Permissions.ViewBowlingCenters,
    };

    public static string RecordHref(string certificationNumber) => Route + "/" + Uri.EscapeDataString(certificationNumber);

    public static string? StatusPillClass(string status)
        => status switch
        {
            "Open" => "mgmt-pill-good",
            "Uncertified" => "mgmt-pill-warn",
            _ => null,
        };
}
```

#### C. Bowler addresses page


##### `src/Neba.Website.Server/Management/Bowlers/Addresses/BowlerAddresses.razor` (new)

```razor
@page "/management/bowlers/addresses"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management.AddressChecking
@using Neba.Website.Server.Management.Bowlers.Addresses
@attribute [Authorize(Policy = BowlerAddressesModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Bowler Addresses - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Addresses" Description="@HeaderText" HelpDocName="verify-bowler-address" />

<div class="addresses mgmt-sheet">
    <div class="addresses-list">
        <BowlerAddressList Filter="@_filter" Counts="@_counts" Result="@_list" IsLoading="@_listLoading"
                           LoadFailed="@_listFailed" IsSearching="@(_search.Length > 0)" OpenBowlerId="@_openBowlerId"
                           DebounceMilliseconds="@SearchDebounceMilliseconds"
                           PageHref="@PageHref" RowHref="@RowHref"
                           OnFilterChanged="ChangeFilter" OnSearch="SearchAsync" OnRetry="RetryListAsync" />
    </div>
    <div class="addresses-work">
        <div class="addresses-work-inner">
            <DelayedSkeleton IsLoading="@(_panelStatus == PanelStatus.Loading)" Label="Loading the bowler">
                <Skeleton><NebaSkeletonLoader Type="SkeletonType.Text" Rows="6" /></Skeleton>
                <ChildContent>
                    @if (_panelStatus == PanelStatus.Loaded && _bowler is not null)
                    {
                        <BowlerAddressPanel @key="_panelKey" Bowler="@_bowler" CanVerify="@_canVerify" Lookup="@_lookup"
                                            UsStates="@_usStates" CanadianProvinces="@_provinces" RegionsFailed="@_regionsFailed"
                                            SendStatusLocalTime="@_sendStatusLocal" Notice="@_notice"
                                            IsSaving="@_isSaving" IsResending="@_isResending" FocusHeading="@_focusPanel"
                                            OnLookUp="LookUpAsync" OnLookupCleared="ClearLookup" OnSave="SaveAsync"
                                            OnSkip="SkipAsync" OnResend="ResendAsync" OnReload="ReloadAsync"
                                            OnRetryRegions="LoadRegionsAsync"
                                            OnEditStateChanged="@(state => _editState = state)" />
                    }
                    else if (_panelStatus == PanelStatus.NotFound)
                    {
                        <p role="status">This bowler is no longer here.</p>
                    }
                    else if (_panelStatus == PanelStatus.Failed)
                    {
                        <div class="mgmt-note mgmt-note-bad" role="alert">
                            <span>This bowler could not be loaded.</span>
                            <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="ReloadAsync">Try again</button>
                        </div>
                    }
                    else if (!_listLoading)
                    {
                        <p class="mgmt-muted">Pick a bowler from the list.</p>
                    }
                </ChildContent>
            </DelayedSkeleton>
        </div>
    </div>
</div>

<DirtyFormGuard IsDirty="@(_editState != AddressEditState.Clean)" KeepsForm="@PassesGuard" />
```

##### `src/Neba.Website.Server/Management/Bowlers/Addresses/BowlerAddresses.razor.cs` (new)

```csharp
using ErrorOr;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.WebUtilities;

using Neba.Api.Contracts;
using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management.AddressChecking;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.ReferenceData;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Management.Bowlers.Addresses;

public sealed partial class BowlerAddresses : ComponentBase, IDisposable
{
    private const int PageSize = 25;

    private static readonly string[] Filters =
    [
        BowlerAddressFilterValues.Unverified, BowlerAddressFilterValues.NoAddress,
        BowlerAddressFilterValues.CannotBeVerified, BowlerAddressFilterValues.NotSent,
        BowlerAddressFilterValues.Verified, BowlerAddressFilterValues.All,
    ];

    private enum PanelStatus { Empty, Loading, Loaded, NotFound, Failed }

    private CancellationTokenSource? _listWork;
    private CancellationTokenSource? _panelWork;
    private CancellationTokenSource? _lookupWork;
    private bool _isDisposed;

    private bool _canVerify;
    private string _filter = BowlerAddressFilterValues.Unverified;
    private int _pageNumber = 1;
    private string _search = string.Empty;
    private (string Filter, int Page)? _loaded;
    private PaginationResponse<BowlerAddressListItemResponse>? _list;
    private bool _listLoading = true;
    private bool _listFailed;
    private BowlerAddressCountsResponse? _counts;

    private IReadOnlyList<RegionOption>? _usStates;
    private IReadOnlyList<RegionOption>? _provinces;
    private bool _regionsFailed;

    private string? _openBowlerId;
    private string? _autoOpenedId;
    private bool _hasShownBowler;
    private BowlerAddressResponse? _bowler;
    private DateTimeOffset? _sendStatusLocal;
    private PanelStatus _panelStatus;
    private int _panelKey;
    private bool _focusPanel;
    private AddressLookupState _lookup = AddressLookupState.NotRun;
    private AddressEditState _editState;
    private AddressNotice? _notice;
    private bool _isSaving;
    private bool _isResending;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IBowlersApi BowlersApi { get; set; } = default!;
    [Inject] private IAddressLookupsApi LookupsApi { get; set; } = default!;
    [Inject] private IReferenceDataService ReferenceData { get; set; } = default!;
    [Inject] private IClientTimeZoneService TimeZone { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider Authentication { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "filter")]
    public string? Filter { get; set; }

    [SupplyParameterFromQuery(Name = "page")]
    public int? Page { get; set; }

    [SupplyParameterFromQuery(Name = "bowler")]
    public string? Bowler { get; set; }

    /// <summary>How long typing must pause before the list is searched.</summary>
    [Parameter]
    public int SearchDebounceMilliseconds { get; set; } = 300;

    private string? HeaderText
        => _counts is null
            ? null
            : _counts.Unverified.ToString("N0", DisplayCulture.English)
                + (_counts.Unverified == 1 ? " bowler address is not verified" : " bowler addresses are not verified");

    protected override async Task OnInitializedAsync()
    {
        var state = await Authentication.GetAuthenticationStateAsync();
        var result = await Authorization.AuthorizeAsync(state.User, Permissions.VerifyBowlerAddresses.PolicyName);
        _canVerify = result.Succeeded;
    }

    protected override async Task OnParametersSetAsync()
    {
        // On the way to another portal page, this one still hears the new address, with no bowler in it.
        if (!IsAtThisPage())
        {
            return;
        }

        var filter = Filter is not null && Filters.Contains(Filter, StringComparer.Ordinal)
            ? Filter
            : BowlerAddressFilterValues.Unverified;
        var page = Page is > 0 ? Page.Value : 1;
        var listChanged = _loaded != (filter, page);
        _filter = filter;
        _pageNumber = page;

        var panel = Task.CompletedTask;

        if (!string.Equals(Bowler, _openBowlerId, StringComparison.Ordinal))
        {
            // The person has already left the open bowler, so nothing of theirs is left to guard.
            var isAutoOpen = Bowler is not null && Bowler == _autoOpenedId;
            _autoOpenedId = null;
            ClosePanel();

            if (Bowler is not null)
            {
                panel = OpenBowlerAsync(Bowler, focus: _hasShownBowler && !isAutoOpen);
            }
        }

        var list = listChanged ? LoadListAsync() : Task.CompletedTask;

        await Task.WhenAll(panel, list);
        OpenFirstWhenNoneChosen();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await Task.WhenAll(LoadCountsAsync(), LoadRegionsAsync());
            StateHasChanged();
        }
    }

    private bool IsAtThisPage()
        => string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, BowlerAddressesModule.Route, StringComparison.OrdinalIgnoreCase);

    private string PageHref(int page) => BowlerAddressesModule.Href(_filter, page, _openBowlerId);

    private string RowHref(string bowlerId) => BowlerAddressesModule.Href(_filter, _pageNumber, bowlerId);

    private void ChangeFilter(string filter) => Navigation.NavigateTo(BowlerAddressesModule.Href(filter));

    // The guard asks this at the moment of a navigation. Its IsDirty parameter is only as new as the last render, and a
    // save or skip that then navigates has not rendered yet.
    private bool PassesGuard(Uri target)
        => _editState == AddressEditState.Clean || KeepsOpenBowler(target);

    private bool KeepsOpenBowler(Uri target)
        => _openBowlerId is not null
            && string.Equals(target.AbsolutePath, BowlerAddressesModule.Route, StringComparison.OrdinalIgnoreCase)
            && QueryHelpers.ParseQuery(target.Query).TryGetValue("bowler", out var bowler)
            && string.Equals(bowler.ToString(), _openBowlerId, StringComparison.Ordinal);

    private async Task SearchAsync(string term)
    {
        _search = term.Trim();

        if (_pageNumber != 1)
        {
            Navigation.NavigateTo(BowlerAddressesModule.Href(_filter, 1, _openBowlerId), replace: true);
            return;
        }

        await LoadListAsync();
        OpenFirstWhenNoneChosen();
    }

    private async Task RetryListAsync()
    {
        await LoadListAsync();
        OpenFirstWhenNoneChosen();
    }

    private void OpenFirstWhenNoneChosen()
    {
        if (_isDisposed || !IsAtThisPage() || Bowler is not null || _listLoading || _list?.Items.FirstOrDefault() is not { } first)
        {
            return;
        }

        _autoOpenedId = first.BowlerId;
        Navigation.NavigateTo(RowHref(first.BowlerId), replace: true);
    }

    private Task<ErrorOr<PaginationResponse<BowlerAddressListItemResponse>>> FetchPageAsync(int page, CancellationToken token)
    {
        var filter = _filter;
        var search = _search.Length == 0 ? null : _search;

        return Executor.ExecuteAsync(
            "Bowlers", "ListBowlerAddresses",
            ct => BowlersApi.ListBowlerAddressesAsync(filter, search, page, PageSize, ct), token);
    }

    private async Task LoadListAsync()
    {
        var token = Restart(ref _listWork);

        if (_loaded is { } prior && prior.Filter != _filter)
        {
            _list = null;
        }

        _loaded = (_filter, _pageNumber);
        _listLoading = true;
        _listFailed = false;

        var result = await FetchPageAsync(_pageNumber, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _listLoading = false;

        if (result.IsError)
        {
            _listFailed = true;
            _list = null;
            return;
        }

        var lastPage = Math.Max(result.Value.TotalPages, 1);

        if (_pageNumber > lastPage)
        {
            _list = null;
            Navigation.NavigateTo(BowlerAddressesModule.Href(_filter, lastPage, Bowler), replace: true);
            return;
        }

        _list = result.Value;
    }

    private async Task LoadCountsAsync()
    {
        var result = await Executor.ExecuteAsync("Bowlers", "GetBowlerAddressCounts", BowlersApi.GetBowlerAddressCountsAsync);
        _counts = result.IsError ? null : result.Value;
    }

    private Task RefreshAsync() => Task.WhenAll(LoadListAsync(), LoadCountsAsync());

    private async Task LoadRegionsAsync()
    {
        _regionsFailed = false;
        var states = await ReferenceData.GetUsStatesAsync();
        var provinces = await ReferenceData.GetCanadianProvincesAsync();

        _usStates = states.IsError ? null : [.. states.Value.Select(state => new RegionOption(state.Code, state.Name))];
        _provinces = provinces.IsError
            ? null
            : [.. provinces.Value.Select(province => new RegionOption(province.Code, province.Name))];
        _regionsFailed = states.IsError || provinces.IsError;
    }

    private void ClosePanel()
    {
        Cancel(ref _panelWork);
        Cancel(ref _lookupWork);
        _openBowlerId = null;
        _bowler = null;
        _panelStatus = PanelStatus.Empty;
        _lookup = AddressLookupState.NotRun;
        _editState = AddressEditState.Clean;
        _notice = null;
        _isSaving = false;
        _isResending = false;
    }

    private async Task OpenBowlerAsync(string bowlerId, bool focus)
    {
        ClosePanel();
        var token = Restart(ref _panelWork);
        _openBowlerId = bowlerId;
        _panelStatus = PanelStatus.Loading;
        _focusPanel = focus;

        var result = await Executor.ExecuteAsync(
            "Bowlers", "GetBowlerAddress", ct => BowlersApi.GetBowlerAddressAsync(bowlerId, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            var isGone = result.FirstError.Type == ErrorType.NotFound;
            _panelStatus = isGone ? PanelStatus.NotFound : PanelStatus.Failed;

            if (isGone)
            {
                await LoadListAsync();
            }

            return;
        }

        var local = await TimeZone.ToLocalOrNullAsync(result.Value.SoftwareSendStatusAt);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _sendStatusLocal = local;
        _bowler = result.Value;
        _panelKey++;
        _panelStatus = PanelStatus.Loaded;
        _hasShownBowler = true;
    }

    private async Task ReloadAsync()
    {
        if (_openBowlerId is { } bowlerId)
        {
            await OpenBowlerAsync(bowlerId, focus: true);
        }
    }

    private async Task ReloadWithNoticeAsync(AddressNotice notice)
    {
        await ReloadAsync();
        _notice = notice;
    }

    private async Task LookUpAsync(LookUpAddressRequest request)
    {
        var token = Restart(ref _lookupWork);
        _lookup = AddressLookupState.Running;
        _notice = null;

        var result = await Executor.ExecuteAsync(
            "AddressLookups", "LookUpAddress", ct => LookupsApi.LookUpAddressAsync(request, ct), token);

        if (!token.IsCancellationRequested)
        {
            _lookup = AddressLookupState.From(result);
        }
    }

    private void ClearLookup()
    {
        Cancel(ref _lookupWork);
        _lookup = AddressLookupState.NotRun;
    }

    private async Task SaveAsync(SaveBowlerAddressInput input)
    {
        if (_isSaving || _bowler is not { } bowler)
        {
            return;
        }

        _isSaving = true;
        _notice = null;
        var index = IndexOf(bowler.BowlerId);
        var request = new SaveBowlerAddressRequest { BowlerId = bowler.BowlerId, Address = input };

        // A save is not cancelled: leaving the bowler must not leave its outcome unknown.
        var result = await Executor.ExecuteAsync(
            "Bowlers", "SaveBowlerAddress", ct => BowlersApi.SaveBowlerAddressAsync(bowler.BowlerId, request, ct));

        if (_isDisposed)
        {
            return;
        }

        if (_openBowlerId != bowler.BowlerId)
        {
            Toasts.Show(
                result.IsError ? "Address not saved" : "Address saved",
                result.IsError ? bowler.BowlerName + "'s address may not have saved." : bowler.BowlerName + "'s address was saved.",
                result.IsError ? NotifySeverity.Error : NotifySeverity.Success);
            await RefreshAsync();
            return;
        }

        _isSaving = false;

        if (result.IsError)
        {
            await HandleSaveErrorAsync(result.FirstError, input.MatchToken is not null);
            return;
        }

        _editState = AddressEditState.Clean;
        Toasts.Show("Address saved", bowler.BowlerName + "'s address was saved.", NotifySeverity.Success);
        await LoadCountsAsync();
        await AdvanceAfterSaveAsync(bowler.BowlerId, index);
    }

    private async Task HandleSaveErrorAsync(Error error, bool savedMatch)
    {
        switch (error.Type)
        {
            case ErrorType.Conflict:
                await ReloadWithNoticeAsync(new("Someone else changed this bowler first.", "It has been reloaded. Look up again."));
                break;
            case ErrorType.NotFound:
                await ShowGoneAsync();
                break;
            case ErrorType.Validation:
                _notice = new(null, error.Description);

                if (savedMatch)
                {
                    ClearLookup();
                }

                break;
            default:
                _notice = new(null, "The save may or may not have gone through. Reload to check.", OfferReload: true);
                break;
        }
    }

    private async Task ShowGoneAsync()
    {
        _bowler = null;
        _editState = AddressEditState.Clean;
        _panelStatus = PanelStatus.NotFound;
        await RefreshAsync();
    }

    private async Task AdvanceAfterSaveAsync(string savedId, int index)
    {
        if (index < 0)
        {
            await LoadListAsync();
            await ReloadAsync();
            return;
        }

        var token = Restart(ref _listWork);
        var page = _pageNumber;
        var result = await FetchPageAsync(page, token);

        if (!result.IsError && result.Value.Items.Count == 0 && page > 1)
        {
            page = Math.Max(result.Value.TotalPages, 1);
            result = await FetchPageAsync(page, token);
            index = int.MaxValue;
        }

        if (token.IsCancellationRequested || _openBowlerId != savedId)
        {
            return;
        }

        if (result.IsError)
        {
            _listFailed = true;
            _list = null;
            await ReloadAsync();
            return;
        }

        var items = result.Value.Items.ToList();
        var stayed = items.FindIndex(item => item.BowlerId == savedId);
        var next = stayed >= 0 ? stayed + 1 : index;
        var target = next < items.Count ? items[next].BowlerId : null;
        var shown = result.Value;

        if (target is null && shown.HasNextPage)
        {
            var following = await FetchPageAsync(page + 1, token);

            if (!following.IsError && following.Value.Items.Count > 0)
            {
                shown = following.Value;
                page++;
                target = shown.Items.First().BowlerId;
            }
        }

        _list = shown;
        _listLoading = false;
        _listFailed = false;
        _loaded = (_filter, page);

        if (target is not null)
        {
            Navigation.NavigateTo(BowlerAddressesModule.Href(_filter, page, target));
            return;
        }

        Toasts.Show("End of the list", "That was the last bowler in this list.", NotifySeverity.Info);

        if (page != _pageNumber)
        {
            Navigation.NavigateTo(BowlerAddressesModule.Href(_filter, page, savedId), replace: true);
        }

        await ReloadAsync();
    }

    private async Task SkipAsync()
    {
        if (_bowler is not { } bowler || _list is not { } list)
        {
            return;
        }

        var items = list.Items.ToList();
        var index = IndexOf(bowler.BowlerId);
        var page = _pageNumber;
        string? target;

        if (index + 1 < items.Count)
        {
            // Not in the list gives -1, so the first row.
            target = items[index + 1].BowlerId;
        }
        else
        {
            // The next page, or round to the start.
            page = index >= 0 && list.HasNextPage ? _pageNumber + 1 : 1;

            if (page == _pageNumber)
            {
                target = items.FirstOrDefault()?.BowlerId;
            }
            else
            {
                var result = await FetchPageAsync(page, CancellationToken.None);

                if (_isDisposed || _openBowlerId != bowler.BowlerId)
                {
                    return;
                }

                if (result.IsError)
                {
                    Toasts.Show("Could not skip", "The next bowler could not be loaded.", NotifySeverity.Error);
                    return;
                }

                target = result.Value.Items.FirstOrDefault()?.BowlerId;
            }
        }

        if (target is null || target == bowler.BowlerId)
        {
            Toasts.Show("Nothing to skip to", "This list has no other bowler.", NotifySeverity.Info);
            return;
        }

        if (_editState != AddressEditState.TextEdited)
        {
            // A dropped choice is not worth a prompt.
            _editState = AddressEditState.Clean;
        }

        Navigation.NavigateTo(BowlerAddressesModule.Href(_filter, page, target));
    }

    private async Task ResendAsync()
    {
        if (_isResending || _bowler is not { } bowler)
        {
            return;
        }

        _isResending = true;
        _notice = null;

        var result = await Executor.ExecuteAsync(
            "Bowlers", "ResendBowlerAddress", ct => BowlersApi.ResendBowlerAddressAsync(bowler.BowlerId, ct));

        if (_isDisposed || _openBowlerId != bowler.BowlerId)
        {
            return;
        }

        _isResending = false;

        if (!result.IsError)
        {
            Toasts.Show("Send queued", bowler.BowlerName + "'s address will be sent to the software.", NotifySeverity.Success);
            await RefreshAsync();
            await ReloadAsync();
            return;
        }

        switch (result.FirstError.Type)
        {
            case ErrorType.Conflict:
                await RefreshAsync();
                await ReloadWithNoticeAsync(new(null, result.FirstError.Description));
                break;
            case ErrorType.NotFound:
                await ShowGoneAsync();
                break;
            case ErrorType.Validation:
                _notice = new(null, result.FirstError.Description);
                break;
            default:
                _notice = new(null, "The address may or may not have been queued. Reload to check.", OfferReload: true);
                break;
        }
    }

    private int IndexOf(string bowlerId)
        => _list?.Items.ToList().FindIndex(item => item.BowlerId == bowlerId) ?? -1;

    private static CancellationToken Restart(ref CancellationTokenSource? source)
    {
        Cancel(ref source);
        source = new CancellationTokenSource();
        return source.Token;
    }

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }

    public void Dispose()
    {
        _isDisposed = true;
        Cancel(ref _listWork);
        Cancel(ref _panelWork);
        Cancel(ref _lookupWork);
    }
}
```

##### `src/Neba.Website.Server/Management/Bowlers/Addresses/BowlerAddresses.razor.css` (new)

```css
.addresses {
    display: grid;
    grid-template-columns: 320px minmax(0, 1fr);
    min-height: 620px;
}

.addresses-list {
    display: flex;
    flex-direction: column;
    min-width: 0;
    border-right: 1px solid var(--neba-border);
}

.addresses-work { padding: 1rem 1.125rem; }
.addresses-work-inner { max-width: 700px; }

@media (max-width: 900px) {
    .addresses { grid-template-columns: minmax(0, 1fr); }
    .addresses-list { border-right: 0; border-bottom: 1px solid var(--neba-border); }
}
```

##### `src/Neba.Website.Server/Management/Bowlers/Addresses/BowlerAddressList.razor` (new)

```razor
@using Neba.Api.Contracts
@using Neba.Api.Contracts.Bowlers
@using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts
@using Neba.Api.Contracts.Bowlers.ListBowlerAddresses
@implements IDisposable

<div class="list-filters">
    <input type="search" class="neba-input" aria-label="Search by name" placeholder="Search by name" autocomplete="off"
           @bind="_term" @bind:event="oninput" @bind:after="DebounceAsync" />
    <select class="neba-select" aria-label="Show" @bind:get="Filter" @bind:set="ChangeFilterAsync">
        <option value="@BowlerAddressFilterValues.Unverified">@Label("Unverified", Counts?.Unverified)</option>
        <option value="@BowlerAddressFilterValues.NoAddress">@Label("No address", Counts?.NoAddress)</option>
        <option value="@BowlerAddressFilterValues.CannotBeVerified">@Label("Can't be verified", Counts?.CannotBeVerified)</option>
        <option value="@BowlerAddressFilterValues.NotSent">@Label("Not sent to the software", Counts?.NotSent)</option>
        <option value="@BowlerAddressFilterValues.Verified">@Label("Verified", Counts?.Verified)</option>
        <option value="@BowlerAddressFilterValues.All">@Label("All", Counts?.All)</option>
    </select>
</div>

<div class="list-rows" aria-busy="@(IsLoading ? "true" : "false")">
    <DelayedSkeleton IsLoading="@(IsLoading && Result is null)" Label="Loading bowlers">
        <Skeleton><div class="list-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></div></Skeleton>
        <ChildContent>
            @if (LoadFailed)
            {
                <div class="list-pad" role="alert">
                    <p>The bowlers could not be loaded.</p>
                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnRetry">Try again</button>
                </div>
            }
            else if (Result is { Items.Count: 0 })
            {
                <p class="list-pad mgmt-muted">@EmptyText</p>
            }
            else if (Result is not null)
            {
                @foreach (var item in Result.Items)
                {
                    <a @key="item.BowlerId" class="list-row" href="@RowHref(item.BowlerId)"
                       aria-current="@(item.BowlerId == OpenBowlerId ? "true" : null)">
                        <b>@item.BowlerName</b>
                        @if (!string.IsNullOrWhiteSpace(item.UsbcId))
                        {
                            <span class="mgmt-usbc"><span class="sr-only">USBC ID </span>@item.UsbcId</span>
                        }
                        <span>@Place(item)</span>
                        @if (Reason(item) is { } reason)
                        {
                            <small>@reason</small>
                        }
                    </a>
                }
            }
        </ChildContent>
    </DelayedSkeleton>
</div>

<div class="list-pager">
    <ManagementPager PageNumber="@(Result?.PageNumber ?? 1)" PageSize="@(Result?.PageSize ?? 25)"
                     TotalItems="@(Result?.TotalItems ?? 0)" PageHref="@PageHref" AriaLabel="Bowler pages" />
</div>

@code {
    private CancellationTokenSource? _debounce;
    private string _term = string.Empty;

    [Parameter, EditorRequired]
    public string Filter { get; set; } = BowlerAddressFilterValues.Unverified;

    [Parameter]
    public BowlerAddressCountsResponse? Counts { get; set; }

    [Parameter, EditorRequired]
    public PaginationResponse<BowlerAddressListItemResponse>? Result { get; set; }

    [Parameter]
    public bool IsLoading { get; set; }

    [Parameter]
    public bool LoadFailed { get; set; }

    [Parameter]
    public bool IsSearching { get; set; }

    [Parameter]
    public string? OpenBowlerId { get; set; }

    [Parameter]
    public int DebounceMilliseconds { get; set; } = 300;

    [Parameter, EditorRequired]
    public Func<int, string> PageHref { get; set; } = default!;

    [Parameter, EditorRequired]
    public Func<string, string> RowHref { get; set; } = default!;

    [Parameter, EditorRequired]
    public EventCallback<string> OnFilterChanged { get; set; }

    [Parameter, EditorRequired]
    public EventCallback<string> OnSearch { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnRetry { get; set; }

    private string EmptyText
    {
        get
        {
            var isWorkQueue = Filter == BowlerAddressFilterValues.Unverified || Filter == BowlerAddressFilterValues.NotSent;
            return isWorkQueue && !IsSearching ? "Nothing is waiting." : "No bowlers match.";
        }
    }

    private static string Label(string name, int? count)
        => count is { } value ? name + " (" + value.ToString("N0", DisplayCulture.English) + ")" : name;

    private static string Place(BowlerAddressListItemResponse item)
    {
        if (string.IsNullOrWhiteSpace(item.City))
        {
            return "No city";
        }

        return string.IsNullOrWhiteSpace(item.Region) ? item.City : item.City + ", " + item.Region;
    }

    private static string? Reason(BowlerAddressListItemResponse item)
    {
        if (!item.IsNotSent)
        {
            return null;
        }

        return item.SoftwareSendStatus switch
        {
            "Failed" => "Sending failed",
            "TooLong" => "Too long for the software",
            "ChangedInSoftware" => "Changed in the software",
            "Pending" => "The send did not run",
            _ => null,
        };
    }

    private Task ChangeFilterAsync(string filter) => OnFilterChanged.InvokeAsync(filter);

    private async Task DebounceAsync()
    {
        CancelDebounce();

        if (DebounceMilliseconds > 0)
        {
            var debounce = _debounce = new CancellationTokenSource();

            try
            {
                await Task.Delay(DebounceMilliseconds, debounce.Token);
            }
            catch (OperationCanceledException)
            {
                return; // A newer keystroke replaced this search.
            }
        }

        await OnSearch.InvokeAsync(_term);
    }

    private void CancelDebounce()
    {
        _debounce?.Cancel();
        _debounce?.Dispose();
        _debounce = null;
    }

    public void Dispose() => CancelDebounce();
}
```

##### `src/Neba.Website.Server/Management/Bowlers/Addresses/BowlerAddressList.razor.css` (new)

```css
.list-filters {
    display: grid;
    gap: 0.5rem;
    padding: 0.75rem 1rem;
    border-bottom: 1px solid var(--neba-border);
}

.list-rows { flex: 1; max-height: 620px; overflow: auto; }
.list-pad { padding: 1rem; }

.list-row {
    display: grid;
    gap: 1px;
    padding: 0.625rem 1rem;
    border-bottom: 1px solid var(--neba-border);
    font-size: 0.875rem;
    color: inherit;
    text-decoration: none;
}

.list-row small { font-size: 0.8125rem; color: var(--neba-text-muted); }
.list-row:hover { background: rgba(62, 79, 217, 0.04); }

.list-row[aria-current="true"] {
    background: rgba(62, 79, 217, 0.08);
    box-shadow: inset 3px 0 var(--neba-blue-700);
}

.list-row:focus-visible { outline: 2px solid var(--neba-blue-500); outline-offset: -2px; }

.list-pager { padding: 0.625rem 1rem; border-top: 1px solid var(--neba-border); }

@media (max-width: 900px) {
    .list-rows { max-height: 260px; }
}
```

##### `src/Neba.Website.Server/Management/Bowlers/Addresses/BowlerAddressPanel.razor` (new)

```razor
@using Neba.Website.Server.Management.AddressChecking

<div class="panel-head">
    <h2 @ref="_heading" tabindex="-1">@Bowler.BowlerName</h2>
    @if (!string.IsNullOrWhiteSpace(Bowler.UsbcId))
    {
        <span class="mgmt-usbc"><span class="sr-only">USBC ID </span>@Bowler.UsbcId</span>
    }
    <span class="mgmt-pill @StatusClass">@StatusText</span>
</div>
<p class="mgmt-muted mgmt-small panel-now">
    Address now: @AddressText.OneLine(Bowler.Street, Bowler.Unit, Bowler.City, Bowler.Region, Bowler.PostalCode)
</p>

@if (Bowler.Country == AddressFormModel.Canada)
{
    <p class="mgmt-muted mgmt-small panel-line">Addresses outside the US are not sent to the software.</p>
}
else if (!Bowler.IsInSoftware)
{
    <p class="mgmt-muted mgmt-small panel-line">This bowler is not in the software, so the address is not sent.</p>
}
else if (Bowler.SoftwareSendStatus == "Pending" && !Bowler.IsNotSent)
{
    <p class="mgmt-muted mgmt-small panel-line" role="status">Waiting to be sent to the software.</p>
}
else if (SendFailure is { } failure)
{
    <div class="mgmt-note @failure.Class" role="status">
        <span>
            <b>Not sent to the software.</b> @failure.Text
            @if (CanVerify && failure.Advice is not null)
            {
                @(" " + failure.Advice)
            }
        </span>
        @if (CanVerify && Bowler.CanRetrySend)
        {
            <BlockableButton ButtonClass="neba-btn-sm neba-btn-secondary" BlockedReason="@ResendBlockedReason"
                             IsBusy="@IsResending" OnClick="OnResend">
                @(IsResending ? "Trying..." : "Try again")
            </BlockableButton>
        }
    </div>
}

@if (!CanVerify)
{
    <dl class="mgmt-facts">
        <dt>Street</dt><dd>@OrNone(Bowler.Street)</dd>
        <dt>Unit</dt><dd>@OrNone(Bowler.Unit)</dd>
        <dt>City</dt><dd>@OrNone(Bowler.City)</dd>
        <dt>State or province</dt><dd>@OrNone(Bowler.Region)</dd>
        <dt>ZIP or postal code</dt><dd>@OrNone(AddressText.PostalCode(Bowler.PostalCode))</dd>
    </dl>
}
else
{
    @if (Notice is not null)
    {
        <div class="mgmt-note mgmt-note-bad" role="alert">
            <span>
                @if (Notice.Heading is not null)
                {
                    <b>@Notice.Heading </b>
                }
                @Notice.Text
            </span>
            @if (Notice.OfferReload)
            {
                <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnReload">Reload</button>
            }
        </div>
    }

    @if (RegionsFailed)
    {
        <div class="mgmt-note mgmt-note-bad" role="alert">
            <span>The states and provinces could not be loaded.</span>
            <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnRetryRegions">Try again</button>
        </div>
    }

    <EditForm EditContext="_editContext" OnSubmit="LookUpAsync">
        <AddressFields Model="@_model" IdPrefix="bowler" UsStates="@UsStates" CanadianProvinces="@CanadianProvinces"
                       UnitWarning="@UnitWarningText" OnUnitChanged="NotifyEditStateAsync"
                       OnLookupFieldChanged="LookupFieldChangedAsync" />
        <div class="mgmt-actions">
            <button type="submit" class="neba-btn @(HasRun ? "neba-btn-secondary" : "neba-btn-primary")"
                    disabled="@IsLookingUp" aria-busy="@(IsLookingUp ? "true" : "false")">
                @(IsLookingUp ? "Looking up..." : "Look up")
            </button>
        </div>
    </EditForm>

    <p class="sr-only" role="status" aria-live="polite">@Lookup.Announcement</p>

    <div class="panel-found">
        @if (Lookup.Status == AddressLookupStatus.Rejected)
        {
            <div class="mgmt-note mgmt-note-warn" role="alert">@Lookup.Message</div>
        }
        else if (HasRun)
        {
            var isUnavailable = Lookup.Status == AddressLookupStatus.Unavailable;

            @if (isUnavailable)
            {
                <div class="mgmt-note mgmt-note-bad" role="alert">
                    <span><b>Lookup isn't available right now.</b> You can try again, or save what you typed and check it later.</span>
                </div>
            }

            <AddressMatchList Legend="@(isUnavailable ? "Save without a match" : "Possible matches")" Name="bowler-match"
                              Matches="@Lookup.Matches" SelectedToken="@_selectedToken" Unit="@_model.UnitOrNull"
                              PartialReason="Only part of the address matched, so it can't be saved as verified."
                              NotSelectableReason="This result can't be saved as verified."
                              EmptyText="@(isUnavailable ? null : "No matches. Check the spelling and look up again.")"
                              OnSelected="PickMatchAsync">
                <label class="mgmt-match">
                    <input type="radio" name="bowler-match" value="typed" checked="@_keepTyped" @onchange="PickTypedAsync" />
                    <span>
                        <b>Keep what I typed</b><br />
                        <span class="mgmt-muted">
                            @(IsVerifiedUnchanged
                                ? "This is already the verified address, so keeping it changes nothing."
                                : "Saves the address as not verified.")
                        </span>
                    </span>
                    <span></span>
                </label>
                @if (OffersCannotBeVerified)
                {
                    <label class="mgmt-choice-aside">
                        <input type="checkbox" @bind="_cannotBeVerified" @bind:after="NotifyEditStateAsync" />
                        <span><b>This address can't be verified.</b> Take it off the unverified count. A new address from the software puts it back.</span>
                    </label>
                }
            </AddressMatchList>

            <div class="mgmt-actions">
                <BlockableButton BlockedReason="@(HasChoice ? null : "Choose a match, or keep what you typed.")" OnClick="SaveAsync">
                    @(IsSaving ? "Saving..." : "Save")
                </BlockableButton>
                <button type="button" class="neba-btn neba-btn-secondary" disabled="@IsSaving" @onclick="OnSkip">Skip</button>
            </div>
        }
    </div>
}
```

##### `src/Neba.Website.Server/Management/Bowlers/Addresses/BowlerAddressPanel.razor.cs` (new)

```csharp
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.Website.Server.Management.Bowlers.Addresses;

/// <summary>One bowler's address and the work on it. Key it by load, so each load starts clean.</summary>
public sealed partial class BowlerAddressPanel : ComponentBase, IDisposable
{
    private AddressFormModel _loaded = default!;
    private AddressFormModel _model = default!;
    private EditContext _editContext = default!;
    private ValidationMessageStore _messages = default!;
    private AddressLookupState? _seenLookup;
    private AddressEditState _reported;
    private ElementReference _heading;
    private string? _selectedToken;
    private bool _keepTyped;
    private bool _cannotBeVerified;
    private bool _warnUnit;

    [Parameter, EditorRequired] public BowlerAddressResponse Bowler { get; set; } = default!;
    [Parameter, EditorRequired] public bool CanVerify { get; set; }
    [Parameter, EditorRequired] public AddressLookupState Lookup { get; set; } = AddressLookupState.NotRun;
    [Parameter, EditorRequired] public IReadOnlyList<RegionOption>? UsStates { get; set; }
    [Parameter, EditorRequired] public IReadOnlyList<RegionOption>? CanadianProvinces { get; set; }
    [Parameter] public bool RegionsFailed { get; set; }
    [Parameter] public DateTimeOffset? SendStatusLocalTime { get; set; }
    [Parameter] public AddressNotice? Notice { get; set; }
    [Parameter] public bool IsSaving { get; set; }
    [Parameter] public bool IsResending { get; set; }

    /// <summary>Moves focus, and so the phone's scroll, to the heading on first render.</summary>
    [Parameter] public bool FocusHeading { get; set; }

    [Parameter, EditorRequired] public EventCallback<LookUpAddressRequest> OnLookUp { get; set; }
    [Parameter, EditorRequired] public EventCallback OnLookupCleared { get; set; }
    [Parameter, EditorRequired] public EventCallback<SaveBowlerAddressInput> OnSave { get; set; }
    [Parameter, EditorRequired] public EventCallback OnSkip { get; set; }
    [Parameter, EditorRequired] public EventCallback OnResend { get; set; }
    [Parameter, EditorRequired] public EventCallback OnReload { get; set; }
    [Parameter, EditorRequired] public EventCallback OnRetryRegions { get; set; }
    [Parameter, EditorRequired] public EventCallback<AddressEditState> OnEditStateChanged { get; set; }

    private bool IsLookingUp => Lookup.Status == AddressLookupStatus.Running;
    private bool HasRun => Lookup.Status is AddressLookupStatus.Completed or AddressLookupStatus.Unavailable;
    private bool HasChoice => _keepTyped || _selectedToken is not null;
    private bool IsVerifiedUnchanged => Bowler.Latitude is not null && _model.HasSameAddressText(_loaded);

    // A resend reloads the bowler, which would drop whatever the form holds, a picked choice included.
    private string? ResendBlockedReason
        => _reported == AddressEditState.Clean ? null : "Save your changes before trying again.";

    private bool OffersCannotBeVerified
        => Lookup.Status == AddressLookupStatus.Completed && _keepTyped && !IsVerifiedUnchanged;

    private string? UnitWarningText
        => _warnUnit
            ? "The street you typed names a unit that this match leaves out. Put it in Unit if it belongs to the address."
            : null;

    private string StatusText
    {
        get
        {
            if (Bowler.Latitude is not null)
            {
                return "Verified";
            }

            if (string.IsNullOrWhiteSpace(Bowler.Street))
            {
                return "No address";
            }

            return Bowler.CannotBeVerified ? "Can't be verified" : "Not verified";
        }
    }

    private string? StatusClass
        => StatusText switch
        {
            "Verified" => "mgmt-pill-good",
            "Not verified" => "mgmt-pill-warn",
            _ => null,
        };

    private (string Class, string Text, string? Advice)? SendFailure
        => Bowler.SoftwareSendStatus switch
        {
            "Failed" => ("mgmt-note-bad", FailedText, null),
            "Pending" when Bowler.IsNotSent => ("mgmt-note-bad", "The send did not run.", null),
            "TooLong" => ("mgmt-note-warn", "Street and unit, or city, is too long for the software.",
                "Shorten them and save again, or fix it in the software."),
            "ChangedInSoftware" => ("mgmt-note-warn", "The address there changed first.",
                "If the next sync does not bring it here, fix it in the software."),
            _ => null,
        };

    private string FailedText
        => SendStatusLocalTime is { } at
            ? "Sending failed. It was last tried on " + at.ToString("MMM d, yyyy", DisplayCulture.English)
                + " at " + at.ToString("h:mm tt", DisplayCulture.English) + "."
            : "Sending failed.";

    protected override void OnInitialized()
    {
        _loaded = AddressFormModel.From(Bowler);
        _model = _loaded.Copy();
        _editContext = new EditContext(_model);
        _messages = new ValidationMessageStore(_editContext);
        _editContext.OnFieldChanged += HandleFieldChanged;
    }

    protected override async Task OnParametersSetAsync()
    {
        if (!ReferenceEquals(Lookup, _seenLookup))
        {
            _seenLookup = Lookup;
            _selectedToken = null;
            _keepTyped = false;
            _cannotBeVerified = false;
            _warnUnit = false;
            await NotifyEditStateAsync();
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && FocusHeading)
        {
            await _heading.FocusAsync();
        }
    }

    private static string OrNone(string? value) => string.IsNullOrWhiteSpace(value) ? "None" : value;

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs args)
    {
        _messages.Clear(args.FieldIdentifier);
        _editContext.NotifyValidationStateChanged();
    }

    private bool Show(IReadOnlyList<AddressFieldError> errors)
    {
        _messages.Clear();

        foreach (var error in errors)
        {
            _messages.Add(_editContext.Field(error.FieldName), error.Message);
        }

        _editContext.NotifyValidationStateChanged();
        return errors.Count == 0;
    }

    private Task LookUpAsync()
        => !IsLookingUp && Show(_model.ValidateForLookUp())
            ? OnLookUp.InvokeAsync(_model.ToLookUpRequest())
            : Task.CompletedTask;

    private async Task LookupFieldChangedAsync()
    {
        if (Lookup.Status != AddressLookupStatus.NotRun)
        {
            await OnLookupCleared.InvokeAsync();
        }

        await NotifyEditStateAsync();
    }

    private Task PickMatchAsync(AddressMatchResponse match)
    {
        _selectedToken = match.MatchToken;
        _keepTyped = false;
        _cannotBeVerified = false;
        _warnUnit = UnitMarkers.IsMissingFromMatch(_model.Street, match.Street);
        return NotifyEditStateAsync();
    }

    private Task PickTypedAsync()
    {
        _selectedToken = null;
        _keepTyped = true;
        _cannotBeVerified = Bowler.CannotBeVerified;
        _warnUnit = false;
        return NotifyEditStateAsync();
    }

    private Task SaveAsync()
    {
        if (IsSaving || !HasChoice || (_keepTyped && !Show(_model.ValidateForKeepTyped())))
        {
            return Task.CompletedTask;
        }

        // Without the checkbox, an unchanged address keeps its mark.
        var cannotBeVerified = OffersCannotBeVerified
            ? _cannotBeVerified
            : Bowler.CannotBeVerified && _model.HasSameAddressText(_loaded);

        return OnSave.InvokeAsync(new SaveBowlerAddressInput
        {
            Version = Bowler.Version,
            Unit = _model.UnitOrNull,
            MatchToken = _keepTyped ? null : _selectedToken,
            Typed = _keepTyped ? _model.ToTypedInput() : null,
            CannotBeVerified = _keepTyped && cannotBeVerified,
        });
    }

    private Task NotifyEditStateAsync()
    {
        var state = AddressEditState.Clean;

        if (!_model.Matches(_loaded))
        {
            state = AddressEditState.TextEdited;
        }
        else if (HasChoice)
        {
            state = AddressEditState.ChoiceOnly;
        }

        if (state == _reported)
        {
            return Task.CompletedTask;
        }

        _reported = state;
        return OnEditStateChanged.InvokeAsync(state);
    }

    public void Dispose() => _editContext.OnFieldChanged -= HandleFieldChanged;
}
```

##### `src/Neba.Website.Server/Management/Bowlers/Addresses/BowlerAddressPanel.razor.css` (new)

```css
.panel-head { display: flex; flex-wrap: wrap; gap: 0.625rem; align-items: center; }
.panel-head h2 { margin: 0; font: 700 1.0625rem/1.2 var(--neba-font-display); }
.panel-now { margin: 0.25rem 0 1rem; }
.panel-line { margin: 0 0 1rem; }
.panel-found { margin-top: 1.125rem; }
```

#### D. Bowling Centers


##### `src/Neba.Website.Server/Management/BowlingCenters/BowlingCenterList.razor` (new)

```razor
@page "/management/bowling-centers"
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts
@using Neba.Api.Contracts.BowlingCenters
@using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords
@using Neba.Website.Server.Management.BowlingCenters
@using Neba.Website.Server.Services
@attribute [Authorize(Policy = BowlingCentersModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))
@implements IDisposable

@inject ApiExecutor Executor
@inject IBowlingCentersApi CentersApi
@inject NavigationManager Navigation

<PageTitle>Bowling Centers - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Bowling Centers" Description="Every center, open or closed" HelpDocName="verify-bowling-center-address" />

<div class="centers-tools">
    <input type="search" class="neba-input centers-search" aria-label="Search by name" placeholder="Search by name"
           autocomplete="off" @bind="_term" @bind:event="oninput" @bind:after="DebounceAsync" />
    <span class="centers-range mgmt-muted mgmt-small">@Range</span>
</div>

<DelayedSkeleton IsLoading="@(_isLoading && _list is null)" Label="Loading bowling centers">
    <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></div></Skeleton>
    <ChildContent>
        @if (_hasFailed)
        {
            <div class="mgmt-sheet centers-empty" role="alert">
                <h2>Bowling centers could not be loaded</h2>
                <button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadAsync">Try again</button>
            </div>
        }
        else if (_list is { Items.Count: 0 })
        {
            <div class="mgmt-sheet centers-empty"><p class="mgmt-muted">No bowling centers match.</p></div>
        }
        else if (_list is not null)
        {
            <div class="mgmt-sheet centers-scroll" aria-busy="@(_isLoading ? "true" : "false")">
                <table class="neba-table neba-data-table centers-table">
                    <thead>
                        <tr>
                            <th scope="col">Name</th>
                            <th scope="col">City</th>
                            <th scope="col">State</th>
                            <th scope="col">Status</th>
                        </tr>
                    </thead>
                    <tbody>
                        @foreach (var center in _list.Items)
                        {
                            <tr @key="center.CertificationNumber">
                                <td>
                                    <a class="neba-link font-semibold" href="@BowlingCentersModule.RecordHref(center.CertificationNumber)">@center.Name</a>
                                    @if (center.Status == "Closed")
                                    {
                                        <span class="mgmt-pill centers-tag">Closed</span>
                                    }
                                </td>
                                <td>@center.City</td>
                                <td>@center.Region</td>
                                <td><span class="mgmt-pill @BowlingCentersModule.StatusPillClass(center.Status)">@center.Status</span></td>
                            </tr>
                        }
                    </tbody>
                </table>
            </div>
        }
    </ChildContent>
</DelayedSkeleton>

<div class="centers-pager">
    <ManagementPager PageNumber="@PageNumber" PageSize="PageSize" TotalItems="@(_list?.TotalItems ?? 0)"
                     PageHref="@PageHref" ShowPageNumber="true" AriaLabel="Bowling center pages" />
</div>

@code {
    private const int PageSize = 25;

    private CancellationTokenSource? _work;
    private CancellationTokenSource? _debounce;
    private PaginationResponse<BowlingCenterRecordSummaryResponse>? _list;
    private int? _loadedPage;
    private string _term = string.Empty;
    private bool _isLoading = true;
    private bool _hasFailed;

    [SupplyParameterFromQuery(Name = "page")]
    public int? Page { get; set; }

    [Parameter]
    public int SearchDebounceMilliseconds { get; set; } = 300;

    private int PageNumber => Page is > 0 ? Page.Value : 1;

    private string Range => _list is null ? string.Empty : ManagementPager.RangeText(_list.PageNumber, PageSize, _list.TotalItems);

    // On the way to another portal page, this one still hears the new address.
    protected override Task OnParametersSetAsync()
        => !IsAtThisPage() || _loadedPage == PageNumber ? Task.CompletedTask : LoadAsync();

    private bool IsAtThisPage()
        => string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, BowlingCentersModule.Route, StringComparison.OrdinalIgnoreCase);

    private static string PageHref(int page)
        => page > 1 ? BowlingCentersModule.Route + "?page=" + page : BowlingCentersModule.Route;

    private async Task LoadAsync()
    {
        Cancel(ref _work);
        _work = new CancellationTokenSource();
        var token = _work.Token;
        var page = PageNumber;
        var search = string.IsNullOrWhiteSpace(_term) ? null : _term.Trim();
        _loadedPage = page;
        _isLoading = true;
        _hasFailed = false;

        var result = await Executor.ExecuteAsync(
            "BowlingCenters", "ListBowlingCenterRecords",
            ct => CentersApi.ListBowlingCenterRecordsAsync(search, page, PageSize, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _isLoading = false;

        if (result.IsError)
        {
            _hasFailed = true;
            _list = null;
            return;
        }

        var lastPage = Math.Max(result.Value.TotalPages, 1);

        if (page > lastPage)
        {
            _list = null;
            Navigation.NavigateTo(PageHref(lastPage), replace: true);
            return;
        }

        _list = result.Value;
    }

    private async Task DebounceAsync()
    {
        Cancel(ref _debounce);

        if (SearchDebounceMilliseconds > 0)
        {
            var debounce = _debounce = new CancellationTokenSource();

            try
            {
                await Task.Delay(SearchDebounceMilliseconds, debounce.Token);
            }
            catch (OperationCanceledException)
            {
                return; // A newer keystroke replaced this search.
            }
        }

        if (PageNumber != 1)
        {
            Navigation.NavigateTo(BowlingCentersModule.Route, replace: true);
            return;
        }

        await LoadAsync();
    }

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }

    public void Dispose()
    {
        Cancel(ref _work);
        Cancel(ref _debounce);
    }
}
```

##### `src/Neba.Website.Server/Management/BowlingCenters/BowlingCenterList.razor.css` (new)

```css
.centers-tools { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; margin-bottom: 0.75rem; }
.centers-search { flex: 1 1 220px; max-width: 320px; }
.centers-range { margin-left: auto; }
.centers-scroll { overflow-x: auto; }
.centers-table { font-size: 0.875rem; }
.centers-empty { display: grid; gap: 0.75rem; justify-items: center; padding: 2.75rem 1.125rem; text-align: center; }
.centers-pager { margin-top: 0.75rem; }
.centers-tag { display: none; margin-left: 0.375rem; }

/* The width at which neba-data-table changes layout. Name takes the room its short first column usually leaves. */
@media (max-width: 767px) {
    .centers-table {
        --neba-data-table-first-col: minmax(0, 2.4fr);
        --neba-data-table-detail-left: 1 / 3;
        --neba-data-table-detail-inset: 1rem;
    }

    .centers-tag { display: inline-flex; }

    /* In a tapped row's detail the pill would otherwise fill the cell. */
    .centers-table td:nth-child(4) .mgmt-pill { width: fit-content; }
}
```

##### `src/Neba.Website.Server/Management/BowlingCenters/BowlingCenterRecord.razor` (new)

```razor
@page "/management/bowling-centers/{CertificationNumber}"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Contact
@using Neba.Website.Server.Management.AddressChecking
@using Neba.Website.Server.Management.BowlingCenters
@attribute [Authorize(Policy = BowlingCentersModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>@(_center?.Name ?? "Bowling Center") - BowlNEBA</PageTitle>

<p class="mgmt-small record-back"><a class="neba-link" href="@BowlingCentersModule.Route">Back to Bowling Centers</a></p>

<ManagementPageHeader Title="@(_center?.Name ?? "Bowling center")" HelpDocName="verify-bowling-center-address" />

<DelayedSkeleton IsLoading="@(_status == RecordStatus.Loading)" Label="Loading the bowling center">
    <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Text" Rows="8" /></div></Skeleton>
    <ChildContent>
        @if (_status == RecordStatus.NotFound)
        {
            <p role="status">Bowling center not found.</p>
        }
        else if (_status == RecordStatus.Failed)
        {
            <div class="mgmt-note mgmt-note-bad" role="alert">
                <span>This bowling center could not be loaded.</span>
                <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadAsync">Try again</button>
            </div>
        }
        else if (_center is not null)
        {
            <div class="record">
                <div class="record-main">
                    <section class="mgmt-sheet mgmt-pad">
                        @if (_isChecking)
                        {
                            <CenterAddressCheck @key="_checkKey" Center="@_center" Lookup="@_lookup" UsStates="@_usStates"
                                                RegionsFailed="@_regionsFailed" Notice="@_notice" IsSaving="@_isSaving"
                                                OnLookUp="LookUpAsync" OnLookupCleared="ClearLookup" OnSave="SaveAsync"
                                                OnCancel="Cancel" OnReload="ReloadFormAsync" OnRetryRegions="LoadRegionsAsync"
                                                OnEditStateChanged="@(state => _editState = state)" />
                        }
                        else
                        {
                            <div class="record-top">
                                <h2>Address</h2>
                                @if (_canVerify)
                                {
                                    <button type="button" class="neba-btn neba-btn-primary" @onclick="CheckAddressAsync">Check address</button>
                                }
                            </div>
                            <p class="record-address">
                                @AddressText.StreetLine(_center.Street, _center.Unit)<br />
                                @AddressText.Locality(_center.City, _center.Region, _center.PostalCode)
                            </p>
                            <dl class="mgmt-facts">
                                <dt>Latitude</dt><dd>@Coordinate(_center.Latitude)</dd>
                                <dt>Longitude</dt><dd>@Coordinate(_center.Longitude)</dd>
                            </dl>
                        }
                    </section>
                    <section class="mgmt-sheet mgmt-pad">
                        <h2>Lanes</h2>
                        <table class="neba-table record-lanes">
                            <thead>
                                <tr><th scope="col">First lane</th><th scope="col">Last lane</th><th scope="col">Pin fall</th></tr>
                            </thead>
                            <tbody>
                                @foreach (var range in _center.LaneRanges)
                                {
                                    <tr><td>@range.StartLane</td><td>@range.EndLane</td><td>@range.PinFallType</td></tr>
                                }
                            </tbody>
                        </table>
                    </section>
                </div>
                <aside class="mgmt-sheet mgmt-pad record-facts" aria-label="Facts">
                    <h2>Facts</h2>
                    <dl>
                        <dt>Status</dt>
                        <dd><span class="mgmt-pill @BowlingCentersModule.StatusPillClass(_center.Status)">@_center.Status</span></dd>
                        <dt>Certification</dt>
                        <dd>@CertificationText</dd>
                        @foreach (var phone in _center.PhoneNumbers)
                        {
                            <dt>@(phone.PhoneNumberType == "Fax" ? "Fax" : "Phone")</dt>
                            <dd>@PhoneNumberFormatter.FormatForDisplay(phone.PhoneNumber)</dd>
                        }
                        <dt>Email</dt>
                        <dd>
                            @if (string.IsNullOrWhiteSpace(_center.EmailAddress))
                            {
                                <text>None</text>
                            }
                            else
                            {
                                <a class="neba-link" href="@("mailto:" + _center.EmailAddress)">@_center.EmailAddress</a>
                            }
                        </dd>
                        <dt>Website</dt>
                        <dd>
                            @if (WebsiteUri is { } website)
                            {
                                <a class="neba-link" href="@website.AbsoluteUri" target="_blank" rel="noopener noreferrer">@website.Host</a>
                            }
                            else
                            {
                                @(string.IsNullOrWhiteSpace(_center.Website) ? "None" : _center.Website)
                            }
                        </dd>
                    </dl>
                </aside>
            </div>
        }
    </ChildContent>
</DelayedSkeleton>

<DirtyFormGuard IsDirty="@(_editState != AddressEditState.Clean)" />

<ConfirmActionModal IsOpen="@_isConfirmingCancel" Title="Discard unsaved changes?"
                    Message="The address you were checking has not been saved."
                    ConfirmLabel="Discard" CancelLabel="Keep editing"
                    OnConfirm="CloseForm" OnCancel="@(() => _isConfirmingCancel = false)" />
```

##### `src/Neba.Website.Server/Management/BowlingCenters/BowlingCenterRecord.razor.cs` (new)

```csharp
using System.Globalization;

using ErrorOr;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management.AddressChecking;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.ReferenceData;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.BowlingCenters;

public sealed partial class BowlingCenterRecord : ComponentBase, IDisposable
{
    private enum RecordStatus { Loading, Loaded, NotFound, Failed }

    private CancellationTokenSource? _loadWork;
    private CancellationTokenSource? _lookupWork;
    private bool _isDisposed;

    private string? _loadedNumber;
    private BowlingCenterRecordResponse? _center;
    private RecordStatus _status;
    private bool _canVerify;
    private bool _isChecking;
    private int _checkKey;
    private bool _isSaving;
    private bool _isConfirmingCancel;
    private AddressLookupState _lookup = AddressLookupState.NotRun;
    private AddressEditState _editState;
    private AddressNotice? _notice;
    private IReadOnlyList<RegionOption>? _usStates;
    private bool _regionsFailed;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IBowlingCentersApi CentersApi { get; set; } = default!;
    [Inject] private IAddressLookupsApi LookupsApi { get; set; } = default!;
    [Inject] private IReferenceDataService ReferenceData { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    [Inject] private AuthenticationStateProvider Authentication { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;

    [Parameter]
    public string CertificationNumber { get; set; } = string.Empty;

    // A number starting with x is an internal placeholder.
    private string CertificationText
        => _center!.CertificationNumber.StartsWith('x') || _center.CertificationNumber.StartsWith('X')
            ? string.Empty
            : _center.CertificationNumber;

    private Uri? WebsiteUri
        => Uri.TryCreate(_center?.Website, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? uri
                : null;

    private static string Coordinate(double value) => value.ToString("F5", CultureInfo.InvariantCulture);

    protected override async Task OnInitializedAsync()
    {
        var state = await Authentication.GetAuthenticationStateAsync();
        var result = await Authorization.AuthorizeAsync(state.User, Permissions.VerifyBowlingCenterAddress.PolicyName);
        _canVerify = result.Succeeded;
    }

    protected override async Task OnParametersSetAsync()
    {
        if (_loadedNumber != CertificationNumber)
        {
            _center = null;
            CloseForm();
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        var token = Restart(ref _loadWork);
        var number = _loadedNumber = CertificationNumber;
        _status = RecordStatus.Loading;

        var result = await Executor.ExecuteAsync(
            "BowlingCenters", "GetBowlingCenterRecord", ct => CentersApi.GetBowlingCenterRecordAsync(number, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _center = null;
            _status = result.FirstError.Type == ErrorType.NotFound ? RecordStatus.NotFound : RecordStatus.Failed;
            return;
        }

        _center = result.Value;
        _status = RecordStatus.Loaded;
    }

    private async Task CheckAddressAsync()
    {
        OpenForm();

        if (_usStates is null)
        {
            await LoadRegionsAsync();
        }
    }

    private void OpenForm()
    {
        CloseForm();
        _isChecking = true;
        _checkKey++;
    }

    private void CloseForm()
    {
        ClearLookup();
        _isChecking = false;
        _isConfirmingCancel = false;
        _editState = AddressEditState.Clean;
        _notice = null;
    }

    private void Cancel()
    {
        if (_editState == AddressEditState.Clean)
        {
            CloseForm();
            return;
        }

        _isConfirmingCancel = true;
    }

    private async Task ReloadFormAsync()
    {
        CloseForm();
        await LoadAsync();

        if (_center is not null)
        {
            OpenForm();
        }
    }

    private async Task LoadRegionsAsync()
    {
        _regionsFailed = false;
        var result = await ReferenceData.GetUsStatesAsync();
        _usStates = result.IsError ? null : [.. result.Value.Select(state => new RegionOption(state.Code, state.Name))];
        _regionsFailed = result.IsError;
    }

    private async Task LookUpAsync(LookUpAddressRequest request)
    {
        var token = Restart(ref _lookupWork);
        _lookup = AddressLookupState.Running;
        _notice = null;

        var result = await Executor.ExecuteAsync(
            "AddressLookups", "LookUpAddress", ct => LookupsApi.LookUpAddressAsync(request, ct), token);

        if (!token.IsCancellationRequested)
        {
            _lookup = AddressLookupState.From(result);
        }
    }

    private void ClearLookup()
    {
        Stop(ref _lookupWork);
        _lookup = AddressLookupState.NotRun;
    }

    private async Task SaveAsync(SaveBowlingCenterAddressInput input)
    {
        if (_isSaving || _center is not { } center)
        {
            return;
        }

        _isSaving = true;
        _notice = null;
        var request = new SaveBowlingCenterAddressRequest { CertificationNumber = center.CertificationNumber, Address = input };

        var result = await Executor.ExecuteAsync(
            "BowlingCenters", "SaveBowlingCenterAddress",
            ct => CentersApi.SaveBowlingCenterAddressAsync(center.CertificationNumber, request, ct));

        if (_isDisposed)
        {
            return;
        }

        _isSaving = false;

        if (!result.IsError)
        {
            CloseForm();
            Toasts.Show("Address saved", center.Name + "'s address was saved.", NotifySeverity.Success);
            await LoadAsync();
            return;
        }

        switch (result.FirstError.Type)
        {
            case ErrorType.Conflict:
                await ReloadFormAsync();
                _notice = new("Someone else saved this center first.", "It has been reloaded. Look up again.");
                break;
            case ErrorType.NotFound:
                CloseForm();
                _center = null;
                _status = RecordStatus.NotFound;
                break;
            case ErrorType.Validation:
                ClearLookup();
                _notice = new(null, result.FirstError.Description);
                break;
            default:
                _notice = new(null, "The save may or may not have gone through. Reload to check.", OfferReload: true);
                break;
        }
    }

    private static CancellationToken Restart(ref CancellationTokenSource? source)
    {
        Stop(ref source);
        source = new CancellationTokenSource();
        return source.Token;
    }

    private static void Stop(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }

    public void Dispose()
    {
        _isDisposed = true;
        Stop(ref _loadWork);
        Stop(ref _lookupWork);
    }
}
```

##### `src/Neba.Website.Server/Management/BowlingCenters/BowlingCenterRecord.razor.css` (new)

```css
.record-back { margin-bottom: 0.5rem; }
.record { display: grid; grid-template-columns: minmax(0, 2fr) minmax(0, 1fr); gap: 1.125rem; align-items: start; }
.record-main { display: grid; gap: 1.125rem; }
.record h2 { margin: 0; font: 700 1.0625rem/1.2 var(--neba-font-display); }
.record-top { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; justify-content: space-between; }
.record-address { margin: 0.625rem 0 0.75rem; font-size: 1rem; line-height: 1.5; }
.record-lanes { margin-top: 0.5rem; font-size: 0.875rem; }
.record-facts dl { display: grid; grid-template-columns: max-content 1fr; gap: 0.5625rem 0.875rem; margin: 0.75rem 0 0; font-size: 0.875rem; }
.record-facts dt { color: var(--neba-text-muted); }
.record-facts dd { margin: 0; text-align: right; font-weight: 500; overflow-wrap: anywhere; }

@media (max-width: 1000px) {
    .record { grid-template-columns: minmax(0, 1fr); }
}
```

##### `src/Neba.Website.Server/Management/BowlingCenters/CenterAddressCheck.razor` (new)

```razor
@using Neba.Api.Contracts.AddressLookups.LookUpAddress
@using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord
@using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress
@using Neba.Website.Server.Management.AddressChecking
@implements IDisposable

<h2>Check address</h2>

@if (Notice is not null)
{
    <div class="mgmt-note mgmt-note-bad check-gap" role="alert">
        <span>
            @if (Notice.Heading is not null)
            {
                <b>@Notice.Heading </b>
            }
            @Notice.Text
        </span>
        @if (Notice.OfferReload)
        {
            <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnReload">Reload</button>
        }
    </div>
}

@if (RegionsFailed)
{
    <div class="mgmt-note mgmt-note-bad check-gap" role="alert">
        <span>The states could not be loaded.</span>
        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnRetryRegions">Try again</button>
    </div>
}

<div class="check-gap">
    <EditForm EditContext="_editContext" OnSubmit="LookUpAsync">
        <AddressFields Model="@_model" IdPrefix="center" UsStates="@UsStates" ShowCountry="false" UnitWarning="@UnitWarningText"
                       OnUnitChanged="NotifyEditStateAsync" OnLookupFieldChanged="LookupFieldChangedAsync" />
        <div class="mgmt-actions">
            <button type="submit" class="neba-btn @(Lookup.Status == AddressLookupStatus.NotRun ? "neba-btn-primary" : "neba-btn-secondary")"
                    disabled="@IsLookingUp" aria-busy="@(IsLookingUp ? "true" : "false")">
                @(IsLookingUp ? "Looking up..." : "Look up")
            </button>
        </div>
    </EditForm>
</div>

<p class="sr-only" role="status" aria-live="polite">@Lookup.Announcement</p>

@if (Lookup.Status == AddressLookupStatus.Unavailable)
{
    <div class="mgmt-note mgmt-note-bad check-gap" role="alert">
        <span><b>Lookup isn't available right now.</b> Try again in a few minutes.</span>
    </div>
}
else if (Lookup.Status == AddressLookupStatus.Rejected)
{
    <div class="mgmt-note mgmt-note-warn check-gap" role="alert">@Lookup.Message</div>
}
else if (Lookup.Status == AddressLookupStatus.Completed && Lookup.Matches.Count == 0)
{
    <p class="mgmt-muted check-gap">No matches. Check the spelling and look up again.</p>
}
else if (Lookup.Status == AddressLookupStatus.Completed)
{
    <div class="check-gap">
        <AddressMatchList Legend="Possible matches" Name="center-match" Matches="@Lookup.Matches"
                          SelectedToken="@_selectedToken" Unit="@_model.UnitOrNull"
                          PartialReason="Only part of the address matched. A center needs a full match."
                          NotSelectableReason="This result can't be saved. A center needs a full match."
                          OnSelected="PickAsync" />
    </div>
}

<div class="mgmt-actions">
    <BlockableButton BlockedReason="@BlockedReason" OnClick="SaveAsync">@(IsSaving ? "Saving..." : "Save")</BlockableButton>
    <button type="button" class="neba-btn neba-btn-secondary" disabled="@IsSaving" @onclick="OnCancel">Cancel</button>
</div>

@code {
    private AddressFormModel _loaded = default!;
    private AddressFormModel _model = default!;
    private EditContext _editContext = default!;
    private ValidationMessageStore _messages = default!;
    private AddressLookupState? _seenLookup;
    private AddressEditState _reported;
    private string? _selectedToken;
    private bool _warnUnit;

    [Parameter, EditorRequired] public BowlingCenterRecordResponse Center { get; set; } = default!;
    [Parameter, EditorRequired] public AddressLookupState Lookup { get; set; } = AddressLookupState.NotRun;
    [Parameter, EditorRequired] public IReadOnlyList<RegionOption>? UsStates { get; set; }
    [Parameter] public bool RegionsFailed { get; set; }
    [Parameter] public AddressNotice? Notice { get; set; }
    [Parameter] public bool IsSaving { get; set; }
    [Parameter, EditorRequired] public EventCallback<LookUpAddressRequest> OnLookUp { get; set; }
    [Parameter, EditorRequired] public EventCallback OnLookupCleared { get; set; }
    [Parameter, EditorRequired] public EventCallback<SaveBowlingCenterAddressInput> OnSave { get; set; }
    [Parameter, EditorRequired] public EventCallback OnCancel { get; set; }
    [Parameter, EditorRequired] public EventCallback OnReload { get; set; }
    [Parameter, EditorRequired] public EventCallback OnRetryRegions { get; set; }
    [Parameter, EditorRequired] public EventCallback<AddressEditState> OnEditStateChanged { get; set; }

    private bool IsLookingUp => Lookup.Status == AddressLookupStatus.Running;

    private string? UnitWarningText
        => _warnUnit
            ? "The street you typed names a unit that this match leaves out. Put it in Unit if it belongs to the address."
            : null;

    private string? BlockedReason
    {
        get
        {
            if (_selectedToken is not null)
            {
                return null;
            }

            var canStillPick = Lookup.Status is AddressLookupStatus.NotRun or AddressLookupStatus.Running
                || Lookup.Matches.Any(match => match.CanBeSelected);

            return canStillPick ? "Look up and choose a match to save." : "Nothing here can be saved yet.";
        }
    }

    protected override void OnInitialized()
    {
        _loaded = AddressFormModel.From(Center);
        _model = _loaded.Copy();
        _editContext = new EditContext(_model);
        _messages = new ValidationMessageStore(_editContext);
        _editContext.OnFieldChanged += HandleFieldChanged;
    }

    protected override async Task OnParametersSetAsync()
    {
        if (!ReferenceEquals(Lookup, _seenLookup))
        {
            _seenLookup = Lookup;
            _selectedToken = null;
            _warnUnit = false;
            await NotifyEditStateAsync();
        }
    }

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs args)
    {
        _messages.Clear(args.FieldIdentifier);
        _editContext.NotifyValidationStateChanged();
    }

    private Task LookUpAsync()
    {
        if (IsLookingUp)
        {
            return Task.CompletedTask;
        }

        var errors = _model.ValidateForLookUp();
        _messages.Clear();

        foreach (var error in errors)
        {
            _messages.Add(_editContext.Field(error.FieldName), error.Message);
        }

        _editContext.NotifyValidationStateChanged();

        return errors.Count == 0 ? OnLookUp.InvokeAsync(_model.ToLookUpRequest()) : Task.CompletedTask;
    }

    private async Task LookupFieldChangedAsync()
    {
        if (Lookup.Status != AddressLookupStatus.NotRun)
        {
            await OnLookupCleared.InvokeAsync();
        }

        await NotifyEditStateAsync();
    }

    private Task PickAsync(AddressMatchResponse match)
    {
        _selectedToken = match.MatchToken;
        _warnUnit = UnitMarkers.IsMissingFromMatch(_model.Street, match.Street);
        return NotifyEditStateAsync();
    }

    private Task SaveAsync()
        => IsSaving || _selectedToken is null
            ? Task.CompletedTask
            : OnSave.InvokeAsync(new SaveBowlingCenterAddressInput
            {
                Version = Center.Version,
                MatchToken = _selectedToken,
                Unit = _model.UnitOrNull,
            });

    private Task NotifyEditStateAsync()
    {
        var state = AddressEditState.Clean;

        if (!_model.Matches(_loaded))
        {
            state = AddressEditState.TextEdited;
        }
        else if (_selectedToken is not null)
        {
            state = AddressEditState.ChoiceOnly;
        }

        if (state == _reported)
        {
            return Task.CompletedTask;
        }

        _reported = state;
        return OnEditStateChanged.InvokeAsync(state);
    }

    public void Dispose() => _editContext.OnFieldChanged -= HandleFieldChanged;
}
```

##### `src/Neba.Website.Server/Management/BowlingCenters/CenterAddressCheck.razor.css` (new)

```css
h2 {
    margin: 0;
    font: 700 1.0625rem/1.2 var(--neba-font-display);
}

.check-gap {
    margin-top: 0.75rem;
}
```

#### E. API client, reference data


##### `src/Neba.Website.Server/ReferenceData/IReferenceDataService.cs` (edit)

```csharp
    Task<ErrorOr<List<CanadianProvinceResponse>>> GetCanadianProvincesAsync(CancellationToken ct = default);
```

##### `src/Neba.Website.Server/ReferenceData/ReferenceDataService.cs` (edit)

```csharp
    private const string CanadianProvincesCacheKey = "neba:website:reference-data:canadian-provinces";

    public async Task<ErrorOr<List<CanadianProvinceResponse>>> GetCanadianProvincesAsync(CancellationToken ct = default)
    {
        if (cache.TryGetValue(CanadianProvincesCacheKey, out List<CanadianProvinceResponse>? cached) && cached is not null)
        {
            return cached;
        }

        var result = await executor.ExecuteAsync(
            "ReferenceDataApi",
            nameof(GetCanadianProvincesAsync),
            referenceDataApi.ListCanadianProvincesAsync,
            ct);

        if (result.IsError) return result.Errors;

        var provinces = result.Value.Items.ToList();
        cache.Set(CanadianProvincesCacheKey, provinces, CacheDuration);

        return provinces;
    }
```

##### `src/Neba.Website.Server/Services/ApiServicesConfiguration.cs` (edit)

```csharp
using Neba.Api.Contracts.AddressLookups;
// ... existing usings

    // in RefitSettings, replaces ExceptionRedactor
        ExceptionRedactor = exception =>
        {
            exception.RequestMessage.Headers.Authorization = null;

            if (exception is ApiException apiException)
            {
                apiException.Headers.Remove("Set-Cookie");

                if (CarriesAddresses(apiException.RequestMessage.RequestUri) && !IsClientProblem(apiException))
                {
                    ClearBody(apiException);
                }
            }
        }

    // class members
    private static void ClearBody(ApiException exception)
    {
        exception.Content = null;

        // Refit also keeps a parsed copy of a problem details body.
        if (exception is ValidationApiException { Content: { } problem })
        {
            problem.Detail = null;
            problem.Title = null;
            problem.Instance = null;
            problem.Errors.Clear();
            problem.Extensions.Clear();
        }
    }

    // Responses from these paths can hold addresses. The public /bowling-centers list is not one of them.
    private static bool CarriesAddresses(Uri? uri)
    {
        if (uri is null)
        {
            return false;
        }

        var path = uri.AbsolutePath;

        return path.Equals("/bowlers", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/bowlers/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/address-lookups", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/bowling-centers/records", StringComparison.OrdinalIgnoreCase)
            || (path.StartsWith("/bowling-centers/", StringComparison.OrdinalIgnoreCase)
                && path.EndsWith("/address", StringComparison.OrdinalIgnoreCase));
    }

    // ApiExecutor reads these for the reason of a 422 or 409, and the API's messages never repeat an address.
    private static bool IsClientProblem(ApiException exception)
        => (int)exception.StatusCode is >= 400 and < 500
            && string.Equals(
                exception.ContentHeaders?.ContentType?.MediaType, "application/problem+json", StringComparison.OrdinalIgnoreCase);

    // in AddApiServices
            services.RegisterApiEndpoint<IBowlingCentersApi>(resilience: DisableUnsafeRetries); // replaces the plain call
            services.RegisterApiEndpoint<IBowlersApi>(resilience: DisableUnsafeRetries);        // replaces the plain call
            services.RegisterApiEndpoint<IAddressLookupsApi>(resilience: options =>
            {
                // The API gives the map service about 10 seconds, so wait longer than that.
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(15);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(20);
                // Circuit breaker sampling duration must be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(40);
                DisableUnsafeRetries(options);
            });

    // in RegisterApiEndpoint
            if (resilience is not null)
            {
                // AddServiceDefaults already gave this client the standard handler. A second one stacks on it and the
                // outer one keeps its own timeouts and retries, so replace it. The API is marked experimental.
#pragma warning disable EXTEXP0001
                builder.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
                builder.AddStandardResilienceHandler(resilience);
            }

    // class member
    // A save or a send that timed out may have succeeded, so only safe methods retry.
    private static void DisableUnsafeRetries(HttpStandardResilienceOptions options)
        => options.Retry.DisableForUnsafeHttpMethods();
```

#### F. Deletions, CI, docs


##### `src/Neba.Website.Server/Management/Samples/` (delete)
`SampleModules.cs`, `SamplePeople.razor`, `SamplePeople.razor.css`, `SamplePersonDetail.razor`, `SamplePersonDetail.razor.css`, `SampleTax.razor`, `_Imports.razor`.

##### `tests/Neba.Website.Tests/Management/SampleExclusionTests.cs` (delete)


##### `.github/workflows/sonarcloud.yml` (edit)
- Delete the comment line `# The Management/Samples entries go when #303 deletes that folder; ...`.
- In `sonar.exclusions`, remove `,**/Management/Samples/**` (it sits between `**/mockups/**` and `docs/design/**`).
- In `sonar.coverage.exclusions`, remove the trailing `,**/Management/Samples/**`.

##### `docs/architecture/management-portal.md` (edit)
- Delete "## The sample modules".
- "Adding a module" step 3: a module may have no group; ask for the name when it has one.
- "Parts for pages": add `ManagementPager`.

##### `docs/learnings/blazor-ui.md` (edit)
- Dirty Form Guard: a page that stays mounted across navigations is guarded again after a confirmed leave; `KeepsForm` lets named navigations pass.

##### `docs/architecture/blazor.md` (edit)
- "Loading States": name `DelayedSkeleton` for skeletons.

##### `docs/policies/can-access-management-portal.md` (edit)
- Replace the sample sentence: Bowlers > Addresses and Bowling Centers open with their view permissions.

##### `docs/policies/README.md` (edit)
- Check the `CanAccessManagementPortal` row for sample wording.

##### `docs/help/management-portal.md` (edit), `docs/help/verify-bowler-address.md` (new), `docs/help/verify-bowling-center-address.md` (new)
- Content as the functional draft says. The help text is not drafted; write it with the page commit.


##### Where the code differs from the functional draft or mockups

- **New component `DelayedSkeleton`** (not in the plan's shared list): nothing existing delays a skeleton. It covers first loads and filter changes; paging and search keep the old rows.
- **`AddManagementPortal` drops its environment parameter; `ManagementModuleCatalog.For` becomes `Create()`.**
- **Region lists are codes only**, as the mockups show.
- **Field labels follow the country field, not the country value:** bowlers always "State or province" / "ZIP or postal code"; centers "State" / "ZIP". The Group 5 test line "labels switch" should read that way.
- **"(required)" labels** appear on both pages (shared component), though the center mockup has none and a center lookup needs only city or ZIP.
- **Wording the mockups lack:** unit warning, Pending, stale Pending, Not in the software, end of list, nothing to skip to, "Nothing is waiting.", load failures.
- **Send notes, pills, and button looks** use the app's `neba-btn` classes plus new `mgmt-*` classes in place of `portal.css`.
- **Save order** is the mockup's (button, Skip or Cancel, reason) by a CSS override of `BlockableButton`; reading and tab order put the reason before Save.
- **Center phone layout** switches at 767px (the `neba-data-table` width), not the mockup's 700px.
- **Without the checkbox** (map down), saving unchanged text keeps an existing can't-be-verified mark.
- **End of list after a save:** the saved bowler stays open with a toast.
- Region drop-downs show full names, sorted, with the code as value; read-only text and match rows show the code (decided 2026-12-02, *supersedes* the mockups' code-only lists).
- Try again is blocked, with a reason, while the bowler form has unsaved changes. `BlockableButton` gains `ButtonClass` and `IsBusy` for it. A resending button is `aria-disabled`/`aria-busy`, not `disabled`.
- Skip shows only after a lookup.

##### Tests added by the code draft

- Try again blocked after a field edit and after a pick, shows the reason, and does not raise the resend.
- `BlockableButton`: `IsBusy` ignores clicks; `ButtonClass` replaces the primary class; the existing three tests still hold.
- Region options sorted by name with code values, on both forms.
- `DelayedSkeleton`.

##### Not verified

- Nothing compiled, run or viewed; analyzers (CA, Sonar, IDE) not run. Likely complaints: parameter attributes on one line, nested ternaries, unused usings, method length.
- `NavigationLock` against the static sidebar and plain row links, and query-only navigation under the static router. The page flow and focus rule depend on both.
- Whether `LocationChangingContext.TargetLocation` is relative or absolute in each case (`ToAbsoluteUri` should cover both), and the order of history entries after a confirmed leave.
- `@bind:get`/`@bind:set` putting the filter drop-down back after "Stay"; `@bind-Value:after` on `InputText`/`InputSelect` with Enter submitting afterward.
- Refit (settled in commit 15 through the real registered client): `ContentHeaders` is set when the redactor runs, and it runs before `ApiExecutor` reads content. A `ValidationApiException` did keep parsed problem details after `Content` was cleared on a 5xx, so `ClearBody` empties them too. Still not checked: that the API base address has no path prefix (the path match assumes none).
- Refit sets its own primary handler, so a test that stubs the network on a registered client must set `PrimaryHandler` through `PostConfigureAll<HttpClientFactoryOptions>`; `ConfigureHttpClientDefaults` is overridden.
- `DisableForUnsafeHttpMethods` and `RemoveAllResilienceHandlers` namespaces and pragmas (taken from the Phase 1 draft).
- Contract, Refit and permission names come from the Phase 1 draft; `CanadianProvinceResponse` is assumed.
- The `BlockableButton` CSS override winning over its scoped rule; the center phone grid variables; `::deep` in `CenterAddressCheck.razor.css` (with no wrapper element it may match nothing; a wrapper `div` would fix it).
- Dark theme on the new `mgmt-*` colours.
- `docs/learnings/testing.md` and the `dotnet-blazor` skills were not read.
- The `blockable-off` style against the secondary button's hover rule, and how the blocked reason wraps inside a send note.

### Test support code (UI)

Given in full: factories, hosts and helpers, the e2e mock modules and server edits, fixes to broken tests, the guard bug test, `ManagementPortal.spec.ts` and the portal docs screenshot spec. The two new docs screenshot specs are outlines. The new bUnit and Playwright suites are not written; the test list covers them. The province factories are with the province code above.

#### Factories

##### `tests/Neba.TestFactory/Management/ManagementModuleFactory.cs` (edit)

```csharp
    public const string ValidGroup = ManagementGroups.Bowlers;

    /// <summary>A module that is a link of its own: no group.</summary>
    public static ManagementModule CreateWithoutGroup(
        string? name = null,
        string? route = null,
        string? icon = null,
        Permissions? permission = null)
        => Create(name: name, route: route, icon: icon, permission: permission) with { Group = null };
```

##### `tests/Neba.TestFactory/Management/AddressFormModelFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contacts.Domain;
using Neba.TestFactory.Contact;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.TestFactory.Management;

public static class AddressFormModelFactory
{
    public const string ValidUnit = "";

    public static AddressFormModel Create(
        string? street = null,
        string? unit = null,
        string? city = null,
        Country? country = null,
        string? region = null,
        string? postalCode = null)
        => new()
        {
            Street = street ?? AddressFactory.ValidStreet,
            Unit = unit ?? ValidUnit,
            City = city ?? AddressFactory.ValidCity,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            Region = region ?? AddressFactory.ValidUsState.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode
        };

    internal static IReadOnlyCollection<AddressFormModel> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            street: faker.Address.StreetAddress(),
            city: faker.Address.City(),
            region: faker.Address.StateAbbr(),
            postalCode: faker.Address.ZipCode("#####")))];
    }

    public static IReadOnlyCollection<AddressFormModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### `tests/Neba.TestFactory/Management/RegionOptionFactory.cs` (new)

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.TestFactory.Management;

public static class RegionOptionFactory
{
    public static RegionOption Create(string? code = null, string? name = null)
        => new(code ?? UsState.Connecticut.Value, name ?? UsState.Connecticut.Name);

    // Fixed lists, so no Bogus.
    public static IReadOnlyList<RegionOption> CreateUsStates()
        => [.. UsState.List.Select(state => new RegionOption(state.Value, state.Name))];

    public static IReadOnlyList<RegionOption> CreateCanadianProvinces()
        => [.. CanadianProvince.List.Select(province => new RegionOption(province.Value, province.Name))];
}
```

##### `tests/Neba.TestFactory/Management/AddressLookupStateFactory.cs` (new)

```csharp
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.TestFactory.AddressLookups;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.TestFactory.Management;

public static class AddressLookupStateFactory
{
    public const AddressLookupStatus ValidStatus = AddressLookupStatus.Completed;
    public const string ValidRejectedMessage = "Enter a street.";

    // A new instance each call: the forms treat a new instance as a new answer.
    public static AddressLookupState Create(
        AddressLookupStatus? status = null,
        IReadOnlyCollection<AddressMatchResponse>? matches = null,
        string? message = null)
    {
        var actual = status ?? ValidStatus;

        return new()
        {
            Status = actual,
            Matches = matches ?? (actual == AddressLookupStatus.Completed ? [AddressMatchResponseFactory.Create()] : []),
            Message = message ?? (actual == AddressLookupStatus.Rejected ? ValidRejectedMessage : null)
        };
    }
}
```

##### `tests/Neba.TestFactory/Management/AddressNoticeFactory.cs` (new)

```csharp
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.TestFactory.Management;

public static class AddressNoticeFactory
{
    public const string ValidText = "The save may or may not have gone through. Reload to check.";
    public const bool ValidOfferReload = false;

    public static AddressNotice Create(string? heading = null, string? text = null, bool? offerReload = null)
        => new(heading, text ?? ValidText, offerReload ?? ValidOfferReload);
}
```

##### `tests/Neba.TestFactory/PaginationResponseFactory.cs` (new)

```csharp
using Neba.Api.Contracts;

namespace Neba.TestFactory;

public static class PaginationResponseFactory
{
    public const int ValidPageNumber = 1;
    public const int ValidPageSize = 25;

    public static PaginationResponse<T> Create<T>(
        IReadOnlyCollection<T>? items = null,
        int? totalItems = null,
        int? pageNumber = null,
        int? pageSize = null)
        => new()
        {
            Items = items ?? [],
            TotalItems = totalItems ?? items?.Count ?? 0,
            PageNumber = pageNumber ?? ValidPageNumber,
            PageSize = pageSize ?? ValidPageSize
        };
}
```

#### bUnit hosts and helpers

##### `tests/Neba.Website.Tests/TestSupport/ApiResponses.cs` (new)

```csharp
using System.Net;
using System.Text;
using System.Text.Json;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.TestSupport;

/// <summary>Builds Refit responses and disposes them with the host that owns this.</summary>
internal sealed class ApiResponses : IDisposable
{
    private readonly List<IDisposable> _owned = [];

    public IApiResponse<T> Ok<T>(T content)
        where T : class
        => Own(new StubApiResponse<T> { IsSuccessStatusCode = true, StatusCode = HttpStatusCode.OK, Content = content });

    /// <summary>A success with no body: 204 for a save, 202 for a resend.</summary>
    public IApiResponse Accepted(HttpStatusCode status = HttpStatusCode.NoContent)
        => Own(new StubApiResponse<object> { IsSuccessStatusCode = true, StatusCode = status });

    /// <summary>A failure with no body. ApiExecutor gives 404 as NotFound and anything else as Failure.</summary>
    public IApiResponse<T> Failed<T>(HttpStatusCode status)
        where T : class
        => Own(new StubApiResponse<T> { IsSuccessStatusCode = false, StatusCode = status });

    public IApiResponse FailedWrite(HttpStatusCode status)
        => Own(new StubApiResponse<object> { IsSuccessStatusCode = false, StatusCode = status });

    /// <summary>Problem details: 409 becomes Conflict, 422 and 400 become Validation, 404 stays NotFound.</summary>
    public async Task<IApiResponse<T>> ProblemAsync<T>(HttpStatusCode status, string reason)
        where T : class
    {
        var error = await ExceptionAsync(status, reason);
        return Own(new StubApiResponse<T> { IsSuccessStatusCode = false, StatusCode = status, Error = error });
    }

    public async Task<IApiResponse> ProblemWriteAsync(HttpStatusCode status, string reason)
        => await ProblemAsync<object>(status, reason);

    private static async Task<ApiException> ExceptionAsync(HttpStatusCode status, string reason)
    {
        var json = JsonSerializer.Serialize(
            new { status = (int)status, errors = new[] { new { name = "generalErrors", reason } } });
        using var request = new HttpRequestMessage(HttpMethod.Put, "https://api.example.com/test");
        using var response = new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/problem+json"),
        };

        return await ApiException.Create(request, HttpMethod.Put, response, new RefitSettings());
    }

    private StubApiResponse<T> Own<T>(StubApiResponse<T> response)
        where T : class
    {
        _owned.Add(response);
        return response;
    }

    public void Dispose()
    {
        foreach (var owned in _owned)
        {
            owned.Dispose();
        }
    }
}
```

##### `tests/Neba.Website.Tests/Management/AddressPageHost.cs` (new)

```csharp
using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.TestFactory.ReferenceData;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.ReferenceData;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management;

/// <summary>
/// What the address pages share. ApiExecutor turns a strict mock's "no setup" exception into a Failure, so a test must
/// verify the calls it depends on.
/// </summary>
internal abstract class AddressPageHost : IDisposable
{
    protected AddressPageHost()
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        Auth = Ctx.AddAuthorization();

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        Ctx.Services.AddSingleton(LookupsApi.Object);
        Ctx.Services.AddSingleton(ReferenceData.Object);
        Ctx.Services.AddSingleton(Toasts);
        Ctx.Services.AddSingleton<HelpDocumentService>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        ReferenceData.Setup(x => x.GetUsStatesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(UsStateResponseFactory.CreateAll().ToList());
    }

    public BunitContext Ctx { get; } = new();

    public BunitAuthorizationContext Auth { get; }

    public Mock<IAddressLookupsApi> LookupsApi { get; } = new(MockBehavior.Strict);

    public Mock<IReferenceDataService> ReferenceData { get; } = new(MockBehavior.Strict);

    public ToastService Toasts { get; } = new();

    public ApiResponses Responses { get; } = new();

    public NavigationManager Navigation => Ctx.Services.GetRequiredService<NavigationManager>();

    protected void SignIn(params string[] policies)
    {
        Auth.SetAuthorized("staff@example.com");
        Auth.SetPolicies(policies);
    }

    /// <summary>Answers lookups with <paramref name="respond"/>; returns the requests and tokens received.</summary>
    public List<(LookUpAddressRequest Request, CancellationToken Token)> SetupLookUp(
        Func<Task<IApiResponse<LookUpAddressResponse>>> respond)
    {
        var calls = new List<(LookUpAddressRequest, CancellationToken)>();
        LookupsApi.Setup(x => x.LookUpAddressAsync(It.IsAny<LookUpAddressRequest>(), It.IsAny<CancellationToken>()))
            .Returns((LookUpAddressRequest request, CancellationToken token) =>
            {
                calls.Add((request, token));
                return respond();
            });
        return calls;
    }

    /// <summary>Give matches distinct tokens when there is more than one: the factory default is a single token.</summary>
    public List<(LookUpAddressRequest Request, CancellationToken Token)> SetupLookUp(LookUpAddressResponse response)
    {
        var stub = Responses.Ok(response);
        return SetupLookUp(() => Task.FromResult(stub));
    }

    public void Dispose()
    {
        Ctx.Dispose();
        Toasts.Dispose();
        Responses.Dispose();
    }
}
```

##### `tests/Neba.Website.Tests/Management/AddressPageActions.cs` (new)

```csharp
using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;

namespace Neba.Website.Tests.Management;

/// <summary>The gestures both address forms share.</summary>
internal static class AddressPageActions
{
    public static Task LookUpAsync<T>(IRenderedComponent<T> cut)
        where T : IComponent
        => cut.Find("form").SubmitAsync();

    public static Task PickMatchAsync<T>(IRenderedComponent<T> cut, int index = 0)
        where T : IComponent
        => cut.FindAll(".mgmt-match input[type=radio]")[index].ChangeAsync(new ChangeEventArgs { Value = true });

    public static Task KeepTypedAsync<T>(IRenderedComponent<T> cut)
        where T : IComponent
        => cut.Find("input[type=radio][value=typed]").ChangeAsync(new ChangeEventArgs { Value = true });

    public static IElement Button<T>(IRenderedComponent<T> cut, string text)
        where T : IComponent
        => cut.FindAll("button").Single(button => button.TextContent.Trim() == text);

    public static Task ClickAsync<T>(IRenderedComponent<T> cut, string text)
        where T : IComponent
        => Button(cut, text).ClickAsync(new());
}
```

##### `tests/Neba.Website.Tests/Management/Bowlers/Addresses/BowlerAddressesHost.cs` (new)

```csharp
using Bunit;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Contracts.Security;
using Neba.TestFactory;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.ReferenceData;
using Neba.Website.Server.Management.Bowlers.Addresses;
using Neba.Website.Server.Time;

using Refit;

namespace Neba.Website.Tests.Management.Bowlers.Addresses;

internal sealed class BowlerAddressesHost : AddressPageHost
{
    public BowlerAddressesHost()
    {
        TimeZone.Setup(x => x.ToLocalAsync(It.IsAny<DateTimeOffset>())).ReturnsAsync((DateTimeOffset utc) => utc);
        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(TimeZone.Object);

        ReferenceData.Setup(x => x.GetCanadianProvincesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CanadianProvinceResponseFactory.CreateAll().ToList());
        SetupCounts(BowlerAddressCountsResponseFactory.Create());
    }

    public Mock<IBowlersApi> Api { get; } = new(MockBehavior.Strict);

    public Mock<IClientTimeZoneService> TimeZone { get; } = new(MockBehavior.Strict);

    public List<(string? Filter, string? Search, int Page, CancellationToken Token)> ListCalls { get; } = [];

    public void SignInAsViewer() => SignIn(Permissions.ViewBowlerAddresses.PolicyName);

    public void SignInAsVerifier()
        => SignIn(Permissions.ViewBowlerAddresses.PolicyName, Permissions.VerifyBowlerAddresses.PolicyName);

    public void SetupCounts(BowlerAddressCountsResponse counts) => SetupCounts(Responses.Ok(counts));

    public void SetupCounts(IApiResponse<BowlerAddressCountsResponse> response)
        => Api.Setup(x => x.GetBowlerAddressCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);

    public void SetupLists(
        Func<string?, string?, int, Task<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>> respond)
        => Api.Setup(x => x.ListBowlerAddressesAsync(
                It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<int>(), 25, It.IsAny<CancellationToken>()))
            .Returns((string? filter, string? search, int page, int _, CancellationToken token) =>
            {
                ListCalls.Add((filter, search, page, token));
                return respond(filter, search, page);
            });

    /// <summary>Every list call returns these rows as one page.</summary>
    public void SetupRows(params BowlerAddressListItemResponse[] rows)
    {
        var response = Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>(rows));
        SetupLists((_, _, _) => Task.FromResult(response));
    }

    public void SetupBowler(BowlerAddressResponse bowler) => SetupBowler(bowler.BowlerId, Responses.Ok(bowler));

    /// <summary>The loads of <paramref name="bowlerId"/> return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupBowler(string bowlerId, params IApiResponse<BowlerAddressResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<BowlerAddressResponse>>(responses);
        Api.Setup(x => x.GetBowlerAddressAsync(bowlerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public void SetupBowlerPending(string bowlerId, TaskCompletionSource<IApiResponse<BowlerAddressResponse>> completion)
        => Api.Setup(x => x.GetBowlerAddressAsync(bowlerId, It.IsAny<CancellationToken>())).Returns(completion.Task);

    public List<SaveBowlerAddressRequest> SetupSave(string bowlerId, Func<Task<IApiResponse>> respond)
    {
        var requests = new List<SaveBowlerAddressRequest>();
        Api.Setup(x => x.SaveBowlerAddressAsync(bowlerId, It.IsAny<SaveBowlerAddressRequest>(), It.IsAny<CancellationToken>()))
            .Returns((string _, SaveBowlerAddressRequest request, CancellationToken _) =>
            {
                requests.Add(request);
                return respond();
            });
        return requests;
    }

    public List<SaveBowlerAddressRequest> SetupSave(string bowlerId, IApiResponse response)
        => SetupSave(bowlerId, () => Task.FromResult(response));

    public void SetupResend(string bowlerId, IApiResponse response)
        => Api.Setup(x => x.ResendBowlerAddressAsync(bowlerId, It.IsAny<CancellationToken>())).ReturnsAsync(response);

    /// <summary>Renders at the page's address with <paramref name="query"/>, such as "?filter=all&amp;bowler=x".</summary>
    public IRenderedComponent<BowlerAddresses> Render(string query = "")
    {
        Navigation.NavigateTo(BowlerAddressesModule.Route + query);

        return Ctx.Render<BowlerAddresses>(p => p.Add(x => x.SearchDebounceMilliseconds, 0));
    }
}
```

##### `tests/Neba.Website.Tests/Management/BowlingCenters/CenterRecordHost.cs` (new)

```csharp
using Bunit;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.BowlingCenters;
using Neba.Website.Server.Management.BowlingCenters;

using Refit;

namespace Neba.Website.Tests.Management.BowlingCenters;

internal sealed class CenterRecordHost : AddressPageHost
{
    public const string Number = BowlingCenterFactory.ValidCertificationNumber;

    public CenterRecordHost() => Ctx.Services.AddSingleton(Api.Object);

    public Mock<IBowlingCentersApi> Api { get; } = new(MockBehavior.Strict);

    public void SignInAsViewer() => SignIn(Permissions.ViewBowlingCenters.PolicyName);

    public void SignInAsVerifier()
        => SignIn(Permissions.ViewBowlingCenters.PolicyName, Permissions.VerifyBowlingCenterAddress.PolicyName);

    public void SetupRecord(BowlingCenterRecordResponse record)
        => SetupRecord(record.CertificationNumber, Responses.Ok(record));

    /// <summary>The loads return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupRecord(string number, params IApiResponse<BowlingCenterRecordResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<BowlingCenterRecordResponse>>(responses);
        Api.Setup(x => x.GetBowlingCenterRecordAsync(number, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public List<SaveBowlingCenterAddressRequest> SetupSave(string number, Func<Task<IApiResponse>> respond)
    {
        var requests = new List<SaveBowlingCenterAddressRequest>();
        Api.Setup(x => x.SaveBowlingCenterAddressAsync(
                number, It.IsAny<SaveBowlingCenterAddressRequest>(), It.IsAny<CancellationToken>()))
            .Returns((string _, SaveBowlingCenterAddressRequest request, CancellationToken _) =>
            {
                requests.Add(request);
                return respond();
            });
        return requests;
    }

    public List<SaveBowlingCenterAddressRequest> SetupSave(string number, IApiResponse response)
        => SetupSave(number, () => Task.FromResult(response));

    public IRenderedComponent<BowlingCenterRecord> Render(string number = Number)
        => Ctx.Render<BowlingCenterRecord>(p => p.Add(x => x.CertificationNumber, number));
}
```

##### `tests/Neba.Website.Tests/Management/BowlingCenters/CenterListHost.cs` (new)

```csharp
using Bunit;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts;
using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Contracts.Security;
using Neba.TestFactory;
using Neba.Website.Server.Management.BowlingCenters;

using Refit;

namespace Neba.Website.Tests.Management.BowlingCenters;

internal sealed class CenterListHost : AddressPageHost
{
    public CenterListHost()
    {
        Ctx.Services.AddSingleton(Api.Object);
        SignIn(Permissions.ViewBowlingCenters.PolicyName);
    }

    public Mock<IBowlingCentersApi> Api { get; } = new(MockBehavior.Strict);

    public List<(string? Search, int Page, CancellationToken Token)> ListCalls { get; } = [];

    public void SetupLists(
        Func<string?, int, Task<IApiResponse<PaginationResponse<BowlingCenterRecordSummaryResponse>>>> respond)
        => Api.Setup(x => x.ListBowlingCenterRecordsAsync(
                It.IsAny<string?>(), It.IsAny<int>(), 25, It.IsAny<CancellationToken>()))
            .Returns((string? search, int page, int _, CancellationToken token) =>
            {
                ListCalls.Add((search, page, token));
                return respond(search, page);
            });

    public void SetupRows(params BowlingCenterRecordSummaryResponse[] rows)
    {
        var response = Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>(rows));
        SetupLists((_, _) => Task.FromResult(response));
    }

    public IRenderedComponent<BowlingCenterList> Render(string query = "")
    {
        Navigation.NavigateTo(BowlingCentersModule.Route + query);

        return Ctx.Render<BowlingCenterList>(p => p.Add(x => x.SearchDebounceMilliseconds, 0));
    }
}
```

#### Guard bug test (write first)

##### `tests/Neba.Website.Tests/Components/DirtyFormGuardTests.cs` (edit)

```csharp
    [Fact(DisplayName = "Should prompt again for another target after one confirmed leave, while the page stays mounted")]
    public void Navigate_ShouldShowPromptAgain_WhenLeavingForAnotherTargetAfterOneConfirmedLeave()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/news");
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Act
        nav.NavigateTo("/tournaments");

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldNotBeEmpty();
        nav.Uri.ShouldEndWith("/news");
    }
```
Against today's guard it should fail on the first assertion. The existing re-fire test passes both before and after the fix.

#### Fixes to existing tests

##### `tests/Neba.Website.Tests/Management/ManagementModuleCatalogTests.cs` (edit)
Remove both `Microsoft.Extensions.Hosting` usings. Replace the sample theory and the completeness test (line 108 to the end of the class). While Addresses is the only registered module, list it alone.

```csharp
    [Fact(DisplayName = "The two real modules should be registered with these routes, groups, icons and permissions")]
    public void Create_ShouldRegisterRealModules_WhenCalled()
    {
        // Arrange
        // Act
        var modules = ManagementModuleCatalog.Create().Modules;

        // Assert
        modules.Select(module => (module.Name, module.Group, module.Route, module.Icon, module.Permission)).ShouldBe(
        [
            ("Addresses", "Bowlers", "/management/bowlers/addresses", "home_pin", Permissions.ViewBowlerAddresses),
            ("Bowling Centers", null, "/management/bowling-centers", "domain", Permissions.ViewBowlingCenters),
        ]);
    }

    [Fact(DisplayName = "Every module should live under /management and have a name and an icon of its own address")]
    public void Modules_ShouldBeComplete_WhenRegistered()
    {
        // Arrange
        var modules = ManagementModuleCatalog.Create().Modules;

        // Act
        var incomplete = modules.Where(module =>
            !module.Route.StartsWith(ManagementPortal.HomeRoute + "/", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(module.Name)
            || string.IsNullOrWhiteSpace(module.Icon));

        // Assert
        incomplete.ShouldBeEmpty();
        modules.Select(module => module.Route).ShouldBeUnique();
    }
```

##### `tests/Neba.Website.Tests/Management/ManagementPortalLockTests.cs` (edit)
Remove both `Microsoft.Extensions.Hosting` usings. Replace the `DevelopmentCatalog` field, rename its use in `PortalPages_ShouldDeclareTheirPolicy_WhenUnderPortal`, and replace the sample test with the theory.

```csharp
    private static readonly ManagementModuleCatalog RealCatalog = ManagementModuleCatalog.Create();
```
```csharp
    [Theory(DisplayName = "An address between the portal and a real module should be refused to everyone")]
    [InlineData("/management/bowlers", TestDisplayName = "The Bowlers group address")]
    [InlineData("/management/samples/people", TestDisplayName = "A deleted sample address")]
    public void Lock_ShouldRefuseAll_WhenNoRealModuleOwnsAddress(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route, RealCatalog);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(ManagementPortal.RefuseAllPolicy);
    }
```

##### `tests/Neba.Website.Tests/Management/ManagementPortalPolicyTests.cs` (edit)
Remove the two `Microsoft.Extensions.Hosting` usings; add `using Neba.Website.Server.Management.Bowlers.Addresses;`. Replace the helper and the first test, add the registration test, and drop the environment argument from the other four calls.

```csharp
    private static async Task<bool> AuthorizeAsync(string policy, ClaimsPrincipal user, ManagementModuleCatalog? catalog = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddManagementPortal(catalog);
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, policy);

        return result.Succeeded;
    }
```
```csharp
    [Theory(DisplayName = "A person with one module's permission should pass")]
    [InlineData("Bowlers.ViewAddresses", TestDisplayName = "Addresses only")]
    [InlineData("BowlingCenters.ViewCenters", TestDisplayName = "Bowling Centers only")]
    public async Task AccessPolicy_ShouldPass_WhenPersonHasOneModule(string permission)
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Permissions.ClaimType, permission)], "Test"));

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeTrue();
    }

    [Fact(DisplayName = "The portal should register the bowler address source once per circuit")]
    public void AddManagementPortal_ShouldRegisterAddressSourceAsScoped_WhenCalled()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddManagementPortal();

        // Assert
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IWaitingWorkSource)
            && descriptor.ImplementationType == typeof(BowlerAddressWaitingWork)
            && descriptor.Lifetime == ServiceLifetime.Scoped);
    }
```
The "no modules" test becomes `AuthorizeAsync(ManagementPortal.AccessPolicy, user, new ManagementModuleCatalog([]))`.

##### `tests/Neba.Website.Tests/Management/ManagementPortalPipelineTests.cs` (edit)
- Line 54: `builder.Services.AddManagementPortal();`
- Replace all three `System.GetUsers` strings with `Bowlers.ViewAddresses`.

##### `tests/Neba.Website.Tests/Management/SampleExclusionTests.cs` (delete)

#### E2E mock

##### `tests/e2e/mock-api/mock-projects.ts` (new)

```ts
export const E2E_PROJECT_NAMES = ['chrome', 'mobile-chrome', 'mobile-safari'] as const;

export function e2eProjectIndex(projectName: string): number {
  const index = E2E_PROJECT_NAMES.indexOf(projectName as (typeof E2E_PROJECT_NAMES)[number]);
  if (index < 0) {
    throw new Error(`Unknown Playwright project "${projectName}"; add it to E2E_PROJECT_NAMES.`);
  }

  return index;
}
```

##### `tests/e2e/mock-api/mock-addresses.ts` (new)

```ts
import type { IncomingMessage, ServerResponse } from 'node:http';

import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

// Bowler and bowling center addresses (#295). The lists and default counts never change. A save or resend changes only
// that record's own GET, and specs write only to their project's copy.

const bowlerId = (tail: string) => `01JX00000000000000000${tail}`;

export const MOCK_ADDRESS_VIEW_BOWLER_ID = bowlerId('40001');
export const MOCK_ADDRESS_NONE_BOWLER_ID = bowlerId('40002');
export const MOCK_ADDRESS_CANNOT_VERIFY_BOWLER_ID = bowlerId('40003');
export const MOCK_ADDRESS_TOO_LONG_BOWLER_ID = bowlerId('40004');
export const MOCK_ADDRESS_CHANGED_BOWLER_ID = bowlerId('40005');
export const MOCK_ADDRESS_STALE_PENDING_BOWLER_ID = bowlerId('40006');
export const MOCK_ADDRESS_PENDING_BOWLER_ID = bowlerId('40007');
export const MOCK_ADDRESS_CANADA_BOWLER_ID = bowlerId('40008');
export const MOCK_ADDRESS_NOT_IN_SOFTWARE_BOWLER_ID = bowlerId('40009');
export const MOCK_ADDRESS_CONFLICT_BOWLER_ID = bowlerId('40010'); // PUT answers 409
export const MOCK_ADDRESS_BAD_TOKEN_BOWLER_ID = bowlerId('40011'); // PUT answers 422
export const MOCK_ADDRESS_UNKNOWN_BOWLER_ID = bowlerId('49999'); // GET answers 404
// Written by specs: use perProjectBowlerId.
export const MOCK_ADDRESS_SAVE_BOWLER_ID = bowlerId('40100');
export const MOCK_ADDRESS_KEEP_BOWLER_ID = bowlerId('40200');
export const MOCK_ADDRESS_RESEND_BOWLER_ID = bowlerId('40300');
export const MOCK_ADDRESS_PORTAL_BOWLER_ID = bowlerId('40400');

export const MOCK_CENTER_OPEN = '7001';
export const MOCK_CENTER_CLOSED = '7002';
export const MOCK_CENTER_PLACEHOLDER = 'x7003';
export const MOCK_CENTER_CONFLICT = '7200'; // PUT answers 409
export const MOCK_CENTER_SAVE = '710'; // use perProjectCertificationNumber

// A lookup's outcome is picked by a word in the typed street.
export const MOCK_LOOKUP_NO_MATCH = 'Nomatch';
export const MOCK_LOOKUP_PARTIAL = 'Partial';
export const MOCK_LOOKUP_UNAVAILABLE = 'Unavailable';

export function perProjectBowlerId(baseId: string, projectName: string): string {
  return `${baseId.slice(0, -5)}Q${e2eProjectIndex(projectName)}${baseId.slice(-3)}`;
}

export function perProjectCertificationNumber(base: string, projectName: string): string {
  return `${base}${e2eProjectIndex(projectName)}`;
}

interface BowlerRecord {
  bowlerId: string;
  bowlerName: string;
  usbcId: string | null;
  street: string | null;
  unit: string | null;
  city: string | null;
  region: string | null;
  country: string | null;
  postalCode: string | null;
  latitude: number | null;
  longitude: number | null;
  cannotBeVerified: boolean;
  softwareSendStatus: string | null;
  softwareSendStatusAt: string | null;
  isNotSent: boolean;
  canRetrySend: boolean;
  isInSoftware: boolean;
  version: number;
}

interface CenterRecord {
  certificationNumber: string;
  name: string;
  status: string;
  street: string;
  unit: string | null;
  city: string;
  region: string;
  country: string;
  postalCode: string;
  latitude: number;
  longitude: number;
  phoneNumbers: { phoneNumberType: string; phoneNumber: string }[];
  emailAddress: string | null;
  website: string | null;
  laneRanges: { startLane: number; endLane: number; pinFallType: string }[];
  version: number;
}

const SENT_AT = '2026-11-30T18:15:00+00:00';
const unverified = { latitude: null, longitude: null };
const noAddress = { ...unverified, street: null, city: null, region: null, country: null, postalCode: null };
const sendFailed = (status: string, canRetrySend: boolean) =>
  ({ softwareSendStatus: status, softwareSendStatusAt: SENT_AT, isNotSent: true, canRetrySend });

function bowler(id: string, name: string, overrides: Partial<BowlerRecord> = {}): BowlerRecord {
  return {
    bowlerId: id, bowlerName: name, usbcId: '1234-5678',
    street: '12 Main St', unit: null, city: 'Woburn', region: 'MA', country: 'US', postalCode: '01801',
    latitude: 42.4793, longitude: -71.1523, cannotBeVerified: false,
    softwareSendStatus: null, softwareSendStatusAt: null, isNotSent: false, canRetrySend: false,
    isInSoftware: true, version: 1,
    ...overrides,
  };
}

const copies = (base: string, name: string, overrides: Partial<BowlerRecord>) =>
  E2E_PROJECT_NAMES.map((project) => bowler(perProjectBowlerId(base, project), `${name} ${project}`, overrides));

const INITIAL_BOWLERS: BowlerRecord[] = [
  ...copies(MOCK_ADDRESS_SAVE_BOWLER_ID, 'Saver, Sam', unverified),
  ...copies(MOCK_ADDRESS_KEEP_BOWLER_ID, 'Keeper, Kim', unverified),
  ...copies(MOCK_ADDRESS_PORTAL_BOWLER_ID, 'Porter, Pat', unverified),
  bowler(MOCK_ADDRESS_CONFLICT_BOWLER_ID, 'Conflict, Cory', unverified),
  bowler(MOCK_ADDRESS_BAD_TOKEN_BOWLER_ID, 'Token, Terry', unverified),
  // Brings the unverified list past one page of 25.
  ...Array.from({ length: 19 }, (_, index) =>
    bowler(bowlerId(String(41000 + index)), `Filler, ${String(index + 1).padStart(2, '0')}`, unverified)),
  bowler(MOCK_ADDRESS_VIEW_BOWLER_ID, 'Viewer, Val'),
  bowler(MOCK_ADDRESS_NONE_BOWLER_ID, 'Nowhere, Ned', noAddress),
  bowler(MOCK_ADDRESS_CANNOT_VERIFY_BOWLER_ID, 'Offmap, Olive', { ...unverified, cannotBeVerified: true }),
  bowler(MOCK_ADDRESS_TOO_LONG_BOWLER_ID, 'Long, Lou', sendFailed('TooLong', false)),
  bowler(MOCK_ADDRESS_CHANGED_BOWLER_ID, 'Changed, Chris', sendFailed('ChangedInSoftware', false)),
  bowler(MOCK_ADDRESS_STALE_PENDING_BOWLER_ID, 'Stale, Stevie', sendFailed('Pending', true)),
  bowler(MOCK_ADDRESS_PENDING_BOWLER_ID, 'Waiting, Wren', { softwareSendStatus: 'Pending', softwareSendStatusAt: SENT_AT }),
  bowler(MOCK_ADDRESS_CANADA_BOWLER_ID, 'North, Noel',
    { city: 'Toronto', region: 'ON', country: 'CA', postalCode: 'M5V2T6' }),
  bowler(MOCK_ADDRESS_NOT_IN_SOFTWARE_BOWLER_ID, 'Webonly, Wes', { isInSoftware: false }),
  ...copies(MOCK_ADDRESS_RESEND_BOWLER_ID, 'Resender, Rae', sendFailed('Failed', true)),
];

function center(number: string, name: string, overrides: Partial<CenterRecord> = {}): CenterRecord {
  return {
    certificationNumber: number, name, status: 'Open',
    street: '40 Lane Ave', unit: null, city: 'Nashua', region: 'NH', country: 'US', postalCode: '03060',
    latitude: 42.7654, longitude: -71.4676,
    phoneNumbers: [{ phoneNumberType: 'Work', phoneNumber: '6035550123' }],
    emailAddress: 'desk@example.com', website: 'https://example.com',
    laneRanges: [{ startLane: 1, endLane: 24, pinFallType: 'Free Fall' }], version: 1,
    ...overrides,
  };
}

const FILLER_CENTER_NAMES = [
  'Alder', 'Bayside', 'Cedar Park', 'Crossroads', 'Eastgate', 'Elm Street', 'Evergreen', 'Fairview', 'Foxglove', 'Granite',
  'Hillcrest', 'Ironwood', 'Juniper', 'Lakeview', 'Maple', 'Meadowbrook', 'Millpond', 'Northfield', 'Orchard', 'Quarry',
  'Ridgeway', 'Riverbend', 'Stonebridge', 'Westfield', 'Willow',
];

const INITIAL_CENTERS: CenterRecord[] = [
  // Made-up names: the help pages' screenshots show them.
  center(MOCK_CENTER_OPEN, 'Birchwood Lanes'),
  center(MOCK_CENTER_CLOSED, 'Harbor Bowl', { status: 'Closed' }),
  center(MOCK_CENTER_PLACEHOLDER, 'Pine Hill Lanes', { status: 'Uncertified' }),
  center(MOCK_CENTER_CONFLICT, 'Conant Road Lanes'),
  ...FILLER_CENTER_NAMES.map((name, index) => center(String(7300 + index), `${name} Lanes`)),
  // Written by specs; kept off the first page.
  ...E2E_PROJECT_NAMES.map((project) =>
    center(perProjectCertificationNumber(MOCK_CENTER_SAVE, project), `Mock Save Lanes ${project}`)),
];

const bowlers = new Map(INITIAL_BOWLERS.map((record) => [record.bowlerId, structuredClone(record)]));
const centers = new Map(INITIAL_CENTERS.map((record) => [record.certificationNumber, structuredClone(record)]));
const matchesByToken = new Map<string, ReturnType<typeof match>>();
let countsOverride: Record<string, number> = {};

const FILTERS: Record<string, (record: BowlerRecord) => boolean> = {
  unverified: (r) => r.street !== null && r.latitude === null && !r.cannotBeVerified,
  noAddress: (r) => r.street === null,
  cannotBeVerified: (r) => r.cannotBeVerified,
  notSent: (r) => r.isNotSent,
  verified: (r) => r.latitude !== null,
  all: () => true,
};

function page<T>(rows: T[], params: URLSearchParams): object {
  const pageNumber = Number(params.get('page') ?? '1');
  const pageSize = Number(params.get('pageSize') ?? '25');
  return { items: rows.slice((pageNumber - 1) * pageSize, pageNumber * pageSize), totalItems: rows.length, pageNumber, pageSize };
}

const nameMatches = (name: string, params: URLSearchParams) =>
  name.toLowerCase().includes((params.get('search') ?? '').toLowerCase());

export function resolveAddressGetRoute(pathname: string, params: URLSearchParams): object | null {
  if (pathname === '/bowlers/addresses') {
    const filter = FILTERS[params.get('filter') ?? 'unverified'] ?? FILTERS.unverified;
    const rows = INITIAL_BOWLERS.filter((r) => filter(r) && nameMatches(r.bowlerName, params)).map((r) => ({
      bowlerId: r.bowlerId, bowlerName: r.bowlerName, usbcId: r.usbcId, city: r.city, region: r.region,
      softwareSendStatus: r.softwareSendStatus, softwareSendStatusAt: r.softwareSendStatusAt, isNotSent: r.isNotSent,
    }));
    return page(rows, params);
  }

  if (pathname === '/bowlers/addresses/counts') {
    const counts = Object.fromEntries(
      Object.entries(FILTERS).map(([name, filter]) => [name, INITIAL_BOWLERS.filter(filter).length]));
    return { ...counts, ...countsOverride };
  }

  const bowlerMatch = /^\/bowlers\/([^/]+)\/address$/.exec(pathname);
  if (bowlerMatch) return bowlers.get(bowlerMatch[1]) ?? null;

  if (pathname === '/bowling-centers/records') {
    const rows = INITIAL_CENTERS.filter((c) => nameMatches(c.name, params)).map((c) => ({
      certificationNumber: c.certificationNumber, name: c.name, city: c.city, region: c.region, status: c.status,
    }));
    return page(rows, params);
  }

  const centerMatch = /^\/bowling-centers\/records\/([^/]+)$/.exec(pathname);
  return centerMatch ? centers.get(centerMatch[1]) ?? null : null;
}

interface LookUp { street: string; unit?: string | null; city?: string | null; region: string; postalCode?: string | null; country: string }

function match(request: LookUp, street: string, confidence: string, token: string | null) {
  const city = request.city ?? 'Woburn';
  const postalCode = request.postalCode ?? '01801';
  return {
    formattedAddress: `${street}, ${city}, ${request.region} ${postalCode}`,
    street, city, region: request.region, postalCode, country: request.country,
    latitude: 42.5, longitude: -71.1, confidence,
    isPartial: token === null, canBeSelected: token !== null, matchToken: token,
  };
}

function lookUp(request: LookUp): object {
  const unit = request.unit ?? null;
  if (request.street.includes(MOCK_LOOKUP_UNAVAILABLE)) return { isAvailable: false, unit, matches: [] };
  if (request.street.includes(MOCK_LOOKUP_NO_MATCH)) return { isAvailable: true, unit, matches: [] };
  if (request.street.includes(MOCK_LOOKUP_PARTIAL)) {
    return { isAvailable: true, unit, matches: [match(request, request.street, 'Low', null)] };
  }

  const street = request.street.replace(/\s+(apt|unit|suite|bldg|lot|#).*$/i, '');
  const matches = [
    match(request, street, 'High', `high:${request.street}`),
    match(request, `${street} Rear`, 'Medium', `medium:${request.street}`),
  ];
  for (const found of matches) matchesByToken.set(found.matchToken as string, found);
  return { isAvailable: true, unit, matches };
}

function sendProblem(res: ServerResponse, status: number, reason: string): void {
  res.writeHead(status, { 'Content-Type': 'application/problem+json' });
  res.end(JSON.stringify({ status, errors: [{ name: 'generalErrors', reason }] }));
}

function sendEmpty(res: ServerResponse, status: number): void {
  res.writeHead(status);
  res.end();
}

function appliedMatch(token: string) {
  const found = matchesByToken.get(token);
  if (!found) return null;
  const { street, city, region, postalCode, country, latitude, longitude } = found;
  return { street, city, region, postalCode, country, latitude, longitude };
}

function saveBowler(res: ServerResponse, id: string, body: string): void {
  if (id === MOCK_ADDRESS_CONFLICT_BOWLER_ID) return sendProblem(res, 409, 'The bowler changed.');
  if (id === MOCK_ADDRESS_BAD_TOKEN_BOWLER_ID) return sendProblem(res, 422, 'The match is no longer valid. Look up again.');
  const record = bowlers.get(id);
  if (!record) return sendEmpty(res, 404);

  const { address } = JSON.parse(body) as {
    address: { unit?: string | null; cannotBeVerified: boolean; matchToken?: string | null; typed?: object | null };
  };
  const fields = address.matchToken ? appliedMatch(address.matchToken) : { ...address.typed, ...unverified };
  Object.assign(record, fields, {
    unit: address.unit ?? null, cannotBeVerified: address.cannotBeVerified, version: record.version + 1,
  });
  sendEmpty(res, 204);
}

function resend(res: ServerResponse, id: string): void {
  const record = bowlers.get(id);
  if (!record) return sendEmpty(res, 404);
  if (!record.canRetrySend) return sendProblem(res, 409, 'This address cannot be sent again.');
  Object.assign(record, { softwareSendStatus: 'Pending', isNotSent: false, canRetrySend: false, version: record.version + 1 });
  sendEmpty(res, 202);
}

function saveCenter(res: ServerResponse, number: string, body: string): void {
  if (number === MOCK_CENTER_CONFLICT) return sendProblem(res, 409, 'The center changed.');
  const record = centers.get(number);
  if (!record) return sendEmpty(res, 404);

  const { address } = JSON.parse(body) as { address: { unit?: string | null; matchToken: string } };
  Object.assign(record, appliedMatch(address.matchToken), { unit: address.unit ?? null, version: record.version + 1 });
  sendEmpty(res, 204);
}

function handleControl(res: ServerResponse, url: URL): boolean {
  if (url.pathname === '/__mock/bowler-addresses/counts') {
    countsOverride = Object.fromEntries([...url.searchParams].map(([name, value]) => [name, Number(value)]));
  } else if (url.pathname === '/__mock/bowler-addresses/counts/reset') {
    countsOverride = {};
  } else if (url.pathname === '/__mock/addresses/reset') {
    const id = url.searchParams.get('id') ?? '';
    const initialBowler = INITIAL_BOWLERS.find((r) => r.bowlerId === id);
    const initialCenter = INITIAL_CENTERS.find((c) => c.certificationNumber === id);
    if (initialBowler) bowlers.set(id, structuredClone(initialBowler));
    if (initialCenter) centers.set(id, structuredClone(initialCenter));
  } else {
    return false;
  }

  sendEmpty(res, 204);
  return true;
}

export interface AddressMockServer {
  readBody(req: IncomingMessage): Promise<string>;
  sendJson(res: ServerResponse, data: unknown): void;
  sendOverride(res: ServerResponse, pathname: string): boolean;
  record(key: string, body: string): void;
}

/** Handles the address writes and mock controls. Returns false for anything else. */
export async function handleAddressRequest(
  req: IncomingMessage, res: ServerResponse, url: URL, server: AddressMockServer): Promise<boolean> {
  const { pathname } = url;
  if (req.method === 'POST' && handleControl(res, url)) return true;

  const isLookUp = req.method === 'POST' && pathname === '/address-lookups';
  const save = req.method === 'PUT' ? /^\/bowlers\/([^/]+)\/address$/.exec(pathname) : null;
  const send = req.method === 'POST' ? /^\/bowlers\/([^/]+)\/address\/software-sends$/.exec(pathname) : null;
  const centerSave = req.method === 'PUT' ? /^\/bowling-centers\/([^/]+)\/address$/.exec(pathname) : null;
  if (!isLookUp && !save && !send && !centerSave) return false;
  if (server.sendOverride(res, pathname)) return true;

  const body = await server.readBody(req);
  if (isLookUp) {
    const request = JSON.parse(body) as LookUp;
    server.record(`POST /address-lookups:${request.street}`, body);
    server.sendJson(res, lookUp(request));
    return true;
  }

  server.record(`${req.method} ${pathname}`, body || '{}');
  if (save) saveBowler(res, save[1], body);
  else if (send) resend(res, send[1]);
  else if (centerSave) saveCenter(res, centerSave[1], body);
  return true;
}
```

##### `tests/e2e/mock-api/mock-api-server.ts` (edit)

Imports; delete the local `E2E_PROJECT_NAMES` declaration and keep it exported:
```ts
import { handleAddressRequest, resolveAddressGetRoute } from './mock-addresses';
import { E2E_PROJECT_NAMES } from './mock-projects';

export { E2E_PROJECT_NAMES };
export * from './mock-addresses';
```

In `sendMockOverrideErrorIfSet`, replace `sendJsonResponse(res, body, override.status);`:
```ts
    // The real API sends problem details with this type, and the website keeps a 4xx body only when it has it.
    res.writeHead(override.status, { 'Content-Type': override.detail ? 'application/problem+json' : 'application/json' });
    res.end(JSON.stringify(body));
```

Beside `MOCK_US_STATES`:
```ts
const MOCK_CANADIAN_PROVINCES = {
  items: [
    ['Alberta', 'AB'], ['British Columbia', 'BC'], ['Manitoba', 'MB'], ['New Brunswick', 'NB'],
    ['Newfoundland and Labrador', 'NL'], ['Nova Scotia', 'NS'], ['Ontario', 'ON'], ['Prince Edward Island', 'PE'],
    ['Quebec', 'QC'], ['Saskatchewan', 'SK'], ['Northwest Territories', 'NT'], ['Nunavut', 'NU'], ['Yukon', 'YT'],
  ].map(([name, code]) => ({ name, code })),
};
```
In `routes`: `'/reference-data/canadian-provinces': MOCK_CANADIAN_PROVINCES,`

First entry in the `resolveGetRoute` chain: `resolveAddressGetRoute(pathname, searchParams) ??`

In `handleRequest`, after `const pathname = requestUrl.pathname;`:
```ts
  const handled = await handleAddressRequest(req, res, requestUrl, {
    readBody: readRequestBody,
    sendJson: sendJsonResponse,
    sendOverride: sendMockOverrideErrorIfSet,
    record: (key, body) => lastRequestBodies.set(key, body),
  });
  if (handled) return;
```

Permissions: in `ALL_PERMISSION_VALUES` after `'BackgroundJobs.ViewDashboard',` add `'Bowlers.VerifyAddresses', 'Bowlers.ViewAddresses', 'BowlingCenters.VerifyAddress', 'BowlingCenters.ViewCenters',` (one per line). Add the same four to the `Manager` and `Webmaster` arrays (`Admin` uses the full list). Add the two `Bowlers.*` to `Tournament Director`.

#### Playwright

##### `tests/e2e/ManagementPortal.spec.ts` (edit, whole file)

```ts
import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_ADDRESS_PORTAL_BOWLER_ID, MOCK_ADDRESS_VIEW_BOWLER_ID, MOCK_CENTER_OPEN, perProjectBowlerId } from './mock-api/mock-api-server';

// Home's lines and counts are asserted in ManagementPortalHome.spec.ts, which holds the counts lock.
const ADDRESSES = 'Bowlers.ViewAddresses';
const VERIFY = 'Bowlers.VerifyAddresses';
const CENTERS = 'BowlingCenters.ViewCenters';
const ADDRESSES_PAGE = '/management/bowlers/addresses';
const CENTERS_PAGE = '/management/bowling-centers';

async function signIn(page: Page, ...permissions: string[]): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions.join(',')}`);
}

const menu = (page: Page) => page.getByRole('navigation', { name: 'Management' });
const isDrawer = (page: Page) => (page.viewportSize()?.width ?? 0) <= 900;

async function showMenu(page: Page): Promise<void> {
  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
}

async function expectNoAccess(page: Page, address: string): Promise<void> {
  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
  await expect(page.getByRole('link', { name: 'website@bowlneba.com' })).toBeVisible();
  expect(new URL(page.url()).pathname).toBe(address);
}

test.describe('Management Portal entry', () => {
  test.describe('on a wide screen', () => {
    test.use({ viewport: { width: 1200, height: 800 } });

    test('the account menu links to the portal for someone with a module', async ({ page }) => {
      await signIn(page, ADDRESSES);
      await page.goto('/');

      await page.getByRole('button', { name: 'Account menu' }).hover();
      await page.locator('.account-dropdown').getByRole('link', { name: 'Management' }).click();

      await expect(page).toHaveURL('/management');
      await expect(page.getByRole('heading', { name: 'Home', level: 1 })).toBeVisible();
      await expect(menu(page)).toBeVisible();
    });

    test('there is no link for someone with no module', async ({ page }) => {
      await signIn(page, 'News.CreateArticle');
      await page.goto('/');
      await page.waitForSelector('.account-menu');

      await expect(page.locator('a[href="/management"]')).toHaveCount(0);
    });
  });

  test.describe('on a phone', () => {
    test.use({ viewport: { width: 390, height: 844 } });

    test('the navigation menu links to the portal for someone with a module', async ({ page }) => {
      await signIn(page, CENTERS);
      await gotoInteractive(page, '/about');

      await page.getByRole('button', { name: 'Toggle navigation menu' }).click();
      await page.locator('.neba-nav-menu').getByRole('link', { name: 'Management' }).click();

      await expect(page).toHaveURL('/management');
      await expect(page.getByRole('button', { name: 'Open menu' })).toBeVisible();
      await expect(page.getByRole('button', { name: 'Account menu' })).toBeVisible();
    });

    test('there is no link for someone with no module', async ({ page }) => {
      await signIn(page, 'News.CreateArticle');
      await gotoInteractive(page, '/about');

      await page.getByRole('button', { name: 'Toggle navigation menu' }).click();

      await expect(page.locator('a[href="/management"]')).toHaveCount(0);
    });
  });

  test('a signed-out person goes to login, and Cancel there leaves for the public home page', async ({ page }) => {
    await page.goto(ADDRESSES_PAGE);

    await expect(page).toHaveURL('/account/login?ReturnUrl=%2Fmanagement%2Fbowlers%2Faddresses');
    await page.getByRole('link', { name: 'Cancel' }).click();
    await expect(page).toHaveURL('/');
  });

  test('Back to BowlNEBA returns to the public site', async ({ page }) => {
    await signIn(page, ADDRESSES);
    await page.goto('/management');

    await page.getByRole('link', { name: 'Back to BowlNEBA' }).click();

    await expect(page).toHaveURL('/');
    await expect(page.locator('.neba-navbar')).toBeAttached();
  });

  test('the browser Back button does not bring the portal back after sign-out', async ({ page }) => {
    await signIn(page, ADDRESSES);
    await page.goto('/management');
    await expect(page.getByRole('heading', { name: 'Home', level: 1 })).toBeVisible();
    await page.goto('/about');
    await page.context().clearCookies();

    await page.goBack();

    await expect(page).toHaveURL('/account/login?ReturnUrl=%2Fmanagement');
  });
});

// The centers page does not rewrite its own address, so the address assertion holds.
test('the skip link moves focus to the main content and stays on the page', async ({ page }) => {
  await signIn(page, CENTERS);
  await gotoInteractive(page, CENTERS_PAGE);

  await page.locator('a.skip-link').focus();
  await page.keyboard.press('Enter');

  await expect(page.locator('#main-content')).toBeFocused();
  await expect(page).toHaveURL(CENTERS_PAGE);
});

test.describe('Management Portal access', () => {
  test('someone with one module sees that module only', async ({ page }) => {
    await signIn(page, ADDRESSES);
    await gotoInteractive(page, '/management');

    await showMenu(page);
    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Addresses/]);
    await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Bowlers']);
    await expect(menu(page).locator('hr')).toHaveCount(0);
  });

  test('someone with both modules sees both, the second below a line with no heading', async ({ page }) => {
    await signIn(page, ADDRESSES, CENTERS);
    await gotoInteractive(page, '/management');

    await showMenu(page);
    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Addresses/, /Bowling Centers/]);
    await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Bowlers']);
    await expect(menu(page).locator('hr')).toHaveCount(1);
  });

  for (const address of ['/management', ADDRESSES_PAGE, `${CENTERS_PAGE}/${MOCK_CENTER_OPEN}`, '/management/nothing-here']) {
    test(`someone with no module is refused at ${address}`, async ({ page }) => {
      await signIn(page, 'News.CreateArticle');

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      expect(response?.headers()['cache-control']).toBe('no-store');
      expect(response?.headers()['x-robots-tag']).toBe('noindex, nofollow');
      await expectNoAccess(page, address);
      await expect(page.getByRole('link', { name: 'Go to Management home' })).toHaveCount(0);
    });
  }

  test('the no-access page keeps its title once its interactive parts have started', async ({ page }) => {
    await signIn(page, 'News.CreateArticle');

    await gotoInteractive(page, '/management/nothing-here');

    await expect(page).toHaveTitle('No Access - BowlNEBA');
  });

  test('only portal pages ask search engines to stay away', async ({ page }) => {
    await signIn(page, ADDRESSES);

    await page.goto('/management');
    await expect(page.locator('meta[name="robots"]')).toHaveAttribute('content', 'noindex, nofollow');
    await page.goto('/');
    await expect(page.locator('meta[name="robots"]')).toHaveCount(0);
  });

  for (const address of [CENTERS_PAGE, '/management/bowlers', '/management/nothing-here']) {
    test(`someone with another module is refused at ${address} and keeps their menu`, async ({ page }) => {
      await signIn(page, ADDRESSES);

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      await expectNoAccess(page, address);
      await expect(page.getByRole('link', { name: 'Go to Management home' })).toBeVisible();
    });
  }

  test('a link inside the portal to a refused page shows the no-access page', async ({ page }) => {
    await signIn(page, ADDRESSES, CENTERS);
    await gotoInteractive(page, '/management');
    await signIn(page, ADDRESSES);

    await showMenu(page);
    await menu(page).getByRole('link', { name: 'Bowling Centers' }).click();

    await expectNoAccess(page, CENTERS_PAGE);
    await showMenu(page);
    await expect(menu(page).getByRole('link', { name: 'Bowling Centers' })).toHaveCount(0);
  });

  test('a person who may view but not verify a bowler sees the data and no action', async ({ page }) => {
    await signIn(page, ADDRESSES);
    await gotoInteractive(page, `${ADDRESSES_PAGE}?filter=all&bowler=${MOCK_ADDRESS_VIEW_BOWLER_ID}`);

    await expect(page.getByRole('heading', { name: 'Viewer, Val', level: 2 })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Look up' })).toHaveCount(0);
  });

  test('a person who may view but not verify a center sees the data and no action', async ({ page }) => {
    await signIn(page, CENTERS);
    await gotoInteractive(page, `${CENTERS_PAGE}/${MOCK_CENTER_OPEN}`);

    await expect(page.getByRole('heading', { name: 'Birchwood Lanes', level: 1 })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Check address' })).toHaveCount(0);
  });

  test('a blocked action can be reached, says why, and works once nothing blocks it', async ({ page }, testInfo) => {
    const id = perProjectBowlerId(MOCK_ADDRESS_PORTAL_BOWLER_ID, testInfo.project.name);
    await page.request.post(`http://localhost:5151/__mock/addresses/reset?id=${id}`);
    await signIn(page, ADDRESSES, VERIFY);
    await gotoInteractive(page, `${ADDRESSES_PAGE}?filter=unverified&bowler=${id}`);
    await page.getByRole('button', { name: 'Look up' }).click();
    const save = page.getByRole('button', { name: 'Save', exact: true });

    await save.focus();
    await expect(save).toBeFocused();
    await expect(save).toHaveAccessibleDescription('Choose a match, or keep what you typed.');
    await page.keyboard.press('Enter');
    await expect(page.getByText('Address saved')).toHaveCount(0);

    await page.getByRole('radio').first().check();
    await expect(save).not.toHaveAttribute('aria-disabled', 'true');
    await save.click();
    await expect(page.getByText('Address saved', { exact: true })).toBeVisible();
  });
});

test.describe('Management Portal drawer', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test.beforeEach(async ({ page }) => {
    await signIn(page, ADDRESSES, CENTERS);
    await gotoInteractive(page, '/management');
  });

  test('keyboard: opens, holds focus, and gives it back on Escape', async ({ page }) => {
    const button = page.getByRole('button', { name: 'Open menu' });

    await button.focus();
    await page.keyboard.press('Enter');
    await expect(menu(page).getByRole('link', { name: 'Home' })).toBeFocused();
    await expect(page.locator('main')).toHaveAttribute('inert', '');

    await page.keyboard.press('Escape');
    await expect(button).toBeFocused();
    await expect(page.locator('main')).not.toHaveAttribute('inert');
  });

  test('closes after choosing a page', async ({ page }) => {
    await page.getByRole('button', { name: 'Open menu' }).click();
    await menu(page).getByRole('link', { name: 'Bowling Centers' }).click();

    await expect(page.getByRole('heading', { name: 'Bowling Centers', level: 1 })).toBeVisible();
    await expect(page.locator('#management-menu')).not.toBeInViewport();
    await expect(page.locator('main')).not.toHaveAttribute('inert');
  });

  test('closes on the backdrop', async ({ page }) => {
    await page.getByRole('button', { name: 'Open menu' }).click();
    await page.locator('.portal-backdrop').click({ position: { x: 380, y: 400 } });

    await expect(page.locator('#management-menu')).not.toBeInViewport();
  });

  test('closes on its own button and gives focus back', async ({ page }) => {
    await page.getByRole('button', { name: 'Open menu' }).click();

    await page.getByRole('button', { name: 'Close menu' }).click();

    await expect(page.locator('#management-menu')).not.toBeInViewport();
    await expect(page.getByRole('button', { name: 'Open menu' })).toBeFocused();
  });
});
```

##### `tests/e2e/docs-screenshots/management-portal.spec.ts` (edit)
Header comment, `outDir`, `waitForDropdownAnimation` and the `account menu + home`, `no access` and phone tests stay, with these changes: sign in with `Bowlers.ViewAddresses,BowlingCenters.ViewCenters` everywhere; the Home wait becomes `getByText('bowler addresses are not verified')`. Add the imports and lock at the top, and replace the loop and the grayed-out test.

```ts
import { useMockLock } from '../mock-lock';
import { MOCK_ADDRESS_VIEW_BOWLER_ID } from '../mock-api/mock-api-server';

const MOCK_API = 'http://localhost:5151';
const PERMISSIONS = 'Bowlers.ViewAddresses,BowlingCenters.ViewCenters';

useMockLock('bowler-address-counts');
```
```ts
  test.afterEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/bowler-addresses/counts/reset`);
    await page.request.post(`${MOCK_API}/__mock/reset?path=/bowlers/addresses/counts`);
  });

  for (const [name, setUp, text] of [
    ['nothing-waiting', '/__mock/bowler-addresses/counts?unverified=0&notSent=0', 'Nothing is waiting'],
    ['could-not-check', '/__mock/fail?path=/bowlers/addresses/counts&status=400', 'Could not check Addresses'],
  ]) {
    test(name, async ({ page }) => {
      await page.request.post(`${MOCK_API}${setUp}`);
      await page.goto('/management');
      await expect(page.getByText(text)).toBeVisible();
      await expect(page.locator('.work')).toHaveAttribute('aria-busy', 'false');

      await page.screenshot({ path: path.join(outDir, `${name}.png`) });
    });
  }

  test('grayed-out button', async ({ page }) => {
    await page.request.post('/__test/login?permissions=Bowlers.ViewAddresses,Bowlers.VerifyAddresses');
    await gotoInteractive(page, `/management/bowlers/addresses?filter=all&bowler=${MOCK_ADDRESS_VIEW_BOWLER_ID}`);
    await page.getByRole('button', { name: 'Look up' }).click();
    await expect(page.getByText('Choose a match, or keep what you typed.')).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'blocked-button.png') });
  });
```

##### `tests/e2e/docs-screenshots/verify-bowler-address.spec.ts` (new, outline)
Sign in with view and verify. `outDir` `docs/help/images/verify-bowler-address`. Shots: list with panel (view bowler, `filter=all`); matches after Look up; Keep what I typed with the checkbox (`MOCK_ADDRESS_NONE_BOWLER_ID` filled in); failed send note (stale pending bowler); phone layout. Save nothing.

##### `tests/e2e/docs-screenshots/verify-bowling-center-address.spec.ts` (new, outline)
Shots: grid; record; Check address with matches; phone grid with a row open. Save nothing. The fixture names start "Mock"; rename them to invented real-looking names if they look wrong in the help pages.

#### Tests for the two biggest risks (added 2026-12-03 at the product owner's request)

Two things in this design rest on behaviour nobody has run:

1. **The unsaved-changes guard** must catch sidebar links, list rows, plain links, Back and reload. bUnit cannot show this, because its navigation fake is not a browser.
2. **A refused save must keep its reason.** The website clears error bodies on address paths unless they are 4xx `application/problem+json`. A browser test talks only to the mock API, so one API test proves the real API sends that type, and the browser test proves the page shows the reason when it does.

These specs are required, not optional. Each lands in the same commit as the page it covers. If a guard test fails because `NavigationLock` does not see a click, stop and change the design (for example, guard rows and sidebar links in the page); do not weaken or skip the test.

##### `tests/e2e/AddressUnsavedChanges.spec.ts` (new)

```ts
import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_ADDRESS_CONFLICT_BOWLER_ID, MOCK_CENTER_OPEN } from './mock-api/mock-api-server';

// Nothing here saves, so the mock's data never changes and the specs can share it.
const ADDRESSES_PAGE = '/management/bowlers/addresses';
const START = `${ADDRESSES_PAGE}?filter=unverified&bowler=${MOCK_ADDRESS_CONFLICT_BOWLER_ID}`;
const EDITED = '99 Unsaved Rd';

async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=Bowlers.ViewAddresses,Bowlers.VerifyAddresses,'
    + 'BowlingCenters.ViewCenters,BowlingCenters.VerifyAddress');
}

const prompt = (page: Page) => page.locator('.neba-modal-backdrop').filter({ hasText: 'Discard unsaved changes?' });
const stay = (page: Page) => page.locator('.confirm-action-modal-cancel').click();
const leave = (page: Page) => page.locator('.confirm-action-modal-confirm').click();
const street = (page: Page, form = 'bowler') => page.locator(`#${form}-street`);
const row = (page: Page, name: RegExp) => page.getByRole('link', { name });

async function edit(page: Page, form = 'bowler', value = EDITED): Promise<void> {
  await expect(street(page, form)).toBeVisible();
  await street(page, form).fill(value);
  await street(page, form).press('Tab'); // fields bind on change
}

async function clickSidebar(page: Page, name: string): Promise<void> {
  if ((page.viewportSize()?.width ?? 0) <= 900) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }

  await page.getByRole('navigation', { name: 'Management' }).getByRole('link', { name, exact: true }).click();
}

test.describe('Unsaved bowler address', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
    await gotoInteractive(page, START);
    await edit(page);
  });

  test('a sidebar link asks first, Stay keeps the input, Leave goes', async ({ page }) => {
    await clickSidebar(page, 'Home');
    await expect(prompt(page)).toBeVisible();
    await stay(page);
    await expect(street(page)).toHaveValue(EDITED);
    expect(new URL(page.url()).pathname).toBe(ADDRESSES_PAGE);

    await clickSidebar(page, 'Home');
    await leave(page);
    await expect(page.getByRole('heading', { name: 'Home', level: 1 })).toBeVisible();
  });

  test('another bowler in the list asks first', async ({ page }) => {
    await row(page, /Filler, 02/).click();

    await expect(prompt(page)).toBeVisible();
    await stay(page);
    await expect(street(page)).toHaveValue(EDITED);
    expect(page.url()).toContain(MOCK_ADDRESS_CONFLICT_BOWLER_ID);
  });

  test('the guard is still on after the person has left once', async ({ page }) => {
    await row(page, /Filler, 02/).click();
    await leave(page);
    await expect(page.getByRole('heading', { name: /Filler, 02/, level: 2 })).toBeVisible();

    await edit(page);
    await row(page, /Filler, 03/).click();

    await expect(prompt(page)).toBeVisible();
  });

  test('a plain link out of the portal asks first', async ({ page }) => {
    await page.getByRole('link', { name: 'Back to BowlNEBA' }).click();

    await expect(prompt(page)).toBeVisible();
    await stay(page);
    await expect(street(page)).toHaveValue(EDITED);
  });

  test('paging and searching keep the form and do not ask', async ({ page }) => {
    await page.getByRole('link', { name: 'Next', exact: true }).click();
    await expect(page).toHaveURL(/page=2/);
    await expect(prompt(page)).toHaveCount(0);

    await page.getByRole('searchbox', { name: 'Search by name' }).fill('Filler');
    await expect(row(page, /Filler, 01/)).toBeVisible();
    await expect(prompt(page)).toHaveCount(0);
    await expect(street(page)).toHaveValue(EDITED);
  });

  test('reloading the tab asks first', async ({ page, browserName }) => {
    test.skip(browserName === 'webkit', 'WebKit does not raise beforeunload reliably under automation.');
    // Prove the page knows the form is dirty before relying on the browser's own prompt.
    await row(page, /Filler, 02/).click();
    await expect(prompt(page)).toBeVisible();
    await stay(page);

    const dialog = page.waitForEvent('dialog');
    void page.evaluate(() => { setTimeout(() => location.reload(), 0); });
    const asked = await dialog;

    expect(asked.type()).toBe('beforeunload');
    await asked.dismiss();
    await expect(street(page)).toHaveValue(EDITED);
  });
});

test('the browser Back button asks before it drops a bowler address', async ({ page }) => {
  await signIn(page);
  await gotoInteractive(page, START);
  await row(page, /Filler, 02/).click();
  await expect(page.getByRole('heading', { name: /Filler, 02/, level: 2 })).toBeVisible();
  await edit(page);

  await page.goBack();

  await expect(prompt(page)).toBeVisible();
  await stay(page);
  await expect(street(page)).toHaveValue(EDITED);
  await expect(page.getByRole('heading', { name: /Filler, 02/, level: 2 })).toBeVisible();
});

test('a sidebar link asks before it drops a center address', async ({ page }) => {
  await signIn(page);
  await gotoInteractive(page, `/management/bowling-centers/${MOCK_CENTER_OPEN}`);
  await page.getByRole('button', { name: 'Check address' }).click();
  await edit(page, 'center');

  await clickSidebar(page, 'Home');

  await expect(prompt(page)).toBeVisible();
  await stay(page);
  await expect(street(page, 'center')).toHaveValue(EDITED);
});
```

##### `tests/e2e/AddressSaveRefusals.spec.ts` (new)

```ts
import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_ADDRESS_BAD_TOKEN_BOWLER_ID, MOCK_ADDRESS_CONFLICT_BOWLER_ID, MOCK_CENTER_CONFLICT,
} from './mock-api/mock-api-server';

// These records always refuse a save, so nothing in the mock changes. If the website dropped the error body, each page
// would show its "may or may not have gone through" wording instead.
async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=Bowlers.ViewAddresses,Bowlers.VerifyAddresses,'
    + 'BowlingCenters.ViewCenters,BowlingCenters.VerifyAddress');
}

async function pickFirstMatchAndSave(page: Page): Promise<void> {
  await page.getByRole('button', { name: 'Look up' }).click();
  await page.getByRole('radio').first().check();
  await page.getByRole('button', { name: 'Save', exact: true }).click();
}

const openBowler = (page: Page, id: string) =>
  gotoInteractive(page, `/management/bowlers/addresses?filter=unverified&bowler=${id}`);

test('a refused bowler save shows the reason the API gave', async ({ page }) => {
  await signIn(page);
  await openBowler(page, MOCK_ADDRESS_BAD_TOKEN_BOWLER_ID);

  await pickFirstMatchAndSave(page);

  await expect(page.getByText('The match is no longer valid. Look up again.')).toBeVisible();
  await expect(page.getByText(/may or may not have gone through/)).toHaveCount(0);
});

test('a bowler save conflict is reported as a conflict', async ({ page }) => {
  await signIn(page);
  await openBowler(page, MOCK_ADDRESS_CONFLICT_BOWLER_ID);

  await pickFirstMatchAndSave(page);

  await expect(page.getByText('Someone else changed this bowler first.')).toBeVisible();
});

test('a center save conflict is reported as a conflict', async ({ page }) => {
  await signIn(page);
  await gotoInteractive(page, `/management/bowling-centers/${MOCK_CENTER_CONFLICT}`);
  await page.getByRole('button', { name: 'Check address' }).click();

  await pickFirstMatchAndSave(page);

  await expect(page.getByText('Someone else saved this center first.')).toBeVisible();
});
```

##### `tests/Neba.Api.Tests/ErrorHandling/AddressProblemContentTypeTests.cs` (new)

The real endpoints, validators, JWT pipeline and error setup, with the handlers stubbed. It goes in the commit that adds the center save endpoint (the later of the two).

```csharp
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Neba.Api.Contracts.Security;
using Neba.Api.ErrorHandling;
using Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;
using Neba.Api.Security;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;

using Npgsql;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.ErrorHandling;

// The website keeps the body of a 4xx on the address routes only when it is application/problem+json, and reads the
// reason from it. These tests hold the API to that.
[IntegrationTest]
[Component("ErrorHandling")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
[Collection<SecurityDbContextFixture>]
public sealed class AddressProblemContentTypeTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string Reason = "A made-up reason for the test.";

    private static readonly Type[] HostedTypes =
    [
        typeof(SaveBowlerAddressEndpoint), typeof(SaveBowlerAddressRequestValidator),
        typeof(SaveBowlingCenterAddressEndpoint), typeof(SaveBowlingCenterAddressRequestValidator),
    ];

    private readonly Mock<NebaMessaging.ICommandHandler<SaveBowlerAddressCommand, Updated>> _bowlerHandler = new(MockBehavior.Strict);
    private readonly Mock<NebaMessaging.ICommandHandler<SaveBowlingCenterAddressCommand, Updated>> _centerHandler = new(MockBehavior.Strict);

    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = TestAccessTokenFactory.Settings.Issuer,
            ["JwtSettings:Audience"] = TestAccessTokenFactory.Settings.Audience,
            ["JwtSettings:SigningKey"] = TestAccessTokenFactory.Settings.SigningKey,
            ["WebsiteSettings:BaseUrl"] = "https://bowlneba.com",
        });

        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(fixture.ConnectionString).Build());
        builder.Services.AddSingleton(_bowlerHandler.Object);
        builder.Services.AddSingleton(_centerHandler.Object);
        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(SaveBowlerAddressEndpoint).Assembly];
                options.Filter = type => HostedTypes.Contains(type);
            })
            .AddVersioning();
        builder.Services.AddFusionCache();
        builder.AddSecurity();

        _app = builder.Build();
        await _app.UseSecurityInfrastructureAsync();

        // The same settings as SeriesApiHost: the naming policies stay off because they are process-wide.
        _app.UseFastEndpoints(config =>
        {
            config.Serializer.Options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            config.Binding.UsePropertyNamingPolicy = false;
            config.Validation.UsePropertyNamingPolicy = false;
            config.Errors.ConfigureErrorHandling();
        });

        await _app.StartAsync();

        var address = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        _client = new HttpClient { BaseAddress = new Uri(address) };
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.StopAsync();

        // Deliberately not disposing _app - see docs/learnings/testing.md.
    }

    private async Task<HttpResponseMessage> PutAsync<TBody>(string url, TBody body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri(url, UriKind.Relative))
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestAccessTokenFactory.Create(
            permissions: [Permissions.VerifyBowlerAddresses, Permissions.VerifyBowlingCenterAddress]));

        return await _client.SendAsync(request, ct);
    }

    private static async Task ShouldBeProblemWithReasonAsync(HttpResponseMessage response, HttpStatusCode status, CancellationToken ct)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        (await response.Content.ReadAsStringAsync(ct)).ShouldContain(Reason);
    }

    private static Error Refusal(HttpStatusCode status)
        => status == HttpStatusCode.Conflict
            ? Error.Conflict("Test.Conflict", Reason)
            : Error.Validation("Test.Validation", Reason);

    [Theory(DisplayName = "A refused bowler address save should be problem details that carry the reason")]
    [InlineData(HttpStatusCode.Conflict, TestDisplayName = "409")]
    [InlineData(HttpStatusCode.UnprocessableEntity, TestDisplayName = "422")]
    public async Task SaveBowlerAddress_ShouldReturnProblemJson_WhenRefused(HttpStatusCode status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _bowlerHandler
            .Setup(h => h.HandleAsync(It.IsAny<SaveBowlerAddressCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Refusal(status));
        var body = SaveBowlerAddressRequestFactory.Create();

        // Act
        using var response = await PutAsync($"/bowlers/{body.BowlerId}/address", body, ct);

        // Assert
        await ShouldBeProblemWithReasonAsync(response, status, ct);
    }

    [Theory(DisplayName = "A refused center address save should be problem details that carry the reason")]
    [InlineData(HttpStatusCode.Conflict, TestDisplayName = "409")]
    [InlineData(HttpStatusCode.UnprocessableEntity, TestDisplayName = "422")]
    public async Task SaveBowlingCenterAddress_ShouldReturnProblemJson_WhenRefused(HttpStatusCode status)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _centerHandler
            .Setup(h => h.HandleAsync(It.IsAny<SaveBowlingCenterAddressCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Refusal(status));
        var body = SaveBowlingCenterAddressRequestFactory.Create();

        // Act
        using var response = await PutAsync($"/bowling-centers/{body.CertificationNumber}/address", body, ct);

        // Assert
        await ShouldBeProblemWithReasonAsync(response, status, ct);
    }
}
```

If either test shows another content type, fix the API's error setup or the redactor's rule before building the pages; do not change the assertion.

#### Test list additions from the code draft

- Redactor: on an address path, a 4xx that is not `application/problem+json` is cleared.
- `AddressLookupState.From` theory: `Validation` gives Rejected with the message; other errors and `isAvailable: false` give Unavailable; announcement "No matches", "1 possible match", "2 possible matches".
- `AddressFormModel`: both `From` overloads; `Matches` against `HasSameAddressText` (case, outer spaces); both validate methods; trimming and null optionals in the two request builders.
- `AddressText` and `BowlerAddressesModule.Href` (page 1 omitted, values escaped); `RecordHref`; `StatusPillClass`.
- `AddressMatchList`: two identical unselectable matches render.
- `ManagementPager`: disabled buttons (not absent) at the ends; `ShowPageNumber` gives "Page 1 of 2"; `AriaLabel`.
- `DelayedSkeleton`: it uses the real clock, so tests set `DelayMs` and `MinimumDisplayMs`; nothing shows during the delay.
- Panel: status pill theory; Skip only after a lookup; field errors appear per field and clear on edit; map-down save keeps an existing mark; region load failure and retry.
- Page: leaving during a save still toasts "Address saved" or "Address not saved" and refreshes; "Nothing to skip to"; resend 404 and 422; panel load failure wording; reload after conflict focuses the heading.
- Center: the two blocked-Save reasons; Cancel disabled while saving; grid range text above the table.
- Group 5 labels follow `ShowCountry`, not the country value.
- E2E: Home counts assertions live only in `ManagementPortalHome.spec.ts`; specs that save call `/__mock/addresses/reset?id=` first, so retries and a reused server start clean; lookup `last-request` path is `/address-lookups:{street}` (URL-encode it).

#### Test support: checked and not checked

- Checked with a small throwaway program on Refit 17.1.0 and a stub handler: the redactor runs before the `IApiResponse` comes back; `ContentHeaders` is set at that point; a problem+json body with an `errors` array gives a `ValidationApiException` without throwing; a 409 keeps its `Content`; clearing `Content` on a 500 leaves it empty.
- Settled in commit 15 (`ApiServicesAddressClientTests`): the DI-registered client with `ApiExecutor`; a 2xx body that fails to parse; `ValidationApiException` keeping parsed problem details after `Content` is cleared.
- None of this code has been compiled, linted or run.
- That the real API's 409 and 422 responses carry `application/problem+json`; `AddressProblemContentTypeTests` above settles it.
- bUnit 2.15.2: that `[SupplyParameterFromQuery]` follows `NavigationManager` in these hosts, including the page's own replace navigations; `ChangeAsync` on the match radios.
- The duplicate `@key` fix and the pipeline test's lack of scope validation rest on knowledge of Blazor and .NET, not a run.
- Phase 1 factory signatures were read from this plan; `AddressFactory.Valid*` members are assumed as Phase 1 uses them.
- Accessible names in the Playwright code come from reading the draft markup. `.work` and Home's "Nothing is waiting" are carried over from the current docs spec.
- Whether the mock's `export *` and the new `mock-projects.ts` load under `tsx`.

### Mockups

In `docs/plans/mockups/address-verification/` (made early, to confirm the flow):

- `bowler-addresses.html`: the Bowlers > Addresses page, clickable. Confirmed.
- `center-icons.html`: sidebar icon choices. Option 6, office block (`domain`), chosen.
- `centers.html`: the Bowling Centers grid (dense table layout from the portal design), with search, paging, load failure, and the phone layout (tap a row for status).
- `center-record.html`: one center (facts beside the work), with Check address in place, matches, partial only, no matches, map down, save conflict, view only, and a center with no certification number. The "Address saved." line stands for a toast. Confirmed, as is `centers.html`.

## Commit plan

All commits go on branch `295-feature-address-verification-for-bowlers-and-bowling-centers`; the pull request targets `release/v1.5.0`. `<Version>` is already 1.5.0. Each commit holds its code and tests and must build and pass before the next. "Groups A to I" are the Phase 1 test groups; "UI groups 1 to 9" are the Phase 2 ones. A file that appears in several commits takes only the part that commit needs; add Refit methods, contracts and test factories with the commit that first uses them.

### API

1. **Add address verification plan**
   Gives the work a written design before code. Files: this plan, `docs/plans/mockups/address-verification/`.

2. **Add address verification terms to the ubiquitous language**
   Fixes the words the code uses. Files: `docs/ubiquitous-language.md`.

3. **Add address state and row versions**
   Stores verification state and stops two writers from overwriting each other. Files: `Bowler.cs` (state and methods, **without** raising `BowlerAddressSendRequested`; commit 7 adds that), `SoftwareAddressStatus.cs`, `BowlerErrors.cs`, `Address.cs`, `BowlingCenter.cs` (`VerifyAddress`), `BowlingCenterErrors.cs`, both entity configurations, the `AddAddressVerification` migration, `BowlerWeeklySyncJob.cs` (conflict handling), `BowlerFactory.cs`, `ConflictInjectingInterceptor.cs`, the audit inventory snapshot, `HallOfFameInductionConfigurationTests.cs` (test model). Tests: group A without the event cases (plus `Contacts/Domain/AddressInRegionTests.cs`), group B, the concurrency cases in group F.

4. **Keep verified addresses through the Software sync**
   Without this, the next sync would undo a verified address, so it lands before anything can verify one. Files: `LegacyBowlerMapping.cs`, `LegacyContactMapping.cs`, `LegacyContactAlerts.cs`. Tests: the rest of group F.

5. **Add the Azure Maps address lookup**
   The lookup stands alone and nothing calls it yet. First test `geocode:batch` with the search-only role against the real account; if refused, ask the product owner before granting more. Files: `Geography/`, `AzureMaps/`, `InfrastructureConfiguration.cs`, `appsettings.json` (`AzureMaps`), `AppHost.cs` and `maps.bicep` (Maps account and role; no workflow settings were needed), `StubHttpMessageHandler.cs`, geography factories, `docs/learnings/aspire-deploy.md`. Tests: group E, `AzureMapsWiringTests`, `InfrastructureConfigurationTests`.

6. **Add the Software write login settings**
   Puts the new secrets and grants in place before any code writes. Files: `LegacySettings.cs`, `LegacyWriteConnectionFactory.cs`, `LegacyConfiguration.cs` (settings and validation), `appsettings.json` (`Legacy`), `AppHost.cs` (`piivault` secrets), `cd.yml`, `hotfix.yml`, `staging.yml`, the grant script under `data-migration/`. Tests: group I for settings and vault access, `LegacyWriteConnectionFactoryTests`. Keep the login's name out of commit text.

7. **Send verified bowler addresses to the Software**
   The event, its raising and its one job must arrive together (`FeatureBoundaryTests`). Files: `BowlerAddressSendRequested.cs`, the raising lines in `Bowler.cs`, `ISoftwareAddressWriteBack.cs`, `LegacySoftwareAddressWriteBack.cs`, the job and its row, exception and mapping files under `Legacy/Bowlers/`, `IJobAttempt.cs`, `HangfireJobAttempt.cs`, `BackgroundJobConfiguration.cs`, `LegacyConfiguration.cs` (registrations), `LegacySqlServerFixture.cs`, `LegacyRestrictedLogin.cs`, `LegacySoftwareBowlersTable.cs`, `LegacySoftwareRowHold.cs`, legacy row factories. Tests: group G, `Architecture/LegacyWriteConnectionTests`, the event cases of group A.

8. **Add bowler and center address permissions**
   Endpoints need the policies to exist. Files: `Permission.cs`, `PolicyExtensions.cs`, `SecurityRoleSeeder.cs`, `docs/policies/README.md`, `docs/policies/can-look-up-addresses.md`. Tests: group H without the exposure and write-connection tests. Run `Neba.Website.Tests` too (the permission override screen counts permissions).

9. **Add bowler address read endpoints**
   The list, counts and detail the page reads. Files: `LikePattern.cs`, `BowlerNameSearch.cs`, `SearchBowlersQueryHandler.cs`, the filter and predicates, the three query folders with endpoints and summaries, their contracts and `IBowlersApi` methods, `Name.cs`, `NoStorePreProcessor.cs`, factories. Tests: groups C and D for these, `BowlerContactExposureTests` allowances.

10. **Add bowling center record endpoints**
    Staff reads that include closed centers. Files: `ListBowlingCenterRecords/`, `GetBowlingCenterRecord/`, contracts, `IBowlingCentersApi` methods, factories. Tests: groups C and D for these.

11. **Add the address lookup endpoint**
    Both forms call it before they can save. Files: `Features/AddressLookups/`, its contracts and `IAddressLookupsApi`, `AddressRegions.cs`, factories. Tests: group D for lookup, `AddressRegionsTests`, lookup cases in `AddressContractRedactionTests`.

12. **Add bowler address save and resend endpoints**
    The first way to change an address from the website; the sync rule and job are already in place. Files: `SaveBowlerAddress/`, `ResendBowlerAddress/`, `BowlerAddressResultSender.cs`, `BowlerAddressSaving.cs`, contracts, `IBowlersApi` methods, factories. Tests: group D for these, redaction and exposure additions. Also add the `SaveBowlerAddressRequest.Address` allowance to `BowlerContactExposureTests`, the save and resend methods to `IBowlersApi`, and the `SaveBowlerAddress`/`ResendBowlerAddress` row to the deceased table in `docs/learnings/backend.md` (commit 9 added only the read rows).

13. **Add the bowling center address save endpoint**
    Includes the cache tag so public pages show the new address. Files: `SaveBowlingCenterAddress/`, `BowlingCenter.cs` and `BowlingCenterErrors.cs` (US-only rule), `CacheDescriptors.cs` (bowling centers tag), the two tournament query tests, contracts, factories, `docs/learnings/backend.md`. Tests: group D for this, `AddressProblemContentTypeTests` (it needs both save endpoints).

14. **Add a Canadian provinces list**
    Bowler addresses can be in Canada. Files: the API addition code, `IReferenceDataService.cs`, `ReferenceDataService.cs`, the mock route. Tests: UI group 1.

### Website

15. **Keep address bodies out of website errors and stop unsafe retries**
    Must be in place before any page handles an address. Files: `ApiServicesConfiguration.cs` (both the Phase 1 and Phase 2 edits; where they differ, Phase 2 is current). Tests: UI group 2 and the Phase 1 client tests, including the documents client.

16. **Re-arm the unsaved-changes guard after a confirmed leave**
    A page that stays open across navigations needs it. Write the failing test first. Files: `DirtyFormGuard.razor`, `docs/learnings/blazor-ui.md`. Tests: UI group 3.

17. **Add address routes to the e2e mock**
    Mocks go in before the pages that call them. Files: `mock-projects.ts`, `mock-addresses.ts`, `mock-api-server.ts`. Run the existing Playwright suite.

18. **Add shared address form parts**
    Both pages use them. Files: `neba_theme.css`, `DelayedSkeleton.razor`, `ManagementPager.razor` and style, `Management/AddressChecking/`, `BlockableButton.razor`, the new `Management/` factories and `PaginationResponseFactory.cs`, `docs/architecture/blazor.md`. Tests: UI group 5 and the shared tests added by the code draft.

19. **Add the bowler addresses page**
    The first real module; the samples stay until commit 21. Before building the rest, try the guard in a browser against a sidebar link, a list row and Back. Files: `Management/Bowlers/Addresses/`, `ManagementGroups.cs` (add `Bowlers`, keep the placeholders), `ManagementModuleCatalog.cs` (register the module), `ManagementPortalConfiguration.cs` (register the waiting-work source), test hosts and helpers, `verify-bowler-address.md` and its screenshot spec. Tests: UI group 6; `BowlerAddresses.spec.ts`, `ManagementPortalHome.spec.ts`, and `AddressUnsavedChanges.spec.ts` and `AddressSaveRefusals.spec.ts` **without their center tests**.

20. **Add the bowling center pages**
    Adds a module with no group heading. Files: `ManagementModule.cs`, `ManagementSidebar.razor` and style, `ManagementModuleFactory.cs`, `Management/BowlingCenters/`, `ManagementModuleCatalog.cs` (register the module), `ManagementModuleCatalogTests.cs` (group no longer required), center test hosts, `verify-bowling-center-address.md` and its screenshot spec. Tests: UI groups 4, 7 and 8; `BowlingCenterRecords.spec.ts` and the center tests in the two risk specs.

21. **Remove the sample management modules**
    Both real modules now cover what the samples showed. Files: delete `Management/Samples/` and `SampleExclusionTests.cs`; `ManagementModuleCatalog.cs`, `ManagementPortalConfiguration.cs`, `Program.cs`, `ManagementGroups.cs` (final), `sonarcloud.yml`, the portal tests, `ManagementPortal.spec.ts`, the `management-portal` screenshot spec, help doc and images, `docs/architecture/management-portal.md`, `docs/policies/can-access-management-portal.md`, `docs/policies/README.md`. Tests: UI group 9; then the full .NET and Playwright suites.

### Outside the commits, before release

- Read the Azure Maps section of the Microsoft Product Terms on storing results. This blocks release.
- Run the write-login grant script on each copy of the database. The login already holds the address column grants; `SELECT` on `Deceased` is new. The GitHub secrets `LEGACY_DB_WEBSITE_USERNAME` and `LEGACY_DB_WEBSITE_PASSWORD` already exist for Production and Staging.
- Grant your own Azure sign-in a Maps role for local lookups.
