# 1099 Earnings by Calendar Year

Work out, for a calendar year, what each bowler earned that counts toward a Form 1099-MISC (tournament prize money and Series payouts), whether the year is ready to file, and show it on a read-only Management Portal page at any point in the year. GitHub issue #297 (parent #291). Filing is #299; SSN/name matching is #298.

## Implementing this plan

This file is about 12,000 lines. **Do not read it all.** Read the parts below, then for each commit only the sections the map names.

### Read first, in order

1. This section.
2. `## Decisions locked in during scoping`, including "UI flow (confirmed)" and the note under it about what later decisions changed.
3. The phase notes: Phase 1 "Code draft decisions (2026-12-09)" and "Not verified (Phase 1)"; Phase 2 "UI decisions", "Code draft decisions (2026-12-09)", "Mockups" and "Not verified (Phase 2)".
4. `## Commit plan`.
5. For each commit, only the sections in the map below.

### When two parts disagree

Decisions win, then the phase notes and code draft decisions, then the code drafts, then issue #297, the epic #291 and older docs. Where the plan names something the repo spells differently (a helper, a namespace, a parameter), the repo wins: use the real name and fix the plan in the same commit.

### State of the drafts

- **Nothing has been compiled or run.** The drafts were written against the repo as of 2026-12-09, and the riskiest names were checked by grep (listed as checked in each phase's notes). Expect small compile fixes.
- **Phase 1 is built before Phase 2 can compile.** Every Phase 2 file uses Phase 1's contracts, `ITaxReportingApi` and `Permissions.ViewTaxReadiness`.
- **Within Phase 1:** the reader drafts (commit 8) assume the schema from commit 4; the endpoints (commits 10 to 12) assume the readers and the permission (commit 7). `ITaxReportingApi` grows by commit: write only the methods whose use cases exist.
- **Known open risks** are in "Not verified (Phase 1)" and "Not verified (Phase 2)". The map below says which commit runs into each.

### For each commit

1. Read its entry in `## Commit plan` and the sections the map names.
2. Make the changes yourself, in this session.
3. Build: `dotnet build` (the solution, or the projects you touched).
4. Run only that area's tests, for example `dotnet test --filter-trait "Component=TaxReporting"`, `--filter-class "<Namespace.ClassName>"`, or for e2e `npm run test:e2e -- tests/e2e/TaxEarnings.spec.ts`. When a test fails, show the failing test's message, not the whole log. A test project with no matching test exits 8 ("Zero tests ran"); read each project's summary line.
5. Fix failures. If the code had to differ from the plan (a renamed type, a moved file, a dropped test), update the plan's draft and, if needed, the commit list.
6. Stage the commit's files by name (never `git add -A`), commit with the subject from the commit plan and the attribution trailer the session gives, then tick its box under "Progress" (the plan file goes into the next commit, or into this one if you edited it here).

### Do not

- **Do not spawn subagents.** Agents drafted this plan; the build happens in this one session, commit by commit.
- Do not add any check against the Software's database, or an `ISoftwarePrizeMoneySource` (API decisions: "No Software agreement check").
- Do not gate the earnings view on readiness. Readiness only blocks filing, which is #299.
- Do not show an SSN, its last four digits, its ciphertext or its hash anywhere; only yes/no "SSN on file".
- Do not cache any tax reporting query (`ICachedQuery`); issue #297 says "Do not cache", and the endpoints send `no-store`.
- Do not add screens or endpoints that edit thresholds; new years arrive by migration.
- Do not re-sync old tournaments; the backfill is the only fill for past years.
- Do not use colour alone for SSN on file, severity or the badge; words come first.
- Do not merge commits to save time, and do not commit until that commit builds and its tests pass.

### Before specific commits

- **Commit 4:** generate the migration with `dotnet ef migrations add AddTaxReportingEarnings` from `src/Neba.Api`. Reorder its columns by meaning (the repo rule), and compare its `HasData` rows with the draft. Set `PreviousMigration` in the migration test to the real latest migration (the draft assumes `20261209002136_AddBowlerSsns`). Docker must be running.
- **Commit 6:** the Legacy sync tests need SQL Server in Docker.
- **Commit 7:** check the Manager stale-claim list in `SecurityRoleSeederTests` is complete before adding `ViewTaxReadiness`.
- **Commit 8:** the EF translation risks in "Not verified (Phase 1)" (the `Concat` of two projections, `GroupBy(_ => 1)`, the `Series` name clash in `SeriesPayoutDating.cs`) surface here. If EF rejects the query, use the fallback written there (two grouped queries merged in memory). Run the `dotnet-data:optimizing-ef-core-queries` skill on the reader before committing.
- **Commit 10:** confirm the route edges: `GET /tax-years` serves from an empty route in the group, a non-numeric year gives 400, and (in commit 11) the literal `counts` segment wins over `{bowlerId}`.
- **Commit 14:** the e2e mock must carry every `required` contract field, or Playwright fails in a way that looks like flakiness.
- **Commit 17:** start the stack (`aspire run`) to write the help doc with screenshots through the `help-documentation` skill. Check the "not verified" bUnit items here (`BunitNavigationManager.History`, the bound `<select>` value attribute, `receipt_long`). The product owner has not approved the new wording listed under Phase 2 "Code draft decisions"; ask before shipping it.
- **Before the PR:** the `<Version>` bump in `Directory.Build.props` (PR prep), and `docs/ubiquitous-language.md` must already hold the new terms (commit 13).

### Commit to section map

| Commit | Sections |
| --- | --- |
| 1 | None (the plan and mockups themselves) |
| 2 | Phase 1 › Domain and API layer › 6. Security, BowlerIdFormat move, BowlerSsn (BowlerIdFormat move) |
| 3 | Phase 1 › Domain and API layer › 1. Domain (TaxYear, TournamentEarningsRules, LeftOutReason, LeftOutRules, YearlyEarningsTotal); Phase 1 › Tests and factories › Factories, Full test code (TaxYearTests), Other test classes |
| 4 | Phase 1 › Domain and API layer › 2. Tournament.cs (edits), TournamentErrors.cs, SkippedResultDefinition.cs; Phase 1 › Database layer (every section through AppDbContextFixture); Decisions › Database decisions (2026-12-09); Phase 1 › Tests and factories › Factories, Fixture edits, Full test code (TournamentSkippedResultsTests, AddTaxReportingEarningsMigrationTests), Other test classes |
| 5 | Phase 1 › Domain and API layer › 1. Domain (SeriesPayoutFacts through TaxYearReadiness), 5. Contracts (the four `*Values` classes); Phase 1 › Tests and factories › Factories, Full test code (SeriesPayoutSettlementTests), Other test classes |
| 6 | Phase 1 › Domain and API layer › 3. SyncTournamentResultsJob.cs (diff); Phase 1 › Tests and factories › Full test code (SyncTournamentResultsJobTests) |
| 7 | Phase 1 › Domain and API layer › 6. Security (Permission.cs, SecurityRoleSeeder.cs); Phase 1 › Docs (policy rows); Phase 1 › Tests and factories › Full test code (SecurityRoleSeederTests), Other test classes (PermissionsTests, Neba.Website.Tests) |
| 8 | Phase 1 › Domain and API layer › 4. Feature root (YearlyEarningsFilter, TaxReportingFeatureConfiguration, Reader rows, YearlyEarningsReader signatures), 6. (BowlerSsn XML comment); Phase 1 › Database layer › SsnOnFile.cs, SeriesPayoutDating.cs, YearlyEarningsReader.cs, Where the SQL copies a domain rule, Pin test note; Phase 1 › Tests and factories › Factories, Full test code (YearlyEarningsReaderTests, LeftOutRulesPinTests), Other test classes |
| 9 | Phase 1 › Domain and API layer › 4. Feature root (TaxYearReadinessReader orchestration); Phase 1 › Database layer › TaxYearReadinessReader.cs; Phase 1 › Tests and factories › Other test classes (TaxYearReadinessReaderTests) |
| 10 | Phase 1 › Routes; Phase 1 › Domain and API layer › 4. Feature root (TaxYearsEndpointGroup, TaxYearRequestRules, TaxReportingErrors), 4b. Use cases (ListTaxYears, GetTaxYear, GetYearlyEarningsCounts), 5. Contracts, 7. Mapping; Phase 1 › Tests and factories › Factories, Full test code (TaxYearsAuthorizationTests), Other test classes |
| 11 | Phase 1 › Domain and API layer › 4b. Use cases (ListYearlyEarnings, GetBowlerYearlyEarnings), 5. Contracts, 7. Mapping; Phase 1 › Tests and factories › Factories, Full test code (ListYearlyEarnings tests, BowlerContactExposureTests), Other test classes |
| 12 | Phase 1 › Domain and API layer › 4b. Use cases (GetTaxYearReadiness), 5. Contracts, 7. Mapping; Phase 1 › Tests and factories › Factories, Other test classes |
| 13 | Phase 1 › Docs |
| 14 | Phase 2 › Tests and factories › Response factories, e2e mock and Playwright specs (mock-tax-reporting.ts, mock-api-server.ts) |
| 15 | Phase 2 › Module, Home and API client (ApiServicesConfiguration.cs); Phase 2 › Tests and factories › Client, module, sidebar, policy and Home tests (Services tests) |
| 16 | Phase 2 › Mockups; Phase 2 › Pages and components (all but YearlyEarnings); Phase 2 › Module, Home and API client (neba_theme.css); Phase 2 › Tests and factories › Page and component tests (TaxEarningsDisplayTests, TaxYearPickerTests, TaxYearReadinessPillTests, TaxYearReadinessPanelTests, YearlyEarningsTableTests) |
| 17 | Phase 2 › Mockups; Phase 2 › Pages and components (YearlyEarnings.razor, .razor.cs, .razor.css); Phase 2 › Module, Home and API client (TaxEarningsModule, ManagementGroups, ManagementModuleCatalog); Phase 2 › Docs; Phase 2 › Tests and factories › Client, module, sidebar, policy and Home tests (module, sidebar, policy, catalog), Page and component tests (TaxEarningsHost and the page tests, BowlerEarningsSourcesTests), e2e mock and Playwright specs (TaxEarnings, TaxEarningsErrors, ManagementPortal) |
| 18 | Phase 2 › Module, Home and API client (TaxEarningsWaitingWork, ManagementPortalConfiguration); Phase 2 › Tests and factories › Client, module, sidebar, policy and Home tests (TaxEarningsWaitingWorkTests, ManagementPortalPolicyTests), e2e mock and Playwright specs (ManagementPortalHome) |

### Mockups

Three static pages in `docs/plans/mockups/1099-earnings/`; **option 3 (`option-3.html`) is chosen** and is the source of truth for markup, text and layout, except where Phase 2 "Code draft decisions" says otherwise. `earnings.js` shows the exact text each state renders. Commits 16 and 17 use it; open it in a browser beside the page while building.

### Progress

- [x] 1. Add the 1099 earnings plan
- [x] 2. Move BowlerIdFormat into the Bowlers domain
- [x] 3. Add tax year and yearly earnings rules
- [x] 4. Store skipped results, results-recorded time and reporting thresholds
- [x] 5. Add tax year readiness rules
- [x] 6. Record skipped rows in the results sync
- [x] 7. Add the Tax.ViewReadiness permission
- [x] 8. Add the yearly earnings reader
- [x] 9. Add the tax year readiness reader
- [x] 10. Add tax year and earnings count endpoints
- [x] 11. Add yearly earnings list and bowler sources endpoints
- [x] 12. Add the tax year readiness endpoint
- [x] 13. Document tax reporting terms
- [x] 14. Add tax reporting response factories and the e2e mock
- [x] 15. Register the tax reporting API client
- [x] 16. Add 1099 Earnings display helpers and components
- [x] 17. Add the 1099 Earnings page
- [x] 18. Show the 1099 line on portal Home

## Decisions locked in during scoping

Decided 2026-12-09 with the product owner while planning. Where these differ from issue #297, #296's plan or the epic #291, these win.

### Scope

- **Earnings are viewable all year.** Readiness is a status the page and API report, never a gate on viewing earnings. Staff use the mid-year view to chase missing SSNs early. Blocking filing until the year is ready belongs to #299, not this ticket. *Supersedes* any reading of #297's "When a year is ready" as a gate on the earnings view.
- **"SSN on file" yes/no ships in #297.** The earnings list shows whether a `bowler_ssns` row exists for the bowler, nothing more: never the SSN, its last four digits, its ciphertext or its hash. *Supersedes* `docs/plans/ssn-storage-and-import.md` ("The 'on file' read is deferred to #298"). #298 later replaces the yes/no with the full TIN status (Unverified, Pending, Verified, ...).
- **The list shows everyone with earnings in the year**, highest total first, each marked at-or-over or under the threshold. Filters narrow it to at-or-over, at-or-over with no SSN, or left out. *Supersedes* #297's "The page lists each bowler at or above the threshold" (that wording is #299's review page; the filter still gives that view).
- **#297 includes a read-only portal page.** *Supersedes* the issue's labels (api, database, domain only). #299 adds Prepare and File to the same module.
- **Thresholds are seeded by migration** in a table keyed by tax year: 2025 = $600, 2026 = $2,000. No screen or endpoint edits them. A later year gets a row in a new migration once the IRS sets it. A year with no row shows "No threshold set for this year", treats every bowler as under it, and is not ready.
- Out of scope (from #297): credits and cups, side pots and brackets, entering prize money on the website, filing, deceased bowlers' and non-US bowlers' returns (they are listed as left out with the reason).

### Permissions and portal placement

- New permission `Tax.ViewReadiness` (C# `Permissions.ViewTaxReadiness`), as the epic #291 names it. Granted to Admin (automatic through `Permissions.List`), Webmaster and Manager (explicit entries in `SecurityRoleSeeder`). Not Tournament Director.
- It is the view permission that opens a new module. Every endpoint in this plan requires it; there are no actions.
- Sidebar: a new group **Tax Reporting** (`ManagementGroups.TaxReporting`, approved by the product owner). This ticket adds its first module, **1099 Earnings**. #298, #299 and #301 add their pages to this group.

### UI flow (confirmed)

Page **Tax Reporting → 1099 Earnings**, route `/management/tax/earnings`, query parameters `year`, `filter`, `page`.

1. Defaults to the current year in Eastern time. A year picker lists years that have tournaments. On load: the year's threshold (or "No threshold set for this year") and summary counts: bowlers at or over the threshold, how many of those have no SSN on file, total earnings.
2. Readiness panel, loaded separately from the list: "Ready" or "Not ready" with every failing check named (no threshold, tournament not finished, finished tournament without results, Series without a usable Placement Round, Series payout not settled, rows skipped because a bowler could not be matched), plus a stale Placement Round as a warning. A note says readiness only blocks filing (#299).
3. Earnings table, paged, highest total first; filter and page in the address. Columns: bowler, total, tournament prize money, Series payouts, at-or-over badge, SSN on file (yes/no). Filters: All with earnings · At or over threshold · At or over, no SSN · Left out (deceased, or address outside the US, with the reason and their earnings).
4. Expanding a row loads that bowler's sources: each tournament (name, end date, place, amount) and each Series payout (Series name, payout date, position, amount).
5. A portal Home line: "N bowlers over the 1099 threshold with no SSN on file" for the current year, linking to that filter. Uses the portal's count-endpoint pattern (`docs/architecture/management-portal.md`).

Read-only: no actions on the page.

Later decisions change this flow; where they disagree, they win. The summary counts sit in the page header and total earnings is not shown (Phase 2 "Mockups", option 3). Readiness is a pill in the header that opens the panel. Table columns are Bowler, Total, SSN on file, Threshold, Tournament prize money, Series payouts (Phase 2 "UI decisions"). The Home line reads "at or over the 1099 threshold" (Phase 2 "UI decisions").

### Non-functional targets (confirmed)

1. **Performance.** About 25–30 tournaments and a few hundred earners per year. Computed on every request, never an `ICachedQuery` (issue #297: "Do not cache"). The earnings list is paged (portal rule), sums done in SQL. Readiness is its own endpoint because it is its own REST resource (`GET /tax-years/{year}/readiness`) and the page loads it apart from the list.
2. **Concurrency.** Staff edit nothing here. The only new writes come from `SyncTournamentResultsJob` (when results were recorded, which rows were skipped); each run replaces that tournament's values. No concurrency token.
3. **Security.** Names beside amounts and the SSN-on-file mark are private financial data. Every response is `no-store` and uncached; no amount or bowler name goes into a log or alert (ids only). Skipped rows are stored by the Software's bowler id, never by name. Reads are not audited (nothing in the app audits reads).
4. **No external dependency.** Earnings and readiness read the website's tables only. Nothing in this feature queries the Software, so a Software outage cannot affect the page.
5. **Retention.** No new personal data stored. Skipped-row records last until that tournament's next sync replaces them. Threshold rows are kept for good.

### Database decisions (2026-12-09)

- **SSN on file** is read through a narrow class in `Features/TaxReporting` that exposes only the ids of bowlers who have a `bowler_ssns` row (never ciphertext or hash). It is added to `BowlerSsnAccessTests`' allow list, and `BowlerSsn`'s XML comment is updated. *Supersedes* the "read and written only through `BowlerSsnStore`" rule from #296 for this one read. #298 will need the same exception.
- **`tournaments.results_recorded_at_utc`** (new, nullable) is backfilled by the migration to the migration time for every Completed or Truncated tournament that already has results. No re-sync of old tournaments is planned: their skipped rows stay unknown (see "No Software agreement check" under API decisions).
- **A sync removes the stored result of any bowler it skips.** A skipped bowler keeps no result, so earnings never count money the Software no longer backs; the skip shows in readiness. This closes an existing gap (`UpsertResult` never removed a result).
- **Series readiness edge cases:** an Official Placement Round marked stale counts as settled but shows a warning. A Series with a payout date in the year that has no Placement Round, or whose Placement tournament was Cancelled, is listed as a failing check.
- **Defaults taken** (correct if wrong): a bowler with no address on file is *not* left out (they stay in the normal list; #299 blocks their filing). At-or-over filters and summary counts exclude left-out bowlers; "All with earnings" includes them, marked. The year picker lists years that have a tournament or a Finale. No new index (about 30 tournaments a year).

### API decisions (2026-12-09)

- **Left-out reason is shown, as a named exception to `BowlerContactExposureTests`.** `YearlyEarningsListItemResponse.LeftOutReasons` (`deceased`, `outsideUnitedStates`) is allowed, with a test that only `Permission:Tax.ViewReadiness` endpoints serve it. *Supersedes* the "returns no ... deceased mark from any endpoint" rule in `docs/learnings/backend.md` for this one property; update that text.
- **Year picker: 2026 onward, plus the current year**, limited to years with a tournament or a Finale. *Supersedes* the "years with a tournament or a Finale" default above. The API accepts any year 2000–2100, so 2025 stays reachable by URL (`?year=2025`) and its threshold row stays seeded.
- **A Series whose payout date cannot be derived** (payouts but no Placement Round, or a Cancelled Placement tournament) is placed in the year of its Finale date, else its latest stage tournament's end date, and fails a readiness check there.
- **No Software agreement check (product owner, 2026-12-09).** Readiness reads the website's tables only; nothing in this feature queries the Software. *Supersedes* #297's "Each bowler's tournament prize money agrees with the management software" and the tech-lead note asking for an `ISoftwarePrizeMoneySource`. Lost: detection of rows skipped by syncs that ran before this ships (backfill only), of Software corrections made after a sync without a re-sync, and of Software tournaments that never reached the website (the `/legacy` new-tournament backdoor is trusted to link them all). #297's done-when check for 2025 against the Software is a one-off query run outside the app.
- **Defaults taken** (correct if wrong): Home gets the current year from `GET /tax-years` (`IsCurrent`), then calls the counts endpoint, so the Eastern-year rule lives only in the API. No two-factor requirement in #297; it arrives with filing (#299). `BowlerIdFormat` moves to `Features/Bowlers/Domain` so TaxReporting can use it. Results of a bowler who disappears from the Software entirely are not removed (deferred until a real case); nothing reports them.

## Phase 1: API

Code draft. Nothing here was compiled or run; names were checked by grep. Where a draft and the repo disagree on a name, the repo wins: fix the plan in the same commit.

### Routes

Every endpoint is in `TaxYearsEndpointGroup` (`Configure("tax-years")`), version set `"TaxReporting"` 1.0, `Policies(Permissions.ViewTaxReadiness.PolicyName)`, `PreProcessor<NoStorePreProcessor<T>>`, `WithTags("Admin")`. None is an `ICachedQuery`.

| Route | Use case | Codes |
| --- | --- | --- |
| `GET /tax-years` | `ListTaxYears`: `Year`, `ThresholdAmount` (null if none), `IsCurrent` | 200, 401, 403 |
| `GET /tax-years/{year}` | `GetTaxYear`: threshold, `IsCurrent`, counts, `TotalEarnings` | 200, 400, 401, 403 |
| `GET /tax-years/{year}/earnings?filter=&page=&pageSize=` | `ListYearlyEarnings`: `PaginationResponse<YearlyEarningsListItemResponse>` | 200, 400, 401, 403 |
| `GET /tax-years/{year}/earnings/counts` | `GetYearlyEarningsCounts`: numbers only, for Home | 200, 400, 401, 403 |
| `GET /tax-years/{year}/earnings/{bowlerId}` | `GetBowlerYearlyEarnings`: one bowler's sources | 200, 400, 401, 403, 404 |
| `GET /tax-years/{year}/readiness` | `GetTaxYearReadiness`: every check | 200, 400, 401, 403 |

- The summary is its own resource (`GET /tax-years/{year}`), not part of the list: `PaginationResponse<T>` is a shared sealed record, and the summary does not change with filter or page.
- Home gets a separate counts endpoint because the portal rule allows numbers only, and `TotalEarnings` is an amount. `GetTaxYear` and `GetYearlyEarningsCounts` share `YearlyEarningsReader.SummarizeAsync`.
- No 404 for a year (a year with no data returns zeros and a null threshold). 404 for an unknown bowler; a known bowler with no earnings gets 200 with empty lists. Readiness is always 200: a year that is not ready is a list of failing checks, not an error. No 409 or 422: all reads.
- Validation (400): `year` 2000–2100 (`TaxYearRequestRules`, matching the threshold table's check); `filter` a known `YearlyEarningsFilter` name; `page` ≥ 1; `pageSize` 1–100 (copying `ListBowlerAddressesRequestValidator`); `bowlerId` passes `BowlerIdFormat`.

### Code draft decisions (2026-12-09)

The code drafts settled these. Correct any that are wrong.

1. `TaxYearReadiness.Evaluate(facts)`. The Series facts travel inside `TaxYearReadinessFacts` and `Evaluate` calls `SeriesPayoutSettlement.Check` itself. The plan passed in precomputed "settlementChecks"; this way every rule stays in the domain.
2. Check messages are fixed per `ReadinessCheckKind` (`Kind.Message`). Which Series step failed goes in a detail (`Step` = `Placement`/`Finale`, the same `PayoutStep.ToString()` that `GetSeriesAdvancement` uses). Messages never hold names or amounts.
3. `ReadinessDetailResponse` shape (the plan left it open): `LegacyBowlerId?`, `BowlerId?`, `BowlerName?`, `Step?`, `Reason?`, `RowCount?`, `Date?`, `Amount?` (a skipped row's Software prize money; null on every other detail).
4. One check per failing tournament or Series step; one SkippedResultRows check per tournament, with a detail row per skipped bowler. Checks are sorted by kind.
5. Which Series steps must settle: the steps of the prize fund positions (`SettledBy`). With no prize fund yet, the Placement step must still settle. "No Placement stage or a Cancelled Placement tournament" fails whether or not payouts exist (Phase 1 wording), in the year of the Finale date, else the latest stage end date.
6. `EarnerCount` and `TotalEarnings` include left-out bowlers, the same as the "All" filter. `AtOrOver*` counts exclude them. `LeftOutCount` is separate.
7. New `TournamentEarningsRules.Counts(status)` (Completed or Truncated) is the one home for "which tournaments pay earnings". The reader SQL copies it.
8. New `TournamentErrors.SkippedResultDuplicated` (aggregate invariant: one skipped row per legacy bowler, matching the composite key).
9. `ReplaceSkippedResults` is all or nothing: it validates every definition through `SkippedTournamentResult.Create` before it changes anything.
10. Contracts: amounts, `HasSsnOnFile` and `LeftOutReasons` get `[PrivateData]`, following the GET address-list precedent (`City`/`Region`). `BowlerName` stays unmarked, as on the address list.
11. Added contract constants `LeftOutReasonValues`, `ReadinessSeverityValues` (`blocking`/`warning`) and `ReadinessCheckKindValues` (added 2026-12-09 during Phase 2, so the website and the response factories can name check kinds without the internal SmartEnum). `YearlyEarningsFilter`, `LeftOutReason` and `ReadinessCheckKind` build from the contract constants, as `StageKind` does with `StageKindValues`.
12. DTO to response mapping happens in the endpoint (repo pattern). Handlers turn SmartEnums into `.Name` strings and keep typed ids, which the endpoint maps to strings.

**Negative Software payouts stay refused (product owner, 2026-12-09).** A skipped Software row with a negative `Payout` makes `SkippedTournamentResult.Create` fail (`software_prize_money >= 0` in the domain and the table). The whole `ReplaceSkippedResults` for that tournament is refused and the job logs it; results still save, and nothing on the website reports the gap (no Software agreement check). A negative payout is bad data to fix in the Software.

---

**Database choices:**

- **Zero amounts:** results and payouts of 0 are dropped from the totals and from the bowler sources.
- **TotalEarnings:** includes left-out bowlers (decision 6 above).
- **Skipped rows' Software prize money** (`software_prize_money`): no two-decimal rule, because the Software's `Payout` type is unverified. Postgres rounds on save.
- **ErrorCode:** required for Rejected and refused for the other reasons. The domain enforces this; there is no check constraint.
- **Readiness Series query:** loads every Series with a Finale or a stage tournament in the window, whether or not payouts are entered.
- **`SeriesPayoutDating`:** a new shared file so both readers read the same Series columns (see its section).

**Findings that changed the functional plan:**

- **Configurations are not loaded with `ApplyConfigurationsFromAssembly`.** `AppDbContext.OnModelCreating` lists each one with `modelBuilder.ApplyConfiguration(new XConfiguration())`, so the two new configurations need two new lines there.
- **`ListAsync` sends two commands, not one:** a `CountAsync`, then the page query, as `ListBowlerAddressesQueryHandler` does. Reword the planned SQL-capture test to: "the page command contains UNION ALL, GROUP BY and LIMIT". `SummarizeAsync` is one command.
- **The two new tables have no shadow id.** They are keyed like `SeriesPayoutConfiguration`/`SeriesPrizeConfiguration` (parent FK plus natural key) and `BowlerSsnConfiguration` (natural key), not with the `SponsorConfiguration` shadow-id pattern. The plan's keys require this.

### Domain and API layer

#### 1. Domain: `src/Neba.Api/Features/TaxReporting/Domain/`

##### TaxYear.cs
```csharp
namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A calendar year of earnings, in Eastern time.</summary>
internal static class TaxYear
{
    public const int MinYear = 2000;
    public const int MaxYear = 2100;

    /// <summary>The first year the year picker lists; earlier years stay reachable by URL.</summary>
    public const int FirstListedYear = 2026;

    public static TaxYearWindow Window(int year)
        => new(new DateOnly(year, 1, 1), new DateOnly(year + 1, 1, 1));

    public static int Containing(DateTimeOffset instant)
        => TimeZoneInfo.ConvertTime(instant, EasternTimeZone.Instance).Year;

    /// <summary>Years from <see cref="FirstListedYear"/> that have a tournament or a Finale, plus the current year, newest first.</summary>
    public static IReadOnlyList<int> ListedYears(IEnumerable<int> yearsWithEvents, int currentYear)
        => [.. yearsWithEvents
            .Where(year => year is >= FirstListedYear and <= MaxYear)
            .Append(currentYear)
            .Distinct()
            .OrderDescending()];
}

/// <summary>A half-open date range: <see cref="Start"/> included, <see cref="End"/> excluded.</summary>
internal readonly record struct TaxYearWindow(DateOnly Start, DateOnly End)
{
    public bool Contains(DateOnly date)
        => date >= Start && date < End;
}
```

##### TournamentEarningsRules.cs
```csharp
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

internal static class TournamentEarningsRules
{
    /// <summary>Only a Completed or Truncated tournament pays earnings. The reader's SQL copies this.</summary>
    public static bool Counts(TournamentStatus status)
        => status == TournamentStatus.Completed || status == TournamentStatus.Truncated;
}
```

##### LeftOutReason.cs
```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a bowler with earnings is left out of 1099 filing.</summary>
internal sealed class LeftOutReason
    : SmartEnum<LeftOutReason>
{
    public static readonly LeftOutReason Deceased = new(LeftOutReasonValues.Deceased, 0);

    public static readonly LeftOutReason OutsideUnitedStates = new(LeftOutReasonValues.OutsideUnitedStates, 1);

    private LeftOutReason(string name, int value)
        : base(name, value)
    { }
}
```

##### LeftOutRules.cs
```csharp
using Neba.Api.Contacts.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

internal static class LeftOutRules
{
    /// <summary>Every reason that applies. No address is not left out. The reader's SQL filter copies this.</summary>
    public static IReadOnlyCollection<LeftOutReason> ReasonsFor(bool isDeceased, Country? country)
    {
        List<LeftOutReason> reasons = [];

        if (isDeceased)
        {
            reasons.Add(LeftOutReason.Deceased);
        }

        if (country is not null && country != Country.UnitedStates)
        {
            reasons.Add(LeftOutReason.OutsideUnitedStates);
        }

        return reasons;
    }

    public static bool IsLeftOut(bool isDeceased, Country? country)
        => ReasonsFor(isDeceased, country).Count > 0;
}
```

##### YearlyEarningsTotal.cs
```csharp
namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A bowler's earnings for a tax year, by part. A new part (credits, cups) is another property.</summary>
internal sealed record YearlyEarningsTotal(decimal TournamentPrizeMoney, decimal SeriesPayouts)
{
    public static YearlyEarningsTotal None { get; } = new(0m, 0m);

    public decimal Total
        => TournamentPrizeMoney + SeriesPayouts;
}
```

##### SeriesPayoutFacts.cs
```csharp
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>What the readiness check needs to know about one Series' payouts.</summary>
internal sealed record SeriesPayoutFacts
{
    public required SeriesId SeriesId { get; init; }

    public required string SeriesName { get; init; }

    public required bool HasPlacementStage { get; init; }

    /// <summary>The Placement tournament's end date; null when there is no Placement stage.</summary>
    public DateOnly? PlacementTournamentEndDate { get; init; }

    public required bool PlacementTournamentCancelled { get; init; }

    public required bool PlacementOfficial { get; init; }

    public required bool PlacementStale { get; init; }

    /// <summary>Null when the Series has no Finale. Set together with <see cref="FinaleDate"/>.</summary>
    public int? FinalistCount { get; init; }

    public DateOnly? FinaleDate { get; init; }

    /// <summary>True when <c>Series.FinaleOfficialAt</c> is set.</summary>
    public required bool FinaleOfficial { get; init; }

    /// <summary>The latest end date among the Series' stage tournaments; null with no stages.</summary>
    public DateOnly? LatestStageEndDate { get; init; }

    public required IReadOnlyCollection<int> PrizeFundPositions { get; init; }
}
```

##### SeriesPayoutSettlement.cs
```csharp
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>When a Series payout counts as paid, and whether the Series' payouts for a year are settled.</summary>
internal static class SeriesPayoutSettlement
{
    public static PayoutStep StepFor(SeriesPayoutFacts series, int position)
        => SeriesPayoutRules.SettledBy(position, series.FinalistCount);

    /// <summary>No Placement stage, or its tournament was Cancelled: the payout dates cannot come from it.</summary>
    public static bool HasUnknownPayoutDate(SeriesPayoutFacts series)
        => !series.HasPlacementStage || series.PlacementTournamentCancelled;

    /// <summary>The year anchor for a Series without a usable Placement Round.</summary>
    public static DateOnly? FallbackDate(SeriesPayoutFacts series)
        => series.FinaleDate ?? series.LatestStageEndDate;

    /// <summary>
    /// The Series Payout Date: the Placement tournament's end date for a position the Placement Round settles, the
    /// Finale date for one the Finale settles. The earnings reader's SQL copies this; a pin test holds them together.
    /// </summary>
    public static DateOnly? PayoutDate(SeriesPayoutFacts series, int position)
    {
        if (HasUnknownPayoutDate(series))
        {
            return FallbackDate(series);
        }

        return StepFor(series, position) == PayoutStep.Finale
            ? series.FinaleDate
            : series.PlacementTournamentEndDate;
    }

    public static IReadOnlyList<ReadinessCheck> Check(SeriesPayoutFacts series, int year)
    {
        var window = TaxYear.Window(year);

        if (HasUnknownPayoutDate(series))
        {
            return FallbackDate(series) is { } anchor && window.Contains(anchor)
                ? [ForSeries(series, ReadinessCheckKind.SeriesWithoutPlacement, anchor, step: null)]
                : [];
        }

        List<ReadinessCheck> checks = [];
        var steps = PayingSteps(series);

        if (steps.Contains(PayoutStep.Placement)
            && series.PlacementTournamentEndDate is { } placementDate
            && window.Contains(placementDate))
        {
            if (!series.PlacementOfficial)
            {
                checks.Add(ForSeries(series, ReadinessCheckKind.SeriesPayoutNotSettled, placementDate, PayoutStep.Placement));
            }
            else if (series.PlacementStale)
            {
                checks.Add(ForSeries(series, ReadinessCheckKind.SeriesPlacementStale, placementDate, PayoutStep.Placement));
            }
        }

        if (steps.Contains(PayoutStep.Finale)
            && series.FinaleDate is { } finaleDate
            && window.Contains(finaleDate)
            && !series.FinaleOfficial)
        {
            checks.Add(ForSeries(series, ReadinessCheckKind.SeriesPayoutNotSettled, finaleDate, PayoutStep.Finale));
        }

        return checks;
    }

    // The steps that pay someone. With no prize fund yet, the Placement Round still has to settle.
    private static HashSet<PayoutStep> PayingSteps(SeriesPayoutFacts series)
    {
        var steps = series.PrizeFundPositions.Select(position => StepFor(series, position)).ToHashSet();
        if (steps.Count == 0)
        {
            steps.Add(PayoutStep.Placement);
        }

        return steps;
    }

    private static ReadinessCheck ForSeries(SeriesPayoutFacts series, ReadinessCheckKind kind, DateOnly date, PayoutStep? step)
        => new()
        {
            Kind = kind,
            SubjectId = series.SeriesId.Value.ToString(),
            SubjectName = series.SeriesName,
            Details = [new ReadinessDetail { Step = step, Date = date }],
        };
}
```

##### ReadinessCheckKind.cs
```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A reason a tax year is not ready to file. Only a warning leaves the year ready.</summary>
internal sealed class ReadinessCheckKind
    : SmartEnum<ReadinessCheckKind>
{
    public static readonly ReadinessCheckKind NoThreshold = new(
        ReadinessCheckKindValues.NoThreshold, 0, "No threshold is set for this year.");

    public static readonly ReadinessCheckKind TournamentNotFinished = new(
        ReadinessCheckKindValues.TournamentNotFinished, 1, "This tournament is not finished.");

    public static readonly ReadinessCheckKind ResultsNotRecorded = new(
        ReadinessCheckKindValues.ResultsNotRecorded, 2, "This tournament is finished, but its results are not recorded.");

    public static readonly ReadinessCheckKind SeriesWithoutPlacement = new(
        ReadinessCheckKindValues.SeriesWithoutPlacement, 3,
        "This Series has no Placement Round, or its Placement tournament was cancelled, so its payout dates are unknown.");

    public static readonly ReadinessCheckKind SeriesPayoutNotSettled = new(
        ReadinessCheckKindValues.SeriesPayoutNotSettled, 4, "These Series payouts are not settled. The step named here is not Official.");

    public static readonly ReadinessCheckKind SeriesPlacementStale = new(
        ReadinessCheckKindValues.SeriesPlacementStale, 5, "This Series' Placement Round is Official but marked stale. Review it.", isWarning: true);

    public static readonly ReadinessCheckKind SkippedResultRows = new(
        ReadinessCheckKindValues.SkippedResultRows, 6, "Some of this tournament's results could not be recorded on the website.");

    private ReadinessCheckKind(string name, int value, string message, bool isWarning = false)
        : base(name, value)
    {
        Message = message;
        IsWarning = isWarning;
    }

    /// <summary>What staff read. Never holds a name or an amount.</summary>
    public string Message { get; }

    /// <summary>True when the check never blocks readiness.</summary>
    public bool IsWarning { get; }
}
```

##### ReadinessCheck.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>One failing or warning Readiness Check. Names go in the subject and details, never in the message.</summary>
internal sealed record ReadinessCheck
{
    public required ReadinessCheckKind Kind { get; init; }

    /// <summary>The tournament or Series id the check is about; null for a year-wide check.</summary>
    public string? SubjectId { get; init; }

    public string? SubjectName { get; init; }

    public IReadOnlyCollection<ReadinessDetail> Details { get; init; } = [];

    public string Message
        => Kind.Message;

    public bool IsWarning
        => Kind.IsWarning;
}

/// <summary>One line under a check: a skipped row, a tournament date, or a Series step.</summary>
internal sealed record ReadinessDetail
{
    public int? LegacyBowlerId { get; init; }

    public BowlerId? BowlerId { get; init; }

    public string? BowlerName { get; init; }

    public PayoutStep? Step { get; init; }

    public SkippedResultReason? Reason { get; init; }

    public int? RowCount { get; init; }

    public DateOnly? Date { get; init; }

    /// <summary>A skipped row's prize money in the Software.</summary>
    public decimal? Amount { get; init; }
}
```

##### TaxYearReadinessFacts.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>What the website knows about a tax year, read once for <see cref="TaxYearReadiness.Evaluate"/>.</summary>
internal sealed record TaxYearReadinessFacts
{
    public required int Year { get; init; }

    public required bool HasThreshold { get; init; }

    /// <summary>Every tournament whose end date falls in the year, any status.</summary>
    public required IReadOnlyCollection<ReadinessTournamentFacts> Tournaments { get; init; }

    /// <summary>Every Series with a Finale date or a stage tournament end date in the year.</summary>
    public required IReadOnlyCollection<SeriesPayoutFacts> Series { get; init; }

    /// <summary>Skipped result rows of the year's tournaments.</summary>
    public required IReadOnlyCollection<SkippedResultFacts> SkippedResults { get; init; }
}

internal sealed record ReadinessTournamentFacts(
    TournamentId Id, string Name, DateOnly EndDate, TournamentStatus Status, bool ResultsRecorded);

internal sealed record SkippedResultFacts(
    TournamentId TournamentId,
    string TournamentName,
    int LegacyBowlerId,
    LinkedBowler? Bowler,
    SkippedResultReason Reason,
    int RowCount,
    decimal SoftwarePrizeMoney);

/// <summary>A website bowler found by legacy id, with the name shown last name first.</summary>
internal sealed record LinkedBowler(BowlerId BowlerId, string ListName);
```

##### TaxYearReadiness.cs
```csharp
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Whether a tax year is ready to file, and every check that says why not. Readiness never gates viewing.</summary>
internal sealed record TaxYearReadiness
{
    public required int Year { get; init; }

    public required IReadOnlyList<ReadinessCheck> Checks { get; init; }

    public bool IsReady
        => Checks.All(check => check.IsWarning);

    public static TaxYearReadiness Evaluate(TaxYearReadinessFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        List<ReadinessCheck> checks = [];

        if (!facts.HasThreshold)
        {
            checks.Add(new ReadinessCheck { Kind = ReadinessCheckKind.NoThreshold });
        }

        foreach (var tournament in facts.Tournaments.OrderBy(t => t.EndDate).ThenBy(t => t.Name, StringComparer.Ordinal))
        {
            if (tournament.Status == TournamentStatus.Scheduled)
            {
                checks.Add(ForTournament(ReadinessCheckKind.TournamentNotFinished, tournament));
            }
            else if (TournamentEarningsRules.Counts(tournament.Status) && !tournament.ResultsRecorded)
            {
                checks.Add(ForTournament(ReadinessCheckKind.ResultsNotRecorded, tournament));
            }
        }

        checks.AddRange(facts.Series
            .OrderBy(series => series.SeriesName, StringComparer.Ordinal)
            .SelectMany(series => SeriesPayoutSettlement.Check(series, facts.Year)));

        checks.AddRange(facts.SkippedResults
            .GroupBy(row => (row.TournamentId, row.TournamentName))
            .OrderBy(group => group.Key.TournamentName, StringComparer.Ordinal)
            .Select(group => new ReadinessCheck
            {
                Kind = ReadinessCheckKind.SkippedResultRows,
                SubjectId = group.Key.TournamentId.Value.ToString(),
                SubjectName = group.Key.TournamentName,
                Details = [.. group.OrderBy(row => row.LegacyBowlerId).Select(row => new ReadinessDetail
                {
                    LegacyBowlerId = row.LegacyBowlerId,
                    BowlerId = row.Bowler?.BowlerId,
                    BowlerName = row.Bowler?.ListName,
                    Reason = row.Reason,
                    RowCount = row.RowCount,
                    Amount = row.SoftwarePrizeMoney,
                })],
            }));

        return new TaxYearReadiness
        {
            Year = facts.Year,
            // OrderBy is stable, so each kind keeps the order above.
            Checks = [.. checks.OrderBy(check => check.Kind.Value)],
        };
    }

    private static ReadinessCheck ForTournament(ReadinessCheckKind kind, ReadinessTournamentFacts tournament)
        => new()
        {
            Kind = kind,
            SubjectId = tournament.Id.Value.ToString(),
            SubjectName = tournament.Name,
            Details = [new ReadinessDetail { Date = tournament.EndDate }],
        };
}
```

---

#### 2. `src/Neba.Api/Features/Tournaments/Domain/Tournament.cs` (edits)

Add after `PreviousTournamentId`:
```csharp
    /// <summary>
    /// When a sync last wrote this tournament's results; null until the first sync. Every sync overwrites it.
    /// </summary>
    public DateTimeOffset? ResultsRecordedAt { get; private set; }
```

Add after `Results`:
```csharp
    private readonly List<SkippedTournamentResult> _skippedResults = [];

    /// <summary>Software result rows the last sync could not record, one per legacy bowler. Replaced by every sync.</summary>
    public IReadOnlyCollection<SkippedTournamentResult> SkippedResults
        => _skippedResults;

    /// <summary>
    /// Replaces the skipped rows with what this sync skipped, in place by legacy bowler id, and removes the stored result
    /// of each skipped bowler that maps to a website bowler, so earnings never count money the Software no longer backs.
    /// Nothing changes unless every row is valid.
    /// </summary>
    public ErrorOr<Success> ReplaceSkippedResults(IReadOnlyCollection<SkippedResultDefinition> skipped)
    {
        ArgumentNullException.ThrowIfNull(skipped);

        if (Status == TournamentStatus.Scheduled || Status == TournamentStatus.Cancelled)
        {
            return TournamentErrors.TournamentNotFinalized;
        }

        var duplicate = skipped.GroupBy(row => row.LegacyBowlerId).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            return TournamentErrors.SkippedResultDuplicated(duplicate.Key);
        }

        var candidates = skipped
            .Select(row => (Definition: row, Created: SkippedTournamentResult.Create(
                row.LegacyBowlerId, row.Reason, row.RowCount, row.SoftwarePrizeMoney, row.ErrorCode)))
            .ToList();

        var errors = candidates.Where(c => c.Created.IsError).SelectMany(c => c.Created.Errors).ToList();
        if (errors.Count > 0)
        {
            return errors;
        }

        _skippedResults.RemoveAll(existing => !skipped.Any(row => row.LegacyBowlerId == existing.LegacyBowlerId));

        foreach (var (definition, created) in candidates)
        {
            var existing = _skippedResults.Find(row => row.LegacyBowlerId == definition.LegacyBowlerId);
            if (existing is null)
            {
                _skippedResults.Add(created.Value);
                continue;
            }

            var updated = existing.Update(definition.Reason, definition.RowCount, definition.SoftwarePrizeMoney, definition.ErrorCode);
            if (updated.IsError)
            {
                return updated.Errors; // Create passed the same rules, so this does not happen.
            }
        }

        var skippedBowlerIds = skipped
            .Where(row => row.BowlerId is not null)
            .Select(row => row.BowlerId!.Value)
            .ToHashSet();
        _results.RemoveAll(result => skippedBowlerIds.Contains(result.BowlerId));

        return Result.Success;
    }
```

Replace `MarkResultsRecorded()`:
```csharp
    /// <summary>
    /// Signals that a sync finished writing this tournament's results and stamps <see cref="ResultsRecordedAt"/>. Call it
    /// after the <see cref="UpsertResult"/> loop on every sync, including one that adds nothing, so a re-sync redelivers the
    /// event. Calls before one save raise one event. Complete and Truncate raise nothing: in the legacy chain the results
    /// arrive after the status flips.
    /// </summary>
    public ErrorOr<Success> MarkResultsRecorded(DateTimeOffset now)
    {
        if (Status == TournamentStatus.Scheduled || Status == TournamentStatus.Cancelled)
        {
            return TournamentErrors.TournamentNotFinalized;
        }

        // Every sync overwrites it, so it says when the Software's results last reached the website.
        // Cut to microseconds (Tournament's existing helper) so the in-memory value equals the stored one.
        ResultsRecordedAt = TruncateToMicroseconds(now);

        // One pending event per save, so a second call before the save makes no second job.
        if (!DomainEvents.OfType<TournamentResultsRecorded>().Any())
        {
            AddDomainEvent(new TournamentResultsRecorded { TournamentId = Id });
        }

        return Result.Success;
    }
```

##### TournamentErrors.cs (add)
```csharp
    public static Error SkippedResultDuplicated(int legacyBowlerId)
        => Error.Validation(
            code: "Tournament.SkippedResult.Duplicated",
            description: "A tournament keeps one skipped result row per Software bowler.",
            metadata: new Dictionary<string, object> { { "LegacyBowlerId", legacyBowlerId } });
```

##### SkippedResultDefinition.cs (new, `Features/Tournaments/Domain/`)
```csharp
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A Software result row the sync could not record, as the sync describes it.</summary>
public sealed record SkippedResultDefinition
{
    /// <summary>The Software's bowler id. Never a name.</summary>
    public required int LegacyBowlerId { get; init; }

    /// <summary>The website bowler, when the legacy id maps to one; their stored result is removed.</summary>
    public BowlerId? BowlerId { get; init; }

    public required SkippedResultReason Reason { get; init; }

    /// <summary>How many Software rows the bowler had (more than one only for duplicate rows).</summary>
    public required int RowCount { get; init; }

    /// <summary>The Software's prize money on those rows, summed.</summary>
    public required decimal SoftwarePrizeMoney { get; init; }

    /// <summary>The refusing error's code, for a rejected row only. Never its description.</summary>
    public string? ErrorCode { get; init; }
}
```
Because `Tournament` and this record are public, `SkippedResultReason` and `SkippedTournamentResult` must be public too. Both are under "Database layer".

---

#### 3. `src/Neba.Api/Legacy/Tournaments/Complete/SyncTournamentResultsJob.cs` (diff)

```diff
 internal sealed class SyncTournamentResultsJob(
     AppDbContext db,
     IDbConnection legacyConnection,
     IFusionCache cache,
     IDomainEventPublisher domainEventPublisher,
     IManualInterventionNotifier manualInterventionNotifier,
+    TimeProvider timeProvider,
     ILogger<SyncTournamentResultsJob> logger)
 {
@@
         var tournament = await db.Set<Tournament>()
             .Include(t => t.Results)
+            .Include(t => t.SkippedResults)
             .SingleOrDefaultAsync(t => t.LegacyId == legacyTournamentId, ct);
@@
-        var legacyBowlerIds = singleResultRows.Select(r => r.BowlerId).Distinct().ToList();
+        // Every row's bowler, duplicates included, so a skipped bowler's old result can be removed.
+        var legacyBowlerIds = resultRows.Select(r => r.BowlerId).Distinct().ToList();
         var bowlerIdsByLegacyId = await db.Bowlers
             .Where(bowler => bowler.LegacyId != null && legacyBowlerIds.Contains(bowler.LegacyId.Value))
             .ToDictionaryAsync(bowler => bowler.LegacyId!.Value, bowler => bowler.Id, ct);

-        var unmappedLegacyBowlerIds = AddResults(
-            tournament, singleResultRows, bowlerIdsByLegacyId, placeByLegacyBowlerId, legacyTournamentId);
+        var skipped = AddResults(
+            tournament, singleResultRows, bowlerIdsByLegacyId, placeByLegacyBowlerId, legacyTournamentId);
+        skipped.AddRange(DuplicateSkips(resultRows, duplicateBowlerIds, bowlerIdsByLegacyId));
+
+        // Replaced on every sync, so a fixed row drops off. Also removes each skipped bowler's old result.
+        var replaced = tournament.ReplaceSkippedResults(skipped);
+        if (replaced.IsError)
+        {
+            logger.LogLegacySkippedResultsNotRecorded(legacyTournamentId, replaced.FirstError.Code);
+        }
+
+        var unmappedLegacyBowlerIds = skipped
+            .Where(row => row.Reason == SkippedResultReason.UnmappedBowler)
+            .Select(row => row.LegacyBowlerId)
+            .ToList();

         // Raised on every sync, even one that adds nothing: the re-sync is the Series' redelivery path.
-        var recorded = tournament.MarkResultsRecorded();
+        var recorded = tournament.MarkResultsRecorded(timeProvider.GetUtcNow());
```
After this, the one `SaveChangesAsync`, the cache eviction and the alerts stay as they are.

Replace `AddResults` and add two helpers:
```csharp
    // Returns the rows it could not record: bowlers with no website bowler, rows that cannot be placed, rows refused.
    private List<SkippedResultDefinition> AddResults(
        Tournament tournament,
        List<LegacyResultRow> singleResultRows,
        Dictionary<int, BowlerId> bowlerIdsByLegacyId,
        Dictionary<int, int> placeByLegacyBowlerId,
        int legacyTournamentId)
    {
        var skipped = new List<SkippedResultDefinition>();

        foreach (var row in singleResultRows)
        {
            if (!bowlerIdsByLegacyId.TryGetValue(row.BowlerId, out var bowlerId))
            {
                logger.LogLegacyBowlerNotSyncedForResultSync(row.BowlerId, legacyTournamentId);
                skipped.Add(Skip(row, null, SkippedResultReason.UnmappedBowler));
                continue;
            }

            if (!placeByLegacyBowlerId.TryGetValue(row.BowlerId, out var place))
            {
                // No Place on the row and no qualifying row to derive one from (e.g. a
                // no-show with no qualifying stats at all) - can't be placed. Logged and
                // skipped; needs manual entry in the Software.
                logger.LogLegacyResultCannotBePlaced(row.BowlerId, legacyTournamentId);
                skipped.Add(Skip(row, bowlerId, SkippedResultReason.CannotBePlaced));
                continue;
            }

            // Upsert, not add: a re-sync must overwrite a result the Software has since corrected.
            var recorded = tournament.UpsertResult(bowlerId, place, row.PrizeMoney, row.Points);
            if (recorded.IsError)
            {
                logger.LogLegacyResultSyncSkipped(row.BowlerId, legacyTournamentId, recorded.FirstError.Description);
                // The code only: it is stored, and a description is free text.
                skipped.Add(Skip(row, bowlerId, SkippedResultReason.Rejected) with { ErrorCode = recorded.FirstError.Code });
            }
        }

        return skipped;
    }

    private static SkippedResultDefinition Skip(LegacyResultRow row, BowlerId? bowlerId, SkippedResultReason reason)
        => new()
        {
            LegacyBowlerId = row.BowlerId,
            BowlerId = bowlerId,
            Reason = reason,
            RowCount = 1,
            SoftwarePrizeMoney = row.PrizeMoney,
        };

    // One row per duplicated bowler, with every row's prize money summed.
    private static IEnumerable<SkippedResultDefinition> DuplicateSkips(
        List<LegacyResultRow> resultRows,
        List<int> duplicateBowlerIds,
        Dictionary<int, BowlerId> bowlerIdsByLegacyId)
        => resultRows
            .Where(row => duplicateBowlerIds.Contains(row.BowlerId))
            .GroupBy(row => row.BowlerId)
            .Select(group => new SkippedResultDefinition
            {
                LegacyBowlerId = group.Key,
                BowlerId = bowlerIdsByLegacyId.TryGetValue(group.Key, out var bowlerId) ? bowlerId : null,
                Reason = SkippedResultReason.DuplicateRows,
                RowCount = group.Count(),
                SoftwarePrizeMoney = group.Sum(row => row.PrizeMoney),
            });
```

`SyncTournamentResultsJobLogMessages.cs` (add):
```csharp
    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Skipped result rows for legacy tournament {LegacyTournamentId} could not be recorded: {ErrorCode}")]
    public static partial void LogLegacySkippedResultsNotRecorded(this ILogger<SyncTournamentResultsJob> logger, int legacyTournamentId, string errorCode);
```

---

#### 4. Feature root: `src/Neba.Api/Features/TaxReporting/`

##### TaxYearsEndpointGroup.cs
```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.TaxReporting;

internal sealed class TaxYearsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public TaxYearsEndpointGroup()
    {
        VersionSets.CreateApi("TaxReporting", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("tax-years", endpoint => endpoint
            .Description(description => description
                .WithTags("TaxReporting")
                .ProducesProblemDetails(500)));
    }
}
```

##### YearlyEarningsFilter.cs
```csharp
using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Which bowlers with earnings the 1099 list shows.</summary>
internal sealed class YearlyEarningsFilter
    : SmartEnum<YearlyEarningsFilter>
{
    /// <summary>Everyone with earnings, left-out bowlers included and marked. The default.</summary>
    public static readonly YearlyEarningsFilter All = new(YearlyEarningsFilterValues.All, 0);

    /// <summary>At or over the threshold, not left out.</summary>
    public static readonly YearlyEarningsFilter AtOrOver = new(YearlyEarningsFilterValues.AtOrOver, 1);

    /// <summary>At or over the threshold, not left out, with no SSN on file.</summary>
    public static readonly YearlyEarningsFilter AtOrOverNoSsn = new(YearlyEarningsFilterValues.AtOrOverNoSsn, 2);

    /// <summary>Left out: deceased, or an address outside the US.</summary>
    public static readonly YearlyEarningsFilter LeftOut = new(YearlyEarningsFilterValues.LeftOut, 3);

    private YearlyEarningsFilter(string name, int value)
        : base(name, value)
    { }
}
```

##### TaxYearRequestRules.cs
```csharp
using FluentValidation;

using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxYearRequestRules
{
    extension<T>(IRuleBuilder<T, int> rule)
    {
        /// <summary>Requires a year the threshold table accepts (structure only).</summary>
        public IRuleBuilderOptions<T, int> IsTaxYear(string codePrefix)
            => rule.InclusiveBetween(TaxYear.MinYear, TaxYear.MaxYear)
                .WithErrorCode($"{codePrefix}.YearInvalid")
                .WithMessage($"Year must be between {TaxYear.MinYear} and {TaxYear.MaxYear}.");
    }
}
```

##### TaxReportingErrors.cs
```csharp
using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxReportingErrors
{
    public static Error BowlerNotFound(BowlerId bowlerId)
        => Error.NotFound(
            code: "TaxReporting.Bowler.NotFound",
            description: "The specified bowler was not found.",
            metadata: new Dictionary<string, object> { { "BowlerId", bowlerId.ToString() } });
}
```

##### TaxReportingFeatureConfiguration.cs
```csharp
namespace Neba.Api.Features.TaxReporting;

internal static class TaxReportingFeatureConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddTaxReporting()
        {
            services.AddScoped<SsnOnFile>();
            services.AddScoped<YearlyEarningsReader>();
            services.AddScoped<TaxYearReadinessReader>();

            return services;
        }
    }
}
```
`InfrastructureConfiguration.cs`: add `using Neba.Api.Features.TaxReporting;` and call `builder.Services.AddTaxReporting();` on the line after `builder.Services.AddSeries();`.

##### Reader rows (feature root; the readers return them)
```csharp
// TaxYearListing.cs
namespace Neba.Api.Features.TaxReporting;
internal sealed record TaxYearListing(int Year, decimal? ThresholdAmount);

// YearlyEarningsOverview.cs
namespace Neba.Api.Features.TaxReporting;
/// <summary>A year's counts and total. Earner count and total include left-out bowlers; the at-or-over counts do not.</summary>
internal sealed record YearlyEarningsOverview(
    int EarnerCount, int AtOrOverCount, int AtOrOverWithoutSsnCount, int LeftOutCount, decimal TotalEarnings)
{
    public static YearlyEarningsOverview None { get; } = new(0, 0, 0, 0, 0m);
}

// YearlyEarningsRow.cs
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
namespace Neba.Api.Features.TaxReporting;
internal sealed record YearlyEarningsRow
{
    public required BowlerId BowlerId { get; init; }
    public required Name Name { get; init; }
    public required YearlyEarningsTotal Earnings { get; init; }
    public required bool IsAtOrOverThreshold { get; init; }
    public required bool HasSsnOnFile { get; init; }
    public required IReadOnlyCollection<LeftOutReason> LeftOutReasons { get; init; }
}

// BowlerYearlyEarnings.cs
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;
namespace Neba.Api.Features.TaxReporting;
internal sealed record BowlerYearlyEarnings
{
    public required BowlerId BowlerId { get; init; }
    public required Name Name { get; init; }
    public required IReadOnlyCollection<TournamentEarningRow> Tournaments { get; init; }
    public required IReadOnlyCollection<SeriesPayoutEarningRow> SeriesPayouts { get; init; }
}
internal sealed record TournamentEarningRow(TournamentId TournamentId, string TournamentName, DateOnly EndDate, int Place, decimal Amount);
internal sealed record SeriesPayoutEarningRow(SeriesId SeriesId, string SeriesName, DateOnly PayoutDate, int Position, decimal Amount);
```

##### YearlyEarningsReader.cs (public signatures; full code under "Database layer")
```csharp
internal sealed class YearlyEarningsReader(AppDbContext appDbContext, SsnOnFile ssnOnFile)
{
    /// <summary>The year's threshold, or null when none is seeded.</summary>
    public Task<ReportingThreshold?> ReadThresholdAsync(int year, CancellationToken cancellationToken);

    /// <summary>Distinct years with a tournament end date or a Finale date, passed through TaxYear.ListedYears, each with its threshold amount.</summary>
    public Task<IReadOnlyList<TaxYearListing>> ListYearsAsync(int currentYear, CancellationToken cancellationToken);

    /// <summary>
    /// One page, total desc then bowler id. Only amounts > 0 count. Tournament rows: Completed/Truncated
    /// (TournamentEarningsRules.Counts), EndDate in TaxYear.Window. Series rows: dated by SeriesPayoutSettlement.PayoutDate.
    /// all = total > 0; atOrOver = threshold.IsMetBy(total) and not left out; atOrOverNoSsn = that and not in SsnOnFile;
    /// leftOut = LeftOutRules.IsLeftOut. IsAtOrOverThreshold = threshold?.IsMetBy(total) == true. LeftOutReasons from LeftOutRules.ReasonsFor.
    /// </summary>
    public Task<PagedResult<YearlyEarningsRow>> ListAsync(
        int year, ReportingThreshold? threshold, YearlyEarningsFilter filter, IPaginationQuery page, CancellationToken cancellationToken);

    /// <summary>One command. YearlyEarningsOverview.None when nobody earned.</summary>
    public Task<YearlyEarningsOverview> SummarizeAsync(int year, ReportingThreshold? threshold, CancellationToken cancellationToken);

    /// <summary>Null for an unknown bowler; empty lists for a known bowler with no earnings. Lists sorted by date.</summary>
    public Task<BowlerYearlyEarnings?> ReadBowlerAsync(int year, BowlerId bowlerId, CancellationToken cancellationToken);
}
```

##### TaxYearReadinessReader.cs (orchestration body; the two private EF bodies are under "Database layer")
```csharp
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Reads a tax year's readiness from the website's tables only.</summary>
internal sealed class TaxYearReadinessReader(AppDbContext appDbContext)
{
    public async Task<TaxYearReadiness> ReadAsync(int year, CancellationToken cancellationToken)
        => TaxYearReadiness.Evaluate(await ReadFactsAsync(year, cancellationToken));

    // EF: threshold row exists; tournaments with EndDate in TaxYear.Window (any status, ResultsRecorded = ResultsRecordedAt != null);
    // SeriesPayoutFacts for every Series with a Finale date or a stage tournament end date in the window;
    // skipped rows of those tournaments, with LinkedBowler joined by legacy id (Name.ToListName()).
    private Task<TaxYearReadinessFacts> ReadFactsAsync(int year, CancellationToken cancellationToken);

    // EF: bowlers whose LegacyId is in the list, as LinkedBowler (Name.ToListName()). Names the skipped rows' bowlers.
    private Task<IReadOnlyDictionary<int, LinkedBowler>> ReadBowlersByLegacyIdAsync(
        IReadOnlyCollection<int> legacyBowlerIds, CancellationToken cancellationToken);
}
```

---

#### 4b. Use cases (`src/Neba.Api/Features/TaxReporting/{UseCase}/`)

Every endpoint has the same shared block: `Group<TaxYearsEndpointGroup>()`, `Options(o => o.WithVersionSet("TaxReporting").MapToApiVersion(new ApiVersion(1, 0)))`, `Policies(PermissionCatalog.ViewTaxReadiness.PolicyName)`, `PreProcessor<NoStorePreProcessor<TRequest>>()`, `.WithTags("Admin")`. Usings follow `ListBowlerAddressesEndpoint` (`Asp.Versioning`, `FastEndpoints`, `FastEndpoints.AspVersioning`, `Neba.Api.Messaging`, `PermissionCatalog = Neba.Api.Contracts.Security.Permissions`).

##### ListTaxYears/
```csharp
// TaxYearDto.cs
internal sealed record TaxYearDto
{
    public required int Year { get; init; }
    public decimal? ThresholdAmount { get; init; }
    public required bool IsCurrent { get; init; }
}

// ListTaxYearsQuery.cs
/// <summary>Asks for the years the 1099 page lists, newest first. Not cached.</summary>
internal sealed record ListTaxYearsQuery : IQuery<IReadOnlyCollection<TaxYearDto>>;

// ListTaxYearsQueryHandler.cs
internal sealed class ListTaxYearsQueryHandler(YearlyEarningsReader reader, TimeProvider timeProvider)
    : IQueryHandler<ListTaxYearsQuery, IReadOnlyCollection<TaxYearDto>>
{
    public async Task<IReadOnlyCollection<TaxYearDto>> HandleAsync(ListTaxYearsQuery query, CancellationToken cancellationToken)
    {
        var currentYear = TaxYear.Containing(timeProvider.GetUtcNow());
        var years = await reader.ListYearsAsync(currentYear, cancellationToken);

        return [.. years.Select(year => new TaxYearDto
        {
            Year = year.Year,
            ThresholdAmount = year.ThresholdAmount,
            IsCurrent = year.Year == currentYear
        })];
    }
}

// ListTaxYearsEndpoint.cs
internal sealed class ListTaxYearsEndpoint(
    IQueryHandler<ListTaxYearsQuery, IReadOnlyCollection<TaxYearDto>> queryHandler)
    : EndpointWithoutRequest<CollectionResponse<TaxYearResponse>>
{
    public override void Configure()
    {
        Get(string.Empty);
        Group<TaxYearsEndpointGroup>();
        Options(options => options.WithVersionSet("TaxReporting").MapToApiVersion(new ApiVersion(1, 0)));
        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("ListTaxYears")
            .WithTags("Admin")
            .Produces<CollectionResponse<TaxYearResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var years = await queryHandler.HandleAsync(new ListTaxYearsQuery(), ct);

        // Stryker disable once Statement
        await Send.OkAsync(new CollectionResponse<TaxYearResponse>
        {
            Items = [.. years.Select(year => new TaxYearResponse
            {
                Year = year.Year,
                ThresholdAmount = year.ThresholdAmount,
                IsCurrent = year.IsCurrent
            })]
        }, ct);
    }
}

// ListTaxYearsSummary.cs
internal sealed class ListTaxYearsSummary : Summary<ListTaxYearsEndpoint>
{
    public ListTaxYearsSummary()
    {
        Summary = "Lists tax years.";
        Description = "Returns the years from 2026 with a tournament or a Finale, plus the current Eastern year, newest first, each with its 1099 threshold. Requires the Tax.ViewReadiness permission.";
        Response(200, "The years.", contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<TaxYearResponse>
            {
                Items = [new TaxYearResponse { Year = 2026, ThresholdAmount = 2000m, IsCurrent = true }]
            });
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}
```

##### GetTaxYear/
```csharp
// GetTaxYearRequest.cs
internal sealed class GetTaxYearRequest
{
    [BindFrom("year")]
    public int Year { get; set; }
}

// GetTaxYearRequestValidator.cs
internal sealed class GetTaxYearRequestValidator : Validator<GetTaxYearRequest>
{
    public GetTaxYearRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetTaxYearRequest");
    }
}

// TaxYearDetailDto.cs
internal sealed record TaxYearDetailDto
{
    public required int Year { get; init; }
    public decimal? ThresholdAmount { get; init; }
    public required bool IsCurrent { get; init; }
    public required int EarnerCount { get; init; }
    public required int AtOrOverCount { get; init; }
    public required int AtOrOverWithoutSsnCount { get; init; }
    public required int LeftOutCount { get; init; }
    public required decimal TotalEarnings { get; init; }
}

// GetTaxYearQuery.cs
/// <summary>Asks for a year's threshold, counts and total earnings. Not cached.</summary>
internal sealed record GetTaxYearQuery : IQuery<TaxYearDetailDto>
{
    public required int Year { get; init; }
}

// GetTaxYearQueryHandler.cs
internal sealed class GetTaxYearQueryHandler(YearlyEarningsReader reader, TimeProvider timeProvider)
    : IQueryHandler<GetTaxYearQuery, TaxYearDetailDto>
{
    public async Task<TaxYearDetailDto> HandleAsync(GetTaxYearQuery query, CancellationToken cancellationToken)
    {
        var threshold = await reader.ReadThresholdAsync(query.Year, cancellationToken);
        var overview = await reader.SummarizeAsync(query.Year, threshold, cancellationToken);

        return new TaxYearDetailDto
        {
            Year = query.Year,
            ThresholdAmount = threshold?.Amount,
            IsCurrent = query.Year == TaxYear.Containing(timeProvider.GetUtcNow()),
            EarnerCount = overview.EarnerCount,
            AtOrOverCount = overview.AtOrOverCount,
            AtOrOverWithoutSsnCount = overview.AtOrOverWithoutSsnCount,
            LeftOutCount = overview.LeftOutCount,
            TotalEarnings = overview.TotalEarnings
        };
    }
}

// GetTaxYearEndpoint.cs: Endpoint<GetTaxYearRequest, TaxYearDetailResponse>
//   Get("{year}"); WithName("GetTaxYear"); Produces 200; ProblemDetails 400, 401, 403.
public override async Task HandleAsync(GetTaxYearRequest req, CancellationToken ct)
{
    var dto = await queryHandler.HandleAsync(new GetTaxYearQuery { Year = req.Year }, ct);

    // Stryker disable once Statement
    await Send.OkAsync(new TaxYearDetailResponse
    {
        Year = dto.Year,
        ThresholdAmount = dto.ThresholdAmount,
        IsCurrent = dto.IsCurrent,
        EarnerCount = dto.EarnerCount,
        AtOrOverCount = dto.AtOrOverCount,
        AtOrOverWithoutSsnCount = dto.AtOrOverWithoutSsnCount,
        LeftOutCount = dto.LeftOutCount,
        TotalEarnings = dto.TotalEarnings
    }, ct);
}

// GetTaxYearSummary.cs
Summary = "Gets a tax year.";
Description = "Returns the year's 1099 threshold, whether it is the current Eastern year, the earner counts and the total earnings. A year with no data returns zeros and a null threshold. Requires the Tax.ViewReadiness permission.";
ExampleRequest = new GetTaxYearRequest { Year = 2026 };
Response(200, "The year.", ..., example: new TaxYearDetailResponse { Year = 2026, ThresholdAmount = 2000m, IsCurrent = true, EarnerCount = 214, AtOrOverCount = 18, AtOrOverWithoutSsnCount = 3, LeftOutCount = 2, TotalEarnings = 98450.00m });
Response(400, "The year is not between 2000 and 2100.");
Response(401, "No valid bearer token provided.");
Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
```

##### GetYearlyEarningsCounts/
```csharp
// GetYearlyEarningsCountsRequest.cs: [BindFrom("year")] public int Year { get; set; }
// GetYearlyEarningsCountsRequestValidator.cs: RuleFor(r => r.Year).IsTaxYear("GetYearlyEarningsCountsRequest");

// YearlyEarningsCountsDto.cs
internal sealed record YearlyEarningsCountsDto
{
    public required int Year { get; init; }
    public required int EarnerCount { get; init; }
    public required int AtOrOverCount { get; init; }
    public required int AtOrOverWithoutSsnCount { get; init; }
    public required int LeftOutCount { get; init; }
}

// GetYearlyEarningsCountsQuery.cs
/// <summary>Asks for a year's earner counts, numbers only, for the portal Home. Not cached.</summary>
internal sealed record GetYearlyEarningsCountsQuery : IQuery<YearlyEarningsCountsDto>
{
    public required int Year { get; init; }
}

// GetYearlyEarningsCountsQueryHandler.cs
internal sealed class GetYearlyEarningsCountsQueryHandler(YearlyEarningsReader reader)
    : IQueryHandler<GetYearlyEarningsCountsQuery, YearlyEarningsCountsDto>
{
    public async Task<YearlyEarningsCountsDto> HandleAsync(GetYearlyEarningsCountsQuery query, CancellationToken cancellationToken)
    {
        var threshold = await reader.ReadThresholdAsync(query.Year, cancellationToken);
        var overview = await reader.SummarizeAsync(query.Year, threshold, cancellationToken);

        return new YearlyEarningsCountsDto
        {
            Year = query.Year,
            EarnerCount = overview.EarnerCount,
            AtOrOverCount = overview.AtOrOverCount,
            AtOrOverWithoutSsnCount = overview.AtOrOverWithoutSsnCount,
            LeftOutCount = overview.LeftOutCount
        };
    }
}

// GetYearlyEarningsCountsEndpoint.cs: Endpoint<GetYearlyEarningsCountsRequest, YearlyEarningsCountsResponse>
//   Get("{year}/earnings/counts"); WithName("GetYearlyEarningsCounts"); 200; 400, 401, 403. Field-for-field map.
// Summary: "Counts a year's earners." / "Returns how many bowlers earned, how many are at or over the threshold,
//   how many of those have no SSN on file, and how many are left out. Numbers only. Requires the Tax.ViewReadiness permission."
//   Example { Year = 2026, EarnerCount = 214, AtOrOverCount = 18, AtOrOverWithoutSsnCount = 3, LeftOutCount = 2 }.
```

##### ListYearlyEarnings/
```csharp
// ListYearlyEarningsRequest.cs
internal sealed class ListYearlyEarningsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }

    [BindFrom("filter")]
    public string Filter { get; set; } = YearlyEarningsFilterValues.All;

    [BindFrom("page")]
    public int Page { get; set; } = 1;

    [BindFrom("pageSize")]
    public int PageSize { get; set; } = 25;
}

// ListYearlyEarningsRequestValidator.cs
internal sealed class ListYearlyEarningsRequestValidator : Validator<ListYearlyEarningsRequest>
{
    public ListYearlyEarningsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("ListYearlyEarningsRequest");

        RuleFor(r => r.Filter)
            .Must(filter => filter is not null && YearlyEarningsFilter.TryFromName(filter, out _))
            .WithErrorCode("ListYearlyEarningsRequest.FilterInvalid")
            .WithMessage("Filter is not known.");

        RuleFor(r => r.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("ListYearlyEarningsRequest.PageInvalid")
            .WithMessage("Page must be greater than or equal to 1.");

        RuleFor(r => r.PageSize)
            .InclusiveBetween(1, 100)
            .WithErrorCode("ListYearlyEarningsRequest.PageSizeInvalid")
            .WithMessage("Page size must be between 1 and 100.");
    }
}

// YearlyEarningsListItemDto.cs
internal sealed record YearlyEarningsListItemDto
{
    public required BowlerId BowlerId { get; init; }
    public required Name Name { get; init; }
    public required decimal Total { get; init; }
    public required decimal TournamentPrizeMoney { get; init; }
    public required decimal SeriesPayouts { get; init; }
    public required bool IsAtOrOverThreshold { get; init; }
    public required bool HasSsnOnFile { get; init; }
    public required IReadOnlyCollection<string> LeftOutReasons { get; init; }
}

// ListYearlyEarningsQuery.cs
/// <summary>Asks for one page of a year's earners, highest total first. Not cached.</summary>
internal sealed record ListYearlyEarningsQuery
    : IQuery<PagedResult<YearlyEarningsListItemDto>>, IPaginationQuery
{
    public required int Year { get; init; }
    public required YearlyEarningsFilter Filter { get; init; }
    /// <inheritdoc />
    public required int Page { get; init; }
    /// <inheritdoc />
    public required int PageSize { get; init; }
}

// ListYearlyEarningsQueryHandler.cs
internal sealed class ListYearlyEarningsQueryHandler(YearlyEarningsReader reader)
    : IQueryHandler<ListYearlyEarningsQuery, PagedResult<YearlyEarningsListItemDto>>
{
    public async Task<PagedResult<YearlyEarningsListItemDto>> HandleAsync(
        ListYearlyEarningsQuery query, CancellationToken cancellationToken)
    {
        var threshold = await reader.ReadThresholdAsync(query.Year, cancellationToken);
        var page = await reader.ListAsync(query.Year, threshold, query.Filter, query, cancellationToken);

        return new PagedResult<YearlyEarningsListItemDto>(
            [.. page.Items.Select(row => new YearlyEarningsListItemDto
            {
                BowlerId = row.BowlerId,
                Name = row.Name,
                Total = row.Earnings.Total,
                TournamentPrizeMoney = row.Earnings.TournamentPrizeMoney,
                SeriesPayouts = row.Earnings.SeriesPayouts,
                IsAtOrOverThreshold = row.IsAtOrOverThreshold,
                HasSsnOnFile = row.HasSsnOnFile,
                LeftOutReasons = [.. row.LeftOutReasons.Select(reason => reason.Name)]
            })],
            page.TotalItems);
    }
}

// ListYearlyEarningsEndpoint.cs: Endpoint<ListYearlyEarningsRequest, PaginationResponse<YearlyEarningsListItemResponse>>
//   Get("{year}/earnings"); WithName("ListYearlyEarnings"); 200; 400, 401, 403.
public override async Task HandleAsync(ListYearlyEarningsRequest req, CancellationToken ct)
{
    var result = await queryHandler.HandleAsync(new ListYearlyEarningsQuery
    {
        Year = req.Year,
        Filter = YearlyEarningsFilter.FromName(req.Filter),
        Page = req.Page,
        PageSize = req.PageSize
    }, ct);

    // Stryker disable once Statement
    await Send.OkAsync(new PaginationResponse<YearlyEarningsListItemResponse>
    {
        Items = [.. result.Items.Select(item => new YearlyEarningsListItemResponse
        {
            BowlerId = item.BowlerId.Value.ToString(),
            BowlerName = item.Name.ToListName(),
            Total = item.Total,
            TournamentPrizeMoney = item.TournamentPrizeMoney,
            SeriesPayouts = item.SeriesPayouts,
            IsAtOrOverThreshold = item.IsAtOrOverThreshold,
            HasSsnOnFile = item.HasSsnOnFile,
            LeftOutReasons = item.LeftOutReasons
        })],
        TotalItems = result.TotalItems,
        PageNumber = req.Page,
        PageSize = req.PageSize
    }, ct);
}
// Summary: "Lists a year's earners." / "Returns one page of bowlers with earnings in the year, highest total first,
//   filtered to all, at or over the threshold, at or over with no SSN on file, or left out. Requires the Tax.ViewReadiness permission."
//   ExampleRequest { Year = 2026, Filter = YearlyEarningsFilterValues.All, Page = 1, PageSize = 25 };
//   400: "The year, filter, page or page size is invalid."
```

##### GetBowlerYearlyEarnings/
```csharp
// GetBowlerYearlyEarningsRequest.cs
internal sealed class GetBowlerYearlyEarningsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }

    [BindFrom("bowlerId")]
    public string BowlerId { get; set; } = string.Empty;
}

// GetBowlerYearlyEarningsRequestValidator.cs
using Neba.Api.Features.Bowlers.Domain; // BowlerIdFormat after the move
internal sealed class GetBowlerYearlyEarningsRequestValidator : Validator<GetBowlerYearlyEarningsRequest>
{
    public GetBowlerYearlyEarningsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetBowlerYearlyEarningsRequest");

        RuleFor(r => r.BowlerId)
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("GetBowlerYearlyEarningsRequest.BowlerIdInvalid")
            .WithMessage("Bowler ID must be a 26-character ULID.");
    }
}

// BowlerYearlyEarningsDto.cs
internal sealed record BowlerYearlyEarningsDto
{
    public required BowlerId BowlerId { get; init; }
    public required Name Name { get; init; }
    public required int Year { get; init; }
    public required IReadOnlyCollection<TournamentEarningDto> Tournaments { get; init; }
    public required IReadOnlyCollection<SeriesPayoutEarningDto> SeriesPayouts { get; init; }
}
internal sealed record TournamentEarningDto
{
    public required TournamentId TournamentId { get; init; }
    public required string TournamentName { get; init; }
    public required DateOnly EndDate { get; init; }
    public required int Place { get; init; }
    public required decimal Amount { get; init; }
}
internal sealed record SeriesPayoutEarningDto
{
    public required SeriesId SeriesId { get; init; }
    public required string SeriesName { get; init; }
    public required DateOnly PayoutDate { get; init; }
    public required int Position { get; init; }
    public required decimal Amount { get; init; }
}

// GetBowlerYearlyEarningsQuery.cs
/// <summary>Asks for one bowler's earnings sources in a year. Not cached.</summary>
internal sealed record GetBowlerYearlyEarningsQuery : IQuery<ErrorOr<BowlerYearlyEarningsDto>>
{
    public required int Year { get; init; }
    public required BowlerId BowlerId { get; init; }
}

// GetBowlerYearlyEarningsQueryHandler.cs
internal sealed class GetBowlerYearlyEarningsQueryHandler(YearlyEarningsReader reader)
    : IQueryHandler<GetBowlerYearlyEarningsQuery, ErrorOr<BowlerYearlyEarningsDto>>
{
    public async Task<ErrorOr<BowlerYearlyEarningsDto>> HandleAsync(
        GetBowlerYearlyEarningsQuery query, CancellationToken cancellationToken)
    {
        var earnings = await reader.ReadBowlerAsync(query.Year, query.BowlerId, cancellationToken);

        return earnings is null
            ? TaxReportingErrors.BowlerNotFound(query.BowlerId)
            : new BowlerYearlyEarningsDto
            {
                BowlerId = earnings.BowlerId,
                Name = earnings.Name,
                Year = query.Year,
                Tournaments = [.. earnings.Tournaments.Select(t => new TournamentEarningDto
                {
                    TournamentId = t.TournamentId, TournamentName = t.TournamentName, EndDate = t.EndDate, Place = t.Place, Amount = t.Amount
                })],
                SeriesPayouts = [.. earnings.SeriesPayouts.Select(p => new SeriesPayoutEarningDto
                {
                    SeriesId = p.SeriesId, SeriesName = p.SeriesName, PayoutDate = p.PayoutDate, Position = p.Position, Amount = p.Amount
                })]
            };
    }
}

// GetBowlerYearlyEarningsEndpoint.cs: Endpoint<GetBowlerYearlyEarningsRequest, BowlerYearlyEarningsResponse>
//   Get("{year}/earnings/{bowlerId}"); WithName("GetBowlerYearlyEarnings"); 200; 400, 401, 403, 404.
public override async Task HandleAsync(GetBowlerYearlyEarningsRequest req, CancellationToken ct)
{
    var result = await queryHandler.HandleAsync(
        new GetBowlerYearlyEarningsQuery { Year = req.Year, BowlerId = new BowlerId(req.BowlerId) }, ct);

    if (result.IsError)
    {
        await Send.NotFoundAsync(ct);
        // Stryker disable once Statement
        return;
    }

    var dto = result.Value;

    // Stryker disable once Statement
    await Send.OkAsync(new BowlerYearlyEarningsResponse
    {
        BowlerId = dto.BowlerId.Value.ToString(),
        BowlerName = dto.Name.ToListName(),
        Year = dto.Year,
        TournamentEarnings = [.. dto.Tournaments.Select(t => new TournamentEarningResponse
        {
            TournamentId = t.TournamentId.Value.ToString(), TournamentName = t.TournamentName, EndDate = t.EndDate, Place = t.Place, Amount = t.Amount
        })],
        SeriesPayoutEarnings = [.. dto.SeriesPayouts.Select(p => new SeriesPayoutEarningResponse
        {
            SeriesId = p.SeriesId.Value.ToString(), SeriesName = p.SeriesName, PayoutDate = p.PayoutDate, Position = p.Position, Amount = p.Amount
        })]
    }, ct);
}
// Summary: "Gets a bowler's earnings for a year." / "Returns each tournament and Series payout that counts toward the bowler's
//   earnings in the year. A known bowler with no earnings gets empty lists. Requires the Tax.ViewReadiness permission."
//   400: "The year is out of range or the bowler ID is not a ULID." 404: "No such bowler."
```

##### GetTaxYearReadiness/
```csharp
// GetTaxYearReadinessRequest.cs: [BindFrom("year")] public int Year { get; set; }
// GetTaxYearReadinessRequestValidator.cs: RuleFor(r => r.Year).IsTaxYear("GetTaxYearReadinessRequest");

// TaxYearReadinessDto.cs
internal sealed record TaxYearReadinessDto
{
    public required int Year { get; init; }
    public required bool IsReady { get; init; }
    public required IReadOnlyCollection<ReadinessCheckDto> Checks { get; init; }
}
internal sealed record ReadinessCheckDto
{
    public required string Kind { get; init; }
    public required bool IsWarning { get; init; }
    public required string Message { get; init; }
    public string? SubjectId { get; init; }
    public string? SubjectName { get; init; }
    public required IReadOnlyCollection<ReadinessDetailDto> Details { get; init; }
}
internal sealed record ReadinessDetailDto
{
    public int? LegacyBowlerId { get; init; }
    public BowlerId? BowlerId { get; init; }
    public string? BowlerName { get; init; }
    public string? Step { get; init; }
    public string? Reason { get; init; }
    public int? RowCount { get; init; }
    public DateOnly? Date { get; init; }
    public decimal? Amount { get; init; }
}

// GetTaxYearReadinessQuery.cs
/// <summary>Asks whether a year is ready to file. Not cached; always answers.</summary>
internal sealed record GetTaxYearReadinessQuery : IQuery<TaxYearReadinessDto>
{
    public required int Year { get; init; }
}

// GetTaxYearReadinessQueryHandler.cs
internal sealed class GetTaxYearReadinessQueryHandler(TaxYearReadinessReader reader)
    : IQueryHandler<GetTaxYearReadinessQuery, TaxYearReadinessDto>
{
    public async Task<TaxYearReadinessDto> HandleAsync(GetTaxYearReadinessQuery query, CancellationToken cancellationToken)
    {
        var readiness = await reader.ReadAsync(query.Year, cancellationToken);

        return new TaxYearReadinessDto
        {
            Year = readiness.Year,
            IsReady = readiness.IsReady,
            Checks = [.. readiness.Checks.Select(check => new ReadinessCheckDto
            {
                Kind = check.Kind.Name,
                IsWarning = check.IsWarning,
                Message = check.Message,
                SubjectId = check.SubjectId,
                SubjectName = check.SubjectName,
                Details = [.. check.Details.Select(detail => new ReadinessDetailDto
                {
                    LegacyBowlerId = detail.LegacyBowlerId,
                    BowlerId = detail.BowlerId,
                    BowlerName = detail.BowlerName,
                    Step = detail.Step?.ToString(),
                    Reason = detail.Reason?.Name,
                    RowCount = detail.RowCount,
                    Date = detail.Date,
                    Amount = detail.Amount
                })]
            })]
        };
    }
}

// GetTaxYearReadinessEndpoint.cs: Endpoint<GetTaxYearReadinessRequest, TaxYearReadinessResponse>
//   Get("{year}/readiness"); WithName("GetTaxYearReadiness"); 200; 400, 401, 403.
public override async Task HandleAsync(GetTaxYearReadinessRequest req, CancellationToken ct)
{
    var dto = await queryHandler.HandleAsync(new GetTaxYearReadinessQuery { Year = req.Year }, ct);

    // Stryker disable once Statement
    await Send.OkAsync(new TaxYearReadinessResponse
    {
        Year = dto.Year,
        IsReady = dto.IsReady,
        Checks = [.. dto.Checks.Select(check => new ReadinessCheckResponse
        {
            Kind = check.Kind,
            Severity = check.IsWarning ? ReadinessSeverityValues.Warning : ReadinessSeverityValues.Blocking,
            Message = check.Message,
            SubjectId = check.SubjectId,
            SubjectName = check.SubjectName,
            Details = [.. check.Details.Select(detail => new ReadinessDetailResponse
            {
                LegacyBowlerId = detail.LegacyBowlerId,
                BowlerId = detail.BowlerId?.Value.ToString(),
                BowlerName = detail.BowlerName,
                Step = detail.Step,
                Reason = detail.Reason,
                RowCount = detail.RowCount,
                Date = detail.Date,
                Amount = detail.Amount
            })]
        })]
    }, ct);
}
// Summary: "Checks whether a tax year is ready to file." / "Returns every failing or warning check. Always 200: a year that
//   is not ready lists its failing checks. Readiness only blocks filing. Requires the Tax.ViewReadiness permission."
//   Example: IsReady = false, one check
//   { Kind = "resultsNotRecorded", Severity = "blocking", Message = <kind message>, SubjectId = "01000000000000000000000001",
//     SubjectName = "Sample Open", Details = [ { Date = 2026-03-15 } ] }.
```

---

#### 5. Contracts: `src/Neba.Api.Contracts/TaxReporting/`

Every member gets `<summary>` and `<example>`, following `BowlerAddressListItemResponse`. Shapes:

```csharp
// YearlyEarningsFilterValues.cs
public static class YearlyEarningsFilterValues
{
    public const string All = "all";                 // default
    public const string AtOrOver = "atOrOver";
    public const string AtOrOverNoSsn = "atOrOverNoSsn";
    public const string LeftOut = "leftOut";
}
// LeftOutReasonValues.cs: Deceased = "deceased"; OutsideUnitedStates = "outsideUnitedStates".
// ReadinessSeverityValues.cs: Blocking = "blocking"; Warning = "warning".
// ReadinessCheckKindValues.cs: one const per ReadinessCheckKind name: NoThreshold = "noThreshold", TournamentNotFinished = "tournamentNotFinished",
//   ResultsNotRecorded = "resultsNotRecorded", SeriesWithoutPlacement = "seriesWithoutPlacement", SeriesPayoutNotSettled = "seriesPayoutNotSettled",
//   SeriesPlacementStale = "seriesPlacementStale", SkippedResultRows = "skippedResultRows". The website labels check details by these; test factories take them as strings.

// ListTaxYears/TaxYearResponse.cs
public sealed record TaxYearResponse { required int Year; decimal? ThresholdAmount; required bool IsCurrent; }

// GetTaxYear/TaxYearDetailResponse.cs
public sealed record TaxYearDetailResponse { required int Year; decimal? ThresholdAmount; required bool IsCurrent;
    required int EarnerCount; required int AtOrOverCount; required int AtOrOverWithoutSsnCount; required int LeftOutCount;
    [PrivateData] required decimal TotalEarnings; }

// GetYearlyEarningsCounts/YearlyEarningsCountsResponse.cs
public sealed record YearlyEarningsCountsResponse { required int Year; required int EarnerCount; required int AtOrOverCount;
    required int AtOrOverWithoutSsnCount; required int LeftOutCount; }

// ListYearlyEarnings/YearlyEarningsListItemResponse.cs
public sealed record YearlyEarningsListItemResponse { required string BowlerId; required string BowlerName;
    [PrivateData] required decimal Total; [PrivateData] required decimal TournamentPrizeMoney; [PrivateData] required decimal SeriesPayouts;
    required bool IsAtOrOverThreshold; [PrivateData] required bool HasSsnOnFile;
    [PrivateData][OpenApiSmartEnum("LeftOutReason")] required IReadOnlyCollection<string> LeftOutReasons; }

// GetBowlerYearlyEarnings/BowlerYearlyEarningsResponse.cs
public sealed record BowlerYearlyEarningsResponse { required string BowlerId; required string BowlerName; required int Year;
    required IReadOnlyCollection<TournamentEarningResponse> TournamentEarnings;
    required IReadOnlyCollection<SeriesPayoutEarningResponse> SeriesPayoutEarnings; }
// GetBowlerYearlyEarnings/TournamentEarningResponse.cs
public sealed record TournamentEarningResponse { required string TournamentId; required string TournamentName;
    required DateOnly EndDate; required int Place; [PrivateData] required decimal Amount; }
// GetBowlerYearlyEarnings/SeriesPayoutEarningResponse.cs
public sealed record SeriesPayoutEarningResponse { required string SeriesId; required string SeriesName;
    required DateOnly PayoutDate; required int Position; [PrivateData] required decimal Amount; }

// GetTaxYearReadiness/TaxYearReadinessResponse.cs
public sealed record TaxYearReadinessResponse { required int Year; required bool IsReady;
    required IReadOnlyCollection<ReadinessCheckResponse> Checks; }
// GetTaxYearReadiness/ReadinessCheckResponse.cs
public sealed record ReadinessCheckResponse { [OpenApiSmartEnum("ReadinessCheckKind")] required string Kind;
    required string Severity; required string Message; string? SubjectId; string? SubjectName;
    required IReadOnlyCollection<ReadinessDetailResponse> Details; }
// GetTaxYearReadiness/ReadinessDetailResponse.cs
public sealed record ReadinessDetailResponse { int? LegacyBowlerId; string? BowlerId; string? BowlerName;
    string? Step; [OpenApiSmartEnum("SkippedResultReason")] string? Reason; int? RowCount; DateOnly? Date;
    [PrivateData] decimal? Amount; }   // Amount: a skipped row's Software prize money; null on other details
```
(This block is shorthand. Write each as `public required T Name { get; init; }` with XML docs.)

##### ITaxReportingApi.cs
```csharp
using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;

using Refit;

namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Defines the tax reporting API contract. Every method requires Tax.ViewReadiness.</summary>
public interface ITaxReportingApi
{
    /// <summary>Lists tax years, newest first, with thresholds and the current year marked.</summary>
    [Get("/tax-years")]
    Task<IApiResponse<CollectionResponse<TaxYearResponse>>> ListTaxYearsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets a year's threshold, counts and total earnings.</summary>
    [Get("/tax-years/{year}")]
    Task<IApiResponse<TaxYearDetailResponse>> GetTaxYearAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Lists one page of a year's earners, highest total first.</summary>
    [Get("/tax-years/{year}/earnings")]
    Task<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>> ListYearlyEarningsAsync(
        int year,
        string? filter = null,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default);

    /// <summary>Counts a year's earners, numbers only, for the portal Home.</summary>
    [Get("/tax-years/{year}/earnings/counts")]
    Task<IApiResponse<YearlyEarningsCountsResponse>> GetYearlyEarningsCountsAsync(int year, CancellationToken cancellationToken = default);

    /// <summary>Gets one bowler's earnings sources for a year.</summary>
    [Get("/tax-years/{year}/earnings/{bowlerId}")]
    Task<IApiResponse<BowlerYearlyEarningsResponse>> GetBowlerYearlyEarningsAsync(
        int year, string bowlerId, CancellationToken cancellationToken = default);

    /// <summary>Checks whether a year is ready to file.</summary>
    [Get("/tax-years/{year}/readiness")]
    Task<IApiResponse<TaxYearReadinessResponse>> GetTaxYearReadinessAsync(int year, CancellationToken cancellationToken = default);
}
```

---

#### 6. Security, BowlerIdFormat move, BowlerSsn

##### `src/Neba.Api.Contracts/Security/Permission.cs`: insert before `#region Cache`
```csharp
    #region Tax

    /// <summary>
    /// Permission to view yearly 1099 earnings and whether a tax year is ready to file. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions ViewTaxReadiness = new("Tax.ViewReadiness", "View Tax Readiness");

    #endregion
```

##### `src/Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs`
Webmaster: add `Permissions.ViewTaxReadiness` after `Permissions.VerifyBowlingCenterAddress`, with a blank line before it. Manager: add it after `Permissions.VerifyBowlingCenterAddress` and before `Permissions.ViewBackgroundJobsDashboard`, with blank lines around it. Admin gets it through `Permissions.List`. Tournament Director does not get it.

##### BowlerIdFormat move
- Delete `src/Neba.Api/Features/Bowlers/BowlerIdFormat.cs` and add `src/Neba.Api/Features/Bowlers/Domain/BowlerIdFormat.cs`. Same body; the namespace changes to `Neba.Api.Features.Bowlers.Domain`.
- Grep found three users. Each needs `using Neba.Api.Features.Bowlers.Domain;`, and none has it today:
  - `src/Neba.Api/Features/Bowlers/SaveBowlerAddress/SaveBowlerAddressRequestValidator.cs`
  - `src/Neba.Api/Features/Bowlers/GetBowlerAddress/GetBowlerAddressRequestValidator.cs`
  - `src/Neba.Api/Features/Bowlers/ResendBowlerAddress/ResendBowlerAddressRequestValidator.cs`
- New user: `TaxReporting/GetBowlerYearlyEarnings/GetBowlerYearlyEarningsRequestValidator.cs`. No test source names `BowlerIdFormat`.

##### `src/Neba.Api/Features/Bowlers/Domain/BowlerSsn.cs`: XML comment
```csharp
/// <summary>
/// A bowler's SSN, encrypted with <see cref="BowlerPii"/>. Kept apart from <see cref="Bowler"/> with no navigation,
/// so loading it is a deliberate act. Read and written only through <see cref="BowlerSsnStore"/>, with one exception:
/// <c>Neba.Api.Features.TaxReporting.SsnOnFile</c> reads which bowlers have a row (ids only, never the value or its hash).
/// </summary>
```

#### 7. Mapping
DTO to response happens in each endpoint's `HandleAsync`, as every sibling does. Handlers map reader rows and domain results to DTOs, turning SmartEnums into `.Name`/`ToString()`. Typed ids stay in DTOs and become strings in the endpoint.

---

### Database layer

#### src/Neba.Api/Features/Tournaments/Domain/SkippedResultReason.cs
```csharp
using Ardalis.SmartEnum;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Why a results sync left a Software result row out of a tournament's results.</summary>
public sealed class SkippedResultReason
    : SmartEnum<SkippedResultReason>
{
    /// <summary>The Software bowler has no website bowler.</summary>
    public static readonly SkippedResultReason UnmappedBowler = new(nameof(UnmappedBowler), 0);

    /// <summary>The Software holds more than one result row for the bowler.</summary>
    public static readonly SkippedResultReason DuplicateRows = new(nameof(DuplicateRows), 1);

    /// <summary>The row has no place the website can store.</summary>
    public static readonly SkippedResultReason CannotBePlaced = new(nameof(CannotBePlaced), 2);

    /// <summary>The tournament refused the result; <see cref="SkippedTournamentResult.ErrorCode"/> says why.</summary>
    public static readonly SkippedResultReason Rejected = new(nameof(Rejected), 3);

    private SkippedResultReason(string name, int value)
        : base(name, value)
    { }
}
```

#### src/Neba.Api/Features/Tournaments/Domain/SkippedTournamentResult.cs
`Create` and `Update` take plain values, matching the calls in `Tournament.ReplaceSkippedResults`.
```csharp
using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// A Software result row the last sync left out of a tournament's results, stored by the Software's bowler id,
/// never by name. Built and changed only through the owning <see cref="Tournament"/>. Dropped at Software sunset.
/// </summary>
public sealed class SkippedTournamentResult
{
    /// <summary>Longest stored error code.</summary>
    public const int ErrorCodeMaxLength = 100;

    /// <summary>Largest amount numeric(9,2) holds.</summary>
    public const decimal MaxSoftwarePrizeMoney = 9_999_999.99m;

    /// <summary>The Software's bowler id. With the tournament, the key.</summary>
    public required int LegacyBowlerId { get; init; }

    /// <summary>Why the row was left out.</summary>
    public SkippedResultReason Reason { get; private set; } = SkippedResultReason.UnmappedBowler;

    /// <summary>How many Software rows were left out for this bowler. More than one only for duplicates.</summary>
    public int RowCount { get; private set; }

    /// <summary>The Software's prize money across those rows.</summary>
    public decimal SoftwarePrizeMoney { get; private set; }

    /// <summary>The refusing error's code, for <see cref="SkippedResultReason.Rejected"/> only. Never the description.</summary>
    public string? ErrorCode { get; private set; }

    private SkippedTournamentResult()
    { }

    internal static ErrorOr<SkippedTournamentResult> Create(
        int legacyBowlerId, SkippedResultReason reason, int rowCount, decimal softwarePrizeMoney, string? errorCode)
    {
        var problems = Problems(legacyBowlerId, reason, rowCount, softwarePrizeMoney, errorCode);

        return problems.Count > 0
            ? problems
            : new SkippedTournamentResult
            {
                LegacyBowlerId = legacyBowlerId,
                Reason = reason,
                RowCount = rowCount,
                SoftwarePrizeMoney = softwarePrizeMoney,
                ErrorCode = errorCode,
            };
    }

    /// <summary>Updates in place. The aggregate matches rows by <see cref="LegacyBowlerId"/>, so the key never changes.</summary>
    internal ErrorOr<Updated> Update(SkippedResultReason reason, int rowCount, decimal softwarePrizeMoney, string? errorCode)
    {
        var problems = Problems(LegacyBowlerId, reason, rowCount, softwarePrizeMoney, errorCode);
        if (problems.Count > 0)
        {
            return problems;
        }

        Reason = reason;
        RowCount = rowCount;
        SoftwarePrizeMoney = softwarePrizeMoney;
        ErrorCode = errorCode;

        return Result.Updated;
    }

    private static List<Error> Problems(
        int legacyBowlerId, SkippedResultReason reason, int rowCount, decimal softwarePrizeMoney, string? errorCode)
    {
        ArgumentNullException.ThrowIfNull(reason);

        List<Error> problems = [];

        if (legacyBowlerId <= 0)
        {
            problems.Add(SkippedTournamentResultErrors.LegacyBowlerIdInvalid(legacyBowlerId));
        }

        if (rowCount <= 0)
        {
            problems.Add(SkippedTournamentResultErrors.RowCountInvalid(rowCount));
        }

        // A negative Software Payout fails here (see "Code draft decisions", negative payout); the table's check matches.
        if (softwarePrizeMoney is < 0 or > MaxSoftwarePrizeMoney)
        {
            problems.Add(SkippedTournamentResultErrors.SoftwarePrizeMoneyInvalid);
        }

        if (reason == SkippedResultReason.Rejected)
        {
            if (string.IsNullOrWhiteSpace(errorCode))
            {
                problems.Add(SkippedTournamentResultErrors.ErrorCodeRequired);
            }
            else if (errorCode.Length > ErrorCodeMaxLength)
            {
                problems.Add(SkippedTournamentResultErrors.ErrorCodeTooLong(errorCode.Length));
            }
        }
        else if (errorCode is not null)
        {
            problems.Add(SkippedTournamentResultErrors.ErrorCodeNotAllowed(reason));
        }

        return problems;
    }
}
```

#### src/Neba.Api/Features/Tournaments/Domain/SkippedTournamentResultErrors.cs
No amounts go into metadata, because the sync job may log errors (NFR 3).
```csharp
using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class SkippedTournamentResultErrors
{
    public static Error LegacyBowlerIdInvalid(int legacyBowlerId)
        => Error.Validation(
            code: "SkippedTournamentResult.LegacyBowlerId.Invalid",
            description: "The Software bowler id must be greater than zero.",
            metadata: new Dictionary<string, object> { { "LegacyBowlerId", legacyBowlerId } });

    public static Error RowCountInvalid(int rowCount)
        => Error.Validation(
            code: "SkippedTournamentResult.RowCount.Invalid",
            description: "Row count must be greater than zero.",
            metadata: new Dictionary<string, object> { { "RowCount", rowCount } });

    public static readonly Error SoftwarePrizeMoneyInvalid = Error.Validation(
        code: "SkippedTournamentResult.SoftwarePrizeMoney.Invalid",
        description: $"Software prize money must be between 0 and {SkippedTournamentResult.MaxSoftwarePrizeMoney}.");

    public static readonly Error ErrorCodeRequired = Error.Validation(
        code: "SkippedTournamentResult.ErrorCode.Required",
        description: "A rejected row needs the refusing error's code.");

    public static Error ErrorCodeTooLong(int length)
        => Error.Validation(
            code: "SkippedTournamentResult.ErrorCode.TooLong",
            description: $"Error code must be {SkippedTournamentResult.ErrorCodeMaxLength} characters or fewer.",
            metadata: new Dictionary<string, object> { { "Length", length } });

    public static Error ErrorCodeNotAllowed(SkippedResultReason reason)
        => Error.Validation(
            code: "SkippedTournamentResult.ErrorCode.NotAllowed",
            description: "Only a rejected row has an error code.",
            metadata: new Dictionary<string, object> { { "Reason", reason.Name } });
}
```

#### src/Neba.Api/Features/TaxReporting/Domain/ReportingThreshold.cs
The year range comes from `TaxYear.MinYear`/`MaxYear`. Inside this class the plain name `TaxYear` resolves to the int property, so the guards spell out the static class in full.
```csharp
namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The 1099-MISC reporting threshold for one tax year. Reference data seeded by migration; nothing edits it.</summary>
public sealed class ReportingThreshold
{
    /// <summary>The calendar year. The key.</summary>
    public int TaxYear { get; private init; }

    /// <summary>The amount at or over which a bowler's earnings are reportable.</summary>
    public decimal Amount { get; private init; }

    private ReportingThreshold()
    { }

    /// <summary>For tests and factories; rows come from the migration.</summary>
    internal static ReportingThreshold Create(int taxYear, decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(taxYear, Neba.Api.Features.TaxReporting.Domain.TaxYear.MinYear);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(taxYear, Neba.Api.Features.TaxReporting.Domain.TaxYear.MaxYear);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        return new ReportingThreshold { TaxYear = taxYear, Amount = amount };
    }

    /// <summary>Whether <paramref name="total"/> is at or over the threshold. YearlyEarningsReader copies this in SQL.</summary>
    public bool IsMetBy(decimal total)
        => total >= Amount;
}
```
`TaxYear` is `internal` and `ReportingThreshold` is `public`, which is fine: the constants appear only in the method body. If `ReportingThreshold` does not need to be public, make it `internal` to match the other TaxReporting domain types.

#### src/Neba.Api/Database/Configurations/SkippedTournamentResultConfiguration.cs
```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

/// <summary>
/// Skipped Software result rows, by the Software's bowler id. No bowler FK (BowlerForeignKeyInventoryTests stays
/// unchanged). Dropped at Software sunset.
/// </summary>
internal sealed class SkippedTournamentResultConfiguration
    : IEntityTypeConfiguration<SkippedTournamentResult>
{
    public void Configure(EntityTypeBuilder<SkippedTournamentResult> builder)
    {
        builder.ToTable("skipped_tournament_results", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_skipped_tournament_results_row_count_positive", "row_count > 0");
            table.HasCheckConstraint("ck_skipped_tournament_results_prize_money_not_negative", "software_prize_money >= 0");
        });

        // tournament_id int -> tournaments.id, cascade (set in TournamentConfiguration).
        builder.Property<int>(TournamentConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(skipped => skipped.LegacyBowlerId)
            .ValueGeneratedNever();

        // One row per Software bowler per tournament. Update in place; never delete and re-add a key in one save.
        builder.HasKey(TournamentConfiguration.ForeignKeyName, nameof(SkippedTournamentResult.LegacyBowlerId));

        builder.Property(skipped => skipped.Reason)
            .IsRequired();

        builder.Property(skipped => skipped.RowCount)
            .IsRequired();

        builder.Property(skipped => skipped.SoftwarePrizeMoney)
            .HasPrecision(9, 2)
            .IsRequired();

        builder.Property(skipped => skipped.ErrorCode)
            .HasMaxLength(SkippedTournamentResult.ErrorCodeMaxLength);
    }
}
```

#### src/Neba.Api/Database/Configurations/ReportingThresholdConfiguration.cs
```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

/// <summary>Seeded reference data. A new year gets a row in a new migration once the IRS sets it.</summary>
internal sealed class ReportingThresholdConfiguration
    : IEntityTypeConfiguration<ReportingThreshold>
{
    internal const string TableName = "reporting_thresholds";

    public void Configure(EntityTypeBuilder<ReportingThreshold> builder)
    {
        builder.ToTable(TableName, AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_reporting_thresholds_amount_positive", "amount > 0");
            table.HasCheckConstraint(
                "ck_reporting_thresholds_tax_year_range",
                $"tax_year BETWEEN {TaxYear.MinYear} AND {TaxYear.MaxYear}");
        });

        // Keyed by the year, with no shadow id (as BowlerSsnConfiguration). Never generated: an int key is identity by default.
        builder.HasKey(threshold => threshold.TaxYear);

        builder.Property(threshold => threshold.TaxYear)
            .ValueGeneratedNever();

        builder.Property(threshold => threshold.Amount)
            .HasPrecision(9, 2)
            .IsRequired();

        // The repo's first HasData. Anonymous objects, because the entity has no public constructor.
        builder.HasData(
            new { TaxYear = 2025, Amount = 600m },
            new { TaxYear = 2026, Amount = 2000m });
    }
}
```

#### src/Neba.Api/Database/Configurations/TournamentConfiguration.cs (edit)
Append these lines at the end of `Configure`, after the `OilPatterns` `HasMany` block. No new `using` is needed.
```csharp
        // Set by every results sync; null until results are recorded. Backfilled by AddTaxReportingEarnings.
        builder.Property(tournament => tournament.ResultsRecordedAt)
            .HasColumnName("results_recorded_at_utc");

        builder.HasMany(tournament => tournament.SkippedResults)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(tournament => tournament.SkippedResults)
            .HasField("_skippedResults")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
```

#### src/Neba.Api/Database/AppDbContext.cs (edit)
Add `using Neba.Api.Features.TaxReporting.Domain;` only if a DbSet is added; none is needed, because the readers use `Set<ReportingThreshold>()`. In `OnModelCreating`, after `modelBuilder.ApplyConfiguration(new TournamentResultConfiguration());`:
```csharp
        modelBuilder.ApplyConfiguration(new SkippedTournamentResultConfiguration());
        modelBuilder.ApplyConfiguration(new ReportingThresholdConfiguration());
```

#### src/Neba.Api/Features/Tournaments/Domain/Tournament.cs (edit: persisted parts only)
Put the property after `PreviousTournamentId`:
```csharp
    /// <summary>
    /// When a results sync last finished writing this tournament's results; <see langword="null"/> until one has.
    /// </summary>
    public DateTimeOffset? ResultsRecordedAt { get; private set; }
```
Put the collection after `Results`. It uses the backing-field pattern, so it needs no IDE0305/IDE0028 suppressions. The `ICollection<T>.Add` regression test on `SkippedResults` is still in the plan.
```csharp
    private readonly List<SkippedTournamentResult> _skippedResults = [];

    /// <summary>
    /// Software result rows the last sync left out, one per Software bowler. Replaced on every sync.
    /// </summary>
    public IReadOnlyCollection<SkippedTournamentResult> SkippedResults
        => _skippedResults;
```
`MarkResultsRecorded(now)` (under "Domain and API layer") runs `now` through `Tournament`'s existing private `TruncateToMicroseconds`, so the in-memory value equals the stored one.

#### src/Neba.Api/Database/Migrations/<timestamp>_AddTaxReportingEarnings.cs

Command, from `src/Neba.Api`. A dummy connection string is enough (the tool does not connect; add a password to it only if your setup needs one):
```
cd /Users/kippermand/Projects/bowlneba/neba-website/src/Neba.Api
ConnectionStrings__bowlneba="Host=localhost;Database=design_time;Username=design" \
  dotnet ef migrations add AddTaxReportingEarnings --context AppDbContext --output-dir Database/Migrations
```
Stop and report if the 11.x tool warns about a version mismatch, or if `InsertData` comes out in a different shape from the one below. EF does not generate the `Sql(...)` block; add it by hand, then reorder the `skipped_tournament_results` columns. EF puts the key columns first, alphabetically.

Expected `Database/Migrations/<timestamp>_AddTaxReportingEarnings.cs`:
```csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Neba.Api.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxReportingEarnings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "results_recorded_at_utc",
                schema: "app",
                table: "tournaments",
                type: "timestamp with time zone",
                nullable: true);

            // Backfill: every Completed (1) or Truncated (2) tournament that already has results counts as recorded
            // now. Their skipped rows stay unknown (no re-sync of old tournaments).
            // Safe to run twice.
            migrationBuilder.Sql(
                """
                UPDATE app.tournaments AS t
                SET results_recorded_at_utc = now()
                WHERE t.results_recorded_at_utc IS NULL
                  AND t.status IN (1, 2)
                  AND EXISTS (SELECT 1 FROM app.tournament_results AS r WHERE r.tournament_id = t.id);
                """);

            migrationBuilder.CreateTable(
                name: "reporting_thresholds",
                schema: "app",
                columns: table => new
                {
                    tax_year = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reporting_thresholds", x => x.tax_year);
                    table.CheckConstraint("ck_reporting_thresholds_amount_positive", "amount > 0");
                    table.CheckConstraint("ck_reporting_thresholds_tax_year_range", "tax_year BETWEEN 2000 AND 2100");
                });

            migrationBuilder.CreateTable(
                name: "skipped_tournament_results",
                schema: "app",
                columns: table => new
                {
                    tournament_id = table.Column<int>(type: "integer", nullable: false),
                    legacy_bowler_id = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<int>(type: "integer", nullable: false),
                    row_count = table.Column<int>(type: "integer", nullable: false),
                    software_prize_money = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                    error_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_skipped_tournament_results", x => new { x.tournament_id, x.legacy_bowler_id });
                    table.CheckConstraint("ck_skipped_tournament_results_prize_money_not_negative", "software_prize_money >= 0");
                    table.CheckConstraint("ck_skipped_tournament_results_row_count_positive", "row_count > 0");
                    table.ForeignKey(
                        name: "fk_skipped_tournament_results_tournaments_tournament_id",
                        column: x => x.tournament_id,
                        principalSchema: "app",
                        principalTable: "tournaments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "app",
                table: "reporting_thresholds",
                columns: new[] { "tax_year", "amount" },
                values: new object[,]
                {
                    { 2025, 600m },
                    { 2026, 2000m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reporting_thresholds",
                schema: "app");

            migrationBuilder.DropTable(
                name: "skipped_tournament_results",
                schema: "app");

            migrationBuilder.DropColumn(
                name: "results_recorded_at_utc",
                schema: "app",
                table: "tournaments");
        }
    }
}
```
**Effect on existing rows:**
- `tournaments` gets one nullable column. Completed and Truncated tournaments that have results get `now()`; every other row stays null.
- The two tables are new; the thresholds table gets two rows.
- There are no drops, renames or type changes.
- Down drops only what Up added, so the backfilled timestamps are lost, which is expected.
- This migration cannot ship in a hotfix.

#### tests/Neba.TestFactory/Infrastructure/AppDbContextFixture.cs (edit)
Current line 35:
```csharp
            TablesToIgnore = [new Table(AppDbContext.DefaultSchema, AppDbContext.MigrationsHistoryTableName)]
```
Change to the block below. `Neba.TestFactory` has `InternalsVisibleTo`, so the internal const is reachable. Add `using Neba.Api.Database.Configurations;`.
```csharp
            TablesToIgnore =
            [
                new Table(AppDbContext.DefaultSchema, AppDbContext.MigrationsHistoryTableName),
                // Seeded by AddTaxReportingEarnings; tests read it and never write it.
                new Table(AppDbContext.DefaultSchema, ReportingThresholdConfiguration.TableName)
            ]
```


#### src/Neba.Api/Features/TaxReporting/SsnOnFile.cs
```csharp
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// The one read of <see cref="BowlerSsn"/> outside <c>BowlerSsnStore</c>: which bowlers have an SSN on file.
/// Exposes ids only, never ciphertext or hash. Allowed by BowlerSsnAccessTests.
/// </summary>
internal sealed class SsnOnFile(AppDbContext appDbContext)
{
    /// <summary>Bowlers with a <c>bowler_ssns</c> row. Compose into a query on the same context; selects bowler_id only.</summary>
    public IQueryable<BowlerId> BowlerIds
        => appDbContext.Set<BowlerSsn>()
            .Select(bowlerSsn => bowlerSsn.BowlerId);
}
```
`BowlerSsnAccessTests` expected list gains `typeof(SsnOnFile).FullName!`.

#### src/Neba.Api/Features/TaxReporting/SeriesPayoutDating.cs
A new shared helper. Both readers need the same per-Series payout-date columns, so this builds them once. To avoid the new type, copy the projection into each reader, and widen the pin test to cover both copies.
```csharp
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>The SeriesPayoutFacts columns for each Series, read in SQL. Both readers build on it, so they cannot drift.</summary>
internal sealed record SeriesDatingRow
{
    public required SeriesId SeriesId { get; init; }
    public required string SeriesName { get; init; }
    public required bool HasPlacementStage { get; init; }
    public required DateOnly? PlacementTournamentEndDate { get; init; }
    public required bool PlacementTournamentCancelled { get; init; }
    public required bool PlacementOfficial { get; init; }
    public required bool PlacementStale { get; init; }
    public required int? FinalistCount { get; init; }
    public required DateOnly? FinaleDate { get; init; }
    public required bool FinaleOfficial { get; init; }
    public required DateOnly? LatestStageEndDate { get; init; }
}

internal static class SeriesPayoutDating
{
    public static IQueryable<SeriesDatingRow> Rows(IQueryable<Series.Domain.Series> series, IQueryable<Tournament> tournaments)
        => series.Select(s => new SeriesDatingRow
        {
            SeriesId = s.Id,
            SeriesName = s.Name,
            HasPlacementStage = s.Stages.Any(stage => stage.Kind == StageKind.Placement),
            PlacementTournamentEndDate = tournaments
                .Where(t => s.Stages.Any(stage => stage.Kind == StageKind.Placement && stage.TournamentId == t.Id))
                .Max(t => (DateOnly?)t.EndDate),
            PlacementTournamentCancelled = tournaments
                .Any(t => t.Status == TournamentStatus.Cancelled
                    && s.Stages.Any(stage => stage.Kind == StageKind.Placement && stage.TournamentId == t.Id)),
            PlacementOfficial = s.Stages.Any(stage => stage.Kind == StageKind.Placement && stage.Status == StageStatus.Official),
            PlacementStale = s.Stages.Any(stage => stage.Kind == StageKind.Placement && stage.IsStale),
            // EF turns a navigation through the optional owned Finale into null-safe columns (TournamentSeriesReader).
            FinalistCount = (int?)s.Finale!.FinalistCount,
            FinaleDate = (DateOnly?)s.Finale.Date,
            FinaleOfficial = s.FinaleOfficialAt != null,
            LatestStageEndDate = tournaments
                .Where(t => s.Stages.Any(stage => stage.TournamentId == t.Id))
                .Max(t => (DateOnly?)t.EndDate),
        });

    public static SeriesPayoutFacts ToFacts(SeriesDatingRow row, IReadOnlyCollection<int> prizeFundPositions)
        => new()
        {
            SeriesId = row.SeriesId,
            SeriesName = row.SeriesName,
            HasPlacementStage = row.HasPlacementStage,
            PlacementTournamentEndDate = row.PlacementTournamentEndDate,
            PlacementTournamentCancelled = row.PlacementTournamentCancelled,
            PlacementOfficial = row.PlacementOfficial,
            PlacementStale = row.PlacementStale,
            FinalistCount = row.FinalistCount,
            FinaleDate = row.FinaleDate,
            FinaleOfficial = row.FinaleOfficial,
            LatestStageEndDate = row.LatestStageEndDate,
            PrizeFundPositions = prizeFundPositions,
        };
}
```
`Series` is both a namespace and a type here, hence `Series.Domain.Series`. If the compiler finds it ambiguous, add `using SeriesEntity = Neba.Api.Features.Series.Domain.Series;`.

#### src/Neba.Api/Features/TaxReporting/YearlyEarningsReader.cs
```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Per-bowler earnings for a tax year, summed in SQL: tournament prize money plus Series payouts, each counted only
/// when above zero. Read fresh on every request; never cached.
/// </summary>
internal sealed class YearlyEarningsReader(AppDbContext appDbContext, SsnOnFile ssnOnFile)
{
    /// <summary>The year's threshold, or null when none is seeded.</summary>
    public Task<ReportingThreshold?> ReadThresholdAsync(int year, CancellationToken cancellationToken)
        => appDbContext.Set<ReportingThreshold>()
            .AsNoTracking()
            .SingleOrDefaultAsync(threshold => threshold.TaxYear == year, cancellationToken);

    /// <summary>Years with a tournament end date or a Finale date, passed through TaxYear.ListedYears, each with its threshold.</summary>
    public async Task<IReadOnlyList<TaxYearListing>> ListYearsAsync(int currentYear, CancellationToken cancellationToken)
    {
        var tournamentYears = appDbContext.Tournaments.AsNoTracking()
            .Select(tournament => tournament.EndDate.Year);

        var finaleYears = appDbContext.Series.AsNoTracking()
            .Where(series => series.Finale != null)
            .Select(series => series.Finale!.Date.Year);

        // Only trims rows; TaxYear.ListedYears applies the rule.
        var yearsWithEvents = await tournamentYears
            .Union(finaleYears)
            .Where(year => year >= TaxYear.FirstListedYear)
            .ToListAsync(cancellationToken);

        var thresholds = await appDbContext.Set<ReportingThreshold>()
            .AsNoTracking()
            .ToDictionaryAsync(threshold => threshold.TaxYear, threshold => threshold.Amount, cancellationToken);

        return [.. TaxYear.ListedYears(yearsWithEvents, currentYear)
            .Select(year => new TaxYearListing(
                year, thresholds.TryGetValue(year, out var amount) ? amount : (decimal?)null))];
    }

    /// <summary>One page, total desc then bowler id. Two commands: the count, then the page.</summary>
    public async Task<PagedResult<YearlyEarningsRow>> ListAsync(
        int year,
        ReportingThreshold? threshold,
        YearlyEarningsFilter filter,
        IPaginationQuery page,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(page);

        var matching = Matching(Classify(year, threshold), filter);

        var totalItems = await matching.CountAsync(cancellationToken);

        var states = await matching
            .OrderByDescending(state => state.Total)
            // Unique tie-break, so equal totals never move between pages.
            .ThenBy(state => state.BowlerId)
            .ApplyPagination(page)
            .ToListAsync(cancellationToken);

        return new PagedResult<YearlyEarningsRow>(
            [.. states.Select(state => new YearlyEarningsRow
            {
                BowlerId = state.BowlerId,
                Name = state.Name,
                Earnings = new YearlyEarningsTotal(state.TournamentPrizeMoney, state.SeriesPayouts),
                IsAtOrOverThreshold = state.IsAtOrOverThreshold,
                HasSsnOnFile = state.HasSsnOnFile,
                LeftOutReasons = LeftOutRules.ReasonsFor(state.IsDeceased, state.Country),
            })],
            totalItems);
    }

    /// <summary>One command. YearlyEarningsOverview.None when nobody earned.</summary>
    public async Task<YearlyEarningsOverview> SummarizeAsync(
        int year, ReportingThreshold? threshold, CancellationToken cancellationToken)
    {
        var counts = await Classify(year, threshold)
            .GroupBy(_ => 1)
            .Select(all => new
            {
                EarnerCount = all.Count(),
                AtOrOverCount = all.Count(state => state.IsAtOrOverThreshold && !state.IsLeftOut),
                AtOrOverWithoutSsnCount = all.Count(state => state.IsAtOrOverThreshold && !state.IsLeftOut && !state.HasSsnOnFile),
                LeftOutCount = all.Count(state => state.IsLeftOut),
                TotalEarnings = all.Sum(state => state.Total),
            })
            .SingleOrDefaultAsync(cancellationToken);

        return counts is null
            ? YearlyEarningsOverview.None
            : new YearlyEarningsOverview(
                counts.EarnerCount, counts.AtOrOverCount, counts.AtOrOverWithoutSsnCount, counts.LeftOutCount, counts.TotalEarnings);
    }

    /// <summary>Null for an unknown bowler; empty lists for a known bowler with no earnings. Lists sorted by date.</summary>
    public async Task<BowlerYearlyEarnings?> ReadBowlerAsync(int year, BowlerId bowlerId, CancellationToken cancellationToken)
    {
        var name = await appDbContext.Bowlers.AsNoTracking()
            .Where(bowler => bowler.Id == bowlerId)
            .Select(bowler => bowler.Name)
            .SingleOrDefaultAsync(cancellationToken);

        if (name is null)
        {
            return null;
        }

        var window = TaxYear.Window(year);

        var tournaments = await TournamentSources(window)
            .Where(source => source.BowlerId == bowlerId)
            .OrderBy(source => source.EndDate)
            .ThenBy(source => source.TournamentName)
            .ToListAsync(cancellationToken);

        var payouts = await PayoutSources(window)
            .Where(source => source.BowlerId == bowlerId)
            .OrderBy(source => source.PayoutDate)
            .ThenBy(source => source.SeriesName)
            .ToListAsync(cancellationToken);

        return new BowlerYearlyEarnings
        {
            BowlerId = bowlerId,
            Name = name,
            Tournaments = [.. tournaments.Select(source => new TournamentEarningRow(
                source.TournamentId, source.TournamentName, source.EndDate, source.Place, source.Amount))],
            // PayoutSources keeps only dates inside the window, so none is null here.
            SeriesPayouts = [.. payouts.Select(source => new SeriesPayoutEarningRow(
                source.SeriesId, source.SeriesName, source.PayoutDate!.Value, source.Position, source.Amount))],
        };
    }

    private static IQueryable<EarningsState> Matching(IQueryable<EarningsState> states, YearlyEarningsFilter filter)
        => filter switch
        {
            _ when filter == YearlyEarningsFilter.AtOrOver
                => states.Where(state => state.IsAtOrOverThreshold && !state.IsLeftOut),
            _ when filter == YearlyEarningsFilter.AtOrOverNoSsn
                => states.Where(state => state.IsAtOrOverThreshold && !state.IsLeftOut && !state.HasSsnOnFile),
            _ when filter == YearlyEarningsFilter.LeftOut
                => states.Where(state => state.IsLeftOut),
            // All: every bowler with a total above zero (the sources hold amounts above zero only).
            _ => states,
        };

    // The one shared totals query: tournament rows UNION ALL payout rows, grouped by bowler, joined to bowlers.
    private IQueryable<EarningsState> Classify(int year, ReportingThreshold? threshold)
    {
        var window = TaxYear.Window(year);
        var hasThreshold = threshold is not null;
        var thresholdAmount = threshold?.Amount ?? 0m;
        var ssnBowlerIds = ssnOnFile.BowlerIds;

        // Each side sets the other's column to a constant, so no column mixes numeric(6,2) and numeric(7,2).
        var parts = TournamentSources(window)
            .Select(source => new EarningsPart { BowlerId = source.BowlerId, TournamentPrizeMoney = source.Amount, SeriesPayouts = 0m })
            .Concat(PayoutSources(window)
                .Select(source => new EarningsPart { BowlerId = source.BowlerId, TournamentPrizeMoney = 0m, SeriesPayouts = source.Amount }));

        return parts
            .GroupBy(part => part.BowlerId)
            .Select(bowlerParts => new
            {
                BowlerId = bowlerParts.Key,
                TournamentPrizeMoney = bowlerParts.Sum(part => part.TournamentPrizeMoney),
                SeriesPayouts = bowlerParts.Sum(part => part.SeriesPayouts),
            })
            .Join(
                appDbContext.Bowlers.AsNoTracking(),
                total => total.BowlerId,
                bowler => bowler.Id,
                (total, bowler) => new
                {
                    total.BowlerId,
                    bowler.Name,
                    Country = bowler.Address != null ? bowler.Address.Country : null,
                    total.TournamentPrizeMoney,
                    total.SeriesPayouts,
                    // Copies YearlyEarningsTotal.Total.
                    Total = total.TournamentPrizeMoney + total.SeriesPayouts,
                    HasSsnOnFile = ssnBowlerIds.Contains(bowler.Id),
                    bowler.IsDeceased,
                    // Copies LeftOutRules (country not null and not US). No address is not left out. LeftOutRulesPinTests.
                    IsOutsideUnitedStates = bowler.Address != null && bowler.Address.Country != Country.UnitedStates,
                })
            .Select(row => new EarningsState
            {
                BowlerId = row.BowlerId,
                Name = row.Name,
                Country = row.Country,
                TournamentPrizeMoney = row.TournamentPrizeMoney,
                SeriesPayouts = row.SeriesPayouts,
                Total = row.Total,
                // Copies threshold?.IsMetBy(total) == true: total >= amount; no threshold row means everyone is under it.
                IsAtOrOverThreshold = hasThreshold && row.Total >= thresholdAmount,
                HasSsnOnFile = row.HasSsnOnFile,
                IsDeceased = row.IsDeceased,
                // Copies LeftOutRules.IsLeftOut.
                IsLeftOut = row.IsDeceased || row.IsOutsideUnitedStates,
            });
    }

    private IQueryable<TournamentSource> TournamentSources(TaxYearWindow window)
    {
        var start = window.Start;
        var end = window.End;

        return appDbContext.Tournaments.AsNoTracking()
            // Copies TournamentEarningsRules.Counts and TaxYearWindow.Contains.
            .Where(tournament =>
                (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
                && tournament.EndDate >= start
                && tournament.EndDate < end)
            .SelectMany(tournament => tournament.Results
                .Where(result => result.PrizeMoney > 0)
                .Select(result => new TournamentSource
                {
                    BowlerId = result.BowlerId,
                    TournamentId = tournament.Id,
                    TournamentName = tournament.Name,
                    EndDate = tournament.EndDate,
                    Place = result.Place,
                    Amount = result.PrizeMoney,
                }));
    }

    private IQueryable<PayoutSource> PayoutSources(TaxYearWindow window)
    {
        var start = window.Start;
        var end = window.End;

        var payouts = appDbContext.Series.AsNoTracking()
            .SelectMany(series => series.Payouts
                .Where(payout => payout.Amount > 0)
                .Select(payout => new { SeriesId = series.Id, payout.BowlerId, payout.Position, payout.Amount }));

        var dating = SeriesPayoutDating.Rows(appDbContext.Series.AsNoTracking(), appDbContext.Tournaments.AsNoTracking());

        return payouts
            .Join(dating, payout => payout.SeriesId, series => series.SeriesId, (payout, series) => new PayoutSource
            {
                BowlerId = payout.BowlerId,
                SeriesId = series.SeriesId,
                SeriesName = series.SeriesName,
                Position = payout.Position,
                Amount = payout.Amount,
                // Copies SeriesPayoutSettlement.PayoutDate. Unknown date (no Placement stage, or its tournament Cancelled):
                // FallbackDate = Finale date, else latest stage end date. Otherwise SeriesPayoutRules.SettledBy:
                // position <= FinalistCount is the Finale step (a null count compares false, as `?? 0` does).
                PayoutDate = !series.HasPlacementStage || series.PlacementTournamentCancelled
                    ? series.FinaleDate ?? series.LatestStageEndDate
                    : payout.Position <= series.FinalistCount
                        ? series.FinaleDate
                        : series.PlacementTournamentEndDate,
            })
            // Copies TaxYearWindow.Contains; a null date falls out.
            .Where(source => source.PayoutDate >= start && source.PayoutDate < end);
    }

    // Query-only shapes. Member-init types so EF can compose over them (as BowlerAddressState).
    private sealed record EarningsPart
    {
        public required BowlerId BowlerId { get; init; }
        public required decimal TournamentPrizeMoney { get; init; }
        public required decimal SeriesPayouts { get; init; }
    }

    private sealed record EarningsState
    {
        public required BowlerId BowlerId { get; init; }
        public required Name Name { get; init; }
        public required Country? Country { get; init; }
        public required decimal TournamentPrizeMoney { get; init; }
        public required decimal SeriesPayouts { get; init; }
        public required decimal Total { get; init; }
        public required bool IsAtOrOverThreshold { get; init; }
        public required bool HasSsnOnFile { get; init; }
        public required bool IsDeceased { get; init; }
        public required bool IsLeftOut { get; init; }
    }

    private sealed record TournamentSource
    {
        public required BowlerId BowlerId { get; init; }
        public required TournamentId TournamentId { get; init; }
        public required string TournamentName { get; init; }
        public required DateOnly EndDate { get; init; }
        public required int Place { get; init; }
        public required decimal Amount { get; init; }
    }

    private sealed record PayoutSource
    {
        public required BowlerId BowlerId { get; init; }
        public required SeriesId SeriesId { get; init; }
        public required string SeriesName { get; init; }
        public required int Position { get; init; }
        public required decimal Amount { get; init; }
        public required DateOnly? PayoutDate { get; init; }
    }
}
```

#### src/Neba.Api/Features/TaxReporting/TaxYearReadinessReader.cs (the two private EF bodies)
Add `using Microsoft.EntityFrameworkCore;`, `using Neba.Api.Features.Series.Domain;` and `using Neba.Api.Features.Tournaments.Domain;` to the usings of the orchestration draft under "Domain and API layer". Each body replaces the matching declaration there; `ReadAsync` stays as written there.
```csharp
    private async Task<TaxYearReadinessFacts> ReadFactsAsync(int year, CancellationToken cancellationToken)
    {
        var window = TaxYear.Window(year);
        var start = window.Start;
        var end = window.End;
        var tournaments = appDbContext.Tournaments.AsNoTracking();

        var hasThreshold = await appDbContext.Set<ReportingThreshold>()
            .AnyAsync(threshold => threshold.TaxYear == year, cancellationToken);

        // Copies TaxYearWindow.Contains. Any status; TaxYearReadiness decides what each status means.
        var tournamentsInYear = tournaments.Where(t => t.EndDate >= start && t.EndDate < end);

        var tournamentFacts = await tournamentsInYear
            .OrderBy(t => t.EndDate)
            .Select(t => new ReadinessTournamentFacts(t.Id, t.Name, t.EndDate, t.Status, t.ResultsRecordedAt != null))
            .ToListAsync(cancellationToken);

        // A superset: any Series with a Finale date or a stage tournament end date in the year. SeriesPayoutSettlement.Check dates each step.
        var seriesInYear = appDbContext.Series.AsNoTracking()
            .Where(series =>
                (series.Finale != null && series.Finale.Date >= start && series.Finale.Date < end)
                || series.Stages.Any(stage => tournamentsInYear.Any(t => t.Id == stage.TournamentId)));

        var datingRows = await SeriesPayoutDating.Rows(seriesInYear, tournaments).ToListAsync(cancellationToken);

        List<SeriesPayoutFacts> seriesFacts = [];
        if (datingRows.Count > 0)
        {
            var seriesIds = datingRows.Select(row => row.SeriesId).ToList();

            var prizeFund = await appDbContext.Series.AsNoTracking()
                .Where(series => seriesIds.Contains(series.Id))
                .SelectMany(series => series.PrizeFund.Select(prize => new { series.Id, prize.Position }))
                .ToListAsync(cancellationToken);

            var positionsBySeries = prizeFund.ToLookup(prize => prize.Id, prize => prize.Position);

            seriesFacts = [.. datingRows.Select(row => SeriesPayoutDating.ToFacts(row, [.. positionsBySeries[row.SeriesId]]))];
        }

        var skippedRows = await tournamentsInYear
            .SelectMany(t => t.SkippedResults.Select(skipped => new
            {
                TournamentId = t.Id,
                TournamentName = t.Name,
                skipped.LegacyBowlerId,
                skipped.Reason,
                skipped.RowCount,
                skipped.SoftwarePrizeMoney,
            }))
            .ToListAsync(cancellationToken);

        var linkedBowlers = skippedRows.Count == 0
            ? new Dictionary<int, LinkedBowler>()
            : await ReadBowlersByLegacyIdAsync([.. skippedRows.Select(row => row.LegacyBowlerId).Distinct()], cancellationToken);

        return new TaxYearReadinessFacts
        {
            Year = year,
            HasThreshold = hasThreshold,
            Tournaments = tournamentFacts,
            Series = seriesFacts,
            SkippedResults = [.. skippedRows.Select(row => new SkippedResultFacts(
                row.TournamentId,
                row.TournamentName,
                row.LegacyBowlerId,
                linkedBowlers.GetValueOrDefault(row.LegacyBowlerId),
                row.Reason,
                row.RowCount,
                row.SoftwarePrizeMoney))],
        };
    }

    private async Task<IReadOnlyDictionary<int, LinkedBowler>> ReadBowlersByLegacyIdAsync(
        IReadOnlyCollection<int> legacyBowlerIds, CancellationToken cancellationToken)
    {
        var bowlers = await appDbContext.Bowlers.AsNoTracking()
            .Where(bowler => bowler.LegacyId != null && legacyBowlerIds.Contains(bowler.LegacyId.Value))
            .Select(bowler => new { LegacyId = bowler.LegacyId!.Value, bowler.Id, bowler.Name })
            .ToListAsync(cancellationToken);

        // ToListName runs in memory; it is not translatable.
        return bowlers.ToDictionary(
            bowler => bowler.LegacyId,
            bowler => new LinkedBowler(bowler.Id, bowler.Name.ToListName()));
    }
```
Readiness commands: the threshold, tournaments, Series dating rows, prize fund, skipped rows and linked bowlers each take one. The prize fund and linked bowler reads run only when there are rows to look up. `PrizeFundPositions` reads `Series.PrizeFund` (the prize fund, not saved payouts), as `SeriesPayoutSettlement`'s `PayingSteps` expects.

#### Where the SQL copies a domain rule
Each copy has a comment at its line in the code.

| SQL in | Copies | Kept in step by |
|---|---|---|
| `YearlyEarningsReader.TournamentSources` | `TournamentEarningsRules.Counts` (Completed or Truncated) | reader filter tests |
| every `>= start && < end` | `TaxYearWindow.Contains` | the Dec/Jan window tests |
| `Classify`: `IsDeceased \|\| (Address != null && Country != UnitedStates)` | `LeftOutRules.IsLeftOut` | `LeftOutRulesPinTests` |
| `Classify`: `hasThreshold && Total >= amount` | `ReportingThreshold.IsMetBy` | 599.99 / 600 reader test |
| `Classify`: `TournamentPrizeMoney + SeriesPayouts` | `YearlyEarningsTotal.Total` | reader total tests |
| `PayoutSources`: the `PayoutDate` CASE | `SeriesPayoutSettlement.PayoutDate` and `SeriesPayoutRules.SettledBy` | pin test (below) |
| `ListYearsAsync`: `year >= FirstListedYear` | `TaxYear.ListedYears`, which filters again; the SQL only trims rows | none needed |

#### Pin test note
Add to `YearlyEarningsReaderTests`: seed Series that cover each date path, then for each payout assert that the SQL `PayoutDate` equals `SeriesPayoutSettlement.PayoutDate(SeriesPayoutDating.ToFacts(row, positions), position)`. The paths are:
- a Finale finalist
- a Placement payout
- no Placement Round
- a Cancelled Placement tournament
- no Finale

### Tests and factories

New TaxReporting tests live in `tests/Neba.Api.Tests/Features/TaxReporting/...` (folders mirror the source), `[Component("TaxReporting")]`. Integration tests need Docker (Postgres, plus SQL Server for Legacy). Run per component (`TaxReporting`, `Tournaments`, `Legacy`, `Architecture`, `Security`) and read each project's summary line: a project with no matching tests exits 8. E2E mock routes, Playwright specs, bUnit tests and contract response factories are Phase 2.

#### Factories

##### tests/Neba.TestFactory/Tournaments/TournamentFactory.cs (edit)
Current end of the `Create` signature (real):
```csharp
        PreviousTournamentFacts? previousTournament = null,
        IReadOnlyCollection<TournamentResult>? results = null)
```
Change to:
```csharp
        PreviousTournamentFacts? previousTournament = null,
        IReadOnlyCollection<TournamentResult>? results = null,
        DateTimeOffset? resultsRecordedAt = null,
        IReadOnlyCollection<SkippedResultDefinition>? skippedResults = null)
```
Add this after the existing `foreach (var tournamentResult in results ?? [])` loop and before `return tournament;`. Skipped rows go after results because `ReplaceSkippedResults` removes a skipped bowler's result, the same way the sync does:
```csharp
        if (skippedResults is not null)
        {
            var replaceResult = tournament.ReplaceSkippedResults(skippedResults);

            if (replaceResult.IsError)
            {
                throw new InvalidOperationException($"Failed to replace skipped results: {replaceResult.Errors[0].Description}");
            }
        }

        // Leaves TournamentResultsRecorded pending; event tests call ClearDomainEvents() first.
        if (resultsRecordedAt is { } recordedAt)
        {
            var recordResult = tournament.MarkResultsRecorded(recordedAt);

            if (recordResult.IsError)
            {
                throw new InvalidOperationException($"Failed to mark results recorded: {recordResult.Errors[0].Description}");
            }
        }
```
`Create()` with no arguments is unchanged, so it still builds a persistable tournament. `Bogus` is unchanged.

##### tests/Neba.TestFactory/Tournaments/SkippedResultDefinitionFactory.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SkippedResultDefinitionFactory
{
    // Clear of BowlerFactory.ValidSoftwareLegacyId (100_001) so a default skip never maps to a default bowler.
    public const int ValidLegacyBowlerId = 200_001;
    public static readonly SkippedResultReason ValidReason = SkippedResultReason.UnmappedBowler;
    public const int ValidRowCount = 1;
    public const decimal ValidSoftwarePrizeMoney = 250m;
    public const string ValidRejectedErrorCode = "TournamentResult.Points.Invalid";

    private static readonly string[] RejectedErrorCodes =
        ["TournamentResult.Place.Invalid", "TournamentResult.PrizeMoney.Invalid", ValidRejectedErrorCode];

    // Default: an unmapped bowler (BowlerId null). A Rejected row gets an error code unless one is passed: the domain
    // requires it for Rejected and refuses it for every other reason.
    public static SkippedResultDefinition Create(
        int? legacyBowlerId = null,
        BowlerId? bowlerId = null,
        SkippedResultReason? reason = null,
        int? rowCount = null,
        decimal? softwarePrizeMoney = null,
        string? errorCode = null)
    {
        var resolvedReason = reason ?? ValidReason;

        return new()
        {
            LegacyBowlerId = legacyBowlerId ?? ValidLegacyBowlerId,
            BowlerId = bowlerId,
            Reason = resolvedReason,
            RowCount = rowCount ?? ValidRowCount,
            SoftwarePrizeMoney = softwarePrizeMoney ?? ValidSoftwarePrizeMoney,
            ErrorCode = errorCode ?? (resolvedReason == SkippedResultReason.Rejected ? ValidRejectedErrorCode : null)
        };
    }

    // Correlation: distinct legacy ids (the key, all > 0); BowlerId null only for UnmappedBowler;
    // RowCount >= 2 only for DuplicateRows; ErrorCode only for Rejected.
    internal static IReadOnlyCollection<SkippedResultDefinition> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var legacyBowlerIds = UniquePool.Create(Enumerable.Range(200_000, count * 4), faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var reason = faker.PickRandom(SkippedResultReason.List.ToArray());

            return Create(
                legacyBowlerId: legacyBowlerIds.GetNext(),
                bowlerId: reason == SkippedResultReason.UnmappedBowler ? null : new BowlerId(Ulid.BogusString(faker)),
                reason: reason,
                rowCount: reason == SkippedResultReason.DuplicateRows ? faker.Random.Int(2, 3) : 1,
                softwarePrizeMoney: Math.Round(faker.Random.Decimal(0, 2_000), 2),
                errorCode: reason == SkippedResultReason.Rejected ? faker.PickRandom(RejectedErrorCodes) : null);
        })];
    }

    public static IReadOnlyCollection<SkippedResultDefinition> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/Tournaments/SkippedTournamentResultFactory.cs
This one is not in the plan. The `ICollection<T>.Add` regression test needs a child instance, and the rules forbid `new` on an entity in a test.
```csharp
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SkippedTournamentResultFactory
{
    public static SkippedTournamentResult Create(SkippedResultDefinition? definition = null)
    {
        var source = definition ?? SkippedResultDefinitionFactory.Create();
        var result = SkippedTournamentResult.Create(
            source.LegacyBowlerId, source.Reason, source.RowCount, source.SoftwarePrizeMoney, source.ErrorCode);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create skipped result: {result.Errors[0].Description}")
            : result.Value;
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/ReportingThresholdFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class ReportingThresholdFactory
{
    // An unseeded year, so a threshold built here never collides with the migration's 2025/2026 rows.
    public const int ValidTaxYear = 2099;
    public const decimal ValidAmount = 600m;

    public static ReportingThreshold Create(int? taxYear = null, decimal? amount = null)
        => ReportingThreshold.Create(taxYear ?? ValidTaxYear, amount ?? ValidAmount);

    // Correlation: distinct years (the key), all clear of the seeded 2025 and 2026.
    internal static IReadOnlyCollection<ReportingThreshold> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var years = UniquePool.Create(Enumerable.Range(2027, 74), faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            taxYear: years.GetNext(),
            amount: faker.PickRandom(600m, 2_000m, 2_500m)))];
    }

    public static IReadOnlyCollection<ReportingThreshold> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/SeriesPayoutFactsFactory.cs
```csharp
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Series;

namespace Neba.TestFactory.TaxReporting;

internal static class SeriesPayoutFactsFactory
{
    public const string ValidSeriesName = SeriesFactory.ValidName;
    public const bool ValidHasPlacementStage = true;
    public static readonly DateOnly ValidPlacementTournamentEndDate = new(2026, 10, 4);
    public const bool ValidPlacementTournamentCancelled = false;
    public const bool ValidPlacementOfficial = true;
    public const bool ValidPlacementStale = false;
    public const int ValidFinalistCount = 4;
    public const bool ValidFinaleOfficial = false;
    public static readonly IReadOnlyCollection<int> ValidPrizeFundPositions = [1, 2, 3, 4, 5, 6, 7, 8];

    // Default: an Official Placement Round and no Finale. hasPlacementStage: false clears the Placement fields.
    // A Finale date with no finalist count gets ValidFinalistCount (the two are set together).
    public static SeriesPayoutFacts Create(
        SeriesId? seriesId = null,
        string? seriesName = null,
        bool? hasPlacementStage = null,
        DateOnly? placementTournamentEndDate = null,
        bool? placementTournamentCancelled = null,
        bool? placementOfficial = null,
        bool? placementStale = null,
        int? finalistCount = null,
        DateOnly? finaleDate = null,
        bool? finaleOfficial = null,
        DateOnly? latestStageEndDate = null,
        IReadOnlyCollection<int>? prizeFundPositions = null)
    {
        var withPlacement = hasPlacementStage ?? ValidHasPlacementStage;
        var placementEnd = withPlacement ? placementTournamentEndDate ?? ValidPlacementTournamentEndDate : (DateOnly?)null;

        return new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            SeriesName = seriesName ?? ValidSeriesName,
            HasPlacementStage = withPlacement,
            PlacementTournamentEndDate = placementEnd,
            PlacementTournamentCancelled = withPlacement && (placementTournamentCancelled ?? ValidPlacementTournamentCancelled),
            PlacementOfficial = withPlacement && (placementOfficial ?? ValidPlacementOfficial),
            PlacementStale = withPlacement && (placementStale ?? ValidPlacementStale),
            FinalistCount = finalistCount ?? (finaleDate is null ? null : ValidFinalistCount),
            FinaleDate = finaleDate,
            FinaleOfficial = finaleDate is not null && (finaleOfficial ?? ValidFinaleOfficial),
            LatestStageEndDate = latestStageEndDate ?? placementEnd ?? ValidPlacementTournamentEndDate,
            PrizeFundPositions = prizeFundPositions ?? ValidPrizeFundPositions
        };
    }

    // Correlation: the Finale follows the Placement end date; FinaleOfficial only when the Placement Round is Official and
    // not stale (MakeFinaleOfficialBlocker); FinalistCount below the position count; stale only when Official.
    internal static IReadOnlyCollection<SeriesPayoutFacts> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var placementEnd = DateOnly.FromDateTime(faker.Date.Between(new DateTime(2026, 3, 1), new DateTime(2026, 12, 20)));
            var official = faker.Random.Bool(0.7f);
            var stale = official && faker.Random.Bool(0.2f);
            var positionCount = faker.Random.Int(4, 12);
            var hasFinale = faker.Random.Bool();

            return Create(
                seriesId: new SeriesId(Ulid.BogusString(faker)),
                seriesName: faker.Random.Words(3),
                placementTournamentEndDate: placementEnd,
                placementOfficial: official,
                placementStale: stale,
                finalistCount: hasFinale ? faker.Random.Int(2, positionCount - 1) : null,
                finaleDate: hasFinale ? placementEnd.AddDays(faker.Random.Int(7, 40)) : null,
                finaleOfficial: hasFinale && official && !stale && faker.Random.Bool(),
                latestStageEndDate: placementEnd,
                prizeFundPositions: [.. Enumerable.Range(1, positionCount)]);
        })];
    }

    public static IReadOnlyCollection<SeriesPayoutFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/ReadinessTournamentFactsFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Tournaments;

namespace Neba.TestFactory.TaxReporting;

internal static class ReadinessTournamentFactsFactory
{
    public const string ValidName = TournamentFactory.ValidName;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);
    public static readonly TournamentStatus ValidStatus = TournamentStatus.Completed;
    public const bool ValidResultsRecorded = true;

    // Default: finished with results recorded, so it raises no check.
    public static ReadinessTournamentFacts Create(
        TournamentId? id = null,
        string? name = null,
        DateOnly? endDate = null,
        TournamentStatus? status = null,
        bool? resultsRecorded = null)
        => new(
            id ?? TournamentId.New(),
            name ?? ValidName,
            endDate ?? ValidEndDate,
            status ?? ValidStatus,
            resultsRecorded ?? ValidResultsRecorded);

    // Correlation: only Completed/Truncated can have results recorded.
    internal static IReadOnlyCollection<ReadinessTournamentFacts> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var status = faker.PickRandom(TournamentStatus.List.ToArray());

            return Create(
                id: new TournamentId(Ulid.BogusString(faker)),
                name: faker.Random.Words(2),
                endDate: DateOnly.FromDateTime(faker.Date.Between(new DateTime(2026, 1, 3), new DateTime(2026, 12, 31))),
                status: status,
                resultsRecorded: TournamentEarningsRules.Counts(status) && faker.Random.Bool(0.8f));
        })];
    }

    public static IReadOnlyCollection<ReadinessTournamentFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/LinkedBowlerFactory.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class LinkedBowlerFactory
{
    public static readonly string ValidListName = NameFactory.Create().ToListName();

    public static LinkedBowler Create(BowlerId? bowlerId = null, string? listName = null)
        => new(bowlerId ?? BowlerId.New(), listName ?? ValidListName);

    internal static IReadOnlyCollection<LinkedBowler> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new BowlerId(Ulid.BogusString(faker)),
            NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()).ToListName()))];
    }

    public static IReadOnlyCollection<LinkedBowler> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/SkippedResultFactsFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Tournaments;

namespace Neba.TestFactory.TaxReporting;

internal static class SkippedResultFactsFactory
{
    public const string ValidTournamentName = TournamentFactory.ValidName;
    public const int ValidLegacyBowlerId = SkippedResultDefinitionFactory.ValidLegacyBowlerId;
    public static readonly SkippedResultReason ValidReason = SkippedResultReason.UnmappedBowler;
    public const int ValidRowCount = 1;
    public const decimal ValidSoftwarePrizeMoney = 250m;

    // Default: an unmapped bowler, so Bowler stays null.
    public static SkippedResultFacts Create(
        TournamentId? tournamentId = null,
        string? tournamentName = null,
        int? legacyBowlerId = null,
        LinkedBowler? bowler = null,
        SkippedResultReason? reason = null,
        int? rowCount = null,
        decimal? softwarePrizeMoney = null)
        => new(
            tournamentId ?? TournamentId.New(),
            tournamentName ?? ValidTournamentName,
            legacyBowlerId ?? ValidLegacyBowlerId,
            bowler,
            reason ?? ValidReason,
            rowCount ?? ValidRowCount,
            softwarePrizeMoney ?? ValidSoftwarePrizeMoney);

    // Correlation: one tournament per call's rows; distinct legacy ids; Bowler only when mapped; RowCount >= 2 only for duplicates.
    internal static IReadOnlyCollection<SkippedResultFacts> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var tournamentId = new TournamentId(Ulid.BogusString(faker));
        var tournamentName = faker.Random.Words(2);
        var legacyIds = UniquePool.Create(Enumerable.Range(200_000, count * 4), faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var reason = faker.PickRandom(SkippedResultReason.List.ToArray());

            return Create(
                tournamentId: tournamentId,
                tournamentName: tournamentName,
                legacyBowlerId: legacyIds.GetNext(),
                bowler: reason == SkippedResultReason.UnmappedBowler ? null : LinkedBowlerFactory.Bogus(1, faker).Single(),
                reason: reason,
                rowCount: reason == SkippedResultReason.DuplicateRows ? faker.Random.Int(2, 3) : 1,
                softwarePrizeMoney: Math.Round(faker.Random.Decimal(0, 2_000), 2));
        })];
    }

    public static IReadOnlyCollection<SkippedResultFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/TaxYearReadinessFactsFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxYearReadinessFactsFactory
{
    public const int ValidYear = 2026;
    public const bool ValidHasThreshold = true;

    // Default: a ready year, with one finished tournament and no Series or skipped rows.
    public static TaxYearReadinessFacts Create(
        int? year = null,
        bool? hasThreshold = null,
        IReadOnlyCollection<ReadinessTournamentFacts>? tournaments = null,
        IReadOnlyCollection<SeriesPayoutFacts>? series = null,
        IReadOnlyCollection<SkippedResultFacts>? skippedResults = null)
        => new()
        {
            Year = year ?? ValidYear,
            HasThreshold = hasThreshold ?? ValidHasThreshold,
            Tournaments = tournaments ?? [ReadinessTournamentFactsFactory.Create()],
            Series = series ?? [],
            SkippedResults = skippedResults ?? []
        };

    // Pattern B: children from the shared faker. Skipped rows point at one of the year's tournaments.
    internal static IReadOnlyCollection<TaxYearReadinessFacts> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var tournaments = ReadinessTournamentFactsFactory.Bogus(faker.Random.Int(1, 6), faker);
            var skippedFrom = faker.PickRandom(tournaments.ToArray());

            return Create(
                year: ValidYear + i,
                hasThreshold: faker.Random.Bool(0.8f),
                tournaments: tournaments,
                series: SeriesPayoutFactsFactory.Bogus(faker.Random.Int(0, 2), faker),
                skippedResults: [.. SkippedResultFactsFactory.Bogus(faker.Random.Int(0, 3), faker)
                    .Select(row => row with { TournamentId = skippedFrom.Id, TournamentName = skippedFrom.Name })]);
        })];
    }

    public static IReadOnlyCollection<TaxYearReadinessFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/ReadinessDetailFactory.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class ReadinessDetailFactory
{
    // Every property is optional. Callers fill the ones their check kind uses: a skipped row, a tournament date or a Series step.
    public static ReadinessDetail Create(
        int? legacyBowlerId = null,
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        PayoutStep? step = null,
        SkippedResultReason? reason = null,
        int? rowCount = null,
        DateOnly? date = null,
        decimal? amount = null)
        => new()
        {
            LegacyBowlerId = legacyBowlerId,
            BowlerId = bowlerId,
            BowlerName = bowlerName,
            Step = step,
            Reason = reason,
            RowCount = rowCount,
            Date = date,
            Amount = amount
        };

    // Correlation: each row is a skipped row (legacy id, linked bowler or not, reason, count, Software amount) or a Series
    // step (step, date). An unmapped bowler has no website bowler; a duplicate has one and more than one row.
    internal static IReadOnlyCollection<ReadinessDetail> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var ids = UniquePool.Create(Enumerable.Range(200_000, count * 4), faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            if (faker.Random.Bool())
            {
                return Create(
                    step: faker.PickRandom(PayoutStep.Placement, PayoutStep.Finale),
                    date: DateOnly.FromDateTime(faker.Date.Between(new DateTime(2026, 1, 3), new DateTime(2026, 12, 31))));
            }

            var amount = Math.Round(faker.Random.Decimal(0, 2_000), 2);
            if (faker.Random.Bool())
            {
                return Create(legacyBowlerId: ids.GetNext(), reason: SkippedResultReason.UnmappedBowler, rowCount: 1, amount: amount);
            }

            var bowler = LinkedBowlerFactory.Bogus(1, faker).Single();
            return Create(legacyBowlerId: ids.GetNext(), bowlerId: bowler.BowlerId, bowlerName: bowler.ListName,
                reason: SkippedResultReason.DuplicateRows, rowCount: faker.Random.Int(2, 3), amount: amount);
        })];
    }

    public static IReadOnlyCollection<ReadinessDetail> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/ReadinessCheckFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class ReadinessCheckFactory
{
    public static readonly ReadinessCheckKind ValidKind = ReadinessCheckKind.ResultsNotRecorded;

    public static ReadinessCheck Create(
        ReadinessCheckKind? kind = null,
        string? subjectId = null,
        string? subjectName = null,
        IReadOnlyCollection<ReadinessDetail>? details = null)
        => new()
        {
            Kind = kind ?? ValidKind,
            SubjectId = subjectId,
            SubjectName = subjectName,
            Details = details ?? []
        };

    // Correlation: the year-wide kind (NoThreshold) has no subject or details.
    internal static IReadOnlyCollection<ReadinessCheck> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var kind = faker.PickRandom(ReadinessCheckKind.List.ToArray());
            var hasSubject = kind != ReadinessCheckKind.NoThreshold;

            return Create(
                kind: kind,
                subjectId: hasSubject ? Ulid.BogusString(faker) : null,
                subjectName: hasSubject ? faker.Random.Words(2) : null,
                details: hasSubject ? ReadinessDetailFactory.Bogus(faker.Random.Int(0, 2), faker) : []);
        })];
    }

    public static IReadOnlyCollection<ReadinessCheck> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/YearlyEarningsTotalFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class YearlyEarningsTotalFactory
{
    public const decimal ValidTournamentPrizeMoney = 1_500m;
    public const decimal ValidSeriesPayouts = 750m;

    public static YearlyEarningsTotal Create(decimal? tournamentPrizeMoney = null, decimal? seriesPayouts = null)
        => new(tournamentPrizeMoney ?? ValidTournamentPrizeMoney, seriesPayouts ?? ValidSeriesPayouts);

    internal static IReadOnlyCollection<YearlyEarningsTotal> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            Math.Round(faker.Random.Decimal(0, 4_000), 2),
            faker.Random.Bool(0.3f) ? Math.Round(faker.Random.Decimal(0, 2_000), 2) : 0m))];
    }

    public static IReadOnlyCollection<YearlyEarningsTotal> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/TaxYearListingFactory.cs
```csharp
using Neba.Api.Features.TaxReporting;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxYearListingFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThresholdAmount = 2_000m;

    public static TaxYearListing Create(int? year = null, decimal? thresholdAmount = null, bool? noThreshold = null)
        => new(year ?? ValidYear, noThreshold == true ? null : thresholdAmount ?? ValidThresholdAmount);

    // Correlation: consecutive years from 2026, newest first; only 2026 has a threshold.
    internal static IReadOnlyCollection<TaxYearListing> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var newest = ValidYear + count - 1;

        return [.. Enumerable.Range(0, count).Select(i => Create(year: newest - i, noThreshold: newest - i != ValidYear))];
    }

    public static IReadOnlyCollection<TaxYearListing> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/YearlyEarningsOverviewFactory.cs
```csharp
using Neba.Api.Features.TaxReporting;

namespace Neba.TestFactory.TaxReporting;

internal static class YearlyEarningsOverviewFactory
{
    public const int ValidEarnerCount = 120;
    public const int ValidAtOrOverCount = 18;
    public const int ValidAtOrOverWithoutSsnCount = 4;
    public const int ValidLeftOutCount = 2;
    public const decimal ValidTotalEarnings = 96_450m;

    public static YearlyEarningsOverview Create(
        int? earnerCount = null, int? atOrOverCount = null, int? atOrOverWithoutSsnCount = null, int? leftOutCount = null, decimal? totalEarnings = null)
        => new(
            earnerCount ?? ValidEarnerCount,
            atOrOverCount ?? ValidAtOrOverCount,
            atOrOverWithoutSsnCount ?? ValidAtOrOverWithoutSsnCount,
            leftOutCount ?? ValidLeftOutCount,
            totalEarnings ?? ValidTotalEarnings);

    // Correlation: withoutSsn <= atOrOver <= earners - leftOut.
    internal static IReadOnlyCollection<YearlyEarningsOverview> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var earners = faker.Random.Int(0, 400);
            var leftOut = faker.Random.Int(0, Math.Min(earners, 5));
            var atOrOver = faker.Random.Int(0, earners - leftOut);
            return Create(earners, atOrOver, faker.Random.Int(0, atOrOver), leftOut, Math.Round(faker.Random.Decimal(0, 150_000), 2));
        })];
    }

    public static IReadOnlyCollection<YearlyEarningsOverview> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/YearlyEarningsRowFactory.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class YearlyEarningsRowFactory
{
    public const bool ValidIsAtOrOverThreshold = true; // the default total, 2,250, against 2,000
    public const bool ValidHasSsnOnFile = true;

    public static YearlyEarningsRow Create(
        BowlerId? bowlerId = null,
        Name? name = null,
        YearlyEarningsTotal? earnings = null,
        bool? isAtOrOverThreshold = null,
        bool? hasSsnOnFile = null,
        IReadOnlyCollection<LeftOutReason>? leftOutReasons = null)
        => new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            Earnings = earnings ?? YearlyEarningsTotalFactory.Create(),
            IsAtOrOverThreshold = isAtOrOverThreshold ?? ValidIsAtOrOverThreshold,
            HasSsnOnFile = hasSsnOnFile ?? ValidHasSsnOnFile,
            LeftOutReasons = leftOutReasons ?? []
        };

    // Correlation: IsAtOrOverThreshold follows Total against 2,000; highest total first.
    internal static IReadOnlyCollection<YearlyEarningsRow> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        LeftOutReason[][] reasonSets = [[], [], [], [], [LeftOutReason.Deceased], [LeftOutReason.OutsideUnitedStates]];

        var rows = Enumerable.Range(0, count).Select(_ =>
        {
            var earnings = YearlyEarningsTotalFactory.Bogus(1, faker).Single();

            return Create(
                bowlerId: new BowlerId(Ulid.BogusString(faker)),
                name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
                earnings: earnings,
                isAtOrOverThreshold: earnings.Total >= 2_000m,
                hasSsnOnFile: faker.Random.Bool(0.7f),
                leftOutReasons: faker.PickRandom(reasonSets));
        }).ToList();

        return [.. rows.OrderByDescending(row => row.Earnings.Total)];
    }

    public static IReadOnlyCollection<YearlyEarningsRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/TournamentEarningRowFactory.cs
```csharp
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Tournaments;

namespace Neba.TestFactory.TaxReporting;

internal static class TournamentEarningRowFactory
{
    public const string ValidTournamentName = TournamentFactory.ValidName;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);
    public const int ValidPlace = 1;
    public const decimal ValidAmount = 1_200m;

    public static TournamentEarningRow Create(
        TournamentId? tournamentId = null, string? tournamentName = null, DateOnly? endDate = null, int? place = null, decimal? amount = null)
        => new(tournamentId ?? TournamentId.New(), tournamentName ?? ValidTournamentName, endDate ?? ValidEndDate, place ?? ValidPlace, amount ?? ValidAmount);

    // Correlation: end dates ascending through 2026 (the read's order).
    internal static IReadOnlyCollection<TournamentEarningRow> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var start = new DateOnly(2026, 1, 10);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            new TournamentId(Ulid.BogusString(faker)), faker.Random.Words(2), start.AddDays(i * 14),
            faker.Random.Int(1, 40), Math.Round(faker.Random.Decimal(25, 2_500), 2)))];
    }

    public static IReadOnlyCollection<TournamentEarningRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/SeriesPayoutEarningRowFactory.cs
```csharp
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Series;

namespace Neba.TestFactory.TaxReporting;

internal static class SeriesPayoutEarningRowFactory
{
    public const string ValidSeriesName = SeriesFactory.ValidName;
    public static readonly DateOnly ValidPayoutDate = new(2026, 10, 4);
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 750m;

    public static SeriesPayoutEarningRow Create(
        SeriesId? seriesId = null, string? seriesName = null, DateOnly? payoutDate = null, int? position = null, decimal? amount = null)
        => new(seriesId ?? SeriesId.New(), seriesName ?? ValidSeriesName, payoutDate ?? ValidPayoutDate, position ?? ValidPosition, amount ?? ValidAmount);

    internal static IReadOnlyCollection<SeriesPayoutEarningRow> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new SeriesId(Ulid.BogusString(faker)), faker.Random.Words(3),
            DateOnly.FromDateTime(faker.Date.Between(new DateTime(2026, 1, 3), new DateTime(2026, 12, 31))),
            faker.Random.Int(1, 16), Math.Round(faker.Random.Decimal(50, 2_000), 2)))];
    }

    public static IReadOnlyCollection<SeriesPayoutEarningRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/BowlerYearlyEarningsFactory.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class BowlerYearlyEarningsFactory
{
    public static BowlerYearlyEarnings Create(
        BowlerId? bowlerId = null,
        Name? name = null,
        IReadOnlyCollection<TournamentEarningRow>? tournaments = null,
        IReadOnlyCollection<SeriesPayoutEarningRow>? seriesPayouts = null)
        => new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            Tournaments = tournaments ?? [TournamentEarningRowFactory.Create()],
            SeriesPayouts = seriesPayouts ?? [SeriesPayoutEarningRowFactory.Create()]
        };

    // Pattern B: each bowler draws its own rows from the shared faker.
    internal static IReadOnlyCollection<BowlerYearlyEarnings> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new BowlerId(Ulid.BogusString(faker)),
            NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
            TournamentEarningRowFactory.Bogus(faker.Random.Int(0, 5), faker),
            SeriesPayoutEarningRowFactory.Bogus(faker.Random.Int(0, 2), faker)))];
    }

    public static IReadOnlyCollection<BowlerYearlyEarnings> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/YearlyEarningsListItemDtoFactory.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class YearlyEarningsListItemDtoFactory
{
    public const decimal ValidTournamentPrizeMoney = 1_500m;
    public const decimal ValidSeriesPayouts = 750m;
    public const bool ValidIsAtOrOverThreshold = true; // 2,250 against the 2026 threshold of 2,000
    public const bool ValidHasSsnOnFile = true;

    // leftOutReasons takes the domain type; the DTO carries each reason's Name.
    public static YearlyEarningsListItemDto Create(
        BowlerId? bowlerId = null,
        Name? name = null,
        decimal? tournamentPrizeMoney = null,
        decimal? seriesPayouts = null,
        decimal? total = null,
        bool? isAtOrOverThreshold = null,
        bool? hasSsnOnFile = null,
        IReadOnlyCollection<LeftOutReason>? leftOutReasons = null)
    {
        var prizeMoney = tournamentPrizeMoney ?? ValidTournamentPrizeMoney;
        var payouts = seriesPayouts ?? ValidSeriesPayouts;

        return new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            Total = total ?? prizeMoney + payouts,
            TournamentPrizeMoney = prizeMoney,
            SeriesPayouts = payouts,
            IsAtOrOverThreshold = isAtOrOverThreshold ?? ValidIsAtOrOverThreshold,
            HasSsnOnFile = hasSsnOnFile ?? ValidHasSsnOnFile,
            LeftOutReasons = [.. (leftOutReasons ?? []).Select(reason => reason.Name)]
        };
    }

    // Correlation: Total = parts; IsAtOrOverThreshold follows Total against 2,000; highest total first.
    internal static IReadOnlyCollection<YearlyEarningsListItemDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        LeftOutReason[][] reasonSets = [[], [], [], [], [LeftOutReason.Deceased], [LeftOutReason.OutsideUnitedStates]];

        var rows = Enumerable.Range(0, count).Select(_ =>
        {
            var prizeMoney = Math.Round(faker.Random.Decimal(0, 4_000), 2);
            var payouts = faker.Random.Bool(0.3f) ? Math.Round(faker.Random.Decimal(0, 2_000), 2) : 0m;

            return Create(
                bowlerId: new BowlerId(Ulid.BogusString(faker)),
                name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
                tournamentPrizeMoney: prizeMoney,
                seriesPayouts: payouts,
                isAtOrOverThreshold: prizeMoney + payouts >= 2_000m,
                hasSsnOnFile: faker.Random.Bool(0.7f),
                leftOutReasons: faker.PickRandom(reasonSets));
        }).ToList();

        return [.. rows.OrderByDescending(row => row.Total)];
    }

    public static IReadOnlyCollection<YearlyEarningsListItemDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/TaxYearDtoFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.ListTaxYears;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxYearDtoFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThresholdAmount = 2_000m; // the seeded 2026 row; a year with no row is the special case
    public const bool ValidIsCurrent = true;

    public static TaxYearDto Create(int? year = null, decimal? thresholdAmount = null, bool? noThreshold = null, bool? isCurrent = null)
        => new()
        {
            Year = year ?? ValidYear,
            ThresholdAmount = noThreshold == true ? null : thresholdAmount ?? ValidThresholdAmount,
            IsCurrent = isCurrent ?? ValidIsCurrent
        };

    // Correlation: consecutive distinct years from 2026, newest first; only 2026 has a threshold; the newest is current.
    internal static IReadOnlyCollection<TaxYearDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var newest = ValidYear + count - 1;

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var year = newest - i;
            return Create(year: year, noThreshold: year != ValidYear, isCurrent: i == 0);
        })];
    }

    public static IReadOnlyCollection<TaxYearDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/TaxYearDetailDtoFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.GetTaxYear;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxYearDetailDtoFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThresholdAmount = 2_000m;
    public const bool ValidIsCurrent = true;
    public const int ValidEarnerCount = 120;
    public const int ValidAtOrOverCount = 18;
    public const int ValidAtOrOverWithoutSsnCount = 4;
    public const int ValidLeftOutCount = 2;
    public const decimal ValidTotalEarnings = 96_450m;

    public static TaxYearDetailDto Create(
        int? year = null,
        decimal? thresholdAmount = null,
        bool? noThreshold = null,
        bool? isCurrent = null,
        int? earnerCount = null,
        int? atOrOverCount = null,
        int? atOrOverWithoutSsnCount = null,
        int? leftOutCount = null,
        decimal? totalEarnings = null)
        => new()
        {
            Year = year ?? ValidYear,
            ThresholdAmount = noThreshold == true ? null : thresholdAmount ?? ValidThresholdAmount,
            IsCurrent = isCurrent ?? ValidIsCurrent,
            EarnerCount = earnerCount ?? ValidEarnerCount,
            AtOrOverCount = atOrOverCount ?? ValidAtOrOverCount,
            AtOrOverWithoutSsnCount = atOrOverWithoutSsnCount ?? ValidAtOrOverWithoutSsnCount,
            LeftOutCount = leftOutCount ?? ValidLeftOutCount,
            TotalEarnings = totalEarnings ?? ValidTotalEarnings
        };

    // Correlation: withoutSsn <= atOrOver <= earners - leftOut; leftOut <= earners.
    internal static IReadOnlyCollection<TaxYearDetailDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var earners = faker.Random.Int(0, 400);
            var leftOut = faker.Random.Int(0, Math.Min(earners, 5));
            var atOrOver = faker.Random.Int(0, earners - leftOut);

            return Create(
                year: ValidYear + i,
                isCurrent: i == 0,
                earnerCount: earners,
                atOrOverCount: atOrOver,
                atOrOverWithoutSsnCount: faker.Random.Int(0, atOrOver),
                leftOutCount: leftOut,
                totalEarnings: Math.Round(faker.Random.Decimal(0, 150_000), 2));
        })];
    }

    public static IReadOnlyCollection<TaxYearDetailDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/YearlyEarningsCountsDtoFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

namespace Neba.TestFactory.TaxReporting;

internal static class YearlyEarningsCountsDtoFactory
{
    public const int ValidYear = 2026;
    public const int ValidEarnerCount = 120;
    public const int ValidAtOrOverCount = 18;
    public const int ValidAtOrOverWithoutSsnCount = 4;
    public const int ValidLeftOutCount = 2;

    public static YearlyEarningsCountsDto Create(
        int? year = null, int? earnerCount = null, int? atOrOverCount = null, int? atOrOverWithoutSsnCount = null, int? leftOutCount = null)
        => new()
        {
            Year = year ?? ValidYear,
            EarnerCount = earnerCount ?? ValidEarnerCount,
            AtOrOverCount = atOrOverCount ?? ValidAtOrOverCount,
            AtOrOverWithoutSsnCount = atOrOverWithoutSsnCount ?? ValidAtOrOverWithoutSsnCount,
            LeftOutCount = leftOutCount ?? ValidLeftOutCount
        };

    // Correlation: withoutSsn <= atOrOver <= earners - leftOut; consecutive years.
    internal static IReadOnlyCollection<YearlyEarningsCountsDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var earners = faker.Random.Int(0, 400);
            var leftOut = faker.Random.Int(0, Math.Min(earners, 5));
            var atOrOver = faker.Random.Int(0, earners - leftOut);
            return Create(ValidYear + i, earners, atOrOver, faker.Random.Int(0, atOrOver), leftOut);
        })];
    }

    public static IReadOnlyCollection<YearlyEarningsCountsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/TournamentEarningDtoFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Tournaments;

namespace Neba.TestFactory.TaxReporting;

internal static class TournamentEarningDtoFactory
{
    public const string ValidTournamentName = TournamentFactory.ValidName;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);
    public const int ValidPlace = 1;
    public const decimal ValidAmount = 1_200m;

    public static TournamentEarningDto Create(
        TournamentId? tournamentId = null, string? tournamentName = null, DateOnly? endDate = null, int? place = null, decimal? amount = null)
        => new()
        {
            TournamentId = tournamentId ?? TournamentId.New(),
            TournamentName = tournamentName ?? ValidTournamentName,
            EndDate = endDate ?? ValidEndDate,
            Place = place ?? ValidPlace,
            Amount = amount ?? ValidAmount
        };

    // Correlation: end dates ascending through 2026, like the read's order.
    internal static IReadOnlyCollection<TournamentEarningDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var start = new DateOnly(2026, 1, 10);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            tournamentId: new TournamentId(Ulid.BogusString(faker)),
            tournamentName: faker.Random.Words(2),
            endDate: start.AddDays(i * 14),
            place: faker.Random.Int(1, 40),
            amount: Math.Round(faker.Random.Decimal(25, 2_500), 2)))];
    }

    public static IReadOnlyCollection<TournamentEarningDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/SeriesPayoutEarningDtoFactory.cs
```csharp
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.TestFactory.Series;

namespace Neba.TestFactory.TaxReporting;

internal static class SeriesPayoutEarningDtoFactory
{
    public const string ValidSeriesName = SeriesFactory.ValidName;
    public static readonly DateOnly ValidPayoutDate = new(2026, 10, 4);
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 750m;

    public static SeriesPayoutEarningDto Create(
        SeriesId? seriesId = null, string? seriesName = null, DateOnly? payoutDate = null, int? position = null, decimal? amount = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            SeriesName = seriesName ?? ValidSeriesName,
            PayoutDate = payoutDate ?? ValidPayoutDate,
            Position = position ?? ValidPosition,
            Amount = amount ?? ValidAmount
        };

    internal static IReadOnlyCollection<SeriesPayoutEarningDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            seriesId: new SeriesId(Ulid.BogusString(faker)),
            seriesName: faker.Random.Words(3),
            payoutDate: DateOnly.FromDateTime(faker.Date.Between(new DateTime(2026, 1, 3), new DateTime(2026, 12, 31))),
            position: faker.Random.Int(1, 16),
            amount: Math.Round(faker.Random.Decimal(50, 2_000), 2)))];
    }

    public static IReadOnlyCollection<SeriesPayoutEarningDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/BowlerYearlyEarningsDtoFactory.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class BowlerYearlyEarningsDtoFactory
{
    public const int ValidYear = 2026;

    public static BowlerYearlyEarningsDto Create(
        BowlerId? bowlerId = null,
        Name? name = null,
        int? year = null,
        IReadOnlyCollection<TournamentEarningDto>? tournaments = null,
        IReadOnlyCollection<SeriesPayoutEarningDto>? seriesPayouts = null)
        => new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            Year = year ?? ValidYear,
            Tournaments = tournaments ?? [TournamentEarningDtoFactory.Create()],
            SeriesPayouts = seriesPayouts ?? [SeriesPayoutEarningDtoFactory.Create()]
        };

    // Pattern B: children from the shared faker.
    internal static IReadOnlyCollection<BowlerYearlyEarningsDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
            tournaments: TournamentEarningDtoFactory.Bogus(faker.Random.Int(0, 5), faker),
            seriesPayouts: SeriesPayoutEarningDtoFactory.Bogus(faker.Random.Int(0, 2), faker)))];
    }

    public static IReadOnlyCollection<BowlerYearlyEarningsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/ReadinessDetailDtoFactory.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class ReadinessDetailDtoFactory
{
    // step and reason take the domain types; the DTO carries their string forms.
    public static ReadinessDetailDto Create(
        int? legacyBowlerId = null,
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        PayoutStep? step = null,
        SkippedResultReason? reason = null,
        int? rowCount = null,
        DateOnly? date = null,
        decimal? amount = null)
        => new()
        {
            LegacyBowlerId = legacyBowlerId,
            BowlerId = bowlerId,
            BowlerName = bowlerName,
            Step = step?.ToString(),
            Reason = reason?.Name,
            RowCount = rowCount,
            Date = date,
            Amount = amount
        };

    // Correlation: a skipped row (legacy id, linked bowler or not, reason, count, Software amount) or a Series step (step, date).
    internal static IReadOnlyCollection<ReadinessDetailDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var ids = UniquePool.Create(Enumerable.Range(200_000, count * 4), faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            if (faker.Random.Bool())
            {
                return Create(
                    step: faker.PickRandom(PayoutStep.Placement, PayoutStep.Finale),
                    date: DateOnly.FromDateTime(faker.Date.Between(new DateTime(2026, 1, 3), new DateTime(2026, 12, 31))));
            }

            var reason = faker.PickRandom(SkippedResultReason.List.ToArray());
            var linked = reason != SkippedResultReason.UnmappedBowler;

            return Create(
                legacyBowlerId: ids.GetNext(),
                bowlerId: linked ? new BowlerId(Ulid.BogusString(faker)) : null,
                bowlerName: linked ? faker.Name.LastName() + ", " + faker.Name.FirstName() : null,
                reason: reason,
                rowCount: reason == SkippedResultReason.DuplicateRows ? faker.Random.Int(2, 3) : 1,
                amount: Math.Round(faker.Random.Decimal(0, 2_000), 2));
        })];
    }

    public static IReadOnlyCollection<ReadinessDetailDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/ReadinessCheckDtoFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

namespace Neba.TestFactory.TaxReporting;

internal static class ReadinessCheckDtoFactory
{
    public static readonly ReadinessCheckKind ValidKind = ReadinessCheckKind.ResultsNotRecorded;

    // kind takes the domain type; Kind, IsWarning and Message come from it, as the handler maps them.
    public static ReadinessCheckDto Create(
        ReadinessCheckKind? kind = null,
        string? subjectId = null,
        string? subjectName = null,
        IReadOnlyCollection<ReadinessDetailDto>? details = null)
    {
        var resolved = kind ?? ValidKind;

        return new()
        {
            Kind = resolved.Name,
            IsWarning = resolved.IsWarning,
            Message = resolved.Message,
            SubjectId = subjectId,
            SubjectName = subjectName,
            Details = details ?? []
        };
    }

    // Correlation: the year-wide kind (NoThreshold) has no subject or details.
    internal static IReadOnlyCollection<ReadinessCheckDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var kind = faker.PickRandom(ReadinessCheckKind.List.ToArray());
            var hasSubject = kind != ReadinessCheckKind.NoThreshold;

            return Create(
                kind: kind,
                subjectId: hasSubject ? Ulid.BogusString(faker) : null,
                subjectName: hasSubject ? faker.Random.Words(2) : null,
                details: hasSubject ? ReadinessDetailDtoFactory.Bogus(faker.Random.Int(0, 2), faker) : []);
        })];
    }

    public static IReadOnlyCollection<ReadinessCheckDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/TaxYearReadinessDtoFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxYearReadinessDtoFactory
{
    public const int ValidYear = 2026;

    // IsReady derives from the checks unless passed: ready when every check is a warning.
    public static TaxYearReadinessDto Create(
        int? year = null, bool? isReady = null, IReadOnlyCollection<ReadinessCheckDto>? checks = null)
    {
        IReadOnlyCollection<ReadinessCheckDto> allChecks = checks ?? [];

        return new()
        {
            Year = year ?? ValidYear,
            IsReady = isReady ?? allChecks.All(check => check.IsWarning),
            Checks = allChecks
        };
    }

    // Correlation: distinct years; IsReady follows the checks.
    internal static IReadOnlyCollection<TaxYearReadinessDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
            Create(year: ValidYear + i, checks: ReadinessCheckDtoFactory.Bogus(faker.Random.Int(0, 4), faker)))];
    }

    public static IReadOnlyCollection<TaxYearReadinessDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/GetTaxYearQueryFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.GetTaxYear;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxYearQueryFactory
{
    public const int ValidYear = 2026;

    public static GetTaxYearQuery Create(int? year = null)
        => new() { Year = year ?? ValidYear };
}
```

##### tests/Neba.TestFactory/TaxReporting/GetTaxYearRequestFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.GetTaxYear;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxYearRequestFactory
{
    public static GetTaxYearRequest Create(int? year = null)
        => new() { Year = year ?? GetTaxYearQueryFactory.ValidYear };
}
```

##### tests/Neba.TestFactory/TaxReporting/GetYearlyEarningsCountsQueryFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

namespace Neba.TestFactory.TaxReporting;

internal static class GetYearlyEarningsCountsQueryFactory
{
    public const int ValidYear = 2026;

    public static GetYearlyEarningsCountsQuery Create(int? year = null)
        => new() { Year = year ?? ValidYear };
}
```

##### tests/Neba.TestFactory/TaxReporting/GetYearlyEarningsCountsRequestFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

namespace Neba.TestFactory.TaxReporting;

internal static class GetYearlyEarningsCountsRequestFactory
{
    public static GetYearlyEarningsCountsRequest Create(int? year = null)
        => new() { Year = year ?? GetYearlyEarningsCountsQueryFactory.ValidYear };
}
```

##### tests/Neba.TestFactory/TaxReporting/GetTaxYearReadinessQueryFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxYearReadinessQueryFactory
{
    public const int ValidYear = 2026;

    public static GetTaxYearReadinessQuery Create(int? year = null)
        => new() { Year = year ?? ValidYear };
}
```

##### tests/Neba.TestFactory/TaxReporting/GetTaxYearReadinessRequestFactory.cs
```csharp
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

namespace Neba.TestFactory.TaxReporting;

internal static class GetTaxYearReadinessRequestFactory
{
    public static GetTaxYearReadinessRequest Create(int? year = null)
        => new() { Year = year ?? GetTaxYearReadinessQueryFactory.ValidYear };
}
```

##### tests/Neba.TestFactory/TaxReporting/ListYearlyEarningsQueryFactory.cs
```csharp
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;

namespace Neba.TestFactory.TaxReporting;

internal static class ListYearlyEarningsQueryFactory
{
    public const int ValidYear = 2026;
    public const int ValidPage = 1;
    public const int ValidPageSize = 25;

    public static ListYearlyEarningsQuery Create(int? year = null, YearlyEarningsFilter? filter = null, int? page = null, int? pageSize = null)
        => new()
        {
            Year = year ?? ValidYear,
            Filter = filter ?? YearlyEarningsFilter.All,
            Page = page ?? ValidPage,
            PageSize = pageSize ?? ValidPageSize
        };
}
```

##### tests/Neba.TestFactory/TaxReporting/ListYearlyEarningsRequestFactory.cs
```csharp
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;

namespace Neba.TestFactory.TaxReporting;

internal static class ListYearlyEarningsRequestFactory
{
    // Filter is the domain type here and its Name on the request; tests set request.Filter to a raw string for bad input.
    public static ListYearlyEarningsRequest Create(int? year = null, YearlyEarningsFilter? filter = null, int? page = null, int? pageSize = null)
        => new()
        {
            Year = year ?? ListYearlyEarningsQueryFactory.ValidYear,
            Filter = (filter ?? YearlyEarningsFilter.All).Name,
            Page = page ?? ListYearlyEarningsQueryFactory.ValidPage,
            PageSize = pageSize ?? ListYearlyEarningsQueryFactory.ValidPageSize
        };
}
```

##### tests/Neba.TestFactory/TaxReporting/GetBowlerYearlyEarningsQueryFactory.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

namespace Neba.TestFactory.TaxReporting;

internal static class GetBowlerYearlyEarningsQueryFactory
{
    public const int ValidYear = 2026;

    public static GetBowlerYearlyEarningsQuery Create(int? year = null, BowlerId? bowlerId = null)
        => new() { Year = year ?? ValidYear, BowlerId = bowlerId ?? BowlerId.New() };
}
```

##### tests/Neba.TestFactory/TaxReporting/GetBowlerYearlyEarningsRequestFactory.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

namespace Neba.TestFactory.TaxReporting;

internal static class GetBowlerYearlyEarningsRequestFactory
{
    // bowlerId takes the typed id; the request carries its string form.
    public static GetBowlerYearlyEarningsRequest Create(int? year = null, BowlerId? bowlerId = null)
        => new()
        {
            Year = year ?? GetBowlerYearlyEarningsQueryFactory.ValidYear,
            BowlerId = (bowlerId ?? BowlerId.New()).Value.ToString()
        };
}
```

`ListTaxYearsQuery` takes no input and gets no factory; tests write `new ListTaxYearsQuery()`.

#### Fixture edits

##### tests/Neba.TestFactory/Infrastructure/AppDbContextFixture.cs (edit)
Add `using Neba.Api.Database.Configurations;`. Then:
```csharp
            TablesToIgnore =
            [
                new Table(AppDbContext.DefaultSchema, AppDbContext.MigrationsHistoryTableName),
                // Seeded by AddTaxReportingEarnings (HasData). Tests read 2025/2026 and never write it; "no threshold" uses 2024.
                new Table(AppDbContext.DefaultSchema, ReportingThresholdConfiguration.TableName)
            ]
```

#### Full test code

##### tests/Neba.Api.Tests/Features/TaxReporting/Domain/TaxYearTests.cs
```csharp
using System.Globalization;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxYearTests
{
    [Fact(DisplayName = "Window should run from January 1 up to, but not including, January 1 of the next year")]
    public void Window_ShouldBeTheHalfOpenCalendarYear()
    {
        // Arrange
        const int year = 2026;

        // Act
        var (start, end) = TaxYear.Window(year);

        // Assert
        start.ShouldBe(new DateOnly(2026, 1, 1));
        end.ShouldBe(new DateOnly(2027, 1, 1));
    }

    [Theory(DisplayName = "Containing should give the calendar year in Eastern time, not UTC")]
    [InlineData("2027-01-01T04:59:59Z", 2026, TestDisplayName = "11:59:59 PM Eastern on New Year's Eve is still 2026")]
    [InlineData("2027-01-01T05:00:00Z", 2027, TestDisplayName = "Midnight Eastern starts 2027")]
    [InlineData("2026-01-01T04:59:59Z", 2025, TestDisplayName = "The same edge a year earlier")]
    [InlineData("2026-12-31T23:30:00-05:00", 2026, TestDisplayName = "An Eastern offset is read as the same instant")]
    [InlineData("2026-07-04T03:59:59Z", 2026, TestDisplayName = "Summer time does not move the year")]
    public void Containing_ShouldReturnTheEasternYear(string instant, int expected)
    {
        // Arrange
        var at = DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

        // Act
        var year = TaxYear.Containing(at);

        // Assert
        year.ShouldBe(expected);
    }
}
```

##### tests/Neba.Api.Tests/Features/TaxReporting/Domain/SeriesPayoutSettlementTests.cs
```csharp
using System.Globalization;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class SeriesPayoutSettlementTests
{
    private static DateOnly? Date(string? value)
        => value is null ? null : DateOnly.Parse(value, CultureInfo.InvariantCulture);

    [Theory(DisplayName = "Check should date each Series step and name the check it fails in that year")]
    // placementEnd (null = no Placement stage), cancelled, placementOfficial, stale, finaleDate, finaleOfficial, latestStageEnd, year, expectedKind, expectedStep
    [InlineData("2026-10-04", false, true, false, null, false, "2026-10-04", 2026, null, null, TestDisplayName = "Official Placement, no Finale: settled")]
    [InlineData("2026-10-04", false, false, false, null, false, "2026-10-04", 2026, "seriesPayoutNotSettled", "Placement", TestDisplayName = "Placement not Official: not settled")]
    [InlineData("2026-10-04", false, true, true, null, false, "2026-10-04", 2026, "seriesPlacementStale", "Placement", TestDisplayName = "Official but stale Placement: a warning")]
    [InlineData("2026-12-13", false, true, false, "2027-01-09", false, "2026-12-13", 2026, null, null, TestDisplayName = "December Placement settled; the January Finale is not 2026's")]
    [InlineData("2026-12-13", false, true, false, "2027-01-09", false, "2026-12-13", 2027, "seriesPayoutNotSettled", "Finale", TestDisplayName = "January Finale not Official fails in 2027")]
    [InlineData("2026-12-13", false, true, false, "2027-01-09", true, "2026-12-13", 2027, null, null, TestDisplayName = "January Finale Official settles 2027")]
    [InlineData(null, false, false, false, "2027-01-09", false, "2026-12-13", 2027, "seriesWithoutPlacement", null, TestDisplayName = "No Placement Round fails in the Finale's year")]
    [InlineData(null, false, false, false, "2027-01-09", false, "2026-12-13", 2026, null, null, TestDisplayName = "No Placement Round does not fail in the last stage's year when there is a Finale")]
    [InlineData("2026-11-08", true, false, false, null, false, "2026-11-08", 2026, "seriesWithoutPlacement", null, TestDisplayName = "Cancelled Placement, no Finale: fails in the latest stage's year")]
    public void Check_ShouldDateAndSettleEachStep(
        string? placementEnd, bool cancelled, bool placementOfficial, bool stale,
        string? finaleDate, bool finaleOfficial, string? latestStageEnd, int year, string? expectedKind, string? expectedStep)
    {
        // Arrange
        var series = SeriesPayoutFactsFactory.Create(
            hasPlacementStage: placementEnd is not null,
            placementTournamentEndDate: Date(placementEnd),
            placementTournamentCancelled: cancelled,
            placementOfficial: placementOfficial,
            placementStale: stale,
            finaleDate: Date(finaleDate),
            finaleOfficial: finaleOfficial,
            latestStageEndDate: Date(latestStageEnd));

        // Act
        var checks = SeriesPayoutSettlement.Check(series, year);

        // Assert
        if (expectedKind is null)
        {
            checks.ShouldBeEmpty();
            return;
        }

        var check = checks.ShouldHaveSingleItem();
        check.Kind.ShouldBe(ReadinessCheckKind.FromName(expectedKind));
        check.SubjectId.ShouldBe(series.SeriesId.Value.ToString());
        check.SubjectName.ShouldBe(series.SeriesName);
        check.Details.ShouldHaveSingleItem().Step?.ToString().ShouldBe(expectedStep);
    }

    [Fact(DisplayName = "Check should still require the Placement Round to settle when no prize fund is entered")]
    public void Check_ShouldRequirePlacement_WhenNoPrizeFund()
    {
        // Arrange
        var series = SeriesPayoutFactsFactory.Create(placementOfficial: false, prizeFundPositions: []);

        // Act
        var checks = SeriesPayoutSettlement.Check(series, 2026);

        // Assert
        checks.ShouldHaveSingleItem().Kind.ShouldBe(ReadinessCheckKind.SeriesPayoutNotSettled);
    }

    [Fact(DisplayName = "PayoutDate should use the Finale date for positions the Finale settles and the Placement end date for the rest, as SettledBy says")]
    public void PayoutDate_ShouldFollowSettledBy()
    {
        // Arrange
        var placementEnd = new DateOnly(2026, 12, 13);
        var finale = new DateOnly(2027, 1, 9);
        var series = SeriesPayoutFactsFactory.Create(
            placementTournamentEndDate: placementEnd, finalistCount: 4, finaleDate: finale, prizeFundPositions: [1, 2, 3, 4, 5, 6, 7, 8]);

        // Act
        var dates = series.PrizeFundPositions.ToDictionary(p => p, p => SeriesPayoutSettlement.PayoutDate(series, p));

        // Assert
        foreach (var (position, date) in dates)
        {
            var expected = SeriesPayoutRules.SettledBy(position, 4) == PayoutStep.Finale ? finale : placementEnd;
            date.ShouldBe(expected);
            SeriesPayoutSettlement.StepFor(series, position).ShouldBe(SeriesPayoutRules.SettledBy(position, 4));
        }
    }

    [Theory(DisplayName = "PayoutDate should fall back to the Finale date, else the latest stage end date, when the Placement Round is missing or cancelled")]
    [InlineData(false, "2027-01-09", "2027-01-09", TestDisplayName = "No Placement stage, with a Finale")]
    [InlineData(true, null, "2026-11-08", TestDisplayName = "Cancelled Placement, no Finale")]
    public void PayoutDate_ShouldFallBack_WhenPlacementUnusable(bool cancelled, string? finaleDate, string expected)
    {
        // Arrange
        var series = SeriesPayoutFactsFactory.Create(
            hasPlacementStage: cancelled,
            placementTournamentEndDate: new DateOnly(2026, 11, 8),
            placementTournamentCancelled: cancelled,
            finaleDate: Date(finaleDate),
            latestStageEndDate: new DateOnly(2026, 11, 8));

        // Act
        var date = SeriesPayoutSettlement.PayoutDate(series, position: 6);

        // Assert
        date.ShouldBe(Date(expected));
    }
}
```

##### tests/Neba.Api.Tests/Features/Tournaments/Domain/TournamentSkippedResultsTests.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentSkippedResultsTests
{
    [Fact(DisplayName = "ReplaceSkippedResults should add a row for each definition")]
    public void ReplaceSkippedResults_ShouldAddRows_WhenNoneStored()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);
        var definitions = SkippedResultDefinitionFactory.Bogus(3);

        // Act
        var result = tournament.ReplaceSkippedResults(definitions);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.SkippedResults.Select(s => s.LegacyBowlerId)
            .ShouldBe(definitions.Select(d => d.LegacyBowlerId), ignoreOrder: true);
    }

    [Fact(DisplayName = "ReplaceSkippedResults should update a stored row in place when its legacy bowler id is skipped again")]
    public void ReplaceSkippedResults_ShouldUpdateInPlace_WhenLegacyIdMatches()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);
        tournament.ReplaceSkippedResults([SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001, softwarePrizeMoney: 100m)]);
        var original = tournament.SkippedResults.Single();

        // Act
        tournament.ReplaceSkippedResults(
        [
            SkippedResultDefinitionFactory.Create(
                legacyBowlerId: 200_001, bowlerId: BowlerId.New(), reason: SkippedResultReason.DuplicateRows, rowCount: 2, softwarePrizeMoney: 400m)
        ]);

        // Assert - the same instance, so EF updates the row instead of deleting and re-adding the same key.
        var row = tournament.SkippedResults.ShouldHaveSingleItem();
        row.ShouldBeSameAs(original);
        row.Reason.ShouldBe(SkippedResultReason.DuplicateRows);
        row.RowCount.ShouldBe(2);
        row.SoftwarePrizeMoney.ShouldBe(400m);
    }

    [Fact(DisplayName = "ReplaceSkippedResults should remove a stored row whose legacy bowler id is no longer skipped")]
    public void ReplaceSkippedResults_ShouldRemoveRow_WhenNoLongerSkipped()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);
        tournament.ReplaceSkippedResults(
        [
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001),
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_002)
        ]);

        // Act
        tournament.ReplaceSkippedResults([SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_002)]);

        // Assert
        tournament.SkippedResults.ShouldHaveSingleItem().LegacyBowlerId.ShouldBe(200_002);
    }

    [Fact(DisplayName = "ReplaceSkippedResults should clear every row when given an empty list")]
    public void ReplaceSkippedResults_ShouldClear_WhenEmpty()
    {
        // Arrange
        var tournament = TournamentFactory.Create(
            status: TournamentStatus.Completed, skippedResults: SkippedResultDefinitionFactory.Bogus(2));

        // Act
        var result = tournament.ReplaceSkippedResults([]);

        // Assert
        result.IsError.ShouldBeFalse();
        tournament.SkippedResults.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ReplaceSkippedResults should remove the stored result of a skipped bowler who maps to a website bowler, and keep the others")]
    public void ReplaceSkippedResults_ShouldRemoveResult_WhenSkippedBowlerIsMapped()
    {
        // Arrange
        var skippedBowler = BowlerId.New();
        var keptBowler = BowlerId.New();
        var tournament = TournamentFactory.Create(
            status: TournamentStatus.Completed,
            results:
            [
                TournamentResultFactory.Create(bowlerId: skippedBowler, place: 1),
                TournamentResultFactory.Create(bowlerId: keptBowler, place: 2)
            ]);

        // Act
        tournament.ReplaceSkippedResults(
            [SkippedResultDefinitionFactory.Create(bowlerId: skippedBowler, reason: SkippedResultReason.DuplicateRows, rowCount: 2)]);

        // Assert
        tournament.Results.ShouldHaveSingleItem().BowlerId.ShouldBe(keptBowler);
    }

    [Fact(DisplayName = "ReplaceSkippedResults should leave every result when the skipped row has no website bowler")]
    public void ReplaceSkippedResults_ShouldKeepResults_WhenBowlerIdIsNull()
    {
        // Arrange
        var tournament = TournamentFactory.Create(
            status: TournamentStatus.Completed,
            results: [TournamentResultFactory.Create(place: 1), TournamentResultFactory.Create(place: 2)]);

        // Act
        tournament.ReplaceSkippedResults([SkippedResultDefinitionFactory.Create(bowlerId: null)]);

        // Assert
        tournament.Results.Count.ShouldBe(2);
        tournament.SkippedResults.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "ReplaceSkippedResults should pass through the child's error and change nothing when any row is invalid")]
    public void ReplaceSkippedResults_ShouldChangeNothing_WhenAnyDefinitionInvalid()
    {
        // Arrange
        var bowler = BowlerId.New();
        var tournament = TournamentFactory.Create(
            status: TournamentStatus.Completed,
            results: [TournamentResultFactory.Create(bowlerId: bowler)],
            skippedResults: [SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001)]);

        // Act
        var result = tournament.ReplaceSkippedResults(
        [
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_002, bowlerId: bowler, reason: SkippedResultReason.DuplicateRows, rowCount: 2),
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_003, rowCount: 0)
        ]);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("SkippedTournamentResult.RowCount.Invalid");
        tournament.SkippedResults.ShouldHaveSingleItem().LegacyBowlerId.ShouldBe(200_001);
        tournament.Results.ShouldHaveSingleItem().BowlerId.ShouldBe(bowler);
    }

    [Fact(DisplayName = "ReplaceSkippedResults should refuse two rows for the same legacy bowler")]
    public void ReplaceSkippedResults_ShouldReturnDuplicated_WhenLegacyIdRepeats()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);

        // Act
        var result = tournament.ReplaceSkippedResults(
        [
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001),
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001, reason: SkippedResultReason.CannotBePlaced)
        ]);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.SkippedResult.Duplicated");
        tournament.SkippedResults.ShouldBeEmpty();
    }

    [Theory(DisplayName = "ReplaceSkippedResults should return Tournament.NotFinalized for a Scheduled or Cancelled tournament")]
    [InlineData("Scheduled")]
    [InlineData("Cancelled")]
    public void ReplaceSkippedResults_ShouldReturnNotFinalized_WhenNotFinalized(string statusName)
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.FromName(statusName));

        // Act
        var result = tournament.ReplaceSkippedResults([SkippedResultDefinitionFactory.Create()]);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.NotFinalized");
        tournament.SkippedResults.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SkippedResults should support Add, as EF's collection fixup requires")]
    public void SkippedResults_ShouldSupportAdd_ForEfFixup()
    {
        // Arrange
        var tournament = TournamentFactory.Create();
        var mutable = (ICollection<SkippedTournamentResult>)tournament.SkippedResults;

        // Act & Assert - a fixed-size array throws NotSupportedException here instead
        Should.NotThrow(() => mutable.Add(SkippedTournamentResultFactory.Create()));
    }
}
```

##### tests/Neba.Api.Tests/Legacy/Tournaments/Complete/SyncTournamentResultsJobTests.cs (edits to the existing class)

The class is 991 lines; only its new and changed members are shown. Add `using Microsoft.Extensions.Time.Testing;`.

Replace `CreateJob` and `ReloadTournamentAsync`, and add the clock and the notifier helper. `timeProvider` comes just before `logger`, matching the production constructor:
```csharp
    private static readonly DateTimeOffset SyncNow = new(2026, 11, 2, 15, 0, 0, TimeSpan.Zero);

    private SyncTournamentResultsJob CreateJob(
        Mock<IManualInterventionNotifier>? manualInterventionNotifier = null,
        FakeLogger<SyncTournamentResultsJob>? logger = null,
        IDomainEventPublisher? publisher = null,
        AppDbContext? db = null,
        TimeProvider? timeProvider = null) =>
        new(
            db ?? _dbContext,
            _legacyConnection,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            publisher ?? CreatePublisher(),
            (manualInterventionNotifier ?? new Mock<IManualInterventionNotifier>(MockBehavior.Strict)).Object,
            timeProvider ?? new FakeTimeProvider(SyncNow),
            logger ?? new FakeLogger<SyncTournamentResultsJob>());

    private Task<Tournament> ReloadTournamentAsync(int legacyTournamentId, CancellationToken ct) =>
        _dbContext.Tournaments
            .Include(t => t.Results)
            .Include(t => t.SkippedResults)
            .SingleAsync(t => t.LegacyId == legacyTournamentId, ct);

    // For syncs that post an unmapped or duplicate-row alert; the alert content has its own tests.
    private static Mock<IManualInterventionNotifier> AcceptingNotifier()
    {
        var notifier = new Mock<IManualInterventionNotifier>(MockBehavior.Strict);
        notifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return notifier;
    }
```

Replace the existing `SyncAsync_ShouldPublishNothing_WhenSaveChangesThrows` with:
```csharp
    [Fact(DisplayName = "SyncAsync should publish nothing, and save neither skipped rows nor ResultsRecordedAt, when SaveChangesAsync throws")]
    public async Task SyncAsync_ShouldPublishNothing_WhenSaveChangesThrows()
    {
        // Arrange - the unmapped row gives the save a skipped row to write; alerts go out after the save, so the
        // strict notifier needs no setup.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);
        var unmappedStatsId = await InsertStatsAsync(999, 42);
        await InsertResultsStatsAsync(unmappedStatsId, place: 2, payout: 300m, points: 90);

        var saveInterceptor = new FailOnNthSaveInterceptor();
        saveInterceptor.FailOnCall(1, new InvalidOperationException("boom"));
        await using var failingDb = fixture.CreateDbContext(saveInterceptor);
        var publisher = new Mock<IDomainEventPublisher>(MockBehavior.Strict);
        var job = CreateJob(publisher: publisher.Object, db: failingDb);

        // Act
        await Should.ThrowAsync<InvalidOperationException>(() => job.SyncAsync(42, ct));

        // Assert - one save: neither the skipped row nor the timestamp reached the database.
        publisher.VerifyNoOtherCalls();
        var saved = await ReloadTournamentAsync(42, ct);
        saved.SkippedResults.ShouldBeEmpty();
        saved.ResultsRecordedAt.ShouldBeNull();
        saved.Results.ShouldBeEmpty();
    }
```

Add these tests:
```csharp
    [Fact(DisplayName = "SyncAsync should set ResultsRecordedAt to the clock's time and overwrite it on a later sync")]
    public async Task SyncAsync_ShouldSetAndOverwriteResultsRecordedAt()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);
        var clock = new FakeTimeProvider(SyncNow);
        var job = CreateJob(timeProvider: clock);

        // Act
        await job.SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        var first = (await ReloadTournamentAsync(42, ct)).ResultsRecordedAt;
        _dbContext.ChangeTracker.Clear();
        clock.Advance(TimeSpan.FromDays(3));
        await job.SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        var second = (await ReloadTournamentAsync(42, ct)).ResultsRecordedAt;

        // Assert
        first.ShouldBe(SyncNow);
        second.ShouldBe(SyncNow.AddDays(3));
    }

    [Fact(DisplayName = "SyncAsync should store an unmapped bowler as a skipped row with the Software's prize money")]
    public async Task SyncAsync_ShouldStoreSkippedRow_WhenBowlerUnmapped()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var statsId = await InsertStatsAsync(999, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);

        // Act
        await CreateJob(manualInterventionNotifier: AcceptingNotifier()).SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var skipped = (await ReloadTournamentAsync(42, ct)).SkippedResults.ShouldHaveSingleItem();
        skipped.LegacyBowlerId.ShouldBe(999);
        skipped.Reason.ShouldBe(SkippedResultReason.UnmappedBowler);
        skipped.RowCount.ShouldBe(1);
        skipped.SoftwarePrizeMoney.ShouldBe(500m);
        skipped.ErrorCode.ShouldBeNull();
    }

    [Fact(DisplayName = "SyncAsync should store a bowler with more than one result row as one skipped row with the summed money and the row count")]
    public async Task SyncAsync_ShouldStoreSummedSkippedRow_WhenBowlerHasDuplicateRows()
    {
        // Arrange - the test schema's Payout is numeric(18,0), so whole dollars only.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var firstStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(firstStatsId, place: 1, payout: 500m, points: 100);
        var secondStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(secondStatsId, place: 2, payout: 300m, points: 90);

        // Act
        await CreateJob(manualInterventionNotifier: AcceptingNotifier()).SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var skipped = (await ReloadTournamentAsync(42, ct)).SkippedResults.ShouldHaveSingleItem();
        skipped.LegacyBowlerId.ShouldBe(100);
        skipped.Reason.ShouldBe(SkippedResultReason.DuplicateRows);
        skipped.RowCount.ShouldBe(2);
        skipped.SoftwarePrizeMoney.ShouldBe(800m);
    }

    [Fact(DisplayName = "SyncAsync should store a bowler who cannot be placed as a skipped row")]
    public async Task SyncAsync_ShouldStoreSkippedRow_WhenBowlerCannotBePlaced()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: null, payout: 0m, points: 50); // no qualifying row

        // Act
        await CreateJob().SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var skipped = (await ReloadTournamentAsync(42, ct)).SkippedResults.ShouldHaveSingleItem();
        skipped.LegacyBowlerId.ShouldBe(100);
        skipped.Reason.ShouldBe(SkippedResultReason.CannotBePlaced);
        skipped.RowCount.ShouldBe(1);
        skipped.SoftwarePrizeMoney.ShouldBe(0m);
    }

    [Fact(DisplayName = "SyncAsync should store a rejected row with the error code and never the description")]
    public async Task SyncAsync_ShouldStoreErrorCode_WhenResultRejected()
    {
        // Arrange - negative points fail TournamentResult validation.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var statsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 200m, points: -5);

        // Act
        await CreateJob().SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.Results.ShouldBeEmpty();
        var skipped = tournament.SkippedResults.ShouldHaveSingleItem();
        skipped.Reason.ShouldBe(SkippedResultReason.Rejected);
        skipped.ErrorCode.ShouldBe("TournamentResult.Points.Invalid");
        skipped.SoftwarePrizeMoney.ShouldBe(200m);
    }

    [Fact(DisplayName = "SyncAsync should drop a skipped row on a re-sync once the bowler is linked, and record the result")]
    public async Task SyncAsync_ShouldDropSkippedRow_WhenBowlerLinkedBeforeReSync()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var statsId = await InsertStatsAsync(999, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: 500m, points: 100);
        await CreateJob(manualInterventionNotifier: AcceptingNotifier()).SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        var bowler = await CreateBowlerAsync(999, ct);

        // Act - strict notifier with no setup: nothing is unmapped now, so no alert.
        await CreateJob().SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.SkippedResults.ShouldBeEmpty();
        tournament.Results.ShouldHaveSingleItem().BowlerId.ShouldBe(bowler.Id);
    }

    [Fact(DisplayName = "SyncAsync should remove a stored result when a re-sync skips that bowler")]
    public async Task SyncAsync_ShouldRemoveOldResult_WhenBowlerNowSkipped()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        await CreateBowlerAsync(100, ct);
        var firstStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(firstStatsId, place: 1, payout: 500m, points: 100);
        await CreateJob().SyncAsync(42, ct);
        _dbContext.ChangeTracker.Clear();
        var secondStatsId = await InsertStatsAsync(100, 42);
        await InsertResultsStatsAsync(secondStatsId, place: 2, payout: 300m, points: 90);

        // Act
        await CreateJob(manualInterventionNotifier: AcceptingNotifier()).SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.Results.ShouldBeEmpty();
        tournament.SkippedResults.ShouldHaveSingleItem().Reason.ShouldBe(SkippedResultReason.DuplicateRows);
    }

    [Fact(DisplayName = "SyncAsync should log the error code and still record the results when the skipped rows are refused")]
    public async Task SyncAsync_ShouldLogCodeAndStillRecord_WhenSkippedRowsRefused()
    {
        // Arrange - a negative Software payout fails SkippedTournamentResult's "software_prize_money >= 0" rule.
        var ct = TestContext.Current.CancellationToken;
        await CreateTournamentAsync(42, TournamentType.Singles, complete: true, ct);
        var statsId = await InsertStatsAsync(999, 42);
        await InsertResultsStatsAsync(statsId, place: 1, payout: -100m, points: 100);
        var fakeLogger = new FakeLogger<SyncTournamentResultsJob>();

        // Act
        await CreateJob(manualInterventionNotifier: AcceptingNotifier(), logger: fakeLogger).SyncAsync(42, ct);

        // Assert
        _dbContext.ChangeTracker.Clear();
        var tournament = await ReloadTournamentAsync(42, ct);
        tournament.SkippedResults.ShouldBeEmpty();
        tournament.ResultsRecordedAt.ShouldBe(SyncNow);
        fakeLogger.Collector.GetSnapshot().ShouldContain(r =>
            r.Level == LogLevel.Error
            && r.Message == "Skipped result rows for legacy tournament 42 could not be recorded: SkippedTournamentResult.SoftwarePrizeMoney.Invalid");
    }
```

##### tests/Neba.Api.Tests/Features/TaxReporting/YearlyEarningsReaderTests.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.TaxReporting;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class YearlyEarningsReaderTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const int Year = 2026;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    // A, B, C living US bowlers; D deceased. A and D have an SSN on file.
    private async Task<Dictionary<string, BowlerId>> SeedFourBowlersAsync(CancellationToken ct)
    {
        var us = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var bowlers = new Dictionary<string, Bowler>
        {
            ["A"] = BowlerFactory.Create(address: us),
            ["B"] = BowlerFactory.Create(address: us),
            ["C"] = BowlerFactory.Create(address: us),
            ["D"] = BowlerFactory.Create(address: us, isDeceased: true)
        };
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(
            seasonId: season.Id,
            startDate: new DateOnly(2026, 6, 6),
            endDate: new DateOnly(2026, 6, 7),
            status: TournamentStatus.Completed,
            results:
            [
                TournamentResultFactory.Create(bowlerId: bowlers["D"].Id, place: 1, prizeMoney: 3_000m),
                TournamentResultFactory.Create(bowlerId: bowlers["A"].Id, place: 2, prizeMoney: 2_500m),
                TournamentResultFactory.Create(bowlerId: bowlers["B"].Id, place: 3, prizeMoney: 2_000m),
                TournamentResultFactory.Create(bowlerId: bowlers["C"].Id, place: 4, prizeMoney: 1_999.99m)
            ]);

        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        db.Bowlers.AddRange(bowlers.Values);
        db.Set<BowlerSsn>().AddRange(
            BowlerSsnFactory.Create(bowlers["A"].Id, "923456781"),
            BowlerSsnFactory.Create(bowlers["D"].Id, "923456782"));
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync(ct);

        return bowlers.ToDictionary(pair => pair.Key, pair => pair.Value.Id);
    }

    [Theory(DisplayName = "ListAsync should return the bowlers each filter selects, highest total first")]
    [InlineData("all", "D,A,B,C", TestDisplayName = "All with earnings includes the left-out bowler")]
    [InlineData("atOrOver", "A,B", TestDisplayName = "At or over: exactly the threshold counts; left out excluded")]
    [InlineData("atOrOverNoSsn", "B", TestDisplayName = "At or over with no SSN")]
    [InlineData("leftOut", "D", TestDisplayName = "Left out")]
    public async Task ListAsync_ShouldApplyFilter(string filterName, string expectedLabels)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var ids = await SeedFourBowlersAsync(ct);
        var threshold = ReportingThresholdFactory.Create(taxYear: Year, amount: 2_000m);
        var filter = YearlyEarningsFilter.FromName(filterName);
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var page = await reader.ListAsync(
            Year, threshold, filter, ListYearlyEarningsQueryFactory.Create(year: Year, filter: filter, page: 1, pageSize: 25), ct);

        // Assert
        var expected = expectedLabels.Split(',').Select(label => ids[label]).ToList();
        page.Items.Select(row => row.BowlerId).ShouldBe(expected);
        page.TotalItems.ShouldBe(expected.Count);
    }

    [Fact(DisplayName = "ListAsync should send a COUNT and then one page command that totals in SQL with UNION ALL, GROUP BY and LIMIT")]
    public async Task ListAsync_ShouldTotalInSql()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedFourBowlersAsync(ct);
        var threshold = ReportingThresholdFactory.Create(taxYear: Year, amount: 2_000m);
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var page = await reader.ListAsync(
            Year, threshold, YearlyEarningsFilter.All, ListYearlyEarningsQueryFactory.Create(year: Year, page: 1, pageSize: 2), ct);

        // Assert
        page.Items.Count.ShouldBe(2);
        page.TotalItems.ShouldBe(4);
        capture.Commands.Count.ShouldBe(2);
        var pageCommand = capture.Commands.ShouldHaveSingleItem(sql => sql.Contains("LIMIT", StringComparison.OrdinalIgnoreCase));
        pageCommand.ShouldContain("UNION ALL", Case.Insensitive);
        pageCommand.ShouldContain("GROUP BY", Case.Insensitive);
    }

    [Fact(DisplayName = "SummarizeAsync should send one grouped command")]
    public async Task SummarizeAsync_ShouldSendOneGroupedCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedFourBowlersAsync(ct);
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var summary = await reader.SummarizeAsync(Year, ReportingThresholdFactory.Create(taxYear: Year, amount: 2_000m), ct);

        // Assert
        summary.EarnerCount.ShouldBe(4);
        capture.Commands.ShouldHaveSingleItem().ShouldContain("GROUP BY", Case.Insensitive);
    }
}
```

##### tests/Neba.Api.Tests/Features/TaxReporting/LeftOutRulesPinTests.cs
```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.TaxReporting;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting;

// The reader's SQL copies LeftOutRules.ReasonsFor; this pins the two together.
[IntegrationTest]
[Component("TaxReporting")]
public sealed class LeftOutRulesPinTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "The reader's SQL should leave out the same bowlers, for the same reasons, as LeftOutRules.ReasonsFor")]
    public async Task LeftOutSql_ShouldMatchLeftOutRules()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var us = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var canada = AddressFactory.CreateCanadianAddress(coordinates: AddressFactory.ValidCoordinates);
        Bowler[] bowlers =
        [
            BowlerFactory.Create(address: us),
            BowlerFactory.Create(address: canada),
            BowlerFactory.Create(),
            BowlerFactory.Create(address: us, isDeceased: true),
            BowlerFactory.Create(address: canada, isDeceased: true),
            BowlerFactory.Create(isDeceased: true)
        ];
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(
            seasonId: season.Id,
            startDate: new DateOnly(2026, 6, 6),
            endDate: new DateOnly(2026, 6, 7),
            status: TournamentStatus.Completed,
            results: [.. bowlers.Select((b, i) => TournamentResultFactory.Create(bowlerId: b.Id, place: i + 1, prizeMoney: 100m * (i + 1)))]);
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Seasons.Add(season);
            seed.Bowlers.AddRange(bowlers);
            seed.Tournaments.Add(tournament);
            await seed.SaveChangesAsync(ct);
        }

        var expected = bowlers.ToDictionary(b => b.Id, b => LeftOutRules.ReasonsFor(b.IsDeceased, b.Address?.Country));
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var all = await reader.ListAsync(2026, threshold: null, YearlyEarningsFilter.All,
            ListYearlyEarningsQueryFactory.Create(year: 2026, filter: YearlyEarningsFilter.All, page: 1, pageSize: 100), ct);
        var leftOut = await reader.ListAsync(2026, threshold: null, YearlyEarningsFilter.LeftOut,
            ListYearlyEarningsQueryFactory.Create(year: 2026, filter: YearlyEarningsFilter.LeftOut, page: 1, pageSize: 100), ct);

        // Assert
        all.Items.Count.ShouldBe(bowlers.Length);
        foreach (var item in all.Items)
        {
            item.LeftOutReasons.ShouldBe(expected[item.BowlerId], ignoreOrder: true);
        }

        leftOut.Items.Select(item => item.BowlerId)
            .ShouldBe(expected.Where(pair => pair.Value.Count > 0).Select(pair => pair.Key), ignoreOrder: true);
    }
}
```

##### tests/Neba.Api.Tests/Features/TaxReporting/TaxYearsAuthorizationTests.cs
```csharp
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.TaxReporting.GetTaxYear;
using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Features.TaxReporting.ListTaxYears;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
using Neba.Api.Messaging;
using Neba.Api.Security;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

using Npgsql;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
[Collection<SecurityDbContextFixture>]
public sealed class TaxYearsAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string BowlerId = "01JSTX1234567890ABCDEFGHJK";

    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = TestAccessTokenFactory.Settings.Issuer,
            ["JwtSettings:Audience"] = TestAccessTokenFactory.Settings.Audience,
            ["JwtSettings:SigningKey"] = TestAccessTokenFactory.Settings.SigningKey,
            ["WebsiteSettings:BaseUrl"] = "https://bowlneba.com",
        });

        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(fixture.ConnectionString).Build());

        var years = new Mock<IQueryHandler<ListTaxYearsQuery, IReadOnlyCollection<TaxYearDto>>>(MockBehavior.Strict);
        years.Setup(h => h.HandleAsync(It.IsAny<ListTaxYearsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([TaxYearDtoFactory.Create()]);
        var year = new Mock<IQueryHandler<GetTaxYearQuery, TaxYearDetailDto>>(MockBehavior.Strict);
        year.Setup(h => h.HandleAsync(It.IsAny<GetTaxYearQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TaxYearDetailDtoFactory.Create());
        var list = new Mock<IQueryHandler<ListYearlyEarningsQuery, PagedResult<YearlyEarningsListItemDto>>>(MockBehavior.Strict);
        list.Setup(h => h.HandleAsync(It.IsAny<ListYearlyEarningsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<YearlyEarningsListItemDto>([], 0));
        var counts = new Mock<IQueryHandler<GetYearlyEarningsCountsQuery, YearlyEarningsCountsDto>>(MockBehavior.Strict);
        counts.Setup(h => h.HandleAsync(It.IsAny<GetYearlyEarningsCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(YearlyEarningsCountsDtoFactory.Create());
        var bowler = new Mock<IQueryHandler<GetBowlerYearlyEarningsQuery, ErrorOr<BowlerYearlyEarningsDto>>>(MockBehavior.Strict);
        bowler.Setup(h => h.HandleAsync(It.IsAny<GetBowlerYearlyEarningsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(BowlerYearlyEarningsDtoFactory.Create());
        var readiness = new Mock<IQueryHandler<GetTaxYearReadinessQuery, TaxYearReadinessDto>>(MockBehavior.Strict);
        readiness.Setup(h => h.HandleAsync(It.IsAny<GetTaxYearReadinessQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TaxYearReadinessDtoFactory.Create());

        builder.Services.AddSingleton(years.Object);
        builder.Services.AddSingleton(year.Object);
        builder.Services.AddSingleton(list.Object);
        builder.Services.AddSingleton(counts.Object);
        builder.Services.AddSingleton(bowler.Object);
        builder.Services.AddSingleton(readiness.Object);

        Type[] endpoints =
        [
            typeof(ListTaxYearsEndpoint), typeof(GetTaxYearEndpoint), typeof(ListYearlyEarningsEndpoint),
            typeof(GetYearlyEarningsCountsEndpoint), typeof(GetBowlerYearlyEarningsEndpoint), typeof(GetTaxYearReadinessEndpoint)
        ];

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(ListTaxYearsEndpoint).Assembly];
                options.Filter = endpoints.Contains;
            })
            .AddVersioning();

        builder.Services.AddFusionCache();
        builder.AddSecurity();

        _app = builder.Build();
        await _app.UseSecurityInfrastructureAsync();

        // Left false so FastEndpoints' process-wide validator options are not changed for other tests.
        _app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        await _app.StartAsync();

        var url = _app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .First();

        _client = new HttpClient { BaseAddress = new Uri(url) };
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();

        // Stopped, never disposed: FastEndpoints' static service resolver points at this host.
        await _app.StopAsync();
    }

    private async Task<HttpResponseMessage> GetAsync(string path, string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "A tax year read should need a token")]
    [InlineData("/tax-years", TestDisplayName = "Years")]
    [InlineData("/tax-years/2026", TestDisplayName = "Year summary")]
    [InlineData("/tax-years/2026/earnings", TestDisplayName = "Earnings list")]
    [InlineData("/tax-years/2026/earnings/counts", TestDisplayName = "Counts")]
    [InlineData($"/tax-years/2026/earnings/{BowlerId}", TestDisplayName = "One bowler")]
    [InlineData("/tax-years/2026/readiness", TestDisplayName = "Readiness")]
    public async Task Get_ShouldReturn401_WithoutAToken(string path)
    {
        // Arrange

        // Act
        using var response = await GetAsync(path, accessToken: null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "A tax year read should refuse another module's view permission")]
    [InlineData("/tax-years", TestDisplayName = "Years")]
    [InlineData("/tax-years/2026", TestDisplayName = "Year summary")]
    [InlineData("/tax-years/2026/earnings", TestDisplayName = "Earnings list")]
    [InlineData("/tax-years/2026/earnings/counts", TestDisplayName = "Counts")]
    [InlineData($"/tax-years/2026/earnings/{BowlerId}", TestDisplayName = "One bowler")]
    [InlineData("/tax-years/2026/readiness", TestDisplayName = "Readiness")]
    public async Task Get_ShouldReturn403_WithoutTheViewPermission(string path)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.ViewBowlerAddresses]);

        // Act
        using var response = await GetAsync(path, token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "A tax year read should succeed with Tax.ViewReadiness and not be stored")]
    [InlineData("/tax-years", TestDisplayName = "Years")]
    [InlineData("/tax-years/2026", TestDisplayName = "Year summary")]
    [InlineData("/tax-years/2026/earnings", TestDisplayName = "Earnings list")]
    [InlineData("/tax-years/2026/earnings/counts", TestDisplayName = "Counts")]
    [InlineData($"/tax-years/2026/earnings/{BowlerId}", TestDisplayName = "One bowler")]
    [InlineData("/tax-years/2026/readiness", TestDisplayName = "Readiness")]
    public async Task Get_ShouldReturn200AndNoStore_WithTheViewPermission(string path)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(permissions: [Permissions.ViewTaxReadiness]);

        // Act
        using var response = await GetAsync(path, token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }
}
```

##### tests/Neba.Api.Tests/Features/TaxReporting/ListYearlyEarnings/ListYearlyEarningsEndpointTests.cs
```csharp
using FastEndpoints;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.ListYearlyEarnings;

[UnitTest]
[Component("TaxReporting")]
public sealed class ListYearlyEarningsEndpointTests
{
    private static Mock<IQueryHandler<ListYearlyEarningsQuery, PagedResult<YearlyEarningsListItemDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the Tax.ViewReadiness permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ListYearlyEarningsEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/tax-years/{year}/earnings");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Tax.ViewReadiness"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should map the request to the query and the page, names and left-out reasons to the response")]
    public async Task HandleAsync_ShouldMapQueryAndResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var items = YearlyEarningsListItemDtoFactory.Bogus(3, 2973);
        ListYearlyEarningsQuery? captured = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<ListYearlyEarningsQuery>(), ct))
            .Callback<ListYearlyEarningsQuery, CancellationToken>((query, _) => captured = query)
            .ReturnsAsync(new PagedResult<YearlyEarningsListItemDto>(items, 40));
        var endpoint = Factory.Create<ListYearlyEarningsEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(
            ListYearlyEarningsRequestFactory.Create(year: 2026, filter: YearlyEarningsFilter.AtOrOverNoSsn, page: 2, pageSize: 3), ct);

        // Assert
        captured.ShouldBe(ListYearlyEarningsQueryFactory.Create(
            year: 2026, filter: YearlyEarningsFilter.AtOrOverNoSsn, page: 2, pageSize: 3));
        endpoint.Response.TotalItems.ShouldBe(40);
        endpoint.Response.PageNumber.ShouldBe(2);
        endpoint.Response.PageSize.ShouldBe(3);
        await Verify(endpoint.Response);
    }
}
```

##### tests/Neba.Api.Tests/Features/TaxReporting/ListYearlyEarnings/ListYearlyEarningsRequestValidatorTests.cs
```csharp
using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.ListYearlyEarnings;

[UnitTest]
[Component("TaxReporting")]
public sealed class ListYearlyEarningsRequestValidatorTests
{
    private readonly ListYearlyEarningsRequestValidator _validator = new();

    [Theory(DisplayName = "Every known filter should pass")]
    [InlineData("all", TestDisplayName = "All")]
    [InlineData("atOrOver", TestDisplayName = "At or over")]
    [InlineData("atOrOverNoSsn", TestDisplayName = "At or over, no SSN")]
    [InlineData("leftOut", TestDisplayName = "Left out")]
    public async Task Validate_ShouldPass_ForKnownFilters(string filter)
    {
        // Arrange
        var request = ListYearlyEarningsRequestFactory.Create();
        request.Filter = filter;

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "A bad year, filter, page or page size should fail")]
    [InlineData(1999, "all", 1, 25, "ListYearlyEarningsRequest.YearInvalid", TestDisplayName = "Year before 2000")]
    [InlineData(2101, "all", 1, 25, "ListYearlyEarningsRequest.YearInvalid", TestDisplayName = "Year after 2100")]
    [InlineData(2026, "nope", 1, 25, "ListYearlyEarningsRequest.FilterInvalid", TestDisplayName = "Unknown filter")]
    [InlineData(2026, "AtOrOver", 1, 25, "ListYearlyEarningsRequest.FilterInvalid", TestDisplayName = "Filter in the wrong case")]
    [InlineData(2026, "all", 0, 25, "ListYearlyEarningsRequest.PageInvalid", TestDisplayName = "Page zero")]
    [InlineData(2026, "all", 1, 0, "ListYearlyEarningsRequest.PageSizeInvalid", TestDisplayName = "Page size zero")]
    [InlineData(2026, "all", 1, 101, "ListYearlyEarningsRequest.PageSizeInvalid", TestDisplayName = "Page size over 100")]
    public async Task Validate_ShouldFail(int year, string filter, int page, int pageSize, string errorCode)
    {
        // Arrange
        var request = ListYearlyEarningsRequestFactory.Create(year: year, page: page, pageSize: pageSize);
        request.Filter = filter;

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(errorCode);
    }

    [Theory(DisplayName = "The limits themselves should pass")]
    [InlineData(2000, 1, TestDisplayName = "First year, smallest page")]
    [InlineData(2100, 100, TestDisplayName = "Last year, largest page")]
    public async Task Validate_ShouldPass_AtTheLimits(int year, int pageSize)
    {
        // Arrange
        var request = ListYearlyEarningsRequestFactory.Create(year: year, pageSize: pageSize);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }
}
```

##### tests/Neba.Api.Tests/Architecture/BowlerContactExposureTests.cs (additions to the existing class)

Add these usings beside the existing contract and feature usings:
```csharp
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
```
Change the class `<summary>` to:
```csharp
/// <summary>
/// A bowler's email and deceased mark never leave the API. A bowler's address leaves it only through the
/// permission-protected staff address contracts listed here. The one named exception: the 1099 earnings list's
/// LeftOutReasons, served only behind Tax.ViewReadiness.
/// </summary>
```
Add this helper and test:
```csharp
    // Whether a type, or anything reachable from its public properties, has a property with this name.
    private static bool ReachesPropertyNamed(Type root, string propertyName)
    {
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>([root]);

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

            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (property.Name == propertyName)
                {
                    return true;
                }

                queue.Enqueue(property.PropertyType);
            }
        }

        return false;
    }

    // The deceased regex does not match "LeftOutReasons", so this test is the only guard on the one named exception.
    [Fact(DisplayName = "Only endpoints that need Tax.ViewReadiness should serve a bowler's left-out reasons")]
    public void LeftOutReasons_ShouldBeServedOnlyBehindViewTaxReadiness()
    {
        // Arrange
        var guarded = Factory.Create<ListYearlyEarningsEndpoint>(
            new Mock<IQueryHandler<ListYearlyEarningsQuery, PagedResult<YearlyEarningsListItemDto>>>(MockBehavior.Strict).Object);

        // Act
        var serving = EndpointsWithResponses()
            .Where(pair => ReachesPropertyNamed(pair.Response, nameof(YearlyEarningsListItemResponse.LeftOutReasons)))
            .Select(pair => pair.Endpoint)
            .Distinct()
            .ToList();

        // Assert
        serving.ShouldBe([typeof(ListYearlyEarningsEndpoint)]);
        guarded.Definition.PreBuiltUserPolicies.ShouldBe([Permissions.ViewTaxReadiness.PolicyName]);
    }
```

##### tests/Neba.Api.Tests/Security/Infrastructure/SecurityRoleSeederTests.cs (edits)
1. `SetupOtherRolesAlreadySynced`, Webmaster list: append `Permissions.ViewTaxReadiness` after `Permissions.VerifyBowlingCenterAddress`.
2. `SetupOtherRolesAlreadySynced`, Manager list: append `Permissions.ViewTaxReadiness` after `Permissions.VerifyBowlingCenterAddress`.
3. `SeedAsync_ShouldCreateWebmasterRoleAndAddExpectedClaims_WhenRoleDoesNotExist`: add `Permissions.ViewTaxReadiness` to `expectedPermissions`. Change the DisplayName's tail to `"... ViewBowlingCenters, VerifyBowlingCenterAddress, and ViewTaxReadiness permission claims when the role does not exist"`.
4. `SeedAsync_ShouldCreateManagerRoleAndAddExpectedClaims_WhenRoleDoesNotExist`: make the same two changes.
5. `SeedAsync_ShouldRemoveStalePermissionClaim_WhenClaimIsNotInManagerPermissionsList`: add `Permissions.ViewTaxReadiness` to `existingClaims`. Without it, the strict mock throws on the unexpected `AddClaimAsync`.
6. The Admin cases use `Permissions.List` and need no change.
7. New theory (copy of the ManagePayouts one):
```csharp
    [Theory(DisplayName = "SeedAsync should add the ViewTaxReadiness claim to Admin, Webmaster and Manager only")]
    [InlineData(Roles.Admin, true, TestDisplayName = "Admin holds it")]
    [InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds it")]
    [InlineData(Roles.Manager, true, TestDisplayName = "Manager holds it")]
    [InlineData(Roles.TournamentDirector, false, TestDisplayName = "Tournament Director does not hold it")]
    [InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold it")]
    [InlineData(Roles.Member, false, TestDisplayName = "Member does not hold it")]
    public async Task SeedAsync_ShouldAddViewTaxReadinessClaimOnlyToAdminWebmasterAndManager(string roleName, bool expectedToHold)
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: roleName);
        var addedClaimValues = new List<string>();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, roleName);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(roleName))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(existingRole, It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType)))
            .Callback<ApplicationRole, Claim>((_, claim) => addedClaimValues.Add(claim.Value))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        if (expectedToHold)
        {
            addedClaimValues.ShouldContain(Permissions.ViewTaxReadiness.Value);
        }
        else
        {
            addedClaimValues.ShouldNotContain(Permissions.ViewTaxReadiness.Value);
        }
    }
```

##### tests/Neba.Api.Tests/Database/Migrations/AddTaxReportingEarningsMigrationTests.cs
```csharp
using System.Data.Common;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Neba.Api.Database;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class AddTaxReportingEarningsMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string PreviousMigration = "20261209002136_AddBowlerSsns";

    // The tests migrate down, so bring the schema back to the latest migration before each one.
    public async ValueTask InitializeAsync()
    {
        await using var context = fixture.CreateDbContext();
        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Fact(DisplayName = "Up should add results_recorded_at_utc and create skipped_tournament_results with its key, checks and cascading tournament key")]
    public async Task Up_ShouldAddColumnAndSkippedResultsTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var recordedAt = await context.Database
            .SqlQueryRaw<string>(
                "SELECT data_type || ':' || is_nullable AS \"Value\" FROM information_schema.columns WHERE table_schema = 'app' AND table_name = 'tournaments' AND column_name = 'results_recorded_at_utc'")
            .SingleAsync(ct);
        recordedAt.ShouldBe("timestamp with time zone:YES");

        var columns = await context.Database
            .SqlQueryRaw<string>(
                "SELECT column_name AS \"Value\" FROM information_schema.columns WHERE table_schema = 'app' AND table_name = 'skipped_tournament_results' ORDER BY column_name")
            .ToListAsync(ct);
        columns.ShouldBe(["error_code", "legacy_bowler_id", "reason", "row_count", "software_prize_money", "tournament_id"]);

        var keyColumns = await context.Database
            .SqlQueryRaw<string>(
                """
                SELECT k.column_name AS "Value"
                FROM information_schema.table_constraints c
                JOIN information_schema.key_column_usage k ON k.constraint_name = c.constraint_name AND k.table_schema = c.table_schema
                WHERE c.table_schema = 'app' AND c.table_name = 'skipped_tournament_results' AND c.constraint_type = 'PRIMARY KEY'
                ORDER BY k.ordinal_position
                """)
            .ToListAsync(ct);
        keyColumns.ShouldBe(["tournament_id", "legacy_bowler_id"]);

        var checks = await context.Database
            .SqlQueryRaw<string>(
                "SELECT conname AS \"Value\" FROM pg_constraint WHERE conrelid = 'app.skipped_tournament_results'::regclass AND contype = 'c' ORDER BY conname")
            .ToListAsync(ct);
        checks.ShouldBe(["ck_skipped_tournament_results_prize_money_not_negative", "ck_skipped_tournament_results_row_count_positive"]);

        var foreignKey = await context.Database
            .SqlQueryRaw<string>(
                "SELECT conname || ':' || confdeltype::text AS \"Value\" FROM pg_constraint WHERE conrelid = 'app.skipped_tournament_results'::regclass AND contype = 'f'")
            .SingleAsync(ct);
        foreignKey.ShouldBe("fk_skipped_tournament_results_tournaments_tournament_id:c"); // to tournaments only, never bowlers
    }

    [Fact(DisplayName = "Up should create reporting_thresholds with a non-generated year key, both checks, and the 2025 and 2026 rows")]
    public async Task Up_ShouldCreateThresholdsWithSeedRows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var rows = await context.Database
            .SqlQueryRaw<string>(
                "SELECT tax_year::text || '=' || amount::text AS \"Value\" FROM app.reporting_thresholds ORDER BY tax_year")
            .ToListAsync(ct);
        rows.ShouldBe(["2025=600.00", "2026=2000.00"]);

        var keyGenerated = await context.Database
            .SqlQueryRaw<string>(
                "SELECT is_identity || ':' || coalesce(column_default, 'none') AS \"Value\" FROM information_schema.columns WHERE table_schema = 'app' AND table_name = 'reporting_thresholds' AND column_name = 'tax_year'")
            .SingleAsync(ct);
        keyGenerated.ShouldBe("NO:none");

        var checks = await context.Database
            .SqlQueryRaw<string>(
                "SELECT conname AS \"Value\" FROM pg_constraint WHERE conrelid = 'app.reporting_thresholds'::regclass AND contype = 'c' ORDER BY conname")
            .ToListAsync(ct);
        checks.ShouldBe(["ck_reporting_thresholds_amount_positive", "ck_reporting_thresholds_tax_year_range"]);
    }

    [Fact(DisplayName = "Up should backfill results_recorded_at_utc only for Completed or Truncated tournaments that have results")]
    public async Task Up_ShouldBackfillOnlyFinishedTournamentsWithResults()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);

        await context.Database.OpenConnectionAsync(ct);
        await context.Database.ExecuteSqlRawAsync("SET session_replication_role = replica;", ct);
        await InsertTournamentAsync(context, "01JTAXCOMPLETEDRESULTS0000", "completed-with-results", status: 1, withResult: true, ct);
        await InsertTournamentAsync(context, "01JTAXTRUNCATEDRESULTS0000", "truncated-with-results", status: 2, withResult: true, ct);
        await InsertTournamentAsync(context, "01JTAXCOMPLETEDNORESULT000", "completed-no-results", status: 1, withResult: false, ct);
        await InsertTournamentAsync(context, "01JTAXSCHEDULEDRESULTS0000", "scheduled-with-results", status: 0, withResult: true, ct);
        await InsertTournamentAsync(context, "01JTAXCANCELLEDRESULTS0000", "cancelled-with-results", status: 3, withResult: true, ct);
        await context.Database.ExecuteSqlRawAsync("SET session_replication_role = DEFAULT;", ct);
        await context.Database.CloseConnectionAsync();

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var backfilled = await context.Database
            .SqlQueryRaw<string>(
                "SELECT name AS \"Value\" FROM app.tournaments WHERE name LIKE '%-results' AND results_recorded_at_utc IS NOT NULL ORDER BY name")
            .ToListAsync(ct);
        backfilled.ShouldBe(["completed-with-results", "truncated-with-results"]);
    }

    [Fact(DisplayName = "Down then Up should leave the schema and both seed rows as Up alone does")]
    public async Task DownThenUp_ShouldRestoreSchemaAndSeedRows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var seedCount = await context.Database
            .SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM app.reporting_thresholds")
            .SingleAsync(ct);
        seedCount.ShouldBe(2);
    }

    [Fact(DisplayName = "Down should drop both tables and the results_recorded_at_utc column")]
    public async Task Down_ShouldDropTablesAndColumn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();

        // Act
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Assert
        var tables = await context.Database
            .SqlQueryRaw<int>(
                "SELECT count(*)::int AS \"Value\" FROM information_schema.tables WHERE table_schema = 'app' AND table_name IN ('skipped_tournament_results', 'reporting_thresholds')")
            .SingleAsync(ct);
        tables.ShouldBe(0);

        var column = await context.Database
            .SqlQueryRaw<int>(
                "SELECT count(*)::int AS \"Value\" FROM information_schema.columns WHERE table_schema = 'app' AND table_name = 'tournaments' AND column_name = 'results_recorded_at_utc'")
            .SingleAsync(ct);
        column.ShouldBe(0);
    }

    // Runs on the caller's open connection with foreign keys off (session_replication_role = replica),
    // so neither the season nor the bowler has to exist.
    private static async Task InsertTournamentAsync(
        AppDbContext context, string domainId, string name, int status, bool withResult, CancellationToken ct)
    {
        var connection = context.Database.GetDbConnection();

        await using var insertTournament = connection.CreateCommand();
        insertTournament.CommandText =
            """
            INSERT INTO app.tournaments (
                domain_id, name, season_id, tournament_type, start_date, end_date, stats_eligible,
                title_eligible, entry_fee, neba_added_money, status)
            VALUES (@domainId, @name, '01JSEASONNOTINSERTED00000', 1, '2026-04-01', '2026-04-02', true,
                true, 100, 0, @status)
            RETURNING id;
            """;
        AddParameter(insertTournament, "domainId", domainId);
        AddParameter(insertTournament, "name", name);
        AddParameter(insertTournament, "status", status);
        var tournamentId = (int)(await insertTournament.ExecuteScalarAsync(ct))!;

        if (!withResult)
        {
            return;
        }

        await using var insertResult = connection.CreateCommand();
        insertResult.CommandText =
            """
            INSERT INTO app.tournament_results (domain_id, tournament_id, bowler_id, place, prize_money, points)
            VALUES (@domainId, @tournamentId, '01JBOWLERNOTINSERTED00000', 1, 100, 10);
            """;
        AddParameter(insertResult, "domainId", domainId[..^1] + "R");
        AddParameter(insertResult, "tournamentId", tournamentId);
        await insertResult.ExecuteNonQueryAsync(ct);
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
```

#### Other test classes (DisplayNames)

**TaxYearTests** (Unit, beyond the code above)
- Theory "ListedYears should list 2026 onward with events, plus the current year, newest first, once each" (2025 dropped; current year added with no events; 2101 dropped)

**TournamentEarningsRulesTests** (new, Unit)
- Theory "Counts should be true only for Completed and Truncated"

**ReportingThresholdTests** (Unit)
- Theory "IsMetBy should be true at or over the amount and false under it" (599.99 false, 600 true, 600.01 true)

**LeftOutRulesTests** (Unit; rows take `Country?`: null, `UnitedStates`, `Canada`)
- Theory "ReasonsFor should list why a bowler is left out": living US none; living, no address none; living Canada OutsideUnitedStates; deceased US Deceased; deceased Canada both; deceased, no address Deceased
- "IsLeftOut should be true exactly when ReasonsFor is not empty"

**LeftOutReasonTests** (Unit)
- "LeftOutReason should hold Deceased and OutsideUnitedStates only"

**ContractValuesTests** (new, Unit)
- "YearlyEarningsFilterValues should match YearlyEarningsFilter's names"
- "LeftOutReasonValues should match LeftOutReason's names"
- "ReadinessCheckKindValues should match ReadinessCheckKind's names"

**ReadinessCheckKindTests** (Unit)
- Theory "ReadinessCheckKind should keep its values" (NoThreshold 0 through SkippedResultRows 6; seven kinds)
- Theory "Only SeriesPlacementStale should be a warning" (one row per kind)
- "Every message should hold no placeholder, name or amount"

**YearlyEarningsTotalTests** (Unit)
- "Total should add tournament prize money and Series payouts"
- "Total should be zero when both parts are zero"

**TaxYearReadinessTests** (Unit; every test calls `Evaluate(facts)`)
- "Evaluate should be ready when no check fails"
- "Evaluate should stay ready when the only checks are warnings"
- "Evaluate should not be ready and should report NoThreshold when the year has no threshold"
- "Evaluate should report TournamentNotFinished for a Scheduled tournament ending in the year"
- "Evaluate should report ResultsNotRecorded for a finished tournament with no ResultsRecordedAt"
- "Evaluate should report one SkippedResultRows check per tournament with a detail row per skipped bowler"
- "Evaluate should put a skipped row's Software prize money in the detail's Amount and name its linked bowler, if any"
- "Evaluate should ignore Cancelled tournaments"
- "Evaluate should run SeriesPayoutSettlement.Check for each Series"
- "Evaluate should sort checks by kind and keep each kind's order"
- Theory "Evaluate should name one failing check per kind" (one row per blocking kind)

**SeriesPayoutSettlementTests** (Unit, beyond the code above)
- "Check should return no check for a year the Series pays nothing in"

**TournamentDomainEventTests** (edits; Unit, Tournaments)
- Change all 15 `MarkResultsRecorded()` calls to `MarkResultsRecorded(now)`
- "MarkResultsRecorded should set ResultsRecordedAt to the given time"
- "MarkResultsRecorded should overwrite ResultsRecordedAt on a later call"
- "MarkResultsRecorded should leave ResultsRecordedAt null when it returns Tournament.NotFinalized"

**SkippedTournamentResultTests** (Unit, Tournaments)
- "Create should copy every field from the definition"
- Theory "Create should refuse a legacy bowler id of zero or less" (0, -1)
- Theory "Create should refuse a row count of zero or less" (0, -1)
- "Create should refuse negative Software prize money"
- "Create should accept zero Software prize money"
- "Create should refuse Software prize money over 9,999,999.99"
- "Create should require an error code for a Rejected row"
- "Create should refuse an error code for any other reason"
- "Create should refuse an error code longer than 100 characters"
- "Create should accept an error code of exactly 100 characters"
- "Update should apply a valid definition and refuse an invalid one without changing the row"

**SkippedResultReasonTests** (Unit, Tournaments)
- Theory "SkippedResultReason should keep its stored values" (UnmappedBowler 0, DuplicateRows 1, CannotBePlaced 2, Rejected 3)
- "SkippedResultReason should list four reasons"

**SkippedTournamentResultErrorsTests** (Unit, Tournaments)
- Theory "Each error should have its code and be a validation error" (`LegacyBowlerId.Invalid`, `RowCount.Invalid`, `SoftwarePrizeMoney.Invalid`, `ErrorCode.Required`, `ErrorCode.TooLong`, `ErrorCode.NotAllowed`)

**SkippedTournamentResultConfigurationTests** (Integration, Tournaments)
- "A tournament's skipped results should round trip with every column"
- "The key should be the tournament and the legacy bowler id"
- Theory "The database should refuse a row count of zero or less"
- "The database should refuse negative Software prize money"
- "The database should refuse an error code longer than 100 characters"
- "Deleting a tournament should delete its skipped results"

**ReportingThresholdConfigurationTests** (Integration, TaxReporting)
- "The 2025 and 2026 thresholds should be present after a reset"
- "The tax year key should never be generated"
- Theory "The database should refuse a year outside 2000 to 2100" (1999, 2101)
- Theory "The database should refuse an amount of zero or less" (0, -1)

**TournamentResultsRecordedAtPersistenceTests** (Integration, Tournaments)
- "ResultsRecordedAt should round trip"
- "ResultsRecordedAt should be null for a tournament whose results were never recorded"

**YearlyEarningsReaderTests** (beyond the code above)
- "ListAsync should order by total, highest first, then by bowler id"
- "ListAsync should report TotalItems for the whole filter, not the page"
- "ListAsync should count a tournament in the year of its end date"
- "ListAsync should count only Completed and Truncated tournaments"
- "ListAsync should date Placement payouts by the Placement tournament's end date and Finale payouts by the Finale date, across December and January"
- "ListAsync should place a Series with no Placement Round in its Finale year, else its latest stage's year"
- "ListAsync should treat everyone as under the threshold when the year has none"
- "ListAsync should mark HasSsnOnFile from bowler_ssns"
- "SummarizeAsync should return the earner, at-or-over, without-SSN and left-out counts and the total"
- "SummarizeAsync should return zeros for a year with no earnings"
- "ReadBowlerAsync should return null for an unknown bowler"
- "ReadBowlerAsync should return empty lists for a known bowler with no earnings in the year"
- "ReadBowlerAsync should list each tournament and Series payout with its date, place or position and amount"
- "ListYearsAsync should list 2026 onward with a tournament or Finale, plus the current year, and leave out 2025"
- Theory "ReadThresholdAsync should return the seeded amount, or null for an unseeded year" (2026 = 2000, 2024 null)

**SsnOnFileTests** (Integration, TaxReporting)
- "BowlerIds should return only bowlers who have a bowler_ssns row"
- "BowlerIds should never name ssn_encrypted or ssn_hash in its SQL"

**BowlerSsnQueryIsolationTests** (edit)
- "No TaxReporting reader query should name ssn_encrypted or ssn_hash in its SQL"

**TaxYearReadinessReaderTests** (Integration, TaxReporting; real `AppDbContext`, no mocks)
- "ReadAsync should report each tournament fact kind from seeded data"
- "ReadAsync should report a Series without a Placement Round"
- "ReadAsync should report only the year's tournaments' skipped rows"
- "ReadAsync should name a skipped row's bowler by legacy id and leave an unlinked row unnamed"

**TaxReportingFeatureConfigurationTests** (Unit)
- "AddTaxReporting should register YearlyEarningsReader, TaxYearReadinessReader and SsnOnFile as scoped"

**Endpoint tests** (Unit; seeds ListTaxYears 2971, GetTaxYear 2972, ListYearlyEarnings 2973, GetYearlyEarningsCounts 2974, GetBowlerYearlyEarnings 2975, GetTaxYearReadiness 2976)
- Each: "Configure should register a GET route that needs the Tax.ViewReadiness permission"
- Each: "HandleAsync should map ... to the response" (Verify)
- GetBowlerYearlyEarningsEndpointTests: "HandleAsync should answer 404 when the bowler is not found"
- GetTaxYearReadinessEndpointTests: "HandleAsync should map IsWarning to the warning severity and the rest to blocking"

**Request validator tests** (Unit)
- GetTaxYear, GetYearlyEarningsCounts, GetTaxYearReadiness: Theory "A year outside 2000 to 2100 should fail" (1999, 2101); Theory "The limits themselves should pass" (2000, 2100)
- GetBowlerYearlyEarnings: the same two, plus Theory "A bowler id that is not a ULID should fail" (empty, 25 characters, contains "U")

**Summary tests** (one per use case, Unit)
- "Constructor should set the summary and description"
- Theory "Constructor should register a response for each status code" (200/400/401/403; ListTaxYears without 400; GetBowlerYearlyEarnings adds 404)

**Query handler tests** (Integration)
- ListTaxYears: Theory "HandleAsync should mark the Eastern year as current around New Year" (FakeTimeProvider at 2027-01-01T04:59Z and 05:00Z)
- GetTaxYear: "HandleAsync should return the threshold, counts and total"; "HandleAsync should return zeros and a null threshold for an unseeded year"
- GetYearlyEarningsCounts: "HandleAsync should return the same counts as GetTaxYear"
- ListYearlyEarnings: "HandleAsync should return the reader's page"
- GetBowlerYearlyEarnings: "HandleAsync should return TaxReporting.Bowler.NotFound for an unknown bowler"; "HandleAsync should return empty lists for a known bowler with no earnings"
- GetTaxYearReadiness: "HandleAsync should map every check and detail, including a skipped row's Amount"

**Architecture**
- BowlerSsnAccessTests: add `SsnOnFile` to the allow list; "SsnOnFile should expose only IQueryable<BowlerId>"
- SsnExposureTests: add `Allowed` pairs `(YearlyEarningsListItemResponse, HasSsnOnFile)`, `(TaxYearDetailResponse, AtOrOverWithoutSsnCount)` and `(YearlyEarningsCountsResponse, AtOrOverWithoutSsnCount)` (no new test)
- FeatureBoundaryTests: run after the `BowlerIdFormat` move; no edit

**PermissionsTests**
- Theory row `[InlineData("Tax.ViewReadiness", ...)]` in a new "Each tax permission should have its value and be listed" theory, copying the address one

**Neba.Website.Tests**
- Re-run `PermissionOverridesSectionTests`: it counts `Permissions.List`.

### Docs

- [x] `docs/policies/README.md` row and `docs/architecture/permission-based-security.md` catalog row for `Tax.ViewReadiness`.
- [x] `docs/ubiquitous-language.md`: Tax Year, Reporting Threshold, Yearly Earnings and Earnings Part, At or Over the Threshold, Left Out, SSN on File, Tax Year Readiness and Readiness Check, Skipped Result, Results Recorded At, Series Payout Date.
- [x] `docs/learnings/backend.md`: the deceased-mark exception and the `SsnOnFile` exception.
- [x] Help page `docs/help/1099-earnings.md` comes with Phase 2.

### Deferred and out of scope

- Prepare and File, MFA (#299). Full TIN status (#298). Credits, cups, side pots. Any Software agreement check (dropped, see API decisions). Removing results of bowlers gone from the Software.

### Notes for Phase 2

- Register `ITaxReportingApi` in `ApiServicesConfiguration` with the default resilience: `services.RegisterApiEndpoint<ITaxReportingApi>();` (as `ISeriesApi`). Every endpoint reads website tables only, so the default timeouts fit.
- The response shapes are in section 5. The filter goes in the query string; `null` means `all`.

### Not verified (Phase 1)

**API and domain:**

- `SkippedTournamentResult.Update` returns `ErrorOr<Success>` (or any `ErrorOr`). The draft only reads `IsError`/`Errors`.
- `SkippedResultReason` member names and that it is public; `ReportingThreshold.Amount`/`IsMetBy`; the `SsnOnFile` class name and that it is scoped.
- FastEndpoints binds an `int` route value through `[BindFrom("year")]`, and a non-numeric year gives 400 (no int route sibling in the repo).
- The literal `counts` segment wins over `{bowlerId}` under `{year}/earnings/` (ASP.NET literal precedence; the `addresses/counts` sibling suggests it does).
- `OpenApiSmartEnum` resolves internal SmartEnums by type name. I read `SmartEnumSchemaProcessor` and it scans every type, so it should.
- `Neba.TestFactory` sees internal types (InternalsVisibleTo). Existing internal DTOs suggest it does.

**Database:**

- **EF translation risks:**
  - `Concat` of two member-init `EarningsPart` projections, where each side puts a `0m` constant against a numeric(6,2) or numeric(7,2) column. EF might reject it with "different store types".
  - `GroupBy(_ => 1)` over the Concat/GroupBy/Join query in one command.
  - The join onto the `SeriesDatingRow` projection, with its correlated `Max`/`Any` subqueries.
  - Projecting the owned `Name` alone (`Select(bowler => bowler.Name)`).
  - Private nested records in member-init projections. EF compiles shapers with visibility checks skipped, so this should work; if it fails, make them `internal`.
  - The fallback stays the plan's: two grouped queries merged in memory.
- **HasData output** from the global `dotnet ef` 11 tool against EF 10.0.16 packages. I did not run the command.
- **`Series.Domain.Series` name clash** in `SeriesPayoutDating.cs` (see the note there).
- **Query skill:** I did not invoke `dotnet-data:optimizing-ef-core-queries` on the reader draft. Run it once the code exists.
- **Not run:** no build, no tests and no real-data checks (postgres MCP down).
- **`SeriesPayout.Position` for finalists:** taken to be the Finale position, as its XML comment says.

**Tests:**

- **Microseconds:** `MarkResultsRecorded(now)` cuts `now` to microseconds. The tests use whole-second times, so round-trip equality holds either way.
- **Migration test:** `PreviousMigration = "20261209002136_AddBowlerSsns"` assumes no other migration lands before `AddTaxReportingEarnings`. The seed amounts are assumed to print as `600.00` and `2000.00` for numeric(9,2).
- **Route edge:** whether `ListTaxYears`, with an empty route in the group, shows `/tax-years` in `Definition.Routes` and serves `GET /tax-years`.
- **Seeder edit:** the Manager stale-claim test needs `ViewTaxReadiness` added. I saw only part of its claim list; check that the list is complete.
- **Not run:** nothing here has been compiled or run. The integration tests need Docker (Postgres, and SQL Server for the Legacy tests).

## Phase 2: UI

Code draft. Everything goes in `Neba.Website.Server` (it needs the bearer-token handler and the cookie's permissions, and shows private financial data), under `src/Neba.Website.Server/Management/TaxReporting/Earnings/`. Nothing goes in Client. The page uses the chosen mockup (option 3) for markup and layout; where the code differs, `### Code draft decisions` says why.

Page facts: route `/management/tax/earnings`; `<PageTitle>1099 Earnings - BowlNEBA</PageTitle>`; `@rendermode @(new InteractiveServerRenderMode(prerender: false))`; `[Authorize(Policy = TaxEarningsModule.Policy)]`; no `DirtyFormGuard` (read-only); `HelpDocName="1099-earnings"`, which must ship in the same commit as `docs/help/1099-earnings.md`.

### UI decisions (2026-12-09)

- **Filter control:** a `<select>` like the other portal lists, each label carrying its count from the summary ("At or over, no SSN (4)").
- **Phone columns** (the first three of `neba-data-table`): Bowler, Total, SSN on file; then Threshold (the "At or over" / "Under" / "Left out" badge; header text from the chosen mockup), Tournament prize money, Series payouts. *Supersedes* the column order in the scoping flow.
- **Money:** always cents (`C2`, "$600.00") through a page-local helper. Not `SeriesDisplay.Money`.
- **Home wording:** "N bowlers at or over the 1099 threshold have no SSN on file" (singular "1 bowler at or over the 1099 threshold has no SSN on file"). *Supersedes* "over the 1099 threshold" in the scoping flow.
- **`/tax-years` joins `CarriesPrivateData`** in `ApiServicesConfiguration`, so a failed call's body (names, amounts) never reaches logs or traces.
- **A bowler's sources render as a list, never a nested `<table>`:** `neba-data-table.js` reads every `thead th` and `tbody tr` inside the table, so a nested table breaks the phone layout.
- **Defaults taken** (correct if wrong): the module class is `TaxEarningsModule` (named for the module, as `BowlerAddressesModule` is; #298 adds other modules to the group). Tax Reporting sits after Bowling Centers, before System. Expanded rows are page state only, several open at once, loaded once and kept while open. The address is not rewritten to add a default year; when `year` is absent the page uses `IsCurrent` from `GET /tax-years` and gives every later link the resolved year. Home with no `IsCurrent` year returns an error ("Could not check 1099 Earnings"). Page size 25.

### Code draft decisions (2026-12-09)

These came out of the code draft. They change the functional draft and the mockup where they say so.

1. **The summary lives in the page header.** No `TaxYearSummary` component: `TaxEarningsDisplay.HeaderText` builds the header description, and the counts feed the filter labels. If the figures fail, the header says "The figures for {year} did not load." and a "Reload figures" button appears in the header actions. Option 3 has no other place to show a failure. *Supersedes* the functional draft's `TaxYearSummary` with its own failure state.
2. **The pill is its own component,** `TaxYearReadinessPill.razor`. The page owns whether the panel is open and passes one id to both the pill (`aria-controls`) and the panel (`id`). The pill's accessible name starts "Readiness: " (screen-reader text); while loading it reads "Readiness is loading". Warning checks get "Warning: " as screen-reader text, so severity never shows by colour alone.
3. **Two files beyond the functional list:** `EarningsLoadState.cs` (a public enum and the `OpenBowlerSources` record; they are component parameter types, so they cannot be internal, CS0053), and `.mgmt-pill-bad` in `neba_theme.css` (the pill and the panel both use it).
4. **"The red line marks the threshold." shows only when this page draws a line.** The mockup always showed it, which is wrong on other filters and on pages wholly on one side of the threshold.
5. **Bowler sources use `<h2>`, not the mockup's `<h3>`.** The page has no other `<h2>`, so `<h3>` would skip a level.
6. **The pager hides when the list is empty or failed.**
7. **If the year list fails while the address names a year,** the picker shows only that year, disabled, and retries on the next navigation. No retry button.
8. **The badge column is headed "Threshold"** (from the mockup).
9. **The filter is always sent to the API,** `"all"` included. The API treats `"all"` and no filter alike, and a fixed value is easier to match in strict mocks.
10. **Step labels are local to `TaxEarningsDisplay`,** not reused from `Series.PayoutSteps`, which documents a different contract field (`SettledBy`).
11. **Each load calls `StateHasChanged` when it answers,** so readiness, figures and list render on their own. `BowlerAddresses` renders once after `WhenAll`; this page cannot, or slow readiness would hold up the list.
12. **`TaxEarningsModule.Href` writes `year`, then `filter`, then `page`,** leaving out each default (no year, `all`, page 1). Tests depend on this order.
13. **Home source order:** `TaxEarningsWaitingWork` registers between `BowlerAddressWaitingWork` and `UserWaitingWork` (catalog order). `AddManagementPortal_ShouldRegisterAddressSource_WhenCalled` becomes `AddManagementPortal_ShouldRegisterWaitingWorkSources_WhenCalled`.
14. **Tests:** the page-level readiness cases (a readiness call that never finishes, a year change dropping the old answer) live in `YearlyEarningsReadinessTests`, not the panel's tests. `TaxYearSummaryTests` folds into `YearlyEarningsTests`. New: `TaxYearReadinessPillTests`, `TaxYearPickerTests`, `TaxEarningsDisplayTests`, `YearlyEarningsTableTests`, `YearlyEarningsListTests`.
15. **e2e:** no new failure hook; `TaxEarningsErrors.spec.ts` uses the existing `/__mock/fail` and `/__mock/reset` on 2024's list, which no other spec reads. The 2023 slow readiness and 2022 refused readiness are fixed in `handleTaxReportingRequest`, so a pathless `/__mock/reset` from another spec cannot wipe them.

**Wording the product owner has not approved** (written by the draft; change freely before shipping):

- "The tax years could not be loaded." and "The current tax year could not be found." (no year in the address)
- "Go to the current year" (link from an out-of-range year)
- "The figures for {year} did not load." and "Reload figures"
- "The earnings could not be loaded." and "This bowler's earnings could not be loaded."
- Skipped-reason labels "No place to record" and "Refused by the tournament"
- "Ready, with {n} warnings"
- "No threshold set for {year}" has no full stop, unlike the other header sentences.

### Mockups

Static pages in `docs/plans/mockups/1099-earnings/`; open them in a browser. They link the real theme (`neba_theme.css`) and the portal design styles (`docs/design/management-portal/portal.css`). `earnings.js` and `earnings.css` are mockup scaffolding shared by the three options, not how the page is built; the sample shows 10 rows a page (the real page shows 25). A bar at the bottom makes readiness answer slowly or fail. Years: 2026 not ready, 2025 ready with a $600 threshold, 2027 no threshold.

- `option-1.html`: everything stacked. Summary figures in a row, the readiness checks in full, then the earnings table.
- `option-2.html`: the table beside a side column holding the summary and readiness. The table gets less width, so names wrap.
- `option-3.html`: readiness folds into a pill in the header that opens the checks. The table draws the threshold as a red line between bowlers at or over it and bowlers under it (only on "All with earnings").

**Chosen: option 3 (product owner, 2026-12-09).** `option-3.html` is the source of truth for the page's markup and layout. What it settles:

- **No row of summary figures.** The header description carries the summary: "{N} bowlers at or over the {threshold} threshold, {M} with no SSN on file", or "No threshold set for {year}". The left-out count shows only in the filter label. Total earnings is not shown; the API keeps the field.
- **Readiness is a pill in the header**, next to the year picker. The pill is a `<button aria-expanded aria-controls>` that shows and hides the readiness panel above the table; the panel starts hidden. Pill text: a skeleton while loading, "Readiness did not load", "Not ready: {n} check(s)" (blocking checks only), or "Ready". The panel holds the full checks, the details and the note, as the functional draft describes.
- **The threshold line.** On the "All with earnings" filter, with a threshold set, a red dashed row sits between the last row whose `Total` is at or over `ThresholdAmount` and the first row under it: "{threshold} threshold. Bowlers above this line are at or over it." The line compares `Total`, not `IsAtOrOverThreshold`, so a left-out bowler with a high total stays above it (marked "Left out"). The toolbar says "Sorted by total. The red line marks the threshold." The page sees only its own rows, so when the line falls exactly between two pages no line shows (known limit, accepted).

### Pages and components

All in `src/Neba.Website.Server/Management/TaxReporting/Earnings/`. Components take data through parameters and raise events; only the page injects the API.

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/EarningsLoadState.cs
```csharp
using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

/// <summary>Where one of the page's independent loads stands.</summary>
public enum EarningsLoadState
{
    Loading,
    Loaded,
    NotFound,
    Failed,
}

/// <summary>An expanded row: its load state and, once loaded, the bowler's sources.</summary>
public sealed record OpenBowlerSources(EarningsLoadState State, BowlerYearlyEarningsResponse? Earnings = null)
{
    public static readonly OpenBowlerSources Loading = new(EarningsLoadState.Loading);
}
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/TaxEarningsDisplay.cs
```csharp
using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

/// <summary>Text for the 1099 Earnings page. Unknown API values fall back to the raw string.</summary>
internal static class TaxEarningsDisplay
{
    public const int FirstYear = 2000;
    public const int LastYear = 2100;

    public static IReadOnlyList<string> Filters { get; } =
    [
        YearlyEarningsFilterValues.All, YearlyEarningsFilterValues.AtOrOver,
        YearlyEarningsFilterValues.AtOrOverNoSsn, YearlyEarningsFilterValues.LeftOut,
    ];

    public static bool IsTaxYear(int year) => year is >= FirstYear and <= LastYear;

    /// <summary>Always cents: "$2,000.00".</summary>
    public static string Money(decimal amount) => amount.ToString("C2", DisplayCulture.English);

    public static string Date(DateOnly date) => date.ToString("MMM d, yyyy", DisplayCulture.English);

    public static string Number(int value) => value.ToString("N0", DisplayCulture.English);

    public static string YearText(int year) => year.ToString(CultureInfo.InvariantCulture);

    /// <summary>The header line under the title, or null while the figures load.</summary>
    public static string? HeaderText(int year, TaxYearDetailResponse? summary, EarningsLoadState state)
    {
        if (state == EarningsLoadState.Failed)
        {
            return "The figures for " + YearText(year) + " did not load.";
        }

        if (summary is null)
        {
            return null;
        }

        if (summary.ThresholdAmount is not { } threshold)
        {
            return "No threshold set for " + YearText(year);
        }

        return "bowler".ToQuantity(summary.AtOrOverCount, "N0", DisplayCulture.English)
            + " at or over the " + Money(threshold) + " threshold, "
            + Number(summary.AtOrOverWithoutSsnCount) + " with no SSN on file";
    }

    public static string FilterLabel(string filter, TaxYearDetailResponse? summary)
    {
        var name = filter switch
        {
            YearlyEarningsFilterValues.All => "All with earnings",
            YearlyEarningsFilterValues.AtOrOver => "At or over threshold",
            YearlyEarningsFilterValues.AtOrOverNoSsn => "At or over, no SSN",
            YearlyEarningsFilterValues.LeftOut => "Left out",
            _ => filter,
        };

        int? count = summary is null
            ? null
            : filter switch
            {
                YearlyEarningsFilterValues.All => summary.EarnerCount,
                YearlyEarningsFilterValues.AtOrOver => summary.AtOrOverCount,
                YearlyEarningsFilterValues.AtOrOverNoSsn => summary.AtOrOverWithoutSsnCount,
                YearlyEarningsFilterValues.LeftOut => summary.LeftOutCount,
                _ => null,
            };

        return count is { } value ? name + " (" + Number(value) + ")" : name;
    }

    public static string EmptyText(string filter, int year, bool hasNoThreshold)
        => filter switch
        {
            YearlyEarningsFilterValues.AtOrOver => hasNoThreshold
                ? "No threshold set for this year, so no bowler is over it."
                : "No bowler is at or over the threshold.",
            YearlyEarningsFilterValues.AtOrOverNoSsn => "Every bowler at or over the threshold has an SSN on file.",
            YearlyEarningsFilterValues.LeftOut => "No bowler with earnings is left out.",
            _ => "No bowler has earnings in " + YearText(year) + " yet.",
        };

    public static string LeftOutLabel(string reason)
        => reason switch
        {
            LeftOutReasonValues.Deceased => "Left out: deceased",
            LeftOutReasonValues.OutsideUnitedStates => "Left out: address outside the US",
            _ => "Left out: " + reason,
        };

    // The API sends SkippedResultReason names; the contracts hold no constants for them.
    public static string SkippedReasonLabel(string reason)
        => reason switch
        {
            "UnmappedBowler" => "No website bowler",
            "DuplicateRows" => "Duplicate rows",
            "CannotBePlaced" => "No place to record",
            "Rejected" => "Refused by the tournament",
            _ => reason,
        };

    // The API sends PayoutStep names.
    public static string StepLabel(string step)
        => step switch
        {
            "Placement" => "Placement Round",
            "Finale" => "Finale",
            _ => step,
        };

    public static bool IsWarning(ReadinessCheckResponse check)
        => string.Equals(check.Severity, ReadinessSeverityValues.Warning, StringComparison.Ordinal);

    /// <summary>Checks that block filing. An unknown severity counts as blocking.</summary>
    public static int BlockingCount(TaxYearReadinessResponse readiness)
        => readiness.Checks.Count(check => !IsWarning(check));

    /// <summary>One line under a check, or null when the detail says nothing to show.</summary>
    public static string? DetailText(string kind, ReadinessDetailResponse detail)
        => kind switch
        {
            ReadinessCheckKindValues.TournamentNotFinished => detail.Date is { } ends ? "Ends " + Date(ends) : null,
            ReadinessCheckKindValues.ResultsNotRecorded => detail.Date is { } ended ? "Ended " + Date(ended) : null,
            ReadinessCheckKindValues.SkippedResultRows => SkippedRowText(detail),
            _ => JoinParts(detail.Step is { } step ? StepLabel(step) : null, detail.Date is { } date ? Date(date) : null),
        };

    /// <summary>
    /// The index of the row the threshold line goes before, or null. Only on "All with earnings" with a threshold;
    /// compares Total (not IsAtOrOverThreshold) so a left-out bowler with a high total stays above it. A boundary that
    /// falls between two pages draws no line.
    /// </summary>
    public static int? ThresholdLineBefore(
        IReadOnlyList<YearlyEarningsListItemResponse> rows, string filter, decimal? threshold)
    {
        if (!string.Equals(filter, YearlyEarningsFilterValues.All, StringComparison.Ordinal) || threshold is not { } amount)
        {
            return null;
        }

        for (var index = 1; index < rows.Count; index++)
        {
            if (rows[index - 1].Total >= amount && rows[index].Total < amount)
            {
                return index;
            }
        }

        return null;
    }

    private static string SkippedRowText(ReadinessDetailResponse detail)
    {
        var who = detail.BowlerName
            ?? (detail.LegacyBowlerId is { } id ? "Software bowler " + id.ToString(CultureInfo.InvariantCulture) : "Unknown bowler");

        List<string> parts = [];

        if (detail.Reason is { } reason)
        {
            parts.Add(SkippedReasonLabel(reason));
        }

        if (detail.RowCount is { } rows)
        {
            parts.Add("row".ToQuantity(rows, "N0", DisplayCulture.English));
        }

        if (detail.Amount is { } amount)
        {
            parts.Add(Money(amount));
        }

        return parts.Count == 0 ? who : who + ": " + string.Join(", ", parts);
    }

    private static string? JoinParts(params string?[] parts)
    {
        var shown = parts.Where(part => part is not null).ToArray();
        return shown.Length == 0 ? null : string.Join(", ", shown);
    }
}
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/YearlyEarnings.razor
```razor
@page "/management/tax/earnings"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management.TaxReporting.Earnings
@attribute [Authorize(Policy = TaxEarningsModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>1099 Earnings - BowlNEBA</PageTitle>

<ManagementPageHeader Title="1099 Earnings" Description="@HeaderText" HelpDocName="1099-earnings">
    <Actions>
        @if (_year is { } year)
        {
            if (_summaryState == EarningsLoadState.Failed)
            {
                <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadSummaryAsync">Reload figures</button>
            }
            <TaxYearReadinessPill State="@_readinessState" Readiness="@_readiness" IsOpen="@_readinessOpen"
                                  PanelId="@ReadinessPanelId" OnToggle="ToggleReadiness" />
            <TaxYearPicker Years="@_years" Selected="@year" OnChange="ChangeYear" />
        }
    </Actions>
</ManagementPageHeader>

@if (_outOfRangeYear is { } missing)
{
    <div class="mgmt-sheet earn-state" role="status">
        <p>There is no tax year @missing.</p>
        <a class="neba-btn neba-btn-secondary" href="@TaxEarningsModule.Href(null)">Go to the current year</a>
    </div>
}
else if (_year is null)
{
    if (_yearsState == EarningsLoadState.Failed || _noCurrentYear)
    {
        <div class="mgmt-sheet earn-state" role="alert">
            <p>@(_noCurrentYear ? "The current tax year could not be found." : "The tax years could not be loaded.")</p>
            <button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadForAddressAsync">Try again</button>
        </div>
    }
    else
    {
        <DelayedSkeleton IsLoading="@true" Label="Loading the tax year">
            <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></div></Skeleton>
            <ChildContent></ChildContent>
        </DelayedSkeleton>
    }
}
else
{
    <TaxYearReadinessPanel Id="@ReadinessPanelId" IsOpen="@_readinessOpen" State="@_readinessState"
                           Readiness="@_readiness" OnRetry="LoadReadinessAsync" />

    <YearlyEarningsTable Year="@_year.Value" Filter="@_filter" Summary="@_summary"
                         ThresholdAmount="@ThresholdAmount" HasNoThreshold="@HasNoThreshold"
                         Result="@_list" IsLoading="@_listLoading" LoadFailed="@_listFailed" Open="@_open"
                         PageHref="@PageHref" OnFilterChanged="ChangeFilter" OnRetry="LoadListAsync"
                         OnToggle="ToggleSourcesAsync" OnRetrySources="LoadSourcesAsync" />
}
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/YearlyEarnings.razor.cs
```csharp
using ErrorOr;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

/// <summary>Tax Reporting &gt; 1099 Earnings: a year's earners, whether the year is ready to file, and each bowler's sources.</summary>
public sealed partial class YearlyEarnings : ComponentBase, IDisposable
{
    private const int PageSize = 25;
    private const string ApiName = "TaxReporting";
    private const string ReadinessPanelId = "tax-readiness";

    // Each load owns its token: a newer load cancels the older, and a cancelled answer is dropped.
    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _summaryWork;
    private CancellationTokenSource? _listWork;
    private CancellationTokenSource? _readinessWork;
    private readonly Dictionary<string, CancellationTokenSource> _sourcesWork = new(StringComparer.Ordinal);
    private bool _isDisposed;

    private int? _year;
    private int? _outOfRangeYear;
    private bool _noCurrentYear;
    private string _filter = YearlyEarningsFilterValues.All;
    private int _pageNumber = 1;
    private int? _detailsLoadedFor;
    private (int Year, string Filter, int Page)? _listLoadedFor;

    private IReadOnlyCollection<TaxYearResponse>? _years;
    private EarningsLoadState _yearsState = EarningsLoadState.Loading;

    private TaxYearDetailResponse? _summary;
    private EarningsLoadState _summaryState = EarningsLoadState.Loading;

    private PaginationResponse<YearlyEarningsListItemResponse>? _list;
    private bool _listLoading = true;
    private bool _listFailed;

    private TaxYearReadinessResponse? _readiness;
    private EarningsLoadState _readinessState = EarningsLoadState.Loading;
    private bool _readinessOpen;

    private readonly Dictionary<string, OpenBowlerSources> _open = new(StringComparer.Ordinal);

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ITaxReportingApi TaxReportingApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    /// <summary>The tax year; absent means the current one, as the API decides.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    /// <summary>Which earners are listed.</summary>
    [SupplyParameterFromQuery(Name = "filter")]
    public string? Filter { get; set; }

    /// <summary>The page of that list.</summary>
    [SupplyParameterFromQuery(Name = "page")]
    public int? Page { get; set; }

    private string? HeaderText
        => _outOfRangeYear is null && _year is { } year ? TaxEarningsDisplay.HeaderText(year, _summary, _summaryState) : null;

    private TaxYearResponse? SelectedYear => _years?.FirstOrDefault(entry => entry.Year == _year);

    // The summary is the newer source; the years list gives the threshold while the summary loads.
    private decimal? ThresholdAmount => _summary is not null ? _summary.ThresholdAmount : SelectedYear?.ThresholdAmount;

    private bool HasNoThreshold => (_summary is not null || SelectedYear is not null) && ThresholdAmount is null;

    private bool YearsNeeded => _yearsWork is null || _yearsState == EarningsLoadState.Failed;

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
        // On the way to another portal page, this one still hears the new address, with no parameters in it.
        => IsAtThisPage() ? LoadForAddressAsync() : Task.CompletedTask;

    private async Task LoadForAddressAsync()
    {
        _filter = Filter is not null && TaxEarningsDisplay.Filters.Contains(Filter, StringComparer.Ordinal)
            ? Filter
            : YearlyEarningsFilterValues.All;
        _pageNumber = Page is > 0 ? Page.Value : 1;
        _noCurrentYear = false;

        if (Year is { } requested && !TaxEarningsDisplay.IsTaxYear(requested))
        {
            ClearYear();
            _outOfRangeYear = requested;
            return;
        }

        _outOfRangeYear = null;
        var year = Year ?? CurrentYear();

        if (year is null)
        {
            ClearYear();
            var address = Navigation.Uri;
            await LoadYearsAsync();

            // A newer address has its own call to this method.
            if (!IsStill(address))
            {
                return;
            }

            year = CurrentYear();
            _noCurrentYear = year is null && _yearsState == EarningsLoadState.Loaded;

            if (year is null)
            {
                return;
            }
        }

        if (year != _year)
        {
            ClearYear();
            _year = year;
        }

        var listKey = (year.Value, _filter, _pageNumber);

        if (_listLoadedFor != listKey)
        {
            CloseAllSources();
        }

        List<Task> work = [];

        if (YearsNeeded)
        {
            work.Add(LoadYearsAsync());
        }

        if (_detailsLoadedFor != year)
        {
            _detailsLoadedFor = year;
            work.Add(LoadSummaryAsync());
            work.Add(LoadReadinessAsync());
        }

        if (_listLoadedFor != listKey)
        {
            work.Add(LoadListAsync());
        }

        // Each load renders when it answers, so a slow readiness never holds up the list.
        await Task.WhenAll(work);
    }

    private bool IsAtThisPage()
        => string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, TaxEarningsModule.Route, StringComparison.OrdinalIgnoreCase);

    private bool IsStill(string address)
        => !_isDisposed && string.Equals(Navigation.Uri, address, StringComparison.Ordinal);

    private int? CurrentYear() => _years?.FirstOrDefault(entry => entry.IsCurrent)?.Year;

    private string PageHref(int page) => TaxEarningsModule.Href(_year, _filter, page);

    private void ChangeYear(int year) => Navigation.NavigateTo(TaxEarningsModule.Href(year, _filter));

    private void ChangeFilter(string filter) => Navigation.NavigateTo(TaxEarningsModule.Href(_year, filter));

    private void ToggleReadiness() => _readinessOpen = !_readinessOpen;

    private async Task LoadYearsAsync()
    {
        var token = Restart(ref _yearsWork);
        _yearsState = EarningsLoadState.Loading;

        var result = await Executor.ExecuteAsync(ApiName, "ListTaxYears", TaxReportingApi.ListTaxYearsAsync, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _years = result.IsError ? null : [.. result.Value.Items];
        _yearsState = result.IsError ? EarningsLoadState.Failed : EarningsLoadState.Loaded;
        ShowChanges();
    }

    private async Task LoadSummaryAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _summaryWork);
        _summary = null;
        _summaryState = EarningsLoadState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxYear", ct => TaxReportingApi.GetTaxYearAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _summary = result.IsError ? null : result.Value;
        _summaryState = result.IsError ? EarningsLoadState.Failed : EarningsLoadState.Loaded;
        ShowChanges();
    }

    private async Task LoadReadinessAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _readinessWork);
        _readiness = null;
        _readinessState = EarningsLoadState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxYearReadiness", ct => TaxReportingApi.GetTaxYearReadinessAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _readiness = result.IsError ? null : result.Value;
        _readinessState = result.IsError ? EarningsLoadState.Failed : EarningsLoadState.Loaded;
        ShowChanges();
    }

    private async Task LoadListAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _listWork);
        var filter = _filter;
        var page = _pageNumber;

        if (_listLoadedFor is not { } prior || prior.Filter != filter)
        {
            _list = null;
        }

        _listLoadedFor = (year, filter, page);
        _listLoading = true;
        _listFailed = false;

        var result = await Executor.ExecuteAsync(
            ApiName, "ListYearlyEarnings",
            ct => TaxReportingApi.ListYearlyEarningsAsync(year, filter, page, PageSize, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _listLoading = false;

        if (result.IsError)
        {
            _listFailed = true;
            _list = null;
            ShowChanges();
            return;
        }

        var lastPage = Math.Max(result.Value.TotalPages, 1);

        if (page > lastPage)
        {
            // The only navigation the page starts on its own; never after the person has left.
            if (!IsAtThisPage())
            {
                return;
            }

            _list = null;
            Navigation.NavigateTo(TaxEarningsModule.Href(year, filter, lastPage), replace: true);
            return;
        }

        _list = result.Value;
        ShowChanges();
    }

    private Task ToggleSourcesAsync(string bowlerId)
    {
        if (_open.Remove(bowlerId))
        {
            CancelSources(bowlerId);
            return Task.CompletedTask;
        }

        return LoadSourcesAsync(bowlerId);
    }

    // Loaded once per open; kept while the row stays open.
    private async Task LoadSourcesAsync(string bowlerId)
    {
        if (_year is not { } year)
        {
            return;
        }

        CancelSources(bowlerId);
        var work = new CancellationTokenSource();
        _sourcesWork[bowlerId] = work;
        var token = work.Token;
        _open[bowlerId] = OpenBowlerSources.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetBowlerYearlyEarnings",
            ct => TaxReportingApi.GetBowlerYearlyEarningsAsync(year, bowlerId, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _sourcesWork.Remove(bowlerId);
        work.Dispose();

        _open[bowlerId] = result.IsError
            ? new OpenBowlerSources(result.FirstError.Type == ErrorType.NotFound ? EarningsLoadState.NotFound : EarningsLoadState.Failed)
            : new OpenBowlerSources(EarningsLoadState.Loaded, result.Value);
        ShowChanges();
    }

    private void ClearYear()
    {
        Cancel(ref _summaryWork);
        Cancel(ref _readinessWork);
        Cancel(ref _listWork);
        CloseAllSources();
        _year = null;
        _detailsLoadedFor = null;
        _listLoadedFor = null;
        _summary = null;
        _summaryState = EarningsLoadState.Loading;
        _readiness = null;
        _readinessState = EarningsLoadState.Loading;
        _list = null;
        _listLoading = true;
        _listFailed = false;
    }

    private void CloseAllSources()
    {
        foreach (var work in _sourcesWork.Values)
        {
            work.Cancel();
            work.Dispose();
        }

        _sourcesWork.Clear();
        _open.Clear();
    }

    private void CancelSources(string bowlerId)
    {
        if (_sourcesWork.Remove(bowlerId, out var work))
        {
            work.Cancel();
            work.Dispose();
        }
    }

    private void ShowChanges()
    {
        if (!_isDisposed)
        {
            StateHasChanged();
        }
    }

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

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        Cancel(ref _yearsWork);
        Cancel(ref _summaryWork);
        Cancel(ref _listWork);
        Cancel(ref _readinessWork);
        CloseAllSources();
    }
}
```

How the loads stay apart: years, summary, list and readiness each have their own CTS. `Restart` cancels the older load, and every load returns as soon as its own token is cancelled, so a stale answer never overwrites a newer one. A year change runs `ClearYear`, which cancels summary, readiness, list and every open row. A change of filter or page closes the open rows. The no-year path also checks `IsStill(address)`, so an older `OnParametersSetAsync` that finishes late does nothing. `Dispose` cancels all of them.

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/YearlyEarnings.razor.css
```css
.earn-state {
    display: grid;
    gap: 0.75rem;
    justify-items: center;
    padding: 2.75rem 1.125rem;
    text-align: center;
}

.earn-state p { margin: 0; }
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/TaxYearPicker.razor
```razor
@using System.Globalization
@using Neba.Api.Contracts.TaxReporting.ListTaxYears

<select class="neba-select year-picker" aria-label="Tax year" disabled="@(Years is null)"
        @bind:get="SelectedText" @bind:set="ChangeAsync">
    @foreach (var option in _options)
    {
        <option value="@TaxEarningsDisplay.YearText(option.Year)">@Label(option)</option>
    }
</select>

@code {
    private List<(int Year, bool IsCurrent)> _options = [];

    /// <summary>The years with tournaments, newest first; null while they load or after they fail.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyCollection<TaxYearResponse>? Years { get; set; }

    [Parameter, EditorRequired]
    public int Selected { get; set; }

    [Parameter, EditorRequired]
    public EventCallback<int> OnChange { get; set; }

    private string SelectedText => TaxEarningsDisplay.YearText(Selected);

    protected override void OnParametersSet()
    {
        var years = Years ?? Array.Empty<TaxYearResponse>();
        _options = [.. years.Select(entry => (entry.Year, entry.IsCurrent))];

        // A year reached by address (?year=2025) that the API does not list.
        if (!_options.Any(option => option.Year == Selected))
        {
            _options.Add((Selected, false));
        }

        _options.Sort((left, right) => right.Year.CompareTo(left.Year));
    }

    private static string Label((int Year, bool IsCurrent) option)
        => option.IsCurrent ? TaxEarningsDisplay.YearText(option.Year) + " (current)" : TaxEarningsDisplay.YearText(option.Year);

    private Task ChangeAsync(string value)
        => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var year) && year != Selected
            ? OnChange.InvokeAsync(year)
            : Task.CompletedTask;
}
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/TaxYearPicker.razor.css
```css
.year-picker { width: auto; min-width: 9rem; }
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/TaxYearReadinessPill.razor
```razor
@using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness

<button type="button" class="ready-toggle" aria-expanded="@(IsOpen ? "true" : "false")" aria-controls="@PanelId"
        @onclick="OnToggle">
    @if (State == EarningsLoadState.Loading)
    {
        <span class="neba-skeleton ready-pill-skeleton" aria-hidden="true"></span>
        <span class="sr-only">Readiness is loading</span>
    }
    else if (State == EarningsLoadState.Failed || Readiness is null)
    {
        <span class="mgmt-pill mgmt-pill-bad">Readiness did not load</span>
    }
    else if (_blocking > 0)
    {
        <span class="sr-only">Readiness: </span>
        <span class="mgmt-pill mgmt-pill-bad">@("Not ready: " + "check".ToQuantity(_blocking, "N0", DisplayCulture.English))</span>
    }
    else
    {
        <span class="sr-only">Readiness: </span>
        <span class="mgmt-pill mgmt-pill-good">Ready</span>
    }
    <span class="material-symbols-outlined" aria-hidden="true">@(IsOpen ? "expand_less" : "expand_more")</span>
</button>

@code {
    private int _blocking;

    [Parameter, EditorRequired]
    public EarningsLoadState State { get; set; }

    [Parameter, EditorRequired]
    public TaxYearReadinessResponse? Readiness { get; set; }

    [Parameter, EditorRequired]
    public bool IsOpen { get; set; }

    /// <summary>The id of the panel this button shows and hides.</summary>
    [Parameter, EditorRequired]
    public string PanelId { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public EventCallback OnToggle { get; set; }

    protected override void OnParametersSet()
        => _blocking = Readiness is null ? 0 : TaxEarningsDisplay.BlockingCount(Readiness);
}
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/TaxYearReadinessPill.razor.css
```css
.ready-toggle {
    display: inline-flex;
    gap: 0.25rem;
    align-items: center;
    padding: 0;
    border: 0;
    background: none;
    color: inherit;
    cursor: pointer;
}

.ready-toggle:focus-visible { outline: 2px solid var(--neba-blue-500); outline-offset: 2px; border-radius: 99px; }

.ready-pill-skeleton { display: inline-block; width: 110px; height: 24px; border-radius: 99px; }
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/TaxYearReadinessPanel.razor
```razor
@using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness

<section class="mgmt-sheet ready-panel" id="@Id" aria-label="Readiness" hidden="@(!IsOpen)">
    @* The live region stays in the page while the skeleton comes and goes, so screen readers hear the answer. *@
    <div role="status" aria-live="polite">
    <DelayedSkeleton IsLoading="@(State == EarningsLoadState.Loading)" Label="Loading readiness">
        <Skeleton><div class="ready-box"><NebaSkeletonLoader Type="SkeletonType.Text" Rows="2" /></div></Skeleton>
        <ChildContent>
            <div class="ready-box">
                @if (State == EarningsLoadState.Failed || Readiness is null)
                {
                    <div class="ready-failed">
                        <b>Could not load readiness.</b>
                        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnRetry">Try again</button>
                    </div>
                }
                else
                {
                    <div class="ready-title">
                        @if (_blockingCount > 0)
                        {
                            <span class="mgmt-pill mgmt-pill-bad">Not ready</span>
                            <b>@BlockingTitle</b>
                        }
                        else if (_warningCount > 0)
                        {
                            <span class="mgmt-pill mgmt-pill-warn">@WarningTitle</span>
                        }
                        else
                        {
                            <span class="mgmt-pill mgmt-pill-good">Ready</span>
                            <b>@(TaxEarningsDisplay.YearText(Readiness.Year) + " is ready to file")</b>
                        }
                    </div>

                    @if (_ordered.Count > 0)
                    {
                        <ul class="ready-checks">
                            @foreach (var check in _ordered)
                            {
                                var details = DetailLines(check);
                                <li class="@(TaxEarningsDisplay.IsWarning(check) ? "ready-check ready-check-warn" : "ready-check")">
                                    <div>
                                        @if (TaxEarningsDisplay.IsWarning(check))
                                        {
                                            <span class="sr-only">Warning: </span>
                                        }
                                        @if (string.IsNullOrWhiteSpace(check.SubjectName))
                                        {
                                            @check.Message
                                        }
                                        else
                                        {
                                            <b>@check.SubjectName</b>@(" " + check.Message)
                                        }
                                    </div>
                                    @if (details.Count > 0)
                                    {
                                        <ul class="ready-details">
                                            @foreach (var line in details)
                                            {
                                                <li>@line</li>
                                            }
                                        </ul>
                                    }
                                </li>
                            }
                        </ul>
                    }

                    <p class="ready-note mgmt-muted mgmt-small">Readiness only matters when you file. You can view earnings at any time.</p>
                }
            </div>
        </ChildContent>
    </DelayedSkeleton>
    </div>
</section>

@code {
    private IReadOnlyList<ReadinessCheckResponse> _ordered = [];
    private int _blockingCount;
    private int _warningCount;

    [Parameter, EditorRequired]
    public string Id { get; set; } = string.Empty;

    /// <summary>The panel starts hidden; the header pill opens it.</summary>
    [Parameter, EditorRequired]
    public bool IsOpen { get; set; }

    [Parameter, EditorRequired]
    public EarningsLoadState State { get; set; }

    [Parameter, EditorRequired]
    public TaxYearReadinessResponse? Readiness { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnRetry { get; set; }

    private string BlockingTitle
        => "thing".ToQuantity(_blockingCount, "N0", DisplayCulture.English)
            + (_blockingCount == 1 ? " keeps " : " keep ")
            + TaxEarningsDisplay.YearText(Readiness!.Year) + " from being ready to file";

    private string WarningTitle
        => _warningCount == 1
            ? "Ready, with a warning"
            : "Ready, with " + "warning".ToQuantity(_warningCount, "N0", DisplayCulture.English);

    protected override void OnParametersSet()
    {
        var checks = Readiness?.Checks ?? Array.Empty<ReadinessCheckResponse>();
        var blocking = checks.Where(check => !TaxEarningsDisplay.IsWarning(check)).ToList();
        var warnings = checks.Where(TaxEarningsDisplay.IsWarning).ToList();
        _blockingCount = blocking.Count;
        _warningCount = warnings.Count;
        _ordered = [.. blocking, .. warnings];
    }

    private static List<string> DetailLines(ReadinessCheckResponse check)
        => [.. check.Details
            .Select(detail => TaxEarningsDisplay.DetailText(check.Kind, detail))
            .OfType<string>()];
}
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/TaxYearReadinessPanel.razor.css
```css
.ready-panel { margin-bottom: 1rem; }
.ready-box { padding: 0.875rem 1.125rem; }
.ready-failed { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; }
.ready-title { display: flex; flex-wrap: wrap; gap: 0.625rem; align-items: center; }

.ready-checks { display: grid; gap: 0.375rem; margin: 0.625rem 0 0; padding: 0; list-style: none; }

.ready-check {
    padding: 0.5rem 0.75rem;
    border-left: 3px solid #b00608;
    border-radius: 0 var(--neba-radius) var(--neba-radius) 0;
    background: #fdf5f5;
    font-size: 0.875rem;
}

.ready-check-warn { border-left-color: #b45309; background: #fffaf1; }
.ready-details { margin: 0.25rem 0 0; padding-left: 1.125rem; color: var(--neba-text-muted); font-size: 0.8125rem; }
.ready-note { margin: 0.625rem 0 0; }
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/YearlyEarningsTable.razor
```razor
@using Neba.Api.Contracts
@using Neba.Api.Contracts.TaxReporting
@using Neba.Api.Contracts.TaxReporting.GetTaxYear
@using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings

<section class="mgmt-sheet" aria-label="Earnings">
    <div class="earn-toolbar">
        <select class="neba-select earn-filter" aria-label="Show" @bind:get="Filter" @bind:set="ChangeFilterAsync">
            <option value="@YearlyEarningsFilterValues.All">@TaxEarningsDisplay.FilterLabel(YearlyEarningsFilterValues.All, Summary)</option>
            <option value="@YearlyEarningsFilterValues.AtOrOver">@TaxEarningsDisplay.FilterLabel(YearlyEarningsFilterValues.AtOrOver, Summary)</option>
            <option value="@YearlyEarningsFilterValues.AtOrOverNoSsn">@TaxEarningsDisplay.FilterLabel(YearlyEarningsFilterValues.AtOrOverNoSsn, Summary)</option>
            <option value="@YearlyEarningsFilterValues.LeftOut">@TaxEarningsDisplay.FilterLabel(YearlyEarningsFilterValues.LeftOut, Summary)</option>
        </select>
        <p class="earn-sorted mgmt-muted">@SortedText</p>
    </div>

    <div aria-busy="@(IsLoading ? "true" : "false")">
        <DelayedSkeleton IsLoading="@(IsLoading && Result is null)" Label="Loading earnings">
            <Skeleton><div class="mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></div></Skeleton>
            <ChildContent>
                @if (LoadFailed)
                {
                    <div class="earn-empty" role="alert">
                        <p>The earnings could not be loaded.</p>
                        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnRetry">Try again</button>
                    </div>
                }
                else if (Result is { Items.Count: 0 })
                {
                    <div class="earn-empty"><p><b>@TaxEarningsDisplay.EmptyText(Filter, Year, HasNoThreshold)</b></p></div>
                }
                else if (Result is not null)
                {
                    <div class="earn-scroll">
                        <table class="neba-table neba-data-table earn-table">
                            <thead>
                                <tr>
                                    <th scope="col">Bowler</th>
                                    <th scope="col" class="earn-num">Total</th>
                                    <th scope="col">SSN on file</th>
                                    <th scope="col">Threshold</th>
                                    <th scope="col" class="earn-num">Tournament prize money</th>
                                    <th scope="col" class="earn-num">Series payouts</th>
                                </tr>
                            </thead>
                            <tbody>
                                @foreach (var row in _rows)
                                {
                                    var item = row.Item;
                                    var sources = Open.TryGetValue(item.BowlerId, out var found) ? found : null;
                                    var detailId = DetailId(item.BowlerId);

                                    if (row.LineBefore)
                                    {
                                        <tr @key="LineKey" class="earn-line"><td colspan="6"><span>@LineText</span></td></tr>
                                    }

                                    <tr @key="item.BowlerId" class="@RowClass(item, sources is not null)">
                                        <td>
                                            <button type="button" class="earn-who" aria-expanded="@(sources is not null ? "true" : "false")"
                                                    aria-controls="@detailId" @onclick="() => OnToggle.InvokeAsync(item.BowlerId)">
                                                <span class="material-symbols-outlined" aria-hidden="true">@(sources is not null ? "expand_less" : "expand_more")</span>
                                                <span class="earn-who-text">
                                                    @item.BowlerName
                                                    @foreach (var reason in item.LeftOutReasons)
                                                    {
                                                        <span class="earn-out">@TaxEarningsDisplay.LeftOutLabel(reason)</span>
                                                    }
                                                </span>
                                            </button>
                                        </td>
                                        <td class="earn-num"><b>@TaxEarningsDisplay.Money(item.Total)</b></td>
                                        <td>
                                            @if (item.HasSsnOnFile)
                                            {
                                                <text>Yes</text>
                                            }
                                            else
                                            {
                                                <span class="earn-no-ssn">No</span>
                                            }
                                        </td>
                                        <td>
                                            @if (item.LeftOutReasons.Count > 0)
                                            {
                                                <span class="mgmt-muted">Left out</span>
                                            }
                                            else if (item.IsAtOrOverThreshold)
                                            {
                                                <span class="mgmt-pill earn-over">At or over</span>
                                            }
                                            else
                                            {
                                                <span class="mgmt-muted">Under</span>
                                            }
                                        </td>
                                        <td class="earn-num">@TaxEarningsDisplay.Money(item.TournamentPrizeMoney)</td>
                                        <td class="earn-num">
                                            @if (item.SeriesPayouts == 0m)
                                            {
                                                <span class="mgmt-muted">@TaxEarningsDisplay.Money(0m)</span>
                                            }
                                            else
                                            {
                                                @TaxEarningsDisplay.Money(item.SeriesPayouts)
                                            }
                                        </td>
                                    </tr>

                                    if (sources is not null)
                                    {
                                        @* One colspan cell: neba-data-table skips rows whose cell count differs from the header. *@
                                        <tr @key="detailId" id="@detailId" class="earn-detail">
                                            <td colspan="6">
                                                <BowlerEarningsSources Sources="@sources"
                                                                       OnRetry="@(() => OnRetrySources.InvokeAsync(item.BowlerId))" />
                                            </td>
                                        </tr>
                                    }
                                }
                            </tbody>
                        </table>
                    </div>

                    <div class="earn-pager">
                        <ManagementPager PageNumber="@Result.PageNumber" PageSize="@Result.PageSize" TotalItems="@Result.TotalItems"
                                         PageHref="@PageHref" AriaLabel="Earnings pages" />
                    </div>
                }
            </ChildContent>
        </DelayedSkeleton>
    </div>
</section>

@code {
    private const string LineKey = "earn-threshold-line";

    private IReadOnlyList<EarningsRow> _rows = [];
    private int? _lineIndex;

    [Parameter, EditorRequired]
    public int Year { get; set; }

    [Parameter, EditorRequired]
    public string Filter { get; set; } = YearlyEarningsFilterValues.All;

    /// <summary>The year's counts for the filter labels; null while they load.</summary>
    [Parameter, EditorRequired]
    public TaxYearDetailResponse? Summary { get; set; }

    [Parameter, EditorRequired]
    public decimal? ThresholdAmount { get; set; }

    /// <summary>True only once the page knows the year has no threshold.</summary>
    [Parameter, EditorRequired]
    public bool HasNoThreshold { get; set; }

    [Parameter, EditorRequired]
    public PaginationResponse<YearlyEarningsListItemResponse>? Result { get; set; }

    [Parameter, EditorRequired]
    public bool IsLoading { get; set; }

    [Parameter, EditorRequired]
    public bool LoadFailed { get; set; }

    /// <summary>The expanded rows by bowler id.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyDictionary<string, OpenBowlerSources> Open { get; set; } = new Dictionary<string, OpenBowlerSources>();

    [Parameter, EditorRequired]
    public Func<int, string> PageHref { get; set; } = default!;

    [Parameter, EditorRequired]
    public EventCallback<string> OnFilterChanged { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnRetry { get; set; }

    [Parameter, EditorRequired]
    public EventCallback<string> OnToggle { get; set; }

    [Parameter, EditorRequired]
    public EventCallback<string> OnRetrySources { get; set; }

    // The sentence names the line only when this page draws one.
    private bool ShowsLine => _lineIndex is not null;

    private string SortedText
        => ShowsLine ? "Sorted by total. The red line marks the threshold." : "Sorted by total.";

    private string LineText
        => TaxEarningsDisplay.Money(ThresholdAmount ?? 0m) + " threshold. Bowlers above this line are at or over it.";

    protected override void OnParametersSet()
    {
        List<YearlyEarningsListItemResponse> items = Result is null ? [] : [.. Result.Items];
        _lineIndex = TaxEarningsDisplay.ThresholdLineBefore(items, Filter, ThresholdAmount);
        _rows = [.. items.Select((item, index) => new EarningsRow(item, index == _lineIndex))];
    }

    private static string DetailId(string bowlerId) => "earn-src-" + bowlerId;

    private static string? RowClass(YearlyEarningsListItemResponse item, bool isOpen)
    {
        var classes = (isOpen ? "earn-open " : string.Empty) + (item.LeftOutReasons.Count > 0 ? "earn-left" : string.Empty);
        return classes.Length == 0 ? null : classes.Trim();
    }

    private Task ChangeFilterAsync(string filter) => OnFilterChanged.InvokeAsync(filter);

    private sealed record EarningsRow(YearlyEarningsListItemResponse Item, bool LineBefore);
}
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/YearlyEarningsTable.razor.css
```css
.earn-toolbar {
    display: flex;
    flex-wrap: wrap;
    gap: 0.625rem;
    align-items: center;
    padding: 0.75rem 1rem;
    border-bottom: 1px solid var(--neba-border);
}

.earn-filter { width: auto; }
.earn-sorted { margin: 0 0 0 auto; font-size: 0.84375rem; }
.earn-scroll { overflow-x: auto; }
.earn-table { font-size: 0.875rem; }
.earn-num { text-align: right; font-variant-numeric: tabular-nums; }
.earn-empty { display: grid; gap: 0.75rem; justify-items: center; padding: 2.75rem 1.125rem; text-align: center; }
.earn-empty p { margin: 0; }
.earn-pager { padding: 0.625rem 1rem; border-top: 1px solid var(--neba-border); }

.earn-who {
    display: inline-flex;
    gap: 0.375rem;
    align-items: flex-start;
    padding: 0.125rem 0;
    border: 0;
    background: none;
    font: inherit;
    font-weight: 600;
    color: var(--neba-blue-700);
    text-align: left;
    cursor: pointer;
}

.earn-who:focus-visible { outline: 2px solid var(--neba-blue-500); outline-offset: 2px; }
.earn-who-text { display: grid; }
.earn-out { font-weight: 400; font-size: 0.78125rem; color: var(--neba-text-muted); }
.earn-no-ssn { color: #b00608; font-weight: 600; }
.earn-over { background: #e6e9fb; color: #2f3fbf; }

.earn-left > td { background: #fafbfc; }
.earn-open > td { background: rgba(62, 79, 217, 0.08); border-bottom-color: transparent; }
.earn-detail > td { background: #f7f8fe; padding: 0.25rem 0.75rem 0.875rem 2.375rem; }
.earn-detail:hover, .earn-line:hover { background: none; }

.earn-line > td { padding: 0; border-bottom: 0; background: none; }

.earn-line span {
    display: block;
    margin: 0.375rem 0;
    padding: 0.375rem 0.75rem 0.125rem;
    border-top: 2px dashed #b00608;
    font-size: 0.78125rem;
    font-weight: 600;
    color: #b00608;
}

/* neba-data-table's phone width. Bowler takes the room its short first column usually leaves (as centers-table). */
@media (max-width: 767px) {
    .earn-table {
        --neba-data-table-first-col: minmax(0, 2.4fr);
        --neba-data-table-detail-left: 1 / 3;
        --neba-data-table-detail-inset: 1rem;
    }

    .earn-table td:nth-child(4) .mgmt-pill { width: fit-content; }
}

/* The script sets tbody to block on phones; the colspan rows it skips must follow. */
.earn-table[data-compact="expandable"] tr.earn-line,
.earn-table[data-compact="expandable"] tr.earn-detail,
.earn-table[data-compact="expandable"] tr.earn-line > td,
.earn-table[data-compact="expandable"] tr.earn-detail > td {
    display: block;
}

.earn-table[data-compact="expandable"] tr.earn-detail > td { padding: 0.25rem 1rem 0.875rem; }
```

How this fits the phone script (`wwwroot/js/neba-data-table.js`): `handleClick` returns early for any `button`, so a tap on the name opens the sources and does not toggle the row. A tap elsewhere on the row toggles the secondary cells. Enter on the button goes to `handleKeydown` with the button as target. The button does not match `EXPANDABLE_ROW`, so the script does nothing and the button's own click fires. `enhanceTable` skips the line row and the detail row because their cell count (1) differs from the header (6).

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/BowlerEarningsSources.razor
```razor
@using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings

<div class="srcs">
    <DelayedSkeleton IsLoading="@(Sources.State == EarningsLoadState.Loading)" Label="Loading this bowler's earnings">
        <Skeleton><NebaSkeletonLoader Type="SkeletonType.Text" Rows="3" /></Skeleton>
        <ChildContent>
            @if (Sources.State == EarningsLoadState.NotFound)
            {
                <p role="status">This bowler is no longer here.</p>
            }
            else if (Sources.State == EarningsLoadState.Failed || Sources.Earnings is null)
            {
                <div class="mgmt-note mgmt-note-bad" role="alert">
                    <span>This bowler's earnings could not be loaded.</span>
                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnRetry">Try again</button>
                </div>
            }
            else if (Sources.Earnings.TournamentEarnings.Count == 0 && Sources.Earnings.SeriesPayoutEarnings.Count == 0)
            {
                <p class="mgmt-muted">No earnings this year.</p>
            }
            else
            {
                if (Sources.Earnings.TournamentEarnings.Count > 0)
                {
                    <h2 class="src-head">Tournaments</h2>
                    <ul class="src-list">
                        @foreach (var tournament in Sources.Earnings.TournamentEarnings)
                        {
                            <li @key="tournament.TournamentId">
                                <span>@tournament.TournamentName<span class="mgmt-muted mgmt-small">@TournamentNote(tournament)</span></span>
                                <b class="src-amount">@TaxEarningsDisplay.Money(tournament.Amount)</b>
                            </li>
                        }
                    </ul>
                }

                if (Sources.Earnings.SeriesPayoutEarnings.Count > 0)
                {
                    <h2 class="src-head">Series payouts</h2>
                    <ul class="src-list">
                        @foreach (var payout in Sources.Earnings.SeriesPayoutEarnings)
                        {
                            <li @key="payout.SeriesId">
                                <span>@payout.SeriesName<span class="mgmt-muted mgmt-small">@PayoutNote(payout)</span></span>
                                <b class="src-amount">@TaxEarningsDisplay.Money(payout.Amount)</b>
                            </li>
                        }
                    </ul>
                }
            }
        </ChildContent>
    </DelayedSkeleton>
</div>

@code {
    [Parameter, EditorRequired]
    public OpenBowlerSources Sources { get; set; } = OpenBowlerSources.Loading;

    [Parameter, EditorRequired]
    public EventCallback OnRetry { get; set; }

    private static string TournamentNote(TournamentEarningResponse tournament)
        => " ended " + TaxEarningsDisplay.Date(tournament.EndDate) + ", " + tournament.Place.ToOrdinal() + " place";

    private static string PayoutNote(SeriesPayoutEarningResponse payout)
        => " paid " + TaxEarningsDisplay.Date(payout.PayoutDate) + ", " + payout.Position.ToOrdinal() + " position";
}
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/BowlerEarningsSources.razor.css
```css
.src-head { margin: 0.5rem 0 0.25rem; font-size: 0.84375rem; font-weight: 700; }
.src-list { max-width: 640px; margin: 0; padding: 0; list-style: none; }

.src-list li {
    display: flex;
    justify-content: space-between;
    gap: 1rem;
    padding: 0.25rem 0;
    border-bottom: 1px dashed var(--neba-border);
    font-size: 0.875rem;
}

.src-amount { font-variant-numeric: tabular-nums; white-space: nowrap; }
```

### Module, Home and API client

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/TaxEarningsModule.cs
```csharp
using System.Globalization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

internal static class TaxEarningsModule
{
    public const string Route = "/management/tax/earnings";

    public const string Policy = "Permission:Tax.ViewReadiness";

    public static readonly ManagementModule Module = new()
    {
        Name = "1099 Earnings",
        Group = ManagementGroups.TaxReporting,
        Route = Route,
        Icon = "receipt_long",
        Permission = Permissions.ViewTaxReadiness,
    };

    /// <summary>The page's address. Leaves out the default filter and page; a null year means the current one.</summary>
    public static string Href(int? year, string filter = YearlyEarningsFilterValues.All, int page = 1)
    {
        List<string> query = [];

        if (year is { } value)
        {
            query.Add("year=" + value.ToString(CultureInfo.InvariantCulture));
        }

        if (!string.Equals(filter, YearlyEarningsFilterValues.All, StringComparison.Ordinal))
        {
            query.Add("filter=" + Uri.EscapeDataString(filter));
        }

        if (page > 1)
        {
            query.Add("page=" + page.ToString(CultureInfo.InvariantCulture));
        }

        return query.Count == 0 ? Route : Route + "?" + string.Join('&', query);
    }
}
```

#### src/Neba.Website.Server/Management/TaxReporting/Earnings/TaxEarningsWaitingWork.cs
```csharp
using ErrorOr;

using Neba.Api.Contracts.TaxReporting;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

internal sealed class TaxEarningsWaitingWork(ApiExecutor executor, ITaxReportingApi taxReportingApi) : IWaitingWorkSource
{
    private const string ApiName = "TaxReporting";

    public ManagementModule Owner => TaxEarningsModule.Module;

    public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        // The API owns the Eastern-time rule for which year is current.
        var years = await executor.ExecuteAsync(ApiName, "ListTaxYears", taxReportingApi.ListTaxYearsAsync, cancellationToken);

        if (years.IsError)
        {
            return years.Errors;
        }

        if (years.Value.Items.FirstOrDefault(year => year.IsCurrent) is not { } current)
        {
            return Error.Failure("TaxReporting.NoCurrentYear", "The API listed no current tax year.");
        }

        var counts = await executor.ExecuteAsync(
            ApiName, "GetYearlyEarningsCounts",
            ct => taxReportingApi.GetYearlyEarningsCountsAsync(current.Year, ct), cancellationToken);

        if (counts.IsError)
        {
            return counts.Errors;
        }

        IReadOnlyCollection<WaitingWork> lines =
        [
            new(counts.Value.AtOrOverWithoutSsnCount,
                "bowler at or over the 1099 threshold has no SSN on file",
                "bowlers at or over the 1099 threshold have no SSN on file",
                TaxEarningsModule.Href(current.Year, YearlyEarningsFilterValues.AtOrOverNoSsn)),
        ];

        return lines.ToErrorOr();
    }
}
```

#### src/Neba.Website.Server/Management/ManagementGroups.cs (diff)
```diff
     public const string Bowlers = "Bowlers";
 
+    public const string TaxReporting = "Tax Reporting";
+
     public const string System = "System";
```

#### src/Neba.Website.Server/Management/ManagementModuleCatalog.cs (diff)
```diff
 using Neba.Website.Server.Management.Bowlers.Addresses;
 using Neba.Website.Server.Management.BowlingCenters;
+using Neba.Website.Server.Management.TaxReporting.Earnings;
 using Neba.Website.Server.Management.Users;
@@
     private static readonly IReadOnlyCollection<ManagementModule> Registered =
-        [BowlerAddressesModule.Module, BowlingCentersModule.Module, UsersModule.Module];
+        [BowlerAddressesModule.Module, BowlingCentersModule.Module, TaxEarningsModule.Module, UsersModule.Module];
```
`ManagementSidebar` groups the modules in catalog order, with System kept apart. That gives Bowlers, then Bowling Centers (no group), then Tax Reporting, then System, which matches the mockup's sidebar.

#### src/Neba.Website.Server/Management/ManagementPortalConfiguration.cs (diff)
```diff
 using Neba.Website.Server.Management.Bowlers.Addresses;
+using Neba.Website.Server.Management.TaxReporting.Earnings;
 using Neba.Website.Server.Management.Users;
@@
             services.AddScoped<IWaitingWorkSource, BowlerAddressWaitingWork>();
+            services.AddScoped<IWaitingWorkSource, TaxEarningsWaitingWork>();
             services.AddScoped<IWaitingWorkSource, UserWaitingWork>();
```

#### src/Neba.Website.Server/Services/ApiServicesConfiguration.cs (diff)
```diff
 using Neba.Api.Contracts.Stats;
+using Neba.Api.Contracts.TaxReporting;
 using Neba.Api.Contracts.Tournaments;
@@
-    // Responses from these paths can hold addresses, tokens or recovery codes. The public /bowling-centers list is
-    // not one of them.
+    // Responses from these paths can hold addresses, tokens, recovery codes, or names beside earnings. The public
+    // /bowling-centers list is not one of them.
     private static bool CarriesPrivateData(Uri? uri)
@@
             || (path.StartsWith("/bowling-centers/", StringComparison.OrdinalIgnoreCase)
-                && path.EndsWith("/address", StringComparison.OrdinalIgnoreCase));
+                && path.EndsWith("/address", StringComparison.OrdinalIgnoreCase))
+            || path.Equals("/tax-years", StringComparison.OrdinalIgnoreCase)
+            || path.StartsWith("/tax-years/", StringComparison.OrdinalIgnoreCase);
     }
@@
             services.RegisterApiEndpoint<ISeriesApi>();
+            services.RegisterApiEndpoint<ITaxReportingApi>();
             services.RegisterApiEndpoint<ISecurityApi>(resilience: options =>
```
It uses the default resilience because every method is a GET, so no `DisableUnsafeRetries`.

#### src/Neba.Website.Server/wwwroot/neba_theme.css (diff, outside the plan's list)
```diff
 .mgmt-pill-warn { background: #fdf0dd; color: #b45309; }
+.mgmt-pill-bad { background: #fbe6e6; color: #b00608; }
```
Both the pill and the panel use it, so it is shared and belongs in the theme. The values match `.pill.bad` in `docs/design/management-portal/portal.css`. The info pill ("At or over") is used only in the table, so it stays scoped as `.earn-over`.

### Docs

- [x] `docs/help/1099-earnings.md` via the `help-documentation` skill once the page runs (screenshots), in the same commit as `HelpDocName="1099-earnings"` (otherwise the help button opens a missing doc). Embedded by glob; no csproj change. It covers: readiness only blocks filing; what each readiness check means; left-out bowlers; SSN on file is yes or no only.
- [x] `docs/help/management-portal.md`: a "Tax Reporting" section linking it.

### Tests and factories

New website tests use `[Component("Website.Management.TaxEarnings")]` (as the Addresses neighbours use `Website.Management.BowlerAddresses`); edited files keep their own component. No page test needs Bogus, so they use no seeds: every value an assertion depends on goes to `Create(...)`.

#### Response factories (`tests/Neba.TestFactory/TaxReporting/`)

`Create()` takes `BowlerId?`, `TournamentId?` and `SeriesId?` for ids (as `BowlerAddressListItemResponseFactory`), `ReadinessDetailResponseFactory` takes the public `SkippedResultReason?`, and other strings use the contract constants. `ReadinessCheckResponseFactory` copies the messages from `ReadinessCheckKind`; `seriesPlacementStale` is a warning and every other kind blocks. `TaxYearResponseFactory.SeededThreshold(year)` gives 2025 = 600, 2026 = 2,000, null otherwise.

##### tests/Neba.TestFactory/TaxReporting/TaxYearResponseFactory.cs
```csharp
using Neba.Api.Contracts.TaxReporting.ListTaxYears;

namespace Neba.TestFactory.TaxReporting;

public static class TaxYearResponseFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThresholdAmount = 2_000m; // the seeded 2026 row
    public const decimal Threshold2025 = 600m;          // the seeded 2025 row
    public const bool ValidIsCurrent = true;

    /// <summary>Pass <paramref name="noThreshold"/> for a year with no threshold row.</summary>
    public static TaxYearResponse Create(
        int? year = null,
        decimal? thresholdAmount = null,
        bool? noThreshold = null,
        bool? isCurrent = null)
        => new()
        {
            Year = year ?? ValidYear,
            ThresholdAmount = noThreshold == true ? null : thresholdAmount ?? ValidThresholdAmount,
            IsCurrent = isCurrent ?? ValidIsCurrent
        };

    /// <summary>The threshold the migration seeds for <paramref name="year"/>, or null.</summary>
    internal static decimal? SeededThreshold(int year)
        => year switch
        {
            2025 => Threshold2025,
            2026 => ValidThresholdAmount,
            _ => null
        };

    // Correlation: distinct consecutive years, newest first. Exactly one is current, and it is always 2026: either the
    // newest or the second (a scheduled tournament can list next year first). Thresholds follow the seeded rows.
    internal static IReadOnlyCollection<TaxYearResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var currentIndex = count > 1 ? faker.Random.Int(0, 1) : 0;
        var newest = ValidYear + currentIndex;

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var year = newest - i;
            var threshold = SeededThreshold(year);

            return Create(
                year: year,
                thresholdAmount: threshold,
                noThreshold: threshold is null,
                isCurrent: i == currentIndex);
        })];
    }

    public static IReadOnlyCollection<TaxYearResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/TaxYearDetailResponseFactory.cs
```csharp
using Neba.Api.Contracts.TaxReporting.GetTaxYear;

namespace Neba.TestFactory.TaxReporting;

public static class TaxYearDetailResponseFactory
{
    public const int ValidYear = TaxYearResponseFactory.ValidYear;
    public const decimal ValidThresholdAmount = TaxYearResponseFactory.ValidThresholdAmount;
    public const bool ValidIsCurrent = true;
    public const int ValidEarnerCount = 120;
    public const int ValidAtOrOverCount = 18;
    public const int ValidAtOrOverWithoutSsnCount = 4;
    public const int ValidLeftOutCount = 2;
    public const decimal ValidTotalEarnings = 96_450m;

    public static TaxYearDetailResponse Create(
        int? year = null,
        decimal? thresholdAmount = null,
        bool? noThreshold = null,
        bool? isCurrent = null,
        int? earnerCount = null,
        int? atOrOverCount = null,
        int? atOrOverWithoutSsnCount = null,
        int? leftOutCount = null,
        decimal? totalEarnings = null)
        => new()
        {
            Year = year ?? ValidYear,
            ThresholdAmount = noThreshold == true ? null : thresholdAmount ?? ValidThresholdAmount,
            IsCurrent = isCurrent ?? ValidIsCurrent,
            EarnerCount = earnerCount ?? ValidEarnerCount,
            AtOrOverCount = atOrOverCount ?? ValidAtOrOverCount,
            AtOrOverWithoutSsnCount = atOrOverWithoutSsnCount ?? ValidAtOrOverWithoutSsnCount,
            LeftOutCount = leftOutCount ?? ValidLeftOutCount,
            TotalEarnings = totalEarnings ?? ValidTotalEarnings
        };

    // Correlation: distinct years newest first from 2026, the first current; thresholds follow the seeded rows.
    // Counts: left-out <= earners; at-or-over <= earners - left-out (left-out bowlers never count as at or over);
    // no-SSN <= at-or-over. A year with no threshold has nobody at or over it.
    internal static IReadOnlyCollection<TaxYearDetailResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var year = ValidYear - i;
            var threshold = TaxYearResponseFactory.SeededThreshold(year);
            var earners = faker.Random.Int(0, 400);
            var leftOut = faker.Random.Int(0, Math.Min(earners, 5));
            var atOrOver = threshold is null ? 0 : faker.Random.Int(0, earners - leftOut);

            return Create(
                year: year,
                thresholdAmount: threshold,
                noThreshold: threshold is null,
                isCurrent: i == 0,
                earnerCount: earners,
                atOrOverCount: atOrOver,
                atOrOverWithoutSsnCount: faker.Random.Int(0, atOrOver),
                leftOutCount: leftOut,
                totalEarnings: earners == 0 ? 0m : Math.Round(faker.Random.Decimal(earners * 25m, earners * 1_000m), 2));
        })];
    }

    public static IReadOnlyCollection<TaxYearDetailResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/YearlyEarningsCountsResponseFactory.cs
```csharp
using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;

namespace Neba.TestFactory.TaxReporting;

public static class YearlyEarningsCountsResponseFactory
{
    public const int ValidYear = TaxYearResponseFactory.ValidYear;
    public const int ValidEarnerCount = 120;
    public const int ValidAtOrOverCount = 18;
    public const int ValidAtOrOverWithoutSsnCount = 4;
    public const int ValidLeftOutCount = 2;

    public static YearlyEarningsCountsResponse Create(
        int? year = null,
        int? earnerCount = null,
        int? atOrOverCount = null,
        int? atOrOverWithoutSsnCount = null,
        int? leftOutCount = null)
        => new()
        {
            Year = year ?? ValidYear,
            EarnerCount = earnerCount ?? ValidEarnerCount,
            AtOrOverCount = atOrOverCount ?? ValidAtOrOverCount,
            AtOrOverWithoutSsnCount = atOrOverWithoutSsnCount ?? ValidAtOrOverWithoutSsnCount,
            LeftOutCount = leftOutCount ?? ValidLeftOutCount
        };

    // Correlation: distinct years newest first; no-SSN <= at-or-over <= earners - left-out; left-out <= earners.
    internal static IReadOnlyCollection<YearlyEarningsCountsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var earners = faker.Random.Int(0, 400);
            var leftOut = faker.Random.Int(0, Math.Min(earners, 5));
            var atOrOver = faker.Random.Int(0, earners - leftOut);

            return Create(
                year: ValidYear - i,
                earnerCount: earners,
                atOrOverCount: atOrOver,
                atOrOverWithoutSsnCount: faker.Random.Int(0, atOrOver),
                leftOutCount: leftOut);
        })];
    }

    public static IReadOnlyCollection<YearlyEarningsCountsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/YearlyEarningsListItemResponseFactory.cs
```csharp
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.TestFactory.TaxReporting;

public static class YearlyEarningsListItemResponseFactory
{
    public const string ValidBowlerName = "Doe, John";
    public const decimal ValidTournamentPrizeMoney = 1_500m;
    public const decimal ValidSeriesPayouts = 750m;
    public const bool ValidHasSsnOnFile = true;

    // Total defaults to the sum of the parts; IsAtOrOverThreshold defaults to Total against the 2026 threshold
    // (2,250 >= 2,000), as the API sets it whether or not the bowler is left out.
    public static YearlyEarningsListItemResponse Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        decimal? tournamentPrizeMoney = null,
        decimal? seriesPayouts = null,
        decimal? total = null,
        bool? isAtOrOverThreshold = null,
        bool? hasSsnOnFile = null,
        IReadOnlyCollection<string>? leftOutReasons = null)
    {
        var id = bowlerId ?? BowlerId.New();
        var prizeMoney = tournamentPrizeMoney ?? ValidTournamentPrizeMoney;
        var payouts = seriesPayouts ?? ValidSeriesPayouts;
        var resolvedTotal = total ?? prizeMoney + payouts;

        return new()
        {
            BowlerId = id.Value.ToString(),
            BowlerName = bowlerName ?? ValidBowlerName,
            Total = resolvedTotal,
            TournamentPrizeMoney = prizeMoney,
            SeriesPayouts = payouts,
            IsAtOrOverThreshold = isAtOrOverThreshold ?? resolvedTotal >= TaxYearResponseFactory.ValidThresholdAmount,
            HasSsnOnFile = hasSsnOnFile ?? ValidHasSsnOnFile,
            LeftOutReasons = leftOutReasons ?? []
        };
    }

    // Correlation: Total = prize money + payouts; IsAtOrOverThreshold follows Total against 2,000; highest total first;
    // LeftOutReasons from LeftOutReasonValues, empty for most rows.
    internal static IReadOnlyCollection<YearlyEarningsListItemResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        string[][] reasonSets =
        [
            [], [], [], [], [],
            [LeftOutReasonValues.Deceased],
            [LeftOutReasonValues.OutsideUnitedStates],
            [LeftOutReasonValues.Deceased, LeftOutReasonValues.OutsideUnitedStates],
        ];

        var rows = Enumerable.Range(0, count).Select(_ =>
        {
            var prizeMoney = Math.Round(faker.Random.Decimal(0, 4_000), 2);
            var payouts = faker.Random.Bool(0.3f) ? Math.Round(faker.Random.Decimal(0, 2_000), 2) : 0m;

            return Create(
                bowlerId: new BowlerId(Ulid.BogusString(faker)),
                bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
                tournamentPrizeMoney: prizeMoney,
                seriesPayouts: payouts,
                hasSsnOnFile: faker.Random.Bool(0.7f),
                leftOutReasons: faker.PickRandom(reasonSets));
        }).ToList();

        return [.. rows.OrderByDescending(row => row.Total)];
    }

    public static IReadOnlyCollection<YearlyEarningsListItemResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```
Paged lists: `PaginationResponseFactory.Create(items: YearlyEarningsListItemResponseFactory.Bogus(25, 2601), totalItems: 30, pageNumber: 1)`.

##### tests/Neba.TestFactory/TaxReporting/TournamentEarningResponseFactory.cs
```csharp
using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Tournaments;

namespace Neba.TestFactory.TaxReporting;

public static class TournamentEarningResponseFactory
{
    public const string ValidTournamentName = TournamentFactory.ValidName;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 7);
    public const int ValidPlace = 1;
    public const decimal ValidAmount = 1_200m;

    public static TournamentEarningResponse Create(
        TournamentId? tournamentId = null,
        string? tournamentName = null,
        DateOnly? endDate = null,
        int? place = null,
        decimal? amount = null)
        => new()
        {
            TournamentId = (tournamentId ?? TournamentId.New()).Value.ToString(),
            TournamentName = tournamentName ?? ValidTournamentName,
            EndDate = endDate ?? ValidEndDate,
            Place = place ?? ValidPlace,
            Amount = amount ?? ValidAmount
        };

    // Correlation: end dates ascending through 2026, two weeks apart, as the API orders them.
    internal static IReadOnlyCollection<TournamentEarningResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var start = new DateOnly(2026, 1, 10);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            tournamentId: new TournamentId(Ulid.BogusString(faker)),
            tournamentName: faker.Random.Words(2),
            endDate: start.AddDays(i * 14),
            place: faker.Random.Int(1, 40),
            amount: Math.Round(faker.Random.Decimal(25, 2_500), 2)))];
    }

    public static IReadOnlyCollection<TournamentEarningResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/SeriesPayoutEarningResponseFactory.cs
```csharp
using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Series;

namespace Neba.TestFactory.TaxReporting;

public static class SeriesPayoutEarningResponseFactory
{
    public const string ValidSeriesName = SeriesFactory.ValidName;
    public static readonly DateOnly ValidPayoutDate = new(2026, 10, 4);
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 750m;

    public static SeriesPayoutEarningResponse Create(
        SeriesId? seriesId = null,
        string? seriesName = null,
        DateOnly? payoutDate = null,
        int? position = null,
        decimal? amount = null)
        => new()
        {
            SeriesId = (seriesId ?? SeriesId.New()).Value.ToString(),
            SeriesName = seriesName ?? ValidSeriesName,
            PayoutDate = payoutDate ?? ValidPayoutDate,
            Position = position ?? ValidPosition,
            Amount = amount ?? ValidAmount
        };

    // Correlation: payout dates ascending inside 2026.
    internal static IReadOnlyCollection<SeriesPayoutEarningResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var start = new DateOnly(2026, 3, 1);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            seriesId: new SeriesId(Ulid.BogusString(faker)),
            seriesName: faker.Random.Words(3),
            payoutDate: start.AddDays(i * 60),
            position: faker.Random.Int(1, 16),
            amount: Math.Round(faker.Random.Decimal(50, 2_000), 2)))];
    }

    public static IReadOnlyCollection<SeriesPayoutEarningResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/BowlerYearlyEarningsResponseFactory.cs
```csharp
using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.TestFactory.TaxReporting;

public static class BowlerYearlyEarningsResponseFactory
{
    public const string ValidBowlerName = YearlyEarningsListItemResponseFactory.ValidBowlerName;
    public const int ValidYear = TaxYearResponseFactory.ValidYear;

    public static BowlerYearlyEarningsResponse Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        int? year = null,
        IReadOnlyCollection<TournamentEarningResponse>? tournamentEarnings = null,
        IReadOnlyCollection<SeriesPayoutEarningResponse>? seriesPayoutEarnings = null)
        => new()
        {
            BowlerId = (bowlerId ?? BowlerId.New()).Value.ToString(),
            BowlerName = bowlerName ?? ValidBowlerName,
            Year = year ?? ValidYear,
            TournamentEarnings = tournamentEarnings ?? [TournamentEarningResponseFactory.Create()],
            SeriesPayoutEarnings = seriesPayoutEarnings ?? [SeriesPayoutEarningResponseFactory.Create()]
        };

    // Pattern B: each bowler's sources come from the shared faker. The child dates are all in 2026, the year here.
    internal static IReadOnlyCollection<BowlerYearlyEarningsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
            tournamentEarnings: TournamentEarningResponseFactory.Bogus(faker.Random.Int(0, 5), faker),
            seriesPayoutEarnings: SeriesPayoutEarningResponseFactory.Bogus(faker.Random.Int(0, 2), faker)))];
    }

    public static IReadOnlyCollection<BowlerYearlyEarningsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/ReadinessDetailResponseFactory.cs
```csharp
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Website.Server.Series;

namespace Neba.TestFactory.TaxReporting;

/// <summary>
/// A detail has one of three shapes, set by its check's kind: a skipped result row, a tournament's end date, or a
/// Series step and date. <see cref="Create"/> sets any field; the shaped creators give each kind's usual detail.
/// </summary>
public static class ReadinessDetailResponseFactory
{
    public const int ValidLegacyBowlerId = 204_512;
    public const string ValidBowlerName = YearlyEarningsListItemResponseFactory.ValidBowlerName;
    public const string ValidStep = PayoutSteps.Placement;
    public const int ValidRowCount = 1;
    public const int ValidDuplicateRowCount = 2;
    public const decimal ValidAmount = 150m;
    public static readonly DateOnly ValidSeriesDate = new(2026, 10, 4);
    public static readonly DateOnly ValidTournamentEndDate = new(2026, 6, 7);
    public static readonly SkippedResultReason ValidReason = SkippedResultReason.UnmappedBowler;

    public static ReadinessDetailResponse Create(
        int? legacyBowlerId = null,
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        string? step = null,
        SkippedResultReason? reason = null,
        int? rowCount = null,
        DateOnly? date = null,
        decimal? amount = null)
        => new()
        {
            LegacyBowlerId = legacyBowlerId,
            BowlerId = bowlerId?.Value.ToString(),
            BowlerName = bowlerName,
            Step = step,
            Reason = reason?.Name,
            RowCount = rowCount,
            Date = date,
            Amount = amount
        };

    /// <summary>
    /// A skipped row (skippedResultRows). An unmapped bowler has no website bowler, so no id or name; a duplicate
    /// has more than one row.
    /// </summary>
    public static ReadinessDetailResponse CreateSkippedRow(
        int? legacyBowlerId = null,
        SkippedResultReason? reason = null,
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        int? rowCount = null,
        decimal? amount = null)
    {
        var resolvedReason = reason ?? ValidReason;
        var linked = resolvedReason != SkippedResultReason.UnmappedBowler;

        return Create(
            legacyBowlerId: legacyBowlerId ?? ValidLegacyBowlerId,
            bowlerId: bowlerId ?? (linked ? BowlerId.New() : (BowlerId?)null),
            bowlerName: bowlerName ?? (linked ? ValidBowlerName : null),
            reason: resolvedReason,
            rowCount: rowCount ?? (resolvedReason == SkippedResultReason.DuplicateRows ? ValidDuplicateRowCount : ValidRowCount),
            amount: amount ?? ValidAmount);
    }

    /// <summary>A tournament's end date (tournamentNotFinished, resultsNotRecorded).</summary>
    public static ReadinessDetailResponse CreateTournamentEndDate(DateOnly? date = null)
        => Create(date: date ?? ValidTournamentEndDate);

    /// <summary>
    /// A Series step and its date (seriesPayoutNotSettled, seriesPlacementStale). seriesWithoutPlacement carries the
    /// date only: pass <paramref name="noStep"/>.
    /// </summary>
    public static ReadinessDetailResponse CreateSeriesStep(string? step = null, DateOnly? date = null, bool? noStep = null)
        => Create(step: noStep == true ? null : step ?? ValidStep, date: date ?? ValidSeriesDate);

    // Correlation: skipped rows only, distinct legacy ids in ascending order (the API's order); a linked bowler has an
    // id and a name, an unmapped one has neither; duplicates have 2-3 rows.
    internal static IReadOnlyCollection<ReadinessDetailResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var ids = UniquePool.Create(Enumerable.Range(200_000, Math.Max(count, 1) * 4), faker.Random.Int());
        var legacyIds = ids.GetNext(count).Order().ToList();
        var reasons = SkippedResultReason.List.ToArray();

        return [.. legacyIds.Select(legacyId =>
        {
            var reason = faker.PickRandom(reasons);
            var linked = reason != SkippedResultReason.UnmappedBowler;

            return CreateSkippedRow(
                legacyBowlerId: legacyId,
                reason: reason,
                bowlerId: linked ? new BowlerId(Ulid.BogusString(faker)) : null,
                bowlerName: linked ? $"{faker.Name.LastName()}, {faker.Name.FirstName()}" : null,
                rowCount: reason == SkippedResultReason.DuplicateRows ? faker.Random.Int(2, 3) : ValidRowCount,
                amount: Math.Round(faker.Random.Decimal(0, 2_000), 2));
        })];
    }

    public static IReadOnlyCollection<ReadinessDetailResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```
Note: in `CreateSkippedRow`, when the caller passes `UnmappedBowler` with no id, `bowlerId ?? null` stays null, so the id is left out.

##### tests/Neba.TestFactory/TaxReporting/ReadinessCheckResponseFactory.cs
```csharp
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Website.Server.Series;

namespace Neba.TestFactory.TaxReporting;

public static class ReadinessCheckResponseFactory
{
    public const string ValidKind = ReadinessCheckKindValues.ResultsNotRecorded;

    // A copy of ReadinessCheckKind's messages (internal to the API). The website shows Message as given, so the copy
    // only has to read like the API.
    private static readonly Dictionary<string, string> Messages = new(StringComparer.Ordinal)
    {
        [ReadinessCheckKindValues.NoThreshold] = "No threshold is set for this year.",
        [ReadinessCheckKindValues.TournamentNotFinished] = "This tournament is not finished.",
        [ReadinessCheckKindValues.ResultsNotRecorded] = "This tournament is finished, but its results are not recorded.",
        [ReadinessCheckKindValues.SeriesWithoutPlacement] =
            "This Series has no Placement Round, or its Placement tournament was cancelled, so its payout dates are unknown.",
        [ReadinessCheckKindValues.SeriesPayoutNotSettled] = "These Series payouts are not settled. The step named here is not Official.",
        [ReadinessCheckKindValues.SeriesPlacementStale] = "This Series' Placement Round is Official but marked stale. Review it.",
        [ReadinessCheckKindValues.SkippedResultRows] = "Some of this tournament's results could not be recorded on the website.",
    };

    // The API's order: checks sort by kind.
    private static readonly string[] KindOrder =
    [
        ReadinessCheckKindValues.NoThreshold,
        ReadinessCheckKindValues.TournamentNotFinished,
        ReadinessCheckKindValues.ResultsNotRecorded,
        ReadinessCheckKindValues.SeriesWithoutPlacement,
        ReadinessCheckKindValues.SeriesPayoutNotSettled,
        ReadinessCheckKindValues.SeriesPlacementStale,
        ReadinessCheckKindValues.SkippedResultRows,
    ];

    /// <summary>The message the API sends for <paramref name="kind"/>; the kind itself when unknown.</summary>
    public static string MessageFor(string kind)
        => Messages.GetValueOrDefault(kind, kind);

    /// <summary>Only a stale Placement Round is a warning; every other check blocks.</summary>
    public static string SeverityFor(string kind)
        => kind == ReadinessCheckKindValues.SeriesPlacementStale
            ? ReadinessSeverityValues.Warning
            : ReadinessSeverityValues.Blocking;

    // Severity and Message follow the kind unless passed. Subject and details default to none; pass them for a kind
    // that has them (see ReadinessDetailResponseFactory's shaped creators).
    public static ReadinessCheckResponse Create(
        string? kind = null,
        string? severity = null,
        string? message = null,
        string? subjectId = null,
        string? subjectName = null,
        IReadOnlyCollection<ReadinessDetailResponse>? details = null)
    {
        var resolvedKind = kind ?? ValidKind;

        return new()
        {
            Kind = resolvedKind,
            Severity = severity ?? SeverityFor(resolvedKind),
            Message = message ?? MessageFor(resolvedKind),
            SubjectId = subjectId,
            SubjectName = subjectName,
            Details = details ?? []
        };
    }

    // Correlation: sorted by kind as the API sends them. NoThreshold appears at most once and has no subject or
    // details. Tournament kinds carry the tournament and its end date; Series kinds carry the Series and a step
    // (none for seriesWithoutPlacement); skippedResultRows carries the tournament and 1-3 skipped rows.
    internal static IReadOnlyCollection<ReadinessCheckResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        string[] subjectKinds = [.. KindOrder.Skip(1)];

        var kinds = Enumerable.Range(0, count)
            .Select(i => i == 0 && faker.Random.Bool(0.2f) ? ReadinessCheckKindValues.NoThreshold : faker.PickRandom(subjectKinds))
            .OrderBy(kind => Array.IndexOf(KindOrder, kind))
            .ToList();

        return [.. kinds.Select(kind => kind switch
        {
            ReadinessCheckKindValues.NoThreshold => Create(kind: kind),
            ReadinessCheckKindValues.TournamentNotFinished or ReadinessCheckKindValues.ResultsNotRecorded => Create(
                kind: kind,
                subjectId: Ulid.BogusString(faker),
                subjectName: faker.Random.Words(2),
                details: [ReadinessDetailResponseFactory.CreateTournamentEndDate(
                    DateOnly.FromDateTime(faker.Date.Between(new DateTime(2026, 1, 3), new DateTime(2026, 12, 31))))]),
            ReadinessCheckKindValues.SkippedResultRows => Create(
                kind: kind,
                subjectId: Ulid.BogusString(faker),
                subjectName: faker.Random.Words(2),
                details: ReadinessDetailResponseFactory.Bogus(faker.Random.Int(1, 3), faker)),
            _ => Create(
                kind: kind,
                subjectId: Ulid.BogusString(faker),
                subjectName: faker.Random.Words(3),
                details: [ReadinessDetailResponseFactory.CreateSeriesStep(
                    step: kind == ReadinessCheckKindValues.SeriesPayoutNotSettled
                        ? faker.PickRandom(PayoutSteps.Placement, PayoutSteps.Finale)
                        : PayoutSteps.Placement,
                    date: DateOnly.FromDateTime(faker.Date.Between(new DateTime(2026, 1, 3), new DateTime(2026, 12, 31))),
                    noStep: kind == ReadinessCheckKindValues.SeriesWithoutPlacement)])
        })];
    }

    public static IReadOnlyCollection<ReadinessCheckResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

##### tests/Neba.TestFactory/TaxReporting/TaxYearReadinessResponseFactory.cs
```csharp
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;

namespace Neba.TestFactory.TaxReporting;

public static class TaxYearReadinessResponseFactory
{
    public const int ValidYear = TaxYearResponseFactory.ValidYear;

    // IsReady follows the checks unless passed: ready only when no check blocks. Create() is a ready year, no checks.
    public static TaxYearReadinessResponse Create(
        int? year = null,
        bool? isReady = null,
        IReadOnlyCollection<ReadinessCheckResponse>? checks = null)
    {
        IReadOnlyCollection<ReadinessCheckResponse> allChecks = checks ?? [];

        return new()
        {
            Year = year ?? ValidYear,
            IsReady = isReady ?? allChecks.All(check => check.Severity != ReadinessSeverityValues.Blocking),
            Checks = allChecks
        };
    }

    // Correlation: distinct years newest first; IsReady only when nothing blocks.
    internal static IReadOnlyCollection<TaxYearReadinessResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            year: ValidYear - i,
            checks: ReadinessCheckResponseFactory.Bogus(faker.Random.Int(0, 4), faker)))];
    }

    public static IReadOnlyCollection<TaxYearReadinessResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### Client, module, sidebar, policy and Home tests

##### tests/Neba.Website.Tests/Services/ApiServicesConfigurationTests.cs (diff)
```diff
 using Neba.Api.Contracts.Documents;
 using Neba.Api.Contracts.Security;
+using Neba.Api.Contracts.TaxReporting;
 using Neba.TestFactory.Attributes;
@@ AddApiServices_ShouldResolveRefitEndpoints
         var centersApi = provider.GetRequiredService<IBowlingCentersApi>();
         var lookupsApi = provider.GetRequiredService<IAddressLookupsApi>();
+        var taxReportingApi = provider.GetRequiredService<ITaxReportingApi>();

         // Assert
         documentsApi.ShouldNotBeNull();
         securityApi.ShouldNotBeNull();
         bowlersApi.ShouldNotBeNull();
         centersApi.ShouldNotBeNull();
         lookupsApi.ShouldNotBeNull();
+        taxReportingApi.ShouldNotBeNull();
     }
@@ ExceptionRedactor_ShouldClearBody_ForPrivateDataPaths
-    [Theory(DisplayName = "A failed response from an address or security path should lose its body")]
+    [Theory(DisplayName = "A failed response from an address, security or tax path should lose its body")]
     [InlineData("/bowlers?name=pell", TestDisplayName = "Bowler search")]
@@
     [InlineData("/security/refresh", TestDisplayName = "Refresh")]
+    [InlineData("/tax-years", TestDisplayName = "Tax years")]
+    [InlineData("/tax-years/2026", TestDisplayName = "Tax year")]
+    [InlineData("/tax-years/2026/earnings", TestDisplayName = "Yearly earnings")]
+    [InlineData("/tax-years/2026/earnings/counts", TestDisplayName = "Yearly earnings counts")]
+    [InlineData("/tax-years/2026/earnings/01JSTX1234567890ABCDEFGHJK", TestDisplayName = "A bowler's earnings")]
+    [InlineData("/tax-years/2026/readiness", TestDisplayName = "Readiness")]
     public async Task ExceptionRedactor_ShouldClearBody_ForPrivateDataPaths(string path)
```
The plan lists four rows. I added `/tax-years` and `/counts` because the plan puts both `/tax-years` and `/tax-years/` in `CarriesPrivateData`. Drop them if you want only the plan's four.

##### tests/Neba.Website.Tests/Services/ApiServicesTaxReportingClientTests.cs
```csharp
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Http.Resilience;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Services;

using Refit;

namespace Neba.Website.Tests.Services;

/// <summary>
/// The registered tax reporting client, run through the real factory pipeline on top of the service defaults, with
/// only the network replaced. It keeps the default resilience, so there is no timeout test.
/// </summary>
[UnitTest]
[Component("Website.Services")]
public sealed class ApiServicesTaxReportingClientTests : IDisposable
{
    private const int Year = 2026;
    private const string BowlerId = "01JSTX1234567890ABCDEFGHJK";
    private const string BowlerName = "Madeup, Pat";
    private const string Amount = "2345.67";

    private readonly NetworkStub _network = new();
    private readonly ServiceProvider _provider;

    public ApiServicesTaxReportingClientTests()
    {
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();

        // As AddServiceDefaults does for every client.
        services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler());

        services.AddApiServices(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["NebaApi:BaseUrl"] = "https://api.example.com" })
            .Build());

        // Refit sets its own primary handler per client, so the network is replaced after every client's setup.
        services.PostConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));

        services.PostConfigureAll<HttpStandardResilienceOptions>(options =>
        {
            options.Retry.Delay = TimeSpan.Zero;
            options.Retry.UseJitter = false;
        });

        _provider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _provider.Dispose();
        _network.Dispose();
    }

    private ITaxReportingApi Api => _provider.GetRequiredService<ITaxReportingApi>();

    private async Task<IApiResponse> CallAsync(string call)
    {
        var ct = TestContext.Current.CancellationToken;

        return call switch
        {
            "ListTaxYears" => await Api.ListTaxYearsAsync(ct),
            "GetTaxYear" => await Api.GetTaxYearAsync(Year, ct),
            "ListYearlyEarnings" => await Api.ListYearlyEarningsAsync(Year, YearlyEarningsFilterValues.AtOrOverNoSsn, 2, 25, ct),
            "GetYearlyEarningsCounts" => await Api.GetYearlyEarningsCountsAsync(Year, ct),
            "GetBowlerYearlyEarnings" => await Api.GetBowlerYearlyEarningsAsync(Year, BowlerId, ct),
            "GetTaxYearReadiness" => await Api.GetTaxYearReadinessAsync(Year, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(call), call, "Unknown call.")
        };
    }

    [Theory(DisplayName = "A failed tax read should be retried by one handler, not a stack of two")]
    [InlineData("ListTaxYears", TestDisplayName = "Tax years")]
    [InlineData("GetTaxYear", TestDisplayName = "Tax year")]
    [InlineData("ListYearlyEarnings", TestDisplayName = "Yearly earnings")]
    [InlineData("GetYearlyEarningsCounts", TestDisplayName = "Counts")]
    [InlineData("GetBowlerYearlyEarnings", TestDisplayName = "A bowler's earnings")]
    [InlineData("GetTaxYearReadiness", TestDisplayName = "Readiness")]
    public async Task SafeCall_ShouldRetryThreeTimes(string call)
    {
        // Arrange
        _network.Respond(HttpStatusCode.InternalServerError, "application/problem+json", "{}");

        // Act
        using var response = await CallAsync(call);

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
        _network.Requests.Count.ShouldBe(4);
    }

    [Theory(DisplayName = "Each tax call should reach its own address under /tax-years")]
    [InlineData("ListTaxYears", "/tax-years", TestDisplayName = "Tax years")]
    [InlineData("GetTaxYear", "/tax-years/2026", TestDisplayName = "Tax year")]
    [InlineData("ListYearlyEarnings", "/tax-years/2026/earnings?filter=atOrOverNoSsn&page=2&pageSize=25", TestDisplayName = "Yearly earnings")]
    [InlineData("GetYearlyEarningsCounts", "/tax-years/2026/earnings/counts", TestDisplayName = "Counts")]
    [InlineData("GetBowlerYearlyEarnings", "/tax-years/2026/earnings/" + BowlerId, TestDisplayName = "A bowler's earnings")]
    [InlineData("GetTaxYearReadiness", "/tax-years/2026/readiness", TestDisplayName = "Readiness")]
    public async Task Call_ShouldReachItsAddress(string call, string expected)
    {
        // Arrange
        // A 404 is never retried, so exactly one request goes out.
        _network.Respond(HttpStatusCode.NotFound, "application/problem+json", "{}");

        // Act
        using var response = await CallAsync(call);

        // Assert
        _network.Requests.ShouldHaveSingleItem().ShouldBe(expected);
    }

    [Theory(DisplayName = "A failed tax response should leave no name or amount in the error")]
    [InlineData("ListTaxYears", TestDisplayName = "Tax years")]
    [InlineData("GetTaxYear", TestDisplayName = "Tax year")]
    [InlineData("ListYearlyEarnings", TestDisplayName = "Yearly earnings")]
    [InlineData("GetYearlyEarningsCounts", TestDisplayName = "Counts")]
    [InlineData("GetBowlerYearlyEarnings", TestDisplayName = "A bowler's earnings")]
    [InlineData("GetTaxYearReadiness", TestDisplayName = "Readiness")]
    public async Task FailedCall_ShouldNotLeakPrivateData(string call)
    {
        // Arrange
        _network.Respond(HttpStatusCode.InternalServerError, "text/plain", BowlerName + " " + Amount);

        // Act
        using var response = await CallAsync(call);

        // Assert
        response.HasResponseError(out var error).ShouldBeTrue();
        error.Content.ShouldBeNull();
        error.ToString().ShouldNotContain(BowlerName);
        error.ToString().ShouldNotContain(Amount);
    }

    private sealed class NetworkStub : HttpMessageHandler
    {
        private HttpStatusCode _status = HttpStatusCode.OK;
        private string _mediaType = "application/json";
        private string _body = "{}";

        // The path and query of each request sent.
        public ConcurrentQueue<string> Requests { get; } = new();

        public void Respond(HttpStatusCode status, string mediaType, string body)
            => (_status, _mediaType, _body) = (status, mediaType, body);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Enqueue(request.RequestUri?.PathAndQuery ?? string.Empty);
            var content = new StringContent(_body, Encoding.UTF8);
            content.Headers.ContentType = new MediaTypeHeaderValue(_mediaType);

            return Task.FromResult(new HttpResponseMessage(_status) { Content = content, RequestMessage = request });
        }
    }
}
```
The plan asks only for the retry test. I added the address theory to pin `counts` and the query keys under the private paths, and the leak theory to check the redactor through the real pipeline. Drop either if you want the plan's scope only.


##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/TaxEarningsModuleTests.cs
```csharp
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxEarningsModuleTests
{
    [Fact(DisplayName = "1099 Earnings should be a registered module in the Tax Reporting group, opened by the view permission")]
    public void Catalog_ShouldRegisterTaxEarnings_WhenCreated()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var module = catalog.FindOwner(TaxEarningsModule.Route);

        // Assert
        module.ShouldBe(TaxEarningsModule.Module);
        module!.Name.ShouldBe("1099 Earnings");
        module.Group.ShouldBe("Tax Reporting");
        module.Group.ShouldBe(ManagementGroups.TaxReporting);
        module.Route.ShouldBe("/management/tax/earnings");
        module.Icon.ShouldBe("receipt_long");
        module.Permission.ShouldBe(Permissions.ViewTaxReadiness);
        catalog.FindOwner("/management/tax").ShouldBeNull();
    }

    [Fact(DisplayName = "The page's policy should be the Tax.ViewReadiness permission's")]
    public void Policy_ShouldMatchModulePermission_WhenDeclared()
    {
        // Arrange
        // Act
        const string policy = TaxEarningsModule.Policy;

        // Assert
        policy.ShouldBe(Permissions.ViewTaxReadiness.PolicyName);
        policy.ShouldBe(TaxEarningsModule.Module.Permission.PolicyName);
    }

    [Theory(DisplayName = "The page's address should hold only the year, filter and page that differ from the defaults")]
    [InlineData(null, YearlyEarningsFilterValues.All, 1, "/management/tax/earnings", TestDisplayName = "No year, all defaults")]
    [InlineData(2026, YearlyEarningsFilterValues.All, 1, "/management/tax/earnings?year=2026", TestDisplayName = "A year")]
    [InlineData(2026, YearlyEarningsFilterValues.AtOrOver, 1, "/management/tax/earnings?year=2026&filter=atOrOver", TestDisplayName = "A filter")]
    [InlineData(2026, YearlyEarningsFilterValues.All, 3, "/management/tax/earnings?year=2026&page=3", TestDisplayName = "A later page")]
    [InlineData(2025, YearlyEarningsFilterValues.AtOrOverNoSsn, 2, "/management/tax/earnings?year=2025&filter=atOrOverNoSsn&page=2", TestDisplayName = "All three")]
    [InlineData(null, YearlyEarningsFilterValues.LeftOut, 1, "/management/tax/earnings?filter=leftOut", TestDisplayName = "A filter with no year")]
    public void Href_ShouldBuildAddress_WhenGivenParts(int? year, string filter, int page, string expected)
    {
        // Arrange
        // Act
        var href = TaxEarningsModule.Href(year, filter, page);

        // Assert
        href.ShouldBe(expected);
    }

    [Fact(DisplayName = "Href's defaults should be all and the first page")]
    public void Href_ShouldUseAllAndFirstPage_WhenOnlyYearGiven()
    {
        // Arrange
        // Act
        var href = TaxEarningsModule.Href(2026);

        // Assert
        href.ShouldBe("/management/tax/earnings?year=2026");
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/TaxEarningsWaitingWorkTests.cs
```csharp
using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxEarningsWaitingWorkTests : IDisposable
{
    private const int CurrentYear = 2026;

    private readonly Mock<ITaxReportingApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly TaxEarningsWaitingWork _source;

    public TaxEarningsWaitingWorkTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _source = new TaxEarningsWaitingWork(
            new ApiExecutor(stopwatch.Object, new StubNavigationManager(), NullLogger<ApiExecutor>.Instance),
            _api.Object);
    }

    public void Dispose() => _responses.Dispose();

    // 2027 is listed first, so a source that took the newest year instead of IsCurrent would ask for the wrong one.
    private static CollectionResponse<TaxYearResponse> YearsWithCurrent2026() => new()
    {
        Items =
        [
            TaxYearResponseFactory.Create(year: 2027, noThreshold: true, isCurrent: false),
            TaxYearResponseFactory.Create(year: CurrentYear, isCurrent: true),
            TaxYearResponseFactory.Create(year: 2025, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false),
        ]
    };

    private void SetupYears(IApiResponse<CollectionResponse<TaxYearResponse>> response)
        => _api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);

    private void SetupCounts(IApiResponse<YearlyEarningsCountsResponse> response)
        => _api.Setup(x => x.GetYearlyEarningsCountsAsync(CurrentYear, It.IsAny<CancellationToken>())).ReturnsAsync(response);

    [Fact(DisplayName = "Home should count the year the API marks current, not the newest listed")]
    public async Task GetAsync_ShouldCountCurrentYear_WhenAnotherYearIsNewest()
    {
        // Arrange
        SetupYears(_responses.Ok(YearsWithCurrent2026()));
        SetupCounts(_responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: CurrentYear, atOrOverWithoutSsnCount: 3)));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        _source.Owner.ShouldBe(TaxEarningsModule.Module);
        result.IsError.ShouldBeFalse();
        result.Value.ShouldHaveSingleItem().Count.ShouldBe(3);
        _api.Verify(x => x.GetYearlyEarningsCountsAsync(CurrentYear, It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(x => x.GetYearlyEarningsCountsAsync(It.Is<int>(year => year != CurrentYear), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "Home's line should count the bowlers at or over the threshold with no SSN, in singular or plural")]
    [InlineData(1, "bowler at or over the 1099 threshold has no SSN on file", TestDisplayName = "One")]
    [InlineData(4, "bowlers at or over the 1099 threshold have no SSN on file", TestDisplayName = "Several")]
    [InlineData(0, "bowlers at or over the 1099 threshold have no SSN on file", TestDisplayName = "None, a line Home drops")]
    public async Task GetAsync_ShouldReturnOneLine_WhenCountsLoad(int withoutSsn, string text)
    {
        // Arrange
        SetupYears(_responses.Ok(YearsWithCurrent2026()));
        SetupCounts(_responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: CurrentYear, atOrOverWithoutSsnCount: withoutSsn)));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        var line = result.Value.ShouldHaveSingleItem();
        line.Count.ShouldBe(withoutSsn);
        line.Text.ShouldBe(text);
    }

    [Fact(DisplayName = "Home's line should link to the current year's at-or-over, no-SSN list")]
    public async Task GetAsync_ShouldLinkToNoSsnFilter_WhenCountsLoad()
    {
        // Arrange
        SetupYears(_responses.Ok(YearsWithCurrent2026()));
        SetupCounts(_responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: CurrentYear)));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.Value.ShouldHaveSingleItem().Href.ShouldBe("/management/tax/earnings?year=2026&filter=atOrOverNoSsn");
    }

    [Fact(DisplayName = "A failed year list should be an error, and the counts should never be asked")]
    public async Task GetAsync_ShouldReturnError_WhenYearsFail()
    {
        // Arrange
        SetupYears(_responses.Failed<CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        _api.Verify(x => x.GetYearlyEarningsCountsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "A failed count should be an error, not zero lines")]
    public async Task GetAsync_ShouldReturnError_WhenCountsFail()
    {
        // Arrange
        SetupYears(_responses.Ok(YearsWithCurrent2026()));
        SetupCounts(_responses.Failed<YearlyEarningsCountsResponse>(HttpStatusCode.InternalServerError));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }

    [Theory(DisplayName = "With no current year Home should get an error, and the counts should never be asked")]
    [InlineData(0, TestDisplayName = "No years")]
    [InlineData(3, TestDisplayName = "Years, none current")]
    public async Task GetAsync_ShouldReturnError_WhenNoYearIsCurrent(int yearCount)
    {
        // Arrange
        SetupYears(_responses.Ok(new CollectionResponse<TaxYearResponse>
        {
            Items = [.. Enumerable.Range(0, yearCount)
                .Select(i => TaxYearResponseFactory.Create(year: CurrentYear - i, isCurrent: false))]
        }));

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        _api.Verify(x => x.GetYearlyEarningsCountsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Home's cancellation should reach both calls")]
    public async Task GetAsync_ShouldPassCancellation_WhenCalled()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var years = _responses.Ok(YearsWithCurrent2026());
        var counts = _responses.Ok(YearlyEarningsCountsResponseFactory.Create(year: CurrentYear));
        CancellationToken yearsToken = default;
        CancellationToken countsToken = default;
        _api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .Callback<CancellationToken>(token => yearsToken = token)
            .ReturnsAsync(years);
        _api.Setup(x => x.GetYearlyEarningsCountsAsync(CurrentYear, It.IsAny<CancellationToken>()))
            .Callback<int, CancellationToken>((_, token) => countsToken = token)
            .ReturnsAsync(counts);

        // Act
        await _source.GetAsync(source.Token);
        await source.CancelAsync();

        // Assert
        yearsToken.IsCancellationRequested.ShouldBeTrue();
        countsToken.IsCancellationRequested.ShouldBeTrue();
    }
}
```

##### tests/Neba.Website.Tests/Layout/ManagementSidebarTests.cs (diff: add after `Render_ShouldLeaveOutSystem_WhenPersonHasNothingInIt`)
```diff
+    [Fact(DisplayName = "Someone who may view tax readiness should see Tax Reporting with 1099 Earnings, before System")]
+    public void Render_ShouldShowTaxReporting_WhenPersonMayViewTaxReadiness()
+    {
+        // Arrange
+        UseRealCatalog();
+
+        // Act
+        var cut = Render(Permissions.ViewTaxReadiness, Permissions.GetUsers);
+
+        // Assert
+        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Tax Reporting", "System"]);
+        cut.FindAll("a").Select(link => link.GetAttribute("href"))
+            .ShouldBe(["management", "management/tax/earnings", "management/users"]);
+        cut.Find("a[href='management/tax/earnings']").TextContent.ShouldContain("1099 Earnings");
+    }
+
     [Theory(DisplayName = "Should mark the current page, and Home only on Home itself")]
```

##### tests/Neba.Website.Tests/Management/ManagementPortalPolicyTests.cs (diff)
```diff
-    [Fact(DisplayName = "The portal should register the Addresses source for Home, one per request")]
-    public void AddManagementPortal_ShouldRegisterAddressSource_WhenCalled()
+    [Fact(DisplayName = "The portal should register Home's sources in module order, one per request")]
+    public void AddManagementPortal_ShouldRegisterWaitingWorkSources_WhenCalled()
     {
@@
         sources.Select(source => source.ImplementationType).ShouldBe(
         [
             typeof(Neba.Website.Server.Management.Bowlers.Addresses.BowlerAddressWaitingWork),
+            typeof(Neba.Website.Server.Management.TaxReporting.Earnings.TaxEarningsWaitingWork),
             typeof(Neba.Website.Server.Management.Users.UserWaitingWork),
         ]);
@@
     [InlineData("BowlingCenters.ViewCenters", TestDisplayName = "Bowling Centers")]
+    [InlineData("Tax.ViewReadiness", TestDisplayName = "1099 Earnings")]
     [InlineData("System.GetUsers", TestDisplayName = "Users")]
```

##### tests/Neba.Website.Tests/Management/ManagementModuleCatalogTests.cs (diff)
```diff
             ("Addresses", "Bowlers", "/management/bowlers/addresses", "home_pin", Permissions.ViewBowlerAddresses),
             ("Bowling Centers", null, "/management/bowling-centers", "domain", Permissions.ViewBowlingCenters),
+            ("1099 Earnings", "Tax Reporting", "/management/tax/earnings", "receipt_long", Permissions.ViewTaxReadiness),
             ("Users", "System", "/management/users", "group", Permissions.GetUsers),
```
`Modules_ShouldBeComplete_WhenRegistered` covers the new module with no edit. This file's made-up `Tax` module at `/management/tax` lives in its own catalog, so it does not clash.

#### Page and component tests (bUnit)

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/TaxEarningsHost.cs
```csharp
using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

/// <summary>
/// Renders the 1099 Earnings page against a strict ITaxReportingApi. ApiExecutor turns a call with no setup into a
/// Failure, so every call the page makes has a default: 2026 (current) and 2025, each year's figures, a ready year and
/// an empty list. Tests replace what they need.
/// </summary>
internal sealed class TaxEarningsHost : IDisposable
{
    public const int CurrentYear = 2026;
    public const int PriorYear = 2025;

    public const string YearPicker = "select[aria-label='Tax year']";
    public const string FilterSelect = "select[aria-label=Show]";
    public const string Pill = "button.ready-toggle";
    public const string RowButton = "button.earn-who";
    public const string HeaderLine = ".page-head p";

    private const int PageSize = 25;

    public TaxEarningsHost()
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton<HelpDocumentService>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        SetupYears(
            TaxYearResponseFactory.Create(year: CurrentYear, isCurrent: true),
            TaxYearResponseFactory.Create(year: PriorYear, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false));

        Api.Setup(x => x.GetTaxYearAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, CancellationToken _) => Task.FromResult(Responses.Ok(year == PriorYear
                ? TaxYearDetailResponseFactory.Create(year: year, thresholdAmount: TaxYearResponseFactory.Threshold2025)
                : TaxYearDetailResponseFactory.Create(year: year))));

        SetupReadiness(year => Task.FromResult(Responses.Ok(TaxYearReadinessResponseFactory.Create(year: year))));
        SetupRows();
    }

    public BunitContext Ctx { get; } = new();

    public Mock<ITaxReportingApi> Api { get; } = new(MockBehavior.Strict);

    public ApiResponses Responses { get; } = new();

    public NavigationManager Navigation => Ctx.Services.GetRequiredService<NavigationManager>();

    /// <summary>Every navigation, newest first, with its options (replace or push).</summary>
    public IEnumerable<NavigationHistory> History => ((BunitNavigationManager)Navigation).History;

    public List<(int Year, string? Filter, int Page, CancellationToken Token)> ListCalls { get; } = [];

    public List<(int Year, CancellationToken Token)> ReadinessCalls { get; } = [];

    public List<int> SummaryCalls { get; } = [];

    public List<(int Year, string BowlerId, CancellationToken Token)> SourceCalls { get; } = [];

    public void SetupYears(params TaxYearResponse[] years)
        => SetupYearAnswers(Responses.Ok(new CollectionResponse<TaxYearResponse> { Items = years }));

    /// <summary>The year loads return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupYearAnswers(params IApiResponse<CollectionResponse<TaxYearResponse>>[] responses)
    {
        var queue = new Queue<IApiResponse<CollectionResponse<TaxYearResponse>>>(responses);
        Api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public void SetupSummary(TaxYearDetailResponse summary) => SetupSummary(summary.Year, Responses.Ok(summary));

    /// <summary>The figures for <paramref name="year"/> return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupSummary(int year, params IApiResponse<TaxYearDetailResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<TaxYearDetailResponse>>(responses);
        Api.Setup(x => x.GetTaxYearAsync(year, It.IsAny<CancellationToken>()))
            .Returns((int asked, CancellationToken _) =>
            {
                SummaryCalls.Add(asked);
                return Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek());
            });
    }

    public void SetupReadiness(Func<int, Task<IApiResponse<TaxYearReadinessResponse>>> respond)
        => Api.Setup(x => x.GetTaxYearReadinessAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, CancellationToken token) =>
            {
                ReadinessCalls.Add((year, token));
                return respond(year);
            });

    /// <summary>Readiness returns <paramref name="responses"/> in order, then repeats the last.</summary>
    public void SetupReadiness(params IApiResponse<TaxYearReadinessResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<TaxYearReadinessResponse>>(responses);
        SetupReadiness(_ => Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek()));
    }

    public void SetupLists(
        Func<int, string?, int, Task<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>>> respond)
        => Api.Setup(x => x.ListYearlyEarningsAsync(
                It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<int>(), PageSize, It.IsAny<CancellationToken>()))
            .Returns((int year, string? filter, int page, int _, CancellationToken token) =>
            {
                ListCalls.Add((year, filter, page, token));
                return respond(year, filter, page);
            });

    /// <summary>Every list call returns these rows as the only page.</summary>
    public void SetupRows(params YearlyEarningsListItemResponse[] rows)
    {
        var response = Responses.Ok(PaginationResponseFactory.Create<YearlyEarningsListItemResponse>(rows));
        SetupLists((_, _, _) => Task.FromResult(response));
    }

    /// <summary>Every list call returns these rows on the page it asked for, out of <paramref name="totalItems"/>.</summary>
    public void SetupPages(int totalItems, params YearlyEarningsListItemResponse[] rows)
        => SetupLists((_, _, page) => Task.FromResult(Responses.Ok(
            PaginationResponseFactory.Create<YearlyEarningsListItemResponse>(rows, totalItems: totalItems, pageNumber: page))));

    /// <summary>The source loads of <paramref name="bowlerId"/> return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupSources(string bowlerId, params IApiResponse<BowlerYearlyEarningsResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<BowlerYearlyEarningsResponse>>(responses);
        SetupSources(bowlerId, () => Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek()));
    }

    public void SetupSources(YearlyEarningsListItemResponse row) => SetupSources(row.BowlerId, Responses.Ok(SourcesFor(row)));

    public void SetupSources(string bowlerId, Func<Task<IApiResponse<BowlerYearlyEarningsResponse>>> respond)
        => Api.Setup(x => x.GetBowlerYearlyEarningsAsync(It.IsAny<int>(), bowlerId, It.IsAny<CancellationToken>()))
            .Returns((int year, string id, CancellationToken token) =>
            {
                SourceCalls.Add((year, id, token));
                return respond();
            });

    /// <summary>Renders at the page's address with <paramref name="query"/>, such as "?year=2026&amp;filter=leftOut".</summary>
    public IRenderedComponent<YearlyEarnings> Render(string query = "")
    {
        Navigation.NavigateTo(TaxEarningsModule.Route + query);

        return Ctx.Render<YearlyEarnings>();
    }

    public static YearlyEarningsListItemResponse Row(
        string name = YearlyEarningsListItemResponseFactory.ValidBowlerName, decimal? total = null)
        => YearlyEarningsListItemResponseFactory.Create(bowlerName: name, total: total);

    public static BowlerYearlyEarningsResponse SourcesFor(YearlyEarningsListItemResponse row)
        => BowlerYearlyEarningsResponseFactory.Create(bowlerId: new BowlerId(row.BowlerId), bowlerName: row.BowlerName);

    public static TaxYearReadinessResponse NotReady(int year)
        => TaxYearReadinessResponseFactory.Create(
            year: year,
            checks: [ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.TournamentNotFinished, subjectName: "Spring Open")]);

    public void Dispose()
    {
        Ctx.Dispose();
        Responses.Dispose();
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/YearlyEarningsTests.cs
```csharp
using System.Globalization;
using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.TaxReporting.Earnings;

using Refit;

using static Neba.Website.Tests.Management.AddressPageActions;
using static Neba.Website.Tests.Management.TaxReporting.Earnings.TaxEarningsHost;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    // ---- The address ----

    [Theory(DisplayName = "The address should decide the year, filter and page the list asks for")]
    [InlineData("", 2026, YearlyEarningsFilterValues.All, 1, TestDisplayName = "No query: the current year, all, page one")]
    [InlineData("?year=2025&filter=nonsense", 2025, YearlyEarningsFilterValues.All, 1, TestDisplayName = "Unknown filter")]
    [InlineData("?year=2026&page=-3", 2026, YearlyEarningsFilterValues.All, 1, TestDisplayName = "Negative page")]
    [InlineData("?year=2026&page=0", 2026, YearlyEarningsFilterValues.All, 1, TestDisplayName = "Page zero")]
    [InlineData("?year=2025&filter=leftOut&page=2", 2025, YearlyEarningsFilterValues.LeftOut, 2, TestDisplayName = "Known filter and page")]
    public void Load_ShouldAskForYearFilterAndPage_WhenAddressNamesThem(string query, int year, string filter, int page)
    {
        // Arrange
        _host.SetupPages(totalItems: 60, Row());

        // Act
        var cut = _host.Render(query);

        // Assert
        cut.WaitForAssertion(() => _host.ListCalls.ShouldNotBeEmpty());
        var call = _host.ListCalls[0];
        call.Year.ShouldBe(year);
        call.Filter.ShouldBe(filter);
        call.Page.ShouldBe(page);
    }

    [Theory(DisplayName = "A year outside 2000 to 2100 should say there is no such year, link to the current one and call nothing")]
    [InlineData(1999, TestDisplayName = "Before 2000")]
    [InlineData(2101, TestDisplayName = "After 2100")]
    public void Load_ShouldSayNoSuchYear_WhenYearIsOutOfRange(int year)
    {
        // Arrange
        var text = year.ToString(CultureInfo.InvariantCulture);

        // Act
        var cut = _host.Render("?year=" + text);

        // Assert
        cut.Find(".earn-state[role=status] p").TextContent.ShouldBe("There is no tax year " + text + ".");
        var link = cut.Find(".earn-state a");
        link.TextContent.ShouldBe("Go to the current year");
        link.GetAttribute("href").ShouldBe("/management/tax/earnings");
        cut.FindAll(YearPicker).ShouldBeEmpty();
        cut.FindAll(Pill).ShouldBeEmpty();
        cut.FindAll(HeaderLine).ShouldBeEmpty();
        _host.Api.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "A year in the address that the API does not list should be added to the picker in order")]
    public void Picker_ShouldAddAddressYear_WhenNotListed()
    {
        // Arrange
        _host.SetupYears(
            TaxYearResponseFactory.Create(year: 2026, isCurrent: true),
            TaxYearResponseFactory.Create(year: 2024, noThreshold: true, isCurrent: false));

        // Act
        var cut = _host.Render("?year=2025");

        // Assert
        cut.WaitForAssertion(() => _host.ListCalls.ShouldNotBeEmpty());
        cut.FindAll(YearPicker + " option").Select(option => option.TextContent).ShouldBe(["2026 (current)", "2025", "2024"]);
        _host.ListCalls[0].Year.ShouldBe(2025);
    }

    [Fact(DisplayName = "With no year in the address the page should use the year the API marks current and leave the address alone")]
    public void Load_ShouldUseCurrentYear_WhenAnotherYearIsNewest()
    {
        // Arrange
        _host.SetupYears(
            TaxYearResponseFactory.Create(year: 2027, noThreshold: true, isCurrent: false),
            TaxYearResponseFactory.Create(year: 2026, isCurrent: true),
            TaxYearResponseFactory.Create(year: 2025, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false));

        // Act
        var cut = _host.Render();

        // Assert
        cut.WaitForAssertion(() => _host.ListCalls.ShouldNotBeEmpty());
        _host.ListCalls[0].Year.ShouldBe(2026);
        _host.ReadinessCalls.ShouldHaveSingleItem().Year.ShouldBe(2026);
        _host.Navigation.Uri.ShouldEndWith("/management/tax/earnings");
    }

    [Fact(DisplayName = "With no year in the address, failed years should offer to try again and then load the current year")]
    public async Task Load_ShouldOfferRetry_WhenYearsFailWithNoYear()
    {
        // Arrange
        _host.SetupYearAnswers(
            _host.Responses.Failed<CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(new CollectionResponse<TaxYearResponse> { Items = [TaxYearResponseFactory.Create()] }));
        var cut = _host.Render();
        await cut.WaitForAssertionAsync(() => cut.Find(".earn-state[role=alert] p").TextContent.ShouldBe("The tax years could not be loaded."));
        _host.ListCalls.ShouldBeEmpty();

        // Act
        await cut.Find(".earn-state[role=alert] button").ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => _host.ListCalls.ShouldHaveSingleItem().Year.ShouldBe(2026));
        cut.FindAll(".earn-state").ShouldBeEmpty();
    }

    [Theory(DisplayName = "With no year in the address and none current, the page should say so")]
    [InlineData(0, TestDisplayName = "No years")]
    [InlineData(2, TestDisplayName = "Years, none current")]
    public void Load_ShouldSayNoCurrentYear_WhenNoneIsCurrent(int count)
    {
        // Arrange
        _host.SetupYears([.. Enumerable.Range(0, count).Select(i => TaxYearResponseFactory.Create(year: 2026 - i, isCurrent: false))]);

        // Act
        var cut = _host.Render();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".earn-state[role=alert] p").TextContent.ShouldBe("The current tax year could not be found."));
        _host.ListCalls.ShouldBeEmpty();
    }

    [Fact(DisplayName = "With a year in the address, failed years should leave only that year in a disabled picker and still load the list")]
    public void Picker_ShouldShowOnlyAddressYear_WhenYearsFail()
    {
        // Arrange
        _host.SetupYearAnswers(_host.Responses.Failed<CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError));
        _host.SetupRows(Row("Adams, Amy"));

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(RowButton).Count.ShouldBe(1));
        var picker = cut.Find(YearPicker);
        picker.HasAttribute("disabled").ShouldBeTrue();
        picker.QuerySelectorAll("option").Select(option => option.TextContent).ShouldBe(["2026"]);
    }

    [Fact(DisplayName = "A page past the end should be replaced by the last page, keeping the year and filter")]
    public void Load_ShouldReplaceWithLastPage_WhenPageIsPastTheEnd()
    {
        // Arrange
        var past = _host.Responses.Ok(PaginationResponseFactory.Create<YearlyEarningsListItemResponse>([], totalItems: 30, pageNumber: 9));
        var last = _host.Responses.Ok(PaginationResponseFactory.Create<YearlyEarningsListItemResponse>([Row()], totalItems: 30, pageNumber: 2));
        _host.SetupLists((_, _, page) => Task.FromResult(page == 9 ? past : last));

        // Act
        var cut = _host.Render("?year=2026&filter=atOrOver&page=9");

        // Assert
        cut.WaitForAssertion(() => _host.ListCalls.Select(call => call.Page).ShouldBe([9, 2]));
        _host.Navigation.Uri.ShouldEndWith("/management/tax/earnings?year=2026&filter=atOrOver&page=2");
        _host.History.ShouldContain(entry =>
            entry.Uri.EndsWith("?year=2026&filter=atOrOver&page=2", StringComparison.Ordinal) && entry.Options.ReplaceHistoryEntry);
    }

    [Fact(DisplayName = "A late past-the-end answer should not pull the person back after they have left the page")]
    public async Task Leave_ShouldNotNavigate_WhenListAnswersAfterLeaving()
    {
        // Arrange
        var pending = new TaskCompletionSource<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>>();
        _host.SetupLists((_, _, _) => pending.Task);
        var cut = _host.Render("?year=2026&page=9");
        await cut.WaitForAssertionAsync(() => _host.ListCalls.ShouldHaveSingleItem());
        await cut.InvokeAsync(() => _host.Navigation.NavigateTo("/management"));

        // Act
        await cut.InvokeAsync(() => pending.SetResult(_host.Responses.Ok(
            PaginationResponseFactory.Create<YearlyEarningsListItemResponse>([], totalItems: 30, pageNumber: 9))));
        await cut.InvokeAsync(() => { }); // the page's continuation is queued on the renderer before this

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management");
        _host.History.ShouldNotContain(entry => entry.Options.ReplaceHistoryEntry);
        _host.ListCalls.ShouldHaveSingleItem();
    }

    // ---- Controls that write the address ----

    [Fact(DisplayName = "Picking a year should write it to the address, keep the filter and go back to page one")]
    public async Task Picker_ShouldWriteYearToAddress_WhenChanged()
    {
        // Arrange
        _host.SetupPages(totalItems: 100, Row());
        var cut = _host.Render("?year=2026&filter=leftOut&page=3");
        await cut.WaitForAssertionAsync(() => _host.ListCalls.ShouldNotBeEmpty());

        // Act
        await cut.Find(YearPicker).ChangeAsync(new ChangeEventArgs { Value = "2025" });

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/tax/earnings?year=2025&filter=leftOut");
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Year.ShouldBe(2025));
        _host.ListCalls[^1].Filter.ShouldBe(YearlyEarningsFilterValues.LeftOut);
        _host.ListCalls[^1].Page.ShouldBe(1);
    }

    [Theory(DisplayName = "Picking a filter should write it to the address with the resolved year and go back to page one")]
    [InlineData("?year=2025&page=3", YearlyEarningsFilterValues.AtOrOverNoSsn, "?year=2025&filter=atOrOverNoSsn", TestDisplayName = "From a later page")]
    [InlineData("", YearlyEarningsFilterValues.AtOrOver, "?year=2026&filter=atOrOver", TestDisplayName = "From no year: the current year is written")]
    [InlineData("?year=2026&filter=leftOut&page=2", YearlyEarningsFilterValues.All, "?year=2026", TestDisplayName = "Back to all: the filter is left out")]
    public async Task Filter_ShouldWriteFilterToAddress_WhenChanged(string start, string filter, string expected)
    {
        // Arrange
        _host.SetupPages(totalItems: 100, Row());
        var cut = _host.Render(start);
        await cut.WaitForAssertionAsync(() => _host.ListCalls.ShouldNotBeEmpty());

        // Act
        await cut.Find(FilterSelect).ChangeAsync(new ChangeEventArgs { Value = filter });

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/tax/earnings" + expected);
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Filter.ShouldBe(filter));
        _host.ListCalls[^1].Page.ShouldBe(1);
    }

    [Fact(DisplayName = "The pager should link to the pages around this one, keeping the year and filter")]
    public void Pager_ShouldLinkWithYearAndFilter_WhenThereAreMorePages()
    {
        // Arrange
        _host.SetupPages(totalItems: 60, Row());

        // Act
        var cut = _host.Render("?year=2026&filter=atOrOver&page=2");

        // Assert
        cut.WaitForAssertion(() => cut.Find("nav.mgmt-pager[aria-label='Earnings pages']"));
        cut.FindAll("nav.mgmt-pager a").Select(link => link.GetAttribute("href")).ShouldBe(
        [
            "/management/tax/earnings?year=2026&filter=atOrOver",
            "/management/tax/earnings?year=2026&filter=atOrOver&page=3",
        ]);
    }

    // ---- Header (the folded-in summary) ----

    [Theory(DisplayName = "The header should count the bowlers at or over the threshold and those with no SSN")]
    [InlineData(18, 4, 2000, "18 bowlers at or over the $2,000.00 threshold, 4 with no SSN on file", TestDisplayName = "Several")]
    [InlineData(1, 1, 600, "1 bowler at or over the $600.00 threshold, 1 with no SSN on file", TestDisplayName = "One")]
    [InlineData(1250, 1001, 600, "1,250 bowlers at or over the $600.00 threshold, 1,001 with no SSN on file", TestDisplayName = "Thousands")]
    public void Header_ShouldDescribeYear_WhenFiguresLoad(int atOrOver, int withoutSsn, int threshold, string expected)
    {
        // Arrange
        _host.SetupSummary(TaxYearDetailResponseFactory.Create(
            year: 2026, thresholdAmount: threshold, earnerCount: 2_000, atOrOverCount: atOrOver, atOrOverWithoutSsnCount: withoutSsn));

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.Find(HeaderLine).TextContent.ShouldBe(expected));
    }

    [Fact(DisplayName = "A year with no threshold should say so in the header")]
    public void Header_ShouldSayNoThreshold_WhenYearHasNone()
    {
        // Arrange
        _host.SetupSummary(TaxYearDetailResponseFactory.Create(year: 2026, noThreshold: true, atOrOverCount: 0, atOrOverWithoutSsnCount: 0));

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.Find(HeaderLine).TextContent.ShouldBe("No threshold set for 2026"));
    }

    [Fact(DisplayName = "Failed figures should say so in the header, keep the list, and reload on Reload figures")]
    public async Task Header_ShouldOfferReload_WhenFiguresFail()
    {
        // Arrange
        _host.SetupSummary(2026,
            _host.Responses.Failed<TaxYearDetailResponse>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(TaxYearDetailResponseFactory.Create(year: 2026)));
        _host.SetupRows(Row("Adams, Amy"));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(HeaderLine).TextContent.ShouldBe("The figures for 2026 did not load."));
        cut.FindAll(RowButton).Count.ShouldBe(1);
        cut.Find(FilterSelect + " option").TextContent.ShouldBe("All with earnings");

        // Act
        await ClickAsync(cut, "Reload figures");

        // Assert
        await cut.WaitForAssertionAsync(() =>
            cut.Find(HeaderLine).TextContent.ShouldBe("18 bowlers at or over the $2,000.00 threshold, 4 with no SSN on file"));
        _host.SummaryCalls.ShouldBe([2026, 2026]);
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == "Reload figures");
    }

    [Fact(DisplayName = "Filter labels should carry the year's counts")]
    public void Filter_ShouldLabelWithCounts_WhenFiguresLoad()
    {
        // Arrange
        _host.SetupSummary(TaxYearDetailResponseFactory.Create(
            year: 2026, earnerCount: 1_250, atOrOverCount: 18, atOrOverWithoutSsnCount: 4, leftOutCount: 2));

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.Find(FilterSelect + " option").TextContent.ShouldBe("All with earnings (1,250)"));
        var options = cut.FindAll(FilterSelect + " option");
        options.Select(option => option.TextContent).ShouldBe(
            ["All with earnings (1,250)", "At or over threshold (18)", "At or over, no SSN (4)", "Left out (2)"]);
        options.Select(option => option.GetAttribute("value")).ShouldBe(
        [
            YearlyEarningsFilterValues.All, YearlyEarningsFilterValues.AtOrOver,
            YearlyEarningsFilterValues.AtOrOverNoSsn, YearlyEarningsFilterValues.LeftOut,
        ]);
    }

    // ---- Page furniture ----

    [Fact(DisplayName = "The page should have its title, heading, policy, help doc and a phone-ready table")]
    public void Render_ShouldNameParts_WhenShown()
    {
        // Arrange
        _host.SetupRows(Row());

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.Find("table"));
        var title = cut.FindComponent<PageTitle>().Instance.ChildContent!;
        _host.Ctx.Render(title).Markup.Trim().ShouldBe("1099 Earnings - BowlNEBA");
        cut.Find("h1").TextContent.ShouldBe("1099 Earnings");
        cut.FindComponent<ManagementPageHeader>().Instance.HelpDocName.ShouldBe("1099-earnings");
        cut.Find("table").ClassList.ShouldContain("neba-data-table");
        cut.FindAll("table thead th").Select(header => header.TextContent).ShouldBe(
            ["Bowler", "Total", "SSN on file", "Threshold", "Tournament prize money", "Series payouts"]);
        typeof(YearlyEarnings)
            .GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()
            .ShouldHaveSingleItem().Policy.ShouldBe(TaxEarningsModule.Policy);
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/YearlyEarningsListTests.cs
```csharp
using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

using Refit;

using static Neba.Website.Tests.Management.TaxReporting.Earnings.TaxEarningsHost;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsListTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "A row from the API should show the bowler's name and total")]
    public void Row_ShouldShowNameAndTotal_WhenListLoads()
    {
        // Arrange
        _host.SetupRows(YearlyEarningsListItemResponseFactory.Create(
            bowlerName: "Adams, Amy", tournamentPrizeMoney: 2_000m, seriesPayouts: 345.67m));

        // Act
        var cut = _host.Render("?year=2026");

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(RowButton).Count.ShouldBe(1));
        cut.Find(".earn-who-text").TextContent.Trim().ShouldStartWith("Adams, Amy");
        cut.Find("tbody tr td.earn-num b").TextContent.ShouldBe("$2,345.67");
    }

    [Theory(DisplayName = "An empty list should say why in the filter's own words, with no table or pager")]
    [InlineData(YearlyEarningsFilterValues.All, "No bowler has earnings in 2026 yet.", TestDisplayName = "All")]
    [InlineData(YearlyEarningsFilterValues.AtOrOver, "No bowler is at or over the threshold.", TestDisplayName = "At or over")]
    [InlineData(YearlyEarningsFilterValues.AtOrOverNoSsn, "Every bowler at or over the threshold has an SSN on file.", TestDisplayName = "At or over, no SSN")]
    [InlineData(YearlyEarningsFilterValues.LeftOut, "No bowler with earnings is left out.", TestDisplayName = "Left out")]
    public void Empty_ShouldSayWhy_WhenListHasNoRows(string filter, string text)
    {
        // Arrange
        _host.SetupRows();

        // Act
        var cut = _host.Render("?year=2026&filter=" + filter);

        // Assert
        cut.WaitForAssertion(() => cut.Find(".earn-empty b").TextContent.ShouldBe(text));
        cut.FindAll("table").ShouldBeEmpty();
        cut.FindAll("nav.mgmt-pager").ShouldBeEmpty();
    }

    [Theory(DisplayName = "An empty at-or-over list in a year with no threshold should say there is no threshold")]
    [InlineData(false, TestDisplayName = "Known from the figures")]
    [InlineData(true, TestDisplayName = "Figures failed: known from the year list")]
    public void Empty_ShouldSayNoThreshold_WhenYearHasNone(bool figuresFail)
    {
        // Arrange
        _host.SetupYears(TaxYearResponseFactory.Create(year: 2026, noThreshold: true, isCurrent: true));
        _host.SetupSummary(2026, figuresFail
            ? _host.Responses.Failed<TaxYearDetailResponse>(HttpStatusCode.InternalServerError)
            : _host.Responses.Ok(TaxYearDetailResponseFactory.Create(year: 2026, noThreshold: true, atOrOverCount: 0, atOrOverWithoutSsnCount: 0)));
        _host.SetupRows();

        // Act
        var cut = _host.Render("?year=2026&filter=atOrOver");

        // Assert
        cut.WaitForAssertion(() =>
            cut.Find(".earn-empty b").TextContent.ShouldBe("No threshold set for this year, so no bowler is over it."));
    }

    [Fact(DisplayName = "A failed list should offer to try again, in fixed words")]
    public async Task List_ShouldOfferRetry_WhenItFails()
    {
        // Arrange
        var failed = _host.Responses.Failed<PaginationResponse<YearlyEarningsListItemResponse>>(HttpStatusCode.InternalServerError);
        var worked = _host.Responses.Ok(PaginationResponseFactory.Create<YearlyEarningsListItemResponse>([Row("Adams, Amy")]));
        var queue = new Queue<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>>([failed, worked]);
        _host.SetupLists((_, _, _) => Task.FromResult(queue.Dequeue()));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() =>
            cut.Find(".earn-empty[role=alert] p").TextContent.ShouldBe("The earnings could not be loaded."));
        cut.FindAll("nav.mgmt-pager").ShouldBeEmpty();

        // Act
        await cut.Find(".earn-empty[role=alert] button").ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(RowButton).Count.ShouldBe(1));
        _host.ListCalls.Count.ShouldBe(2);
        cut.FindAll(".earn-empty").ShouldBeEmpty();
    }

    [Theory(DisplayName = "The threshold line should show only on All with earnings")]
    [InlineData(YearlyEarningsFilterValues.All, true, "Sorted by total. The red line marks the threshold.", TestDisplayName = "All")]
    [InlineData(YearlyEarningsFilterValues.AtOrOver, false, "Sorted by total.", TestDisplayName = "At or over")]
    [InlineData(YearlyEarningsFilterValues.LeftOut, false, "Sorted by total.", TestDisplayName = "Left out")]
    public void Line_ShouldShowOnlyOnAll_WhenThresholdIsSet(string filter, bool hasLine, string sorted)
    {
        // Arrange
        _host.SetupRows(Row("Adams, Amy", total: 2_500m), Row("Baker, Bo", total: 1_800m));

        // Act
        var cut = _host.Render("?year=2026&filter=" + filter);

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(RowButton).Count.ShouldBe(2));
        cut.FindAll("tbody tr").Select(row => row.ClassList.Contains("earn-line"))
            .ShouldBe(hasLine ? [false, true, false] : [false, false]);
        cut.Find(".earn-sorted").TextContent.ShouldBe(sorted);
    }

    [Fact(DisplayName = "With the figures failed, the line should use the year list's threshold")]
    public void Line_ShouldUseYearListThreshold_WhenFiguresFail()
    {
        // Arrange
        _host.SetupSummary(2025, _host.Responses.Failed<TaxYearDetailResponse>(HttpStatusCode.InternalServerError));
        _host.SetupRows(
            YearlyEarningsListItemResponseFactory.Create(bowlerName: "Adams, Amy", total: 700m, isAtOrOverThreshold: true),
            YearlyEarningsListItemResponseFactory.Create(bowlerName: "Baker, Bo", total: 500m, isAtOrOverThreshold: false));

        // Act
        var cut = _host.Render("?year=2025");

        // Assert
        cut.WaitForAssertion(() => cut.Find("tr.earn-line").TextContent.Trim()
            .ShouldBe("$600.00 threshold. Bowlers above this line are at or over it."));
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/YearlyEarningsReadinessTests.cs
```csharp
using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

using Refit;

using static Neba.Website.Tests.Management.TaxReporting.Earnings.TaxEarningsHost;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

/// <summary>Readiness as the page runs it: its own load, its own retry, and the pill that opens the panel.</summary>
[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsReadinessTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "A readiness check that never finishes should not hold up the list, which shows as soon as it answers")]
    public async Task Readiness_ShouldNotHoldUpList_WhenItNeverFinishes()
    {
        // Arrange
        var never = new TaskCompletionSource<IApiResponse<TaxYearReadinessResponse>>();
        _host.SetupReadiness(_ => never.Task);
        var list = new TaskCompletionSource<IApiResponse<PaginationResponse<YearlyEarningsListItemResponse>>>();
        _host.SetupLists((_, _, _) => list.Task);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => _host.ListCalls.ShouldHaveSingleItem());

        // Act
        await cut.InvokeAsync(() => list.SetResult(_host.Responses.Ok(
            PaginationResponseFactory.Create<YearlyEarningsListItemResponse>([Row("Adams, Amy")]))));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(RowButton).Count.ShouldBe(1));
        cut.Find(Pill + " .sr-only").TextContent.ShouldBe("Readiness is loading");
        cut.Find(HeaderLine).TextContent.ShouldStartWith("18 bowlers at or over");
    }

    [Fact(DisplayName = "A year change should cancel the old year's readiness call and ignore its late answer")]
    public async Task YearChange_ShouldIgnoreOldReadiness_WhenItAnswersLate()
    {
        // Arrange
        var late = new TaskCompletionSource<IApiResponse<TaxYearReadinessResponse>>();
        var ready2025 = _host.Responses.Ok(TaxYearReadinessResponseFactory.Create(year: 2025));
        _host.SetupReadiness(year => year == 2026 ? late.Task : Task.FromResult(ready2025));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => _host.ReadinessCalls.ShouldHaveSingleItem());
        await cut.Find(YearPicker).ChangeAsync(new ChangeEventArgs { Value = "2025" });
        await cut.WaitForAssertionAsync(() => cut.Find(Pill + " .mgmt-pill").TextContent.ShouldBe("Ready"));

        // Act
        await cut.InvokeAsync(() => late.SetResult(_host.Responses.Ok(NotReady(2026))));
        await cut.InvokeAsync(() => { });

        // Assert
        _host.ReadinessCalls[0].Year.ShouldBe(2026);
        _host.ReadinessCalls[0].Token.IsCancellationRequested.ShouldBeTrue();
        cut.Find(Pill + " .mgmt-pill").TextContent.ShouldBe("Ready");
        cut.Markup.ShouldNotContain("Not ready");
        cut.Markup.ShouldNotContain("Spring Open");
    }

    [Fact(DisplayName = "The pill should open and close the readiness panel it names")]
    public async Task Pill_ShouldToggleNamedPanel_WhenClicked()
    {
        // Arrange
        _host.SetupReadiness(_host.Responses.Ok(NotReady(2026)));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(Pill + " .mgmt-pill").TextContent.ShouldBe("Not ready: 1 check"));
        cut.Find("#tax-readiness").HasAttribute("hidden").ShouldBeTrue();
        cut.Find(Pill).GetAttribute("aria-controls").ShouldBe("tax-readiness");

        // Act
        await cut.Find(Pill).ClickAsync(new MouseEventArgs());

        // Assert
        cut.Find("#tax-readiness").HasAttribute("hidden").ShouldBeFalse();
        cut.Find(Pill).GetAttribute("aria-expanded").ShouldBe("true");
        cut.Find("#tax-readiness li.ready-check b").TextContent.ShouldBe("Spring Open");
    }

    [Fact(DisplayName = "Failed readiness should say so on the pill and load again from the panel's Try again")]
    public async Task Readiness_ShouldOfferRetry_WhenItFails()
    {
        // Arrange
        _host.SetupReadiness(
            _host.Responses.Failed<TaxYearReadinessResponse>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(TaxYearReadinessResponseFactory.Create(year: 2026)));
        _host.SetupRows(Row("Adams, Amy"));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(Pill + " .mgmt-pill").TextContent.ShouldBe("Readiness did not load"));
        cut.FindAll(RowButton).Count.ShouldBe(1);
        await cut.Find(Pill).ClickAsync(new MouseEventArgs());

        // Act
        await cut.Find("#tax-readiness .ready-failed button").ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(Pill + " .mgmt-pill").TextContent.ShouldBe("Ready"));
        _host.ReadinessCalls.Count.ShouldBe(2);
        cut.Find("#tax-readiness .ready-title b").TextContent.ShouldBe("2026 is ready to file");
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/BowlerEarningsSourcesTests.cs
```csharp
using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

using Refit;

using static Neba.Website.Tests.Management.TaxReporting.Earnings.TaxEarningsHost;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

/// <summary>A bowler's sources: drawn by the component, and loaded by the page when a row opens.</summary>
[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class BowlerEarningsSourcesTests : IDisposable
{
    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    private IRenderedComponent<BowlerEarningsSources> RenderSources(OpenBowlerSources sources, Action? onRetry = null)
        => _host.Ctx.Render<BowlerEarningsSources>(parameters => parameters
            .Add(p => p.Sources, sources)
            .Add(p => p.OnRetry, onRetry ?? (() => { })));

    private static OpenBowlerSources Loaded(BowlerYearlyEarningsResponse earnings) => new(EarningsLoadState.Loaded, earnings);

    // ---- The component ----

    [Fact(DisplayName = "Sources should list tournaments then Series payouts with dates, place, position and cents")]
    public void Sources_ShouldListBothKinds_WhenBowlerHasThem()
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(
            tournamentEarnings: [TournamentEarningResponseFactory.Create(
                tournamentName: "Spring Open", endDate: new DateOnly(2026, 6, 7), place: 3, amount: 1_200m)],
            seriesPayoutEarnings: [SeriesPayoutEarningResponseFactory.Create(
                seriesName: "Fall Series", payoutDate: new DateOnly(2026, 10, 4), position: 2, amount: 750.5m)]);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Tournaments", "Series payouts"]);
        var items = cut.FindAll(".src-list li");
        items.Count.ShouldBe(2);
        items[0].QuerySelector("span")!.TextContent.ShouldBe("Spring Open ended Jun 7, 2026, 3rd place");
        items[0].QuerySelector(".src-amount")!.TextContent.ShouldBe("$1,200.00");
        items[1].QuerySelector("span")!.TextContent.ShouldBe("Fall Series paid Oct 4, 2026, 2nd position");
        items[1].QuerySelector(".src-amount")!.TextContent.ShouldBe("$750.50");
    }

    [Theory(DisplayName = "Place should read as an ordinal")]
    [InlineData(1, "1st", TestDisplayName = "1st")]
    [InlineData(2, "2nd", TestDisplayName = "2nd")]
    [InlineData(3, "3rd", TestDisplayName = "3rd")]
    [InlineData(4, "4th", TestDisplayName = "4th")]
    [InlineData(11, "11th", TestDisplayName = "11th")]
    [InlineData(12, "12th", TestDisplayName = "12th")]
    [InlineData(13, "13th", TestDisplayName = "13th")]
    [InlineData(21, "21st", TestDisplayName = "21st")]
    [InlineData(22, "22nd", TestDisplayName = "22nd")]
    public void Sources_ShouldOrdinalizePlace_WhenShown(int place, string ordinal)
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(
            tournamentEarnings: [TournamentEarningResponseFactory.Create(place: place)], seriesPayoutEarnings: []);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.Find(".src-list li span").TextContent.ShouldEndWith(", " + ordinal + " place");
    }

    [Theory(DisplayName = "Only the kinds the bowler has should get a heading")]
    [InlineData(true, false, "Tournaments", TestDisplayName = "Tournaments only")]
    [InlineData(false, true, "Series payouts", TestDisplayName = "Series payouts only")]
    public void Sources_ShouldHeadOnlyKindsPresent_WhenOneIsEmpty(bool hasTournaments, bool hasPayouts, string heading)
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(
            tournamentEarnings: hasTournaments ? [TournamentEarningResponseFactory.Create()] : [],
            seriesPayoutEarnings: hasPayouts ? [SeriesPayoutEarningResponseFactory.Create()] : []);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.FindAll("h2").Select(h => h.TextContent).ShouldBe([heading]);
        cut.FindAll(".src-list li").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A bowler with no sources should say no earnings this year")]
    public void Sources_ShouldSayNoEarnings_WhenBothAreEmpty()
    {
        // Arrange
        var earnings = BowlerYearlyEarningsResponseFactory.Create(tournamentEarnings: [], seriesPayoutEarnings: []);

        // Act
        var cut = RenderSources(Loaded(earnings));

        // Assert
        cut.Find("p.mgmt-muted").TextContent.ShouldBe("No earnings this year.");
        cut.FindAll("h2").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A bowler who is gone should say so, with no retry")]
    public void Sources_ShouldSayGone_WhenNotFound()
    {
        // Arrange
        // Act
        var cut = RenderSources(new OpenBowlerSources(EarningsLoadState.NotFound));

        // Assert
        cut.Find("p[role=status]").TextContent.ShouldBe("This bowler is no longer here.");
        cut.FindAll("button").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Sources that did not load should offer to try again")]
    [InlineData(EarningsLoadState.Failed, TestDisplayName = "Failed")]
    [InlineData(EarningsLoadState.Loaded, TestDisplayName = "Loaded with no body")]
    public async Task Sources_ShouldOfferRetry_WhenNotLoaded(EarningsLoadState state)
    {
        // Arrange
        var retries = 0;
        var cut = RenderSources(new OpenBowlerSources(state), () => retries++);
        cut.Find("[role=alert] span").TextContent.ShouldBe("This bowler's earnings could not be loaded.");

        // Act
        await cut.Find("[role=alert] button").ClickAsync(new MouseEventArgs());

        // Assert
        retries.ShouldBe(1);
    }

    [Fact(DisplayName = "Loading sources should show nothing at first, then a named skeleton")]
    public void Sources_ShouldShowSkeleton_WhenLoading()
    {
        // Arrange
        // Act
        var cut = RenderSources(OpenBowlerSources.Loading);

        // Assert
        cut.FindAll(".src-list, [role=alert], p").ShouldBeEmpty();
        cut.WaitForElement("[aria-label=\"Loading this bowler's earnings\"]");
    }

    // ---- The page opening a row ----

    [Fact(DisplayName = "The name should be a button that names its detail row and says whether it is open")]
    public async Task Row_ShouldExposeExpandedState_WhenOpened()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton).GetAttribute("aria-expanded").ShouldBe("false"));
        cut.Find(RowButton).GetAttribute("aria-controls").ShouldBe("earn-src-" + row.BowlerId);
        cut.FindAll("tr.earn-detail").ShouldBeEmpty();

        // Act
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));
        cut.Find(RowButton).GetAttribute("aria-expanded").ShouldBe("true");
        var detail = cut.Find("tr.earn-detail");
        detail.Id.ShouldBe("earn-src-" + row.BowlerId);
        var cell = detail.QuerySelectorAll("td").ShouldHaveSingleItem();
        cell.GetAttribute("colspan").ShouldBe("6");
    }

    [Fact(DisplayName = "An open row should load its sources once, not on every render")]
    public async Task Row_ShouldLoadOnce_WhileOpen()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));

        // Act
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));
        await cut.Find(Pill).ClickAsync(new MouseEventArgs()); // a render that has nothing to do with the row

        // Assert
        _host.SourceCalls.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            call => call.Year.ShouldBe(2026),
            call => call.BowlerId.ShouldBe(row.BowlerId));
        cut.FindAll("tr.earn-detail").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Closing and opening a row again should close its detail and load once more")]
    public async Task Row_ShouldLoadAgain_WhenClosedAndReopened()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));

        // Act
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        var closed = cut.FindAll("tr.earn-detail").Count;
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());

        // Assert
        closed.ShouldBe(0);
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));
        _host.SourceCalls.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "Several rows should stay open at once")]
    public async Task Row_ShouldOpenSeveral_WhenEachIsClicked()
    {
        // Arrange
        var first = Row("Adams, Amy");
        var second = Row("Baker, Bo");
        _host.SetupRows(first, second);
        _host.SetupSources(first);
        _host.SetupSources(second);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.FindAll(RowButton).Count.ShouldBe(2));

        // Act
        await cut.FindAll(RowButton)[0].ClickAsync(new MouseEventArgs());
        await cut.FindAll(RowButton)[1].ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll("tr.earn-detail .src-list").Count.ShouldBe(2));
        cut.FindAll("tr.earn-detail").Select(detail => detail.Id)
            .ShouldBe(["earn-src-" + first.BowlerId, "earn-src-" + second.BowlerId]);
    }

    [Fact(DisplayName = "A bowler the API no longer has should say so in the open row")]
    public async Task Row_ShouldSayGone_WhenSourcesAreNotFound()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row.BowlerId, _host.Responses.Failed<BowlerYearlyEarningsResponse>(HttpStatusCode.NotFound));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));

        // Act
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() =>
            cut.Find("tr.earn-detail p[role=status]").TextContent.ShouldBe("This bowler is no longer here."));
    }

    [Fact(DisplayName = "Failed sources should load again from the row's Try again")]
    public async Task Row_ShouldRetrySources_WhenTheyFail()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row.BowlerId,
            _host.Responses.Failed<BowlerYearlyEarningsResponse>(HttpStatusCode.InternalServerError),
            _host.Responses.Ok(SourcesFor(row)));
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail [role=alert]"));

        // Act
        await cut.Find("tr.earn-detail [role=alert] button").ClickAsync(new MouseEventArgs());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));
        _host.SourceCalls.Count.ShouldBe(2);
        cut.Find(RowButton).GetAttribute("aria-expanded").ShouldBe("true");
    }

    [Fact(DisplayName = "A filter change should close the open rows")]
    public async Task Filter_ShouldCloseOpenRows_WhenChanged()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        _host.SetupSources(row);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));
        await cut.Find(RowButton).ClickAsync(new MouseEventArgs());
        await cut.WaitForAssertionAsync(() => cut.Find("tr.earn-detail .src-list"));

        // Act
        await cut.Find(FilterSelect).ChangeAsync(new ChangeEventArgs { Value = "leftOut" });

        // Assert
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Filter.ShouldBe("leftOut"));
        cut.FindAll("tr.earn-detail").ShouldBeEmpty();
        cut.Find(RowButton).GetAttribute("aria-expanded").ShouldBe("false");
    }

    [Fact(DisplayName = "A year change should cancel a row's loading sources and drop their late answer")]
    public async Task YearChange_ShouldCancelOpenSources_WhenTheyAnswerLate()
    {
        // Arrange
        var row = Row("Adams, Amy");
        _host.SetupRows(row);
        var pending = new TaskCompletionSource<IApiResponse<BowlerYearlyEarningsResponse>>();
        _host.SetupSources(row.BowlerId, () => pending.Task);
        var cut = _host.Render("?year=2026");
        await cut.WaitForAssertionAsync(() => cut.Find(RowButton));
        var opening = cut.Find(RowButton).ClickAsync(new MouseEventArgs()); // finishes only when the sources answer
        await cut.WaitForAssertionAsync(() => _host.SourceCalls.ShouldHaveSingleItem());

        // Act
        await cut.Find(YearPicker).ChangeAsync(new ChangeEventArgs { Value = "2025" });
        await cut.WaitForAssertionAsync(() => _host.ListCalls[^1].Year.ShouldBe(2025));
        await cut.InvokeAsync(() => pending.SetResult(_host.Responses.Ok(SourcesFor(row))));
        await opening;

        // Assert
        _host.SourceCalls.ShouldHaveSingleItem().Token.IsCancellationRequested.ShouldBeTrue();
        cut.FindAll("tr.earn-detail").ShouldBeEmpty();
        cut.Find(RowButton).GetAttribute("aria-expanded").ShouldBe("false");
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/YearlyEarningsTableTests.cs
```csharp
using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsTableTests : IDisposable
{
    private const decimal Threshold = 2_000m;
    private const string DataRows = "tbody tr:not(.earn-line):not(.earn-detail)";

    private readonly BunitContext _ctx = new();
    private readonly List<string> _filterChanges = [];
    private readonly List<string> _toggles = [];

    public void Dispose() => _ctx.Dispose();

    private sealed record Table(
        IReadOnlyCollection<YearlyEarningsListItemResponse> Rows,
        string Filter = YearlyEarningsFilterValues.All,
        bool NoThreshold = false,
        bool LoadFailed = false,
        TaxYearDetailResponse? Summary = null,
        IReadOnlyDictionary<string, OpenBowlerSources>? Open = null);

    private IRenderedComponent<YearlyEarningsTable> Render(Table table)
        => _ctx.Render<YearlyEarningsTable>(parameters => parameters
            .Add(p => p.Year, 2026)
            .Add(p => p.Filter, table.Filter)
            .Add(p => p.Summary, table.Summary)
            .Add(p => p.ThresholdAmount, table.NoThreshold ? null : Threshold)
            .Add(p => p.HasNoThreshold, table.NoThreshold)
            .Add(p => p.Result, table.LoadFailed ? null : PaginationResponseFactory.Create(table.Rows))
            .Add(p => p.IsLoading, false)
            .Add(p => p.LoadFailed, table.LoadFailed)
            .Add(p => p.Open, table.Open ?? new Dictionary<string, OpenBowlerSources>())
            .Add(p => p.PageHref, page => "/p?page=" + page)
            .Add(p => p.OnFilterChanged, filter => _filterChanges.Add(filter))
            .Add(p => p.OnRetry, () => { })
            .Add(p => p.OnToggle, id => _toggles.Add(id))
            .Add(p => p.OnRetrySources, _ => { }));

    [Fact(DisplayName = "A row should show money in cents, SSN on file in words and the threshold badge")]
    public void Row_ShouldShowEachColumn_WhenRendered()
    {
        // Arrange
        var over = YearlyEarningsListItemResponseFactory.Create(
            bowlerName: "Adams, Amy", tournamentPrizeMoney: 2_500m, seriesPayouts: 0m, hasSsnOnFile: false);
        var under = YearlyEarningsListItemResponseFactory.Create(
            bowlerName: "Baker, Bo", tournamentPrizeMoney: 900m, seriesPayouts: 100.5m, hasSsnOnFile: true);

        // Act
        var cut = Render(new Table([over, under], Filter: YearlyEarningsFilterValues.AtOrOver));

        // Assert
        var rows = cut.FindAll(DataRows);
        var first = rows[0].QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()).Skip(1).ToList();
        first.ShouldBe(["$2,500.00", "No", "At or over", "$2,500.00", "$0.00"]);
        rows[0].QuerySelector(".earn-no-ssn")!.TextContent.ShouldBe("No");
        rows[0].QuerySelector(".earn-over").ShouldNotBeNull();
        rows[0].QuerySelectorAll("td")[5].QuerySelector(".mgmt-muted")!.TextContent.ShouldBe("$0.00");
        var second = rows[1].QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()).Skip(1).ToList();
        second.ShouldBe(["$1,000.50", "Yes", "Under", "$900.00", "$100.50"]);
        rows[1].QuerySelector(".earn-no-ssn").ShouldBeNull();
    }

    [Fact(DisplayName = "A left-out bowler should carry each reason under the name and Left out in the threshold column")]
    public void Row_ShouldShowLeftOutReasons_WhenBowlerIsLeftOut()
    {
        // Arrange
        var row = YearlyEarningsListItemResponseFactory.Create(
            bowlerName: "Cole, Cy",
            leftOutReasons: [LeftOutReasonValues.Deceased, LeftOutReasonValues.OutsideUnitedStates]);

        // Act
        var cut = Render(new Table([row], Filter: YearlyEarningsFilterValues.LeftOut));

        // Assert
        var tr = cut.Find(DataRows);
        tr.QuerySelectorAll(".earn-out").Select(reason => reason.TextContent)
            .ShouldBe(["Left out: deceased", "Left out: address outside the US"]);
        tr.QuerySelectorAll("td")[3].TextContent.Trim().ShouldBe("Left out");
        tr.ClassList.ShouldContain("earn-left");
    }

    [Fact(DisplayName = "The line row should be one six-column cell with the threshold in cents")]
    public void Line_ShouldBeOneCell_WhenShown()
    {
        // Arrange
        var rows = new[]
        {
            YearlyEarningsListItemResponseFactory.Create(total: 3_000m),
            YearlyEarningsListItemResponseFactory.Create(total: 2_000m),
            YearlyEarningsListItemResponseFactory.Create(total: 1_999.99m),
        };

        // Act
        var cut = Render(new Table(rows));

        // Assert
        cut.FindAll("tbody tr").Select(tr => tr.ClassList.Contains("earn-line")).ShouldBe([false, false, true, false]);
        var cell = cut.Find("tr.earn-line").QuerySelectorAll("td").ShouldHaveSingleItem();
        cell.GetAttribute("colspan").ShouldBe("6");
        cell.TextContent.Trim().ShouldBe("$2,000.00 threshold. Bowlers above this line are at or over it.");
        cut.Find(".earn-sorted").TextContent.ShouldBe("Sorted by total. The red line marks the threshold.");
    }

    [Fact(DisplayName = "A left-out bowler with a high total should stay above the line, marked Left out")]
    public void Line_ShouldKeepLeftOutHighTotalAbove_WhenTotalIsOver()
    {
        // Arrange
        var leftOut = YearlyEarningsListItemResponseFactory.Create(
            bowlerName: "Cole, Cy", total: 3_000m, isAtOrOverThreshold: false, leftOutReasons: [LeftOutReasonValues.Deceased]);
        var under = YearlyEarningsListItemResponseFactory.Create(bowlerName: "Baker, Bo", total: 1_000m);

        // Act
        var cut = Render(new Table([leftOut, under]));

        // Assert
        cut.FindAll("tbody tr").Select(tr => tr.ClassList.Contains("earn-line")).ShouldBe([false, true, false]);
        cut.FindAll(DataRows)[0].QuerySelectorAll("td")[3].TextContent.Trim().ShouldBe("Left out");
    }

    [Theory(DisplayName = "No line should show off All, without a threshold, or where the boundary is on another page")]
    [InlineData(YearlyEarningsFilterValues.AtOrOver, false, 3_000, 1_000, "Sorted by total.", TestDisplayName = "Another filter")]
    [InlineData(YearlyEarningsFilterValues.All, true, 3_000, 1_000, "Sorted by total.", TestDisplayName = "No threshold")]
    [InlineData(YearlyEarningsFilterValues.All, false, 1_500, 1_000, "Sorted by total.", TestDisplayName = "Page starts under")]
    public void Line_ShouldNotShow_WhenRulesSayNo(string filter, bool noThreshold, int firstTotal, int secondTotal, string sorted)
    {
        // Arrange
        var rows = new[]
        {
            YearlyEarningsListItemResponseFactory.Create(total: firstTotal),
            YearlyEarningsListItemResponseFactory.Create(total: secondTotal),
        };

        // Act
        var cut = Render(new Table(rows, Filter: filter, NoThreshold: noThreshold));

        // Assert
        cut.FindAll("tr.earn-line").ShouldBeEmpty();
        cut.Find(".earn-sorted").TextContent.ShouldBe(sorted);
    }

    [Fact(DisplayName = "An open row's detail should be one six-column cell holding its sources")]
    public void Detail_ShouldBeOneCell_WhenRowIsOpen()
    {
        // Arrange
        var row = YearlyEarningsListItemResponseFactory.Create();
        var open = new Dictionary<string, OpenBowlerSources>
        {
            [row.BowlerId] = new(EarningsLoadState.Loaded, BowlerYearlyEarningsResponseFactory.Create()),
        };

        // Act
        var cut = Render(new Table([row], Open: open));

        // Assert
        var detail = cut.Find("tr.earn-detail");
        detail.QuerySelectorAll("td").ShouldHaveSingleItem().GetAttribute("colspan").ShouldBe("6");
        detail.QuerySelector(".srcs").ShouldNotBeNull();
        cut.Find(DataRows).ClassList.ShouldContain("earn-open");
    }

    [Fact(DisplayName = "Rows should get the pager under its own name")]
    public void Pager_ShouldShow_WhenThereAreRows()
    {
        // Arrange
        // Act
        var cut = Render(new Table([YearlyEarningsListItemResponseFactory.Create()]));

        // Assert
        cut.Find("nav.mgmt-pager").GetAttribute("aria-label").ShouldBe("Earnings pages");
    }

    [Theory(DisplayName = "An empty or failed list should have no pager")]
    [InlineData(false, TestDisplayName = "Empty")]
    [InlineData(true, TestDisplayName = "Failed")]
    public void Pager_ShouldHide_WhenNoRows(bool loadFailed)
    {
        // Arrange
        // Act
        var cut = Render(new Table([], LoadFailed: loadFailed));

        // Assert
        cut.FindAll("nav.mgmt-pager").ShouldBeEmpty();
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "The table should be a phone-ready data table")]
    public void Table_ShouldUseDataTableClass_WhenRendered()
    {
        // Arrange
        // Act
        var cut = Render(new Table([YearlyEarningsListItemResponseFactory.Create()]));

        // Assert
        cut.Find("table").ClassList.ShouldContain("neba-data-table");
        cut.FindAll("thead th").Count.ShouldBe(6);
    }

    [Fact(DisplayName = "Picking a filter should raise the filter it names")]
    public async Task Filter_ShouldRaiseChange_WhenPicked()
    {
        // Arrange
        var cut = Render(new Table([YearlyEarningsListItemResponseFactory.Create()]));

        // Act
        await cut.Find("select[aria-label=Show]").ChangeAsync(new ChangeEventArgs { Value = YearlyEarningsFilterValues.LeftOut });

        // Assert
        _filterChanges.ShouldBe([YearlyEarningsFilterValues.LeftOut]);
    }

    [Fact(DisplayName = "Clicking a name should raise that bowler's id")]
    public async Task Name_ShouldRaiseToggle_WhenClicked()
    {
        // Arrange
        var row = YearlyEarningsListItemResponseFactory.Create();
        var cut = Render(new Table([row]));

        // Act
        await cut.Find("button.earn-who").ClickAsync(new MouseEventArgs());

        // Assert
        _toggles.ShouldBe([row.BowlerId]);
    }

    [Fact(DisplayName = "Without the year's figures the filter labels should carry no counts")]
    public void Filter_ShouldBePlain_WhenNoSummary()
    {
        // Arrange
        // Act
        var cut = Render(new Table([YearlyEarningsListItemResponseFactory.Create()]));

        // Assert
        cut.FindAll("select[aria-label=Show] option").Select(option => option.TextContent)
            .ShouldBe(["All with earnings", "At or over threshold", "At or over, no SSN", "Left out"]);
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/TaxYearReadinessPanelTests.cs
```csharp
using Bunit;

using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxYearReadinessPanelTests : IDisposable
{
    private const string PanelId = "tax-readiness";

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TaxYearReadinessPanel> Render(
        EarningsLoadState state, TaxYearReadinessResponse? readiness, bool isOpen = true, Action? onRetry = null)
        => _ctx.Render<TaxYearReadinessPanel>(parameters => parameters
            .Add(p => p.Id, PanelId)
            .Add(p => p.IsOpen, isOpen)
            .Add(p => p.State, state)
            .Add(p => p.Readiness, readiness)
            .Add(p => p.OnRetry, onRetry ?? (() => { })));

    [Theory(DisplayName = "The panel should carry its id and start hidden until opened")]
    [InlineData(false, true, TestDisplayName = "Closed")]
    [InlineData(true, false, TestDisplayName = "Open")]
    public void Panel_ShouldHide_WhenClosed(bool isOpen, bool hidden)
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loaded, TaxYearReadinessResponseFactory.Create(), isOpen);

        // Assert
        var section = cut.Find("section");
        section.Id.ShouldBe(PanelId);
        section.GetAttribute("aria-label").ShouldBe("Readiness");
        section.HasAttribute("hidden").ShouldBe(hidden);
    }

    [Fact(DisplayName = "A ready year with no checks should say it is ready, with the fixed note, in a polite live region")]
    public void Panel_ShouldSayReady_WhenNoChecks()
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loaded, TaxYearReadinessResponseFactory.Create(year: 2026));

        // Assert
        cut.Find(".ready-title .mgmt-pill-good").TextContent.ShouldBe("Ready");
        cut.Find(".ready-title b").TextContent.ShouldBe("2026 is ready to file");
        cut.FindAll("li.ready-check").ShouldBeEmpty();
        cut.Find(".ready-note").TextContent.ShouldBe("Readiness only matters when you file. You can view earnings at any time.");
        cut.Find(".ready-box[role=status]").GetAttribute("aria-live").ShouldBe("polite");
    }

    [Theory(DisplayName = "A year that is not ready should count what blocks it, in singular or plural")]
    [InlineData(1, "1 thing keeps 2026 from being ready to file", TestDisplayName = "One")]
    [InlineData(2, "2 things keep 2026 from being ready to file", TestDisplayName = "Two")]
    public void Panel_ShouldCountBlockingChecks_WhenNotReady(int count, string title)
    {
        // Arrange
        string[] subjects = ["Spring Open", "Fall Classic"];
        var readiness = TaxYearReadinessResponseFactory.Create(year: 2026, checks:
            [.. subjects.Take(count).Select(subject =>
                ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.TournamentNotFinished, subjectName: subject))]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        cut.Find(".ready-title .mgmt-pill-bad").TextContent.ShouldBe("Not ready");
        cut.Find(".ready-title b").TextContent.ShouldBe(title);
        cut.FindAll("li.ready-check").Count.ShouldBe(count);
    }

    [Fact(DisplayName = "A check should show its subject in bold before the API's message, and the message alone without one")]
    public void Check_ShouldShowSubjectAndMessage_WhenGiven()
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks:
        [
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.NoThreshold),
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.TournamentNotFinished, subjectName: "Spring Open"),
        ]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        var checks = cut.FindAll("li.ready-check > div");
        checks[0].QuerySelector("b").ShouldBeNull();
        checks[0].TextContent.Trim().ShouldBe(ReadinessCheckResponseFactory.MessageFor(ReadinessCheckKindValues.NoThreshold));
        checks[1].QuerySelector("b")!.TextContent.ShouldBe("Spring Open");
        checks[1].TextContent.Trim().ShouldBe("Spring Open " + ReadinessCheckResponseFactory.MessageFor(ReadinessCheckKindValues.TournamentNotFinished));
    }

    [Fact(DisplayName = "Warnings should follow blocking checks, styled apart and named for screen readers")]
    public void Check_ShouldPutWarningsLast_WhenMixed()
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks:
        [
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.SeriesPlacementStale, subjectName: "Fall Series"),
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.ResultsNotRecorded, subjectName: "Spring Open"),
        ]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        var checks = cut.FindAll("li.ready-check");
        checks.Select(check => check.QuerySelector("b")!.TextContent).ShouldBe(["Spring Open", "Fall Series"]);
        checks.Select(check => check.ClassList.Contains("ready-check-warn")).ShouldBe([false, true]);
        checks[1].QuerySelector(".sr-only")!.TextContent.ShouldBe("Warning: ");
        checks[0].QuerySelector(".sr-only").ShouldBeNull();
        cut.Find(".ready-title b").TextContent.ShouldBe("1 thing keeps 2026 from being ready to file");
    }

    [Theory(DisplayName = "A year with only warnings should be ready and say how many warnings")]
    [InlineData(1, "Ready, with a warning", TestDisplayName = "One")]
    [InlineData(2, "Ready, with 2 warnings", TestDisplayName = "Two")]
    public void Panel_ShouldSayReadyWithWarnings_WhenOnlyWarnings(int count, string title)
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks:
            [.. Enumerable.Range(0, count).Select(_ => ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.SeriesPlacementStale))]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        cut.Find(".ready-title .mgmt-pill-warn").TextContent.ShouldBe(title);
        cut.FindAll(".mgmt-pill-bad").ShouldBeEmpty();
        cut.FindAll("li.ready-check-warn").Count.ShouldBe(count);
    }

    [Fact(DisplayName = "Each check should list its details in words, and leave out details with nothing to say")]
    public void Check_ShouldListDetails_PerKind()
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks:
        [
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.NoThreshold, details: [ReadinessDetailResponseFactory.Create()]),
            ReadinessCheckResponseFactory.Create(
                kind: ReadinessCheckKindValues.TournamentNotFinished, subjectName: "Spring Open",
                details: [ReadinessDetailResponseFactory.CreateTournamentEndDate(new DateOnly(2026, 6, 7))]),
            ReadinessCheckResponseFactory.Create(
                kind: ReadinessCheckKindValues.SkippedResultRows, subjectName: "Summer Classic",
                details:
                [
                    ReadinessDetailResponseFactory.CreateSkippedRow(legacyBowlerId: 204_512),
                    ReadinessDetailResponseFactory.CreateSkippedRow(legacyBowlerId: 204_513, reason: SkippedResultReason.DuplicateRows),
                ]),
        ]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        var checks = cut.FindAll("li.ready-check");
        checks[0].QuerySelector("ul.ready-details").ShouldBeNull();
        checks[1].QuerySelectorAll(".ready-details li").Select(line => line.TextContent).ShouldBe(["Ends Jun 7, 2026"]);
        checks[2].QuerySelectorAll(".ready-details li").Select(line => line.TextContent).ShouldBe(
        [
            "Software bowler 204512: No website bowler, 1 row, $150.00",
            "Doe, John: Duplicate rows, 2 rows, $150.00",
        ]);
    }

    [Theory(DisplayName = "Readiness that did not load should offer to try again")]
    [InlineData(EarningsLoadState.Failed, TestDisplayName = "Failed")]
    [InlineData(EarningsLoadState.Loaded, TestDisplayName = "Loaded with no body")]
    public async Task Panel_ShouldOfferRetry_WhenNotLoaded(EarningsLoadState state)
    {
        // Arrange
        var retries = 0;
        var cut = Render(state, readiness: null, onRetry: () => retries++);
        cut.Find(".ready-failed b").TextContent.ShouldBe("Could not load readiness.");

        // Act
        await cut.Find(".ready-failed button").ClickAsync(new MouseEventArgs());

        // Assert
        retries.ShouldBe(1);
        cut.FindAll(".ready-note").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Loading readiness should show nothing at first, then a named skeleton")]
    public void Panel_ShouldShowSkeleton_WhenLoading()
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loading, readiness: null);

        // Assert
        cut.FindAll(".ready-box[role=status]").ShouldBeEmpty();
        cut.WaitForElement("[aria-label='Loading readiness']");
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/TaxYearReadinessPillTests.cs
```csharp
using Bunit;

using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxYearReadinessPillTests : IDisposable
{
    private const string PanelId = "tax-readiness";

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TaxYearReadinessPill> Render(
        EarningsLoadState state, TaxYearReadinessResponse? readiness, bool isOpen = false, Action? onToggle = null)
        => _ctx.Render<TaxYearReadinessPill>(parameters => parameters
            .Add(p => p.State, state)
            .Add(p => p.Readiness, readiness)
            .Add(p => p.IsOpen, isOpen)
            .Add(p => p.PanelId, PanelId)
            .Add(p => p.OnToggle, onToggle ?? (() => { })));

    private static TaxYearReadinessResponse Readiness(int blocking, int warnings)
        => TaxYearReadinessResponseFactory.Create(checks:
        [
            .. Enumerable.Range(0, blocking).Select(_ => ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.ResultsNotRecorded)),
            .. Enumerable.Range(0, warnings).Select(_ => ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.SeriesPlacementStale)),
        ]);

    [Fact(DisplayName = "While readiness loads the pill should be a skeleton with words for screen readers")]
    public void Pill_ShouldShowSkeleton_WhenLoading()
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loading, readiness: null);

        // Assert
        cut.Find(".ready-pill-skeleton").GetAttribute("aria-hidden").ShouldBe("true");
        cut.Find(".sr-only").TextContent.ShouldBe("Readiness is loading");
        cut.FindAll(".mgmt-pill").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Readiness that did not load should say so on the pill")]
    [InlineData(EarningsLoadState.Failed, TestDisplayName = "Failed")]
    [InlineData(EarningsLoadState.Loaded, TestDisplayName = "Loaded with no body")]
    public void Pill_ShouldSayDidNotLoad_WhenNotLoaded(EarningsLoadState state)
    {
        // Arrange
        // Act
        var cut = Render(state, readiness: null);

        // Assert
        cut.Find(".mgmt-pill.mgmt-pill-bad").TextContent.ShouldBe("Readiness did not load");
    }

    [Theory(DisplayName = "A year that is not ready should count only its blocking checks, in singular or plural")]
    [InlineData(1, 0, "Not ready: 1 check", TestDisplayName = "One")]
    [InlineData(3, 0, "Not ready: 3 checks", TestDisplayName = "Several")]
    [InlineData(2, 1, "Not ready: 2 checks", TestDisplayName = "Warnings not counted")]
    public void Pill_ShouldCountBlockingChecks_WhenNotReady(int blocking, int warnings, string text)
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loaded, Readiness(blocking, warnings));

        // Assert
        cut.Find(".mgmt-pill.mgmt-pill-bad").TextContent.ShouldBe(text);
        cut.Find(".sr-only").TextContent.ShouldBe("Readiness: ");
    }

    [Theory(DisplayName = "A year with nothing blocking should be Ready, warnings or not")]
    [InlineData(0, TestDisplayName = "No checks")]
    [InlineData(2, TestDisplayName = "Only warnings")]
    public void Pill_ShouldSayReady_WhenNothingBlocks(int warnings)
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loaded, Readiness(0, warnings));

        // Assert
        cut.Find(".mgmt-pill.mgmt-pill-good").TextContent.ShouldBe("Ready");
        cut.FindAll(".mgmt-pill-bad").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A check with a severity the website does not know should count as blocking")]
    public void Pill_ShouldCountUnknownSeverity_AsBlocking()
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks: [ReadinessCheckResponseFactory.Create(severity: "urgent")]);

        // Act
        var cut = Render(EarningsLoadState.Loaded, readiness);

        // Assert
        cut.Find(".mgmt-pill.mgmt-pill-bad").TextContent.ShouldBe("Not ready: 1 check");
    }

    [Theory(DisplayName = "The pill should be a button that names the panel and says whether it is open")]
    [InlineData(false, "false", "expand_more", TestDisplayName = "Closed")]
    [InlineData(true, "true", "expand_less", TestDisplayName = "Open")]
    public void Pill_ShouldExposeExpandedState_WhenRendered(bool isOpen, string expanded, string icon)
    {
        // Arrange
        // Act
        var cut = Render(EarningsLoadState.Loaded, Readiness(0, 0), isOpen);

        // Assert
        var button = cut.Find("button.ready-toggle");
        button.GetAttribute("type").ShouldBe("button");
        button.GetAttribute("aria-expanded").ShouldBe(expanded);
        button.GetAttribute("aria-controls").ShouldBe(PanelId);
        button.QuerySelector(".material-symbols-outlined")!.TextContent.ShouldBe(icon);
    }

    [Fact(DisplayName = "Clicking the pill should raise OnToggle")]
    public async Task Pill_ShouldRaiseToggle_WhenClicked()
    {
        // Arrange
        var toggles = 0;
        var cut = Render(EarningsLoadState.Loaded, Readiness(1, 0), onToggle: () => toggles++);

        // Act
        await cut.Find("button.ready-toggle").ClickAsync(new MouseEventArgs());

        // Assert
        toggles.ShouldBe(1);
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/TaxYearPickerTests.cs
```csharp
using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxYearPickerTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly List<int> _changes = [];

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TaxYearPicker> Render(IReadOnlyCollection<TaxYearResponse>? years, int selected)
        => _ctx.Render<TaxYearPicker>(parameters => parameters
            .Add(p => p.Years, years)
            .Add(p => p.Selected, selected)
            .Add(p => p.OnChange, year => _changes.Add(year)));

    private static TaxYearResponse[] ThreeYears() =>
    [
        TaxYearResponseFactory.Create(year: 2027, noThreshold: true, isCurrent: false),
        TaxYearResponseFactory.Create(year: 2026, isCurrent: true),
        TaxYearResponseFactory.Create(year: 2025, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false),
    ];

    [Fact(DisplayName = "The picker should list the years newest first and mark the current one")]
    public void Picker_ShouldMarkCurrent_WhenYearsLoad()
    {
        // Arrange
        // Act
        var cut = Render(ThreeYears(), 2026);

        // Assert
        var options = cut.FindAll("select[aria-label='Tax year'] option");
        options.Select(option => option.TextContent).ShouldBe(["2027", "2026 (current)", "2025"]);
        options.Select(option => option.GetAttribute("value")).ShouldBe(["2027", "2026", "2025"]);
        cut.Find("select").HasAttribute("disabled").ShouldBeFalse();
        cut.Find("select").GetAttribute("value").ShouldBe("2026");
    }

    [Fact(DisplayName = "A selected year the API does not list should be added in order")]
    public void Picker_ShouldAddSelectedYear_WhenNotListed()
    {
        // Arrange
        TaxYearResponse[] years =
        [
            TaxYearResponseFactory.Create(year: 2026, isCurrent: true),
            TaxYearResponseFactory.Create(year: 2024, noThreshold: true, isCurrent: false),
        ];

        // Act
        var cut = Render(years, 2025);

        // Assert
        cut.FindAll("option").Select(option => option.TextContent).ShouldBe(["2026 (current)", "2025", "2024"]);
    }

    [Fact(DisplayName = "While the years load the picker should be disabled, holding only the selected year")]
    public void Picker_ShouldBeDisabled_WhenYearsAreNull()
    {
        // Arrange
        // Act
        var cut = Render(years: null, 2026);

        // Assert
        cut.Find("select").HasAttribute("disabled").ShouldBeTrue();
        cut.FindAll("option").Select(option => option.TextContent).ShouldBe(["2026"]);
    }

    [Fact(DisplayName = "Picking another year should raise it as a number")]
    public async Task Picker_ShouldRaiseYear_WhenAnotherIsPicked()
    {
        // Arrange
        var cut = Render(ThreeYears(), 2026);

        // Act
        await cut.Find("select").ChangeAsync(new ChangeEventArgs { Value = "2025" });

        // Assert
        _changes.ShouldBe([2025]);
    }

    [Theory(DisplayName = "Picking the same year or a value that is not a year should raise nothing")]
    [InlineData("2026", TestDisplayName = "Same year")]
    [InlineData("abc", TestDisplayName = "Not a number")]
    [InlineData("-2025", TestDisplayName = "Signed")]
    public async Task Picker_ShouldRaiseNothing_WhenValueIsNotANewYear(string value)
    {
        // Arrange
        var cut = Render(ThreeYears(), 2026);

        // Act
        await cut.Find("select").ChangeAsync(new ChangeEventArgs { Value = value });

        // Assert
        _changes.ShouldBeEmpty();
    }
}
```

##### tests/Neba.Website.Tests/Management/TaxReporting/Earnings/TaxEarningsDisplayTests.cs
```csharp
using System.Globalization;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxEarningsDisplayTests
{
    [Theory(DisplayName = "The threshold line should go before the first row under it, only on All with a threshold")]
    [InlineData(new[] { 3000, 2500, 1500, 900 }, YearlyEarningsFilterValues.All, 2000, 2, TestDisplayName = "Between two rows")]
    [InlineData(new[] { 2000, 1999 }, YearlyEarningsFilterValues.All, 2000, 1, TestDisplayName = "Equal to the threshold counts as over")]
    [InlineData(new[] { 1500, 900 }, YearlyEarningsFilterValues.All, 2000, null, TestDisplayName = "Page starts under: the line was on an earlier page")]
    [InlineData(new[] { 3000, 2500 }, YearlyEarningsFilterValues.All, 2000, null, TestDisplayName = "Every row over: the line is on a later page")]
    [InlineData(new[] { 3000 }, YearlyEarningsFilterValues.All, 2000, null, TestDisplayName = "One row")]
    [InlineData(new[] { 3000, 900 }, YearlyEarningsFilterValues.AtOrOver, 2000, null, TestDisplayName = "At or over filter")]
    [InlineData(new[] { 3000, 900 }, YearlyEarningsFilterValues.AtOrOverNoSsn, 2000, null, TestDisplayName = "No SSN filter")]
    [InlineData(new[] { 3000, 900 }, YearlyEarningsFilterValues.LeftOut, 2000, null, TestDisplayName = "Left out filter")]
    [InlineData(new[] { 3000, 900 }, YearlyEarningsFilterValues.All, null, null, TestDisplayName = "No threshold")]
    public void ThresholdLineBefore_ShouldFindBoundary_WhenRulesAllow(int[] totals, string filter, int? threshold, int? expected)
    {
        // Arrange
        var rows = totals.Select(total => YearlyEarningsListItemResponseFactory.Create(total: total)).ToList();

        // Act
        var line = TaxEarningsDisplay.ThresholdLineBefore(rows, filter, threshold);

        // Assert
        line.ShouldBe(expected);
    }

    [Fact(DisplayName = "The line should compare Total, so a left-out bowler with a high total stays above it")]
    public void ThresholdLineBefore_ShouldCompareTotal_NotTheFlag()
    {
        // Arrange
        var rows = new[]
        {
            YearlyEarningsListItemResponseFactory.Create(total: 3_000m, isAtOrOverThreshold: false, leftOutReasons: [LeftOutReasonValues.Deceased]),
            YearlyEarningsListItemResponseFactory.Create(total: 1_000m, isAtOrOverThreshold: false),
        };

        // Act
        var line = TaxEarningsDisplay.ThresholdLineBefore(rows, YearlyEarningsFilterValues.All, 2_000m);

        // Assert
        line.ShouldBe(1);
    }

    [Theory(DisplayName = "Each check kind should put its detail in words")]
    [InlineData(ReadinessCheckKindValues.TournamentNotFinished, "tournamentEnd", "Ends Jun 7, 2026", TestDisplayName = "Not finished: end date")]
    [InlineData(ReadinessCheckKindValues.ResultsNotRecorded, "tournamentEnd", "Ended Jun 7, 2026", TestDisplayName = "Not recorded: end date")]
    [InlineData(ReadinessCheckKindValues.TournamentNotFinished, "empty", null, TestDisplayName = "Not finished, no date")]
    [InlineData(ReadinessCheckKindValues.SeriesPayoutNotSettled, "placementStep", "Placement Round, Oct 4, 2026", TestDisplayName = "Not settled: Placement")]
    [InlineData(ReadinessCheckKindValues.SeriesPayoutNotSettled, "finaleStep", "Finale, Oct 4, 2026", TestDisplayName = "Not settled: Finale")]
    [InlineData(ReadinessCheckKindValues.SeriesPayoutNotSettled, "unknownStep", "Semifinal, Oct 4, 2026", TestDisplayName = "Unknown step stays as sent")]
    [InlineData(ReadinessCheckKindValues.SeriesPlacementStale, "placementStep", "Placement Round, Oct 4, 2026", TestDisplayName = "Stale Placement")]
    [InlineData(ReadinessCheckKindValues.SeriesWithoutPlacement, "noStep", "Oct 4, 2026", TestDisplayName = "No Placement: date only")]
    [InlineData(ReadinessCheckKindValues.SkippedResultRows, "skippedUnmapped", "Software bowler 204512: No website bowler, 1 row, $150.00", TestDisplayName = "Skipped: Software id when no name")]
    [InlineData(ReadinessCheckKindValues.SkippedResultRows, "skippedDuplicate", "Doe, John: Duplicate rows, 2 rows, $150.00", TestDisplayName = "Skipped: name, plural rows")]
    [InlineData(ReadinessCheckKindValues.SkippedResultRows, "empty", "Unknown bowler", TestDisplayName = "Skipped: nothing known")]
    [InlineData(ReadinessCheckKindValues.NoThreshold, "empty", null, TestDisplayName = "No threshold: nothing to show")]
    public void DetailText_ShouldDescribeDetail_PerKind(string kind, string shape, string? expected)
    {
        // Arrange
        var detail = Detail(shape);

        // Act
        var text = TaxEarningsDisplay.DetailText(kind, detail);

        // Assert
        text.ShouldBe(expected);
    }

    private static ReadinessDetailResponse Detail(string shape) => shape switch
    {
        "tournamentEnd" => ReadinessDetailResponseFactory.CreateTournamentEndDate(new DateOnly(2026, 6, 7)),
        "placementStep" => ReadinessDetailResponseFactory.CreateSeriesStep(step: PayoutSteps.Placement, date: new DateOnly(2026, 10, 4)),
        "finaleStep" => ReadinessDetailResponseFactory.CreateSeriesStep(step: PayoutSteps.Finale, date: new DateOnly(2026, 10, 4)),
        "unknownStep" => ReadinessDetailResponseFactory.CreateSeriesStep(step: "Semifinal", date: new DateOnly(2026, 10, 4)),
        "noStep" => ReadinessDetailResponseFactory.CreateSeriesStep(date: new DateOnly(2026, 10, 4), noStep: true),
        "skippedUnmapped" => ReadinessDetailResponseFactory.CreateSkippedRow(legacyBowlerId: 204_512),
        "skippedDuplicate" => ReadinessDetailResponseFactory.CreateSkippedRow(reason: SkippedResultReason.DuplicateRows),
        _ => ReadinessDetailResponseFactory.Create(),
    };

    [Theory(DisplayName = "Skipped reasons should read in words, and an unknown one should stay as sent")]
    [InlineData("UnmappedBowler", "No website bowler", TestDisplayName = "Unmapped")]
    [InlineData("DuplicateRows", "Duplicate rows", TestDisplayName = "Duplicate")]
    [InlineData("CannotBePlaced", "No place to record", TestDisplayName = "Cannot be placed")]
    [InlineData("Rejected", "Refused by the tournament", TestDisplayName = "Rejected")]
    [InlineData("SomethingNew", "SomethingNew", TestDisplayName = "Unknown")]
    public void SkippedReasonLabel_ShouldNameReason_WhenGiven(string reason, string expected)
    {
        // Arrange
        // Act
        var label = TaxEarningsDisplay.SkippedReasonLabel(reason);

        // Assert
        label.ShouldBe(expected);
    }

    [Fact(DisplayName = "Every SkippedResultReason the API can send should have its own label")]
    public void SkippedReasonLabel_ShouldCoverEveryReason_WhenApiSendsIt()
    {
        // Arrange
        var names = SkippedResultReason.List.Select(reason => reason.Name).ToList();

        // Act
        var unlabeled = names.Where(name => TaxEarningsDisplay.SkippedReasonLabel(name) == name).ToList();

        // Assert
        unlabeled.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Left-out reasons should read in words, and an unknown one should stay as sent")]
    [InlineData(LeftOutReasonValues.Deceased, "Left out: deceased", TestDisplayName = "Deceased")]
    [InlineData(LeftOutReasonValues.OutsideUnitedStates, "Left out: address outside the US", TestDisplayName = "Outside the US")]
    [InlineData("moved", "Left out: moved", TestDisplayName = "Unknown")]
    public void LeftOutLabel_ShouldNameReason_WhenGiven(string reason, string expected)
    {
        // Arrange
        // Act
        var label = TaxEarningsDisplay.LeftOutLabel(reason);

        // Assert
        label.ShouldBe(expected);
    }

    [Theory(DisplayName = "Payout steps should read in words, and an unknown one should stay as sent")]
    [InlineData(PayoutSteps.Placement, "Placement Round", TestDisplayName = "Placement")]
    [InlineData(PayoutSteps.Finale, "Finale", TestDisplayName = "Finale")]
    [InlineData("Semifinal", "Semifinal", TestDisplayName = "Unknown")]
    public void StepLabel_ShouldNameStep_WhenGiven(string step, string expected)
    {
        // Arrange
        // Act
        var label = TaxEarningsDisplay.StepLabel(step);

        // Assert
        label.ShouldBe(expected);
    }

    [Fact(DisplayName = "An unknown filter should label as sent, with no count")]
    public void FilterLabel_ShouldFallBackToRaw_WhenFilterIsUnknown()
    {
        // Arrange
        var summary = TaxYearDetailResponseFactory.Create();

        // Act
        var label = TaxEarningsDisplay.FilterLabel("bogus", summary);

        // Assert
        label.ShouldBe("bogus");
    }

    [Theory(DisplayName = "Money should always show cents in US dollars")]
    [InlineData("2000", "$2,000.00", TestDisplayName = "Whole dollars")]
    [InlineData("600", "$600.00", TestDisplayName = "Hundreds")]
    [InlineData("0.5", "$0.50", TestDisplayName = "Under a dollar")]
    [InlineData("0", "$0.00", TestDisplayName = "Zero")]
    [InlineData("1234567.891", "$1,234,567.89", TestDisplayName = "Millions, rounded to cents")]
    public void Money_ShouldShowCents_WhenFormatted(string amount, string expected)
    {
        // Arrange
        var value = decimal.Parse(amount, CultureInfo.InvariantCulture);

        // Act
        var text = TaxEarningsDisplay.Money(value);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "A tax year should run from 2000 to 2100")]
    [InlineData(1999, false, TestDisplayName = "1999")]
    [InlineData(2000, true, TestDisplayName = "2000")]
    [InlineData(2100, true, TestDisplayName = "2100")]
    [InlineData(2101, false, TestDisplayName = "2101")]
    public void IsTaxYear_ShouldAcceptRange_WhenChecked(int year, bool expected)
    {
        // Arrange
        // Act
        var result = TaxEarningsDisplay.IsTaxYear(year);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact(DisplayName = "A check with a severity the website does not know should count as blocking")]
    public void BlockingCount_ShouldCountUnknownSeverity_AsBlocking()
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks:
        [
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.ResultsNotRecorded),
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.SeriesPlacementStale),
            ReadinessCheckResponseFactory.Create(severity: "urgent"),
        ]);

        // Act
        var count = TaxEarningsDisplay.BlockingCount(readiness);

        // Assert
        count.ShouldBe(2);
    }
}
```

---

#### e2e mock and Playwright specs

Run: `npm run test:e2e -- tests/e2e/TaxEarnings.spec.ts tests/e2e/TaxEarningsErrors.spec.ts tests/e2e/ManagementPortal.spec.ts tests/e2e/ManagementPortalHome.spec.ts`.

Mock data for 2026: 30 earners, two pages of 25; 11 at or over $2,000, 3 of them with no SSN on file; 2 left out (a deceased bowler at $3,800 above the line, a bowler outside the US below it). Row 12 is exactly $2,000.00 and row 13 is $1,995.00, so the line falls inside page 1. `GET /tax-years` returns 2027 (no threshold) and 2026 (current), so the year-change test has a second year. Checked in the repo: `/__test/login` accepts any permission string; a `null` route result falls through to the mock's 404; `PaginationResponse` needs only `items`, `totalItems`, `pageNumber`, `pageSize`; the data-table script skips rows whose cell count differs from the header, so the threshold and detail rows are left alone.

##### tests/e2e/mock-api/mock-tax-reporting.ts

```ts
import type { IncomingMessage, ServerResponse } from 'node:http';

// 1099 Earnings (#297). Fixed data: nothing here reads the clock, and no spec writes to it. 2026 is the current year.
// 2026: 30 earners (two pages of 25), the threshold falls inside page 1, not ready. 2025: $600 threshold, ready.
// 2024: TaxEarningsErrors.spec.ts fails its list through /__mock/fail, so no other spec may read it.
// 2023: readiness answers after 3 s. 2022: readiness always answers 400. Any other year: no threshold, no earners.

export const MOCK_TAX_CURRENT_YEAR = 2026;
export const MOCK_TAX_NEXT_YEAR = 2027; // in the picker: it has a tournament but no threshold
export const MOCK_TAX_READY_YEAR = 2025;
export const MOCK_TAX_LIST_FAILS_YEAR = 2024;
export const MOCK_TAX_SLOW_READINESS_YEAR = 2023;
export const MOCK_TAX_READINESS_FAILS_YEAR = 2022;
export const MOCK_TAX_SLOW_READINESS_MS = 3000;

const ulid = (tail: number) => `01JX00000000000000000${tail}`;
const bowlerId = (index: number) => ulid(50000 + index);
const tournamentId = (year: number, index: number) => ulid(60000 + (year - 2000) * 10 + index);
const seriesId = (year: number) => ulid(70000 + (year - 2000));
const round2 = (value: number) => Math.round(value * 100) / 100;

// Made-up names, from the mockup: the help page's screenshots show them.
const NAMES = [
  'Avery Lindqvist', 'Jordan Pelletier', 'Morgan Okafor', 'Casey Brannigan', 'Riley Santangelo', 'Taylor Whitcombe',
  'Jamie Castellano', 'Quinn Ashworth', 'Drew Halvorsen', 'Reese Mancuso', 'Parker Doucette', 'Skyler Varga',
  'Rowan Pemberton', 'Emerson Kowalczyk', 'Hayden Lafleur', 'Sage Moretti', 'Kendall Bouchard', 'Logan Thibodeau',
  'Cameron Iannucci', 'Blake Szymanski', 'Dana Ferreira', 'Elliot Ouellette', 'Frankie Rossetti', 'Harper Lindgren',
  'Jesse Archambault', 'Kai Nakamura', 'Lane Gallagher', 'Micah Desrosiers', 'Noel Brzezinski', 'Robin Castonguay',
];

const TOURNAMENTS: [name: string, monthDay: string][] = [
  ['Tournament of Champions', '01-18'], ['Mixed Doubles', '02-22'], ['Senior Classic', '03-29'],
  ['Masters', '05-03'], ['Fall Doubles', '09-27'], ['Invitational', '10-25'],
];

export const mockTaxSeriesName = (year: number) => `Vincent Hall Memorial Series ${year}`;

interface Earner {
  index: number;
  tournamentPrizeMoney: number;
  seriesPayouts: number;
  hasSsnOnFile: boolean;
  leftOutReasons: string[];
}

function earner(
  index: number, tournamentPrizeMoney: number, seriesPayouts = 0,
  extra: Partial<Pick<Earner, 'hasSsnOnFile' | 'leftOutReasons'>> = {}): Earner {
  return { index, tournamentPrizeMoney, seriesPayouts, hasSsnOnFile: true, leftOutReasons: [], ...extra };
}

const NO_SSN = { hasSsnOnFile: false };
const total = (e: Earner) => round2(e.tournamentPrizeMoney + e.seriesPayouts);
const isLeftOut = (e: Earner) => e.leftOutReasons.length > 0;
const isAtOrOver = (e: Earner, threshold: number | null) => threshold !== null && total(e) >= threshold;

// Highest total first. Rows 1-12 are at or over $2,000 (row 12 exactly), so the red line falls inside page 1.
const EARNERS_2026: Earner[] = [
  earner(0, 4200, 1500), earner(1, 4065, 0, NO_SSN), earner(2, 3930),
  earner(3, 3500, 300, { ...NO_SSN, leftOutReasons: ['deceased'] }), // left out, stays above the line
  earner(4, 3660), earner(5, 3000, 500, NO_SSN), earner(6, 3255), earner(7, 3120), earner(8, 2400, 600),
  earner(9, 2850, 0, NO_SSN), earner(10, 2500),
  earner(11, 2000), // exactly the threshold: the last row above the line
  earner(12, 1995), // the first row under it
  earner(13, 1860, 0, NO_SSN), earner(14, 1725), earner(15, 1200, 400), earner(16, 1455), earner(17, 1320),
  earner(18, 1185), earner(19, 1050, 0, { leftOutReasons: ['outsideUnitedStates'] }), earner(20, 915), earner(21, 780),
  earner(22, 645, 0, NO_SSN), earner(23, 510), earner(24, 375),
  // Page 2: all under the threshold, so no line.
  earner(25, 240), earner(26, 180), earner(27, 125), earner(28, 90.5), earner(29, 40),
];

const EARNERS_2025: Earner[] = [
  earner(0, 1810, 500), earner(1, 1700, 0, NO_SSN), earner(2, 950), earner(4, 600), earner(5, 480), earner(6, 120),
];

const THREE_EARNERS: Earner[] = [earner(20, 900), earner(21, 450), earner(22, 120)];

export const MOCK_TAX_TOP_EARNER = NAMES[0];
export const MOCK_TAX_TOP_EARNER_TOURNAMENT = TOURNAMENTS[0][0];
export const MOCK_TAX_SECOND_EARNER = NAMES[1];
export const MOCK_TAX_LAST_AT_OR_OVER = NAMES[11];
export const MOCK_TAX_FIRST_UNDER = NAMES[12];

interface ReadinessDetail {
  legacyBowlerId: number | null; bowlerId: string | null; bowlerName: string | null; step: string | null;
  reason: string | null; rowCount: number | null; date: string | null; amount: number | null;
}

function detail(fields: Partial<ReadinessDetail>): ReadinessDetail {
  return {
    legacyBowlerId: null, bowlerId: null, bowlerName: null, step: null, reason: null, rowCount: null, date: null,
    amount: null, ...fields,
  };
}

function check(
  kind: string, message: string, subject: { id: string; name: string } | null = null,
  details: ReadinessDetail[] = [], severity = 'blocking') {
  return { kind, severity, message, subjectId: subject?.id ?? null, subjectName: subject?.name ?? null, details };
}

// Messages are the API's fixed ReadinessCheckKind.Message text.
const NO_THRESHOLD = () => check('noThreshold', 'No threshold is set for this year.');

function readiness2026(): object[] {
  const series = { id: seriesId(2026), name: mockTaxSeriesName(2026) };
  return [
    check('tournamentNotFinished', 'This tournament is not finished.',
      { id: tournamentId(2026, 9), name: 'Holiday Doubles' }, [detail({ date: '2026-12-06' })]),
    check('seriesPayoutNotSettled', 'These Series payouts are not settled. The step named here is not Official.',
      series, [detail({ step: 'Finale', date: '2026-12-12' })]),
    check('seriesPlacementStale', "This Series' Placement Round is Official but marked stale. Review it.",
      series, [], 'warning'),
    check('skippedResultRows', "Some of this tournament's results could not be recorded on the website.",
      { id: tournamentId(2026, 4), name: 'Fall Doubles' }, [
        detail({ legacyBowlerId: 48213, reason: 'UnmappedBowler', rowCount: 1, amount: 150 }),
        detail({ bowlerId: bowlerId(14), bowlerName: NAMES[14], reason: 'DuplicateRows', rowCount: 2, amount: 320 }),
      ]),
  ];
}

interface YearData { thresholdAmount: number | null; earners: Earner[]; checks: () => object[] }

const YEARS: Record<number, YearData> = {
  2026: { thresholdAmount: 2000, earners: EARNERS_2026, checks: readiness2026 },
  2025: { thresholdAmount: 600, earners: EARNERS_2025, checks: () => [] },
  2024: { thresholdAmount: null, earners: THREE_EARNERS, checks: () => [NO_THRESHOLD()] },
  2023: { thresholdAmount: null, earners: THREE_EARNERS, checks: () => [NO_THRESHOLD()] },
  2022: { thresholdAmount: null, earners: THREE_EARNERS, checks: () => [NO_THRESHOLD()] },
};

const yearData = (year: number): YearData =>
  YEARS[year] ?? { thresholdAmount: null, earners: [], checks: () => [NO_THRESHOLD()] };

const sorted = (earners: Earner[]) =>
  [...earners].sort((a, b) => total(b) - total(a) || NAMES[a.index].localeCompare(NAMES[b.index]));

function summarize(year: number) {
  const { thresholdAmount, earners } = yearData(year);
  const inList = earners.filter((e) => !isLeftOut(e));
  const atOrOver = inList.filter((e) => isAtOrOver(e, thresholdAmount));
  return {
    year,
    earnerCount: earners.length,
    atOrOverCount: atOrOver.length,
    atOrOverWithoutSsnCount: atOrOver.filter((e) => !e.hasSsnOnFile).length,
    leftOutCount: earners.length - inList.length,
  };
}

export const MOCK_TAX_CURRENT_NO_SSN_COUNT = summarize(MOCK_TAX_CURRENT_YEAR).atOrOverWithoutSsnCount; // 3

const TAX_YEARS = [
  { year: MOCK_TAX_NEXT_YEAR, thresholdAmount: null, isCurrent: false },
  { year: MOCK_TAX_CURRENT_YEAR, thresholdAmount: 2000, isCurrent: true },
];

const FILTERS: Record<string, (e: Earner, threshold: number | null) => boolean> = {
  all: () => true,
  atOrOver: (e, t) => !isLeftOut(e) && isAtOrOver(e, t),
  atOrOverNoSsn: (e, t) => !isLeftOut(e) && isAtOrOver(e, t) && !e.hasSsnOnFile,
  leftOut: (e) => isLeftOut(e),
};

function earningsPage(year: number, params: URLSearchParams): object {
  const { thresholdAmount, earners } = yearData(year);
  const filter = FILTERS[params.get('filter') ?? 'all'] ?? FILTERS.all;
  const rows = sorted(earners).filter((e) => filter(e, thresholdAmount)).map((e) => ({
    bowlerId: bowlerId(e.index),
    bowlerName: NAMES[e.index],
    total: total(e),
    tournamentPrizeMoney: e.tournamentPrizeMoney,
    seriesPayouts: e.seriesPayouts,
    isAtOrOverThreshold: isAtOrOver(e, thresholdAmount),
    hasSsnOnFile: e.hasSsnOnFile,
    leftOutReasons: e.leftOutReasons,
  }));
  const pageNumber = Number(params.get('page') ?? '1');
  const pageSize = Number(params.get('pageSize') ?? '25');
  return { items: rows.slice((pageNumber - 1) * pageSize, pageNumber * pageSize), totalItems: rows.length, pageNumber, pageSize };
}

function tournamentEarnings(year: number, e: Earner): object[] {
  if (e.tournamentPrizeMoney <= 0) return [];
  const first = round2(e.tournamentPrizeMoney * 0.6);
  const amounts = e.tournamentPrizeMoney >= 200 ? [first, round2(e.tournamentPrizeMoney - first)] : [e.tournamentPrizeMoney];
  return amounts.map((amount, k) => {
    const t = (e.index + k * 3) % TOURNAMENTS.length;
    const [name, monthDay] = TOURNAMENTS[t];
    return { tournamentId: tournamentId(year, t), tournamentName: name, endDate: `${year}-${monthDay}`,
      place: 1 + ((e.index + k) % 9), amount };
  }).sort((a, b) => a.endDate.localeCompare(b.endDate));
}

function bowlerSources(year: number, id: string): object | null {
  const index = NAMES.findIndex((_, i) => bowlerId(i) === id);
  if (index < 0) return null; // 404
  // A known bowler with nothing in the year gets empty lists, as the API does.
  const found = yearData(year).earners.find((e) => e.index === index);
  return {
    bowlerId: id, bowlerName: NAMES[index], year,
    tournamentEarnings: found ? tournamentEarnings(year, found) : [],
    seriesPayoutEarnings: found && found.seriesPayouts > 0
      ? [{ seriesId: seriesId(year), seriesName: mockTaxSeriesName(year), payoutDate: `${year}-11-15`,
          position: 1 + (found.index % 6), amount: found.seriesPayouts }]
      : [],
  };
}

function readiness(year: number): object {
  const checks = yearData(year).checks() as { severity: string }[];
  return { year, isReady: !checks.some((c) => c.severity === 'blocking'), checks };
}

export function resolveTaxReportingGetRoute(pathname: string, params: URLSearchParams): object | null {
  if (pathname === '/tax-years') return { items: TAX_YEARS, totalItems: TAX_YEARS.length };

  const match = /^\/tax-years\/(\d{4})(?:\/(.+))?$/.exec(pathname);
  if (!match) return null;
  const year = Number(match[1]);
  if (year < 2000 || year > 2100) return null; // the API answers 400; the page never asks
  const rest = match[2];

  if (rest === undefined) {
    const { thresholdAmount, earners } = yearData(year);
    return { ...summarize(year), thresholdAmount, isCurrent: year === MOCK_TAX_CURRENT_YEAR,
      totalEarnings: round2(earners.reduce((sum, e) => sum + total(e), 0)) };
  }
  if (rest === 'earnings') return earningsPage(year, params);
  if (rest === 'earnings/counts') return summarize(year); // before {bowlerId}
  if (rest === 'readiness') return readiness(year);

  const bowler = /^earnings\/([^/]+)$/.exec(rest);
  return bowler ? bowlerSources(year, bowler[1]) : null;
}

export interface TaxReportingMockServer {
  sendJson(res: ServerResponse, data: unknown): void;
  sendOverride(res: ServerResponse, pathname: string): boolean;
}

/** The two readiness answers fixed per year: slow (2023) and refused (2022). Returns false for anything else. */
export async function handleTaxReportingRequest(
  req: IncomingMessage, res: ServerResponse, url: URL, server: TaxReportingMockServer): Promise<boolean> {
  const { pathname } = url;
  const slow = pathname === `/tax-years/${MOCK_TAX_SLOW_READINESS_YEAR}/readiness`;
  const refused = pathname === `/tax-years/${MOCK_TAX_READINESS_FAILS_YEAR}/readiness`;
  if (req.method !== 'GET' || (!slow && !refused)) return false;
  if (server.sendOverride(res, pathname)) return true;

  if (refused) {
    // A 4xx: the website retries a 5xx past the expect timeout.
    res.writeHead(400, { 'Content-Type': 'application/problem+json' });
    res.end(JSON.stringify({ status: 400, errors: [{ name: 'generalErrors', reason: 'Readiness could not be checked.' }] }));
    return true;
  }

  await new Promise<void>((resolve) => setTimeout(resolve, MOCK_TAX_SLOW_READINESS_MS));
  server.sendJson(res, readiness(MOCK_TAX_SLOW_READINESS_YEAR));
  return true;
}
```

##### tests/e2e/mock-api/mock-api-server.ts (diff)

```diff
@@ imports
 import { handleAddressRequest, resolveAddressGetRoute } from './mock-addresses';
 import { E2E_PROJECT_NAMES } from './mock-projects';
+import { handleTaxReportingRequest, resolveTaxReportingGetRoute } from './mock-tax-reporting';
 import { handleTwoFactorRequest, mockStaffTwoFactorEnabled } from './mock-two-factor';
@@
 export { E2E_PROJECT_NAMES };
 export * from './mock-addresses';
+export * from './mock-tax-reporting';
 export * from './mock-two-factor';
@@ const ALL_PERMISSION_VALUES = [
   'System.GetUsers',
   'System.ResetUserPassword',
+  'Tax.ViewReadiness',
   'Tournaments.CreateTournament',
@@ Manager
         'Sponsors.CreateSponsor',
         'Sponsors.EditSponsor',
+        'Tax.ViewReadiness',
         'Tournaments.CreateTournament',
@@ Webmaster
         'System.GetUsers',
         'System.ResetUserPassword',
+        'Tax.ViewReadiness',
         'Tournaments.CreateTournament',
@@ function resolveGetRoute
   return (
     resolveAddressGetRoute(pathname, searchParams) ??
+    resolveTaxReportingGetRoute(pathname, searchParams) ??
     resolveStatsRoute(pathname, searchParams) ??
@@ async function handleRequest
   if (handledTwoFactor) return;
 
+  const handledTax = await handleTaxReportingRequest(req, res, requestUrl, {
+    sendJson: sendJsonResponse,
+    sendOverride: sendMockOverrideErrorIfSet,
+  });
+  if (handledTax) return;
+
   if (req.method === 'POST' && pathname === '/news') {
```

The errors spec uses the existing hooks: `POST /__mock/fail?path=/tax-years/2024/earnings&status=400` and `POST /__mock/reset?path=/tax-years/2024/earnings`. The generic GET branch checks overrides by pathname, so every filter and page of 2024's list fails while the override is set.

##### tests/e2e/TaxEarnings.spec.ts

```ts
import { test, expect, type Locator, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_TAX_CURRENT_YEAR, MOCK_TAX_FIRST_UNDER, MOCK_TAX_LAST_AT_OR_OVER, MOCK_TAX_NEXT_YEAR,
  MOCK_TAX_READINESS_FAILS_YEAR, MOCK_TAX_READY_YEAR, MOCK_TAX_SECOND_EARNER, MOCK_TAX_SLOW_READINESS_MS,
  MOCK_TAX_SLOW_READINESS_YEAR, MOCK_TAX_TOP_EARNER, MOCK_TAX_TOP_EARNER_TOURNAMENT, mockTaxSeriesName,
} from './mock-api/mock-api-server';

// The list failure is in TaxEarningsErrors.spec.ts and Home's line in ManagementPortalHome.spec.ts. Wording, plurals,
// money and ordinals are checked in bUnit. Nothing here changes mock state: every year's data is fixed.
const EARNINGS_PAGE = '/management/tax/earnings';
const NO_THRESHOLD_YEAR = 2030;

async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
}

async function open(page: Page, search = ''): Promise<void> {
  await gotoInteractive(page, `${EARNINGS_PAGE}${search}`);
  await page.waitForSelector('table.neba-data-table tbody tr');
}

const query = (page: Page) => Object.fromEntries(new URL(page.url()).searchParams);
const description = (page: Page) => page.locator('.page-head p');
const yearPicker = (page: Page) => page.getByRole('combobox', { name: 'Tax year' });
const filter = (page: Page) => page.getByRole('combobox', { name: 'Show' });
const earnings = (page: Page) => page.getByRole('region', { name: 'Earnings' });
const table = (page: Page) => earnings(page).getByRole('table');
const bowlerButtons = (page: Page) => table(page).getByRole('button');
const bowler = (page: Page, name: string) => table(page).getByRole('button', { name });
const pager = (page: Page) => page.getByRole('navigation', { name: 'Earnings pages' });
// The pill's name starts "Readiness: " (screen-reader text); while loading it is "Readiness is loading".
const readinessPill = (page: Page) => page.getByRole('button', { name: /^Readiness(: | did not load)/ });
const readinessLoading = (page: Page) => page.getByRole('button', { name: 'Readiness is loading' });
const thresholdLine = (page: Page) => table(page).getByRole('row', { name: /Bowlers above this line are at or over it/ });

async function controlled(page: Page, button: Locator): Promise<Locator> {
  const id = await button.getAttribute('aria-controls');
  expect(id).toBeTruthy();
  return page.locator(`[id="${id}"]`);
}

test.describe('1099 Earnings', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
  });

  test('opens on the current year with its summary, table and readiness, and leaves the address alone', async ({ page }) => {
    await open(page);

    await expect(yearPicker(page)).toHaveValue(String(MOCK_TAX_CURRENT_YEAR));
    await expect(description(page)).toContainText('$2,000.00');
    await expect(bowlerButtons(page).first()).toContainText(MOCK_TAX_TOP_EARNER);
    await expect(readinessPill(page)).toContainText('Not ready');
    expect(new URL(page.url()).search).toBe('');
  });

  test('the readiness pill opens and closes the named checks', async ({ page }) => {
    await open(page);
    const pill = readinessPill(page);
    await expect(pill).toHaveAttribute('aria-expanded', 'false');
    const panel = await controlled(page, pill);
    await expect(panel).toBeHidden();

    await pill.click();

    await expect(pill).toHaveAttribute('aria-expanded', 'true');
    await expect(panel).toBeVisible();
    for (const subject of ['Holiday Doubles', mockTaxSeriesName(MOCK_TAX_CURRENT_YEAR), 'Fall Doubles']) {
      await expect(panel).toContainText(subject);
    }
    await expect(panel).toContainText('This tournament is not finished.');
    await expect(panel).toContainText('marked stale'); // the warning
    await expect(panel).toContainText('Readiness only matters when you file.');

    await pill.click();
    await expect(pill).toHaveAttribute('aria-expanded', 'false');
    await expect(panel).toBeHidden();
  });

  test('the red line sits between the last bowler at or over the threshold and the first under it', async ({ page }) => {
    await open(page);
    const line = thresholdLine(page);

    await expect(line).toBeVisible();
    await expect(line).toHaveCount(1);
    await expect(line).toContainText('$2,000.00');
    await expect(line.locator('xpath=preceding-sibling::tr[1]')).toContainText(MOCK_TAX_LAST_AT_OR_OVER);
    await expect(line.locator('xpath=following-sibling::tr[1]')).toContainText(MOCK_TAX_FIRST_UNDER);
  });

  test('the red line shows on neither another filter nor a page wholly under the threshold', async ({ page }) => {
    await open(page, `?year=${MOCK_TAX_CURRENT_YEAR}&page=2`);
    await expect(thresholdLine(page)).toHaveCount(0);

    await open(page, `?year=${MOCK_TAX_CURRENT_YEAR}&filter=atOrOver`);
    await expect(thresholdLine(page)).toHaveCount(0);
  });

  test('a year and filter in the address open that view', async ({ page }) => {
    await open(page, `?year=${MOCK_TAX_READY_YEAR}&filter=atOrOver`);

    await expect(yearPicker(page)).toHaveValue(String(MOCK_TAX_READY_YEAR));
    await expect(filter(page)).toHaveValue('atOrOver');
    await expect(description(page)).toContainText('$600.00');
    await expect(bowlerButtons(page)).toHaveCount(4);
    await expect(readinessPill(page)).toHaveAccessibleName('Readiness: Ready');
  });

  test('the filter and the pager write the address', async ({ page }) => {
    await open(page);

    await filter(page).selectOption('atOrOverNoSsn');
    await expect.poll(() => query(page)).toEqual({ year: '2026', filter: 'atOrOverNoSsn' });
    await expect(bowlerButtons(page)).toHaveCount(3);

    await filter(page).selectOption('all');
    await expect.poll(() => query(page)).toEqual({ year: '2026' });

    await pager(page).getByRole('link', { name: 'Next' }).click();
    await expect.poll(() => query(page)).toEqual({ year: '2026', page: '2' });
    await expect(pager(page)).toContainText('26–30 of 30');
  });

  test('a year change goes back to page 1', async ({ page }) => {
    await open(page, `?year=${MOCK_TAX_CURRENT_YEAR}&page=2`);

    await yearPicker(page).selectOption(String(MOCK_TAX_NEXT_YEAR));

    await expect.poll(() => query(page)).toEqual({ year: String(MOCK_TAX_NEXT_YEAR) });
    await expect(earnings(page)).toContainText(`No bowler has earnings in ${MOCK_TAX_NEXT_YEAR} yet.`);
  });

  test('a row opens its sources by click and by Enter, and several stay open', async ({ page }) => {
    await open(page);
    const first = bowler(page, MOCK_TAX_TOP_EARNER);
    await expect(first).toHaveAttribute('aria-expanded', 'false');

    await first.click();

    await expect(first).toHaveAttribute('aria-expanded', 'true');
    const sources = await controlled(page, first);
    await expect(sources).toContainText(MOCK_TAX_TOP_EARNER_TOURNAMENT);
    await expect(sources).toContainText(mockTaxSeriesName(MOCK_TAX_CURRENT_YEAR));

    const second = bowler(page, MOCK_TAX_SECOND_EARNER);
    await second.focus();
    await page.keyboard.press('Enter');

    await expect(second).toHaveAttribute('aria-expanded', 'true');
    await expect(await controlled(page, second)).toBeVisible();
    await expect(first).toHaveAttribute('aria-expanded', 'true');

    await first.click();
    await expect(first).toHaveAttribute('aria-expanded', 'false');
    await expect(sources).toBeHidden();
  });

  test('the table shows while readiness is still loading', async ({ page }) => {
    // The mock holds this year's readiness for 3 s; the list must not wait for it.
    await open(page, `?year=${MOCK_TAX_SLOW_READINESS_YEAR}`);

    await expect(readinessLoading(page)).toBeVisible();
    await expect(readinessPill(page)).toBeVisible({ timeout: MOCK_TAX_SLOW_READINESS_MS + 5_000 });
  });

  test('a readiness failure leaves the list in place', async ({ page }) => {
    await open(page, `?year=${MOCK_TAX_READINESS_FAILS_YEAR}`);
    const pill = readinessPill(page);

    await expect(pill).toContainText('Readiness did not load');
    await expect(bowlerButtons(page)).toHaveCount(3);

    await pill.click();
    await expect((await controlled(page, pill)).getByRole('button', { name: 'Try again' })).toBeVisible();
  });

  test('a year with no threshold says so and draws no line', async ({ page }) => {
    await gotoInteractive(page, `${EARNINGS_PAGE}?year=${NO_THRESHOLD_YEAR}`);

    await expect(description(page)).toContainText('No threshold set');
    await expect(earnings(page)).toContainText(`No bowler has earnings in ${NO_THRESHOLD_YEAR} yet.`);
    await expect(readinessPill(page)).toContainText('Not ready');
    await expect(thresholdLine(page)).toHaveCount(0);
  });
});

test.describe('1099 Earnings on a phone', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test.beforeEach(async ({ page }) => {
    await signIn(page);
    await open(page);
  });

  test('the name opens the sources, and a tap on the row shows its other columns', async ({ page }) => {
    // neba-data-table.js applies the phone layout a frame after the table renders.
    await expect(table(page)).toHaveAttribute('data-compact', 'expandable');
    const name = bowler(page, MOCK_TAX_TOP_EARNER);
    const row = table(page).getByRole('row').filter({ has: name });

    await name.click();

    await expect(name).toHaveAttribute('aria-expanded', 'true');
    await expect(await controlled(page, name)).toBeVisible();
    await expect(row).toHaveAttribute('aria-expanded', 'false'); // the script leaves button clicks alone

    await row.getByRole('cell').nth(1).click();

    await expect(row).toHaveAttribute('aria-expanded', 'true');
    await expect(row.getByRole('cell').nth(4)).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
  });
});
```


##### tests/e2e/TaxEarningsErrors.spec.ts

```ts
import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { useMockLock } from './mock-lock';
import { MOCK_TAX_LIST_FAILS_YEAR } from './mock-api/mock-api-server';

const MOCK_API = 'http://localhost:5151';
const LIST = `/tax-years/${MOCK_TAX_LIST_FAILS_YEAR}/earnings`;

// Fails the list of a year no other spec reads. The override is keyed by path alone, so the lock stops the three
// projects from clearing each other's.
useMockLock('tax-earnings-errors');

async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
}

const earnings = (page: Page) => page.getByRole('region', { name: 'Earnings' });

test.describe('1099 Earnings failures', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
  });

  test.afterEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/reset?path=${LIST}`);
  });

  test('a list that did not load can be asked for again, and the rest of the page still shows', async ({ page }) => {
    // A 4xx: a 5xx is retried for longer than an expect waits.
    await page.request.post(`${MOCK_API}/__mock/fail?path=${LIST}&status=400`);
    await gotoInteractive(page, `/management/tax/earnings?year=${MOCK_TAX_LIST_FAILS_YEAR}`);

    await expect(earnings(page).getByRole('alert')).toBeVisible();
    await expect(page.locator('.page-head p')).toContainText('No threshold set');
    await expect(page.getByRole('button', { name: /^Readiness: / })).toBeVisible();

    await page.request.post(`${MOCK_API}/__mock/reset?path=${LIST}`);
    await earnings(page).getByRole('button', { name: 'Try again' }).click();

    await expect(earnings(page).getByRole('alert')).toHaveCount(0);
    await expect(earnings(page).getByRole('table').getByRole('button')).toHaveCount(3);
  });
});
```

##### tests/e2e/ManagementPortal.spec.ts (diff)

```diff
@@
 const CENTERS = 'BowlingCenters.ViewCenters';
+const TAX = 'Tax.ViewReadiness';
 const ADDRESSES_PAGE = '/management/bowlers/addresses';
 const CENTERS_PAGE = '/management/bowling-centers';
+const TAX_PAGE = '/management/tax/earnings';
@@ test.describe('Management Portal access', () => {
     await expect(menu(page).locator('hr')).toHaveCount(1);
   });
 
+  test('someone with 1099 Earnings sees it under Tax Reporting and can open it', async ({ page }) => {
+    await signIn(page, TAX);
+    await gotoInteractive(page, '/management');
+
+    await showMenu(page);
+    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /1099 Earnings/]);
+    await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Tax Reporting']);
+    await menu(page).getByRole('link', { name: '1099 Earnings' }).click();
+
+    await expect(page).toHaveURL(TAX_PAGE);
+    await expect(page.getByRole('heading', { name: '1099 Earnings', level: 1 })).toBeVisible();
+  });
+
+  test('Tax Reporting comes after Bowling Centers', async ({ page }) => {
+    await signIn(page, ADDRESSES, CENTERS, TAX);
+    await gotoInteractive(page, '/management');
+
+    await showMenu(page);
+    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Addresses/, /Bowling Centers/, /1099 Earnings/]);
+    await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Bowlers', 'Tax Reporting']);
+  });
+
-  for (const address of ['/management', ADDRESSES_PAGE, `${CENTERS_PAGE}/${MOCK_CENTER_OPEN}`, '/management/nothing-here']) {
+  for (const address of ['/management', ADDRESSES_PAGE, `${CENTERS_PAGE}/${MOCK_CENTER_OPEN}`, TAX_PAGE, '/management/nothing-here']) {
     test(`someone with no module is refused at ${address}`, async ({ page }) => {
@@
-  for (const address of [CENTERS_PAGE, '/management/bowlers', '/management/nothing-here']) {
+  for (const address of [CENTERS_PAGE, TAX_PAGE, '/management/bowlers', '/management/nothing-here']) {
     test(`someone with another module is refused at ${address} and keeps their menu`, async ({ page }) => {
```

##### tests/e2e/ManagementPortalHome.spec.ts (diff)

```diff
@@
 import { test, expect, type Page } from '@playwright/test';
 import { useMockLock } from './mock-lock';
+import { MOCK_TAX_CURRENT_NO_SSN_COUNT, MOCK_TAX_CURRENT_YEAR } from './mock-api/mock-api-server';
@@ end of file
+
+test.describe('Management Portal home: 1099 earnings', () => {
+  test('links the bowlers at or over the threshold with no SSN on file to that filter', async ({ page }) => {
+    await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
+    await page.goto('/management');
+    const line = page.getByRole('link', { name: /at or over the 1099 threshold ha(s|ve) no SSN on file/ });
+    await expect(line).toContainText(String(MOCK_TAX_CURRENT_NO_SSN_COUNT));
+
+    await line.click();
+
+    await expect.poll(() => Object.fromEntries(new URL(page.url()).searchParams))
+      .toEqual({ year: String(MOCK_TAX_CURRENT_YEAR), filter: 'atOrOverNoSsn' });
+    await expect(page.getByRole('combobox', { name: 'Show' })).toHaveValue('atOrOverNoSsn');
+  });
+});
```

### Not verified (Phase 2)

Nothing in Phase 2 has been compiled or run: it needs Phase 1's contracts, `ITaxReportingApi` and `Permissions.ViewTaxReadiness`.

**Names and behaviour:**

- Every Phase 1 name the UI uses: the Refit methods and their parameter order (`ListYearlyEarningsAsync(year, filter, page, pageSize, ct)`), the `Neba.Api.Contracts.TaxReporting.*` namespaces and response types, the `*Values` constant classes, and `SkippedResultReason` member names (`UnmappedBowler`, `DuplicateRows`, `CannotBePlaced`, `Rejected`; `SkippedReasonLabel_ShouldCoverEveryReason` fails if one differs). Step strings `Placement` and `Finale` match `PayoutStep.ToString()`.
- `receipt_long` as a Material Symbols name (the full font is loaded; no page uses this icon yet).
- What `[SupplyParameterFromQuery] int? Year` does with a non-numeric value (null or throw). `BowlerAddresses`' `int? Page` has the same exposure.
- That calling `StateHasChanged()` from each load while `OnParametersSetAsync` is still awaiting renders each part as it answers.
- Refit query keys are the parameter names (`filter`, `page`, `pageSize`, no `AliasAs`).
- `ApiExecutor` passes the caller's token (or one linked to it) to both Home calls.

**bUnit 2.15.2:**

- `BunitNavigationManager.History` enumerates as `IEnumerable<NavigationHistory>`.
- `Add(p => p.OnX, Action/Action<T>)` works for `EventCallback`/`EventCallback<T>`; `WaitForElement` exists in v2.
- `cut.Find("select").GetAttribute("value")` in `Picker_ShouldMarkCurrent_WhenYearsLoad` assumes bUnit writes a bound `<select>` value as an attribute. Drop that line if it does not.
- The leave and stale-answer tests assume the page's continuation runs on the renderer before a following `cut.InvokeAsync(() => { })` (`ApiExecutor` has no `ConfigureAwait(false)`).
- `HelpDocumentService` resolves with no extra registrations (copied from `AddressPageHost`).

**Factories:** `YearlyEarningsListItemResponseFactory.Create` sets `IsAtOrOverThreshold` against $2,000 whatever the year; tests for 2025 ($600) pass the flag themselves.

**Known small gap:** a row button's `aria-controls` names the detail row, which exists only while the row is open.

**e2e locator assumptions** (from the mockup and the code draft):

1. Year picker: a combobox named "Tax year". Option values are bare years, and a `?year=` outside the API list is added to it.
2. Filter: a combobox named "Show" (as on Addresses). Option values are the `YearlyEarningsFilterValues` strings.
3. The earnings sheet is `<section aria-label="Earnings">`. Its table has `neba-data-table` and no `[data-table-container]` ancestor; otherwise the phone mode is `static`, not `expandable`, and the phone test breaks.
4. Inside the table, the only buttons are the bowler-name buttons, which the count assertions rely on. Each one has `aria-expanded` and `aria-controls`, pointing at the detail row, which is removed or hidden when closed.
5. Readiness pill: a button named "Readiness: Not ready: {n} checks", "Readiness: Ready", "Readiness did not load", or "Readiness is loading" while the skeleton shows (screen-reader text in `TaxYearReadinessPill`; the icon is `aria-hidden`). It carries `aria-expanded` and `aria-controls`, and the panel starts with `hidden`.
6. The panel shows each check's `SubjectName` and `Message`, the note "Readiness only matters when you file…", and a "Try again" button when the load fails.
7. Threshold line: a `<tr>` in the same `tbody`, holding one `<td colspan>` with "…threshold. Bowlers above this line are at or over it." Rows take their accessible name from their content.
8. Pager: `ManagementPager` with `AriaLabel="Earnings pages"` (my guess).
9. The header description renders as `.page-head p` (a real `ManagementPageHeader` class).
10. List failure: a `role="alert"` block with a "Try again" button inside the Earnings region, copying `BowlerAddressList`.
11. Empty-state text is taken from the plan: "No bowler has earnings in {year} yet."
12. Home line: a link whose text matches "… at or over the 1099 threshold has/have no SSN on file". The sidebar has an h2 "Tax Reporting" and a link "1099 Earnings".
13. `Href` leaves out `filter=all` and `page=1`, so the expected queries are `{year}`, `{year, filter}` and `{year, page}`.
14. The badge column: the mockup heads it "Threshold", but the plan's UI decisions call it "At or over". No spec reads it, but the page author should settle the name.

**e2e risks:**

- **The 2023 test could flake on slow WebKit.** It checks the pill is still absent right after the table appears. If the table takes longer than 3 s to render, the readiness answer has already arrived and the test fails. If that happens, raise `MOCK_TAX_SLOW_READINESS_MS` rather than add a retry.
- **The mobile projects hide secondary columns.** Assertions that use `toContainText` read hidden text too, so they hold on the phone layout; only the phone test checks what is visible.

Once Phase 2 is built, you can load-check the mock alone in the Linux container: `docker run --rm -v "$PWD":/app -w /app node:24-slim npx tsx -e "import('./tests/e2e/mock-api/mock-tax-reporting.ts')"`.

- The person-name format the API returns ("First Last" in the mock, as in the mockup, versus Addresses' "Last, First").

## Commit plan

Work through these in order, in one session, with no subagents. For each commit: write its files from the drafts above, build, run the tests it names (plus the whole affected test project when it touches shared code), stage only its files by name (never `git add -A`), and commit. Do not start the next commit until this one builds and passes. If the work drifts from this list, change the list rather than merging commits. Every message ends with the attribution trailer the session gives for commits.

Test commands use the MTP syntax: `dotnet test --filter-trait "Component=TaxReporting"`, `--filter-class`, and so on. A project with no matching test exits 8 ("Zero tests ran"); read each project's summary line. Integration tests need Docker.

### Phase 1: API

1. **Add the 1099 earnings plan**
   - `docs/plans/1099-earnings.md`, `docs/plans/mockups/1099-earnings/` (`option-1.html`, `option-2.html`, `option-3.html`, `earnings.js`, `earnings.css`).
   - Why: the plan and the chosen mockup travel with the code they describe.

2. **Move BowlerIdFormat into the Bowlers domain**
   - Delete `src/Neba.Api/Features/Bowlers/BowlerIdFormat.cs`; add `src/Neba.Api/Features/Bowlers/Domain/BowlerIdFormat.cs`; add `using Neba.Api.Features.Bowlers.Domain;` to the three address request validators (section 6).
   - Tests: the Bowlers component and `FeatureBoundaryTests`.
   - Why: a TaxReporting validator needs it, and a feature root is use-case code to `FeatureBoundaryTests`.

3. **Add tax year and yearly earnings rules**
   - `Features/TaxReporting/Domain/`: `TaxYear.cs`, `TournamentEarningsRules.cs`, `LeftOutReason.cs`, `LeftOutRules.cs`, `YearlyEarningsTotal.cs`.
   - Contracts constants: `src/Neba.Api.Contracts/TaxReporting/LeftOutReasonValues.cs` (`LeftOutReason` builds from it, so it lands here, not in commit 5).
   - Factories: `YearlyEarningsTotalFactory`.
   - Tests: `TaxYearTests`, `TournamentEarningsRulesTests`, `LeftOutRulesTests`, `LeftOutReasonTests`, `YearlyEarningsTotalTests`.
   - Why: pure rules with no database, so they can be reviewed on their own.

4. **Store skipped results, results-recorded time and reporting thresholds**
   - Domain: `SkippedResultReason.cs`, `SkippedTournamentResult.cs`, `SkippedTournamentResultErrors.cs`, `SkippedResultDefinition.cs`, `TournamentErrors.cs` (add), `Tournament.cs` (`ResultsRecordedAt`, `MarkResultsRecorded`, `ReplaceSkippedResults`, the `List<T>` backing field); `Features/TaxReporting/Domain/ReportingThreshold.cs`.
   - Database: `SkippedTournamentResultConfiguration.cs`, `ReportingThresholdConfiguration.cs`, `TournamentConfiguration.cs` (edit), `AppDbContext.cs` (`ApplyConfiguration` lines), migration `AddTaxReportingEarnings` (generate it with `dotnet ef migrations add`, then reorder columns by hand and check the `HasData` seed rows against the draft), `AppDbContextFixture.cs` (`reporting_thresholds` in `TablesToIgnore`).
   - Factories: `TournamentFactory` (edit), `SkippedResultDefinitionFactory`, `SkippedTournamentResultFactory`, `ReportingThresholdFactory`.
   - Job (minimal, so the build stays green): `SyncTournamentResultsJob.cs` takes `TimeProvider` and calls `MarkResultsRecorded(timeProvider.GetUtcNow())`; `SyncTournamentResultsJobTests.CreateJob` passes a `FakeTimeProvider`. Commit 6 keeps the rest of the job diff.
   - Existing tests that the new navigation and tables touched: `TournamentOilPatternConfigurationTests` (its hand-built model ignores `SkippedResults`), and the `AuditClassificationInventoryTests` verified file (adds `ReportingThreshold` and `SkippedTournamentResult` as not audited, `results_recorded_at_utc` as Public).
   - Migration generated as `20261210001241_AddTaxReportingEarnings`.
   - Tests: `SkippedTournamentResultTests`, `SkippedResultReasonTests`, `SkippedTournamentResultErrorsTests`, `TournamentSkippedResultsTests`, `TournamentDomainEventTests` (edits), `ReportingThresholdTests`, `SkippedTournamentResultConfigurationTests`, `ReportingThresholdConfigurationTests`, `TournamentResultsRecordedAtPersistenceTests`, `AddTaxReportingEarningsMigrationTests` (set `PreviousMigration` to the real latest migration).
   - Why: a new navigation on `Tournament` breaks EF model building until its configuration and migration exist, so the entity, schema and migration land together.

5. **Add tax year readiness rules**
   - `Features/TaxReporting/Domain/`: `SeriesPayoutFacts.cs`, `SeriesPayoutSettlement.cs`, `ReadinessCheckKind.cs`, `ReadinessCheck.cs`, `TaxYearReadinessFacts.cs`, `TaxYearReadiness.cs`.
   - Contracts constants: `src/Neba.Api.Contracts/TaxReporting/` `YearlyEarningsFilterValues.cs`, `ReadinessSeverityValues.cs`, `ReadinessCheckKindValues.cs`.
   - Factories: `SeriesPayoutFactsFactory`, `ReadinessTournamentFactsFactory`, `LinkedBowlerFactory`, `SkippedResultFactsFactory`, `TaxYearReadinessFactsFactory`, `ReadinessDetailFactory`, `ReadinessCheckFactory`.
   - Tests: `SeriesPayoutSettlementTests`, `ReadinessCheckKindTests`, `TaxYearReadinessTests`, `ContractValuesTests`.
   - `ContractValuesTests` holds only the `LeftOutReasonValues` and `ReadinessCheckKindValues` tests here; the `YearlyEarningsFilterValues` test arrives in commit 8 with `YearlyEarningsFilter`. Factory dates use `faker.Date.BetweenDateOnly` (the S6562 analyzer refuses `new DateTime(...)`).
   - Why: the readiness facts use `SkippedResultReason` from commit 4; the rules stay pure and testable without a database.

6. **Record skipped rows in the results sync**
   - `src/Neba.Api/Legacy/Tournaments/Complete/SyncTournamentResultsJob.cs` (diff in section 3; commit 4 already added the `TimeProvider` parameter and the `MarkResultsRecorded(now)` call).
   - Tests: `SyncTournamentResultsJobTests` (edits).
   - Drift: for a Scheduled or Cancelled tournament the job now also logs `LogLegacySkippedResultsNotRecorded` (code `Tournament.NotFinalized`), so the existing "not marked recorded" log test finds its warning among two records instead of one. `AcceptingNotifier` and the `SkippedResults` include in `ReloadTournamentAsync` landed here (commit 4 had only `CreateJob`).
   - Why: from here on, every sync writes the rows readiness reports; it needs commit 4's table.

7. **Add the Tax.ViewReadiness permission**
   - `src/Neba.Api.Contracts/Security/Permission.cs`, `src/Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs` (Webmaster and Manager).
   - Docs: `docs/policies/README.md` row, `docs/architecture/permission-based-security.md` catalog row.
   - Tests: `SecurityRoleSeederTests` (edits, including the Manager stale-claim list), `PermissionsTests`; re-run `PermissionOverridesSectionTests` in `Neba.Website.Tests` (it counts `Permissions.List`).
   - Why: the endpoints in commits 10 to 12 need the policy to exist.

8. **Add the yearly earnings reader**
   - `Features/TaxReporting/`: `SsnOnFile.cs`, `SeriesPayoutDating.cs`, `YearlyEarningsFilter.cs`, the reader rows (`TaxYearListing`, `YearlyEarningsOverview`, `YearlyEarningsRow`, `BowlerYearlyEarnings`, `TournamentEarningRow`, `SeriesPayoutEarningRow`), `YearlyEarningsReader.cs`, `TaxReportingFeatureConfiguration.cs` (register `SsnOnFile` and `YearlyEarningsReader` only), `InfrastructureConfiguration.cs` (`AddTaxReporting()`); `BowlerSsn.cs` XML comment.
   - Factories: `TaxYearListingFactory`, `YearlyEarningsOverviewFactory`, `YearlyEarningsRowFactory`, `TournamentEarningRowFactory`, `SeriesPayoutEarningRowFactory`, `BowlerYearlyEarningsFactory`.
   - Tests: `YearlyEarningsReaderTests`, `LeftOutRulesPinTests`, `SsnOnFileTests`, `BowlerSsnQueryIsolationTests` (edit), `BowlerSsnAccessTests` (allow `SsnOnFile`), `TaxReportingFeatureConfigurationTests` (the two registrations).
   - Done: the skill found nothing to change; EF translated the `Concat`, `GroupBy(_ => 1)` and `SeriesDatingRow` queries as drafted, so the fallback is not needed; `Series.Domain.Series` needed no alias.
   - Drift: the reader tests page with a test-local `PageQuery` (`tests/Neba.Api.Tests/Features/TaxReporting/PageQuery.cs`) because `ListYearlyEarningsQueryFactory` arrives with commit 11; `TaxReportingSeed.cs` seeds Series for the reader tests; `YearlyEarningsReaderSourcesTests` holds the reader tests beyond the draft (incl. the payout-date pin); `ContractValuesTests` gained the filter test; an `SsnOnFile`-exposes-only-`BowlerIds` test sits in `BowlerSsnAccessTests`; `InfrastructureConfiguration` calls `AddTaxReporting()`.
   - Why: the SQL that copies the domain rules gets its own review, with the pin tests that hold it to them.

9. **Add the tax year readiness reader**
   - `Features/TaxReporting/TaxYearReadinessReader.cs`; add its registration to `TaxReportingFeatureConfiguration.cs`.
   - Tests: `TaxYearReadinessReaderTests`, `TaxReportingFeatureConfigurationTests` (third registration).
   - Why: it gathers readiness facts from tables commits 4 and 6 fill; no endpoint uses it yet.

10. **Add tax year and earnings count endpoints**
    - `Features/TaxReporting/`: `TaxYearsEndpointGroup.cs`, `TaxYearRequestRules.cs`, `TaxReportingErrors.cs`; use cases `ListTaxYears/`, `GetTaxYear/`, `GetYearlyEarningsCounts/`.
    - Contracts: their responses, and `ITaxReportingApi.cs` with these three methods.
    - Factories: the DTO, query and request factories for these use cases (`TaxYearDtoFactory`, `TaxYearDetailDtoFactory`, `YearlyEarningsCountsDtoFactory`, `GetTaxYear*Factory`, `GetYearlyEarningsCounts*Factory`).
    - Tests: each use case's endpoint, validator, summary and handler tests; `TaxYearsAuthorizationTests` (rows for these routes); `SsnExposureTests` (allow `TaxYearDetailResponse` and `YearlyEarningsCountsResponse` pairs).
    - Drift: `TaxYearsAuthorizationTests` holds rows for these three routes only (commits 11 and 12 add the rest, with their mocks); `ListTaxYearsEndpointTests` expects the route `/tax-years/` (as `ListSeriesEndpointTests` does for `/series/`); `TaxReportingErrors.BowlerNotFound` lands here and gets its first user in commit 11; the SSN guard also needed `AtOrOverWithoutSsnCount` allowed on both responses.
    - Why: the routes the page and Home load first.

11. **Add yearly earnings list and bowler sources endpoints**
    - Use cases `ListYearlyEarnings/`, `GetBowlerYearlyEarnings/`; their responses; the two `ITaxReportingApi` methods.
    - Factories: `YearlyEarningsListItemDtoFactory`, `TournamentEarningDtoFactory`, `SeriesPayoutEarningDtoFactory`, `BowlerYearlyEarningsDtoFactory`, `ListYearlyEarnings*Factory`, `GetBowlerYearlyEarnings*Factory`.
    - Tests: `ListYearlyEarningsEndpointTests`, `ListYearlyEarningsRequestValidatorTests`, the bowler endpoint, validator, summary and handler tests; `TaxYearsAuthorizationTests` rows; `BowlerContactExposureTests` additions; `SsnExposureTests` (allow `YearlyEarningsListItemResponse.HasSsnOnFile`).
    - Drift: the `SeriesPayoutEarningDtoFactory` date uses `faker.Date.BetweenDateOnly` (S6562); `TaxYearsAuthorizationTests` now covers five routes (readiness comes in commit 12); the reader tests keep the local `PageQuery`.
    - Why: these return names beside money, so they get their own review of exposure and paging.

12. **Add the tax year readiness endpoint**
    - Use case `GetTaxYearReadiness/`; its responses; the last `ITaxReportingApi` method.
    - Factories: `ReadinessDetailDtoFactory`, `ReadinessCheckDtoFactory`, `TaxYearReadinessDtoFactory`, `GetTaxYearReadiness*Factory`.
    - Tests: its endpoint, validator, summary and handler tests; `TaxYearsAuthorizationTests` rows.
    - Drift: the `ReadinessDetailDtoFactory` date uses `faker.Date.BetweenDateOnly` (S6562); `ReadinessCheckDto.Kind` holds the SmartEnum name, which is the contract constant (`resultsNotRecorded`, camelCase), so the handler test compares against `ReadinessCheckKindValues`; `Reason` holds the PascalCase `SkippedResultReason` name.
    - Why: completes the API the page calls.

13. **Document tax reporting terms**
    - `docs/ubiquitous-language.md` (the terms in Phase 1 "Docs"), `docs/learnings/backend.md` (the deceased-mark and `SsnOnFile` exceptions).
    - Why: docs only, kept apart from code.

### Phase 2: UI

14. **Add tax reporting response factories and the e2e mock**
    - `tests/Neba.TestFactory/TaxReporting/` response factories (`TaxYearResponseFactory`, `TaxYearDetailResponseFactory`, `YearlyEarningsCountsResponseFactory`, `YearlyEarningsListItemResponseFactory`, `TournamentEarningResponseFactory`, `SeriesPayoutEarningResponseFactory`, `BowlerYearlyEarningsResponseFactory`, `ReadinessDetailResponseFactory`, `ReadinessCheckResponseFactory`, `TaxYearReadinessResponseFactory`).
    - `tests/e2e/mock-api/mock-tax-reporting.ts`; `tests/e2e/mock-api/mock-api-server.ts` (resolver, handler, `Tax.ViewReadiness` in `ALL_PERMISSION_VALUES` and the Manager and Webmaster roles).
    - Tests: build `Neba.TestFactory`; run the existing e2e suite to show the mock change breaks nothing.
    - Drift: `ReadinessCheckResponseFactory` dates use `faker.Date.BetweenDateOnly` (S6562). Done: the mock loads under `tsx`, its figures match the plan (30 earners, 11 at or over, 3 without SSN, 2 left out, rows 12 and 13 at $2,000.00 and $1,995.00), and `ManagementPortal` and `ManagementPortalHome` pass (96 tests).
    - Why: shared test infrastructure lands before the code that needs it.

15. **Register the tax reporting API client**
    - `src/Neba.Website.Server/Services/ApiServicesConfiguration.cs` (client, `CarriesPrivateData`).
    - Tests: `ApiServicesConfigurationTests` (diff), redaction rows, `ApiServicesTaxReportingClientTests`.
    - Why: log redaction for `/tax-years` is in place before any page calls it.

16. **Add 1099 Earnings display helpers and components**
    - `Management/TaxReporting/Earnings/`: `EarningsLoadState.cs`, `TaxEarningsDisplay.cs`, `TaxYearPicker.razor(.css)`, `TaxYearReadinessPill.razor(.css)`, `TaxYearReadinessPanel.razor(.css)`, `YearlyEarningsTable.razor(.css)`, `BowlerEarningsSources.razor(.css)`; `wwwroot/neba_theme.css` (`.mgmt-pill-bad`).
    - Tests: `TaxEarningsDisplayTests`, `TaxYearPickerTests`, `TaxYearReadinessPillTests`, `TaxYearReadinessPanelTests`, `YearlyEarningsTableTests`.
    - Drift: `EarningsLoadState.cs` needed XML comments on every member (CS1591); the panel keeps `role="status" aria-live="polite"` on a wrapper that stays in the page across load states (a live region must exist before its text changes), so `TaxYearReadinessPanelTests` finds `[role=status]`, not `.ready-box[role=status]`; the whole `Neba.Website.Tests` project passes (3803).
    - Why: components render from parameters alone, so they are reviewable before the page wires them up; nothing links to them yet.

17. **Add the 1099 Earnings page**
    - `YearlyEarnings.razor`, `.razor.cs`, `.razor.css`; `TaxEarningsModule.cs`; `ManagementGroups.cs`; `ManagementModuleCatalog.cs`.
    - Help: `docs/help/1099-earnings.md` (run the `help-documentation` skill against the running page for screenshots), `docs/help/management-portal.md` ("Tax Reporting" section). They ship here because the page's help button names `1099-earnings`.
    - Tests: `TaxEarningsHost`, `YearlyEarningsTests`, `YearlyEarningsListTests`, `YearlyEarningsReadinessTests`, `BowlerEarningsSourcesTests`, `TaxEarningsModuleTests`, `ManagementSidebarTests`, `ManagementPortalPolicyTests` (`Tax.ViewReadiness` row), `ManagementModuleCatalogTests` (edit); `ManagementPortalLockTests` picks the page up by reflection. Playwright: `TaxEarnings.spec.ts`, `TaxEarningsErrors.spec.ts`, `ManagementPortal.spec.ts` (diff).
    - Drift: the page's S3358 nested ternary became an if/else; `TaxYearPicker.razor` options carry `selected="@(option.Year == Selected)"` (options added after first render lose the bound value); the e2e bowler-row locator filters with `has:` relative to the row; `BowlerEarningsSourcesTests` counts `tr.earn-detail .srcs` (each open row has two lists); three test files carry a scoped VSTHRD003 pragma; the `ManagementPortalPolicyTests` source rename waits for commit 18. Screenshots come from `tests/e2e/docs-screenshots/1099-earnings.spec.ts` against the e2e mock. `Neba.Website.Tests` passes (3882); `TaxEarnings`, `TaxEarningsErrors` and `ManagementPortal` e2e pass (132).
    - Why: the module, the sidebar link and the page arrive together, so no link points at a missing page.

18. **Show the 1099 line on portal Home**
    - `TaxEarningsWaitingWork.cs`; `ManagementPortalConfiguration.cs` (register between the address and user sources).
    - Tests: `TaxEarningsWaitingWorkTests`; `ManagementPortalPolicyTests.AddManagementPortal_ShouldRegisterWaitingWorkSources_WhenCalled` (renamed, three sources); Playwright `ManagementPortalHome.spec.ts` (diff).
    - Drift: none. `Neba.Website.Tests` passes (3892); `ManagementPortalHome` and `ManagementPortal` e2e pass (111).
    - Why: the Home line links to a filter of the page, so it comes after commit 17.

The PR's `<Version>` bump in `Directory.Build.props` belongs to PR prep (its value depends on the target branch), not to this list.
