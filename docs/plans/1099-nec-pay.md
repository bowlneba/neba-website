# 1099-NEC Pay Entry and Filing

Staff enter what NEBA paid each person for work in a calendar year, see the year's paid entry count to help set each amount, mark the year's pay complete, and file Form 1099-NEC for those at or above the threshold, using the review and filing built in #299. Ticket: #301 (epic #291). Branch: `301-feature-form-1099-nec-for-people-paid-for-work`.

## Implementing this plan

Written for the session that builds this feature. The plan is long (about 9,768 lines). Do not read it whole.

### Read first, in this order

1. This section.
2. "Decisions locked in during scoping" and the confirmed UI flow (about 60 lines).
3. "Corrections that override the functional draft" (start of Phase 1) and "Phase 2 reconciliation" (start of the Phase 2 code). These override the code drafts.
4. "Commit plan".
5. Only the sections the commit you are on names. Search for their headings; do not rely on line numbers.

### Precedence when two parts disagree

Decisions, then the corrections and reconciliation lists, then the code drafts, then the ticket (#301) and the docs. The repo wins over the plan when a name does not match: fix the plan in the same commit and say so in the commit body.

### State of the drafts

Nothing was compiled or run. The code was written by reading the repo and grepping names; each phase ends with a "Not verified" list and the test code has its own guess list. Phase 2 code assumes the Phase 1 contracts and permission exist, so it cannot build before commits 2 and 6. The TaxBandits NEC field names are guesses. EF accepting a client-sent `xmin` value is unproven; commit 8 proves it.

### Procedure for each commit

1. Read the commit's entry and its sections.
2. Make the changes yourself. Spawn no subagents.
3. Build: `dotnet build`. Run only the tests for the area (below). Show failures, not whole logs.
4. Fix failures. If the code drifted from the plan, update the plan in the same commit.
5. Stage the commit's files by name (never `git add -A`) and commit with the subject from the plan plus the trailer `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
6. Tick the box in "Progress" (that edit goes into the same commit, or the next).

Test commands (the MTP runner uses `--filter-trait`; a project with no matching tests exits with code 8, so read each project's summary line):

- `dotnet test --filter-trait "Component=TaxReporting"` (Phase 1 pay and filing tests)
- `dotnet test --filter-trait "Component=Tournaments"` (commit 4)
- `dotnet test --filter-trait "Component=Legacy"` (commit 13)
- `dotnet test --filter-trait "Component=Website.Management.TaxPay"` and `"Component=Website.Management.TaxFiling"` (Phase 2)
- `dotnet test --filter-trait "Component=Website.Services"` (commit 15)
- `dotnet test --filter-trait "Component=Website.Management.ManagementPortalLock"` (commit 18)
- Integration tests need Docker (Testcontainers).
- e2e: `npx playwright test tests/e2e/TaxPay.spec.ts tests/e2e/TaxPayErrors.spec.ts tests/e2e/TaxFilingNec.spec.ts tests/e2e/TaxFiling.spec.ts tests/e2e/ManagementPortal.spec.ts`. Check a new mock file with the Docker `tsx` load check in `docs/learnings/testing.md`.
- Before the last Phase 1 commit and again at the end, run the full unit suite once: `dotnet test --filter-trait "Category=Unit"`.

### Do not

- Do not spawn subagents. Agents drafted this plan; they do not build it.
- Do not add a cache to pay or entry-count reads (per-request compute is a decision).
- Do not require a two-factor code for pay writes; only filing the NEC uses `RecentCodeGate`.
- Do not make `Tax.EnterPay` Admin-only: Admin, Webmaster and Manager hold it.
- Do not add a Home line for Pay, a last-year endpoint or a picker endpoint (decided against).
- Do not let the page read a 409's problem code, and do not send a second save on its own after a 409.
- Do not log, toast or put amounts or names in attributes or log fields.
- Do not add `TaxPayAmountChange` to the audited types; do not give the pay column `HasDefaultValue(0m)`.
- Do not keep the Baker count columns past the registrations move: every place carries a `TEMPORARY: remove when registrations move to the website` comment, and the plan's "Removing the temporary Baker count" lists the removal.
- Do not run a grant script or write to the Software database: this feature only reads it.
- Do not push, open a PR or tag. Commit only. When a PR is opened later: title prefix `[vX.Y.Z]` matching `Directory.Build.props`, and the description ends with the Generated-with line.

### Before specific commits

- Commit 4: read how `is_scholarship` is configured (the plan says to check it), and order the new migration's columns by meaning.
- Commit 8: the `xmin` proof. If EF rejects a client-sent original value, stop, fix the approach in "Writing with a client version", and update the plan before going on.
- Commit 12: the sandbox proof list (the TaxBandits NEC field names) is run by the product owner before go-live; this commit only builds against the guessed names. Ask before any real TaxBandits call.
- Commit 13: confirm with the product owner how "additional check-in" duplicate rows and a Truncated Baker behave if the data is at hand; the job counts rows as drafted.
- Commit 18: the page copy marked "needs approval" in reconciliation item 7 goes to the product owner before the PR merges; it does not block commits.
- Commit 26: use the `help-documentation` skill; staff use the help page once a year, so write it in far more detail than usual.

### Commit to section map

| Commits | Sections |
|---|---|
| 2 | Permission and seeder |
| 3 | Domain, Feature-root helpers, Factories, Domain unit tests |
| 4 | Database layer (all), Tournament parts of Baker paid entry count |
| 5 | Readers, Writing with a client version, Reader and EF tests |
| 6 | Contracts |
| 7 to 9 | Use cases (one per commit), Handlers integration, Endpoints unit, Authorization, Four full bodies, Seeds |
| 10 to 12 | Filing the 1099-NEC through #299, Filing tests |
| 13 | Baker paid entry count, Legacy tests |
| 14 | Docs (their own commit) |
| 15 to 16 | Test code: Refit client edits; E2E mock; fixtures |
| 17 | UI code: shared and Filing components (BowlerPicker) |
| 18 to 22 | UI code: new Pay files, edits to existing files (catalog); Test code: host, test classes, Playwright |
| 23 to 25 | UI code: Filing components and edits; Test code: Filing edits, Playwright NEC |
| 26 | Phase 2 "Portal registration" docs list; the Docs notes |

### Mockups

`docs/plans/mockups/1099-nec-pay/`. The chosen Pay layout is `pay-option-2.html` (side panel); `pay-option-1.html` and `pay-option-3.html` are dropped and stay as a record. `filing-nec.html` is the confirmed Filing page. Commits 18 to 21 and 23 use them for markup and copy; the Razor in the plan already follows them.

### Progress

- [x] 1. Add the 1099-NEC pay plan and mockups
- [x] 2. Add the Tax.EnterPay permission
- [x] 3. Add the pay domain types
- [x] 4. Add the pay tables and the temporary Baker entry count column
- [x] 5. Read pay and entry counts
- [x] 6. Add the pay contracts and Refit methods
- [x] 7. Add the pay read endpoints
- [x] 8. Add the pay write endpoints
- [x] 9. Add marking pay complete
- [x] 10. Count pay as a third part of earnings and read amounts by form
- [x] 11. Add the 1099-NEC deadline and review fields
- [x] 12. File the 1099-NEC through TaxBandits
- [x] 13. Copy the Baker's paid entry count from the Software
- [x] 14. Document pay entry and the 1099-NEC
- [x] 15. Test the pay calls on the Refit client
- [x] 16. Teach the e2e mock about pay and the NEC form
- [x] 17. Extract the bowler picker from TIN matching
- [x] 18. Add the Pay page with the entry count
- [x] 19. Add, edit and remove pay amounts
- [x] 20. Start the year's pay list from last year
- [x] 21. Mark pay complete
- [x] 22. Prove the Pay page in the browser
- [x] 23. Add the form select and NEC to the 1099 Filing page
- [x] 24. Show NEC returns on Home
- [x] 25. Prove NEC filing in the browser
- [x] 26. Document the Pay page and NEC filing

## Decisions locked in during scoping

Decided 2026-12-17 with the product owner while planning. The ticket's own "Business rules" section (issue #301) is the base. Where a decision here differs from the ticket, it says *supersedes*.

### Scope and the entry count

- **An entry is one bowler in one squad** (the ticket's rule): a doubles team is two entries, five doubles teams are ten, a bowler in two squads is two. This differs from the tournament page's entry count, which counts teams. For singles, doubles and trios the count is the number of distinct (bowler, squad) pairs in `squad_scores`. Completed and Truncated tournaments count; Cancelled ones do not; a tournament belongs to the year of its end date.
- **Baker entries come from the Software's paid check-ins** (product owner, 2026-12-17). Baker has no squad scores. The Software's `CheckIns` table has one row per bowler per squad with a `Paid` flag; the Baker's entry count is the number of paid check-ins on its squads. A `/legacy` call reads that count and stores it on the website's tournament when the Baker completes or syncs, so the pay page never queries the Software. **The stored count is temporary** (product owner, 2026-12-17): `tournaments.paid_entry_count` and `paid_entry_count_copied_at_utc` exist only until registrations (check-ins) move to the website. When they do, the registration count becomes the Baker's entry count, and the two columns, `Tournament.RecordPaidEntryCount`, `SyncPaidEntryCountJob`, its `/legacy` endpoint and the Baker branch of the entry-count reader are removed in a migration. The columns carry a `TEMPORARY` XML comment, the glossary and `docs/learnings/backend.md` list them as temporary, and the registrations plan must list their removal. A completed Baker with no stored count shows as "entry count missing" and makes the count "not final" (a warning on marking complete, never a block). When registrations move to the website, the registration (check-in) count replaces this copy. *Supersedes* the ticket's single rule "an entry is one bowler in one squad" for Baker only, and the #297 decision "nothing in this feature queries the Software" for this one stored copy.
- **The rate is never saved.** Staff type a rate on the page; the page shows rate × entries. An amount that was based on the count keeps the count used and is marked if the count later changes (ticket).
- **Starting list from last year** shows last year's payees as blank rows. They are page state only. A row becomes a payee when staff save an amount above zero. *Clarifies* the ticket's "offered as a starting list, with no amounts" (a stored row needs an amount above zero).
- **Payees are bowlers.** If the person is not in the system, staff add them in the Software first; they appear after the Software's bowler sync. This ticket adds no other place to create or enter bowlers. The payee picker leaves out deceased bowlers (a deceased payee's form is out of scope).

### Permissions and portal placement

- **Viewing** the Pay page, entry counts and pay amounts: existing `Tax.ViewReadiness` (Admin, Webmaster, Manager).
- **Entering or changing pay, and marking a year's pay complete:** new permission `Tax.EnterPay` ("Enter Tax Pay", C# `Permissions.EnterTaxPay`). Admin through `Permissions.List`; Webmaster and Manager as explicit `SecurityRoleSeeder` entries. Plain `Permission:` policy, no two-factor code (ticket). Not Tournament Director. No new role.
- **Preparing and filing the 1099-NEC:** existing `Tax.File`, with its two-factor rule, as for the 1099-MISC.
- New sidebar module **Pay** in the existing **Tax Reporting** group (route `/management/tax/pay`). No new group.

### UI flow (confirmed 2026-12-17; mockups will refine it)

New page Tax Reporting → Pay, `/management/tax/pay?year=`.

1. Year defaults to the current Eastern-time year; year picker; header shows pay status (In progress / Complete, by whom and when) and the year's threshold.
2. Entry count panel (loads on its own): one line per tournament ending in the year (name, end date, type, entries, source: squad scores or Software check-ins). Total entries. A "Count not final" notice names each unfinished tournament, tournament without results, and Baker without a count.
3. Rate helper: one box; page shows rate × total entries as a suggestion. Not saved.
4. Payee list: bowler, amount, who entered it and when, a mark if the count changed since the amount was set; edit in place; remove.
5. Add a payee: bowler picker (no deceased), amount (suggestion offered), save. Not found: note to add them in the Software first.
6. Start from last year: on an empty year, last year's payees as blank rows.
7. Mark pay complete: warning (not block) if the count is not final or an amount is marked; any later amount change reopens the year.
8. The 1099 Filing page gains the 1099-NEC form beside the MISC form for the year: review, blocks, prepare, file and status as in #299; pay amounts shown to anyone who can see the review; Feb 1, 2027 deadline; alert and mark if an amount changes after filing.

### Non-functional targets (confirmed 2026-12-17)

1. **Performance.** About 30 tournaments a year and fewer than 10 payees. Computed per request, never an `ICachedQuery`. No paging on the payee list. The entry count is one query over `squad_scores` plus the stored Baker count.
2. **Concurrency.** Optimistic version check on each pay amount and on the year's completion mark: a stale save returns 409 and the page asks to reload.
3. **Security.** Names beside amounts are private financial data. Amounts get `[PrivateData]`; responses are `no-store`; no amount or name in any log or alert (ids only). Every change is audited with who, when, old amount and new amount. No two-factor code to enter pay.
4. **Availability.** The page reads the website's tables only. The Baker count is copied from the Software ahead of time, so a Software outage never breaks the page. A missing Baker count shows as "entry count missing" and the count is "not final".
5. **Retention.** Pay amounts and who entered them are kept for good (tax records). A payee can be removed from a year before filing; after filing, the "amount changed after filing" alert applies.

### Defaults taken from the Phase 1 drafts (2026-12-17; correct any that are wrong)

- **Warning acknowledgement.** `PUT /tax-years/{year}/pay/completion` takes `acknowledgeWarnings`. The server recomputes both warnings (count not final, an amount is marked). If either holds and the flag is false, it returns 409 `TaxPay.Year.WarningsNotAcknowledged`; the page then shows its warning dialog and resends with the flag set.
- **Re-saving the same amount does not reopen the year.** It refreshes the stored count, the entered-by stamps and writes an audit row; that is how staff clear a "marked" amount. An add, a remove or a changed value reopens the year. No separate "reopen" endpoint.
- **"Marked" is computed at read time**, never stored: an amount is marked when the year's current entry count differs from the count stored with it. Every amount is marked when the count changes (the system cannot tell which amounts were based on the count).
- **No last-year endpoint and no picker endpoint.** The page reads `GET /tax-years/{year-1}/pay` and drops the amounts; the payee picker reuses `GET /bowlers`, which already leaves out deceased bowlers.
- **Deceased payee.** Adding one is refused (422); changing or removing an existing row for a bowler who has since died is allowed.
- **Pay is a third part** of `YearlyEarningsTotal` and `ReturnAmounts` (default 0), and `tax_returns.Amounts` gains a `pay` column. Each form's amount sources only add that form's parts.
- **Baker count job.** A separate `SyncPaidEntryCountJob` with its own `/legacy` re-run endpoint, not part of `SyncTournamentResultsJob`. A Scheduled Baker is logged and skipped (the job runs in Hangfire, so it cannot answer 409). It counts `COUNT(*)` of paid `CheckIns` rows on the Baker's squads (not distinct pairs). Zero paid check-ins is a recorded count of 0, final. Only a missing (null) count is a gap.
- **Audit.** Keep the hand-written `TaxPayAmountChange` table: the existing audit store redacts `[PrivateData]` columns, so it cannot hold old and new amounts. Also add `TaxPayAmount` and `TaxPayYear` to the audited types (amounts redacted).
- **`TaxPayYear` has no version column.** Two simultaneous marks hit the primary key and return 409.
- **Stale-page token.** `Version` (xmin, `uint`) is sent to the client and set as the original value before saving. EF accepting that for the xmin property is unverified; first thing to prove in the commit that adds the amount.

## Phase 1: API

Code draft. Nothing here was compiled or run; names were checked by grep against the repo. Where a draft and the repo disagree on a name, the repo wins: fix the plan in the same commit. Paths are under `src/Neba.Api/` unless they start with `tests/` or `src/Neba.Api.Contracts/`. Domain types are `internal` unless noted.

### Corrections that override the functional draft (2026-12-17)

The code drafts found these. Each is already applied in the code below.

- **`ck_tax_returns_amounts` is replaced.** It read `total_amount > 0 AND total_amount = tournament_prize_money + series_payouts`; a NEC return (all pay) would violate it. The migration drops it and re-adds it with `+ pay`.
- **`tax_returns.pay` is physically last.** `AddColumn` appends, so the column lands after the existing columns. Only the configuration orders it by meaning (between `series_payouts` and `total_amount`). The column-order rule applies to new tables only.
- **`xmin` does appear in the migration C#.** Existing migrations list `xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)` in `CreateTable`; keep it. Test code filters `xmin` out of column lists.
- **`TaxPayTournamentFacts.Entries` is `int?`.** Null only for a Baker with no stored count (gap `CountMissing`); a stored 0 is a final count. `TaxPayEntrySource` and `TaxPayCountGap` are SmartEnums.
- **No `TaxForm` database change.** `form` is a plain integer column; no check constraint or index filter names a form value, and the unique indexes include `form`.
- **`YearlyEarningsReader` needs no edit.** `Pay` is a defaulted third parameter of `YearlyEarningsTotal`, so its three `new YearlyEarningsTotal(prize, series)` calls compile as they are.
- **`TaxYearReadinessReader` exists** (the MISC readiness reader). `FormReadinessReader` is new and wraps it for MISC.
- **The Baker job runs in Hangfire**, so a Scheduled Baker cannot return an HTTP 409: the job logs and stops. `Tournament.RecordPaidEntryCount` still returns `TournamentErrors.NotFinished` (409) for a Scheduled tournament. A failed Software query throws; Hangfire retries and logs it, and the stored count stays as it was.
- **The jobs are not registered in DI** (Hangfire creates them), so `LegacyConfiguration` needs no change. Only `LegacyEndpoints` gets a line.
- **Unknown bowler** uses the existing `TaxReportingErrors.BowlerNotFound` (`TaxReporting.Bowler.NotFound`).
- **`DELETE ...?version=` requires the version** (missing is 400). Without it the stale check would not exist.
- **Audit total for the NEC.** `TaxFilingAuditLog` writes the filing's money `Total`. For a 1099-NEC it records form, year and count only, following the decision in `docs/plans/1099-filing.md` ("For NEC, #301 also leaves the money total out of the audit record"). Confirmed by the product owner 2026-12-17.
- **`GetTaxPay` reads `TaxPayReader.ListAsync`** (rows carry the bowler's `Name`, `NecStatus` and `NeedsCorrection`); the handler sorts by list name.
- **Racing reopen.** Two simultaneous amount saves in a completed year both delete the same `TaxPayYear` row; the second throws `DbUpdateConcurrencyException` and returns 409. Rare; the page reloads. An amount saved between the warnings read and the completion insert can leave a year complete on stale warnings; the next amount change reopens it. Both accepted.
- **Version read-back.** Handlers return `Version` read from the entity after `SaveChanges`. That works only if EF maps xmin as generated on add and update, and only if EF accepts a client-sent original value for it. **Prove both in the commit that adds the amount** (test in "Tests").

### Database layer

All new tables are in schema `financial`.

#### `Database/Configurations/TaxPayAmountConfiguration.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TaxPayAmountConfiguration : IEntityTypeConfiguration<TaxPayAmount>
{
    internal const string TableName = "tax_pay_amounts";

    public void Configure(EntityTypeBuilder<TaxPayAmount> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_tax_pay_amounts_amount_positive", "amount > 0");
            table.HasCheckConstraint("ck_tax_pay_amounts_entry_count_when_set_nonnegative", "entry_count_when_set >= 0");
            table.HasCheckConstraint(
                "ck_tax_pay_amounts_tax_year_range",
                $"tax_year BETWEEN {TaxYear.MinYear} AND {TaxYear.MaxYear}");
        });

        builder.ConfigureShadowId();

        builder.Property(pay => pay.Id).IsUlid();
        builder.HasAlternateKey(pay => pay.Id);

        builder.Property(pay => pay.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName);
        builder.Property(pay => pay.TaxYear).IsRequired();
        builder.Property(pay => pay.Amount).HasPrecision(9, 2).IsRequired();
        builder.Property(pay => pay.EntryCountWhenSet).IsRequired();
        builder.Property(pay => pay.EnteredBy).HasMaxLength(64).IsRequired();
        builder.Property(pay => pay.EnteredByName).HasMaxLength(256).IsRequired();
        builder.Property(pay => pay.EnteredAtUtc).IsRequired();

        // As Bowler.Version.
        builder.Property(pay => pay.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        // The year leads: every read is one year's rows. One row per bowler per year.
        builder.HasIndex(pay => new { pay.TaxYear, pay.BowlerId }).IsUnique();

        builder.HasOne<Bowler>()
            .WithMany()
            .HasForeignKey(pay => pay.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
```

#### `Database/Configurations/TaxPayAmountChangeConfiguration.cs` (new; append-only, shadow id, no FK to the pay row)

```csharp
internal sealed class TaxPayAmountChangeConfiguration : IEntityTypeConfiguration<TaxPayAmountChange>
{
    internal const string TableName = "tax_pay_amount_changes";

    public void Configure(EntityTypeBuilder<TaxPayAmountChange> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_tax_pay_amount_changes_amount_change",
                "(old_amount IS NOT NULL OR new_amount IS NOT NULL) AND (old_amount IS NULL OR old_amount > 0) AND (new_amount IS NULL OR new_amount > 0)");
            table.HasCheckConstraint("ck_tax_pay_amount_changes_entry_count_nonnegative", "entry_count >= 0");
        });

        builder.ConfigureShadowId();

        builder.Property(change => change.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName);
        builder.Property(change => change.TaxYear).IsRequired();
        builder.Property(change => change.OldAmount).HasPrecision(9, 2);
        builder.Property(change => change.NewAmount).HasPrecision(9, 2);
        builder.Property(change => change.EntryCount).IsRequired();
        builder.Property(change => change.ChangedBy).HasMaxLength(64).IsRequired();
        builder.Property(change => change.ChangedByName).HasMaxLength(256).IsRequired();
        builder.Property(change => change.ChangedAtUtc).IsRequired();

        builder.HasIndex(change => new { change.TaxYear, change.BowlerId, change.ChangedAtUtc });

        // Restrict, so a bowler with pay history can never be deleted. Rows outlive a removed pay row.
        builder.HasOne<Bowler>()
            .WithMany()
            .HasForeignKey(change => change.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
```

Re-saving the same amount writes a change row with old = new; the check allows it. `[PrivateData]` sits on the domain class. This table is never added to the audited list.

#### `Database/Configurations/TaxPayYearConfiguration.cs` (new; no version, no shadow id, like `TaxReportingThresholdConfiguration`)

```csharp
internal sealed class TaxPayYearConfiguration : IEntityTypeConfiguration<TaxPayYear>
{
    internal const string TableName = "tax_pay_years";

    public void Configure(EntityTypeBuilder<TaxPayYear> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema, table =>
            table.HasCheckConstraint(
                "ck_tax_pay_years_tax_year_range",
                $"tax_year BETWEEN {TaxYear.MinYear} AND {TaxYear.MaxYear}"));

        // Keyed by the year, never generated. A second simultaneous mark hits this key.
        builder.HasKey(year => year.TaxYear);
        builder.Property(year => year.TaxYear).ValueGeneratedNever();

        builder.Property(year => year.CompletedBy).HasMaxLength(64).IsRequired();
        builder.Property(year => year.CompletedByName).HasMaxLength(256).IsRequired();
        builder.Property(year => year.CompletedAtUtc).IsRequired();
    }
}
```

A duplicate mark is a unique violation, which `EntityFramework.Exceptions` turns into `UniqueConstraintException` (the 409).

#### Edits to existing database files

`Database/Configurations/TournamentConfiguration.cs`: add the check to the `ToTable` call and two columns after the `ResultsRecordedAt` block.

```csharp
builder.ToTable("tournaments", AppDbContext.DefaultSchema, table =>
    // TEMPORARY: remove when registrations move to the website. See docs/plans/1099-nec-pay.md "Removing the temporary Baker count".
    table.HasCheckConstraint(
        "ck_tournaments_paid_entry_count_nonnegative",
        "paid_entry_count IS NULL OR paid_entry_count >= 0"));
// ...
// TEMPORARY: remove when registrations move to the website. The Baker's paid check-ins in the Software, copied by
// SyncPaidEntryCountJob. Null until copied; always null for a non-Baker.
builder.Property(tournament => tournament.PaidEntryCount)
    .HasColumnName("paid_entry_count");

// TEMPORARY: remove when registrations move to the website.
builder.Property(tournament => tournament.PaidEntryCountCopiedAtUtc)
    .HasColumnName("paid_entry_count_copied_at_utc");
```

(If `ToTable` already has a callback, add the check inside it.) `Tournament` is audited, so both columns join its change rows automatically.

`Database/Configurations/TaxReturnConfiguration.cs`:

```csharp
// in the ToTable callback, replace ck_tax_returns_amounts:
table.HasCheckConstraint(
    "ck_tax_returns_amounts",
    "total_amount > 0 AND total_amount = tournament_prize_money + series_payouts + pay");

// in ConfigureSentValues, between series_payouts and total_amount:
amounts.Property(a => a.Pay)
    .HasColumnName("pay").HasPrecision(9, 2).IsRequired();
```

Do not add `HasDefaultValue(0m)`: EF would treat 0 as unset on insert. The migration's `defaultValue: 0m` fills existing rows only, as `is_scholarship` did (check that property's configuration and match it).

`Database/AppDbContext.cs`:

```csharp
internal DbSet<TaxPayAmount> TaxPayAmounts => Set<TaxPayAmount>();
internal DbSet<TaxPayYear> TaxPayYears => Set<TaxPayYear>();
internal DbSet<TaxPayAmountChange> TaxPayAmountChanges => Set<TaxPayAmountChange>();
// after TaxReturnConfiguration:
modelBuilder.ApplyConfiguration(new TaxPayAmountConfiguration());
modelBuilder.ApplyConfiguration(new TaxPayAmountChangeConfiguration());
modelBuilder.ApplyConfiguration(new TaxPayYearConfiguration());
// ConfigureConventions, after TaxFilingId:
configurationBuilder.Properties<TaxPayAmountId>()
    .HaveConversion<UlidTypedIdConverter<TaxPayAmountId>>();
```

`Auditing/AuditingConfiguration.cs`, `AppDbContextAuditedTypes`: add `typeof(TaxPayAmount), typeof(TaxPayYear)` after `typeof(TaxFiling)`. Never add `TaxPayAmountChange` (it would duplicate itself in the Azure table). Re-accept the `AuditClassificationInventoryTests` snapshot (check its format; the amounts show redacted, `TaxPayAmountChange` shows not audited, and the new `Tournament` and `TaxReturn.Pay` columns appear).

#### Migration `AddTaxPay` (`Database/Migrations/<stamp>_AddTaxPay.cs`)

Written as the generated file should look after the hand reorder. Run `dotnet ef migrations add AddTaxPay --context AppDbContext --output-dir Database/Migrations`, then compare. The tool writes the `.Designer.cs` and `AppDbContextModelSnapshot.cs`; never edit those by hand. The migration is `20261218040204_AddTaxPay` (the tool named its class with the stamp; renamed to `AddTaxPay`). Before it the latest was `20261217154036_AddSkippedResultScholarship`; if another migration merges first, update `PreviousMigration` in the test. A hotfix cannot carry this migration. Replace `<MinYear>` and `<MaxYear>` with the literals of `TaxYear.MinYear` and `TaxYear.MaxYear` (the tool interpolates them).

```csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Neba.Api.Database.Migrations;

/// <inheritdoc />
public partial class AddTaxPay : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "paid_entry_count", schema: "app", table: "tournaments", type: "integer", nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "paid_entry_count_copied_at_utc", schema: "app", table: "tournaments",
            type: "timestamp with time zone", nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "pay", schema: "financial", table: "tax_returns",
            type: "numeric(9,2)", precision: 9, scale: 2, nullable: false, defaultValue: 0m);

        migrationBuilder.CreateTable(
            name: "tax_pay_amounts",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                domain_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tax_year = table.Column<int>(type: "integer", nullable: false),
                amount = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: false),
                entry_count_when_set = table.Column<int>(type: "integer", nullable: false),
                entered_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                entered_by_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                entered_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tax_pay_amounts", x => x.id);
                table.UniqueConstraint("ak_tax_pay_amounts_domain_id", x => x.domain_id);
                table.CheckConstraint("ck_tax_pay_amounts_amount_positive", "amount > 0");
                table.CheckConstraint("ck_tax_pay_amounts_entry_count_when_set_nonnegative", "entry_count_when_set >= 0");
                table.CheckConstraint("ck_tax_pay_amounts_tax_year_range", "tax_year BETWEEN <MinYear> AND <MaxYear>");
                table.ForeignKey(
                    name: "fk_tax_pay_amounts_bowlers_bowler_id", column: x => x.bowler_id,
                    principalSchema: "app", principalTable: "bowlers", principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "tax_pay_amount_changes",
            schema: "financial",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                bowler_id = table.Column<string>(type: "character(26)", fixedLength: true, maxLength: 26, nullable: false),
                tax_year = table.Column<int>(type: "integer", nullable: false),
                old_amount = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                new_amount = table.Column<decimal>(type: "numeric(9,2)", precision: 9, scale: 2, nullable: true),
                entry_count = table.Column<int>(type: "integer", nullable: false),
                changed_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                changed_by_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                changed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tax_pay_amount_changes", x => x.id);
                table.CheckConstraint("ck_tax_pay_amount_changes_amount_change", "(old_amount IS NOT NULL OR new_amount IS NOT NULL) AND (old_amount IS NULL OR old_amount > 0) AND (new_amount IS NULL OR new_amount > 0)");
                table.CheckConstraint("ck_tax_pay_amount_changes_entry_count_nonnegative", "entry_count >= 0");
                table.ForeignKey(
                    name: "fk_tax_pay_amount_changes_bowlers_bowler_id", column: x => x.bowler_id,
                    principalSchema: "app", principalTable: "bowlers", principalColumn: "domain_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "tax_pay_years",
            schema: "financial",
            columns: table => new
            {
                tax_year = table.Column<int>(type: "integer", nullable: false),
                completed_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                completed_by_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tax_pay_years", x => x.tax_year);
                table.CheckConstraint("ck_tax_pay_years_tax_year_range", "tax_year BETWEEN <MinYear> AND <MaxYear>");
            });

        migrationBuilder.AddCheckConstraint(
            name: "ck_tournaments_paid_entry_count_nonnegative", schema: "app", table: "tournaments",
            sql: "paid_entry_count IS NULL OR paid_entry_count >= 0");

        // The return total now includes pay. Existing rows have pay = 0, so they still satisfy it.
        migrationBuilder.DropCheckConstraint(name: "ck_tax_returns_amounts", schema: "financial", table: "tax_returns");
        migrationBuilder.AddCheckConstraint(
            name: "ck_tax_returns_amounts", schema: "financial", table: "tax_returns",
            sql: "total_amount > 0 AND total_amount = tournament_prize_money + series_payouts + pay");

        migrationBuilder.CreateIndex(
            name: "ix_tax_pay_amount_changes_bowler_id", schema: "financial", table: "tax_pay_amount_changes", column: "bowler_id");
        migrationBuilder.CreateIndex(
            name: "ix_tax_pay_amount_changes_tax_year_bowler_id_changed_at_utc", schema: "financial",
            table: "tax_pay_amount_changes", columns: new[] { "tax_year", "bowler_id", "changed_at_utc" });
        migrationBuilder.CreateIndex(
            name: "ix_tax_pay_amounts_bowler_id", schema: "financial", table: "tax_pay_amounts", column: "bowler_id");
        migrationBuilder.CreateIndex(
            name: "ix_tax_pay_amounts_tax_year_bowler_id", schema: "financial", table: "tax_pay_amounts",
            columns: new[] { "tax_year", "bowler_id" }, unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "tax_pay_amount_changes", schema: "financial");
        migrationBuilder.DropTable(name: "tax_pay_amounts", schema: "financial");
        migrationBuilder.DropTable(name: "tax_pay_years", schema: "financial");

        migrationBuilder.DropCheckConstraint(
            name: "ck_tournaments_paid_entry_count_nonnegative", schema: "app", table: "tournaments");

        // Fails if a 1099-NEC return exists (its total is all pay). Down is for development; a deployed database rolls forward.
        migrationBuilder.DropCheckConstraint(name: "ck_tax_returns_amounts", schema: "financial", table: "tax_returns");
        migrationBuilder.AddCheckConstraint(
            name: "ck_tax_returns_amounts", schema: "financial", table: "tax_returns",
            sql: "total_amount > 0 AND total_amount = tournament_prize_money + series_payouts");

        migrationBuilder.DropColumn(name: "pay", schema: "financial", table: "tax_returns");
        migrationBuilder.DropColumn(name: "paid_entry_count", schema: "app", table: "tournaments");
        migrationBuilder.DropColumn(name: "paid_entry_count_copied_at_utc", schema: "app", table: "tournaments");
    }
}
```

Check the generated file for: `xmin` listed in `CreateTable` (kept), the check-constraint swap emitted as drop plus add (if EF emits nothing, the configuration text differs from the snapshot), nothing dropped or renamed, only additions apart from the one constraint swap. Both tournament columns stay null: no backfill is possible, because a migration cannot reach the Software.

#### Readers (`Features/TaxReporting/`)

`TaxPayEntryCountReader.cs` (new):

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// One line per tournament ending in a tax year, with its entry count: distinct (bowler, squad) pairs from squad scores,
/// or for a Baker the paid check-in count copied from the Software. Read fresh on every request; never cached.
/// </summary>
internal sealed class TaxPayEntryCountReader(AppDbContext appDbContext)
{
    public async Task<IReadOnlyList<TaxPayTournamentFacts>> ReadAsync(int year, CancellationToken cancellationToken)
    {
        var window = TaxYear.Window(year);
        var start = window.Start;
        var end = window.End;

        // Copies TaxYearWindow.Contains. Cancelled never shows; Scheduled does, so the page can name it as unfinished.
        var inYear = appDbContext.Tournaments.AsNoTracking()
            .Where(tournament => tournament.EndDate >= start
                && tournament.EndDate < end
                && tournament.Status != TournamentStatus.Cancelled);

        // Command 1: the lines.
        var tournaments = await inYear
            .OrderBy(tournament => tournament.EndDate)
            .ThenBy(tournament => tournament.Name)
            .Select(tournament => new TournamentRow
            {
                Id = tournament.Id,
                Name = tournament.Name,
                EndDate = tournament.EndDate,
                Type = tournament.TournamentType,
                Status = tournament.Status,
                ResultsRecorded = tournament.ResultsRecordedAt != null,
                PaidEntryCount = tournament.PaidEntryCount,
            })
            .ToListAsync(cancellationToken);

        // Command 2: distinct (tournament, squad, bowler) rows first, then count per tournament. Game rows never multiply.
        // A Baker has no squad scores, so it is left out; its count is stored.
        var scored = await inYear
            // Copies TournamentEarningsRules.Counts. Only a Completed or Truncated tournament counts.
            .Where(tournament => (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
                && tournament.TournamentType != TournamentType.Baker)
            .SelectMany(tournament => tournament.Squads.Select(squad => new { TournamentId = tournament.Id, SquadId = squad.Id }))
            .Join(
                appDbContext.SquadScores.AsNoTracking(),
                squad => squad.SquadId,
                score => score.SquadId,
                (squad, score) => new { squad.TournamentId, squad.SquadId, score.BowlerId })
            .Distinct()
            .GroupBy(entry => entry.TournamentId)
            .Select(entries => new { TournamentId = entries.Key, Entries = entries.Count() })
            .ToDictionaryAsync(entries => entries.TournamentId, entries => entries.Entries, cancellationToken);

        return [.. tournaments.Select(row => ToFacts(row, scored))];
    }

    private static TaxPayTournamentFacts ToFacts(TournamentRow row, IReadOnlyDictionary<TournamentId, int> scored)
    {
        // A tournament that does not count shows 0 entries. A Baker uses the stored count; null stays null so
        // TaxPayCountRules can report CountMissing. Anything else with no score rows has zero.
        var counts = TournamentEarningsRules.Counts(row.Status);
        var isBaker = row.Type == TournamentType.Baker;

        int? entries = !counts
            ? 0
            : isBaker
                ? row.PaidEntryCount
                : scored.GetValueOrDefault(row.Id);

        return new TaxPayTournamentFacts(
            row.Id, row.Name, row.EndDate, row.Type, row.Status, row.ResultsRecorded, entries,
            isBaker ? TaxPayEntrySource.SoftwareCheckIns : TaxPayEntrySource.SquadScores);
    }

    // A query-only shape, a member-init type so EF can project into it (as YearlyEarningsReader's records).
    private sealed record TournamentRow
    {
        public required TournamentId Id { get; init; }
        public required string Name { get; init; }
        public required DateOnly EndDate { get; init; }
        public required TournamentType Type { get; init; }
        public required TournamentStatus Status { get; init; }
        public required bool ResultsRecorded { get; init; }
        public required int? PaidEntryCount { get; init; }
    }
}
```

Two SQL commands and nothing else. Distinct-then-count avoids relying on a multi-column `COUNT(DISTINCT ...)`; if EF will not translate the second query, group the raw `(TournamentId, SquadId, BowlerId)` rows in memory (a few thousand rows). The `(squad_id, bowler_id, game_number)` alternate key serves the join. A Scheduled Baker shows 0 (it does not count) and the rules still report `Unfinished`. The SQL `Where` copies `TournamentEarningsRules.Counts`; the pin test fails if the two drift.

`TaxPayReader.cs` (new; `AsNoTracking`, never cached):

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>What GetTaxPay shows for one year, plus the two small reads the pay handlers need. Never cached.</summary>
internal sealed class TaxPayReader(AppDbContext appDbContext)
{
    /// <summary>The year's pay rows, highest amount first, each with its bowler's live 1099-NEC return state.</summary>
    public async Task<IReadOnlyList<TaxPayRow>> ListAsync(int year, CancellationToken cancellationToken)
    {
        var amounts = await appDbContext.TaxPayAmounts.AsNoTracking()
            .Where(pay => pay.TaxYear == year)
            .Join(
                appDbContext.Bowlers.AsNoTracking(),
                pay => pay.BowlerId,
                bowler => bowler.Id,
                (pay, bowler) => new AmountRow
                {
                    BowlerId = pay.BowlerId,
                    Name = bowler.Name,
                    IsDeceased = bowler.IsDeceased,
                    Amount = pay.Amount,
                    EntryCountWhenSet = pay.EntryCountWhenSet,
                    EnteredByName = pay.EnteredByName,
                    EnteredAtUtc = pay.EnteredAtUtc,
                    Version = pay.Version,
                })
            .ToListAsync(cancellationToken);

        if (amounts.Count == 0)
        {
            return [];
        }

        var bowlerIds = amounts.ConvertAll(row => row.BowlerId);

        // At most one live NEC return per bowler and year (the unique index has a live filter). Copies TaxReturnStatus.IsLive:
        // not Rejected and not Discarded.
        var returns = await appDbContext.TaxReturns.AsNoTracking()
            .Where(taxReturn => taxReturn.Form == TaxForm.Nec1099
                && taxReturn.TaxYear == year
                && bowlerIds.Contains(taxReturn.BowlerId)
                && taxReturn.Status != TaxReturnStatus.Rejected
                && taxReturn.Status != TaxReturnStatus.Discarded)
            .Select(taxReturn => new { taxReturn.BowlerId, taxReturn.Status, taxReturn.EarningsChangedAtUtc })
            .ToDictionaryAsync(taxReturn => taxReturn.BowlerId, cancellationToken);

        return [.. amounts
            .OrderByDescending(row => row.Amount)
            .ThenBy(row => row.BowlerId)
            .Select(row =>
            {
                var found = returns.GetValueOrDefault(row.BowlerId);

                return new TaxPayRow(
                    row.BowlerId, row.Name, row.IsDeceased, row.Amount, row.EntryCountWhenSet,
                    row.EnteredByName, row.EnteredAtUtc, row.Version, found?.Status,
                    // Copies TaxReturn.NeedsCorrection: sent, and earnings changed since.
                    found is { Status.IsSent: true, EarningsChangedAtUtc: not null });
            })];
    }

    /// <summary>The completion mark, or null when the year is in progress.</summary>
    public Task<TaxPayYear?> ReadYearAsync(int year, CancellationToken cancellationToken)
        => appDbContext.TaxPayYears.AsNoTracking()
            .SingleOrDefaultAsync(payYear => payYear.TaxYear == year, cancellationToken);

    /// <summary>The entry count stored with each amount of the year. The marked rule runs in C#, so there is no SQL copy of it.</summary>
    public async Task<IReadOnlyList<int>> ListEntryCountsWhenSetAsync(int year, CancellationToken cancellationToken)
        => await appDbContext.TaxPayAmounts.AsNoTracking()
            .Where(pay => pay.TaxYear == year)
            .Select(pay => pay.EntryCountWhenSet)
            .ToListAsync(cancellationToken);

    /// <summary>Whether a sent return of this form exists for the bowler and year.</summary>
    public async Task<bool> HasSentReturnAsync(TaxForm form, int year, BowlerId bowlerId, CancellationToken cancellationToken)
    {
        // Status.IsSent is a C# rule, so read the status and decide in memory (one row at most).
        var status = await appDbContext.TaxReturns.AsNoTracking()
            .Where(taxReturn => taxReturn.Form == form && taxReturn.TaxYear == year && taxReturn.BowlerId == bowlerId
                && taxReturn.Status != TaxReturnStatus.Rejected && taxReturn.Status != TaxReturnStatus.Discarded)
            .Select(taxReturn => taxReturn.Status)
            .SingleOrDefaultAsync(cancellationToken);

        return status is { IsSent: true };
    }

    private sealed record AmountRow
    {
        public required BowlerId BowlerId { get; init; }
        public required Name Name { get; init; }
        public required bool IsDeceased { get; init; }
        public required decimal Amount { get; init; }
        public required int EntryCountWhenSet { get; init; }
        public required string EnteredByName { get; init; }
        public required DateTimeOffset EnteredAtUtc { get; init; }
        public required uint Version { get; init; }
    }
}

/// <summary>One pay row for the page. The handler formats Name with ToListName and computes the marked flag from TaxPayCountRules.</summary>
internal sealed record TaxPayRow(
    BowlerId BowlerId,
    Name Name,
    bool IsDeceased,
    decimal Amount,
    int EntryCountWhenSet,
    string EnteredByName,
    DateTimeOffset EnteredAtUtc,
    uint Version,
    TaxReturnStatus? NecStatus,
    bool NeedsCorrection);
```

If EF will not project the owned `Name` from a join into a member-init record, use the two-step shape `GetTaxFilingQueryHandler` uses: query the pay rows, then `new { bowler.Id, bowler.Name, bowler.IsDeceased }` for `ids.Contains(bowler.Id)`, and combine in memory.

#### Writing with a client version (`xmin`)

Nothing in the repo sets an original value today (the only `OriginalValue` hits are the audit scrubber), so this is unproven. `EntityEntry.Property(...).OriginalValue` is EF's documented way to apply a client-sent row version; `IsRowVersion()` makes it a concurrency token, and the UPDATE or DELETE then carries `WHERE xmin = @original`. The handlers do an early compare (a save that changes nothing sends no SQL and would pass a stale version), then set the original value before `SaveChanges`:

```csharp
if (pay.Version != expectedVersion) { return TaxPayErrors.AmountConcurrentChange; }
db.Entry(pay).Property(row => row.Version).OriginalValue = expectedVersion;
```

Prove in an integration test: load, save with `OriginalValue = pay.Version`, save again with the old value, expect `DbUpdateConcurrencyException`. Also prove that `Version` reads back as the new xmin after `SaveChanges` (the response needs it) and that the audit interceptor does not choke on a manually set original value. Fallback if EF refuses: compare in the handler only and take a row lock for the save (a small race remains).

#### Migration test

`tests/Neba.Api.Tests/Database/Migrations/AddTaxPayMigrationTests.cs` copies `AddTaxReportingEarningsMigrationTests` and `AddTinMatchingMigrationTests` (copy their `CountTablesAsync` helper). Traits `[IntegrationTest]`, `[Component("TaxReporting")]`; `PreviousMigration = "20261217154036_AddSkippedResultScholarship"`; `InitializeAsync` migrates to the latest first. Facts:

```csharp
[Fact(DisplayName = "Up should create the three pay tables with ordered columns, and Down should drop them")]
public async Task Up_ShouldCreateTables_AndDownShouldDropThem()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    await using var context = fixture.CreateDbContext();
    var migrator = context.GetService<IMigrator>();
    await migrator.MigrateAsync(PreviousMigration, ct);
    var before = await CountTablesAsync(context, ct);

    // Act
    await migrator.MigrateAsync(cancellationToken: ct);
    var amounts = await ColumnsAsync(context, "tax_pay_amounts", ct);
    var changes = await ColumnsAsync(context, "tax_pay_amount_changes", ct);
    var years = await ColumnsAsync(context, "tax_pay_years", ct);
    await migrator.MigrateAsync(PreviousMigration, ct);
    var afterDown = await CountTablesAsync(context, ct);

    // Assert
    before.ShouldBe(0);
    amounts.ShouldBe(["id", "domain_id", "bowler_id", "tax_year", "amount", "entry_count_when_set", "entered_by", "entered_by_name", "entered_at_utc"]);
    changes.ShouldBe(["id", "bowler_id", "tax_year", "old_amount", "new_amount", "entry_count", "changed_by", "changed_by_name", "changed_at_utc"]);
    years.ShouldBe(["tax_year", "completed_by", "completed_by_name", "completed_at_utc"]);
    afterDown.ShouldBe(0);
}

// ColumnsAsync reads information_schema.columns ordered by ordinal_position and drops "xmin".
```

Other facts: `Up should add nullable temporary Baker count columns and a pay column that defaults to zero` (reads `information_schema.columns` for `paid_entry_count%` and `pay`, and `pg_get_constraintdef` of `ck_tax_returns_amounts` contains `pay`; mark the test with a `TEMPORARY` comment for the Baker columns); `Down should restore the return amounts check and drop the new columns`; a Theory `Check constraints should refuse impossible pay rows` (raw `INSERT` of amount 0, entry count -1, year 1 each expecting the named constraint in `PostgresException.ConstraintName`); `One bowler should have one pay row a year` (insert twice, expect `ix_tax_pay_amounts_tax_year_bowler_id`). Foreign keys to bowlers are `Restrict` (`confdeltype = 'r'`). A "tournaments survive" check by raw insert is not possible at the previous migration (every NOT NULL column would be needed); the nullable and no-default assertions cover it.

#### Bowler foreign key inventory snapshot

`tests/Neba.Api.Tests/Database/BowlerForeignKeyInventoryTests.Model_ShouldListEveryBowlerForeignKey.verified.txt`: add, in sorted order between `squad_scores.bowler_id (SquadScore),` and `tax_returns.bowler_id (TaxReturn),`:

```
  tax_pay_amount_changes.bowler_id (TaxPayAmountChange),
  tax_pay_amounts.bowler_id (TaxPayAmount),
```

Run the test and copy the `.received.txt` over the `.verified.txt`. The test's comment says a new bowler FK must be added to the bowler merge flow (#131); note this in the PR.

### Domain (`Features/TaxReporting/Domain/`)

```csharp
// TaxPayAmountId.cs
using StronglyTypedIds;
namespace Neba.Api.Features.TaxReporting.Domain;
/// <summary>Unique identifier for a pay amount.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct TaxPayAmountId;
```

```csharp
// TaxPayEntrySource.cs, TaxPayCountGap.cs, TaxPayTournamentFacts.cs
internal sealed class TaxPayEntrySource : SmartEnum<TaxPayEntrySource>
{
    public static readonly TaxPayEntrySource SquadScores = new(TaxPayEntrySourceValues.SquadScores, 0);
    /// <summary>TEMPORARY: remove when registrations move to the website.</summary>
    public static readonly TaxPayEntrySource SoftwareCheckIns = new(TaxPayEntrySourceValues.SoftwareCheckIns, 1);
    private TaxPayEntrySource(string name, int value) : base(name, value) { }
}

internal sealed class TaxPayCountGap : SmartEnum<TaxPayCountGap>
{
    public static readonly TaxPayCountGap Unfinished = new(TaxPayCountGapValues.Unfinished, 0);
    public static readonly TaxPayCountGap NoResults = new(TaxPayCountGapValues.NoResults, 1);
    /// <summary>TEMPORARY: remove when registrations move to the website.</summary>
    public static readonly TaxPayCountGap CountMissing = new(TaxPayCountGapValues.CountMissing, 2);
    private TaxPayCountGap(string name, int value) : base(name, value) { }
}

/// <summary>One tournament's part of a year's entry count. Entries is null only for a Baker with no stored count.</summary>
internal sealed record TaxPayTournamentFacts(
    TournamentId Id, string Name, DateOnly EndDate, TournamentType Type, TournamentStatus Status,
    bool ResultsRecorded, int? Entries, TaxPayEntrySource Source);
```

```csharp
// TaxPayCountRules.cs
internal static class TaxPayCountRules
{
    /// <summary>The one gap that keeps a tournament from being final, or null. A Cancelled tournament has none.</summary>
    public static TaxPayCountGap? Gap(TaxPayTournamentFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        if (facts.Status == TournamentStatus.Cancelled) { return null; }
        if (facts.Status == TournamentStatus.Scheduled) { return TaxPayCountGap.Unfinished; }
        if (facts.Source == TaxPayEntrySource.SoftwareCheckIns && facts.Entries is null) { return TaxPayCountGap.CountMissing; }

        return facts.ResultsRecorded ? null : TaxPayCountGap.NoResults;
    }

    /// <summary>Entries of Completed and Truncated tournaments. The reader's SQL copies TournamentEarningsRules.Counts.</summary>
    public static int Total(IEnumerable<TaxPayTournamentFacts> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return facts.Where(f => TournamentEarningsRules.Counts(f.Status)).Sum(f => f.Entries ?? 0);
    }

    public static bool IsFinal(IEnumerable<TaxPayTournamentFacts> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return facts.All(f => Gap(f) is null);
    }

    public static bool IsMarked(int entryCountWhenSet, int currentTotal) => entryCountWhenSet != currentTotal;

    public static bool AnyMarked(IEnumerable<int> countsWhenSet, int currentTotal)
    {
        ArgumentNullException.ThrowIfNull(countsWhenSet);
        return countsWhenSet.Any(count => IsMarked(count, currentTotal));
    }
}
```

```csharp
// TaxPayErrors.cs
internal static class TaxPayErrors
{
    private const string Prefix = "TaxPay.";
    public static readonly Error NotAuthorized = Error.Forbidden(Prefix + "NotAuthorized", "The person entering pay could not be identified.");
    public static readonly Error YearInvalid = Error.Validation(Prefix + "Year.Invalid", "The tax year is outside the supported range.");
    public static readonly Error AmountInvalid = Error.Validation(Prefix + "Amount.Invalid", "The amount must be above zero, in whole cents, and at most 9,999,999.99.");
    public static readonly Error AmountAlreadyExists = Error.Conflict(Prefix + "Amount.AlreadyExists", "This bowler already has an amount for the year. Reload and change it.");
    public static readonly Error AmountConcurrentChange = Error.Conflict(Prefix + "Amount.ConcurrentChange", "The amount changed or was removed. Reload and try again.");
    public static readonly Error YearWarningsNotAcknowledged = Error.Conflict(Prefix + "Year.WarningsNotAcknowledged", "The count is not final or an amount is marked. Confirm to mark the year complete.");
    public static readonly Error YearConcurrentChange = Error.Conflict(Prefix + "Year.ConcurrentChange", "The year changed. Reload and try again.");

    public static Error BowlerNotSelectable(BowlerId bowlerId)
        => Error.Validation(Prefix + "Bowler.NotSelectable", "This bowler cannot be chosen.",
            new Dictionary<string, object> { ["BowlerId"] = bowlerId.ToString() });
}
```

```csharp
// TaxPayAmount.cs
internal sealed class TaxPayAmount
{
    public const decimal MaxAmount = 9_999_999.99m;     // numeric(9,2)

    private TaxPayAmount() { }

    public TaxPayAmountId Id { get; private init; }
    public BowlerId BowlerId { get; private init; }
    public int TaxYear { get; private init; }
    [PrivateData] public decimal Amount { get; private set; }
    /// <summary>The year's entry count when the amount was last saved.</summary>
    public int EntryCountWhenSet { get; private set; }
    public string EnteredBy { get; private set; } = null!;
    [PrivateData] public string EnteredByName { get; private set; } = null!;
    public DateTimeOffset EnteredAtUtc { get; private set; }
    /// <summary>The row version (xmin). Set by the database.</summary>
    [SuppressMessage("Major Code Smell", "S1144", Justification = "EF writes the row version through the setter.")]
    [SuppressMessage("Roslynator", "RCS1170", Justification = "EF writes the row version through the setter.")]
    public uint Version { get; private set; }

    public static ErrorOr<TaxPayAmount> Create(
        BowlerId bowlerId, int taxYear, decimal amount, FilingActor actor, int entryCount, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentOutOfRangeException.ThrowIfNegative(entryCount);

        if (taxYear is < Domain.TaxYear.MinYear or > Domain.TaxYear.MaxYear) { return TaxPayErrors.YearInvalid; }
        if (!IsValid(amount)) { return TaxPayErrors.AmountInvalid; }

        return new TaxPayAmount
        {
            Id = TaxPayAmountId.New(), BowlerId = bowlerId, TaxYear = taxYear, Amount = amount,
            EntryCountWhenSet = entryCount, EnteredBy = actor.Id, EnteredByName = actor.Name, EnteredAtUtc = now,
        };
    }

    /// <summary>True when the value changed. Saving the same value still refreshes the count and stamps.</summary>
    public ErrorOr<bool> ChangeAmount(decimal amount, FilingActor actor, int entryCount, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentOutOfRangeException.ThrowIfNegative(entryCount);

        if (!IsValid(amount)) { return TaxPayErrors.AmountInvalid; }

        var changed = amount != Amount;
        Amount = amount; EntryCountWhenSet = entryCount;
        EnteredBy = actor.Id; EnteredByName = actor.Name; EnteredAtUtc = now;

        return changed;
    }

    public bool IsMarkedFor(int currentTotal) => TaxPayCountRules.IsMarked(EntryCountWhenSet, currentTotal);

    /// <summary>The audit row for the state now held; <paramref name="oldAmount"/> is null for an add.</summary>
    public TaxPayAmountChange RecordChange(decimal? oldAmount)
        => TaxPayAmountChange.Create(BowlerId, TaxYear, oldAmount, Amount, EntryCountWhenSet, EnteredBy, EnteredByName, EnteredAtUtc);

    /// <summary>The audit row for removing this amount. The caller deletes the row.</summary>
    public TaxPayAmountChange Remove(FilingActor actor, int entryCount, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return TaxPayAmountChange.Create(BowlerId, TaxYear, Amount, null, entryCount, actor.Id, actor.Name, now);
    }

    private static bool IsValid(decimal amount) => amount > 0 && amount <= MaxAmount && decimal.Round(amount, 2) == amount;

    public override string ToString() => Id.ToString();
}
```

```csharp
// TaxPayAmountChange.cs  (append-only; no Id member, EF adds a shadow id)
internal sealed class TaxPayAmountChange
{
    private TaxPayAmountChange() { }
    public BowlerId BowlerId { get; private init; }
    public int TaxYear { get; private init; }
    [PrivateData] public decimal? OldAmount { get; private init; }
    [PrivateData] public decimal? NewAmount { get; private init; }
    public int EntryCount { get; private init; }
    public string ChangedBy { get; private init; } = null!;
    [PrivateData] public string ChangedByName { get; private init; } = null!;
    public DateTimeOffset ChangedAtUtc { get; private init; }

    internal static TaxPayAmountChange Create(
        BowlerId bowlerId, int taxYear, decimal? oldAmount, decimal? newAmount, int entryCount,
        string changedBy, string changedByName, DateTimeOffset changedAtUtc)
        => new() { BowlerId = bowlerId, TaxYear = taxYear, OldAmount = oldAmount, NewAmount = newAmount,
                   EntryCount = entryCount, ChangedBy = changedBy, ChangedByName = changedByName, ChangedAtUtc = changedAtUtc };

    public override string ToString() => BowlerId.ToString();
}
```

```csharp
// TaxPayYear.cs  (key TaxYear; a row means complete; no Version)
internal sealed class TaxPayYear
{
    private TaxPayYear() { }
    public int TaxYear { get; private init; }
    public string CompletedBy { get; private init; } = null!;
    [PrivateData] public string CompletedByName { get; private init; } = null!;
    public DateTimeOffset CompletedAtUtc { get; private init; }

    /// <summary>The handler passes the facts. A warning needs acknowledging; it never blocks.</summary>
    public static ErrorOr<TaxPayYear> MarkComplete(
        int taxYear, FilingActor actor, DateTimeOffset now, bool hasWarnings, bool acknowledged)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (taxYear is < Domain.TaxYear.MinYear or > Domain.TaxYear.MaxYear) { return TaxPayErrors.YearInvalid; }
        if (hasWarnings && !acknowledged) { return TaxPayErrors.YearWarningsNotAcknowledged; }

        return new TaxPayYear { TaxYear = taxYear, CompletedBy = actor.Id, CompletedByName = actor.Name, CompletedAtUtc = now };
    }
}
```

`FilingActor` is the existing domain record (`Id`, `Name`, two-factor time); pay passes a null two-factor time. `CompletedByName`, `EnteredByName` and `ChangedByName` carry `[PrivateData]`: names beside amounts are private.

`Features/Tournaments/Domain/Tournament.cs` (edit):

```csharp
/// <summary>TEMPORARY: remove when registrations move to the website. Paid Software check-ins of a Baker.</summary>
public int? PaidEntryCount { get; private set; }

/// <summary>TEMPORARY: remove when registrations move to the website. When the count was copied.</summary>
public DateTimeOffset? PaidEntryCountCopiedAtUtc { get; private set; }

/// <summary>TEMPORARY: remove when registrations move to the website. Stores a Baker's paid check-in count.</summary>
public ErrorOr<Updated> RecordPaidEntryCount(int count, DateTimeOffset now)
{
    if (TournamentType != TournamentType.Baker) { return TournamentErrors.PaidEntryCountNotBaker; }
    if (Status == TournamentStatus.Scheduled) { return TournamentErrors.NotFinished; }
    if (count < 0) { return TournamentErrors.PaidEntryCountNegative; }

    PaidEntryCount = count;
    PaidEntryCountCopiedAtUtc = TruncateToMicroseconds(now);

    return Result.Updated;
}
```

`Features/Tournaments/Domain/TournamentErrors.cs` (add; grep found no `NotFinished` today):

```csharp
public static readonly Error PaidEntryCountNotBaker = Error.Validation("Tournament.PaidEntryCount.NotBaker", "Only a Baker keeps a paid entry count.");
public static readonly Error PaidEntryCountNegative = Error.Validation("Tournament.PaidEntryCount.Negative", "The paid entry count cannot be negative.");
public static readonly Error NotFinished = Error.Conflict("Tournament.NotFinished", "The tournament has not finished.");
```

### Feature-root helpers (`Features/TaxReporting/`)

```csharp
// TaxPaySaves.cs: own save helper, because SaveOrConflictAsync returns the Filing error code
internal static class TaxPaySaves
{
    extension(AppDbContext db)
    {
        public async Task<ErrorOr<Success>> SavePayOrConflictAsync(Error conflict, CancellationToken ct)
        {
            try { await db.SaveChangesAsync(ct); return Result.Success; }
            catch (DbUpdateConcurrencyException) { return conflict; }
            catch (UniqueConstraintException) { return conflict; }
        }
    }
}
// usings: EntityFramework.Exceptions.Common, Microsoft.EntityFrameworkCore, as TaxFilingSaves.
```

```csharp
// TaxPayRequestRules.cs (unique type parameter name for FeatureBoundaryTests)
internal static class TaxPayRequestRules
{
    extension<TPayRequest>(IRuleBuilder<TPayRequest, decimal> rule)
    {
        public IRuleBuilderOptions<TPayRequest, decimal> IsPayAmount(string prefix)
            => rule.Must(amount => amount > 0 && amount <= TaxPayAmount.MaxAmount && decimal.Round(amount, 2) == amount)
                .WithErrorCode($"{prefix}.AmountInvalid")
                .WithMessage("Amount must be above zero, in whole cents, and at most 9,999,999.99.");
    }
}
```

Added in commit 8, not 3: it needs `TaxPayReader` and `TaxForm.Nec1099` (both commit 5).

```csharp
// PayAlerts.cs: shared by Set and Remove
internal static class PayAlerts
{
    private const string DedupeKey = "tax-pay-filed-earnings-check";

    public static async Task EnqueueFiledCheckAsync(
        TaxPayReader reader, IBackgroundJobScheduler scheduler, int year, BowlerId bowlerId, CancellationToken ct)
    {
        if (await reader.HasSentReturnAsync(TaxForm.Nec1099, year, bowlerId, ct))
        {
            // The job reads every sent return, so one run covers a burst. The daily 09:00 run is the fallback.
            scheduler.EnqueueOnce(new CheckFiledEarningsJob(), DedupeKey, TimeSpan.FromSeconds(30));
        }
    }
}
```

The scheduler signature (grepped) is `void EnqueueOnce<TJob>(TJob job, string deduplicationKey, TimeSpan window) where TJob : IBackgroundJob`. `CheckFiledEarningsJob` is a parameterless record. A pay handler references that job (another use-case folder in the same feature), as `PrepareTaxReturns` already references `RefreshTaxReturnStatus`.

`TaxReportingFeatureConfiguration.AddTaxReporting()` adds (handlers register by scanning):

```csharp
services.AddScoped<TaxPayEntryCountReader>();
services.AddScoped<TaxPayReader>();
services.AddScoped<ITaxFormAmountSource, PayAmountSource>();
services.AddScoped<FormReadinessReader>();
```

### Contracts (`src/Neba.Api.Contracts/TaxReporting/`)

Every public member gets `<summary>` and `<example>`, as `SetScholarshipsRequest`. `[PrivateData]` marks amounts and names.

```csharp
// TaxPayEntrySourceValues.cs, TaxPayCountGapValues.cs (copy LeftOutReasonValues)
public static class TaxPayEntrySourceValues
{
    public const string SquadScores = "squadScores";
    /// <summary>TEMPORARY: remove when registrations move to the website.</summary>
    public const string SoftwareCheckIns = "softwareCheckIns";
}
public static class TaxPayCountGapValues
{
    public const string Unfinished = "unfinished";
    public const string NoResults = "noResults";
    /// <summary>TEMPORARY: remove when registrations move to the website.</summary>
    public const string CountMissing = "countMissing";
}
```

`GetTaxPay/`:

```csharp
public sealed record TaxPayResponse
{
    public required int Year { get; init; }                 // example 2026
    public decimal? Threshold { get; init; }                // example 2000
    public required bool IsComplete { get; init; }
    [PrivateData] public string? CompletedByName { get; init; }
    public DateTimeOffset? CompletedAtUtc { get; init; }
    public required bool HasMarkedAmounts { get; init; }
    public required IReadOnlyCollection<TaxPayAmountResponse> Amounts { get; init; }
}
public sealed record TaxPayAmountResponse
{
    public required string BowlerId { get; init; }
    [PrivateData] public required string BowlerName { get; init; }
    [PrivateData] public required decimal Amount { get; init; }
    public required int EntryCountWhenSet { get; init; }
    public required bool IsCountChanged { get; init; }
    [PrivateData] public required string EnteredByName { get; init; }
    public required DateTimeOffset EnteredAtUtc { get; init; }
    public required uint Version { get; init; }
    public required bool CanBeChosen { get; init; }
    public string? ReturnStatus { get; init; }              // TaxReturnStatus .Name of the 1099-NEC return, else null
    public required bool NeedsCorrection { get; init; }
}
```

`GetTaxPayEntryCount/`:

```csharp
public sealed record TaxPayEntryCountResponse
{
    public required int Year { get; init; }
    public required int TotalEntries { get; init; }
    public required bool IsFinal { get; init; }
    public required IReadOnlyCollection<TaxPayTournamentEntryResponse> Tournaments { get; init; }
}
public sealed record TaxPayTournamentEntryResponse
{
    public required string TournamentId { get; init; }
    public required string Name { get; init; }
    public required DateOnly EndDate { get; init; }
    public required string Type { get; init; }              // TournamentType.Name, e.g. "Baker"
    public int? Entries { get; init; }
    public required string Source { get; init; }            // TaxPayEntrySourceValues
    public string? Gap { get; init; }                       // TaxPayCountGapValues
}
```

`SetTaxPayAmount/`:

```csharp
public sealed record SetTaxPayAmountRequest
{
    public required int Year { get; init; }
    public required string BowlerId { get; init; }
    public required SetTaxPayAmountInput Pay { get; init; }
}
public sealed record SetTaxPayAmountInput
{
    [PrivateData] public required decimal Amount { get; init; }
    /// <summary>The Version from the last GET. Null means no amount is expected yet.</summary>
    public uint? ExpectedVersion { get; init; }
}
public sealed record SetTaxPayAmountResponse
{
    [PrivateData] public required decimal Amount { get; init; }
    public required int EntryCountWhenSet { get; init; }
    [PrivateData] public required string EnteredByName { get; init; }
    public required DateTimeOffset EnteredAtUtc { get; init; }
    public required uint Version { get; init; }
    public required bool YearReopened { get; init; }
}
```

`MarkTaxPayComplete/`:

```csharp
public sealed record MarkTaxPayCompleteRequest
{
    public required int Year { get; init; }
    public required MarkTaxPayCompleteInput Completion { get; init; }
}
public sealed record MarkTaxPayCompleteInput { public bool AcknowledgeWarnings { get; init; } }
public sealed record MarkTaxPayCompleteResponse
{
    [PrivateData] public required string CompletedByName { get; init; }
    public required DateTimeOffset CompletedAtUtc { get; init; }
}
```

`RemoveTaxPayAmount/` has no contract records (route plus query only).

`ITaxReportingApi.cs` (add):

```csharp
/// <summary>Gets a year's pay amounts and whether pay is complete.</summary>
[Get("/tax-years/{year}/pay")]
Task<IApiResponse<TaxPayResponse>> GetTaxPayAsync(int year, CancellationToken cancellationToken = default);

/// <summary>Gets a year's entry count, tournament by tournament.</summary>
[Get("/tax-years/{year}/pay/entry-count")]
Task<IApiResponse<TaxPayEntryCountResponse>> GetTaxPayEntryCountAsync(int year, CancellationToken cancellationToken = default);

/// <summary>Adds or changes a bowler's pay for the year. Requires Tax.EnterPay.</summary>
[Put("/tax-years/{year}/pay/amounts/{bowlerId}")]
Task<IApiResponse<SetTaxPayAmountResponse>> SetTaxPayAmountAsync(
    int year, string bowlerId, SetTaxPayAmountRequest request, CancellationToken cancellationToken = default);

/// <summary>Removes a bowler's pay for the year. Requires Tax.EnterPay.</summary>
[Delete("/tax-years/{year}/pay/amounts/{bowlerId}")]
Task<IApiResponse> RemoveTaxPayAmountAsync(int year, string bowlerId, uint version, CancellationToken cancellationToken = default);

/// <summary>Marks the year's pay complete. Requires Tax.EnterPay.</summary>
[Put("/tax-years/{year}/pay/completion")]
Task<IApiResponse<MarkTaxPayCompleteResponse>> MarkTaxPayCompleteAsync(
    int year, MarkTaxPayCompleteRequest request, CancellationToken cancellationToken = default);
```

A non-path simple parameter on a DELETE goes to the query string (`?version=`); no existing example, so prove it in the Refit test.

### Use cases (`Features/TaxReporting/{UseCase}/`)

Common endpoint header (copy `GetBowlerYearlyEarningsEndpoint` for reads, `SetScholarshipsEndpoint` for writes): `Group<TaxYearsEndpointGroup>()`, `Options(WithVersionSet("TaxReporting").MapToApiVersion(new ApiVersion(1, 0)))`, `PreProcessor<NoStorePreProcessor<TRequest>>()`, `WithTags("Admin")`. Reads: `Policies(PermissionCatalog.ViewTaxReadiness.PolicyName)`. Writes: `Policies(PermissionCatalog.EnterTaxPay.PolicyName)` (plain `Permission` policy). Errors go through `TaxFilingResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct)`. The actor is `new FilingCaller(User.CallerUserId, User.CallerDisplayName)`.

#### GetTaxPay

```csharp
internal sealed class GetTaxPayRequest { [BindFrom("year")] public int Year { get; set; } }
internal sealed class GetTaxPayRequestValidator : Validator<GetTaxPayRequest>
{ public GetTaxPayRequestValidator() { RuleFor(r => r.Year).IsTaxYear("GetTaxPayRequest"); } }

internal sealed record GetTaxPayQuery : IQuery<TaxPayDto> { public required int Year { get; init; } }

internal sealed record TaxPayDto
{
    public required int Year { get; init; }
    public required decimal? Threshold { get; init; }
    public required TaxPayCompletionDto? Completion { get; init; }
    public required bool HasMarkedAmounts { get; init; }
    public required IReadOnlyList<TaxPayAmountDto> Amounts { get; init; }
}
internal sealed record TaxPayCompletionDto(string CompletedByName, DateTimeOffset CompletedAtUtc);
internal sealed record TaxPayAmountDto
{
    public required BowlerId BowlerId { get; init; }
    public required string BowlerName { get; init; }
    public required decimal Amount { get; init; }
    public required int EntryCountWhenSet { get; init; }
    public required bool IsCountChanged { get; init; }
    public required string EnteredByName { get; init; }
    public required DateTimeOffset EnteredAtUtc { get; init; }
    public required uint Version { get; init; }
    public required bool CanBeChosen { get; init; }
    public required string? ReturnStatus { get; init; }
    public required bool NeedsCorrection { get; init; }
}

internal sealed class GetTaxPayQueryHandler(
    TaxPayReader reader, TaxPayEntryCountReader counts, YearlyEarningsReader earnings)
    : IQueryHandler<GetTaxPayQuery, TaxPayDto>
{
    public async Task<TaxPayDto> HandleAsync(GetTaxPayQuery query, CancellationToken cancellationToken)
    {
        // One at a time: the readers share a database context.
        var threshold = await earnings.ReadThresholdAsync(query.Year, cancellationToken);
        var completion = await reader.ReadYearAsync(query.Year, cancellationToken);
        var rows = await reader.ListAsync(query.Year, cancellationToken);

        // The count is read only when there is an amount to mark.
        var total = rows.Count == 0
            ? 0
            : TaxPayCountRules.Total(await counts.ReadAsync(query.Year, cancellationToken));

        var amounts = rows
            .Select(row => new TaxPayAmountDto
            {
                BowlerId = row.BowlerId, BowlerName = row.Name.ToListName(), Amount = row.Amount,
                EntryCountWhenSet = row.EntryCountWhenSet,
                IsCountChanged = TaxPayCountRules.IsMarked(row.EntryCountWhenSet, total),
                EnteredByName = row.EnteredByName, EnteredAtUtc = row.EnteredAtUtc, Version = row.Version,
                CanBeChosen = !row.IsDeceased, ReturnStatus = row.NecStatus?.Name, NeedsCorrection = row.NeedsCorrection,
            })
            .OrderBy(amount => amount.BowlerName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new TaxPayDto
        {
            Year = query.Year, Threshold = threshold?.Amount,
            Completion = completion is null ? null : new TaxPayCompletionDto(completion.CompletedByName, completion.CompletedAtUtc),
            HasMarkedAmounts = amounts.Any(amount => amount.IsCountChanged), Amounts = amounts,
        };
    }
}
```

Endpoint: `Get("{year}/pay")`, `Endpoint<GetTaxPayRequest, TaxPayResponse>`, `WithName("GetTaxPay")`, `Produces<TaxPayResponse>(200)`, `ProducesProblemDetails` 400, 401, 403. `HandleAsync` calls the handler and `Send.OkAsync` with a one-for-one mapping (`BowlerId = row.BowlerId.Value.ToString()`, `IsComplete = dto.Completion is not null`).

Summary:

```csharp
Summary = "Gets a year's pay amounts.";
Description = "Returns each bowler's pay for the year with who entered it last, whether the year's entry count has changed since, and the version to send back on a change. Also says whether pay is marked complete. Requires the Tax.ViewReadiness permission.";
Response<TaxPayResponse>(200, "The year's pay.", example: new TaxPayResponse { Year = 2026, Threshold = 2000m, IsComplete = false, HasMarkedAmounts = false, Amounts = [ /* one sample amount */ ] });
Response(400, "The year is invalid.");
Response(401, "No valid bearer token provided.");
Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
```

A response with a body uses `Response<T>(code, ...)` (`docs/learnings/backend.md`).

#### GetTaxPayEntryCount

Request, validator and query as above with `GetTaxPayEntryCount*` names.

```csharp
internal sealed record TaxPayEntryCountDto
{
    public required int Year { get; init; }
    public required int TotalEntries { get; init; }
    public required bool IsFinal { get; init; }
    public required IReadOnlyList<TaxPayTournamentEntryDto> Tournaments { get; init; }
}
internal sealed record TaxPayTournamentEntryDto(
    TournamentId TournamentId, string Name, DateOnly EndDate, string Type, int? Entries, string Source, string? Gap);

internal sealed class GetTaxPayEntryCountQueryHandler(TaxPayEntryCountReader reader)
    : IQueryHandler<GetTaxPayEntryCountQuery, TaxPayEntryCountDto>
{
    public async Task<TaxPayEntryCountDto> HandleAsync(GetTaxPayEntryCountQuery query, CancellationToken cancellationToken)
    {
        var facts = await reader.ReadAsync(query.Year, cancellationToken);

        return new TaxPayEntryCountDto
        {
            Year = query.Year, TotalEntries = TaxPayCountRules.Total(facts), IsFinal = TaxPayCountRules.IsFinal(facts),
            Tournaments = [.. facts.OrderBy(f => f.EndDate).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .Select(f => new TaxPayTournamentEntryDto(
                    f.Id, f.Name, f.EndDate, f.Type.Name, f.Entries, f.Source.Name, TaxPayCountRules.Gap(f)?.Name))],
        };
    }
}
```

Endpoint: `Get("{year}/pay/entry-count")`, `WithName("GetTaxPayEntryCount")`, same codes. Summary: "Gets a year's entry count." with a description of the rule (one bowler in one squad; a Baker uses paid Software check-ins) and `Response<TaxPayEntryCountResponse>(200, ...)`. The SmartEnum `.Name` equals the Contracts constant, so the DTO holds the string.

#### SetTaxPayAmount

```csharp
internal sealed class SetTaxPayAmountRequestValidator : Validator<SetTaxPayAmountRequest>
{
    public SetTaxPayAmountRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("SetTaxPayAmountRequest");
        RuleFor(r => r.BowlerId).IsTinBowlerId("SetTaxPayAmountRequest");
        RuleFor(r => r.Pay).NotNull().WithErrorCode("SetTaxPayAmountRequest.PayRequired").WithMessage("Pay is required.");
        When(r => r.Pay is not null, () =>
            RuleFor(r => r.Pay.Amount).IsPayAmount("SetTaxPayAmountRequest"));
    }
}

internal sealed record SetTaxPayAmountCommand : ICommand<SavedTaxPayAmountDto>
{
    public required int Year { get; init; }
    public required BowlerId BowlerId { get; init; }
    public required decimal Amount { get; init; }
    public required uint? ExpectedVersion { get; init; }
    public required FilingCaller Caller { get; init; }
    public override string ToString() => BowlerId.ToString();   // never the amount
}
internal sealed record SavedTaxPayAmountDto(
    decimal Amount, int EntryCountWhenSet, string EnteredByName, DateTimeOffset EnteredAtUtc, uint Version, bool YearReopened);

internal sealed class SetTaxPayAmountCommandHandler(
    AppDbContext db, TaxPayEntryCountReader counts, TaxPayReader reader,
    IBackgroundJobScheduler scheduler, TimeProvider clock, ILogger<SetTaxPayAmountCommandHandler> logger)
    : ICommandHandler<SetTaxPayAmountCommand, SavedTaxPayAmountDto>
{
    public async Task<ErrorOr<SavedTaxPayAmountDto>> HandleAsync(SetTaxPayAmountCommand command, CancellationToken cancellationToken)
    {
        if (command.Caller.UserId is not { } userId) { return TaxPayErrors.NotAuthorized; }
        var actor = new FilingActor(userId.ToString(), command.Caller.Name, null);

        var isDeceased = await db.Bowlers.AsNoTracking()
            .Where(bowler => bowler.Id == command.BowlerId)
            .Select(bowler => (bool?)bowler.IsDeceased)
            .SingleOrDefaultAsync(cancellationToken);
        if (isDeceased is null) { return TaxReportingErrors.BowlerNotFound(command.BowlerId); }

        var existing = await db.TaxPayAmounts
            .SingleOrDefaultAsync(row => row.TaxYear == command.Year && row.BowlerId == command.BowlerId, cancellationToken);

        if (existing is null && command.ExpectedVersion is not null) { return TaxPayErrors.AmountConcurrentChange; }
        if (existing is not null && command.ExpectedVersion is null) { return TaxPayErrors.AmountAlreadyExists; }
        if (existing is not null && existing.Version != command.ExpectedVersion) { return TaxPayErrors.AmountConcurrentChange; }
        // Adding is refused for good; changing a row that already exists is history and stays allowed.
        if (existing is null && isDeceased == true) { return TaxPayErrors.BowlerNotSelectable(command.BowlerId); }

        var total = TaxPayCountRules.Total(await counts.ReadAsync(command.Year, cancellationToken));
        var now = clock.GetUtcNow();
        TaxPayAmount row; decimal? old; bool valueChanged;

        if (existing is null)
        {
            var created = TaxPayAmount.Create(command.BowlerId, command.Year, command.Amount, actor, total, now);
            if (created.IsError) { return created.Errors; }
            row = created.Value; old = null; valueChanged = true;
            db.TaxPayAmounts.Add(row);
        }
        else
        {
            db.Entry(existing).Property(r => r.Version).OriginalValue = command.ExpectedVersion!.Value;
            old = existing.Amount;
            var changed = existing.ChangeAmount(command.Amount, actor, total, now);
            if (changed.IsError) { return changed.Errors; }
            row = existing; valueChanged = changed.Value;
        }

        db.TaxPayAmountChanges.Add(row.RecordChange(old));

        var reopened = false;
        if (valueChanged)
        {
            var completed = await db.TaxPayYears.SingleOrDefaultAsync(y => y.TaxYear == command.Year, cancellationToken);
            if (completed is not null) { db.TaxPayYears.Remove(completed); reopened = true; }
        }

        var saved = await db.SavePayOrConflictAsync(TaxPayErrors.AmountConcurrentChange, cancellationToken);
        if (saved.IsError) { return saved.Errors; }

        if (valueChanged) { await PayAlerts.EnqueueFiledCheckAsync(reader, scheduler, command.Year, command.BowlerId, cancellationToken); }

        logger.LogTaxPayAmountSet(command.BowlerId, command.Year, valueChanged, reopened);

        return new SavedTaxPayAmountDto(row.Amount, row.EntryCountWhenSet, row.EnteredByName, row.EnteredAtUtc, row.Version, reopened);
    }
}

internal static partial class SetTaxPayAmountLogMessages
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Bowler {BowlerId}: pay of tax year {Year} saved. Value changed: {ValueChanged}, year reopened: {YearReopened}.")]
    public static partial void LogTaxPayAmountSet(
        this ILogger<SetTaxPayAmountCommandHandler> logger, BowlerId bowlerId, int year, bool valueChanged, bool yearReopened);
}
```

No `FilingLock`: a draft made from an old amount is refused at File as out of date, and the reopen blocks Prepare and File until pay is marked complete again. Endpoint: `Put("{year}/pay/amounts/{bowlerId}")`, `Endpoint<SetTaxPayAmountRequest, SetTaxPayAmountResponse>`, `WithName("SetTaxPayAmount")`, `Produces<SetTaxPayAmountResponse>(200)` plus 400, 401, 403, 404, 409, 422 problem details. `HandleAsync` builds the command (`Amount = req.Pay.Amount`, `ExpectedVersion = req.Pay.ExpectedVersion`, `Caller = new FilingCaller(User.CallerUserId, User.CallerDisplayName)`), sends errors through `TaxFilingResultSender`, else `Send.OkAsync` with a one-for-one mapping.

Summary:

```csharp
Summary = "Adds or changes a bowler's pay for a year.";
Description = "One amount per bowler per year, above zero. Send the Version from the last GET to change an amount, or leave it out to add one. The year's current entry count is saved with the amount. An add or a changed value reopens the year's pay; saving the same value does not. Requires the Tax.EnterPay permission.";
ExampleRequest = new SetTaxPayAmountRequest { Year = 2026, BowlerId = "01000000000000000000000001", Pay = new SetTaxPayAmountInput { Amount = 2500m, ExpectedVersion = null } };
Response<SetTaxPayAmountResponse>(200, "Saved.", example: ...);
Response(400, "The request is not well formed.");
Response(401, "No valid bearer token provided.");
Response(403, "Authenticated user does not have the Tax.EnterPay permission.");
Response(404, "The bowler was not found.");
Response(409, "An amount already exists, or it changed or was removed since the last GET.");
Response(422, "The bowler cannot be chosen.");
```

#### RemoveTaxPayAmount

```csharp
internal sealed class RemoveTaxPayAmountRequest
{
    [BindFrom("year")] public int Year { get; set; }
    [BindFrom("bowlerId")] public string BowlerId { get; set; } = string.Empty;
    [BindFrom("version")] public uint? Version { get; set; }
}
internal sealed class RemoveTaxPayAmountRequestValidator : Validator<RemoveTaxPayAmountRequest>
{
    public RemoveTaxPayAmountRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("RemoveTaxPayAmountRequest");
        RuleFor(r => r.BowlerId).IsTinBowlerId("RemoveTaxPayAmountRequest");
        RuleFor(r => r.Version).NotNull().WithErrorCode("RemoveTaxPayAmountRequest.VersionRequired").WithMessage("Version is required.");
    }
}
internal sealed record RemoveTaxPayAmountCommand : ICommand<Deleted>
{
    public required int Year { get; init; }
    public required BowlerId BowlerId { get; init; }
    public required uint Version { get; init; }
    public required FilingCaller Caller { get; init; }
}
```

Handler (`ICommandHandler<RemoveTaxPayAmountCommand, Deleted>`; deps as Set, without the bowler read):

```csharp
if (command.Caller.UserId is not { } userId) { return TaxPayErrors.NotAuthorized; }
var actor = new FilingActor(userId.ToString(), command.Caller.Name, null);

var existing = await db.TaxPayAmounts.SingleOrDefaultAsync(row => row.TaxYear == command.Year && row.BowlerId == command.BowlerId, ct);
if (existing is null) { return Result.Deleted; }                      // already gone: 204
if (existing.Version != command.Version) { return TaxPayErrors.AmountConcurrentChange; }

var total = TaxPayCountRules.Total(await counts.ReadAsync(command.Year, ct));
db.Entry(existing).Property(r => r.Version).OriginalValue = command.Version;
db.TaxPayAmountChanges.Add(existing.Remove(actor, total, clock.GetUtcNow()));
db.TaxPayAmounts.Remove(existing);

var completed = await db.TaxPayYears.SingleOrDefaultAsync(y => y.TaxYear == command.Year, ct);
var reopened = completed is not null;
if (completed is not null) { db.TaxPayYears.Remove(completed); }

var saved = await db.SavePayOrConflictAsync(TaxPayErrors.AmountConcurrentChange, ct);
if (saved.IsError) { return saved.Errors; }

await PayAlerts.EnqueueFiledCheckAsync(reader, scheduler, command.Year, command.BowlerId, ct);
logger.LogTaxPayAmountRemoved(command.BowlerId, command.Year, reopened);
return Result.Deleted;
```

```csharp
[LoggerMessage(Level = LogLevel.Information,
    Message = "Bowler {BowlerId}: pay of tax year {Year} removed. Year reopened: {YearReopened}.")]
public static partial void LogTaxPayAmountRemoved(this ILogger<RemoveTaxPayAmountCommandHandler> logger, BowlerId bowlerId, int year, bool yearReopened);
```

Endpoint: `Delete("{year}/pay/amounts/{bowlerId}")`, `Endpoint<RemoveTaxPayAmountRequest>`, `WithName("RemoveTaxPayAmount")`, `Produces(204)` plus 400, 401, 403, 409 problem details (no 404, no 422); `Send.NoContentAsync` on success. Summary: `Response(204, "Removed, or it was already gone.")`, 400, 401, 403, `Response(409, "The amount changed since the last GET.")`. The removal reads zero from `PayAmountSource` for the bowler, so a sent NEC return is flagged by the existing earnings check.

#### MarkTaxPayComplete

```csharp
internal sealed class MarkTaxPayCompleteRequestValidator : Validator<MarkTaxPayCompleteRequest>
{
    public MarkTaxPayCompleteRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("MarkTaxPayCompleteRequest");
        RuleFor(r => r.Completion).NotNull().WithErrorCode("MarkTaxPayCompleteRequest.CompletionRequired").WithMessage("Completion is required.");
    }
}
internal sealed record MarkTaxPayCompleteCommand : ICommand<CompletedTaxPayDto>
{
    public required int Year { get; init; }
    public required bool AcknowledgeWarnings { get; init; }
    public required FilingCaller Caller { get; init; }
}
internal sealed record CompletedTaxPayDto(string CompletedByName, DateTimeOffset CompletedAtUtc);
```

Handler (deps: `AppDbContext db`, `TaxPayEntryCountReader counts`, `TaxPayReader reader`, `TimeProvider clock`, `ILogger<...>`):

```csharp
if (command.Caller.UserId is not { } userId) { return TaxPayErrors.NotAuthorized; }
var actor = new FilingActor(userId.ToString(), command.Caller.Name, null);

// Already complete: the repeat succeeds unchanged.
var existing = await reader.ReadYearAsync(command.Year, ct);
if (existing is not null) { return new CompletedTaxPayDto(existing.CompletedByName, existing.CompletedAtUtc); }

var facts = await counts.ReadAsync(command.Year, ct);
var total = TaxPayCountRules.Total(facts);
var hasWarnings = !TaxPayCountRules.IsFinal(facts)
    || TaxPayCountRules.AnyMarked(await reader.ListEntryCountsWhenSetAsync(command.Year, ct), total);

var marked = TaxPayYear.MarkComplete(command.Year, actor, clock.GetUtcNow(), hasWarnings, command.AcknowledgeWarnings);
if (marked.IsError) { return marked.Errors; }

db.TaxPayYears.Add(marked.Value);
var saved = await db.SavePayOrConflictAsync(TaxPayErrors.YearConcurrentChange, ct);   // a simultaneous mark hits the key
if (saved.IsError) { return saved.Errors; }

logger.LogTaxPayCompleted(command.Year, hasWarnings, command.AcknowledgeWarnings);
return new CompletedTaxPayDto(marked.Value.CompletedByName, marked.Value.CompletedAtUtc);
```

```csharp
[LoggerMessage(Level = LogLevel.Information,
    Message = "Pay of tax year {Year} marked complete. Warnings: {HadWarnings}, acknowledged: {Acknowledged}.")]
public static partial void LogTaxPayCompleted(this ILogger<MarkTaxPayCompleteCommandHandler> logger, int year, bool hadWarnings, bool acknowledged);
```

Endpoint: `Put("{year}/pay/completion")`, `Endpoint<MarkTaxPayCompleteRequest, MarkTaxPayCompleteResponse>`, `WithName("MarkTaxPayComplete")`, `Produces<MarkTaxPayCompleteResponse>(200)` plus 400, 401, 403, 409 problem details. Summary: `ExampleRequest = new MarkTaxPayCompleteRequest { Year = 2026, Completion = new MarkTaxPayCompleteInput { AcknowledgeWarnings = false } }`; `Response<MarkTaxPayCompleteResponse>(200, "Marked complete, or already complete.")`; `Response(409, "The count is not final or an amount is marked and the warnings were not acknowledged, or another person marked the year at the same time.")`.

No log message carries an amount, a name or the actor's name; logging a typed `BowlerId` follows `LogScholarshipsSet`. The new `Pay` fields on existing DTOs are not `required`, so the e2e mock does not break; Phase 2 adds the pay routes to the mock.

### Filing the 1099-NEC through #299

The route layer already takes a form (`/tax-years/{year}/forms/{form}/...`), `TaxFilingKey(form, year)` keeps MISC and NEC from blocking each other, and the unique indexes include `Form`. `TaxFilingRequestRules.IsTaxForm` reads `TaxFormValues.All`, so it accepts NEC as soon as the value exists. Paths below are under `src/Neba.Api/Features/TaxReporting/` unless noted.

**Form values.** `src/Neba.Api.Contracts/TaxReporting/TaxFormValues.cs`:

```csharp
/// <summary>1099-NEC.</summary>
public const string Nec1099 = "1099-nec";

/// <summary>Every value.</summary>
public static IReadOnlyCollection<string> All { get; } = [Misc1099, Nec1099];
```

`Domain/TaxForm.cs`: `public static readonly TaxForm Nec1099 = new(TaxFormValues.Nec1099, 2);`. No database change is needed (see "Corrections").

**Amount sources.** `ITaxFormAmountSource` gains `TaxForm Form { get; }` ("The form these amounts are reported on."). `PrizeAmountSource` adds `public TaxForm Form => TaxForm.Misc1099;`.

`Domain/YearlyEarningsTotal.cs` (full file):

```csharp
namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A bowler's earnings for a tax year, by part. A new part (credits, cups) is another property.</summary>
/// <param name="TournamentPrizeMoney">1099-MISC.</param>
/// <param name="SeriesPayouts">1099-MISC.</param>
/// <param name="Pay">Pay for work, the 1099-NEC amount. Defaults to 0 so prize-only call sites compile unchanged.</param>
internal sealed record YearlyEarningsTotal(decimal TournamentPrizeMoney, decimal SeriesPayouts, decimal Pay = 0m)
{
    public static YearlyEarningsTotal None { get; } = new(0m, 0m, 0m);

    public decimal Total
        => TournamentPrizeMoney + SeriesPayouts + Pay;
}
```

`PrizeAmountSource` and `YearlyEarningsReader` never set `Pay`, so every MISC total is unchanged and pay never adds to prizes or counts toward the MISC threshold.

`Domain/ReturnAmounts.cs`:

```diff
     public decimal SeriesPayouts { get; private init; }
+    public decimal Pay { get; private init; }
     public decimal Total { get; private init; }
@@ Create
         return !IsWholeCents(earnings.TournamentPrizeMoney)
             || !IsWholeCents(earnings.SeriesPayouts)
+            || !IsWholeCents(earnings.Pay)
             || earnings.Total <= 0
@@
                     SeriesPayouts = earnings.SeriesPayouts,
+                    Pay = earnings.Pay,
                     Total = earnings.Total,
```

`TaxFormAmounts.cs`: the three extension methods take the form and use only that form's sources; `Add` carries `Pay`.

```csharp
internal static class TaxFormAmounts
{
    extension(IEnumerable<ITaxFormAmountSource> sources)
    {
        /// <summary>One row per reportable bowler, amounts from the sources of <paramref name="form"/> added.</summary>
        public async Task<IReadOnlyDictionary<BowlerId, TaxFormAmount>> ReadReportableAsync(
            TaxForm form, int year, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(form);
            List<TaxFormAmount> all = [];

            // One at a time: the sources share a database context.
            foreach (var source in sources.Where(source => source.Form == form))
            {
                all.AddRange(await source.ListReportableAsync(year, ct));
            }

            return Merge(all);
        }

        /// <summary>Reportable and left-out bowlers of one form, each one row, amounts from that form's sources added.</summary>
        public async Task<(IReadOnlyDictionary<BowlerId, TaxFormAmount> Reportable,
            IReadOnlyDictionary<BowlerId, TaxFormAmount> LeftOut)> ReadAtOrOverAsync(
            TaxForm form, int year, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(form);
            List<TaxFormAmount> reportable = [];
            List<TaxFormAmount> leftOut = [];

            foreach (var source in sources.Where(source => source.Form == form))
            {
                var amounts = await source.ListAtOrOverAsync(year, ct);
                reportable.AddRange(amounts.Reportable);
                leftOut.AddRange(amounts.LeftOut);
            }

            return (Merge(reportable), Merge(leftOut));
        }

        /// <summary>Every bowler asked for, with zero for one who earned nothing on this form.</summary>
        public async Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
            TaxForm form, int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(form);
            var totals = bowlerIds.Distinct().ToDictionary(id => id, _ => YearlyEarningsTotal.None);

            if (totals.Count == 0)
            {
                return totals;
            }

            foreach (var source in sources.Where(source => source.Form == form))
            {
                foreach (var (bowlerId, part) in await source.ReadTotalsAsync(year, bowlerIds, ct))
                {
                    totals[bowlerId] = Add(totals[bowlerId], part);
                }
            }

            return totals;
        }
    }

    // Merge unchanged (it uses Add, so Pay flows through).

    private static YearlyEarningsTotal Add(YearlyEarningsTotal left, YearlyEarningsTotal right)
        => new(
            left.TournamentPrizeMoney + right.TournamentPrizeMoney,
            left.SeriesPayouts + right.SeriesPayouts,
            left.Pay + right.Pay);
}
```

**Callers of the source extensions.**

`FilingCandidateReader.cs` (the form is already a parameter of both `ReadAsync` overloads):

```diff
-        var (reportable, leftOut) = await sources.ReadAtOrOverAsync(taxYear, ct);
+        var (reportable, leftOut) = await sources.ReadAtOrOverAsync(form, taxYear, ct);
@@ (second overload, same one-line change)
@@ both calls to BuildAsync
-        return await BuildAsync(taxYear, ids, reportable, leftOut, returns, ct);
+        return await BuildAsync(form, taxYear, ids, reportable, leftOut, returns, ct);
@@ BuildAsync signature
     private async Task<IReadOnlyList<FilingCandidateRow>> BuildAsync(
+        TaxForm form,
         int taxYear,
@@
-        var otherTotals = await sources.ReadTotalsAsync(taxYear, others, ct);
+        var otherTotals = await sources.ReadTotalsAsync(form, taxYear, others, ct);
```

`CheckFiledEarnings/CheckFiledEarningsJobHandler.cs`:

```diff
-            var totals = await sources.ReadTotalsAsync(key.TaxYear, [.. rows.Select(row => row.BowlerId)], cancellationToken);
+            var totals = await sources.ReadTotalsAsync(key.Form, key.TaxYear, [.. rows.Select(row => row.BowlerId)], cancellationToken);
```

`MarkTaxReturnCorrected/MarkTaxReturnCorrectedCommandHandler.cs`:

```diff
-        var totals = await sources.ReadTotalsAsync(row.TaxYear, [row.BowlerId], cancellationToken);
+        var totals = await sources.ReadTotalsAsync(row.Form, row.TaxYear, [row.BowlerId], cancellationToken);
```

`TaxYearReadinessReader.cs` line about 89 (MISC readiness only):

```diff
-        var reportable = await sources.ReadReportableAsync(year, cancellationToken);
+        var reportable = await sources.ReadReportableAsync(TaxForm.Misc1099, year, cancellationToken);
```

`TinCheckCandidates.cs` (union across forms, so NEC payees get TIN checks):

```diff
-        var amounts = await sources.ReadReportableAsync(year, ct);
-        var ids = amounts.Values.Where(amount => amount.HasSsnOnFile).Select(amount => amount.BowlerId).ToList();
+        // Each form on its own, then the union by bowler: only the ids and the SSN mark are used.
+        Dictionary<BowlerId, TaxFormAmount> amounts = [];
+        foreach (var form in TaxForm.List)
+        {
+            foreach (var (bowlerId, amount) in await sources.ReadReportableAsync(form, year, ct))
+            {
+                amounts.TryAdd(bowlerId, amount);
+            }
+        }
+
+        var ids = amounts.Values.Where(amount => amount.HasSsnOnFile).Select(amount => amount.BowlerId).ToList();
```

#### `PayAmountSource.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Pay for work entered by staff, the 1099-NEC amount. Pay never adds to prizes.</summary>
internal sealed class PayAmountSource(AppDbContext appDbContext, SsnOnFile ssnOnFile, YearlyEarningsReader earnings)
    : ITaxFormAmountSource
{
    public TaxForm Form => TaxForm.Nec1099;

    public async Task<IReadOnlyList<TaxFormAmount>> ListReportableAsync(int year, CancellationToken ct)
        => (await ListAtOrOverAsync(year, ct)).Reportable;

    public async Task<AtOrOverAmounts> ListAtOrOverAsync(int year, CancellationToken ct)
    {
        // The same threshold row as the 1099-MISC. No row: nobody is at or over it, as PrizeAmountSource.
        var threshold = await earnings.ReadThresholdAsync(year, ct);

        if (threshold is null)
        {
            return new AtOrOverAmounts([], []);
        }

        // About ten rows a year, so the threshold and left-out rules run in C#, from their domain types.
        var atOrOver = (await ReadRowsAsync(year, null, ct))
            .Where(row => threshold.IsMetBy(row.Amount))
            .ToList();

        return new AtOrOverAmounts(
            ToAmounts(atOrOver.Where(row => !IsLeftOut(row))),
            ToAmounts(atOrOver.Where(IsLeftOut)));
    }

    public async Task<IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>> ReadTotalsAsync(
        int year, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
        => (await ReadRowsAsync(year, bowlerIds, ct))
            .ToDictionary(row => row.BowlerId, row => new YearlyEarningsTotal(0m, 0m, row.Amount));

    private static bool IsLeftOut(PayRow row)
        => LeftOutRules.IsLeftOut(row.IsDeceased, row.Country);

    private static IReadOnlyList<TaxFormAmount> ToAmounts(IEnumerable<PayRow> rows)
        => [.. rows.Select(row => new TaxFormAmount(
            row.BowlerId, row.Name, new YearlyEarningsTotal(0m, 0m, row.Amount), row.HasSsnOnFile))];

    private async Task<List<PayRow>> ReadRowsAsync(int year, IReadOnlyCollection<BowlerId>? bowlerIds, CancellationToken ct)
    {
        var pay = appDbContext.Set<TaxPayAmount>().AsNoTracking()
            .Where(amount => amount.TaxYear == year);

        if (bowlerIds is not null)
        {
            var ids = bowlerIds.ToList();
            pay = pay.Where(amount => ids.Contains(amount.BowlerId));
        }

        var ssnBowlerIds = ssnOnFile.BowlerIds;

        // (TaxYear, BowlerId) is unique, so one row per bowler.
        return await pay
            .Join(
                appDbContext.Bowlers.AsNoTracking(),
                amount => amount.BowlerId,
                bowler => bowler.Id,
                (amount, bowler) => new PayRow
                {
                    BowlerId = bowler.Id,
                    Name = bowler.Name,
                    Amount = amount.Amount,
                    HasSsnOnFile = ssnBowlerIds.Contains(bowler.Id),
                    IsDeceased = bowler.IsDeceased,
                    Country = bowler.Address != null ? bowler.Address.Country : null,
                })
            .ToListAsync(ct);
    }

    // Query-only shape, a member-init type so EF can project into it (as YearlyEarningsReader's).
    private sealed record PayRow
    {
        public required BowlerId BowlerId { get; init; }
        public required Name Name { get; init; }
        public required decimal Amount { get; init; }
        public required bool HasSsnOnFile { get; init; }
        public required bool IsDeceased { get; init; }
        public required Country? Country { get; init; }
    }
}
```

An integration test must prove that EF translates the `Name` projection through the join (it does in `YearlyEarningsReader.Classify`).

#### `FormReadinessReader.cs` (new)

```csharp
/// <summary>Whether a form can be prepared and filed for a year. MISC: the year's readiness checks. NEC: pay is marked complete.</summary>
internal sealed class FormReadinessReader(AppDbContext appDbContext, TaxYearReadinessReader prizeReadiness)
{
    public async Task<bool> IsReadyAsync(TaxForm form, int year, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);

        if (form == TaxForm.Misc1099)
        {
            return (await prizeReadiness.ReadAsync(year, cancellationToken)).IsReady;
        }

        if (form == TaxForm.Nec1099)
        {
            // A row means complete. Any add, remove or changed amount deletes it.
            return await appDbContext.Set<TaxPayYear>().AsNoTracking()
                .AnyAsync(payYear => payYear.TaxYear == year, cancellationToken);
        }

        // A new form needs its own readiness rule; never default to ready.
        throw new ArgumentOutOfRangeException(nameof(form), form.Name, "No readiness rule for this form.");
    }
}
```

Callers swap the `TaxYearReadinessReader readinessReader` constructor parameter for `FormReadinessReader readiness`:

`PrepareTaxReturns/PrepareTaxReturnsCommandHandler.cs`:

```diff
-    TaxYearReadinessReader readinessReader,
+    FormReadinessReader readiness,
@@ CheckKeyIsOpenAsync
-        var readiness = await readinessReader.ReadAsync(key.TaxYear, ct);
-
-        return readiness.IsReady ? null : TaxFilingRequestErrors.NotReady;
+        return await readiness.IsReadyAsync(key.Form, key.TaxYear, ct) ? null : TaxFilingRequestErrors.NotReady;
```

`FileTaxReturns/FileTaxReturnsCommandHandler.cs`:

```diff
-    TaxYearReadinessReader readinessReader,
+    FormReadinessReader readiness,
@@
-        if (!(await readinessReader.ReadAsync(command.TaxYear, cancellationToken)).IsReady)
+        if (!await readiness.IsReadyAsync(command.Form, command.TaxYear, cancellationToken))
```

`FileTaxReturns/FileTaxReturnsJobHandler.cs`:

```diff
-    TaxYearReadinessReader readinessReader,
+    FormReadinessReader readiness,
@@ IsStillCurrentAsync
-            || !(await readinessReader.ReadAsync(filing.TaxYear, ct)).IsReady)
+            || !await readiness.IsReadyAsync(filing.Form, filing.TaxYear, ct))
```

`GetFilingReview/GetFilingReviewQueryHandler.cs`:

```diff
-    TaxYearReadinessReader readinessReader,
+    FormReadinessReader readiness,
@@
-        var readiness = await readinessReader.ReadAsync(query.TaxYear, cancellationToken);
+        var isReady = await readiness.IsReadyAsync(query.Form, query.TaxYear, cancellationToken);
@@
-            IsReady = readiness.IsReady,
+            IsReady = isReady,
```

#### Deadline (`Domain/TaxFilingCalendar.cs`)

January 31, 2027 is a Sunday (January 1, 2027 is a Friday), so the NEC deadline rolls to Monday, February 1, 2027. MISC keeps March 31 with no roll. Federal holidays are not rolled (January 31 never falls on one).

```diff
-    public static DateOnly IrsDeadline(int taxYear) => new(taxYear + 1, 3, 31);
+    /// <summary>MISC: March 31. NEC: January 31, moved past a weekend to the next Monday.</summary>
+    public static DateOnly IrsDeadline(TaxForm form, int taxYear)
+    {
+        ArgumentNullException.ThrowIfNull(form);
+
+        return form == TaxForm.Nec1099
+            ? PastWeekend(new DateOnly(taxYear + 1, 1, 31))
+            : new DateOnly(taxYear + 1, 3, 31);
+    }
@@ private helpers
+    private static DateOnly PastWeekend(DateOnly date)
+        => date.DayOfWeek switch
+        {
+            DayOfWeek.Saturday => date.AddDays(2),
+            DayOfWeek.Sunday => date.AddDays(1),
+            _ => date,
+        };
```

`GetFilingReview/GetFilingReviewEndpoint.cs` is the only production caller:

```diff
-        var dto = await queryHandler.HandleAsync(new GetFilingReviewQuery(TaxForm.FromName(req.Form), req.Year), ct);
+        var form = TaxForm.FromName(req.Form);
+        var dto = await queryHandler.HandleAsync(new GetFilingReviewQuery(form, req.Year), ct);
@@
-            IrsDeadline = TaxFilingCalendar.IrsDeadline(req.Year),
+            IrsDeadline = TaxFilingCalendar.IrsDeadline(form, req.Year),
```

`PrepareOpensOn` (Jan 1), `AutomaticMailOn` (Jan 25) and `SendBy` (Jan 31) stay. `SendBy` is also a Sunday in 2027, and the NEC window is tight against it; the help page says so.

#### Review DTOs, contracts and audit

`GetFilingReview/CandidateDto.cs`: `public decimal Pay { get; init; }` after `SeriesPayouts`. `GetFilingReview/ReturnDto.cs`: `public decimal Pay { get; init; }` after `TotalAmount`, and `public decimal? CurrentPay { get; init; }` after `CurrentSeriesPayouts`. `GetFilingReviewQueryHandler.cs`:

```diff
             SeriesPayouts = candidate.Earnings.SeriesPayouts,
+            Pay = candidate.Earnings.Pay,
             TotalAmount = candidate.Earnings.Total,
@@ ToReturn
             TotalAmount = latest.Amounts.Total,
+            Pay = latest.Amounts.Pay,
@@
             CurrentSeriesPayouts = amountDiffers ? earnings.SeriesPayouts : null,
+            CurrentPay = amountDiffers ? earnings.Pay : null,
```

`src/Neba.Api.Contracts/TaxReporting/GetFilingReview/FilingCandidateResponse.cs` and `FilingReturnResponse.cs` (neither new property is `required`, so the e2e mock keeps working; endpoint and OpenAPI snapshots change):

```csharp
/// <summary>Pay for work. Zero on a 1099-MISC.</summary>
/// <example>0.00</example>
[PrivateData]
public decimal Pay { get; init; }
```

On `FilingReturnResponse` also `public decimal? CurrentPay { get; init; }` ("Pay for work now, with `CurrentTotalAmount`", example `2500.00`, `[PrivateData]`). `GetFilingReviewEndpoint.cs` maps `Pay = row.Pay` and `CurrentPay = row.CurrentPay` beside the matching amounts in both response mappers.

`Auditing/TaxFilingAuditLog.cs` (the audit total decision above):

```diff
-                Total = filing.TotalAmount,
+                Total = TotalFor(filing.Form, filing.TotalAmount),
@@ RecordAutomaticMailAsync
-            new { Form = form.Name, TaxYear = taxYear, Count = count, Total = total, At = clock.GetUtcNow() },
+            new { Form = form.Name, TaxYear = taxYear, Count = count, Total = TotalFor(form, total), At = clock.GetUtcNow() },
@@
+    // 1099-NEC pay is private financial data: the event keeps form, year and count, never the money.
+    private static decimal? TotalFor(TaxForm form, decimal total)
+        => form == TaxForm.Nec1099 ? null : total;
```

#### TaxBandits (`src/Neba.Api/TaxBandits/TaxBanditsReturnFiler.cs`, `TaxBanditsFilingWire.cs`)

**Known** (from `docs/plans/1099-filing.md`, "TaxBandits 2.0.0: found in the sandbox", MISC only): create is `POST form1099misc/create`, box 3 is `MISCFormData.OtherIncome`, paths are case-sensitive, `form1099/list` takes `FormTypes: ["FORM1099MISC"]`, transmit, delete and status are the shared `Form1099/transmit`, `Form1099/delete` and `Form1099/status`, consent and mail are the 1.7.3 `OnlineAccess/Status` and `Utility/RequestPostalByRecordId` keyed by `RecordIds`, and the duplicate check treats same recipient plus same amount as a duplicate. **Nothing in the repo records the NEC contract.** Every NEC name below is a guess from the MISC pattern and marked `GUESS`; the vendor docs were not consulted. Prove each in the sandbox before this commit merges.

`TaxBanditsFilingWire.cs`: `ReturnData` takes either form body; `WhenWritingNull` (already set on `TaxBanditsFilingJson.Options`) drops the unused one, so MISC request bodies serialize unchanged.

```diff
 internal sealed class ReturnData
 {
@@
-    public required MiscFormData MISCFormData { get; init; }
+    public MiscFormData? MISCFormData { get; init; }
+
+    /// <summary>GUESS: property name <c>NECFormData</c>, by analogy with <c>MISCFormData</c>.</summary>
+    public NecFormData? NECFormData { get; init; }
 }
@@ after MiscFormData
+internal sealed class NecFormData
+{
+    /// <summary>Box 1, nonemployee compensation. GUESS: property name <c>NEC</c> (alternatives: <c>B1NEC</c>, <c>NonemployeeCompensation</c>).</summary>
+    public required decimal NEC { get; init; }
+}
```

`TaxBanditsReturnFiler.cs`:

```diff
-/// Files 1099-MISC returns: API 2.0.0, with consent and mailed copies on 1.7.3. Sends each request once, never
+/// Files 1099-MISC and 1099-NEC returns: API 2.0.0, with consent and mailed copies on 1.7.3. Sends each request once, never
@@ remove the constant
-    private const string FormType = "FORM1099MISC";
@@ CreateAsync
-            "Create", HttpMethod.Post, new Uri(hosts.FilingApi, "form1099misc/create"),
-            BuildCreate(request.TaxYear, ready), ct);
+            "Create", HttpMethod.Post, new Uri(hosts.FilingApi, CreatePath(request.Form)),
+            BuildCreate(request.Form, request.TaxYear, ready), ct);
@@ ListAsync
-                    FormTypes = [FormType], // TaxForm has one value
+                    FormTypes = [FormTypeOf(form)],
@@ BuildCreate
-    private CreateRequest BuildCreate(int taxYear, List<(NewReturn Return, TinDetails Tin)> ready)
+    private CreateRequest BuildCreate(TaxForm form, int taxYear, List<(NewReturn Return, TinDetails Tin)> ready)
@@
-            ReturnData = [.. ready.Select(item => BuildReturn(item.Return, item.Tin))],
+            ReturnData = [.. ready.Select(item => BuildReturn(form, item.Return, item.Tin))],
@@ BuildReturn
-    private static ReturnData BuildReturn(NewReturn item, TinDetails tin)
+    private static ReturnData BuildReturn(TaxForm form, NewReturn item, TinDetails tin)
@@
-            MISCFormData = new MiscFormData { OtherIncome = draft.Amounts.Total },
+            // Box 3 for MISC, box 1 for NEC. For NEC the total is the pay: prizes and payouts are 0.
+            MISCFormData = form == TaxForm.Misc1099 ? new MiscFormData { OtherIncome = draft.Amounts.Total } : null,
+            NECFormData = form == TaxForm.Nec1099 ? new NecFormData { NEC = draft.Amounts.Pay } : null,
@@ new helpers
+    private static string FormTypeOf(TaxForm form)
+        => form == TaxForm.Misc1099 ? "FORM1099MISC"
+            : form == TaxForm.Nec1099 ? "FORM1099NEC" // GUESS
+            : throw new ArgumentOutOfRangeException(nameof(form), form.Name, "No TaxBandits form type.");
+
+    private static string CreatePath(TaxForm form)
+        => form == TaxForm.Misc1099 ? "form1099misc/create"
+            : form == TaxForm.Nec1099 ? "form1099nec/create" // GUESS
+            : throw new ArgumentOutOfRangeException(nameof(form), form.Name, "No TaxBandits create path.");
```

Found while building commit 12: the vendor's public 2.0.0 page for [Form1099NEC/Create](https://developer.taxbandits.com/docs/2.0.0/Form1099NEC/Create) names `NECFormData` and `NEC`, and only `NEC` is not marked optional. It spells the path `/v2.0.0/Form1099NEC/Create`; the code sends lowercase, as the sandbox accepted for the MISC. It names no `FormTypes` value, so `FORM1099NEC` is still a guess. Items 1 to 3 below still need the sandbox.

**Prove in the sandbox** (`docs/go-live/v1.5.0.md` lines 45, 65 and 68 already hold the NEC runs; add this list):

1. The create path (`form1099nec/create`) and its case.
2. The body property and the box 1 field name (`NECFormData` / `NEC`, or `B1NEC`, or `NonemployeeCompensation`), and whether other NEC fields are required.
3. The `FormTypes` value `FORM1099NEC` on `form1099/list`.
4. That `Form1099/transmit`, `/status` and `/delete` take an NEC record id unchanged, and that the status reply has the same shape.
5. That `OnlineAccess/Status` and `Utility/RequestPostalByRecordId` accept NEC record ids.
6. That a TIN token is accepted on an NEC create.
7. Whether the duplicate check compares NEC with MISC for one bowler and amount.
8. Whether NEC accepts the `DistributionDetails` per return and `PostalType`.
9. That a create error reply for an NEC has the same `ErrorRecords` shape (`WireReply` / `WireRecord`).

### Baker paid entry count (`/legacy`)

Every new file and class carries `// TEMPORARY: remove when registrations move to the website`. Paths are under `src/Neba.Api/Legacy/Tournaments/Complete/`.

#### `SyncPaidEntryCountJob.cs`

```csharp
using System.Data;

using Dapper;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Legacy.Tournaments.Complete;

// TEMPORARY: remove when registrations move to the website.
// Copies a Baker's paid check-in count from the Software onto the website tournament, so the 1099-NEC pay page
// never queries the Software. Reads one count, never bowler data. Idempotent: it overwrites the stored count, so
// a re-run after a late check-in updates it. Chained from CompleteTournamentSyncJob for a Baker, and re-run
// through /tournaments/entry-count/sync for Bakers completed before deploy and for Truncated ones.
internal sealed class SyncPaidEntryCountJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    TimeProvider timeProvider,
    ILogger<SyncPaidEntryCountJob> logger)
{
    public async Task SyncAsync(int legacyTournamentId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        var tournament = await db.Set<Tournament>()
            .SingleOrDefaultAsync(t => t.LegacyId == legacyTournamentId, ct);

        if (tournament is null)
        {
            logger.LogLegacyTournamentNotSyncedForPaidEntryCount(legacyTournamentId);
            return;
        }

        // A Baker is the only format without squad scores. Anything else counts from squad scores.
        if (tournament.TournamentType != TournamentType.Baker)
        {
            logger.LogLegacyPaidEntryCountSkippedNotBaker(legacyTournamentId);
            return;
        }

        // Check-ins keep arriving until the Baker is held; a count taken now would look final and not be.
        if (tournament.Status == TournamentStatus.Scheduled)
        {
            logger.LogLegacyPaidEntryCountSkippedNotFinished(legacyTournamentId);
            return;
        }

        var count = await CountPaidCheckInsAsync(legacyTournamentId, ct);

        var recorded = tournament.RecordPaidEntryCount(count, timeProvider.GetUtcNow());
        if (recorded.IsError)
        {
            logger.LogLegacyPaidEntryCountRefused(legacyTournamentId, recorded.FirstError.Code);
            return;
        }

        await db.SaveChangesAsync(ct);

        logger.LogLegacyPaidEntryCountRecorded(legacyTournamentId, count);
    }

    // One row per paid check-in on the Baker's squads (a bowler checked in to two squads is two), not distinct pairs.
    // Zero is a real, final count. The join shape copies NewTournament.SyncSquadsAsync.
#pragma warning disable DAP005
    private async Task<int> CountPaidCheckInsAsync(int legacyTournamentId, CancellationToken ct)
        => await legacyConnection.QuerySingleAsync<int>(
            new CommandDefinition(
                """
                SELECT COUNT(*)
                FROM
                    CheckIns c
                INNER JOIN Squads s ON s.Id = c.SquadId
                LEFT JOIN Squads_SinglesSquad ss ON ss.Id = s.Id
                LEFT JOIN Squads_TeamSquad ts ON ts.Id = s.Id
                WHERE
                    c.Paid = 1
                    AND COALESCE(ss.TournamentId, ts.TournamentId) = @TournamentId
                """,
                new { TournamentId = legacyTournamentId },
                cancellationToken: ct));
#pragma warning restore DAP005
}
```

A Dapper or connection failure is not caught: the exception reaches Hangfire, which retries and logs it, and nothing saved means the old count stays. If the product owner wants an in-job log, add a `catch (SqlException)` that logs the type and rethrows. No cache eviction: `PaidEntryCount` is in no cached DTO.

#### `SyncPaidEntryCountJobLogMessages.cs`

```csharp
namespace Neba.Api.Legacy.Tournaments.Complete;

// TEMPORARY: remove when registrations move to the website.
internal static partial class SyncPaidEntryCountJobLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "No website tournament found for legacy id {LegacyTournamentId}; skipping paid entry count sync.")]
    public static partial void LogLegacyTournamentNotSyncedForPaidEntryCount(this ILogger<SyncPaidEntryCountJob> logger, int legacyTournamentId);

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Legacy tournament {LegacyTournamentId} is not a Baker; skipping paid entry count sync.")]
    public static partial void LogLegacyPaidEntryCountSkippedNotBaker(this ILogger<SyncPaidEntryCountJob> logger, int legacyTournamentId);

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Legacy tournament {LegacyTournamentId} is still Scheduled; skipping paid entry count sync. Re-run it after completion.")]
    public static partial void LogLegacyPaidEntryCountSkippedNotFinished(this ILogger<SyncPaidEntryCountJob> logger, int legacyTournamentId);

    [LoggerMessage(Level = LogLevel.Error,
        Message = "Paid entry count for legacy tournament {LegacyTournamentId} was refused: {ErrorCode}")]
    public static partial void LogLegacyPaidEntryCountRefused(this ILogger<SyncPaidEntryCountJob> logger, int legacyTournamentId, string errorCode);

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Recorded {PaidEntryCount} paid entries for legacy tournament {LegacyTournamentId}.")]
    public static partial void LogLegacyPaidEntryCountRecorded(this ILogger<SyncPaidEntryCountJob> logger, int legacyTournamentId, int paidEntryCount);
}
```

Ids and a count only; no `[PersonalData]` parameter.

#### `SyncPaidEntryCountEndpoint.cs`

```csharp
using FluentValidation;
using Hangfire;
using Microsoft.AspNetCore.Mvc;

namespace Neba.Api.Legacy.Tournaments.Complete;

// TEMPORARY: remove when registrations move to the website.
// Re-runs only SyncPaidEntryCountJob for a Baker. Covers Bakers completed before deploy and Truncated Bakers
// (set from the admin panel, so the Software never fires). Safe to repeat: it overwrites the stored count.
// Reuses CompleteTournamentRequest, since the payload is the same legacy tournament id.
internal static class SyncPaidEntryCountEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapSyncPaidEntryCount()
        {
            app.MapPost("/tournaments/entry-count/sync", (
                CompleteTournamentRequest request,
                [FromServices] IValidator<CompleteTournamentRequest> validator,
                [FromServices] IBackgroundJobClient jobs) =>
            {
                var validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.ValidationProblem(validation.ToDictionary());
                }

                jobs.Enqueue<SyncPaidEntryCountJob>(job => job.SyncAsync(request.TournamentId, CancellationToken.None));

                return Results.Accepted();
            });
        }
    }
}
```

#### Registration and trigger

`Legacy/LegacyEndpoints.cs`:

```diff
             app.MapSyncTournamentResults();
+            app.MapSyncPaidEntryCount(); // TEMPORARY: remove when registrations move to the website
             app.MapUpdateTournamentStats();
```

`LegacyConfiguration.cs`: no change (the job is created by Hangfire; the `CompleteTournamentRequest` validator is already registered).

`Legacy/Tournaments/Complete/CompleteTournamentSyncJob.cs`: enqueue once, after the if/else, so it runs in the fresh-complete and the already-complete branches:

```diff
         jobs.Enqueue<SyncTournamentResultsJob>(job => job.SyncAsync(legacyTournamentId, CancellationToken.None));

+        // TEMPORARY: remove when registrations move to the website.
+        // A Baker has no squad scores; its entry count is the Software's paid check-ins. Runs in both branches above,
+        // so the already-complete re-fire also refreshes it.
+        if (tournament.TournamentType == TournamentType.Baker)
+        {
+            jobs.Enqueue<SyncPaidEntryCountJob>(job => job.SyncAsync(legacyTournamentId, CancellationToken.None));
+        }
+
         // Scheduled, not enqueued: ...
```

`TournamentType` is already in scope in that file. The status flip is saved before this point, so the job sees Completed. In the already-complete branch the status is Truncated or Cancelled, never Scheduled, so the Scheduled refusal cannot starve it.

**Unverified Software facts.** The `CheckIns` columns `SquadId` and `Paid` come from the earlier plan text and the Software's entity (`CheckIn` has `Id`, `BowlerId`, `SquadId`, `Paid`, `Assignment`); the website's code reads no `CheckIns` today. The website's Software connection string has read rights to the whole database (confirmed by the product owner 2026-12-17), so no grant script is needed: this job only reads. Whether the Software's "additional check-in" writes a second row for the same bowler and squad is unknown; the job counts rows, so each paid row is one paid entry. Whether Software completion fires for a Truncated Baker is unknown (the re-run endpoint covers it). Whether a Baker's results sync works is unknown: if it does not, every Baker stays "no results" and the count is never final.

### Permission and seeder

`src/Neba.Api.Contracts/Security/Permission.cs`, `#region Tax`, after `FileTaxReturns`:

```csharp
/// <summary>
/// Permission to enter and change pay for work and to mark a tax year's pay complete. Held by Admin, Webmaster and Manager.
/// </summary>
public static readonly Permissions EnterTaxPay = new("Tax.EnterPay", "Enter Tax Pay");
```

Admin gets it through `Permissions.List`. `Security/Infrastructure/SecurityRoleSeeder.cs`: add `Permissions.EnterTaxPay,` after `Permissions.FileTaxReturns,` in the Webmaster list (about lines 59 to 63) and the Manager list (about lines 96 to 100). Tournament Director is unchanged.

### Docs (their own commit)

- `docs/policies/README.md`: new `Permission:Tax.EnterPay` row (Admin through `Permissions.List`, Webmaster and Manager seeded, not Tournament Director, no two-factor code, the three pay writes); extend the `Tax.ViewReadiness` row (the two pay GETs) and the `Tax.File` row (the NEC through the same endpoints, with two-factor). Also the catalog in `docs/architecture/permission-based-security.md` (about line 79).
- `docs/ubiquitous-language.md` (Tax Reporting): Pay Amount, Paid Entry Count (temporary), Pay Complete, Count Not Final, Marked Amount; update Reporting Threshold ("the same threshold for 1099-MISC and 1099-NEC") and Yearly Earnings (pay is not part of it).
- `docs/learnings/backend.md`: the Baker count columns are temporary (one line pointing at this plan); the deceased rule for pay (adding is refused with 422, changing or removing an existing row is allowed, the picker is `GET /bowlers`); the audit store redacts private columns, so amount history needs its own table.
- `docs/go-live/v1.5.0.md`: the NEC sandbox proof list above, and the Baker re-run step (call `POST /legacy/tournaments/entry-count/sync` for every completed Baker already in the database before staff mark the year complete).
- Help page for the Pay page: Phase 2 (`help-documentation`).

### Tests

Short forms: `T/` = `tests/Neba.Api.Tests/`, `F/` = `tests/Neba.TestFactory/`, `TR/` = `T/Features/TaxReporting/`. Every class carries `[UnitTest]` or `[IntegrationTest]`, `[Component("TaxReporting")]` (`Tournaments` and `Legacy` where they apply), `DisplayName` on every Fact, `// Arrange` / `// Act` / `// Assert`, strict mocks, `NullLogger<T>.Instance` or `FakeLogger<T>`, Shouldly. Integration classes take `IClassFixture<AppDbContextFixture>` and `IAsyncLifetime` and call `fixture.ResetAsync()` in `InitializeAsync`. Endpoint tests are unit tests (`Factory.Create<TEndpoint>()` plus a Verify snapshot with a fixed seed); only authorization tests are integration. Every success path snapshots, since nothing here uses `CreatedAt`.

#### Factories (`F/TaxReporting/`)

The tax aggregates are `internal`, so their factories are `internal static` (like `TaxFilingFactory`); contract and DTO factories are `public static`. `Create()` persists with no arguments; `Bogus(count, seed)` uses a shared `Faker` and `Ulid.BogusString(faker)`. `FilingActorFactory.ValidId` and `ValidName` are assumed to exist (grep before writing).

```csharp
// TaxPayAmountFactory.cs
internal static class TaxPayAmountFactory
{
    public const int ValidTaxYear = TaxFilingFactory.ValidTaxYear;
    public const decimal ValidAmount = 1_500m;
    public const int ValidEntryCountWhenSet = 40;
    public const string ValidEnteredBy = FilingActorFactory.ValidId;
    public const string ValidEnteredByName = FilingActorFactory.ValidName;
    public static readonly DateTimeOffset ValidEnteredAtUtc = new(2026, 12, 20, 15, 0, 0, TimeSpan.Zero);

    public static TaxPayAmount Create(
        BowlerId? bowlerId = null, int? taxYear = null, decimal? amount = null, int? entryCountWhenSet = null,
        string? enteredBy = null, string? enteredByName = null, DateTimeOffset? enteredAtUtc = null)
    {
        var result = TaxPayAmount.Create(
            bowlerId ?? BowlerId.New(),
            taxYear ?? ValidTaxYear,
            amount ?? ValidAmount,
            new FilingActor(enteredBy ?? ValidEnteredBy, enteredByName ?? ValidEnteredByName, null),
            entryCountWhenSet ?? ValidEntryCountWhenSet,
            enteredAtUtc ?? ValidEnteredAtUtc);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create tax pay amount: {result.Errors[0].Description}")
            : result.Value;
    }

    // Correlation: one distinct bowler per row, amount 100.00 to 9,999.00 in whole cents, count 0 to 200, later timestamps.
    internal static IReadOnlyCollection<TaxPayAmount> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            amount: Math.Round(faker.Random.Decimal(100m, 9_999m), 2),
            entryCountWhenSet: faker.Random.Int(0, 200),
            enteredBy: Ulid.BogusString(faker),
            enteredByName: faker.Internet.Email(),
            enteredAtUtc: ValidEnteredAtUtc.AddMinutes(faker.Random.Int(0, 10_000))))];
    }

    public static IReadOnlyCollection<TaxPayAmount> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
```

`TaxPayYearFactory.Create(taxYear?, completedBy?, completedByName?, completedAtUtc?)` calls `TaxPayYear.MarkComplete(year, new FilingActor(...), at, hasWarnings: false, acknowledged: false).Value`; its `Bogus` counts up from `ValidTaxYear` so a batch saves together (the year is the key). `TaxPayAmountChangeFactory.Create(bowlerId?, taxYear?, oldAmount?, newAmount?, isRemoval = false, entryCount?, changedBy?, changedByName?, changedAtUtc?)` calls `TaxPayAmountChange.Create(...)` (internal static, reachable through `InternalsVisibleTo`); the default is an add (old null, new set); its `Bogus` cycles add, change, removal.

```csharp
// TaxPayTournamentFactsFactory.cs
internal static class TaxPayTournamentFactsFactory
{
    public const string ValidName = "Test Open";
    public const int ValidEntries = 40;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 14);

    // Default: a Completed singles tournament with scored entries, so it counts and has no gap.
    public static TaxPayTournamentFacts Create(
        TournamentId? id = null, string? name = null, DateOnly? endDate = null, TournamentType? type = null,
        TournamentStatus? status = null, bool? resultsRecorded = null, int? entries = ValidEntries,
        TaxPayEntrySource? source = null)
    {
        var tournamentType = type ?? TournamentType.Singles;

        return new TaxPayTournamentFacts(
            id ?? TournamentId.New(), name ?? ValidName, endDate ?? ValidEndDate, tournamentType,
            status ?? TournamentStatus.Completed, resultsRecorded ?? true, entries,
            source ?? (tournamentType == TournamentType.Baker ? TaxPayEntrySource.SoftwareCheckIns : TaxPayEntrySource.SquadScores));
    }

    // A completed Baker with no stored count: the CountMissing gap.
    public static TaxPayTournamentFacts CreateBakerCountMissing()
        => Create(type: TournamentType.Baker, entries: null, resultsRecorded: false);
}
```

Plus `Bogus(count, seed)` (ids from `Ulid.BogusString`, end dates across 2026, entries 8 to 120). Contract factories (`public`, every `required` property from `ValidXxx` constants, `Bogus(count, seed)`): `TaxPayAmountResponseFactory` (`IsCountChanged` true for every second row), `TaxPayResponseFactory` (`HasMarkedAmounts` follows any row `IsCountChanged`), `TaxPayTournamentEntryResponseFactory` (a Baker line has source `softwareCheckIns`; a line with a gap has `Entries` null or 0), `TaxPayEntryCountResponseFactory` (`TotalEntries` equals the sum of non-null `Entries`; `IsFinal` only when no line has a gap), `SetTaxPayAmountResponseFactory`, `MarkTaxPayCompleteResponseFactory`, the request factories for the validators (`SetTaxPayAmountRequestFactory`, `RemoveTaxPayAmountRequestFactory`, `MarkTaxPayCompleteRequestFactory`, `GetTaxPayRequestFactory`, `GetTaxPayEntryCountRequestFactory`; `Create()` is valid: year 2026, a ULID bowler id, amount 1500), the DTO factories (`TaxPayAmountDtoFactory`, `GetTaxPayDtoFactory`, `GetTaxPayEntryCountDtoFactory`, the command and query factories, in the pattern of `GetTaxYearQueryFactory`).

Edits to existing factories:

- `F/Tournaments/TournamentFactory.cs`: add `int? paidEntryCount = null` and `DateTimeOffset? paidEntryCountCopiedAt = null`; after results, `if (paidEntryCount is { } count) { var r = tournament.RecordPaidEntryCount(count, paidEntryCountCopiedAt ?? ValidRecordedAt); if (r.IsError) throw ...; }`. Valid only for a Baker that is not Scheduled, so a test passes the type and a finished status too. Without the parameter the default stays valid.
- `YearlyEarningsTotalFactory`, `ReturnAmountsFactory`, `TaxFormAmountFactory`, `YearlyEarningsRowFactory`, `FilingCandidateFactory`, `FilingCandidateDtoFactory`, `TaxReturnDraftInputFactory`, `FilingReturnDtoFactory`: add `pay` (nullable parameter, constant `ValidPay = 0m`); each total line includes pay. `TaxFormAmountFactory` gains a `form` parameter (default `TaxForm.Misc1099`) now that `ITaxFormAmountSource.Form` exists.
- `FilingReviewResponseFactory`, `FilingReturnResponseFactory`, `FilingCandidateResponseFactory`: non-required `Pay` and `CurrentPay` (default 0).
- `TaxFilingFactory` already takes `form`; NEC tests pass `TaxForm.Nec1099`.
- A `TR/TaxPaySeed.cs` helper (not a factory), modelled on `TaxReportingSeed.cs`: `SeedDoublesTournamentAsync(AppDbContext context, DateOnly endDate, int teams, short games, CancellationToken ct)` builds a Completed doubles tournament with one squad through `TournamentFactory`, and per team two new bowlers (through `BowlerFactory.Create()`) with `SquadScoreFactory.Create(squadId, bowlerId, gameNumber)` rows per game. Grep `TaxReportingSeed.cs` for the real helper names before writing.
- `AppDbContextFixture`: no change (`financial` is already in `SchemasToInclude`).

#### Domain, unit (`TR/Domain/`)

`TaxPayAmountTests.cs`:

- `Create should return an error when the amount is zero` / `... is negative` / `... has more than two decimals` / `... is above the maximum`
- `Create should accept the smallest amount of 0.01`
- `Create should throw when the entry count is negative`
- `Create should return an error when the tax year is out of range`
- `Create should store who entered it and when`
- `ChangeAmount should report a change when the value differs`
- `ChangeAmount should report no change when the value is the same`
- `ChangeAmount should refresh the count and the entered-by stamps even when the value is the same`
- `ChangeAmount should return an error when the new amount is not above zero`
- `RecordChange should carry the old and new amount` / `Remove should carry the old amount and no new amount`

`TaxPayYearTests.cs`:

- `MarkComplete should keep the year, who and when`
- `MarkComplete should return an error when the tax year is out of range`
- `MarkComplete should return WarningsNotAcknowledged when there are warnings and none were acknowledged`
- `MarkComplete should succeed when there are warnings and they were acknowledged`
- `MarkComplete should succeed with no warnings and the flag false`

`TaxPayCountRulesTests.cs`:

- `Gap should be Unfinished for a Scheduled tournament`; `... NoResults for a finished tournament with no scores`; `... CountMissing for a Baker with a null count`; `... null for a Baker with a count of 0`; `... null for a Completed tournament with entries`; `... null for a Cancelled tournament`
- `Total should add Completed and Truncated tournaments only`; `Total should skip Cancelled`
- `IsFinal should be false when any tournament has a gap`; `IsFinal should be true with no tournaments`
- `IsMarked should be true when the stored count differs from the current total` (Theory: 40 vs 41, 40 vs 39); `IsMarked should be false when the counts match`
- `AnyMarked should be true when any stored count differs`

`T/Features/Tournaments/Domain/TournamentPaidEntryCountTests.cs` (`[Component("Tournaments")]`):

- `RecordPaidEntryCount should store the count and the copy time for a Baker`; `... accept 0`; `... return a negative-count error`; `... return a non-Baker error` (Theory over singles, doubles, trios); `... return NotFinished for a Scheduled Baker`; `... overwrite an earlier count`

`TR/Domain/TaxFilingCalendarTests.cs` (edit): `IrsDeadline should roll the 1099-NEC deadline for tax year 2026 to Monday February 1, 2027`; `IrsDeadline should keep a weekday January 31 for the 1099-NEC` (a year where January 31 is a weekday); `IrsDeadline should stay March 31 for the 1099-MISC`.

`TR/Domain/YearlyEarningsTotalTests.cs`, `ReturnAmountsTests.cs` (edit): `Total should add prize money, payouts and pay`; `Pay should default to 0`; `ReturnAmounts should accept pay and refuse a fractional-cent pay`.

`T/Contracts/Security/PermissionsTests.cs` (edit): `EnterTaxPay should have the name Tax.EnterPay and the label Enter Tax Pay`; `Permissions.List should contain EnterTaxPay`.

#### Reader and EF, integration

`TR/TaxPayEntryCountReaderTests.cs` (`[IntegrationTest]`): see the first full body below, then:

- `ReadAsync should count a bowler in two squads of one tournament as two entries`
- `ReadAsync should not multiply entries by game rows`
- `ReadAsync should count the same bowler in the same squad once`
- `ReadAsync should count each bowler of a trios team`
- `ReadAsync should exclude a Cancelled tournament`
- `ReadAsync should count Completed and Truncated tournaments`
- `ReadAsync should flag a Scheduled tournament as Unfinished`
- `ReadAsync should flag a finished tournament without scores as NoResults`
- `ReadAsync should put a tournament ending on December 31 in that year and one ending on January 1 in the next, whatever the start date` (Theory)
- `ReadAsync should use the stored count for a Baker and name the source as Software check-ins`
- `ReadAsync should use a stored count of 0 for a Baker without a gap`
- `ReadAsync should flag a Baker with no stored count as CountMissing`
- `ReadAsync should not read squad scores for a Baker`
- `ReadAsync should issue two SQL commands` (`SqlCaptureInterceptor`)
- `ReadAsync should return no tournaments for a year with none`
- Pin test: for one Doubles tournament per status (Scheduled, Completed, Truncated, Cancelled) in 2026 with scored squads, `(f.Entries > 0).ShouldBe(TournamentEarningsRules.Counts(f.Status))` and no Cancelled line (copies `LeftOutRulesPinTests`).

`T/Database/Configurations/TaxPayAmountConfigurationTests.cs` (copy `BowlerConcurrencyTests`): `Save should round-trip every column`; `Save should refuse a second row for the same year and bowler` (`PostgresException` 23505, as `TaxReturnGuardConfigurationTests`); `Save should refuse an amount of 0 or below`; `... a negative entry count`; `... a tax year out of range`; `... a row for an unknown bowler`; `Deleting a bowler should be refused while the bowler has a pay amount`; `SaveChanges should throw when the row was saved elsewhere` (xmin); `SaveChanges should move the version when the amount changes`; `Save should accept a client-sent original version and refuse a stale one` (the proof in "Writing with a client version"); `Table should live in the financial schema`.

`TaxPayYearConfigurationTests.cs`: `Save should round-trip a completion mark`; `A second mark for the same year should be refused`; `Table should live in the financial schema`. `TaxPayAmountChangeConfigurationTests.cs`: `Save should round-trip adds, changes and removals`; `A row should survive the removal of its pay amount`; `Save should refuse a row for an unknown bowler`. `TournamentConfigurationTests.cs` (edit, or `TournamentPaidEntryCountConfigurationTests`, marked `TEMPORARY`): `Save should round-trip paid_entry_count and its copy time`; `Save should refuse a negative paid_entry_count`; `A tournament should save with both columns null`. `TaxReturnConfigurationTests.cs` (edit): `Save should round-trip the pay column of Amounts`; `Save should accept the 1099-NEC form value`; `Save should refuse a total that is not prizes plus payouts plus pay`.

`AddTaxPayMigrationTests.cs`: see "Migration test" above.

#### Handlers, integration (`FakeTimeProvider`)

`TR/SetTaxPayAmount/SetTaxPayAmountCommandHandlerTests.cs`:

- `HandleAsync should add a row and write an audit row with no old amount`
- `HandleAsync should store the entry count it reads at save time`
- `HandleAsync should write an audit row with old and new amount when the value changes`
- `HandleAsync should reopen the year when a value changes` / `... when a row is added`
- `HandleAsync should not reopen the year when the same value is saved again`
- `HandleAsync should refresh the stored count and write an audit row when the same value is saved again`
- `HandleAsync should return Conflict AlreadyExists when adding for a bowler with a row`
- `HandleAsync should return Conflict ConcurrentChange when the expected version is stale` (full body below)
- `HandleAsync should return Conflict ConcurrentChange when the row is gone`
- `HandleAsync should return Conflict ConcurrentChange when two adds race` (two contexts, null version)
- `HandleAsync should return NotFound for an unknown bowler`
- `HandleAsync should refuse a deceased bowler on add with Validation NotSelectable`
- `HandleAsync should allow a change for a bowler who has since died`
- `HandleAsync should enqueue CheckFiledEarningsJob when a sent NEC return exists for the bowler and year`
- `HandleAsync should not enqueue it when no NEC return exists or only a MISC return exists`
- `HandleAsync should log ids, year and counts only` (`FakeLogger<T>`: no amount, name or actor name in the text)

`TR/RemoveTaxPayAmount/RemoveTaxPayAmountCommandHandlerTests.cs`: `HandleAsync should delete the row and write an audit row with no new amount`; `... reopen the year`; `... return Deleted when the row is already gone`; `... not write an audit row or reopen the year when the row is already gone`; `... return Conflict when the version is stale`; `... allow removal for a deceased bowler`; `... enqueue CheckFiledEarningsJob when a sent NEC return exists`.

`TR/MarkTaxPayComplete/MarkTaxPayCompleteCommandHandlerTests.cs`: `HandleAsync should insert the completion row with who and when`; `... return the existing mark unchanged when the year is already complete`; `... allow an empty year to be marked`; `... return Conflict WarningsNotAcknowledged when the count is not final and the flag is false`; `... when an amount is marked and the flag is false`; `... mark the year when a warning holds and the flag is true`; `... mark the year with no warnings and the flag false`; `... return Conflict when two marks race` (full body below).

`TR/GetTaxPay/GetTaxPayQueryHandlerTests.cs`: `HandleAsync should list amounts with who and when and the bowler name`; `... mark every amount when the current count differs from the stored one`; `... mark none when the counts match`; `... report HasMarkedAmounts`; `... report the year complete with who and when`; `... set CanBeChosen false for a deceased bowler`; `... carry the NEC return status and NeedsCorrection`; `... return an empty list for an empty year`; `... return the threshold of the year, or none`; `... be built without any legacy service`. `TR/GetTaxPayEntryCount/GetTaxPayEntryCountQueryHandlerTests.cs`: `HandleAsync should return the reader's lines, total and IsFinal`; `... order lines by end date`; `... map Unfinished, NoResults and CountMissing to contract values`.

#### Filing (existing TaxReporting tests, edits and additions)

- `TR/PayAmountSourceTests.cs`: reads rows; nothing without a threshold; `Form` is `TaxForm.Nec1099`; left-out reasons in C#; SSN mark through `SsnOnFile`; ignores other years; the `Name` projection translates through the join.
- `TR/FilingCandidateReaderTests.cs`: threshold on pay alone (full body below); `... should not count pay toward the MISC threshold`; $1,900 prizes plus $1,900 pay against a $2,000 threshold needs neither form; a bowler is a candidate for both forms when prizes and pay each meet the threshold; deceased and non-US payees left out with the reason; no SSN or unverified is blocked.
- `TR/TaxFormAmountsTests.cs`: a MISC source never adds pay; the NEC form adds only pay. `TR/FormReadinessReaderTests.cs`: NEC ready when a `TaxPayYear` row exists, not when none; MISC delegates to `TaxYearReadinessReader`; an unknown form throws.
- `TR/PrepareTaxReturns/PrepareTaxReturnsCommandHandlerTests.cs` (edit): `HandleAsync should return Conflict for the NEC when the year's pay is not complete`; `... let a MISC and an NEC prepare run together`. `FileTaxReturns/FileTaxReturnsJobHandlerTests.cs` (edit): `Run should stop when pay is reopened after prepare`. `CheckFiledEarnings/CheckFiledEarningsJobHandlerTests.cs` (edit): `Run should mark the NEC return and alert when pay changed after filing`; `... should not mark the MISC return when only pay changed`; the alert carries ids only. `TinCheckCandidatesTests.cs` (edit): `Candidates should include a bowler who has only pay`. `TaxFilingLeakTests.cs` (edit): pay fields never reach logs or audit in the clear. Audit tests for the NEC record no `Total`. `TaxReportingFeatureConfigurationTests.cs` (edit): registers `PayAmountSource`, `TaxPayEntryCountReader`, `TaxPayReader`, `FormReadinessReader`.
- Edits for the new signatures (found by grep): `TinCheckCandidatesTests`, `YearlyEarningsReaderTests`, `TaxYearReadinessReaderTests`, `FilingCandidateReaderTests`, the handler tests that build `TaxYearReadinessReader` (`PrepareTaxReturnsCommandHandlerTests`, `FileTaxReturnsCommandHandlerTests`, `FileTaxReturnsJobHandlerTests`, `GetFilingReviewQueryHandlerTests`, and `CheckAllUnverifiedTins/*` if they build `TinCheckCandidates`), `ReturnAmountsFactory`, `TaxFilingFactory`, `TaxFilingSeed`, `GetFilingReviewEndpointTests` (snapshots regenerate), `tests/Neba.Api.Tests/TaxBandits/TaxBanditsReturnFilerTests.cs`, `...LeakTests.cs`, `...GuardTests.cs` (create path, `FormTypes`, wire body). `ContractValuesTests.cs:215` compares `TaxFormValues.All` with `TaxForm.List` using `ignoreOrder: true`, so it passes once both hold two values. Website code and tests hardcode `TaxFormValues.Misc1099` and do not break (`TaxFilingPage.razor.cs:28`, `TaxFilingWaitingWork.cs:36`); the form picker is Phase 2.

#### Endpoints, unit (`Factory.Create<TEndpoint>(handler.Object)`, Verify)

Each use-case folder gets `EndpointTests`, `SummaryTests` and `RequestValidatorTests`.

- `GetTaxPayEndpointTests`: `Configure should map GET tax-years/{year}/pay with the Tax.ViewReadiness policy` (route by `ShouldContain`, policy through `Definition.PreBuiltUserPolicies`); `HandleAsync should map the query and the response` (`await Verify(endpoint.Response)`, seed 7101); `... send an empty amounts list`.
- `GetTaxPayEntryCountEndpointTests`: Configure and policy `Tax.ViewReadiness`; map the response (seed 7102); map each gap and source.
- `SetTaxPayAmountEndpointTests`: Configure `PUT .../pay/amounts/{bowlerId}`, policy `Tax.EnterPay` only, no two-factor policy; `HandleAsync should map the request to the command and send 200` (seed 7103); pass the version from `Pay.ExpectedVersion`, and null for none; send 404, 409, 422 (Theory over errors); take the actor from the caller claims.
- `RemoveTaxPayAmountEndpointTests`: Configure `DELETE`, policy `Tax.EnterPay`; send 204 (also when nothing was deleted); send 409 on a stale version; read `version` from the query string.
- `MarkTaxPayCompleteEndpointTests`: Configure `PUT .../pay/completion`, policy `Tax.EnterPay`; send 200 with the completion (seed 7104); send 200 when already complete; send 409 when warnings are not acknowledged; pass `AcknowledgeWarnings` to the command.
- Validators: year range (use the real bounds from `GetTaxYearRequestValidatorTests`); `bowlerId` empty, not a ULID, valid; amount 0, -1, 0.001 refused, 10,000,000.00 refused, 0.01 and 9,999,999.99 accepted; `ExpectedVersion` null accepted for set; remove with no `version` refused. Use `#nullable disable` / `#nullable enable` for null inputs. Summaries: every status code has a typed `Response<T>` where there is a body.

#### Authorization, integration

`TR/TaxPayAuthorizationTests.cs`: `IClassFixture<SecurityDbContextFixture>`, copies `TaxYearsAuthorizationTests.cs` (real host, `UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false)`, `StopAsync`, never `DisposeAsync`). View routes: 401 without a token, 403 without `Tax.ViewReadiness`, 200 with it. Write routes (PUT amount, DELETE amount, PUT completion): 401 without a token; 403 for a user with only `Tax.ViewReadiness`, only `Tax.File`, and a Tournament Director; pass for Admin, Webmaster and Manager (Theory over roles, from `SecurityRoleSeeder`); a token with no two-factor claim passes authorization with `Tax.EnterPay`. Every pay route sends `Cache-Control: no-store`.

#### Legacy (`T/Legacy/Tournaments/SyncPaidEntryCountTests.cs`, `[Component("Legacy")]`)

A single file like `SyncSquadScoresTests`, deleted with its source; mark it `TEMPORARY`. Classes: `SyncPaidEntryCountEndpointTests` (unit: `HandleAsync should enqueue the job and send 202`; `Configure should map POST /legacy/tournaments/entry-count/sync` and need the legacy API key; the validator is `CompleteTournamentRequestValidator`), `SyncPaidEntryCountJobTests` (integration; `IClassFixture<AppDbContextFixture>` and `IClassFixture<LegacySqlServerFixture>`; `GetOrCreateDatabaseAsync(nameof(SyncPaidEntryCountJobTests), CreateSchemaAsync)` with a hand-built minimal `CheckIns`, `Squads`, `Squads_SinglesSquad`, `Squads_TeamSquad`, copying the columns from `NewTournament.cs` and `CompleteTournamentSyncJobTests.CreateSchemaAsync`; `ResetAsync()` each test):

- `SyncAsync should store the number of paid check-ins on the Baker's squads`
- `SyncAsync should ignore unpaid check-ins`
- `SyncAsync should add paid check-ins across every squad of the tournament`
- `SyncAsync should count two paid rows for the same bowler and squad as two`
- `SyncAsync should store 0 when no paid check-in exists`
- `SyncAsync should set the copy time from the clock`
- `SyncAsync should leave the count the same when run twice`
- `SyncAsync should overwrite the count after a late check-in`
- `SyncAsync should count only the tournament's own squads when two tournaments share the database`
- `SyncAsync should do nothing for a non-Baker tournament`
- `SyncAsync should log and store nothing for a Scheduled Baker`
- `SyncAsync should store a count for a Truncated Baker`
- `SyncAsync should throw and keep the old count when the legacy query fails` (Hangfire retries and logs it)
- `SyncAsync should log a warning when the tournament has no legacy id`

`T/Legacy/Tournaments/Complete/CompleteTournamentSyncJobTests.cs` (edit): `SyncAsync should enqueue SyncPaidEntryCountJob for a Baker`; `... also when the tournament was already complete`; `... not for a non-Baker`. Add the new endpoint to the `LegacyApiKeyFilterTests` list if it enumerates endpoints. `SoftwareWriteLoginGrantsTests` and `LegacyWriteConnectionTests`: no change expected (nothing here writes to the Software); run them.

#### Four full bodies

1. Reader, five doubles teams:

```csharp
[Fact(DisplayName = "ReadAsync should count ten entries for five doubles teams")]
public async Task ReadAsync_ShouldCountTenEntries_WhenFiveDoublesTeamsBowled()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    await using var seedContext = fixture.CreateDbContext();
    var tournament = await TaxPaySeed.SeedDoublesTournamentAsync(
        seedContext, endDate: new DateOnly(2026, 6, 14), teams: 5, games: 3, ct);
    await using var context = fixture.CreateDbContext();
    var reader = new TaxPayEntryCountReader(context);

    // Act
    var facts = await reader.ReadAsync(2026, ct);

    // Assert
    var line = facts.Single(f => f.Id == tournament.Id);
    line.Entries.ShouldBe(10);          // 5 teams x 2 bowlers, 3 games each: game rows never multiply
    TaxPayCountRules.Total(facts).ShouldBe(10);
}
```

2. Simultaneous marks (the interceptor must insert the first mark between the handler's existence check and its `SaveChanges`; see how `TaxFilingSavesTests` wires `ConflictInjectingInterceptor`, unverified):

```csharp
[Fact(DisplayName = "HandleAsync should return Conflict when two marks race")]
public async Task HandleAsync_ShouldReturnConflict_WhenTwoMarksRace()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    await using var firstContext = fixture.CreateDbContext();
    await using var secondContext = fixture.CreateDbContext();   // carries an interceptor that inserts the first mark just before its SaveChanges
    var first = CreateHandler(firstContext);
    var second = CreateHandler(secondContext);
    var command = MarkTaxPayCompleteCommandFactory.Create(taxYear: 2026, acknowledgeWarnings: true);

    // Act
    var firstResult = await first.HandleAsync(command, ct);
    var secondResult = await second.HandleAsync(command, ct);

    // Assert
    firstResult.IsError.ShouldBeFalse();
    secondResult.IsError.ShouldBeTrue();
    secondResult.FirstError.Type.ShouldBe(ErrorType.Conflict);
    secondResult.FirstError.Code.ShouldBe(TaxPayErrors.YearConcurrentChange.Code);
    await using var check = fixture.CreateDbContext();
    (await check.TaxPayYears.CountAsync(y => y.TaxYear == 2026, ct)).ShouldBe(1);
}
```

3. Stale version 409 (also proves EF accepts a client original value for xmin):

```csharp
[Fact(DisplayName = "HandleAsync should return Conflict ConcurrentChange when the expected version is stale")]
public async Task HandleAsync_ShouldReturnConflict_WhenExpectedVersionIsStale()
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    var bowler = BowlerFactory.Create();
    await using (var seed = fixture.CreateDbContext())
    {
        seed.Bowlers.Add(bowler);
        seed.TaxPayAmounts.Add(TaxPayAmountFactory.Create(bowlerId: bowler.Id, amount: 1000m));
        await seed.SaveChangesAsync(ct);
    }
    var staleVersion = await ReadVersionAsync(bowler.Id);     // the page opened here

    await using (var other = fixture.CreateDbContext())       // another tab changes the row
    {
        var row = await other.TaxPayAmounts.SingleAsync(a => a.BowlerId == bowler.Id, ct);
        row.ChangeAmount(1200m, new FilingActor("other", "Other", null), 40, Now);
        await other.SaveChangesAsync(ct);
    }

    await using var context = fixture.CreateDbContext();
    var handler = CreateHandler(context);
    var command = SetTaxPayAmountCommandFactory.Create(bowlerId: bowler.Id, amount: 1500m, expectedVersion: staleVersion);

    // Act
    var result = await handler.HandleAsync(command, ct);

    // Assert
    result.IsError.ShouldBeTrue();
    result.FirstError.Type.ShouldBe(ErrorType.Conflict);
    result.FirstError.Code.ShouldBe(TaxPayErrors.AmountConcurrentChange.Code);
    await using var check = fixture.CreateDbContext();
    (await check.TaxPayAmounts.SingleAsync(a => a.BowlerId == bowler.Id, ct)).Amount.ShouldBe(1200m);
    (await check.TaxPayAmountChanges.CountAsync(c => c.BowlerId == bowler.Id, ct)).ShouldBe(0); // no audit row for the refused save
}
```

(The other tab's change above is written directly, so it has no audit row; the refused save writes none either, hence 0.) If this test fails on the version compare, that is the plan's open risk about EF and xmin, not a test error.

4. NEC threshold on pay alone (replace `TaxReportingSeed.AddPrizeMoney` with the helper the seed class really exposes):

```csharp
[Theory(DisplayName = "ReadAsync should make a bowler an NEC candidate only when pay alone meets the threshold")]
[InlineData(599.99, false)]
[InlineData(600.00, true)]
public async Task ReadAsync_ShouldUsePayAlone_WhenCheckingNecThreshold(decimal pay, bool expectedCandidate)
{
    // Arrange: a threshold of 600 for 2026, prizes of 1,900 that must not count, and pay set by the Theory.
    var ct = TestContext.Current.CancellationToken;
    await using var seed = fixture.CreateDbContext();
    seed.Set<TaxReportingThreshold>().RemoveRange(seed.Set<TaxReportingThreshold>());   // the seeded row is replaced
    seed.Set<TaxReportingThreshold>().Add(TaxReportingThresholdFactory.Create(taxYear: 2026, amount: 600m));
    var bowler = BowlerFactory.Create();
    seed.Bowlers.Add(bowler);
    TaxReportingSeed.AddPrizeMoney(seed, bowler.Id, 2026, 1_900m);    // prizes alone would pass at 600 but must not count for the NEC
    seed.TaxPayAmounts.Add(TaxPayAmountFactory.Create(bowlerId: bowler.Id, amount: pay));
    await seed.SaveChangesAsync(ct);
    await using var context = fixture.CreateDbContext();
    var reader = CreateFilingCandidateReader(context);

    // Act
    var nec = await reader.ReadAsync(TaxForm.Nec1099, 2026, ct);

    // Assert
    nec.Any(c => c.BowlerId == bowler.Id).ShouldBe(expectedCandidate);
}
```

#### Seeds

Existing Verify seeds stop at 3151 (grep found 1–4, 11, 42, 100–103, 200–205, 302–305, 401–414, 501, 555, 901–902, 1001, 1101, 1201, 2201, 2971–2976, 3041–3044, 3101–3102, 3111, 3151); a seed passed through a variable would be missed, so re-grep before writing. Use 7101–7199, one per test: 7101 `GetTaxPay` endpoint, 7102 `GetTaxPayEntryCount` endpoint, 7103 `SetTaxPayAmount` endpoint, 7104 `MarkTaxPayComplete` endpoint, 7105 `RemoveTaxPayAmount` endpoint (only if a snapshot is kept), 7111 `GetFilingReview` with pay and NEC, 7121 `TaxPayAmountFactory.Bogus` in the configuration round-trip, 7122 `TaxPayAmountChangeFactory.Bogus`, 7123 `TaxPayYearFactory.Bogus`, 7131 `TaxPayTournamentFactsFactory.Bogus`. Seed only where values matter; the handler and reader tests use none.

#### Security, inventory and architecture tests

- `T/Security/Infrastructure/SecurityRoleSeederTests.cs`: lines about 58 and 63 hold the `SetupOtherRolesAlreadySynced` lists and about 231 and 268 hold the exact Webmaster and Manager lists. Append `Permissions.EnterTaxPay` to both lists (and to Admin if it is listed there), add it to the expected Webmaster and Manager lists after `Permissions.FileTaxReturns`, and add `SeedAsync should not give Tournament Director the Tax.EnterPay permission`. Check that every role's stale-claim list is complete.
- `T/Architecture/BowlerContactExposureTests.cs`: no allow-list entry (pay responses carry a name and `CanBeChosen` only; `CanBeChosen` is not a "deceased" name, so the regex passes; rename it if it does not). Add `Pay amounts should be served only by endpoints that need Tax.ViewReadiness` (copy `LeftOutReasons_ShouldBeServedOnlyBehindViewTaxReadiness`, both pay GETs).
- Run and re-accept where noted: `AuditClassificationInventoryTests` (re-accept), `FeatureBoundaryTests` (the readers and domain types stay inside `Features/TaxReporting`; no use case references another use case's types except `CheckFiledEarningsJob`, as `PrepareTaxReturns` does), `BowlerSsnQueryIsolationTests`, `SsnExposureTests`, `BowlerSsnAccessTests` (`PayAmountSource` reads SSN presence through `SsnOnFile` only), `ManagementPortalPolicyTests` (no change expected), `T/Database/SensitiveDataLoggingTests.cs` (add the amount properties as `[PrivateData]` cases if it enumerates by attribute), `BowlerForeignKeyInventoryTests` (snapshot lines above).

#### e2e mock

Phase 1 adds no spec. The new `Pay` and `CurrentPay` fields on the filing review contracts are not `required`, so `tests/e2e/mock-api/mock-tax-filing.ts` keeps working. Phase 2 adds `tests/e2e/mock-api/mock-tax-pay.ts` (re-exported from `mock-api-server.ts`) for the five pay routes; per-test state is keyed by something the test owns, and a failure test uses a 4xx.

#### Not verified (whole of Phase 1)

- Nothing was built, compiled or run; every signature was written against the repo by reading it.
- TaxBandits' NEC contract (the list above).
- The Software's `CheckIns` columns (the read login can read the table), "additional check-in" duplicates, completion events for a Truncated Baker, and whether a Baker's results sync works.
- EF accepting a client-sent original value for the xmin property, read-back of `Version` after `SaveChanges`, and the audit interceptor with a manually set original value.
- That `[PrivateData]` works on `uint?`, `string` and `decimal?` properties of a contract record, and that the audit scrubber reads `decimal?` columns the same way.
- That `TaxPayAmountId.New()` exists on a `ulid-full` struct, the `Name.ToListName()` and `IsTinBowlerId` helpers, `FilingCaller.UserId` being a `Ulid?`, and `FilingActorFactory` names.
- That Npgsql's generator skips `xmin` in `CreateTable` (existing migrations list it, so it does), the literal `TaxYear.MinYear` and `MaxYear`, whether `is_scholarship` has `HasDefaultValue`, whether EF emits the drop and add pair for the changed check, and that EF projects the owned `Name` through the joins.
- `ConflictInjectingInterceptor`'s wiring, `RecordingBackgroundJobScheduler`'s dedupe API, the helper names in `TaxReportingSeed`, `SquadScoreFactory` and the `TournamentFactory` squads parameter, the `AuditClassificationInventoryTests` file format, and the exact Refit rendering of a `uint` DELETE parameter as `?version=`.
- Existing tests, Website pages and mocks that might assume `TaxFormValues.All` has one value: only `ContractValuesTests.cs:215` and `TaxFilingRequestRules.cs` read it; the Website hardcodes `Misc1099`.

## Removing the temporary Baker count

When registrations (check-ins) move to the website, the registration count becomes a Baker's entry count and these go, with the columns dropped in a migration:

- `tournaments.paid_entry_count`, `paid_entry_count_copied_at_utc`, their check constraint and mapping (`TournamentConfiguration`)
- `Tournament.PaidEntryCount`, `PaidEntryCountCopiedAtUtc`, `RecordPaidEntryCount` and the `TournamentErrors.PaidEntryCount*` and `NotFinished` errors
- `Legacy/Tournaments/Complete/SyncPaidEntryCount{Job,JobLogMessages,Endpoint}.cs`, the Baker enqueue in `CompleteTournamentSyncJob` and the map call in `LegacyEndpoints`
- The Baker branch of `TaxPayEntryCountReader`, `TaxPayCountGap.CountMissing`, `TaxPayEntrySource.SoftwareCheckIns` and their contract values
- `SyncPaidEntryCountTests`, `TournamentPaidEntryCountConfigurationTests` and the Baker cases in the job and reader tests

`grep -rl "TEMPORARY: remove when registrations"` finds every marked file.

## Phase 2: UI

Phase 2 adds the Pay page and NEC support on the 1099 Filing page. All code is in `src/Neba.Website.Server/Management/TaxReporting/`; nothing goes in `Neba.Website.Client`. Wording shown here is draft copy the product owner must approve. Phase 1 must exist first: the Refit methods, contracts, `TaxFormValues.Nec1099` and `Permissions.EnterTaxPay` do not exist until it is built.

### Decisions for Phase 2 (2026-12-17)

- **Default year.** With no `?year=`, Pay opens on the same year Filing would (January to April opens on the previous year). Supersedes the scoping line "current Eastern-time year" for the Pay page.
- **Default form.** The Filing page opens on 1099-MISC when `?form=` is absent. A select in the header, beside the year picker, switches form. The form is in the address (`?form=1099-nec`) and survives a year change.
- **Home.** Home gets separate NEC lines beside the MISC ones (up to four lines: two years, two forms), each linking with `form=`. Pay has no Home line.
- **Payee extras.** The payee table shows the NEC return status, a needs-correction note, a "Deceased" tag, and a below-threshold mark.
- **409 handling.** The page works out the warnings itself (`!IsFinal` or `HasMarkedAmounts`) and sends `AcknowledgeWarnings = false` when it sees none, `true` after the dialog. Any 409 reloads both reads and drops open editors. The page does not read the problem code, so no `ApiExecutor` change. Supersedes any test that expects the page to tell `WarningsNotAcknowledged` from other 409s.
- **Filing amount column.** Filing tables keep reading `TotalAmount`; for NEC the column header reads "Pay" (Phase 1 sets NEC `Total = Pay`). Stale and sent text for NEC uses `CurrentPay`.
- **No two-factor on Pay.** `Tax.EnterPay` is a plain policy, so Pay never uses `RecentCodeGate`. NEC Prepare, File, Discard and Mark corrected still use it (`Tax.File`).
- **Retry policy.** The two pay GETs are retried; `SetTaxPayAmount`, `RemoveTaxPayAmount` and `MarkTaxPayComplete` are sent once. No edit to `ApiServicesConfiguration` is needed (see reconciliation 3, which supersedes an earlier plan to classify them there).

### Pages and routes

- New page `Pay/TaxPayPage.razor`, `.razor.cs`, `.razor.css`: route `/management/tax/pay`, `?year=`. `<PageTitle>Pay - BowlNEBA</PageTitle>`. `@rendermode @(new InteractiveServerRenderMode(prerender: false))` as Earnings and Filing do. `@attribute [Authorize(Policy = TaxPayModule.Policy)]`. Built like `YearlyEarnings` (code-behind partial).
- Header: `ManagementPageHeader Title="Pay" HelpDocName="1099-pay"`. Description "Pay for work in 2026. Threshold $2,000.00." (or "No threshold set for 2026"). Actions: status pill (In progress / Complete), `TaxYearPicker`, Reload on failure. The add-payee section is inline on the page, not a floating button.
- `OnParametersSetAsync` returns early unless the current path equals `TaxPayModule.Route` (copy `IsAtThisPage()` from Earnings and Filing). The only navigation the page starts is the year picker.

### Portal registration

- New `Pay/TaxPayModule.cs`: `Route = "/management/tax/pay"`, `Policy = "Permission:Tax.ViewReadiness"`, `Module` named "Pay" in `ManagementGroups.TaxReporting`, icon "payments" (unverified in the loaded font), permission `Permissions.ViewTaxReadiness`, `Href(int? year)` that leaves out a null year. Model on `TaxEarningsModule`.
- Edit `Management/ManagementModuleCatalog.cs`: add `TaxPayModule.Module` between Earnings and 1099 Filing (workflow order).
- Write gating: the page asks `Authorization.AuthorizeAsync(user, Permissions.EnterTaxPay.PolicyName)` once into `_canEnter` and passes `CanEnter` down. A viewer sees data only: no add form, edit, remove, rate helper, starter list or Mark complete (no disabled buttons).
- Docs (their own commit, with the Phase 1 docs): help page `docs/help/1099-pay.md` (very detailed, staff use it once a year), NEC section in `docs/help/1099-filing.md` (Jan 31, 2027 is a Sunday, so the deadline rolls to Monday Feb 1), the module list in `docs/help/management-portal.md`, and the Pay page in the `Tax.ViewReadiness` policy row.

### Components (all new under `Pay/` unless noted; parameters only, `[Parameter, EditorRequired]`)

| File | Purpose |
|---|---|
| `TaxPayDisplay.cs` | Pure text and parsing, tested without bUnit. Reuses `TaxEarningsDisplay.Money/Number/Date/YearText/IsTaxYear`. Adds source label (`squadScores` "Squad scores", `softwareCheckIns` "Software check-ins (paid)"), gap label (`unfinished`, `noResults`, `countMissing`), `Entries(int?)` (null shows a dash), `Suggested(rate, total)` (half-up to cents), `TryParseAmount` (above 0, at most 9,999,999.99, whole cents), `ParseRate`, `ErrorText`, `ByLine(name, utc)` through `TaxFilingDisplay.EasternDate`. Unknown API values fall back to the raw string. |
| `TaxPayEntryCountPanel.razor` | Entry-count panel: Ended, Tournament, Entries (3 columns, so no `neba-data-table`). Type and source show in a small line under the tournament name. The list scrolls vertically (about 340 px high) with the heading row and the Total row fixed in view; it never scrolls sideways. A gap shows under the name. A "Count not final" notice above the table names each gap tournament. Total uses `"entry".ToQuantity(n, "N0", DisplayCulture.English)`. |
| `TaxPayRateHelper.razor` | One rate box (`@bind:get`, `@bind:set`, `@bind:event="oninput"`). Shows "Suggested total: rate x entries = $X". Never saved, never dirty. The page owns the rate; the add form and each row read it. Sits in its own box between the panel and the payee list. |
| `TaxPayRows.razor` | Payee table: Bowler, Amount, Status, Entered by, Entered, Actions (6 columns, `neba-data-table`). Edit in place: the Amount cell holds the input and Save/Cancel (columns 4+ hide on a phone). Status shows the count-changed mark, the NEC return pill, "Deceased" tag, "Below threshold: no 1099-NEC", and for `NeedsCorrection` a warn line "Filed amount differs. Correct it in TaxBandits" linking to `TaxFilingModule.Href(year, "1099-nec")`. Starter rows render here flagged "Not saved yet". Remove is a button per row. |
| `TaxPayAddPayee.razor` | Add-a-payee section: `BowlerPicker`, a chip for the chosen bowler with "Choose another", amount field with "Use suggested $X", note "Not on the list? Add the bowler in the Software first. They appear here after the Software's bowler sync." Uses `FormLabel TValue="string" Required="true"`. No `EditForm`. The picker excludes bowlers who already have an amount this year. |
| `TaxPayCompletion.razor` | Status line plus Mark pay complete (`BlockableButton`), only for `CanEnter`. Complete shows "Complete: by NAME on DATE. Changing an amount opens it again." and no button. Blocked reasons: "The entry count did not load.", "Save or cancel your open amounts first." (dirty), "Wait for the save to finish." |
| warning dialog | `ConfirmActionModal` with child content: "Count not final: N tournaments", "N amounts are marked (the count changed since they were entered)". Confirm reads "Mark complete anyway". |
| `Management/TaxReporting/BowlerPicker.razor` (shared) | Extracted from `TinBowlerSearch`: `NebaAutocomplete`, `ItemsAreFiltered`, 300 ms debounce, 3-letter minimum, cancelling CTS, `IBowlersApi.SearchBowlersAsync` through `ApiExecutor`. Parameters `Id`, `Label`, `ExcludeIds`, `OnPicked`. `GET /bowlers` already omits deceased bowlers. |
| `Filing/TaxFormPicker.razor` | A select modeled on `TaxYearPicker`. |

### Page behavior

- **Loads.** Three independent loads, each with its own CTS that drops a cancelled answer: years (`ListTaxYearsAsync`), pay (`GetTaxPayAsync`), entry count (`GetTaxPayEntryCountAsync`). Reuse `EarningsLoadState`. Each section has its own `DelayedSkeleton`, then an inline alert with Try again. One failure never blanks the page. The payee list keeps what it shows during a reload. Reload reloads pay and count together. An out-of-range year shows "There is no tax year N" with a link.
- **Dirty tracking.** `<DirtyFormGuard IsDirty="@IsDirty" />`; `IsDirty` is computed: the add form has a bowler or text, an open editor's text differs from the saved amount, or a starter row has typed text. The rate is never dirty. Clearing an editor's state after a save drops `IsDirty` before navigation. No `EditContext`.
- **Amount inputs.** `<input inputmode="decimal">` with `@bind:get/@bind:set/@bind:event="oninput"`. The handler stores text only (no key filtering, so no `.razor.js`). Validation on Save through `TryParseAmount`; one rule serves add, edit and starter rows.
- **Save.** Add sends `ExpectedVersion = null`; edit sends the row's `Version`. After success: a toast "Saved" (no name, no amount) and reload pay only. If `YearReopened`, note "Pay is open again. Mark it complete when you are done." Saving the same amount still sends the PUT; it clears the count-changed mark.
- **Remove.** `ConfirmActionModal` "Remove this amount?" then `RemoveTaxPayAmountAsync(year, bowlerId, version)`. If the row has a `ReturnStatus`, the dialog warns "A 1099-NEC was already sent for this bowler. Removing the amount will mark it for correction."
- **Mark complete.** As in the 409 decision above. Not blocked for zero payees.
- **Errors.** 422 and 404 show the API text; a permission refusal shows "You do not have permission to do this." (`ApiExecutor.PermissionRefusalKey`); anything else "It may or may not have gone through. Reload and check the list." A 409 on save or remove reloads both reads, drops editors and shows "This changed while you were working. The page was reloaded. Check it, then try again." The page never resends a save on its own. It never logs or toasts amounts or names.
- **Start from last year.** Shown only when `CanEnter`, the year has no amounts, and `year - 1 >= TaxYearBounds.MinYear`. It reads `GetTaxPayAsync(year - 1)` once when an empty year loads (see reconciliation 1), drops amounts, versions and `CanBeChosen == false` rows, and builds blank starter rows. Nothing is sent until the user types an amount above zero and saves (that save is an add). A saved bowler leaves the starter list; "Skip" removes a starter. Empty or failed last-year reads show a short inline note and never block the page. Starters live in page state only.

### Existing files to edit

- `Filing/TaxFilingModule.cs`: `Href(int? year, string? form = null)` leaves out the default form.
- `Filing/TaxFilingPage.razor.cs`: drop `const Form`; add `[SupplyParameterFromQuery(Name = "form")] string? Form` checked against `TaxFormValues.All`, default MISC. The load key becomes `(year, form)`; `ClearYear()` becomes `ClearKey()`; `ActAsync`'s guard compares the form too; every Prepare/File/Discard/Review call uses `_form`; `ChangeYear` keeps the form; `HeaderText` names the form. For NEC, skip `LoadReadinessAsync` (year readiness is MISC only) and use `_review.IsReady`; `NotReadyReason` gets "Pay is not marked complete."
- `Filing/TaxFilingPage.razor`: add `TaxFormPicker` to the header actions. For NEC, replace the readiness pill and panel with a pay-status pill ("Pay complete" / "Pay not complete"). When NEC is not ready, a note above the stages: "Pay for 2026 is not marked complete. Mark it complete before preparing or filing 1099-NEC returns." with a link `TaxPayModule.Href(year)`. The empty state for NEC reads "No pay at or over the threshold for 2026. See Pay." with the link.
- `Filing/PrepareSection`, `DraftsSection`, `FiledReturnsTable`: take a `Form` parameter; amount header reads "Pay" for NEC. `FilingDeadlines` needs no logic change (deadlines come from the API).
- `Filing/FileConfirmModal.razor`: the title names the form ("File 3 1099-NEC returns for 2026?").
- `Filing/TaxFilingDisplay.cs`: `FormName(form)`; `StaleReason` and `SentDetail` take the form and use `CurrentPay` for NEC ("Pay changed: now $X", "Correct in TaxBandits: pay changed to $X").
- `Filing/TaxFilingWaitingWork.cs`: replace the hardcoded `Misc1099` with both forms: up to four lines, each linking with `form=`.
- `TinMatching/TinBowlerSearch.razor`: becomes a thin wrapper over `BowlerPicker`; behavior unchanged.
- Optional: the tax record's back link keeps the form (`BowlerTaxRecord.razor(.cs)`, `TaxRecordBackLinkTests`).
- Rules checked: `neba-data-table` on both tables, Humanizer for plurals, Razor `@code` rules, `FormLabel` with `Required`, single-use CSS in each component's `.razor.css`.

### Tests

bUnit, all `[UnitTest]`, `[Component("Website.Management.TaxPay")]`, in `tests/Neba.Website.Tests/Management/TaxReporting/Pay/`. Refit answers come from `ApiResponses` (built on `StubApiResponse<T>`); mocks are strict; no seeds (shape only). Commit-sized groups:

1. `ApiServicesTaxReportingClientTests`: the five calls in `CallAsync`; retried vs sent-once lists as above; routes (a DELETE with `version` must hit `/tax-years/2026/pay/amounts/{id}?version=7`, which proves the unverified Refit `uint` rendering); the PUT carries `Pay.ExpectedVersion`; bearer header.
2. `TaxPayModuleTests` (route, policy, `Href` with and without a year, route ownership against Filing); edits to `ManagementModuleCatalogTests`, `ManagementSidebarTests`, `ManagementPortalPolicyTests`, `ManagementPortalLockTests`. A `Tax.EnterPay`-only holder does not get the module. (`ManagementSidebarTests` already has a fake module named "Pay"; it does not collide.)
3. `TaxPayDisplayTests`: labels, gap text, money, `Suggested` rounding, `TryParseAmount` edges (0, negative, three decimals, above max, empty, "1,234.50", "1e3"), fallbacks.
4. `TaxPayHost` (copy `TaxFilingHost`; clock January 10, 2027; `Tax.EnterPay` flag; bowler picker mock) with `TaxPayPageLoadTests` and `TaxPayEntryCountTests`: default year, out-of-range year (no API calls), each section failing alone, a slow count never blocks the list, 400/403/500 messages, year change, header status, empty state, "Count not final" names each tournament, null `Entries` shows a dash, Baker source label, not loading while at another address.
5. `TaxPayRateHelperTests`, `TaxPayAddPayeeTests`, `TaxPayEditRemoveTests`, `BowlerPickerTests` (3-letter minimum, debounce, `ExcludeIds`, error text): the rate sends nothing and is never dirty; add, edit (Escape and Cancel send nothing), remove with the row's version; 409 reloads and drops editors; 422 and 404 text; duplicate bowler stopped; deceased payee still editable and removable.
6. `TaxPayStartFromLastYearTests`, `TaxPayCompletionTests`, `TaxPayPermissionTests`, `TaxPayDirtyGuardTests`: starters drop amounts and deceased rows and send nothing; completion without warnings sends `false`, with warnings opens the dialog then sends `true`, blocked when the count did not load or the page is dirty, any 409 reloads; a viewer gets no write controls; dirty bookkeeping for add, edit, starter; the picker selection marks dirty. Link clicks, browser Back and refresh are proved only in Playwright.
7. Filing NEC: `TaxFilingHost` gets a form parameter (`Review(...)` and `SetupReviewAnswers` currently hardcode MISC, `2027-03-31` and the MISC `SendBy`); `TaxFilingPageTests`, `TaxFilingPageActionTests`, `TaxFilingPagePollingTests` and `TaxFilingDisplayTests` gain NEC cases (selector, only the NEC review is read, Pay column, blocked note with link and Prepare off, deadline `2027-02-01` shown as the API gives it, NEC calls carry `Nec1099` in the route, `CurrentPay` text, the confirm dialog names the form, the form change clears typed reasons). Every existing MISC test runs unchanged as the regression pin. `TaxFilingWaitingWorkTests` covers the four lines.

Factories: reuse the Phase 1 response factories; `FilingReviewResponseFactory.Create()` gains a form parameter (default MISC; an NEC variant sets `Form = Nec1099` and `IrsDeadline = 2027-02-01`; check what it sets today). Named states (completed year, marked amounts, Baker line with a missing count, deceased payee, payee with a sent return) are `with` helpers inside `TaxPayHost`.

Playwright (new routable page, query parameter, keyboard use):

- `tests/e2e/TaxPay.spec.ts` (`useMockLock('tax-pay')`, `gotoInteractive`, login `/__test/login?permissions=Tax.ViewReadiness,Tax.EnterPay`, no `signInToFile`): load from `?year=`; year picker; add a payee end to end and check the recorded body; edit in place and remove; start from last year stores nothing until saved; Mark complete with warnings (dialog open and close by button and backdrop, then Confirm); a viewer sees no write controls; the sidebar opens Pay and Home is unchanged; picker arrow keys and Enter; Escape cancels an edit; phone layout (`neba-data-table`, `reveal(...)`); rate helper sends no request.
- `tests/e2e/TaxPayErrors.spec.ts`: a 409 stale save shows the reload message; a 4xx on the count load fails the panel only. Failures use year-keyed mock data, never a 5xx.
- Navigation guard: one test (in `UnsavedChangesGuard.spec.ts` or `TaxPay.spec.ts`) with a typed amount: link click asks, Stay keeps the input, Leave goes, browser Back asks.
- NEC on Filing: a new `TaxFilingNec.spec.ts` (selector, Pay column, blocked note with a working link, the Feb 1, 2027 deadline, Prepare and File with `signInToFile`).
- Docs screenshot spec for the Pay help page (copy `tests/e2e/docs-screenshots/1099-filing.spec.ts`), with its own mock years.

Mock changes:

- New `tests/e2e/mock-api/mock-tax-pay.ts`, re-exported from `mock-api-server.ts` and called before `handleTaxReportingRequest`. Routes: the five pay routes. State is keyed by year and seeded lazily; each spec owns its years (`MOCK_PAY_YEAR`, `MOCK_PAY_FOLLOW_UP_YEAR`, `MOCK_PAY_WARNINGS_YEAR`, `MOCK_PAY_EMPTY_YEAR`, `MOCK_PAY_ERRORS_YEAR`). A numeric version per row; an old `expectedVersion` or `version` answers 409. A DELETE of a missing row answers 204. Complete with `acknowledgeWarnings = false` in a warning year answers 409; with the flag, 200. A change reopens a completed year (`yearReopened: true`). No recent-code check. Permission check: without `Tax.EnterPay` the writes answer plain 403. Every `required` property of the six pay response contracts must be in the mock or Playwright fails deterministically. Entry-count data covers a final year, an unfinished tournament, a no-results one, a Baker with no count and a Baker with a count (`softwareCheckIns`); total equals the sum of non-null entries. Reuse `mockTaxEarnerName(index)` for names; add a pay-test bowler to `MOCK_BOWLER_SEARCH_RESULTS` only if none fits (add, never change an entry). `MOCK_UPCOMING_TOURNAMENTS` stays empty. Add `'Tax.EnterPay'` to the permission lists in `mock-api-server.ts` that hold `Tax.File`.
- `mock-tax-filing.ts` hardcodes 1099-MISC (`FORM_ROUTE`, `form`, `sendBy`, `irsDeadline`). Widen `FORM_ROUTE` to `1099-(misc|nec)`; key state by `(form, year)`; NEC candidates and returns carry `pay` and `currentPay`; NEC `isReady` follows a per-year flag set directly (the two mocks stay independent); `/__mock/tax-filing/reset` and `/counts` take an optional `form` (default MISC) so existing specs stay unchanged. New years `MOCK_FILING_NEC_YEAR` and `MOCK_FILING_NEC_BLOCKED_YEAR`. NEC deadlines per year are fixed constants with a comment (weekend rolls to Monday). Update the file header comment.

### Phase 2 reconciliation (these override the code below; each says the commit that applies it)

The UI code and the test code were drafted apart. Where they disagree, this list wins. Commit numbers refer to the Commit plan.

1. **Last year is read when an empty year loads, not on click.** The UI draft shows "Last year N bowlers were paid." before the button is pressed. Tests in the start-from-last-year group that expect the read on click change to expect it on load of an empty year, once. Applies in the commit that adds start-from-last-year (page) and its tests.
2. **An edit saves the version from when its editor opened** (`_editVersions`), not the reloaded row's version, so a reload cannot let a save overwrite someone else's change. This sharpens "sends the row's Version" in the functional breakdown. Same commit as edit in place.
3. **No edit to `ApiServicesConfiguration`.** `ITaxReportingApi` already disables retries for unsafe HTTP methods, so the GETs are retried and the PUT and DELETE are sent once. The client test pins it (the DELETE is the first one on this client; if it fails, add the retry opt-out). Supersedes the "Retry policy" line in the Phase 2 decisions. Applies in the client-wiring commit.
4. **404 on a pay write shows fixed text.** `ApiExecutor` returns "The requested resource was not found." for every 404 before it reads the body, so the page shows "That bowler was not found." from `TaxPayDisplay.ErrorText`, not the API's text. Supersedes "422 and 404 show the API text". 422 still shows the API text.
5. **`TaxFilingDisplay.SentDetail` and `StaleReason` take the form.** The existing test `SentDetail_ShouldPreferCorrectionThenMail` uses `SentDetail` as a method group (`.Select(TaxFilingDisplay.SentDetail)`); the Filing NEC commit edits that test (use a lambda with the form). Use the UI draft's signatures; the test draft's guess differs.
6. **Factory names follow `<Type>Factory`.** `TaxPayResponseFactory` and `TaxPayEntryCountResponseFactory` (the Phase 1 names `GetTaxPay...` are replaced above). Public factories take the contract strings (`TaxPayEntrySourceValues`, `TaxPayCountGapValues`), never the internal SmartEnums.
7. **Copy not in the mockup needs product-owner approval before merge:** the gap label for a finished tournament with no scores ("No results yet" in the UI draft; the test draft guessed "No results recorded"; the tests must read the value from `TaxPayDisplay`, not repeat the literal), the last-year notes, the toast texts, the validation texts, "Wait for the entry count to load." The list is in the UI code notes.
8. **Escape cancels an edit through `@onkeydown`.** It filters nothing and moves no focus, so it stays a C# handler. If review says the per-keystroke rule covers it, move it to a `.razor.js` module and drop the bUnit Escape test (the Playwright one stays).
9. **The e2e mock cannot check `Tax.EnterPay`.** `/__test/login` sets no bearer token, so the website's own policy hides the controls; the mock answers a plain 403 only through its control endpoint or a token that lacks the permission. Browser-side request spying cannot see API calls (Blazor Server calls the API from the server), so the mock keeps a write counter (`GET /__mock/tax-pay/writes?year=`) that specs read.
10. **Three existing e2e assertions break when Pay joins the sidebar** (`ManagementPortal.spec.ts` two lists, `TaxFiling.spec.ts` one list). The commit that registers the module fixes them (edits are in the Test code, "e2e sidebar assertions").
11. **`TaxYearBounds.MinYear` is 2000**: the start-from-last-year boundary test uses `?year=2000`.

### UI code: new Pay files under `src/Neba.Website.Server/Management/TaxReporting/Pay/`

#### `TaxPayModule.cs`
```csharp
using System.Globalization;

using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.TaxReporting.Pay;

internal static class TaxPayModule
{
    public const string Route = "/management/tax/pay";

    public const string Policy = "Permission:Tax.ViewReadiness";

    public static readonly ManagementModule Module = new()
    {
        Name = "Pay",
        Group = ManagementGroups.TaxReporting,
        Route = Route,
        Icon = "payments",
        Permission = Permissions.ViewTaxReadiness,
    };

    /// <summary>The page's address. A null year means the page's own default.</summary>
    public static string Href(int? year)
        => year is { } value ? Route + "?year=" + value.ToString(CultureInfo.InvariantCulture) : Route;
}
```

#### `AmountChange.cs`
```csharp
namespace Neba.Website.Server.Management.TaxReporting.Pay;

/// <summary>Text typed into one bowler's amount box (an open editor or a starter row).</summary>
public sealed record AmountChange(string BowlerId, string Text);

/// <summary>A bowler paid last year, offered as a blank row. Never carries an amount.</summary>
public sealed record TaxPayStarter(string BowlerId, string Name);
```

#### `TaxPayDisplay.cs`
```csharp
using System.Globalization;

using ErrorOr;

using Humanizer;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Pay;

/// <summary>Text and parsing for the Pay page. Unknown API values fall back to the raw string.</summary>
internal static class TaxPayDisplay
{
    public const decimal MaxAmount = 9_999_999.99m;

    public const string ChangedText = "This changed while you were working. The page was reloaded. Check it, then try again.";
    public const string NotSavedText = "It may or may not have gone through. Reload and check the list.";
    public const string NoPermissionText = "You do not have permission to do this.";

    private const NumberStyles AmountStyles = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite
        | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands;

    /// <summary>"Pay for work in 2026. Threshold $2,000.00." The threshold clause waits for the pay answer.</summary>
    public static string HeaderText(int year, TaxPayResponse? pay)
    {
        var start = "Pay for work in " + TaxEarningsDisplay.YearText(year) + ".";

        return pay switch
        {
            null => start,
            { Threshold: { } threshold } => start + " Threshold " + TaxEarningsDisplay.Money(threshold) + ".",
            _ => start + " No threshold set for " + TaxEarningsDisplay.YearText(year) + ".",
        };
    }

    public static string StatusLabel(bool isComplete) => isComplete ? "Complete" : "In progress";

    public static string StatusPillClass(bool isComplete) => isComplete ? "mgmt-pill-good" : "mgmt-pill-warn";

    public static string SourceLabel(string source)
        => source switch
        {
            TaxPayEntrySourceValues.SquadScores => "Squad scores",
            TaxPayEntrySourceValues.SoftwareCheckIns => "Software check-ins (paid)",
            _ => source,
        };

    /// <summary>Under a tournament's name in the count list.</summary>
    public static string GapLabel(string gap)
        => gap switch
        {
            TaxPayCountGapValues.Unfinished => "Not finished yet",
            TaxPayCountGapValues.NoResults => "No results yet",
            TaxPayCountGapValues.CountMissing => "Entry count missing",
            _ => gap,
        };

    /// <summary>The same text in the middle of the "Count not final" sentence.</summary>
    public static string GapNotice(string gap)
        => gap switch
        {
            TaxPayCountGapValues.Unfinished => "not finished yet",
            TaxPayCountGapValues.NoResults => "no results yet",
            TaxPayCountGapValues.CountMissing => "entry count missing",
            _ => gap,
        };

    public static string EndDate(DateOnly date) => date.ToString("MMM d", DisplayCulture.English);

    /// <summary>A dash for a Baker with no stored count.</summary>
    public static string Entries(int? entries) => entries is { } value ? TaxEarningsDisplay.Number(value) : "-";

    /// <summary>"1 entry", "1,236 entries".</summary>
    public static string EntryCount(int count) => "entry".ToQuantity(count, "N0", DisplayCulture.English);

    /// <summary>"Jan 9, 2:14 PM" in Eastern time; the year only when it is not the current one.</summary>
    public static string Stamp(DateTimeOffset utc, DateTimeOffset now)
    {
        var local = TaxFilingDisplay.EasternDateTime(utc);
        var format = local.Year == TaxFilingDisplay.EasternDateTime(now).Year ? "MMM d, h:mm tt" : "MMM d, yyyy, h:mm tt";

        return local.ToString(format, DisplayCulture.English);
    }

    /// <summary>"by Dana Reyes on Jan 10, 9:41 AM".</summary>
    public static string ByLine(string name, DateTimeOffset utc, DateTimeOffset now) => "by " + name + " on " + Stamp(utc, now);

    /// <summary>What goes in an amount box for a saved amount: "4800.00".</summary>
    public static string AmountText(decimal amount) => amount.ToString("F2", CultureInfo.InvariantCulture);

    /// <summary>The rate as typed, or null when it is empty, not a number, or not above zero.</summary>
    public static decimal? ParseRate(string? text)
        => decimal.TryParse(text, AmountStyles, CultureInfo.InvariantCulture, out var value) && value > 0m ? value : null;

    /// <summary>Rate x entries, half up to the cent.</summary>
    public static decimal Suggested(decimal rate, int entries)
        => decimal.Round(rate * entries, 2, MidpointRounding.AwayFromZero);

    /// <summary>One rule for add, edit and starter rows: above 0, at most 9,999,999.99, whole cents.</summary>
    public static bool TryParseAmount(string? text, out decimal amount, out string? problem)
    {
        amount = 0m;

        if (!decimal.TryParse(text, AmountStyles, CultureInfo.InvariantCulture, out var value) || value <= 0m)
        {
            problem = "Enter an amount above $0.00.";
            return false;
        }

        if (value > MaxAmount)
        {
            problem = "The most you can enter is " + TaxEarningsDisplay.Money(MaxAmount) + ".";
            return false;
        }

        if (decimal.Round(value, 2) != value)
        {
            problem = "Use whole cents, like 25.00.";
            return false;
        }

        amount = value;
        problem = null;
        return true;
    }

    /// <summary>Same meaning as the API's "sent": filed or accepted.</summary>
    public static bool IsSent(string? returnStatus)
        => returnStatus is TaxReturnStatusValues.Filed or TaxReturnStatusValues.Accepted;

    public static string CountChangedText(int enteredWith, int? now)
        => now is { } total
            ? "Entered with " + EntryCount(enteredWith) + "; now " + TaxEarningsDisplay.Number(total) + ". Save again to confirm."
            : "Entered with " + EntryCount(enteredWith) + ". Save again to confirm.";

    public static string BelowThresholdText(decimal threshold) => "Below " + TaxEarningsDisplay.Money(threshold) + ": no 1099-NEC";

    /// <summary>
    /// Text for a failed write. A 409 never gets here: the page reloads and shows <see cref="ChangedText"/>.
    /// </summary>
    public static string ErrorText(Error error)
        => error.Type switch
        {
            ErrorType.Validation => error.Description,
            ErrorType.NotFound => "That bowler was not found.",
            _ when error.IsPermissionRefusal => NoPermissionText,
            _ when error.IsTooManyRequests => error.Description,
            _ => NotSavedText,
        };
}
```
`TaxFilingDisplay.EasternDateTime` is new; see section 3.

#### `TaxPayPage.razor`
```razor
@page "/management/tax/pay"
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.TaxReporting
@using Neba.Website.Server.Management.TaxReporting.Earnings
@using Neba.Website.Server.Management.TaxReporting.Pay
@attribute [Authorize(Policy = TaxPayModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Pay - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Pay" Description="@HeaderText" HelpDocName="1099-pay">
    <Actions>
        @if (_year is { } year)
        {
            if (_yearsState == EarningsLoadState.Failed)
            {
                <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadYearsAsync">Reload years</button>
            }
            if (_payState == EarningsLoadState.Failed || _countState == EarningsLoadState.Failed)
            {
                <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="ReloadAsync">Reload</button>
            }
            if (_pay is { } status)
            {
                <span class="mgmt-pill @TaxPayDisplay.StatusPillClass(status.IsComplete)">
                    <span class="sr-only">Pay: </span>@TaxPayDisplay.StatusLabel(status.IsComplete)
                </span>
            }
            <TaxYearPicker Years="@_years" Selected="@year" OnChange="ChangeYear" />
        }
    </Actions>
</ManagementPageHeader>

<div class="tp">
    @if (_outOfRangeYear is { } missing)
    {
        <div class="mgmt-sheet mgmt-state" role="status">
            <p>There is no tax year @missing.</p>
            <a class="neba-btn neba-btn-secondary" href="@TaxPayModule.Href(null)">Go to the current year</a>
        </div>
    }
    else if (_year is { } year)
    {
        <div class="tp-cols">
            <div class="tp-main">
                @if (_pay is null && _payState == EarningsLoadState.Failed)
                {
                    <section class="mgmt-sheet mgmt-state" role="alert">
                        <h2>The pay page did not load</h2>
                        <p>Nothing was changed. Try again.</p>
                        <button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadPayAsync">Try again</button>
                    </section>
                }
                else if (_pay is not { } pay)
                {
                    <DelayedSkeleton IsLoading="@true" Label="Loading pay">
                        <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="6" /></div></Skeleton>
                        <ChildContent></ChildContent>
                    </DelayedSkeleton>
                }
                else
                {
                    <TaxPayRows Year="@year" Amounts="@pay.Amounts" Starters="@_starters" Threshold="@pay.Threshold"
                                TotalEntries="@_count?.TotalEntries" CanEnter="@_canEnter" IsBusy="@_isSaving"
                                Suggested="@Suggested" Now="@Now"
                                EditTexts="@_editTexts" EditErrors="@_editErrors"
                                StarterTexts="@_starterTexts" StarterErrors="@_starterErrors"
                                OnEdit="StartEdit" OnEditText="SetEditText" OnUseSuggestedEdit="UseSuggestedForEdit"
                                OnSaveEdit="SaveEditAsync" OnCancelEdit="CancelEdit" OnRemove="AskRemove"
                                OnStarterText="SetStarterText" OnUseSuggestedStarter="UseSuggestedForStarter"
                                OnSaveStarter="SaveStarterAsync" OnSkipStarter="SkipStarter">
                        <Notes>
                            @if (_notice is not null)
                            {
                                <div class="mgmt-note mgmt-note-bad tp-note" role="alert"><span>@_notice</span></div>
                            }
                            @if (_flash is not null)
                            {
                                <div class="mgmt-note tp-note-good tp-note" role="status"><span>@_flash</span></div>
                            }
                            @if (_payState == EarningsLoadState.Failed)
                            {
                                <div class="mgmt-note mgmt-note-warn tp-note" role="alert">
                                    <span>The list could not be reloaded and may be old.</span>
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadPayAsync">Reload</button>
                                </div>
                            }
                        </Notes>
                        <Offer>
                            @if (_canEnter && year - 1 >= TaxYearBounds.MinYear)
                            {
                                if (_lastYearState == LastYearState.Failed)
                                {
                                    <p class="mgmt-muted mgmt-small">Last year's list could not be loaded.</p>
                                    <p><button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadLastYearAsync">Try again</button></p>
                                }
                                else if (_lastYearState == LastYearState.Loaded && _lastYear.Count > 0)
                                {
                                    <p class="mgmt-muted mgmt-small">@LastYearText</p>
                                    <p><button type="button" class="neba-btn neba-btn-secondary" @onclick="StartFromLastYear">Start from last year</button></p>
                                }
                            }
                        </Offer>
                    </TaxPayRows>

                    @if (_canEnter)
                    {
                        <TaxPayAddPayee ExcludeIds="@ExcludedIds" Bowler="@_addBowler" Text="@_addText" Error="@_addError"
                                        Suggested="@Suggested" IsBusy="@_isSaving"
                                        OnPicked="PickBowler" OnClearBowler="ClearBowler" OnText="SetAddText"
                                        OnUseSuggested="UseSuggestedForAdd" OnAdd="AddAsync" />

                        <section class="mgmt-sheet" aria-label="Mark pay complete">
                            <TaxPayCompletion IsComplete="@pay.IsComplete" CompletedByName="@pay.CompletedByName"
                                              CompletedAtUtc="@pay.CompletedAtUtc" Now="@Now" HasWarnings="@HasWarnings"
                                              BlockedReason="@CompleteBlockedReason" IsBusy="@_isSaving" OnComplete="MarkCompleteAsync" />
                        </section>
                    }
                }
            </div>

            <div class="tp-side">
                @if (_canEnter && _count is { TotalEntries: > 0 } counted)
                {
                    <TaxPayRateHelper Rate="@_rate" TotalEntries="@counted.TotalEntries" OnRate="SetRate" />
                }
                <TaxPayEntryCountPanel Year="@year" State="@_countState" Count="@_count" OnRetry="LoadCountAsync" />
            </div>
        </div>
    }
</div>

<TaxPayCompleteWarning IsOpen="@_warningOpen" Gaps="@Gaps" MarkedCount="@MarkedCount" IsBusy="@_isSaving"
                       OnConfirm="ConfirmWarningAsync" OnCancel="@(() => _warningOpen = false)" />

<ConfirmActionModal IsOpen="@(_removing is not null)" Title="Remove this amount?"
                    Message="@RemoveMessage" ConfirmLabel="Remove amount" BusyLabel="Removing..."
                    OnConfirm="RemoveAsync" OnCancel="@(() => _removing = null)" />

<DirtyFormGuard IsDirty="@IsDirty" />
```
`LastYearState` is a private nested enum of the code-behind class. Razor markup is part of the same partial class, so it resolves.

#### `TaxPayPage.razor.cs`
```csharp
using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Humanizer;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.Bowlers.SearchBowlers;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;
using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Pay;

/// <summary>Tax Reporting &gt; Pay: what NEBA paid each person for work in a year, and the year's entry count.</summary>
public sealed partial class TaxPayPage : ComponentBase, IDisposable
{
    private const string ApiName = "TaxReporting";

    private enum LastYearState { Idle, Loading, Loaded, Failed }

    // Each load owns its token: a newer load cancels the older, and a cancelled answer is dropped.
    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _payWork;
    private CancellationTokenSource? _countWork;
    private CancellationTokenSource? _lastYearWork;
    private bool _isDisposed;

    private int? _year;
    private int? _outOfRangeYear;
    private bool _canEnter;

    private IReadOnlyCollection<TaxYearResponse>? _years;
    private EarningsLoadState _yearsState = EarningsLoadState.Loading;
    private TaxPayResponse? _pay;
    private EarningsLoadState _payState = EarningsLoadState.Loading;
    private TaxPayEntryCountResponse? _count;
    private EarningsLoadState _countState = EarningsLoadState.Loading;

    // Never saved, never dirty.
    private string _rate = string.Empty;

    private BowlerSearchResponse? _addBowler;
    private string _addText = string.Empty;
    private string? _addError;

    // Open editors by bowler id: the text, and the version the row had when the editor opened.
    private readonly Dictionary<string, string> _editTexts = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, uint> _editVersions = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _editErrors = [with(StringComparer.Ordinal)];

    // Last year's payees as blank rows. Page state only; nothing is stored until an amount is saved.
    private List<TaxPayStarter> _starters = [];
    private readonly Dictionary<string, string> _starterTexts = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _starterErrors = [with(StringComparer.Ordinal)];
    private LastYearState _lastYearState = LastYearState.Idle;
    private int? _lastYearFor;
    private int _lastYearPaid;
    private IReadOnlyList<TaxPayStarter> _lastYear = [];

    private bool _isSaving;
    private string? _notice;
    private string? _flash;
    private bool _warningOpen;
    private TaxPayAmountResponse? _removing;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ITaxReportingApi TaxReportingApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The tax year; absent means the Filing page's default (January to April opens on the year just ended).</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    private DateTimeOffset Now => TimeProvider.GetUtcNow();

    private string? HeaderText
        => _outOfRangeYear is null && _year is { } year ? TaxPayDisplay.HeaderText(year, _pay) : null;

    private IReadOnlyCollection<string> ExcludedIds
        => _pay is null ? [] : [.. _pay.Amounts.Select(row => row.BowlerId)];

    private decimal? Suggested
        => _canEnter && TaxPayDisplay.ParseRate(_rate) is { } rate && _count is { TotalEntries: > 0 } counted
            ? TaxPayDisplay.Suggested(rate, counted.TotalEntries)
            : null;

    private IReadOnlyList<TaxPayTournamentEntryResponse> Gaps
        => _count is null ? [] : [.. _count.Tournaments.Where(entry => entry.Gap is not null)];

    private int MarkedCount => _pay?.Amounts.Count(row => row.IsCountChanged) ?? 0;

    private bool HasWarnings => _count is { IsFinal: false } || _pay is { HasMarkedAmounts: true };

    private bool HasOpenInput
        => _editTexts.Count > 0 || IsDirty;

    // The rate is never dirty. An editor is dirty only when its text differs from the saved amount.
    private bool IsDirty
        => _addBowler is not null
            || !string.IsNullOrWhiteSpace(_addText)
            || _starterTexts.Values.Any(text => !string.IsNullOrWhiteSpace(text))
            || _editTexts.Any(pair => EditChanged(pair.Key, pair.Value));

    private string? CompleteBlockedReason
    {
        get
        {
            if (_count is null)
            {
                return _countState == EarningsLoadState.Failed ? "The entry count did not load." : "Wait for the entry count to load.";
            }

            if (HasOpenInput)
            {
                return "Save or cancel your open amounts first.";
            }

            return _isSaving ? "Wait for the save to finish." : null;
        }
    }

    private string RemoveMessage
        => _removing is null
            ? string.Empty
            : TaxPayDisplay.IsSent(_removing.ReturnStatus)
                ? "A 1099-NEC was already sent for this bowler. Removing the amount will mark it for correction."
                : "The bowler will not get a 1099-NEC for this year unless you add an amount again.";

    private string LastYearText
        => "Last year " + "bowler".ToQuantity(_lastYearPaid, "N0", DisplayCulture.English)
            + (_lastYearPaid == 1 ? " was" : " were") + " paid.";

    private bool EditChanged(string bowlerId, string text)
        => _pay?.Amounts.FirstOrDefault(row => string.Equals(row.BowlerId, bowlerId, StringComparison.Ordinal)) is not { } saved
            || !string.Equals(text.Trim(), TaxPayDisplay.AmountText(saved.Amount), StringComparison.Ordinal);

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks",
        Justification = "Blazor supplies this task for the component to await.")]
    protected override async Task OnInitializedAsync()
    {
        var state = await AuthenticationState;
        _canEnter = (await Authorization.AuthorizeAsync(state.User, Permissions.EnterTaxPay.PolicyName)).Succeeded;
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        // On the way to another portal page, this one still hears the new address, with no parameters in it.
        if (!IsAtThisPage())
        {
            return Task.CompletedTask;
        }

        var year = Year ?? TaxFilingDisplay.DefaultYear(TimeProvider.GetUtcNow());

        if (!TaxEarningsDisplay.IsTaxYear(year))
        {
            ClearYear();
            _outOfRangeYear = year;
            return Task.CompletedTask;
        }

        _outOfRangeYear = null;

        if (year == _year)
        {
            return Task.CompletedTask;
        }

        ClearYear();
        _year = year;

        List<Task> work = [LoadPayAsync(), LoadCountAsync()];

        if (_years is null)
        {
            work.Add(LoadYearsAsync());
        }

        // Each load renders when it answers, so a slow count never holds up the list.
        return Task.WhenAll(work);
    }

    private bool IsAtThisPage()
        => string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, TaxPayModule.Route, StringComparison.OrdinalIgnoreCase);

    // The only navigation the page starts: the year picker.
    private void ChangeYear(int year) => Navigation.NavigateTo(TaxPayModule.Href(year));

    private Task ReloadAsync() => Task.WhenAll(LoadPayAsync(), LoadCountAsync());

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

    // A reload keeps what is shown until the answer arrives.
    private async Task LoadPayAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _payWork);

        if (_pay is null)
        {
            _payState = EarningsLoadState.Loading;
        }

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxPay", ct => TaxReportingApi.GetTaxPayAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _payState = EarningsLoadState.Failed;
            ShowChanges();
            return;
        }

        _pay = result.Value;
        _payState = EarningsLoadState.Loaded;
        PruneStarters();
        ShowChanges();

        await LoadLastYearIfNeededAsync();
    }

    private async Task LoadCountAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _countWork);

        if (_count is null)
        {
            _countState = EarningsLoadState.Loading;
        }

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxPayEntryCount", ct => TaxReportingApi.GetTaxPayEntryCountAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _countState = EarningsLoadState.Failed;
            ShowChanges();
            return;
        }

        _count = result.Value;
        _countState = EarningsLoadState.Loaded;
        ShowChanges();
    }

    // Read once for an empty year, so the page can say how many bowlers were paid before anyone presses Start.
    private async Task LoadLastYearIfNeededAsync()
    {
        if (!_canEnter || _year is not { } year || _pay is not { Amounts.Count: 0 }
            || _lastYearFor == year || year - 1 < TaxYearBounds.MinYear)
        {
            return;
        }

        await LoadLastYearAsync();
    }

    private async Task LoadLastYearAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _lastYearWork);
        _lastYearFor = year;
        _lastYearState = LastYearState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxPay", ct => TaxReportingApi.GetTaxPayAsync(year - 1, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _lastYearState = LastYearState.Failed;
            ShowChanges();
            return;
        }

        // Keeps ids and names only: no amount and no version leave this method.
        _lastYearPaid = result.Value.Amounts.Count;
        _lastYear =
        [
            .. result.Value.Amounts
                .Where(row => row.CanBeChosen)
                .OrderBy(row => row.BowlerName, StringComparer.OrdinalIgnoreCase)
                .Select(row => new TaxPayStarter(row.BowlerId, row.BowlerName)),
        ];
        _lastYearState = LastYearState.Loaded;
        ShowChanges();
    }

    private void StartFromLastYear()
    {
        if (!_canEnter || _pay is null)
        {
            return;
        }

        var have = _pay.Amounts.Select(row => row.BowlerId).ToHashSet(StringComparer.Ordinal);
        _starters = [.. _lastYear.Where(starter => !have.Contains(starter.BowlerId))];
        _starterTexts.Clear();
        _starterErrors.Clear();
    }

    // A bowler who now has an amount is no longer a starter.
    private void PruneStarters()
    {
        if (_pay is null || _starters.Count == 0)
        {
            return;
        }

        var have = _pay.Amounts.Select(row => row.BowlerId).ToHashSet(StringComparer.Ordinal);

        foreach (var gone in _starters.Where(starter => have.Contains(starter.BowlerId)).ToList())
        {
            _starters.Remove(gone);
            _starterTexts.Remove(gone.BowlerId);
            _starterErrors.Remove(gone.BowlerId);
        }
    }

    private void SetRate(string text) => _rate = text;

    // Add form.
    private void PickBowler(BowlerSearchResponse bowler) => _addBowler = bowler;

    private void ClearBowler() => _addBowler = null;

    private void SetAddText(string text)
    {
        _addText = text;
        _addError = null;
    }

    private void UseSuggestedForAdd()
    {
        if (Suggested is { } amount)
        {
            SetAddText(TaxPayDisplay.AmountText(amount));
        }
    }

    private Task AddAsync()
    {
        if (_addBowler is not { } bowler || _isSaving || !_canEnter)
        {
            return Task.CompletedTask;
        }

        if (!TaxPayDisplay.TryParseAmount(_addText, out var amount, out var problem))
        {
            _addError = problem;
            return Task.CompletedTask;
        }

        _addError = null;

        // An add sends no version.
        return SaveAmountAsync(bowler.BowlerId, amount, null, () =>
        {
            _addBowler = null;
            _addText = string.Empty;
        });
    }

    // Edit in place.
    private void StartEdit(TaxPayAmountResponse row)
    {
        if (!_canEnter || _isSaving)
        {
            return;
        }

        _editTexts[row.BowlerId] = TaxPayDisplay.AmountText(row.Amount);
        _editVersions[row.BowlerId] = row.Version;
        _editErrors.Remove(row.BowlerId);
    }

    private void SetEditText(AmountChange change)
    {
        _editTexts[change.BowlerId] = change.Text;
        _editErrors.Remove(change.BowlerId);
    }

    private void UseSuggestedForEdit(string bowlerId)
    {
        if (Suggested is { } amount && _editTexts.ContainsKey(bowlerId))
        {
            SetEditText(new AmountChange(bowlerId, TaxPayDisplay.AmountText(amount)));
        }
    }

    private void CancelEdit(string bowlerId) => DropEditor(bowlerId);

    private void DropEditor(string bowlerId)
    {
        _editTexts.Remove(bowlerId);
        _editVersions.Remove(bowlerId);
        _editErrors.Remove(bowlerId);
    }

    private Task SaveEditAsync(TaxPayAmountResponse row)
    {
        if (_isSaving || !_editTexts.TryGetValue(row.BowlerId, out var text)
            || !_editVersions.TryGetValue(row.BowlerId, out var version))
        {
            return Task.CompletedTask;
        }

        if (!TaxPayDisplay.TryParseAmount(text, out var amount, out var problem))
        {
            _editErrors[row.BowlerId] = problem ?? string.Empty;
            return Task.CompletedTask;
        }

        _editErrors.Remove(row.BowlerId);

        // The version the row had when the editor opened, so another person's change in between is a 409.
        return SaveAmountAsync(row.BowlerId, amount, version, () => DropEditor(row.BowlerId));
    }

    // Starter rows.
    private void SetStarterText(AmountChange change)
    {
        _starterTexts[change.BowlerId] = change.Text;
        _starterErrors.Remove(change.BowlerId);
    }

    private void UseSuggestedForStarter(string bowlerId)
    {
        if (Suggested is { } amount)
        {
            SetStarterText(new AmountChange(bowlerId, TaxPayDisplay.AmountText(amount)));
        }
    }

    private void SkipStarter(string bowlerId)
    {
        _starters.RemoveAll(starter => string.Equals(starter.BowlerId, bowlerId, StringComparison.Ordinal));
        _starterTexts.Remove(bowlerId);
        _starterErrors.Remove(bowlerId);
    }

    private Task SaveStarterAsync(TaxPayStarter starter)
    {
        if (_isSaving)
        {
            return Task.CompletedTask;
        }

        _starterTexts.TryGetValue(starter.BowlerId, out var text);

        if (!TaxPayDisplay.TryParseAmount(text, out var amount, out var problem))
        {
            _starterErrors[starter.BowlerId] = problem ?? string.Empty;
            return Task.CompletedTask;
        }

        // A starter becomes a payee only now, so this save is an add.
        return SaveAmountAsync(starter.BowlerId, amount, null, () => SkipStarter(starter.BowlerId));
    }

    private Task SaveAmountAsync(string bowlerId, decimal amount, uint? version, Action onSaved)
    {
        if (_year is not { } year)
        {
            return Task.CompletedTask;
        }

        var request = new SetTaxPayAmountRequest
        {
            Year = year,
            BowlerId = bowlerId,
            Pay = new SetTaxPayAmountInput { Amount = amount, ExpectedVersion = version },
        };

        return WriteAsync(
            ct => Executor.ExecuteAsync(
                ApiName, "SetTaxPayAmount", c => TaxReportingApi.SetTaxPayAmountAsync(year, bowlerId, request, c), ct),
            saved =>
            {
                onSaved();

                // No name, no amount.
                Toasts.Show("Saved", "The amount was saved.", NotifySeverity.Success);

                if (saved.YearReopened)
                {
                    _flash = "Pay is open again. Mark it complete when you are done.";
                }

                return LoadPayAsync();
            });
    }

    // Remove.
    private void AskRemove(TaxPayAmountResponse row)
    {
        if (_canEnter && !_isSaving)
        {
            _removing = row;
        }
    }

    private Task RemoveAsync()
    {
        // Closed first. The version is the one the row had when Remove was pressed.
        var row = _removing;
        _removing = null;

        if (row is null || _year is not { } year)
        {
            return Task.CompletedTask;
        }

        return WriteAsync(
            ct => Executor.ExecuteAsync(
                ApiName, "RemoveTaxPayAmount",
                c => TaxReportingApi.RemoveTaxPayAmountAsync(year, row.BowlerId, row.Version, c), ct),
            _ =>
            {
                DropEditor(row.BowlerId);
                Toasts.Show("Removed", "The amount was removed.", NotifySeverity.Success);
                return LoadPayAsync();
            });
    }

    // Mark complete. The page works out the warnings itself: it sends false when it sees none, true after the dialog.
    private Task MarkCompleteAsync()
    {
        if (_isSaving || _pay is null || CompleteBlockedReason is not null)
        {
            return Task.CompletedTask;
        }

        if (HasWarnings)
        {
            _warningOpen = true;
            return Task.CompletedTask;
        }

        return SendCompleteAsync(acknowledgeWarnings: false);
    }

    private Task ConfirmWarningAsync()
    {
        _warningOpen = false;
        return SendCompleteAsync(acknowledgeWarnings: true);
    }

    private Task SendCompleteAsync(bool acknowledgeWarnings)
    {
        if (_year is not { } year)
        {
            return Task.CompletedTask;
        }

        var request = new MarkTaxPayCompleteRequest
        {
            Year = year,
            Completion = new MarkTaxPayCompleteInput { AcknowledgeWarnings = acknowledgeWarnings },
        };

        return WriteAsync(
            ct => Executor.ExecuteAsync(
                ApiName, "MarkTaxPayComplete", c => TaxReportingApi.MarkTaxPayCompleteAsync(year, request, c), ct),
            _ =>
            {
                Toasts.Show("Pay complete", "Pay for " + TaxEarningsDisplay.YearText(year) + " is marked complete.", NotifySeverity.Success);
                return LoadPayAsync();
            });
    }

    // One write at a time. The page never resends a failed write on its own.
    private async Task WriteAsync<T>(Func<CancellationToken, Task<ErrorOr<T>>> send, Func<T, Task> onDone)
    {
        if (_isSaving || !_canEnter)
        {
            return;
        }

        _isSaving = true;
        _notice = null;
        _flash = null;
        var year = _year;

        // Not cancelled: the API may already have saved when the person leaves.
        var result = await send(CancellationToken.None);

        if (_isDisposed || _year != year)
        {
            return;
        }

        _isSaving = false;

        if (!result.IsError)
        {
            await onDone(result.Value);
            return;
        }

        // Any 409 (changed, already there, warnings, a race) reloads both reads and drops open editors.
        if (result.FirstError.Type == ErrorType.Conflict)
        {
            await ReloadAfterConflictAsync();
            return;
        }

        _notice = TaxPayDisplay.ErrorText(result.FirstError);
    }

    private async Task ReloadAfterConflictAsync()
    {
        ClearEditors();
        _warningOpen = false;

        await Task.WhenAll(LoadPayAsync(), LoadCountAsync());

        _notice = TaxPayDisplay.ChangedText;
    }

    private void ClearEditors()
    {
        _addBowler = null;
        _addText = string.Empty;
        _addError = null;
        _editTexts.Clear();
        _editVersions.Clear();
        _editErrors.Clear();
    }

    private void ClearYear()
    {
        Stop(ref _payWork);
        Stop(ref _countWork);
        Stop(ref _lastYearWork);
        _year = null;
        _pay = null;
        _payState = EarningsLoadState.Loading;
        _count = null;
        _countState = EarningsLoadState.Loading;
        _lastYearFor = null;
        _lastYear = [];
        _lastYearPaid = 0;
        _lastYearState = LastYearState.Idle;
        _starters = [];
        _starterTexts.Clear();
        _starterErrors.Clear();
        ClearEditors();
        _rate = string.Empty;
        _notice = null;
        _flash = null;
        _removing = null;
        _warningOpen = false;
        _isSaving = false;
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

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        Stop(ref _yearsWork);
        Stop(ref _payWork);
        Stop(ref _countWork);
        Stop(ref _lastYearWork);
    }
}
```

#### `TaxPayPage.razor.css`
```css
.tp-cols { display: grid; grid-template-columns: minmax(0, 1fr) 380px; gap: 1rem; align-items: start; }
.tp-main, .tp-side { display: grid; gap: 1rem; min-width: 0; }
.tp-side { position: sticky; top: 0.75rem; }
.tp-note-good { border-color: #a9d8b8; border-left-color: #15803d; background: #f1faf4; color: #1f2937; }
.tp-note { margin: 0.875rem 1.125rem 0; }

@media (max-width: 1100px) {
    .tp-cols { grid-template-columns: minmax(0, 1fr); }
    .tp-side { position: static; }
}

/* Shared by the section components, so scoped from the page (as the Filing page does). */
.tp ::deep .tp-head { display: flex; flex-wrap: wrap; gap: 0.625rem 1rem; align-items: center; padding: 0.875rem 1.125rem; border-bottom: 1px solid var(--neba-border); }
.tp ::deep .tp-head h2 { margin: 0; }
.tp ::deep .tp-head p { margin: 0; font-size: 0.84375rem; color: var(--neba-text-muted); }
.tp ::deep .tp-count { display: inline-block; min-width: 1.25rem; margin-left: 0.375rem; padding: 0 0.375rem; border-radius: 99px; background: #eceff4; font-size: 0.75rem; line-height: 1.25rem; text-align: center; }
.tp ::deep .tp-num { text-align: right; font-variant-numeric: tabular-nums; }
.tp ::deep .tp-sub { display: block; font-size: 0.78125rem; font-weight: 400; color: var(--neba-text-muted); }
.tp ::deep .tp-sub-bad { color: #b00608; }
.tp ::deep .tp-sub-warn { color: #b45309; }
.tp ::deep .tp-tag { display: inline-block; margin-left: 0.375rem; padding: 1px 7px; border-radius: 4px; background: #eceff4; color: #3f4857; font-size: 0.75rem; }
.tp ::deep .tp-linkbtn { padding: 0; border: 0; background: none; color: var(--neba-blue-700); text-decoration: underline; cursor: pointer; font: inherit; }
```

#### `TaxPayEntryCountPanel.razor`
```razor
@using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount
@using Neba.Website.Server.Management.TaxReporting.Earnings

@if (State == EarningsLoadState.Failed && Count is null)
{
    <section class="mgmt-sheet mgmt-state" role="alert">
        <h2>The entry count did not load</h2>
        <p>You can still enter amounts, but you cannot mark pay complete until the count loads.</p>
        <button type="button" class="neba-btn neba-btn-secondary" @onclick="OnRetry">Try again</button>
    </section>
}
else
{
    <DelayedSkeleton IsLoading="@(Count is null)" Label="Loading the entry count">
        <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="6" /></div></Skeleton>
        <ChildContent>
            @if (Count is { } count)
            {
                var gaps = count.Tournaments.Where(entry => entry.Gap is not null).ToList();

                <section class="mgmt-sheet" aria-labelledby="h-count">
                    <div class="tp-head">
                        <h2 id="h-count">Entries in @TaxEarningsDisplay.YearText(Year)</h2>
                        <p>Doubles and trios count each bowler. A bowler in two squads counts twice.</p>
                    </div>

                    @if (State == EarningsLoadState.Failed)
                    {
                        <div class="mgmt-note mgmt-note-warn pc-notice" role="alert">
                            <span>The entry count could not be reloaded and may be old.</span>
                            <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnRetry">Reload</button>
                        </div>
                    }

                    @if (gaps.Count > 0)
                    {
                        <div class="mgmt-note mgmt-note-warn pc-notice" role="status">
                            <span><b>Count not final.</b> @string.Join(", ", gaps.Select(entry => entry.Name + " (" + TaxPayDisplay.GapNotice(entry.Gap!) + ")")).</span>
                        </div>
                    }

                    @if (count.Tournaments.Count == 0)
                    {
                        <p class="mgmt-muted pc-empty">@("No tournaments ended in " + TaxEarningsDisplay.YearText(Year) + ".")</p>
                    }
                    else
                    {
                        <div class="pc-scroll" tabindex="0" role="region" aria-label="Tournaments with entry counts">
                            <table class="neba-table pc-table">
                                <thead>
                                    <tr>
                                        <th scope="col">Ended</th>
                                        <th scope="col">Tournament</th>
                                        <th scope="col" class="tp-num">Entries</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    @foreach (var entry in count.Tournaments)
                                    {
                                        <tr @key="entry.TournamentId">
                                            <td class="pc-nw">@TaxPayDisplay.EndDate(entry.EndDate)</td>
                                            <td>
                                                @entry.Name
                                                <span class="tp-sub">@(entry.Type + ", " + TaxPayDisplay.SourceLabel(entry.Source))</span>
                                                @if (entry.Gap is { } gap)
                                                {
                                                    <span class="pc-gap">@TaxPayDisplay.GapLabel(gap)</span>
                                                }
                                            </td>
                                            <td class="tp-num">@TaxPayDisplay.Entries(entry.Entries)</td>
                                        </tr>
                                    }
                                </tbody>
                                <tfoot>
                                    <tr>
                                        <td></td>
                                        <td>Total</td>
                                        <td class="tp-num">@TaxEarningsDisplay.Number(count.TotalEntries)</td>
                                    </tr>
                                </tfoot>
                            </table>
                        </div>
                    }
                </section>
            }
        </ChildContent>
    </DelayedSkeleton>
}

@code {
    [Parameter, EditorRequired] public int Year { get; set; }
    [Parameter, EditorRequired] public EarningsLoadState State { get; set; }
    [Parameter, EditorRequired] public TaxPayEntryCountResponse? Count { get; set; }
    [Parameter, EditorRequired] public EventCallback OnRetry { get; set; }
}
```

#### `TaxPayEntryCountPanel.razor.css`
```css
.pc-notice { margin: 0.875rem 1.125rem 0; }
.pc-empty { margin: 0; padding: 1rem 1.125rem; }

/* About 20 tournaments a year: the list scrolls up and down, the heading row and the Total row stay in view, never sideways. */
.pc-scroll { max-height: 340px; overflow-y: auto; overflow-x: hidden; }
.pc-scroll:focus-visible { outline: 2px solid var(--neba-blue-500); outline-offset: -2px; }

/* Separate borders, so the sticky rows keep their lines. */
.pc-table { width: 100%; table-layout: auto; border-collapse: separate; border-spacing: 0; font-size: 0.875rem; }
.pc-table td { overflow-wrap: anywhere; }
.pc-table thead th { position: sticky; top: 0; z-index: 1; background: var(--neba-surface); box-shadow: 0 1px 0 var(--neba-border); border-bottom: 0; }
.pc-table tfoot td { position: sticky; bottom: 0; background: var(--neba-surface); padding: 0.75rem; font-weight: 700; border-top: 2px solid var(--neba-gray-400, var(--neba-border)); }
.pc-nw { white-space: nowrap; }
.pc-gap { display: block; font-size: 0.78125rem; font-weight: 400; color: #b45309; }
```

#### `TaxPayRateHelper.razor`
```razor
@using Neba.Website.Server.Management.TaxReporting.Earnings

<section class="mgmt-sheet pr-box" aria-labelledby="h-rate">
    <h2 id="h-rate">Pay per entry</h2>
    <label for="pay-rate">Rate</label>
    <input id="pay-rate" type="text" inputmode="decimal" class="neba-input pr-input" placeholder="for example 5.50" autocomplete="off"
           @bind:get="Rate" @bind:set="OnRate" @bind:event="oninput" />
    <p class="pr-out" aria-live="polite">
        @if (_suggested is { } total)
        {
            @("Suggested total: " + Rate.Trim() + " x " + TaxPayDisplay.EntryCount(TotalEntries) + " = ")<b>@TaxEarningsDisplay.Money(total)</b>
        }
        else
        {
            <span class="mgmt-muted">Type a rate to see a suggested total. It is not saved.</span>
        }
    </p>
</section>

@code {
    private decimal? _suggested;

    /// <summary>The rate as typed. The page owns it; it is never saved and never counts as unsaved input.</summary>
    [Parameter, EditorRequired] public string Rate { get; set; } = string.Empty;
    [Parameter, EditorRequired] public int TotalEntries { get; set; }
    [Parameter, EditorRequired] public EventCallback<string> OnRate { get; set; }

    protected override void OnParametersSet()
        => _suggested = TaxPayDisplay.ParseRate(Rate) is { } rate ? TaxPayDisplay.Suggested(rate, TotalEntries) : null;
}
```

#### `TaxPayRateHelper.razor.css`
```css
.pr-box { display: grid; gap: 0.5rem; padding: 0.875rem 1.125rem; }
.pr-box h2 { margin: 0; }
.pr-box label { font-size: 0.875rem; font-weight: 600; }
.pr-input { max-width: 10rem; }
.pr-out { margin: 0; font-size: 0.875rem; }
.pr-out b { font: 700 1.125rem/1.3 var(--neba-font-display); }
```

#### `TaxPayRows.razor`
```razor
@using Neba.Api.Contracts.TaxReporting
@using Neba.Api.Contracts.TaxReporting.GetTaxPay
@using Neba.Website.Server.Management.TaxReporting.Earnings
@using Neba.Website.Server.Management.TaxReporting.Filing

<section class="mgmt-sheet" aria-labelledby="h-pay">
    <div class="tp-head">
        <h2 id="h-pay">People paid <span class="tp-count">@Amounts.Count</span></h2>
        <p>@HeadText</p>
    </div>

    @Notes

    @if (Amounts.Count > 0 || Starters.Count > 0)
    {
        <div class="pw-scroll">
            <table class="neba-table neba-data-table pw-table">
                <thead>
                    <tr>
                        <th scope="col">Bowler</th>
                        <th scope="col" class="tp-num">Amount</th>
                        <th scope="col">Status</th>
                        <th scope="col">Entered by</th>
                        <th scope="col">Entered</th>
                        <th scope="col"><span class="sr-only">Actions</span></th>
                    </tr>
                </thead>
                <tbody>
                    @foreach (var starter in Starters)
                    {
                        var starterKey = "starter:" + starter.BowlerId;

                        <tr @key="starterKey" class="pw-starter">
                            <td>@starter.Name<span class="tp-sub">Not saved yet</span></td>
                            <td class="tp-num">
                                <input type="text" inputmode="decimal" class="neba-input pw-amount" placeholder="0.00" autocomplete="off"
                                       aria-label="@("Amount for " + starter.Name)" aria-invalid="@(StarterErrors.ContainsKey(starter.BowlerId) ? "true" : null)"
                                       @bind:get="StarterText(starter.BowlerId)" @bind:set="value => SetStarterAsync(starter.BowlerId, value)"
                                       @bind:event="oninput" />
                                <div class="pw-btns">
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-primary" disabled="@IsBusy"
                                            aria-label="@("Save the amount for " + starter.Name)" @onclick="() => OnSaveStarter.InvokeAsync(starter)">Save</button>
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" disabled="@IsBusy"
                                            aria-label="@("Skip " + starter.Name)" @onclick="() => OnSkipStarter.InvokeAsync(starter.BowlerId)">Skip</button>
                                </div>
                                @if (StarterErrors.TryGetValue(starter.BowlerId, out var starterError))
                                {
                                    <span class="tp-sub tp-sub-bad" role="alert">@starterError</span>
                                }
                            </td>
                            <td>
                                @if (Suggested is { } starterSuggestion)
                                {
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="() => OnUseSuggestedStarter.InvokeAsync(starter.BowlerId)">@("Use " + TaxEarningsDisplay.Money(starterSuggestion))</button>
                                }
                            </td>
                            <td></td>
                            <td></td>
                            <td></td>
                        </tr>
                    }

                    @foreach (var row in Amounts)
                    {
                        var rowKey = "pay:" + row.BowlerId;
                        var editing = EditTexts.ContainsKey(row.BowlerId);
                        var below = Threshold is { } threshold && row.Amount < threshold;

                        <tr @key="rowKey" class="@(row.CanBeChosen ? null : "pw-deceased")">
                            <td>
                                <a class="neba-link" href="@TaxEarningsModule.TaxRecordHref(row.BowlerId)">@row.BowlerName</a>@if (!row.CanBeChosen)
                                {
                                    <span class="tp-tag">Deceased</span>
                                }
                            </td>
                            <td class="tp-num">
                                @if (editing)
                                {
                                    <input type="text" inputmode="decimal" class="neba-input pw-amount" autocomplete="off"
                                           aria-label="@("Amount for " + row.BowlerName)" aria-invalid="@(EditErrors.ContainsKey(row.BowlerId) ? "true" : null)"
                                           @bind:get="EditText(row.BowlerId)" @bind:set="value => SetEditAsync(row.BowlerId, value)"
                                           @bind:event="oninput" @onkeydown="@(e => HandleEditKeyAsync(e, row))" />
                                    @if (Suggested is { } editSuggestion)
                                    {
                                        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="() => OnUseSuggestedEdit.InvokeAsync(row.BowlerId)">@("Use " + TaxEarningsDisplay.Money(editSuggestion))</button>
                                    }
                                    <div class="pw-btns">
                                        <button type="button" class="neba-btn neba-btn-sm neba-btn-primary" disabled="@IsBusy"
                                                aria-label="@("Save the amount for " + row.BowlerName)" @onclick="() => OnSaveEdit.InvokeAsync(row)">Save</button>
                                        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary"
                                                aria-label="@("Cancel the change for " + row.BowlerName)" @onclick="() => OnCancelEdit.InvokeAsync(row.BowlerId)">Cancel</button>
                                    </div>
                                    @if (EditErrors.TryGetValue(row.BowlerId, out var editError))
                                    {
                                        <span class="tp-sub tp-sub-bad" role="alert">@editError</span>
                                    }
                                }
                                else
                                {
                                    @TaxEarningsDisplay.Money(row.Amount)
                                }
                            </td>
                            <td>
                                @if (row.IsCountChanged)
                                {
                                    <span class="mgmt-pill mgmt-pill-warn">Count changed</span>
                                    <span class="tp-sub tp-sub-warn">@TaxPayDisplay.CountChangedText(row.EntryCountWhenSet, TotalEntries)</span>
                                }
                                @if (row.ReturnStatus is { } returnStatus)
                                {
                                    <span class="mgmt-pill @TaxFilingDisplay.StatusPillClass(returnStatus)">@TaxFilingDisplay.StatusLabel(returnStatus)</span>
                                }
                                @if (row.NeedsCorrection)
                                {
                                    <span class="tp-sub tp-sub-warn">Filed amount differs. <a class="neba-link" href="@TaxFilingModule.Href(Year, TaxFormValues.Nec1099)">Correct it in TaxBandits</a></span>
                                }
                                @if (below)
                                {
                                    <span class="tp-sub">@TaxPayDisplay.BelowThresholdText(Threshold!.Value)</span>
                                }
                                @if (!row.IsCountChanged && row.ReturnStatus is null && !row.NeedsCorrection && !below)
                                {
                                    <span class="mgmt-muted">Entered</span>
                                }
                            </td>
                            <td>@row.EnteredByName</td>
                            <td>@TaxPayDisplay.Stamp(row.EnteredAtUtc, Now)</td>
                            <td class="pw-acts">
                                @if (CanEnter && !editing)
                                {
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" disabled="@IsBusy"
                                            aria-label="@("Edit the amount for " + row.BowlerName)" @onclick="() => OnEdit.InvokeAsync(row)">Edit</button>
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" disabled="@IsBusy"
                                            aria-label="@("Remove the amount for " + row.BowlerName)" @onclick="() => OnRemove.InvokeAsync(row)">Remove</button>
                                }
                            </td>
                        </tr>
                    }
                </tbody>
            </table>
        </div>
    }
    else
    {
        <div class="pw-empty">
            <p>@("Nobody has pay entered for " + TaxEarningsDisplay.YearText(Year) + ".")</p>
            @Offer
        </div>
    }
</section>

@code {
    [Parameter, EditorRequired] public int Year { get; set; }
    [Parameter, EditorRequired] public IReadOnlyCollection<TaxPayAmountResponse> Amounts { get; set; } = [];
    [Parameter, EditorRequired] public IReadOnlyList<TaxPayStarter> Starters { get; set; } = [];
    [Parameter, EditorRequired] public decimal? Threshold { get; set; }

    /// <summary>The year's current count, or null while it has not loaded.</summary>
    [Parameter, EditorRequired] public int? TotalEntries { get; set; }

    [Parameter, EditorRequired] public bool CanEnter { get; set; }

    /// <summary>A write started here has not answered yet.</summary>
    [Parameter, EditorRequired] public bool IsBusy { get; set; }

    /// <summary>Rate x entries, or null.</summary>
    [Parameter, EditorRequired] public decimal? Suggested { get; set; }

    [Parameter, EditorRequired] public DateTimeOffset Now { get; set; }
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, string> EditTexts { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, string> EditErrors { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, string> StarterTexts { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, string> StarterErrors { get; set; } = default!;

    /// <summary>Notices under the heading (error, "Saved", stale list).</summary>
    [Parameter] public RenderFragment? Notes { get; set; }

    /// <summary>Under "Nobody has pay entered": the last-year offer.</summary>
    [Parameter] public RenderFragment? Offer { get; set; }

    [Parameter, EditorRequired] public EventCallback<TaxPayAmountResponse> OnEdit { get; set; }
    [Parameter, EditorRequired] public EventCallback<AmountChange> OnEditText { get; set; }
    [Parameter, EditorRequired] public EventCallback<string> OnUseSuggestedEdit { get; set; }
    [Parameter, EditorRequired] public EventCallback<TaxPayAmountResponse> OnSaveEdit { get; set; }
    [Parameter, EditorRequired] public EventCallback<string> OnCancelEdit { get; set; }
    [Parameter, EditorRequired] public EventCallback<TaxPayAmountResponse> OnRemove { get; set; }
    [Parameter, EditorRequired] public EventCallback<AmountChange> OnStarterText { get; set; }
    [Parameter, EditorRequired] public EventCallback<string> OnUseSuggestedStarter { get; set; }
    [Parameter, EditorRequired] public EventCallback<TaxPayStarter> OnSaveStarter { get; set; }
    [Parameter, EditorRequired] public EventCallback<string> OnSkipStarter { get; set; }

    private string HeadText
        => "One amount per person for the year."
            + (Threshold is { } threshold ? " 1099-NEC is filed at " + TaxEarningsDisplay.Money(threshold) + " or more." : string.Empty);

    private string EditText(string bowlerId) => EditTexts.TryGetValue(bowlerId, out var text) ? text : string.Empty;

    private string StarterText(string bowlerId) => StarterTexts.TryGetValue(bowlerId, out var text) ? text : string.Empty;

    private Task SetEditAsync(string bowlerId, string? text) => OnEditText.InvokeAsync(new AmountChange(bowlerId, text ?? string.Empty));

    private Task SetStarterAsync(string bowlerId, string? text) => OnStarterText.InvokeAsync(new AmountChange(bowlerId, text ?? string.Empty));

    // Escape and Enter are commands, not per-keystroke input handling: nothing filters or moves focus.
    private Task HandleEditKeyAsync(KeyboardEventArgs e, TaxPayAmountResponse row)
        => e.Key switch
        {
            "Escape" => OnCancelEdit.InvokeAsync(row.BowlerId),
            "Enter" when !IsBusy => OnSaveEdit.InvokeAsync(row),
            _ => Task.CompletedTask,
        };
}
```
The Razor lambdas `@onclick="() => OnEdit.InvokeAsync(row)"` follow the existing `FiledReturnsTable` pattern.

#### `TaxPayRows.razor.css`
```css
.pw-scroll { overflow-x: auto; }
.pw-table { font-size: 0.875rem; }
.pw-amount { width: 7.5rem; text-align: right; }
.pw-btns { display: flex; gap: 0.375rem; justify-content: flex-end; margin-top: 0.375rem; }
.pw-acts { text-align: right; white-space: nowrap; }
.pw-starter > td { background: #f7f8fe; }
.pw-deceased a { color: var(--neba-text-muted); }
.pw-empty { padding: 1.125rem; }
.pw-empty p { margin: 0; }
.pw-empty p + p { margin-top: 0.5rem; }

@media (max-width: 767px) {
    .pw-table {
        --neba-data-table-first-col: minmax(0, 2fr);
        --neba-data-table-detail-left: 1 / 3;
        --neba-data-table-detail-inset: 1rem;
    }
}
```

#### `TaxPayAddPayee.razor`
```razor
@using Neba.Api.Contracts.Bowlers.SearchBowlers
@using Neba.Website.Server.Management.TaxReporting.Earnings

<section class="mgmt-sheet pa-box" aria-labelledby="h-add">
    <h2 id="h-add">Add a person</h2>

    <div class="pa-fields">
        <div class="pa-pick">
            <FormLabel TValue="string" TargetId="pay-bowler" Required="true">Bowler</FormLabel>
            @if (Bowler is { } chosen)
            {
                <span class="pa-chip">@chosen.Name <button type="button" class="tp-linkbtn" @onclick="OnClearBowler">Choose another</button></span>
            }
            else
            {
                <BowlerPicker Id="pay-bowler" ExcludeIds="@ExcludeIds" OnPicked="OnPicked" />
            }
        </div>
        <div>
            <FormLabel TValue="string" TargetId="pay-amount" Required="true">Amount</FormLabel>
            <input id="pay-amount" type="text" inputmode="decimal" class="neba-input" placeholder="0.00" autocomplete="off"
                   aria-invalid="@(Error is null ? null : "true")"
                   @bind:get="Text" @bind:set="OnText" @bind:event="oninput" />
            @if (Error is not null)
            {
                <span class="tp-sub tp-sub-bad" role="alert">@Error</span>
            }
        </div>
    </div>

    <p class="mgmt-muted mgmt-small">Not on the list? Add the bowler in the Software first. They appear here after the Software's bowler sync.</p>

    <div class="pa-actions">
        <button type="button" class="neba-btn neba-btn-primary" disabled="@(IsBusy || Bowler is null || string.IsNullOrWhiteSpace(Text))"
                @onclick="OnAdd">Add person</button>
        @if (Suggested is { } suggestion)
        {
            <button type="button" class="neba-btn neba-btn-secondary" @onclick="OnUseSuggested">@("Use suggested " + TaxEarningsDisplay.Money(suggestion))</button>
        }
    </div>
</section>

@code {
    /// <summary>Bowlers who already have an amount this year.</summary>
    [Parameter, EditorRequired] public IReadOnlyCollection<string> ExcludeIds { get; set; } = [];
    [Parameter, EditorRequired] public BowlerSearchResponse? Bowler { get; set; }
    [Parameter, EditorRequired] public string Text { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string? Error { get; set; }
    [Parameter, EditorRequired] public decimal? Suggested { get; set; }
    [Parameter, EditorRequired] public bool IsBusy { get; set; }
    [Parameter, EditorRequired] public EventCallback<BowlerSearchResponse> OnPicked { get; set; }
    [Parameter, EditorRequired] public EventCallback OnClearBowler { get; set; }
    [Parameter, EditorRequired] public EventCallback<string> OnText { get; set; }
    [Parameter, EditorRequired] public EventCallback OnUseSuggested { get; set; }
    [Parameter, EditorRequired] public EventCallback OnAdd { get; set; }
}
```

#### `TaxPayAddPayee.razor.css`
```css
.pa-box { display: grid; gap: 0.75rem; padding: 0.875rem 1.125rem; }
.pa-box h2 { margin: 0; }
.pa-fields { display: grid; grid-template-columns: minmax(0, 1.4fr) minmax(0, 1fr); gap: 0.75rem; align-items: end; }
.pa-pick { min-width: 0; }
.pa-chip { display: inline-flex; gap: 0.625rem; align-items: center; padding: 0.375rem 0.625rem; border: 1px solid var(--neba-border); border-radius: 99px; font-size: 0.875rem; }
.pa-actions { display: flex; flex-wrap: wrap; gap: 0.5rem; }

@media (max-width: 640px) { .pa-fields { grid-template-columns: minmax(0, 1fr); } }
```

#### `TaxPayCompletion.razor`
```razor
@using Neba.Website.Server.Management.TaxReporting.Earnings

@if (IsComplete)
{
    <div class="pd-line">
        <span>
            <span class="mgmt-pill mgmt-pill-good">Complete</span>
            @(CompletedByName is not null && CompletedAtUtc is { } at
                ? " " + TaxPayDisplay.ByLine(CompletedByName, at, Now) + ". Changing an amount opens it again."
                : ". Changing an amount opens it again.")
        </span>
    </div>
}
else
{
    <div class="pd-line">
        @if (BlockedReason is null)
        {
            <span class="mgmt-muted mgmt-small">@(HasWarnings ? "There are warnings. You can still mark complete." : "Mark complete when every amount is in. Filing the 1099-NEC needs it.")</span>
        }
        <span class="pd-end">
            <BlockableButton BlockedReason="@BlockedReason" IsBusy="@IsBusy" OnClick="OnComplete">Mark pay complete</BlockableButton>
        </span>
    </div>
}

@code {
    [Parameter, EditorRequired] public bool IsComplete { get; set; }
    [Parameter, EditorRequired] public string? CompletedByName { get; set; }
    [Parameter, EditorRequired] public DateTimeOffset? CompletedAtUtc { get; set; }
    [Parameter, EditorRequired] public DateTimeOffset Now { get; set; }
    [Parameter, EditorRequired] public bool HasWarnings { get; set; }

    /// <summary>"The entry count did not load.", "Save or cancel your open amounts first.", or null.</summary>
    [Parameter, EditorRequired] public string? BlockedReason { get; set; }

    [Parameter, EditorRequired] public bool IsBusy { get; set; }
    [Parameter, EditorRequired] public EventCallback OnComplete { get; set; }
}
```

#### `TaxPayCompletion.razor.css`
```css
.pd-line { display: flex; flex-wrap: wrap; gap: 0.625rem 1rem; align-items: center; padding: 0.75rem 1.125rem; }
.pd-end { display: flex; flex-wrap: wrap; gap: 0.625rem; align-items: center; margin-left: auto; }
```

#### `TaxPayCompleteWarning.razor` (the warning dialog)
```razor
@using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount
@using Neba.Website.Server.Management.TaxReporting.Earnings

<ConfirmActionModal IsOpen="@IsOpen" Title="Mark pay complete with warnings?" Message="@string.Empty"
                    ConfirmLabel="Mark complete anyway" BusyLabel="Marking..." ConfirmButtonClass="neba-btn-primary"
                    IsBusy="@IsBusy" OnConfirm="OnConfirm" OnCancel="OnCancel">
    <ul class="pw-warn">
        @if (Gaps.Count > 0)
        {
            <li>@("Count not final: " + "tournament".ToQuantity(Gaps.Count, "N0", DisplayCulture.English) + " (" + string.Join(", ", Gaps.Select(entry => entry.Name)) + ").")</li>
        }
        @if (MarkedCount > 0)
        {
            <li>@("amount".ToQuantity(MarkedCount, "N0", DisplayCulture.English) + (MarkedCount == 1 ? " is" : " are")
                + " marked: the count changed since " + (MarkedCount == 1 ? "it was" : "they were") + " entered.")</li>
        }
    </ul>
</ConfirmActionModal>

@code {
    [Parameter, EditorRequired] public bool IsOpen { get; set; }
    [Parameter, EditorRequired] public IReadOnlyList<TaxPayTournamentEntryResponse> Gaps { get; set; } = [];
    [Parameter, EditorRequired] public int MarkedCount { get; set; }
    [Parameter, EditorRequired] public bool IsBusy { get; set; }
    [Parameter, EditorRequired] public EventCallback OnConfirm { get; set; }
    [Parameter, EditorRequired] public EventCallback OnCancel { get; set; }
}
```
`TaxPayCompleteWarning.razor.css`:
```css
.pw-warn { margin: 0; padding-left: 1.125rem; font-size: 0.8125rem; }
```
`ConfirmActionModal` always renders `<p>@Message</p>`, so the empty `Message` leaves an empty paragraph. Add a `Message` default or an `@if` to `ConfirmActionModal` if the gap shows.

---

### UI code: shared and Filing components

#### `Management/TaxReporting/BowlerPicker.razor` (shared; extracted from `TinBowlerSearch`)
```razor
@using Neba.Api.Contracts.Bowlers
@using Neba.Api.Contracts.Bowlers.SearchBowlers
@using Neba.Website.Server.Services
@implements IDisposable
@inject ApiExecutor Executor
@inject IBowlersApi BowlersApi
@inject TimeProvider TimeProvider

@if (Label is not null)
{
    <label class="sr-only" for="@Id">@Label</label>
}
<NebaAutocomplete Id="@Id" TValue="string" TItem="BowlerSearchResponse"
                  Items="@Visible" ItemsAreFiltered="true" ValueChanged="PickAsync" FilterTextChanged="SearchAsync"
                  DisplayText="@(bowler => bowler.UsbcId is null ? bowler.Name : bowler.Name + " (" + bowler.UsbcId + ")")"
                  ItemValue="@(bowler => bowler.BowlerId)"
                  Placeholder="@Placeholder" EmptyLabel="@EmptyLabel" NoResultsText="@_message" />

@code {
    private const int MinimumLength = 3;
    private const string TooShort = "Type at least 3 letters to search.";
    private static readonly TimeSpan Wait = TimeSpan.FromMilliseconds(300);

    private IReadOnlyList<BowlerSearchResponse> _results = [];
    private string _message = TooShort;
    private CancellationTokenSource? _work;

    /// <summary>The id of the input. The caller's label points at it.</summary>
    [Parameter, EditorRequired] public string Id { get; set; } = string.Empty;

    /// <summary>A screen-reader-only label. Leave null when the caller draws its own (a <c>FormLabel</c>).</summary>
    [Parameter] public string? Label { get; set; }

    [Parameter] public string Placeholder { get; set; } = "Type at least 3 letters";
    [Parameter] public string EmptyLabel { get; set; } = "Find a bowler by name";

    /// <summary>Bowlers to leave out of the results, by id.</summary>
    [Parameter] public IReadOnlyCollection<string> ExcludeIds { get; set; } = [];

    [Parameter, EditorRequired] public EventCallback<BowlerSearchResponse> OnPicked { get; set; }

    private IReadOnlyList<BowlerSearchResponse> Visible
        => ExcludeIds.Count == 0 ? _results : [.. _results.Where(bowler => !ExcludeIds.Contains(bowler.BowlerId))];

    private async Task SearchAsync(string text)
    {
        // The new search takes over before the old one is cancelled: CancelAsync yields, and a keystroke that lands
        // then must find this search to cancel.
        var previous = _work;
        var work = _work = new CancellationTokenSource();
        var token = work.Token;
        var term = text.Trim();
        var tooShort = term.Length < MinimumLength;
        _results = [];
        _message = tooShort ? TooShort : "Searching...";

        if (previous is not null)
        {
            await previous.CancelAsync();
            previous.Dispose();
        }

        if (tooShort)
        {
            return;
        }

        try
        {
            await Task.Delay(Wait, TimeProvider, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        // The wait can end just before the cancel reaches it, and an outdated search must not be sent.
        if (token.IsCancellationRequested)
        {
            return;
        }

        var result = await Executor.ExecuteAsync("BowlersApi", "SearchBowlers", ct => BowlersApi.SearchBowlersAsync(term, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _results = result.IsError ? [] : [.. result.Value.Items];
        _message = result.IsError ? "Search is unavailable right now. Try again in a moment." : "No bowler found.";
    }

    private Task PickAsync(string? bowlerId)
    {
        // The clear button reports null.
        if (bowlerId is null || _results.FirstOrDefault(bowler => bowler.BowlerId == bowlerId) is not { } picked)
        {
            return Task.CompletedTask;
        }

        return OnPicked.InvokeAsync(picked);
    }

    public void Dispose()
    {
        _work?.Cancel();
        _work?.Dispose();
    }
}
```

#### `TinMatching/TinBowlerSearch.razor` (full replacement; thin wrapper)
```razor
@using Neba.Api.Contracts.Bowlers.SearchBowlers
@using Neba.Website.Server.Management.TaxReporting.Earnings
@inject NavigationManager Navigation

<div class="tin-search">
    <BowlerPicker Id="tin-search" Label="Find a bowler" OnPicked="Open" />
</div>

@code {
    private void Open(BowlerSearchResponse bowler) => Navigation.NavigateTo(TaxEarningsModule.TaxRecordHref(bowler.BowlerId));
}
```
`BowlerPicker` lives in the enclosing namespace `Neba.Website.Server.Management.TaxReporting`, so the wrapper needs no `@using` for it.

#### `Filing/TaxFormPicker.razor`
```razor
@using Neba.Api.Contracts.TaxReporting

<select class="neba-select form-picker" aria-label="Form" @bind:get="Selected" @bind:set="ChangeAsync">
    @foreach (var form in TaxFormValues.All)
    {
        <option value="@form" selected="@(form == Selected)">@TaxFilingDisplay.FormName(form)</option>
    }
</select>

@code {
    /// <summary>A <see cref="TaxFormValues"/> value.</summary>
    [Parameter, EditorRequired] public string Selected { get; set; } = TaxFormValues.Misc1099;

    [Parameter, EditorRequired] public EventCallback<string> OnChange { get; set; }

    private Task ChangeAsync(string value)
        => value != Selected && TaxFormValues.All.Contains(value) ? OnChange.InvokeAsync(value) : Task.CompletedTask;
}
```
`Filing/TaxFormPicker.razor.css`:
```css
.form-picker { width: auto; min-width: 9rem; }
```

---

### UI code: edits to existing files

#### `Management/ManagementModuleCatalog.cs`
```csharp
// add
using Neba.Website.Server.Management.TaxReporting.Pay;
// replace the Registered list
[
    BowlerAddressesModule.Module, MembershipModule.Module, BowlingCentersModule.Module, TaxEarningsModule.Module,
    TaxPayModule.Module,
    TaxFilingModule.Module,
    UsersModule.Module
];
```

#### `Filing/TaxFilingModule.cs`
```csharp
// add
using Neba.Api.Contracts.TaxReporting;

// replace Href
/// <summary>The page's address. Leaves out the defaults; a null year means the page's own default, and the form defaults to 1099-MISC.</summary>
public static string Href(int? year, string? form = null)
{
    List<string> query = [];

    if (year is { } value)
    {
        query.Add("year=" + value.ToString(CultureInfo.InvariantCulture));
    }

    if (form is not null && !string.Equals(form, TaxFormValues.Misc1099, StringComparison.Ordinal))
    {
        query.Add("form=" + Uri.EscapeDataString(form));
    }

    return query.Count == 0 ? Route : Route + "?" + string.Join('&', query);
}
```

#### `Filing/TaxFilingDisplay.cs`
Add `using Neba.Api.Contracts.TaxReporting;` (already present). Add these members:
```csharp
/// <summary>Eastern wall-clock time, for stamps with a time of day.</summary>
public static DateTime EasternDateTime(DateTimeOffset utc) => TimeZoneInfo.ConvertTime(utc, Eastern).DateTime;

public static string FormName(string form)
    => form switch
    {
        TaxFormValues.Misc1099 => "1099-MISC",
        TaxFormValues.Nec1099 => "1099-NEC",
        _ => form,
    };

public static bool IsNec(string form) => string.Equals(form, TaxFormValues.Nec1099, StringComparison.Ordinal);

/// <summary>The amount column's header: NEC pay is the whole total.</summary>
public static string AmountHeader(string form) => IsNec(form) ? "Pay" : "Total";

/// <summary>The amount a changed return would report now.</summary>
public static decimal? CurrentAmount(string form, FilingReturnResponse row)
    => IsNec(form) ? row.CurrentPay : row.CurrentTotalAmount;

/// <summary>"3 1099-NEC returns".</summary>
public static string Returns(int count, string form)
    => TaxEarningsDisplay.Number(count) + " " + FormName(form) + " " + "return".ToQuantity(count, ShowQuantityAs.None);
```
Replace `StaleReason` and `SentDetail`:
```csharp
public static string StaleReason(string form, string reason, decimal? currentAmount)
    => reason switch
    {
        StaleDraftReasonValues.Amount => (IsNec(form) ? "Pay changed" : "Amount changed")
            + (currentAmount is { } amount ? ": now " + TaxEarningsDisplay.Money(amount) : string.Empty),
        StaleDraftReasonValues.Name => "Name changed",
        StaleDraftReasonValues.Email => "Email changed",
        StaleDraftReasonValues.Address => "Address changed",
        StaleDraftReasonValues.Ssn => "SSN changed",
        StaleDraftReasonValues.NoLongerEligible => "Can no longer be filed",
        _ => reason,
    };

public static string SentDetail(string form, FilingReturnResponse row)
    => row switch
    {
        _ when IsFailed(row.Status) => ProblemText(row),
        { NeedsCorrection: true } => "Correct in TaxBandits: " + (IsNec(form) ? "pay changed" : "earnings changed")
            + (CurrentAmount(form, row) is { } total ? " to " + TaxEarningsDisplay.Money(total) : string.Empty),
        // ...every remaining arm unchanged
    };
```
For a MISC return both strings come out the same as today. `CurrentPay` is the Phase 1 property on `FilingReturnResponse`.

#### `Filing/PrepareSection.razor`, `DraftsSection.razor`, `FiledReturnsTable.razor`
In each file:
```razor
@* header cell *@
<th scope="col" class="tf-num">@TaxFilingDisplay.AmountHeader(Form)</th>   @* replaces <th ...>Total</th> *@
```
```csharp
// add to @code
/// <summary>A <see cref="TaxFormValues"/> value; names the amount column and the stale text.</summary>
[Parameter, EditorRequired] public string Form { get; set; } = TaxFormValues.Misc1099;
```
`DraftsSection` also changes:
```razor
<span class="tf-sub tf-sub-warn">@TaxFilingDisplay.StaleReason(Form, reason, TaxFilingDisplay.CurrentAmount(Form, row))</span>
```
`FiledReturnsTable` also changes `SentDetail(row)` to `SentDetail(Form, row)`:
```razor
<span class="@SubClass(row)">@TaxFilingDisplay.SentDetail(Form, row)</span>
```
`PrepareSection` and `DraftsSection` have the `Neba.Api.Contracts.TaxReporting` using. `FiledReturnsTable` already has it too.

#### `Filing/FileConfirmModal.razor`
```razor
<ConfirmActionModal IsOpen="@IsOpen" Title="@("File " + TaxFilingDisplay.Returns(Count, Form) + " for " + TaxEarningsDisplay.YearText(Year) + "?")"
```
```csharp
@using Neba.Api.Contracts.TaxReporting
// in @code
[Parameter, EditorRequired] public string Form { get; set; } = TaxFormValues.Misc1099;
```
This changes the MISC title from "File 3 returns for 2026?" to "File 3 1099-MISC returns for 2026?". The confirm button label stays "File 3 returns". If the caller wants the MISC title unchanged for the regression pin, make `Returns(count, form)` name the form only when `IsNec(form)`.

#### `Filing/TaxFilingPage.razor` (full replacement)
```razor
@page "/management/tax/filing"
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.TaxReporting
@using Neba.Website.Server.Account.TwoFactor
@using Neba.Website.Server.Management.TaxReporting.Earnings
@using Neba.Website.Server.Management.TaxReporting.Filing
@using Neba.Website.Server.Management.TaxReporting.Pay
@attribute [Authorize(Policy = TaxFilingModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>1099 Filing - BowlNEBA</PageTitle>

<ManagementPageHeader Title="1099 Filing" Description="@HeaderText" HelpDocName="1099-filing">
    <Actions>
        @if (_year is { } year)
        {
            if (_yearsState == EarningsLoadState.Failed)
            {
                <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadYearsAsync">Reload years</button>
            }
            if (IsNec)
            {
                if (_review is { } payReview)
                {
                    <span class="mgmt-pill @(payReview.IsReady ? "mgmt-pill-good" : "mgmt-pill-warn")">@(payReview.IsReady ? "Pay complete" : "Pay not complete")</span>
                }
            }
            else
            {
                <TaxYearReadinessPill State="@_readinessState" Readiness="@_readiness" IsOpen="@_readinessOpen"
                                      PanelId="@ReadinessPanelId" OnToggle="ToggleReadiness" />
            }
            <TaxFormPicker Selected="@_form" OnChange="ChangeForm" />
            <TaxYearPicker Years="@_years" Selected="@year" OnChange="ChangeYear" />
        }
    </Actions>
</ManagementPageHeader>

<div class="tf">
    @if (_outOfRangeYear is { } missing)
    {
        <div class="mgmt-sheet mgmt-state" role="status">
            <p>There is no tax year @missing.</p>
            <a class="neba-btn neba-btn-secondary" href="@TaxFilingModule.Href(null, _form)">Go to the current year</a>
        </div>
    }
    else if (_year is { } year)
    {
        @if (!IsNec)
        {
            <TaxYearReadinessPanel Id="@ReadinessPanelId" IsOpen="@_readinessOpen" State="@_readinessState"
                                   Readiness="@_readiness" OnRetry="LoadReadinessAsync" />
        }

        if (_review is null && _loadFailed)
        {
            <section class="mgmt-sheet mgmt-state" role="alert">
                <h2>The filing page did not load</h2>
                <p>Nothing was changed or sent. Try again.</p>
                <button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadReviewAsync">Try again</button>
            </section>
        }
        else if (_review is not { } review)
        {
            <DelayedSkeleton IsLoading="@true" Label="Loading the filing review">
                <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></div></Skeleton>
                <ChildContent></ChildContent>
            </DelayedSkeleton>
        }
        else
        {
            <FilingDeadlines Year="@year" SendBy="@review.SendBy" IrsDeadline="@review.IrsDeadline"
                             AutomaticMailOn="@review.AutomaticMailOn" Today="@Today"
                             HasSent="@(_sent.Count > 0)" HasDrafts="@(_drafts.Count > 0)" />

            if (IsNec && !review.IsReady)
            {
                <div class="mgmt-note mgmt-note-warn" role="status">
                    <span>Pay for @year is not marked complete. Mark it complete before preparing or filing 1099-NEC returns.</span>
                    <a class="neba-link" href="@TaxPayModule.Href(year)">Go to Pay</a>
                </div>
            }
            if (FailureText is { } failure)
            {
                <p class="mgmt-note mgmt-note-bad" role="alert">@failure</p>
            }
            if (_isBusy)
            {
                <p class="mgmt-note" role="status">Working. Please wait.</p>
            }
            if (_summary is not null)
            {
                <p class="mgmt-note @(_summaryHasErrors ? "mgmt-note-warn" : null)" role="status">@_summary</p>
            }
            if (_notice is not null)
            {
                <p class="mgmt-note mgmt-note-bad" role="alert">@_notice</p>
            }
            if (_loadFailed)
            {
                <div class="mgmt-note mgmt-note-warn" role="alert">
                    <span>The list could not be reloaded and may be old.</span>
                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadReviewAsync">Reload</button>
                </div>
            }

            if (IsRunning && _watchTotal > 0)
            {
                <FilingProgress Verb="@(_watchKind == TaxFilingKindValues.File ? "Filing" : "Preparing")"
                                Done="@_done" Total="@_watchTotal" />
            }

            if (IsNobody)
            {
                <section class="mgmt-sheet mgmt-state">
                    @if (IsNec)
                    {
                        <h2>Nobody needs a 1099-NEC for @year</h2>
                        <p>No pay at or over the threshold for @year. <a class="neba-link" href="@TaxPayModule.Href(year)">See Pay</a>.</p>
                    }
                    else
                    {
                        <h2>Nobody needs a 1099 for @year</h2>
                        <p>No bowler reached the threshold. <a class="neba-link" href="@TaxEarningsModule.Href(year)">See Earnings</a>.</p>
                    }
                </section>
            }
            else
            {
                <FilingStages Selected="@Stage" ReadyCount="@review.Candidates.Count" FailedCount="@FailedReadyCount"
                              BlockedCount="@review.Blocked.Count" LeftOutCount="@review.LeftOut.Count"
                              DraftCount="@_drafts.Count" OutOfDateCount="@OutOfDateCount" SentCount="@_sent.Count"
                              OnSelect="@(stage => _chosenStage = stage)" />

                <div class="tf-stack" role="tabpanel" id="filing-stage" aria-labelledby="@("filing-tab-" + (int)Stage)">
                    @switch (Stage)
                    {
                        case FilingStage.Prepare:
                            if (review.Candidates.Count == 0 && review.Blocked.Count == 0 && review.LeftOut.Count == 0)
                            {
                                <section class="mgmt-sheet mgmt-state"><p>Nothing is waiting to be prepared.</p></section>
                            }
                            else
                            {
                                if (review.Candidates.Count > 0 || review.Blocked.Count > 0)
                                {
                                    <PrepareSection Year="@year" Form="@_form" Candidates="@review.Candidates" Latest="@_latest"
                                                    Reasons="@_reasons" ReasonErrors="@_reasonErrors" CanAct="@_canFile"
                                                    CanOpenAddresses="@_canViewAddresses" BlockedReason="@PrepareBlockedReason"
                                                    IsBusy="@_isBusy" OnReason="SetReason" OnPrepare="PrepareAsync" />
                                }
                                <BlockedBowlers Year="@year" Blocked="@review.Blocked" LeftOut="@review.LeftOut" Latest="@_latest"
                                                CanAct="@_canFile" CanOpenAddresses="@_canViewAddresses" />
                            }
                            break;

                        case FilingStage.CheckAndFile:
                            if (_drafts.Count == 0)
                            {
                                <section class="mgmt-sheet mgmt-state"><p>There are no drafts. Prepare returns first.</p></section>
                            }
                            else
                            {
                                <DraftsSection Year="@year" Form="@_form" Rows="@_drafts" CanAct="@_canFile" IsRunning="@IsRunning" IsBusy="@_isBusy"
                                               FileBlockedReason="@FileBlockedReason" FileCount="@PreparedCount"
                                               OnDiscard="AskDiscard" OnDiscardAll="AskDiscardAll"
                                               OnFile="@(() => _isFileConfirmOpen = true)" />
                            }
                            break;

                        default:
                            if (_sent.Count == 0)
                            {
                                <section class="mgmt-sheet mgmt-state"><p>Nothing has been sent for @year.</p></section>
                            }
                            else
                            {
                                <FiledReturnsTable Year="@year" Form="@_form" Rows="@_sent" CanAct="@_canFile" IsRunning="@IsRunning" IsBusy="@_isBusy"
                                                   OnMail="AskMail" OnCorrected="AskCorrected" OnDiscard="AskDiscard" />
                            }
                            break;
                    }
                </div>
            }
        }
    }
</div>

<FileConfirmModal IsOpen="@_isFileConfirmOpen" Count="@PreparedCount" Year="@(_year ?? 0)" Form="@_form"
                  OnConfirm="FileAsync" OnCancel="@(() => _isFileConfirmOpen = false)" />

<ConfirmActionModal IsOpen="@(_confirm is not null)" Title="@(_confirm?.Title ?? string.Empty)"
                    Message="@(_confirm?.Message ?? string.Empty)" ConfirmLabel="@(_confirm?.Label ?? "Confirm")"
                    BusyLabel="Working..." ConfirmButtonClass="@(_confirm?.ButtonClass ?? "neba-btn-primary")"
                    OnConfirm="ConfirmAsync" OnCancel="@(() => _confirm = null)" />

<RecentCodeGate @ref="_gate" Activity="@_activity" Verb="@_verb" />

<DirtyFormGuard IsDirty="@IsDirty" />
```
The `@if (!IsNec)` before the readiness panel sits inside an `else if` code block, so drop its leading `@` if Razor complains. Razor is whitespace-sensitive about `@if` inside a code block. The "Go to the current year" link now keeps the form.

#### `Filing/TaxFilingPage.razor.cs` (members to change; everything else stays)

Remove `private const string Form = TaxFormValues.Misc1099;`. Add:
```csharp
private string _form = TaxFormValues.Misc1099;

/// <summary>The form, a <see cref="TaxFormValues"/> value. Absent or unknown means 1099-MISC.</summary>
[SupplyParameterFromQuery(Name = "form")]
public string? Form { get; set; }

private bool IsNec => TaxFilingDisplay.IsNec(_form);
```
Replace these members:
```csharp
private string? HeaderText
    => _outOfRangeYear is null && _year is { } year
        ? TaxFilingDisplay.FormName(_form) + " for tax year " + TaxEarningsDisplay.YearText(year)
        : null;

private string? NotReadyReason
{
    get
    {
        if (_review is not { IsReady: false } || _year is not { } year)
        {
            return null;
        }

        // 1099-NEC is ready when the year's pay is marked complete. Year readiness is 1099-MISC only.
        if (IsNec)
        {
            return "Pay is not marked complete.";
        }

        var failing = _readiness is null ? 0 : TaxEarningsDisplay.BlockingCount(_readiness);
        var start = TaxEarningsDisplay.YearText(year) + " is not ready";

        return failing switch
        {
            0 => start + " to file.",
            1 => start + ": 1 check fails.",
            _ => start + ": " + TaxEarningsDisplay.Number(failing) + " checks fail.",
        };
    }
}

protected override Task OnParametersSetAsync()
{
    // On the way to another portal page, this one still hears the new address, with no parameters in it.
    if (!string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, TaxFilingModule.Route, StringComparison.OrdinalIgnoreCase))
    {
        return Task.CompletedTask;
    }

    var year = Year ?? TaxFilingDisplay.DefaultYear(TimeProvider.GetUtcNow());
    var form = Form is not null && TaxFormValues.All.Contains(Form, StringComparer.Ordinal) ? Form : TaxFormValues.Misc1099;

    if (!TaxEarningsDisplay.IsTaxYear(year))
    {
        ClearKey();
        _form = form;
        _outOfRangeYear = year;
        return Task.CompletedTask;
    }

    _outOfRangeYear = null;

    // The load key is (year, form).
    if (year == _year && form == _form)
    {
        return Task.CompletedTask;
    }

    ClearKey();
    _year = year;
    _form = form;

    List<Task> work = [LoadReviewAsync()];

    // Year readiness is a 1099-MISC check; NEC readiness comes with the review (IsReady).
    if (!IsNec)
    {
        work.Add(LoadReadinessAsync());
    }

    if (_years is null)
    {
        work.Add(LoadYearsAsync());
    }

    return Task.WhenAll(work);
}

private void ChangeYear(int year) => Navigation.NavigateTo(TaxFilingModule.Href(year, _form));

private void ChangeForm(string form) => Navigation.NavigateTo(TaxFilingModule.Href(_year, form));

// first lines of LoadReadinessAsync: a guard, so every caller stays as it is
if (_year is not { } year || IsNec)
{
    return;
}

// in LoadReviewAsync
var form = _form;

var result = await Executor.ExecuteAsync(
    ApiName, "GetFilingReview", ct => TaxReportingApi.GetFilingReviewAsync(year, form, ct), token);
```
`PrepareAsync`: add `var form = _form;` before building the request, then replace the two uses of `Form`:
```csharp
var request = new PrepareTaxReturnsRequest
{
    Year = year,
    Form = form,
    Preparation = new()
    {
        OverrideReasons = [.. needed.Select(id => new OverrideReasonInput { BowlerId = id, Reason = _reasons[id].Trim() })],
    },
};

return ActAsync(
    "Preparing returns", "prepare",
    token => Executor.ExecuteAsync(
        ApiName, "PrepareTaxReturns", ct => TaxReportingApi.PrepareTaxReturnsAsync(year, form, request, ct), token),
    response =>
    {
        _reasons.Clear();
        Watch(response.FilingId, TaxFilingKindValues.Prepare, response.ReturnCount);
    });
```
`FileAsync`: add `var form = _form;`, then `Form = form` in the request and `FileTaxReturnsAsync(year, form, request, ct)`.

`AskDiscardAll`: add `var form = _form;`, then `ct => TaxReportingApi.DiscardTaxReturnDraftsAsync(year, form, ct)`.

`ActAsync`:
```csharp
var year = _year;
var form = _form;
// ...
if (_isDisposed || _year != year || _form != form)
{
    return;
}
// ...at the end
await (IsNec ? LoadReviewAsync() : Task.WhenAll(LoadReviewAsync(), LoadReadinessAsync()));
```
`ClearYear()` becomes `ClearKey()` (rename it and its call sites). The body is unchanged: it still sets `_year = null` and resets readiness and everything else. `_form` is set by the caller after it. The out-of-range branch calls `ClearKey()` too. `Dispose` is unchanged.

Behavior to keep in mind: `ClearKey` clears `_reasons`, so a form change drops typed reasons. The `DirtyFormGuard` already asks first because `IsDirty` is true.

#### `Filing/TaxFilingWaitingWork.cs` (replace the loop in `GetAsync`)
```csharp
List<WaitingWork> lines = [];

// Up to four lines: each form, previous year and current year. MISC keeps its existing wording.
foreach (var form in TaxFormValues.All)
{
    var noun = TaxFilingDisplay.IsNec(form) ? "1099-NEC" : "1099";

    foreach (var year in new[] { current.Year - 1, current.Year })
    {
        var counts = await executor.ExecuteAsync(
            ApiName, "GetTaxReturnCounts",
            ct => taxReportingApi.GetTaxReturnCountsAsync(year, form, ct), cancellationToken);

        if (counts.IsError)
        {
            return counts.Errors;
        }

        var text = TaxEarningsDisplay.YearText(year);
        lines.Add(new(
            counts.Value.RejectedCount + counts.Value.ErrorCount + counts.Value.ChangedCount,
            noun + " return for " + text + " needs attention",
            noun + " returns for " + text + " need attention",
            TaxFilingModule.Href(year, form)));
    }
}
```

#### `Services/ApiServicesConfiguration.cs`
No edit (see findings 1 and 2). An optional one-line comment above `DisableUnsafeRetries(options);` in the `ITaxReportingApi` registration: `// Pay writes (PUT, DELETE) are sent once too: a repeat could save twice or hide a stale-version 409.`

---

### UI code notes

#### Files added or changed
- **New (Pay/):** `TaxPayModule.cs`, `AmountChange.cs` (also holds `TaxPayStarter`), `TaxPayDisplay.cs`, `TaxPayPage.razor`, `TaxPayPage.razor.cs`, `TaxPayPage.razor.css`, `TaxPayEntryCountPanel.razor` and `.css`, `TaxPayRateHelper.razor` and `.css`, `TaxPayRows.razor` and `.css`, `TaxPayAddPayee.razor` and `.css`, `TaxPayCompletion.razor` and `.css`, `TaxPayCompleteWarning.razor` and `.css`.
- **New (shared):** `TaxReporting/BowlerPicker.razor`, `Filing/TaxFormPicker.razor` and `.css`.
- **Changed:** `ManagementModuleCatalog.cs`, `TinMatching/TinBowlerSearch.razor`, `Filing/TaxFilingModule.cs`, `TaxFilingDisplay.cs`, `TaxFilingPage.razor` and `.razor.cs`, `PrepareSection.razor`, `DraftsSection.razor`, `FiledReturnsTable.razor`, `FileConfirmModal.razor`, `TaxFilingWaitingWork.cs`.
- **Not changed:** `ApiServicesConfiguration.cs`. `BowlerTaxRecord.razor.cs`'s back link still drops the form (optional follow-up: pass `form` through `TaxRecordHref` and `BackHref`).

#### New page
| | |
|---|---|
| Route | `/management/tax/pay`, optional `?year=` |
| `PageTitle` | `Pay - BowlNEBA` |
| Render mode | `InteractiveServerRenderMode(prerender: false)` |
| Policy | `Permission:Tax.ViewReadiness` (write controls follow `Permissions.EnterTaxPay`) |
| `DirtyFormGuard` | Yes; `IsDirty` is computed, with no `EditContext` |
| Placement | All in the Server project; nothing in `Neba.Website.Client` |

#### Guesses I could not verify
- **Contracts namespaces:** `Neba.Api.Contracts.TaxReporting.{GetTaxPay, GetTaxPayEntryCount, SetTaxPayAmount, MarkTaxPayComplete}` (folder equals namespace, as for existing use cases). `TaxPayEntrySourceValues` and `TaxPayCountGapValues` are in `Neba.Api.Contracts.TaxReporting`.
- **Contract shapes:** `TaxPayResponse.Threshold` (not `ThresholdAmount`), `CompletedByName` and `CompletedAtUtc`. `Version` is `uint`. `SetTaxPayAmountRequest.Pay.ExpectedVersion` is `uint?`. `TaxPayTournamentEntryResponse.TournamentId` is a string. `FilingReturnResponse.CurrentPay` exists. `TaxPayAmountResponse.ReturnStatus` equals a `TaxReturnStatusValues` value.
- **Refit:** `RemoveTaxPayAmountAsync(year, bowlerId, version, ct)` argument order, as in the plan. `Permissions.EnterTaxPay.PolicyName` exists (plan assumes `Permission:Tax.EnterPay`).
- **Material Symbols `payments`** renders in the loaded font.
- **Help doc:** `docs/help/1099-pay.md` maps to `HelpDocName="1099-pay"`.
- **Other API pieces:** `GetTaxReturnCountsAsync` accepts the NEC form. `ErrorOr<Success>` from the no-body `ExecuteAsync` overload infers cleanly inside `WriteAsync<T>`. `ToQuantity(n, ShowQuantityAs.None)` and `[with(...)]` collection arguments compile (both appear in existing files).
- **Sent definition:** I used the API's (Filed or Accepted) for the remove warning. A return in the `Filing` state is not "sent" there.
- **Razor and CSS:**
  - Whether tapping an input inside a `neba-data-table` row toggles the row on a phone (Save/Cancel are in the Amount cell so they never hide).
  - Whether `@onkeydown` for Escape and Enter on an input is acceptable under the "no per-keystroke C# handlers" rule. It filters nothing and moves no focus, but the plan lists "Escape cancels an edit" as an e2e case. Say if you want it moved to a `.razor.js` module.
  - Whether Razor accepts `@if (!IsNec)` as the first statement inside the `else if (_year is { } year)` block in `TaxFilingPage.razor`.
  - Whether `--neba-gray-400` and `--neba-surface` are defined. I used `--neba-surface` and the `--neba-border` fallback.
  - Dark mode for the hard-coded hex colors, which copy the Filing page.

#### Where the mockup and the real components disagree
1. **Return pill:** the mockup's `pill info` ("Filed") has no `mgmt-pill-info`. I used `TaxFilingDisplay.StatusPillClass`, which leaves Filed grey.
2. **In-page links:** "Choose another" and the "Correct it in TaxBandits" link use `<a href="#">` in the mockup. The first is a link-style button (the `<base href>` rule). The second links to `TaxFilingModule.Href(year, "1099-nec")`.
3. **Starter row buttons:** Save and Skip sit in the Amount cell, not the Actions column, so they stay reachable on a phone.
4. **Pay-failure state:** the mockup replaces the whole page; the plan says one failure never blanks the page. I show the error in the left column and keep the count panel.
5. **Last-year offer:** the count is read when an empty year loads, not on click (finding 5).
6. **Save message:** the mockup shows an in-section "Saved." note. The plan says a toast. I use a toast, plus the note "Pay is open again. Mark it complete when you are done." only when the year reopens.
7. **Total row:** the mockup shows a plain number. The plan said `ToQuantity`. I used the number, since the column is "Entries".
8. **Bowler picker placeholder:** the mockup's "for example hwa, ell or tru" names sample data, so I kept the existing "Type at least 3 letters".
9. **Warning dialog:** the mockup has no message line, but `ConfirmActionModal` requires `Message`, so an empty paragraph renders.
10. **Prepare table:** the Filing mockup's prepare table has four columns. The real one has a fifth (Reason, for address overrides) and I kept it for NEC.
11. **Copy I invented, for product-owner approval:**
    - "No results yet" (gap label for a finished tournament with no scores)
    - "Wait for the entry count to load."
    - "Last year's list could not be loaded."
    - "The entry count could not be reloaded and may be old."
    - "That bowler was not found."
    - "Nobody was paid in 2025." and "Nobody paid in 2025 can be added now." (the start-from-last-year notes)
    - "No tournaments ended in 2026."
    - "Use whole cents, like 25.00."
    - "The most you can enter is $9,999,999.99."
    - Toast texts "Saved / The amount was saved.", "Removed / The amount was removed." and "Pay complete / Pay for 2026 is marked complete."
12. **Header text with no threshold:** "Pay for work in 2026. No threshold set for 2026."
13. **Filing confirm title:** it now names the form for MISC too (see the `FileConfirmModal` note).

### Test code: findings from reading

1. **A 404 on a pay save never shows the API's words.** `ApiExecutor.HandleErrorResponse` returns the fixed text "The requested resource was not found." for any 404, before it reads the body. The plan says "422 and 404 show the API text". My tests expect the page to show `error.Description`, which is the generic text for a 404.
2. **A permission refusal is `Error.Failure` with `PermissionRefusalKey` in its metadata** (verified; `RecentCodeErrorExtensions.IsPermissionRefusal` reads it). A 409 is `ErrorType.Conflict`. A 422 or 400 with a body is `ErrorType.Validation`.
3. **`TaxFilingDisplay.SentDetail` is used as a method group** in the existing `SentDetail_ShouldPreferCorrectionThenMail` (`.Select(TaxFilingDisplay.SentDetail)`). If the page code adds a `form` parameter, even an optional one, that line stops compiling. Use a new overload or a new method name, or edit that test (§3.9).
4. **`/__test/login` sets no bearer token** (the Filing fixture says so). The mock API cannot check `Tax.EnterPay` for the Pay specs. The permission rule there is the website's own policy. The mock still answers a plain 403 when a token has a permission list without `Tax.EnterPay`, and through a control endpoint.
5. **Browser-side request spying cannot see API calls.** Blazor Server calls the API from the server. So "the rate helper sends no request" and "start from last year stores nothing" need a write counter on the mock. I added `GET /__mock/tax-pay/writes?year=`.
6. **The e2e sidebar assertions break when Pay is added:** `ManagementPortal.spec.ts` lines 153 and 175 and `TaxFiling.spec.ts` line 176 (§5.1).
7. **Phase 1 names the factory `GetTaxPayResponseFactory`.** The type is `TaxPayResponse`, and the skill and repo rule is `<Type>Factory`. I used `TaxPayResponseFactory`. Align the Phase 1 plan.
8. **Public factories cannot take the internal SmartEnums** (`TaxPayEntrySource`, `TaxPayCountGap`). The response factories take the contract strings (`TaxPayEntrySourceValues`, `TaxPayCountGapValues`) instead.
9. **`Task<IApiResponse<T>>` invariance:** the host's `Setup*` methods take `Func<Task<IApiResponse<T>>>`. A lambda that returns `Task.FromResult(...)` must produce the interface type, which `host.Ok(...)` does.
10. **`TaxYearBounds.MinYear` is 2000.** The start-from-last-year boundary test uses `?year=2000`.
11. **The TaxFilingHost `Review()` and `SetupReviewAnswers` hard-code MISC**, and `FilingReviewResponseFactory.Create(int? taxYear)` has no form parameter (verified). Edits are in §3.7 and §0b.

### Test code: Factories I rely on (drafts; contract types from the Phase 1 plan)

Following the `test-factory-generator` skill. `SeededFaker.Create(seed)` is verified (internal, in `Neba.TestFactory`).

```csharp
// tests/Neba.TestFactory/TaxReporting/TaxPayAmountResponseFactory.cs
using Bogus;

using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.TestFactory.TaxReporting;

public static class TaxPayAmountResponseFactory
{
    public const string ValidBowlerName = "Kowalski, Pat";
    public const decimal ValidAmount = 4_800m;
    public const int ValidEntryCountWhenSet = 100;
    public const bool ValidIsCountChanged = false;
    public const string ValidEnteredByName = "Dana Reyes";
    public const uint ValidVersion = 1;
    public const bool ValidCanBeChosen = true;
    public const bool ValidNeedsCorrection = false;
    public static readonly DateTimeOffset ValidEnteredAtUtc = new(2027, 1, 9, 19, 14, 0, TimeSpan.Zero);

    public static TaxPayAmountResponse Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        decimal? amount = null,
        int? entryCountWhenSet = null,
        bool? isCountChanged = null,
        string? enteredByName = null,
        DateTimeOffset? enteredAtUtc = null,
        uint? version = null,
        bool? canBeChosen = null,
        string? returnStatus = null,
        bool? needsCorrection = null)
        => new()
        {
            BowlerId = (bowlerId ?? BowlerId.New()).Value.ToString(),
            BowlerName = bowlerName ?? ValidBowlerName,
            Amount = amount ?? ValidAmount,
            EntryCountWhenSet = entryCountWhenSet ?? ValidEntryCountWhenSet,
            IsCountChanged = isCountChanged ?? ValidIsCountChanged,
            EnteredByName = enteredByName ?? ValidEnteredByName,
            EnteredAtUtc = enteredAtUtc ?? ValidEnteredAtUtc,
            Version = version ?? ValidVersion,
            CanBeChosen = canBeChosen ?? ValidCanBeChosen,
            ReturnStatus = returnStatus,
            NeedsCorrection = needsCorrection ?? ValidNeedsCorrection,
        };

    // Correlation: one distinct bowler per row; the amount is whole cents; later rows were entered later.
    internal static IReadOnlyCollection<TaxPayAmountResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
            amount: Math.Round(faker.Random.Decimal(100m, 9_999m), 2),
            entryCountWhenSet: faker.Random.Int(0, 200),
            enteredAtUtc: ValidEnteredAtUtc.AddMinutes(faker.Random.Int(0, 10_000)),
            version: (uint)faker.Random.Int(1, 500)))];
    }

    public static IReadOnlyCollection<TaxPayAmountResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
```

```csharp
// tests/Neba.TestFactory/TaxReporting/TaxPayResponseFactory.cs
using Neba.Api.Contracts.TaxReporting.GetTaxPay;

namespace Neba.TestFactory.TaxReporting;

public static class TaxPayResponseFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThreshold = 2_000m;      // the seeded 2026 row
    public const bool ValidIsComplete = false;
    public const string ValidCompletedByName = "Dana Reyes";
    public static readonly DateTimeOffset ValidCompletedAtUtc = new(2027, 1, 10, 14, 41, 0, TimeSpan.Zero);

    /// <summary>Pass <paramref name="noThreshold"/> for a year with no threshold row. HasMarkedAmounts follows the rows.</summary>
    public static TaxPayResponse Create(
        int? year = null,
        decimal? thresholdAmount = null,
        bool? noThreshold = null,
        bool? isComplete = null,
        string? completedByName = null,
        DateTimeOffset? completedAtUtc = null,
        IReadOnlyCollection<TaxPayAmountResponse>? amounts = null)
    {
        var complete = isComplete ?? ValidIsComplete;
        var rows = amounts ?? [];

        return new()
        {
            Year = year ?? ValidYear,
            Threshold = noThreshold == true ? null : thresholdAmount ?? ValidThreshold,
            IsComplete = complete,
            CompletedByName = complete ? completedByName ?? ValidCompletedByName : null,
            CompletedAtUtc = complete ? completedAtUtc ?? ValidCompletedAtUtc : null,
            HasMarkedAmounts = rows.Any(row => row.IsCountChanged),
            Amounts = rows,
        };
    }

    public static IReadOnlyCollection<TaxPayResponse> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(
            year: ValidYear - i,
            amounts: TaxPayAmountResponseFactory.Bogus(2, SeededFaker.Create(seed.HasValue ? seed + i : null))))];
}
```

```csharp
// tests/Neba.TestFactory/TaxReporting/TaxPayTournamentEntryResponseFactory.cs
using Bogus;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.TaxReporting;

public static class TaxPayTournamentEntryResponseFactory
{
    public const string ValidName = "Test Open";
    public const int ValidEntries = 40;
    public const string ValidSource = TaxPayEntrySourceValues.SquadScores;
    public static readonly DateOnly ValidEndDate = new(2026, 6, 14);
    public static readonly TournamentType ValidType = TournamentType.Singles;

    /// <summary>Pass <c>entries: null</c> for a Baker with no stored count.</summary>
    public static TaxPayTournamentEntryResponse Create(
        TournamentId? tournamentId = null,
        string? name = null,
        DateOnly? endDate = null,
        TournamentType? type = null,
        int? entries = ValidEntries,
        string? source = null,
        string? gap = null)
        => new()
        {
            TournamentId = (tournamentId ?? TournamentId.New()).Value.ToString(),
            Name = name ?? ValidName,
            EndDate = endDate ?? ValidEndDate,
            Type = (type ?? ValidType).Name,
            Entries = entries,
            Source = source ?? ((type ?? ValidType) == TournamentType.Baker ? TaxPayEntrySourceValues.SoftwareCheckIns : ValidSource),
            Gap = gap,
        };

    // Correlation: ids distinct, end dates inside 2026, entries 8 to 120, a Baker line uses the Software source.
    internal static IReadOnlyCollection<TaxPayTournamentEntryResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            tournamentId: new TournamentId(Ulid.BogusString(faker)),
            name: faker.Company.CompanyName(),
            endDate: new DateOnly(2026, 1, 1).AddDays(faker.Random.Int(0, 364)),
            type: faker.PickRandom(TournamentType.List.ToArray()),
            entries: faker.Random.Int(8, 120)))];
    }

    public static IReadOnlyCollection<TaxPayTournamentEntryResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
```

```csharp
// tests/Neba.TestFactory/TaxReporting/TaxPayEntryCountResponseFactory.cs
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;

namespace Neba.TestFactory.TaxReporting;

public static class TaxPayEntryCountResponseFactory
{
    public const int ValidYear = 2026;

    /// <summary>TotalEntries is the sum of the non-null Entries; IsFinal is true only when no line has a gap.</summary>
    public static TaxPayEntryCountResponse Create(
        int? year = null,
        IReadOnlyCollection<TaxPayTournamentEntryResponse>? tournaments = null)
    {
        var lines = tournaments ?? [];

        return new()
        {
            Year = year ?? ValidYear,
            TotalEntries = lines.Sum(line => line.Entries ?? 0),
            IsFinal = lines.All(line => line.Gap is null),
            Tournaments = lines,
        };
    }

    public static IReadOnlyCollection<TaxPayEntryCountResponse> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(
            year: ValidYear - i,
            tournaments: TaxPayTournamentEntryResponseFactory.Bogus(3, SeededFaker.Create(seed.HasValue ? seed + i : null))))];
}
```

```csharp
// tests/Neba.TestFactory/TaxReporting/SetTaxPayAmountResponseFactory.cs
using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;

namespace Neba.TestFactory.TaxReporting;

public static class SetTaxPayAmountResponseFactory
{
    public const decimal ValidAmount = 2_500m;
    public const int ValidEntryCountWhenSet = 100;
    public const string ValidEnteredByName = "Dana Reyes";
    public const uint ValidVersion = 2;
    public const bool ValidYearReopened = false;
    public static readonly DateTimeOffset ValidEnteredAtUtc = new(2027, 1, 10, 15, 0, 0, TimeSpan.Zero);

    public static SetTaxPayAmountResponse Create(
        decimal? amount = null, int? entryCountWhenSet = null, string? enteredByName = null,
        DateTimeOffset? enteredAtUtc = null, uint? version = null, bool? yearReopened = null)
        => new()
        {
            Amount = amount ?? ValidAmount,
            EntryCountWhenSet = entryCountWhenSet ?? ValidEntryCountWhenSet,
            EnteredByName = enteredByName ?? ValidEnteredByName,
            EnteredAtUtc = enteredAtUtc ?? ValidEnteredAtUtc,
            Version = version ?? ValidVersion,
            YearReopened = yearReopened ?? ValidYearReopened,
        };

    public static IReadOnlyCollection<SetTaxPayAmountResponse> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            amount: Math.Round(faker.Random.Decimal(100m, 9_999m), 2),
            entryCountWhenSet: faker.Random.Int(0, 200),
            version: (uint)faker.Random.Int(1, 500)))];
    }
}
```

```csharp
// tests/Neba.TestFactory/TaxReporting/MarkTaxPayCompleteResponseFactory.cs
using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;

namespace Neba.TestFactory.TaxReporting;

public static class MarkTaxPayCompleteResponseFactory
{
    public const string ValidCompletedByName = "Dana Reyes";
    public static readonly DateTimeOffset ValidCompletedAtUtc = new(2027, 1, 10, 15, 0, 0, TimeSpan.Zero);

    public static MarkTaxPayCompleteResponse Create(string? completedByName = null, DateTimeOffset? completedAtUtc = null)
        => new()
        {
            CompletedByName = completedByName ?? ValidCompletedByName,
            CompletedAtUtc = completedAtUtc ?? ValidCompletedAtUtc,
        };

    public static IReadOnlyCollection<MarkTaxPayCompleteResponse> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            completedByName: faker.Name.FullName(),
            completedAtUtc: ValidCompletedAtUtc.AddHours(i)))];
    }
}
```

Edit to `FilingReviewResponseFactory` (Phase 2 needs a form parameter):

```csharp
public static FilingReviewResponse Create(int? taxYear = null, string? form = null)
    => new()
    {
        TaxYear = taxYear ?? 2026,
        Form = form ?? TaxFormValues.Misc1099,
        SendBy = new DateOnly((taxYear ?? 2026) + 1, 1, 31),
        IrsDeadline = form == TaxFormValues.Nec1099
            ? new DateOnly((taxYear ?? 2026) + 1, 2, 1)       // only right for 2026: Jan 31, 2027 is a Sunday
            : new DateOnly((taxYear ?? 2026) + 1, 3, 31),
        // ... the rest unchanged
```

(`FilingCandidateResponseFactory` and `FilingReturnResponseFactory` get the non-required `Pay` and `CurrentPay` in Phase 1 already.)

### Test code: `TaxPayHost.cs`

```csharp
// tests/Neba.Website.Tests/Management/TaxReporting/Pay/TaxPayHost.cs
using System.Net;

using AngleSharp.Dom;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Bowlers.SearchBowlers;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;
using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management.TaxReporting.Pay;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

/// <summary>
/// Renders the Pay page against a strict ITaxReportingApi and IBowlersApi. The clock is January 10, 2027, so the
/// default year is 2026. Years, pay (empty year) and the entry count (two final tournaments, 100 entries) have defaults
/// for any year; each test replaces what it needs. Pay never asks for a two-factor code, so there is no ISecurityApi.
/// Copy and selectors marked GUESS come from the confirmed mockup or the plan, not from page code: change them here.
/// </summary>
internal sealed class TaxPayHost : IDisposable
{
    public const int Year = 2026;
    public const int LastYear = 2025;

    public const string Pat = "01JSTP00000000000000000001";
    public const string Tri = "01JSTP00000000000000000002";
    public const string Devon = "01JSTP00000000000000000003";
    public const string Luis = "01JSTP00000000000000000004";
    public const string Alex = "01JSTP00000000000000000005"; // found by the picker; has no amount yet

    public const string PatName = "Kowalski, Pat";
    public const string TriName = "Nguyen, Tri";
    public const string DevonName = "Larose, Devon";
    public const string LuisName = "Ibarra, Luis";
    public const string AlexName = "Alex Hwang";

    /// <summary>The default entry count: two final tournaments.</summary>
    public const int Total = 100;

    // Verified selectors (TaxYearPicker, ManagementPageHeader, ConfirmActionModal, NebaAutocomplete, BlockableButton).
    public const string YearPicker = "select[aria-label='Tax year']";
    public const string Header = ".page-head";
    public const string Confirm = "button.confirm-action-modal-confirm";
    public const string CancelDialog = "button.confirm-action-modal-cancel";
    public const string Option = ".neba-autocomplete-option";
    public const string BlockedReason = ".blockable-reason";

    // GUESS: ids the page code gives its fields.
    public const string PickerInput = "#pay-bowler";
    public const string AddAmountInput = "#pay-add-amount";
    public const string RateInput = "#pay-rate";

    // Button text, from the mockup (pay.js).
    public const string AddButton = "Add person";
    public const string CompleteButton = "Mark pay complete";
    public const string StartButton = "Start from last year";

    // Page wording. Source: plan "Page behavior" or the mockup.
    public const string ReloadedText = "This changed while you were working. The page was reloaded. Check it, then try again.";
    public const string NoPermissionText = "You do not have permission to do this.";
    public const string MaybeSentText = "It may or may not have gone through. Reload and check the list.";
    public const string NotFoundText = "The requested resource was not found."; // ApiExecutor's own text for any 404
    public const string AmountErrorText = "Enter an amount above $0.00."; // mockup editErr; GUESS that every entry point uses it
    public const string ReopenedText = "Pay is open again. Mark it complete when you are done.";
    public const string NotSavedYet = "Not saved yet";

    private readonly Dictionary<int, Func<Task<IApiResponse<TaxPayResponse>>>> _pay = [];
    private readonly Dictionary<int, Func<Task<IApiResponse<TaxPayEntryCountResponse>>>> _counts = [];

    public TaxPayHost(bool canEnter = true)
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var auth = Ctx.AddAuthorization();
        auth.SetAuthorized("staff");
        List<string> policies = [];
        if (canEnter) { policies.Add(Permissions.EnterTaxPay.PolicyName); }
        auth.SetPolicies([.. policies]);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(Bowlers.Object);
        Ctx.Services.AddSingleton<ToastService>();
        Ctx.Services.AddSingleton<TimeProvider>(Time);
        Ctx.Services.AddSingleton<HelpDocumentService>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        Api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(new CollectionResponse<TaxYearResponse>
            {
                Items =
                [
                    TaxYearResponseFactory.Create(year: Year, isCurrent: true),
                    TaxYearResponseFactory.Create(year: LastYear, thresholdAmount: TaxYearResponseFactory.Threshold2025, isCurrent: false),
                ],
            }));

        Api.Setup(x => x.GetTaxPayAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, CancellationToken _) =>
            {
                PayCalls.Add(year);
                return _pay.TryGetValue(year, out var answer)
                    ? answer()
                    : Task.FromResult(Ok(TaxPayResponseFactory.Create(year: year)));
            });

        Api.Setup(x => x.GetTaxPayEntryCountAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns((int year, CancellationToken _) =>
            {
                CountCalls.Add(year);
                return _counts.TryGetValue(year, out var answer)
                    ? answer()
                    : Task.FromResult(Ok(Count(year, Line("Spring Open", 40), Line("Fall Open", 60))));
            });
    }

    public BunitContext Ctx { get; } = new();
    public Mock<ITaxReportingApi> Api { get; } = new(MockBehavior.Strict);
    public Mock<IBowlersApi> Bowlers { get; } = new(MockBehavior.Strict);
    public ApiResponses Responses { get; } = new();
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2027, 1, 10, 15, 0, 0, TimeSpan.Zero));

    public List<int> PayCalls { get; } = [];
    public List<int> CountCalls { get; } = [];
    public List<(int Year, string BowlerId, SetTaxPayAmountRequest Request)> Saves { get; } = [];
    public List<(int Year, string BowlerId, uint Version)> Removes { get; } = [];
    public List<(int Year, MarkTaxPayCompleteRequest Request)> Completions { get; } = [];

    public ToastService Toasts => Ctx.Services.GetRequiredService<ToastService>();
    public NavigationManager Navigation => Ctx.Services.GetRequiredService<NavigationManager>();

    public IApiResponse<T> Ok<T>(T content)
        where T : class
        => Responses.Ok(content);

    // ---- setups -------------------------------------------------------------------------------------------------

    /// <summary>The loads of <paramref name="year"/> return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupPay(int year, params IApiResponse<TaxPayResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<TaxPayResponse>>(responses);
        _pay[year] = () => Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public void SetupPay(int year, Func<Task<IApiResponse<TaxPayResponse>>> respond) => _pay[year] = respond;

    public void SetupCount(int year, params IApiResponse<TaxPayEntryCountResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<TaxPayEntryCountResponse>>(responses);
        _counts[year] = () => Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public void SetupCount(int year, Func<Task<IApiResponse<TaxPayEntryCountResponse>>> respond) => _counts[year] = respond;

    public void SetupSearch(string term, params BowlerSearchResponse[] found)
        => Bowlers.Setup(x => x.SearchBowlersAsync(term, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Responses.Ok(new CollectionResponse<BowlerSearchResponse> { Items = found }));

    public void SetupSave(Func<Task<IApiResponse<SetTaxPayAmountResponse>>> respond)
        => Api.Setup(x => x.SetTaxPayAmountAsync(
                It.IsAny<int>(), It.IsAny<string>(), It.IsAny<SetTaxPayAmountRequest>(), It.IsAny<CancellationToken>()))
            .Returns((int year, string bowlerId, SetTaxPayAmountRequest request, CancellationToken _) =>
            {
                Saves.Add((year, bowlerId, request));
                return respond();
            });

    public void SetupSaveOk(bool yearReopened = false)
        => SetupSave(() => Task.FromResult(Ok(SetTaxPayAmountResponseFactory.Create(yearReopened: yearReopened))));

    public void SetupRemove(Func<Task<IApiResponse>> respond)
        => Api.Setup(x => x.RemoveTaxPayAmountAsync(
                It.IsAny<int>(), It.IsAny<string>(), It.IsAny<uint>(), It.IsAny<CancellationToken>()))
            .Returns((int year, string bowlerId, uint version, CancellationToken _) =>
            {
                Removes.Add((year, bowlerId, version));
                return respond();
            });

    public void SetupComplete(Func<Task<IApiResponse<MarkTaxPayCompleteResponse>>> respond)
        => Api.Setup(x => x.MarkTaxPayCompleteAsync(
                It.IsAny<int>(), It.IsAny<MarkTaxPayCompleteRequest>(), It.IsAny<CancellationToken>()))
            .Returns((int year, MarkTaxPayCompleteRequest request, CancellationToken _) =>
            {
                Completions.Add((year, request));
                return respond();
            });

    // ---- rendering ----------------------------------------------------------------------------------------------

    public IRenderedComponent<TaxPayPage> Render(string query = "?year=2026")
    {
        Navigation.NavigateTo(TaxPayModule.Route + query);
        return Ctx.Render<TaxPayPage>();
    }

    /// <summary>Renders while the address belongs to another page, as when the router has already moved on.</summary>
    public IRenderedComponent<TaxPayPage> RenderAt(string path)
    {
        Navigation.NavigateTo(path);
        return Ctx.Render<TaxPayPage>();
    }

    // ---- builders -----------------------------------------------------------------------------------------------

    public static TaxPayAmountResponse Payee(
        string id, string name, decimal amount, uint version = 1, bool changed = false, bool deceased = false,
        string? returnStatus = null, bool needsCorrection = false)
        => TaxPayAmountResponseFactory.Create(
            amount: amount, version: version, isCountChanged: changed, canBeChosen: !deceased,
            returnStatus: returnStatus, needsCorrection: needsCorrection) with
        {
            BowlerId = id,
            BowlerName = name,
        };

    public static TaxPayResponse PayFor(int year, params TaxPayAmountResponse[] amounts)
        => TaxPayResponseFactory.Create(year: year, amounts: amounts);

    public static TaxPayResponse Pay(params TaxPayAmountResponse[] amounts) => PayFor(Year, amounts);

    public static TaxPayResponse Completed(params TaxPayAmountResponse[] amounts)
        => TaxPayResponseFactory.Create(year: Year, isComplete: true, amounts: amounts);

    public static TaxPayTournamentEntryResponse Line(
        string name, int? entries, string? gap = null, TournamentType? type = null, string? source = null)
        => TaxPayTournamentEntryResponseFactory.Create(name: name, entries: entries, gap: gap, type: type, source: source);

    public static TaxPayEntryCountResponse Count(int year, params TaxPayTournamentEntryResponse[] lines)
        => TaxPayEntryCountResponseFactory.Create(year: year, tournaments: lines);

    public static TaxPayEntryCountResponse Count(params TaxPayTournamentEntryResponse[] lines) => Count(Year, lines);

    /// <summary>One final line and one not finished, one Baker with no count: not final, 40 entries.</summary>
    public static TaxPayEntryCountResponse NotFinal()
        => Count(
            Line("Spring Open", 40),
            Line("Fall Singles", 0, gap: TaxPayCountGapValues.Unfinished),
            Line("Baker Classic", null, gap: TaxPayCountGapValues.CountMissing, type: TournamentType.Baker));

    public static BowlerSearchResponse Found(string id, string name)
        => BowlerSearchResponseFactory.Create(bowlerId: id, name: name, usbcId: null);

    // ---- reading the page ---------------------------------------------------------------------------------------

    public static string Text(IRenderedComponent<TaxPayPage> cut) => string.Concat(cut.Nodes.Select(node => node.TextContent));

    public static string HeaderText(IRenderedComponent<TaxPayPage> cut) => cut.Find(Header).TextContent;

    public static IReadOnlyList<string> Alerts(IRenderedComponent<TaxPayPage> cut)
        => [.. cut.FindAll("[role=alert]").Select(alert => alert.TextContent)];

    public static IElement PeopleTable(IRenderedComponent<TaxPayPage> cut)
        => cut.FindAll("table").Single(table => table.QuerySelector("thead th")?.TextContent.Trim() == "Bowler");

    public static IElement CountTable(IRenderedComponent<TaxPayPage> cut)
        => cut.FindAll("table").Single(table => table.QuerySelector("thead th")?.TextContent.Trim() == "Ended");

    public static bool HasPeopleTable(IRenderedComponent<TaxPayPage> cut)
        => cut.FindAll("table").Any(table => table.QuerySelector("thead th")?.TextContent.Trim() == "Bowler");

    public static IElement Row(IRenderedComponent<TaxPayPage> cut, string name)
        => PeopleTable(cut).QuerySelectorAll("tbody tr").Single(row => row.TextContent.Contains(name, StringComparison.Ordinal));

    public static IReadOnlyList<string> RowNames(IRenderedComponent<TaxPayPage> cut)
        => [.. PeopleTable(cut).QuerySelectorAll("tbody tr").Select(row => row.QuerySelector("td")!.TextContent.Trim())];

    public static IElement AmountInput(IRenderedComponent<TaxPayPage> cut, string name)
        => cut.Find($"input[aria-label='Amount for {name}']");

    public static string AmountValue(IRenderedComponent<TaxPayPage> cut, string name)
        => AmountInput(cut, name).GetAttribute("value") ?? string.Empty;

    public static IElement PageButton(IRenderedComponent<TaxPayPage> cut, string text)
        => cut.FindAll("button").Single(button => button.TextContent.Trim() == text);

    public static bool IsDirty(IRenderedComponent<TaxPayPage> cut) => cut.FindComponent<DirtyFormGuard>().Instance.IsDirty;

    public static bool IsBlocked(IElement button) => button.GetAttribute("aria-disabled") == "true";

    // ---- gestures -----------------------------------------------------------------------------------------------

    public static Task ClickAsync(IRenderedComponent<TaxPayPage> cut, string text) => PageButton(cut, text).ClickAsync(new());

    public static Task ClickRowAsync(IRenderedComponent<TaxPayPage> cut, string name, string label)
        => Row(cut, name).QuerySelectorAll("button").Single(button => button.TextContent.Trim() == label).ClickAsync(new());

    public static Task TypeAsync(IRenderedComponent<TaxPayPage> cut, string selector, string text)
        => cut.Find(selector).InputAsync(new ChangeEventArgs { Value = text });

    public static Task TypeAmountAsync(IRenderedComponent<TaxPayPage> cut, string name, string text)
        => AmountInput(cut, name).InputAsync(new ChangeEventArgs { Value = text });

    public static Task ConfirmAsync(IRenderedComponent<TaxPayPage> cut) => cut.Find(Confirm).ClickAsync(new());

    public static Task CancelDialogAsync(IRenderedComponent<TaxPayPage> cut) => cut.Find(CancelDialog).ClickAsync(new());

    /// <summary>Types a search, lets the 300 ms wait pass, and picks the option with <paramref name="name"/>.</summary>
    public async Task PickAsync(IRenderedComponent<TaxPayPage> cut, string term, string name)
    {
        await cut.InvokeAsync(() => cut.Find(PickerInput).TriggerEvent("onfocus", new FocusEventArgs()));
        await cut.InvokeAsync(() => cut.Find(PickerInput).Input(term));
        Time.Advance(TimeSpan.FromMilliseconds(300));
        await cut.WaitForAssertionAsync(() => cut.FindAll(Option)
            .ShouldContain(option => option.TextContent.Contains(name, StringComparison.Ordinal)));
        await cut.FindAll(Option).First(option => option.TextContent.Contains(name, StringComparison.Ordinal)).ClickAsync(new());
    }

    public void Dispose()
    {
        Ctx.Dispose();
        Responses.Dispose();
    }
}
```

### Test code: Test classes

All new files are in `tests/Neba.Website.Tests/Management/TaxReporting/Pay/`. Every class carries `[UnitTest]` and `[Component("Website.Management.TaxPay")]`.

#### 2.1 `TaxPayDisplayTests.cs` (full)

```csharp
using System.Globalization;

using ErrorOr;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.TaxReporting.Pay;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayDisplayTests
{
    private static decimal Dec(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    [Theory(DisplayName = "An entry source should read as its label, and an unknown one as itself")]
    [InlineData(TaxPayEntrySourceValues.SquadScores, "Squad scores", TestDisplayName = "Squad scores")]
    [InlineData(TaxPayEntrySourceValues.SoftwareCheckIns, "Software check-ins (paid)", TestDisplayName = "Software check-ins")]
    [InlineData("somethingNew", "somethingNew", TestDisplayName = "Unknown")]
    public void Source_ShouldLabelSource(string source, string expected)
    {
        // Arrange
        // Act
        var label = TaxPayDisplay.Source(source);

        // Assert
        label.ShouldBe(expected);
    }

    [Theory(DisplayName = "A count gap should read as its label, and an unknown one as itself")]
    [InlineData(TaxPayCountGapValues.Unfinished, "Not finished yet", TestDisplayName = "Unfinished")]
    [InlineData(TaxPayCountGapValues.NoResults, "No results recorded", TestDisplayName = "No results")]
    [InlineData(TaxPayCountGapValues.CountMissing, "Entry count missing", TestDisplayName = "Count missing")]
    [InlineData("somethingNew", "somethingNew", TestDisplayName = "Unknown")]
    public void Gap_ShouldLabelGap(string gap, string expected)
    {
        // Arrange
        // Act
        var label = TaxPayDisplay.Gap(gap);

        // Assert
        label.ShouldBe(expected);
    }

    [Theory(DisplayName = "Entries should show a dash for no count and a grouped number otherwise")]
    [InlineData(null, "-", TestDisplayName = "No count")]
    [InlineData(0, "0", TestDisplayName = "Zero")]
    [InlineData(48, "48", TestDisplayName = "Small")]
    [InlineData(1236, "1,236", TestDisplayName = "Thousands")]
    public void Entries_ShouldShowDashOrNumber(int? entries, string expected)
    {
        // Arrange
        // Act
        var text = TaxPayDisplay.Entries(entries);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "The suggested total should be rate times entries, rounded half up to the cent")]
    [InlineData("5.50", 1236, "6798.00", TestDisplayName = "Whole result")]
    [InlineData("1.005", 1, "1.01", TestDisplayName = "Half rounds up, not to even")]
    [InlineData("0.025", 1, "0.03", TestDisplayName = "Half rounds up again")]
    [InlineData("0.333", 100, "33.30", TestDisplayName = "Rounds down below half")]
    [InlineData("5.50", 0, "0.00", TestDisplayName = "No entries")]
    public void Suggested_ShouldRoundHalfUp(string rate, int total, string expected)
    {
        // Arrange
        // Act
        var suggested = TaxPayDisplay.Suggested(Dec(rate), total);

        // Assert
        suggested.ShouldBe(Dec(expected));
    }

    [Theory(DisplayName = "An amount above zero, in whole cents, up to 9,999,999.99 should parse")]
    [InlineData("0.01", "0.01", TestDisplayName = "Smallest")]
    [InlineData("1500", "1500", TestDisplayName = "Whole dollars")]
    [InlineData("1500.5", "1500.5", TestDisplayName = "One decimal")]
    [InlineData("9999999.99", "9999999.99", TestDisplayName = "Largest")]
    [InlineData("1,234.50", "1234.50", TestDisplayName = "Thousands comma")]
    public void TryParseAmount_ShouldAccept_WhenValid(string text, string expected)
    {
        // Arrange
        // Act
        var parsed = TaxPayDisplay.TryParseAmount(text, out var amount);

        // Assert
        parsed.ShouldBeTrue();
        amount.ShouldBe(Dec(expected));
    }

    [Theory(DisplayName = "A zero, negative, over-precise, too large or unreadable amount should not parse")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Spaces")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("0.00", TestDisplayName = "Zero cents")]
    [InlineData("-5", TestDisplayName = "Negative")]
    [InlineData("12.345", TestDisplayName = "Three decimals")]
    [InlineData("9999999.995", TestDisplayName = "Three decimals at the top")]
    [InlineData("10000000", TestDisplayName = "Above the maximum")]
    [InlineData("abc", TestDisplayName = "Letters")]
    [InlineData("1e3", TestDisplayName = "Exponent")]
    [InlineData("1.2.3", TestDisplayName = "Two points")]
    public void TryParseAmount_ShouldRefuse_WhenInvalid(string text)
    {
        // Arrange
        // Act
        var parsed = TaxPayDisplay.TryParseAmount(text, out _);

        // Assert
        parsed.ShouldBeFalse();
    }

    // GUESS: TryParseAmount takes a string?. If it takes a string, this still compiles because of the pragma.
#nullable disable
    [Fact(DisplayName = "A missing amount should not parse")]
    public void TryParseAmount_ShouldRefuse_WhenNull()
    {
        // Arrange
        // Act
        var parsed = TaxPayDisplay.TryParseAmount(null, out _);

        // Assert
        parsed.ShouldBeFalse();
    }
#nullable enable

    [Theory(DisplayName = "A rate should parse when above zero, and is nothing otherwise")]
    [InlineData("5.50", "5.50", TestDisplayName = "Cents")]
    [InlineData("5", "5", TestDisplayName = "Whole")]
    [InlineData("0.125", "0.125", TestDisplayName = "Three decimals are allowed in a rate")]
    public void ParseRate_ShouldParse_WhenValid(string text, string expected)
    {
        // Arrange
        // Act
        var rate = TaxPayDisplay.ParseRate(text);

        // Assert
        rate.ShouldBe(Dec(expected));
    }

    [Theory(DisplayName = "A rate that is empty, zero, negative or not a number should be nothing")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData(" ", TestDisplayName = "Space")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("-1", TestDisplayName = "Negative")]
    [InlineData("abc", TestDisplayName = "Letters")]
    public void ParseRate_ShouldReturnNull_WhenInvalid(string text)
    {
        // Arrange
        // Act
        var rate = TaxPayDisplay.ParseRate(text);

        // Assert
        rate.ShouldBeNull();
    }

    [Fact(DisplayName = "A validation or not-found error should show its own description")]
    public void ErrorText_ShouldShowDescription_ForValidationAndNotFound()
    {
        // Arrange
        var validation = Error.Validation("TaxReporting.SetTaxPayAmount.Validation", "This bowler cannot be chosen.");
        var notFound = Error.NotFound("TaxReporting.SetTaxPayAmount.NotFound", "The requested resource was not found.");

        // Act
        var texts = new[] { validation, notFound }.Select(TaxPayDisplay.ErrorText).ToList();

        // Assert
        texts.ShouldBe(["This bowler cannot be chosen.", "The requested resource was not found."]);
    }

    [Fact(DisplayName = "A conflict should say the page was reloaded, whatever the API said")]
    public void ErrorText_ShouldSayReloaded_ForConflict()
    {
        // Arrange
        var conflict = Error.Conflict("TaxReporting.SetTaxPayAmount.Conflict", "The amount changed or was removed. Reload and try again.");

        // Act
        var text = TaxPayDisplay.ErrorText(conflict);

        // Assert
        text.ShouldBe("This changed while you were working. The page was reloaded. Check it, then try again.");
    }

    [Fact(DisplayName = "A permission refusal should say so")]
    public void ErrorText_ShouldSayNoPermission_ForPermissionRefusal()
    {
        // Arrange
        var refusal = Error.Failure(
            "TaxReporting.SetTaxPayAmount.HttpError", "An unexpected error occurred. Please try again.",
            new Dictionary<string, object> { [ApiExecutor.PermissionRefusalKey] = true });

        // Act
        var text = TaxPayDisplay.ErrorText(refusal);

        // Assert
        text.ShouldBe("You do not have permission to do this.");
    }

    [Fact(DisplayName = "Any other failure should say it may or may not have gone through")]
    public void ErrorText_ShouldSayMaybeSent_ForOtherFailures()
    {
        // Arrange
        var failure = Error.Failure("TaxReporting.SetTaxPayAmount.HttpError", "An unexpected error occurred. Please try again.");
        var unauthorized = Error.Unauthorized("TaxReporting.SetTaxPayAmount.Unauthorized", "Your session has expired.");

        // Act
        var texts = new[] { failure, unauthorized }.Select(TaxPayDisplay.ErrorText).ToList();

        // Assert
        texts.ShouldAllBe(text => text == "It may or may not have gone through. Reload and check the list.");
    }

    [Theory(DisplayName = "The by-line should name the person and the Eastern date")]
    [InlineData("2027-01-10T03:30:00Z", "by Dana Reyes on Jan 9, 2027", TestDisplayName = "Still the day before, Eastern")]
    [InlineData("2027-01-10T15:00:00Z", "by Dana Reyes on Jan 10, 2027", TestDisplayName = "Midday")]
    [InlineData("2027-07-01T03:30:00Z", "by Dana Reyes on Jun 30, 2027", TestDisplayName = "Daylight time")]
    public void ByLine_ShouldNameWhoAndEasternDate(string utc, string expected)
    {
        // Arrange
        var at = DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture);

        // Act
        var line = TaxPayDisplay.ByLine("Dana Reyes", at);

        // Assert
        line.ShouldBe(expected);
    }
}
```

#### 2.2 `TaxPayModuleTests.cs` (full)

```csharp
using System.Security.Claims;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Management.TaxReporting.Pay;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayModuleTests
{
    private static ClaimsPrincipal User(params Permissions[] permissions)
        => new(new ClaimsIdentity(
            permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)), "Test"));

    [Fact(DisplayName = "Pay should be a registered module in the Tax Reporting group, opened by the view permission")]
    public void Catalog_ShouldRegisterTaxPay_WhenCreated()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var module = catalog.FindOwner(TaxPayModule.Route);

        // Assert
        module.ShouldBe(TaxPayModule.Module);
        module!.Name.ShouldBe("Pay");
        module.Group.ShouldBe(ManagementGroups.TaxReporting);
        module.Route.ShouldBe("/management/tax/pay");
        module.Icon.ShouldBe("payments"); // unverified in the loaded font (plan, Not verified)
        module.Permission.ShouldBe(Permissions.ViewTaxReadiness);
    }

    [Fact(DisplayName = "The Tax Reporting group should list Earnings, Pay, then 1099 Filing")]
    public void Catalog_ShouldPlacePayBetweenEarningsAndFiling()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var names = catalog.Modules.Where(module => module.Group == ManagementGroups.TaxReporting).Select(module => module.Name);

        // Assert
        names.ShouldBe(["Earnings", "Pay", "1099 Filing"]);
    }

    [Fact(DisplayName = "The page's policy should be the Tax.ViewReadiness permission's, never Tax.EnterPay")]
    public void Policy_ShouldMatchModulePermission_WhenDeclared()
    {
        // Arrange
        // Act
        const string policy = TaxPayModule.Policy;

        // Assert
        policy.ShouldBe(Permissions.ViewTaxReadiness.PolicyName);
        policy.ShouldBe(TaxPayModule.Module.Permission.PolicyName);
        policy.ShouldNotBe(Permissions.EnterTaxPay.PolicyName);
    }

    [Theory(DisplayName = "The page's address should carry the year only when given")]
    [InlineData(null, "/management/tax/pay", TestDisplayName = "No year")]
    [InlineData(2026, "/management/tax/pay?year=2026", TestDisplayName = "A year")]
    [InlineData(2025, "/management/tax/pay?year=2025", TestDisplayName = "Another year")]
    public void Href_ShouldBuildAddress(int? year, string expected)
    {
        // Arrange
        // Act
        var href = TaxPayModule.Href(year);

        // Assert
        href.ShouldBe(expected);
    }

    [Fact(DisplayName = "Each Tax Reporting address should belong to its own module, and an address that only starts like Pay to none")]
    public void FindOwner_ShouldKeepTaxModulesApart()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var owners = new[]
        {
            catalog.FindOwner("/management/tax/pay"),
            catalog.FindOwner("/management/tax/pay?year=2026"),
            catalog.FindOwner("/management/tax/filing"),
            catalog.FindOwner("/management/tax/earnings"),
            catalog.FindOwner("/management/tax/payroll"),
        };

        // Assert
        owners.ShouldBe([TaxPayModule.Module, TaxPayModule.Module, TaxFilingModule.Module, TaxEarningsModule.Module, null]);
    }

    [Fact(DisplayName = "Tax.EnterPay alone should open no module, since it opens no page")]
    public void Catalog_ShouldNotOpenAnyModule_ForEnterPayAlone()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();
        var user = User(Permissions.EnterTaxPay);

        // Act
        var visible = catalog.VisibleTo(user);

        // Assert
        visible.ShouldBeEmpty();
        catalog.AnyVisibleTo(user).ShouldBeFalse();
    }

    [Fact(DisplayName = "Tax.ViewReadiness should open Pay")]
    public void Catalog_ShouldOpenPay_ForViewReadiness()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();

        // Act
        var visible = catalog.VisibleTo(User(Permissions.ViewTaxReadiness));

        // Assert
        visible.ShouldContain(TaxPayModule.Module);
    }
}
```

#### 2.3 `TaxPayPageLoadTests.cs` (full)

```csharp
using System.Globalization;
using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Pay;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayPageLoadTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "With no year in the address the page should read pay and the entry count for the default year")]
    public void Render_ShouldLoadDefaultYear_WhenNoYearGiven()
    {
        // Arrange
        // Act
        _host.Render(query: "");

        // Assert
        _host.PayCalls.ShouldBe([2026]);
        _host.CountCalls.ShouldBe([2026]);
    }

    [Theory(DisplayName = "January to April Eastern should open the year just ended")]
    [InlineData("2027-01-01T04:59:00Z", 2026, TestDisplayName = "Still December Eastern")]
    [InlineData("2027-04-15T15:00:00Z", 2026, TestDisplayName = "April")]
    [InlineData("2027-05-01T03:59:00Z", 2026, TestDisplayName = "Still April Eastern")]
    [InlineData("2027-05-01T04:00:00Z", 2027, TestDisplayName = "May")]
    public void Render_ShouldFollowEasternMonth_WhenNoYearGiven(string utc, int expected)
    {
        // Arrange
        _host.Time.SetUtcNow(DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture));

        // Act
        _host.Render(query: "");

        // Assert
        _host.PayCalls.ShouldBe([expected]);
    }

    [Fact(DisplayName = "A year outside the tax years should say so and ask the API nothing")]
    public void Render_ShouldRefuseYear_WhenOutOfRange()
    {
        // Arrange
        // Act
        var cut = _host.Render("?year=1999");

        // Assert
        Text(cut).ShouldContain("There is no tax year 1999.");
        cut.Find("a[href='/management/tax/pay']").ShouldNotBeNull();
        cut.FindAll(YearPicker).ShouldBeEmpty();
        _host.Api.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "While the address belongs to another page nothing should load")]
    public void Render_ShouldLoadNothing_WhenAddressIsAnotherPage()
    {
        // Arrange
        // Act
        _host.RenderAt("/management/tax/earnings");

        // Assert
        _host.Api.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A page that loads should show pay, the entry count total and the status")]
    public void Render_ShouldShowPayCountAndStatus_WhenLoaded()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Pay(Payee(Pat, PatName, 4_800m), Payee(Tri, TriName, 3_150m))));

        // Act
        var cut = _host.Render();

        // Assert
        RowNames(cut).ShouldBe([PatName, TriName]);
        CountTable(cut).QuerySelector("tfoot")!.TextContent.ShouldContain("100");
        HeaderText(cut).ShouldContain("In progress");
    }

    [Fact(DisplayName = "When pay fails to load the page should say so and still show the entry count")]
    public void Render_ShouldKeepCount_WhenPayFails()
    {
        // Arrange
        _host.SetupPay(Year, _host.Responses.Failed<TaxPayResponse>(HttpStatusCode.InternalServerError));

        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("The pay page did not load");
        Alerts(cut).ShouldHaveSingleItem();
        CountTable(cut).QuerySelector("tfoot")!.TextContent.ShouldContain("100");
        HasPeopleTable(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "When the entry count fails to load the page should say so and still show pay")]
    public void Render_ShouldKeepPay_WhenCountFails()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Pay(Payee(Pat, PatName, 4_800m))));
        _host.SetupCount(Year, _host.Responses.Failed<TaxPayEntryCountResponse>(HttpStatusCode.InternalServerError));

        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("The entry count did not load");
        Alerts(cut).ShouldHaveSingleItem();
        RowNames(cut).ShouldBe([PatName]);
    }

    [Fact(DisplayName = "When the years fail to load the picker should be off and the page should still work")]
    public void Render_ShouldKeepPageWorking_WhenYearsFail()
    {
        // Arrange
        _host.Api.Setup(x => x.ListTaxYearsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<Neba.Api.Contracts.CollectionResponse<TaxYearResponse>>(HttpStatusCode.InternalServerError));
        _host.SetupPay(Year, _host.Ok(Pay(Payee(Pat, PatName, 4_800m))));

        // Act
        var cut = _host.Render();

        // Assert
        cut.Find(YearPicker).HasAttribute("disabled").ShouldBeTrue();
        RowNames(cut).ShouldBe([PatName]);
        CountTable(cut).ShouldNotBeNull();
    }

    [Fact(DisplayName = "Try again on the pay panel should read pay alone")]
    public async Task TryAgain_ShouldReloadPayOnly_WhenPayFailed()
    {
        // Arrange
        _host.SetupPay(
            Year,
            _host.Responses.Failed<TaxPayResponse>(HttpStatusCode.InternalServerError),
            _host.Ok(Pay(Payee(Pat, PatName, 4_800m))));
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, "Try again");

        // Assert
        RowNames(cut).ShouldBe([PatName]);
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.ShouldBe([Year]);
    }

    [Theory(DisplayName = "Any refusal of the pay load should show the try-again panel and never the status")]
    [InlineData(HttpStatusCode.BadRequest, TestDisplayName = "400")]
    [InlineData(HttpStatusCode.Forbidden, TestDisplayName = "403")]
    [InlineData(HttpStatusCode.InternalServerError, TestDisplayName = "500")]
    public void Render_ShouldShowTryAgain_WhenPayIsRefused(HttpStatusCode status)
    {
        // Arrange
        _host.SetupPay(Year, _host.Responses.Failed<TaxPayResponse>(status));

        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("The pay page did not load");
        Text(cut).ShouldNotContain(((int)status).ToString(CultureInfo.InvariantCulture));
        cut.FindAll("button").ShouldContain(button => button.TextContent.Trim() == "Try again");
    }

    [Fact(DisplayName = "A slow entry count should not hold up the payee list")]
    public async Task Render_ShouldShowPay_WhileCountIsSlow()
    {
        // Arrange
        var count = new TaskCompletionSource<IApiResponse<TaxPayEntryCountResponse>>();
        _host.SetupCount(Year, () => count.Task);
        _host.SetupPay(Year, _host.Ok(Pay(Payee(Pat, PatName, 4_800m))));

        // Act
        var cut = _host.Render();
        var rowsWhileWaiting = RowNames(cut);
        var tableWhileWaiting = cut.FindAll("table").Any(table => table.QuerySelector("thead th")?.TextContent.Trim() == "Ended");
        await cut.InvokeAsync(() => count.SetResult(_host.Ok(Count(Line("Spring Open", 40)))));

        // Assert
        rowsWhileWaiting.ShouldBe([PatName]);
        tableWhileWaiting.ShouldBeFalse();
        await cut.WaitForAssertionAsync(() => CountTable(cut).QuerySelector("tfoot")!.TextContent.ShouldContain("40"));
    }

    [Fact(DisplayName = "An in-progress year should show its status and the threshold")]
    public void Header_ShouldShowInProgressAndThreshold()
    {
        // Arrange
        // Act
        var cut = _host.Render();

        // Assert
        HeaderText(cut).ShouldContain("Pay for work in 2026. Threshold $2,000.00.");
        HeaderText(cut).ShouldContain("In progress");
    }

    [Fact(DisplayName = "A completed year should show Complete in the header")]
    public void Header_ShouldShowComplete_WhenYearIsComplete()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Completed(Payee(Pat, PatName, 4_800m))));

        // Act
        var cut = _host.Render();

        // Assert
        HeaderText(cut).ShouldContain("Complete");
        HeaderText(cut).ShouldNotContain("In progress");
    }

    [Fact(DisplayName = "A year with no threshold should say so in the header")]
    public void Header_ShouldSayNoThreshold_WhenNoneIsSet()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(TaxPayResponseFactory.Create(year: Year, noThreshold: true)));

        // Act
        var cut = _host.Render();

        // Assert
        HeaderText(cut).ShouldContain("No threshold set for 2026");
        HeaderText(cut).ShouldNotContain("$");
    }

    [Fact(DisplayName = "A year with no pay should say so")]
    public void Render_ShouldSayNobody_WhenYearIsEmpty()
    {
        // Arrange
        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("Nobody has pay entered for 2026.");
        HasPeopleTable(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Picking another year should go to that year's address and keep nothing else")]
    public async Task Picker_ShouldNavigate_WhenYearChanges()
    {
        // Arrange
        var cut = _host.Render();

        // Act
        await cut.Find(YearPicker).ChangeAsync(new ChangeEventArgs { Value = "2025" });

        // Assert
        _host.Navigation.Uri.ShouldEndWith("/management/tax/pay?year=2025");
    }

    [Fact(DisplayName = "The picker should list the API's years and mark the current one")]
    public void Picker_ShouldListYears()
    {
        // Arrange
        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll(YearPicker + " option").Select(option => option.TextContent).ShouldBe(["2026 (current)", "2025"]);
    }
}
```

#### 2.4 `TaxPayAddPayeeTests.cs` (full)

```csharp
using System.Net;

using Bunit;

using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Pay;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayAddPayeeTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<IRenderedComponent<TaxPayPage>> RenderPickedAsync(string amount = "2500")
    {
        _host.SetupSearch("Hwa", Found(Alex, AlexName));
        var cut = _host.Render();
        await _host.PickAsync(cut, "Hwa", AlexName);
        if (amount.Length > 0)
        {
            await TypeAsync(cut, AddAmountInput, amount);
        }

        return cut;
    }

    private static IEnumerable<string> OptionTexts(IRenderedComponent<TaxPayPage> cut)
        => cut.FindAll(Option).Select(option => option.TextContent);

    [Fact(DisplayName = "Add should send a new amount with no expected version, then reload pay only and say Saved")]
    public async Task Add_ShouldSendNewAmount_ThenReloadPayOnly()
    {
        // Arrange
        _host.SetupPay(
            Year,
            _host.Ok(Pay(Payee(Pat, PatName, 4_800m))),
            _host.Ok(Pay(Payee(Pat, PatName, 4_800m), Payee(Alex, AlexName, 2_500m, version: 7))));
        _host.SetupSaveOk();
        var cut = await RenderPickedAsync();
        var countReads = _host.CountCalls.Count;

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        var (year, bowlerId, request) = _host.Saves.ShouldHaveSingleItem();
        year.ShouldBe(Year);
        bowlerId.ShouldBe(Alex);
        request.Year.ShouldBe(Year);
        request.BowlerId.ShouldBe(Alex);
        request.Pay.Amount.ShouldBe(2_500m);
        request.Pay.ExpectedVersion.ShouldBeNull();
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.Count.ShouldBe(countReads);
        Row(cut, AlexName).TextContent.ShouldContain("$2,500.00");
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "A saved add should toast Saved with no name and no amount")]
    public async Task Add_ShouldToastWithoutNameOrAmount()
    {
        // Arrange
        _host.SetupSaveOk();
        var cut = await RenderPickedAsync();

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        var toast = _host.Toasts.Current.ShouldNotBeNull();
        toast.Title.ShouldBe("Saved");
        (toast.Title + toast.Message).ShouldNotContain("Hwang");
        (toast.Title + toast.Message).ShouldNotContain("2,500");
        (toast.Title + toast.Message).ShouldNotContain("2500");
    }

    [Fact(DisplayName = "An add that reopens a completed year should say pay is open again")]
    public async Task Add_ShouldSayYearReopened_WhenApiSaysSo()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Completed(Payee(Pat, PatName, 4_800m))), _host.Ok(Pay(Payee(Pat, PatName, 4_800m))));
        _host.SetupSaveOk(yearReopened: true);
        var cut = await RenderPickedAsync();

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        Text(cut).ShouldContain(ReopenedText);
    }

    [Theory(DisplayName = "An amount that is empty, zero, negative, over-precise, too large or unreadable should send nothing")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("-5", TestDisplayName = "Negative")]
    [InlineData("12.345", TestDisplayName = "Three decimals")]
    [InlineData("10000000", TestDisplayName = "Above the maximum")]
    [InlineData("abc", TestDisplayName = "Letters")]
    public async Task Add_ShouldSendNothing_WhenAmountIsInvalid(string amount)
    {
        // Arrange
        var cut = await RenderPickedAsync(amount);

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        _host.Saves.ShouldBeEmpty();
        _host.PayCalls.ShouldBe([Year]);
    }

    [Fact(DisplayName = "Add with no bowler chosen should send nothing")]
    public async Task Add_ShouldSendNothing_WhenNoBowlerIsChosen()
    {
        // Arrange
        var cut = _host.Render();
        await TypeAsync(cut, AddAmountInput, "2500");

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        _host.Saves.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A chosen bowler should show as a chip with a way to choose another")]
    public async Task Pick_ShouldShowChip_ThenChooseAnotherShouldClearIt()
    {
        // Arrange
        var cut = await RenderPickedAsync(amount: "");
        var chipText = Text(cut);

        // Act
        await cut.FindAll("a, button").Single(link => link.TextContent.Trim() == "Choose another").ClickAsync(new());

        // Assert
        chipText.ShouldContain(AlexName);
        cut.FindAll(PickerInput).ShouldHaveSingleItem();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "The picker should leave out a bowler who already has an amount this year")]
    public async Task Picker_ShouldExcludePaidBowlers()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Pay(Payee(Pat, PatName, 4_800m))));
        _host.SetupSearch("Kow", Found(Pat, "Pat Kowalski"), Found(Alex, "Kowalski, Alex"));
        var cut = _host.Render();

        // Act
        await cut.InvokeAsync(() => cut.Find(PickerInput).TriggerEvent("onfocus", new Microsoft.AspNetCore.Components.Web.FocusEventArgs()));
        await cut.InvokeAsync(() => cut.Find(PickerInput).Input("Kow"));
        _host.Time.Advance(TimeSpan.FromMilliseconds(300));

        // Assert
        await cut.WaitForAssertionAsync(() => OptionTexts(cut).ShouldHaveSingleItem().ShouldContain("Kowalski, Alex"));
    }

    [Fact(DisplayName = "The add form should tell staff to add a missing bowler in the Software first")]
    public void Form_ShouldExplainMissingBowler()
    {
        // Arrange
        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("Not on the list? Add the bowler in the Software first.");
        Text(cut).ShouldContain("They appear here after the Software's bowler sync.");
    }

    [Fact(DisplayName = "The suggested amount button should fill the amount with rate times entries")]
    public async Task UseSuggested_ShouldFillAmount()
    {
        // Arrange
        var cut = await RenderPickedAsync(amount: "");
        await TypeAsync(cut, RateInput, "5.5");

        // Act
        await ClickAsync(cut, "Use suggested $550.00");

        // Assert
        decimal.Parse(cut.Find(AddAmountInput).GetAttribute("value")!, System.Globalization.CultureInfo.InvariantCulture)
            .ShouldBe(550m);
        _host.Saves.ShouldBeEmpty();
    }

    [Theory(DisplayName = "A refused save should show the right words, keep the form and not reload")]
    [InlineData(HttpStatusCode.UnprocessableEntity, "This bowler cannot be chosen.", TestDisplayName = "422 shows the API's words")]
    [InlineData(HttpStatusCode.NotFound, NotFoundText, TestDisplayName = "404 shows the executor's own text")]
    [InlineData(HttpStatusCode.Forbidden, NoPermissionText, TestDisplayName = "403 says no permission")]
    [InlineData(HttpStatusCode.InternalServerError, MaybeSentText, TestDisplayName = "500 says it may have gone through")]
    public async Task Add_ShouldShowError_WhenSaveIsRefused(HttpStatusCode status, string expected)
    {
        // Arrange
        _host.SetupSave(() => status is HttpStatusCode.Forbidden or HttpStatusCode.InternalServerError
            ? Task.FromResult(_host.Responses.Failed<SetTaxPayAmountResponse>(status))
            : _host.Responses.ProblemAsync<SetTaxPayAmountResponse>(status, "This bowler cannot be chosen."));
        var cut = await RenderPickedAsync();

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(expected, StringComparison.Ordinal));
        Text(cut).ShouldContain(AlexName);
        cut.Find(AddAmountInput).GetAttribute("value").ShouldBe("2500");
        _host.PayCalls.ShouldBe([Year]);
        _host.Saves.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A 409 on add should reload both reads, drop the form, say so, and never resend")]
    public async Task Add_ShouldReloadEverything_WhenSaveConflicts()
    {
        // Arrange
        _host.SetupSave(() => _host.Responses.ProblemAsync<SetTaxPayAmountResponse>(
            HttpStatusCode.Conflict, "This bowler already has an amount for the year. Reload and change it."));
        var cut = await RenderPickedAsync();

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(ReloadedText, StringComparison.Ordinal));
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.ShouldBe([Year, Year]);
        cut.FindAll(PickerInput).ShouldHaveSingleItem();
        IsDirty(cut).ShouldBeFalse();
        _host.Saves.Count.ShouldBe(1);
    }
}
```

#### 2.5 `TaxPayEditRemoveTests.cs` (full)

```csharp
using System.Globalization;
using System.Net;

using Microsoft.AspNetCore.Components.Web;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;
using Neba.TestFactory.Attributes;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayEditRemoveTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    // Pat 4,800 (version 3); Tri 3,150 (version 5) with a filed 1099-NEC; Devon 2,400 (version 2) who has died.
    private static TaxPayResponse Rows()
        => Pay(
            Payee(Pat, PatName, 4_800m, version: 3),
            Payee(Tri, TriName, 3_150m, version: 5, returnStatus: TaxReturnStatusValues.Filed),
            Payee(Devon, DevonName, 2_400m, version: 2, deceased: true));

    private Microsoft.AspNetCore.Components.Web.FocusEventArgs? _unused;

    private Bunit.IRenderedComponent<Neba.Website.Server.Management.TaxReporting.Pay.TaxPayPage> RenderRows()
    {
        _host.SetupPay(Year, _host.Ok(Rows()));
        return _host.Render();
    }

    [Fact(DisplayName = "Edit should open the row's amount in an input and send nothing")]
    public async Task Edit_ShouldOpenInput_WithSavedAmount()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await ClickRowAsync(cut, PatName, "Edit");

        // Assert
        decimal.Parse(AmountValue(cut, PatName), CultureInfo.InvariantCulture).ShouldBe(4_800m);
        IsDirty(cut).ShouldBeFalse();
        _host.Saves.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Saving an edit should send the row's version and the new amount, reload pay and say Saved")]
    public async Task Edit_ShouldSendVersion_ThenReload()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Rows()), _host.Ok(Pay(Payee(Pat, PatName, 5_000m, version: 4))));
        _host.SetupSaveOk();
        var cut = _host.Render();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, "5000");
        var countReads = _host.CountCalls.Count;

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        var (year, bowlerId, request) = _host.Saves.ShouldHaveSingleItem();
        year.ShouldBe(Year);
        bowlerId.ShouldBe(Pat);
        request.Pay.Amount.ShouldBe(5_000m);
        request.Pay.ExpectedVersion.ShouldBe(3u);
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.Count.ShouldBe(countReads);
        Row(cut, PatName).TextContent.ShouldContain("$5,000.00");
        IsDirty(cut).ShouldBeFalse();
        _host.Toasts.Current.ShouldNotBeNull().Title.ShouldBe("Saved");
    }

    [Fact(DisplayName = "Saving the same amount again should still send it, so a marked amount can be confirmed")]
    public async Task Edit_ShouldSendSameAmount_WhenMarked()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Pay(Payee(Pat, PatName, 4_800m, version: 3, changed: true))));
        _host.SetupSaveOk();
        var cut = _host.Render();
        await ClickRowAsync(cut, PatName, "Edit");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        var (_, _, request) = _host.Saves.ShouldHaveSingleItem();
        request.Pay.Amount.ShouldBe(4_800m);
        request.Pay.ExpectedVersion.ShouldBe(3u);
    }

    [Fact(DisplayName = "Cancel should close the editor, keep the saved amount and send nothing")]
    public async Task Cancel_ShouldSendNothing()
    {
        // Arrange
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, "9999");

        // Act
        await ClickRowAsync(cut, PatName, "Cancel");

        // Assert
        cut.FindAll("input[aria-label='Amount for Kowalski, Pat']").ShouldBeEmpty();
        Row(cut, PatName).TextContent.ShouldContain("$4,800.00");
        IsDirty(cut).ShouldBeFalse();
        _host.Saves.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Escape should close the editor and send nothing")]
    public async Task Escape_ShouldSendNothing()
    {
        // Arrange
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, "9999");

        // Act
        await AmountInput(cut, PatName).KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        // Assert
        cut.FindAll("input[aria-label='Amount for Kowalski, Pat']").ShouldBeEmpty();
        _host.Saves.ShouldBeEmpty();
    }

    [Theory(DisplayName = "An edit that is empty, zero, over-precise or too large should send nothing and say why")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("12.345", TestDisplayName = "Three decimals")]
    [InlineData("10000000", TestDisplayName = "Above the maximum")]
    public async Task Edit_ShouldSendNothing_WhenAmountIsInvalid(string text)
    {
        // Arrange
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, text);

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        _host.Saves.ShouldBeEmpty();
        Row(cut, PatName).TextContent.ShouldContain(AmountErrorText);
    }

    [Fact(DisplayName = "Remove should ask first, then send the row's version, reload pay and drop the row")]
    public async Task Remove_ShouldSendVersion_AfterConfirm()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Rows()), _host.Ok(Pay(Payee(Tri, TriName, 3_150m, version: 5))));
        _host.SetupRemove(() => Task.FromResult(_host.Responses.Accepted()));
        var cut = _host.Render();

        // Act
        await ClickRowAsync(cut, PatName, "Remove");
        var asked = Text(cut);
        var sentBeforeConfirm = _host.Removes.Count;
        await ConfirmAsync(cut);

        // Assert
        asked.ShouldContain("Remove this amount?");
        sentBeforeConfirm.ShouldBe(0);
        _host.Removes.ShouldHaveSingleItem().ShouldBe((Year, Pat, 3u));
        RowNames(cut).ShouldBe([TriName]);
    }

    [Fact(DisplayName = "Cancelling the remove dialog should send nothing and keep the row")]
    public async Task Remove_ShouldSendNothing_WhenCancelled()
    {
        // Arrange
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        await CancelDialogAsync(cut);

        // Assert
        _host.Removes.ShouldBeEmpty();
        RowNames(cut).ShouldContain(PatName);
    }

    [Fact(DisplayName = "The remove dialog should warn only when a 1099-NEC was already sent")]
    public async Task Remove_ShouldWarn_OnlyWhenReturnWasSent()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await ClickRowAsync(cut, TriName, "Remove");
        var sent = Text(cut);
        await CancelDialogAsync(cut);
        await ClickRowAsync(cut, PatName, "Remove");
        var notSent = Text(cut);

        // Assert
        sent.ShouldContain("A 1099-NEC was already sent for this bowler. Removing the amount will mark it for correction.");
        notSent.ShouldNotContain("A 1099-NEC was already sent");
    }

    [Fact(DisplayName = "A failed remove should say it may or may not have gone through and keep the row")]
    public async Task Remove_ShouldShowError_WhenItFails()
    {
        // Arrange
        _host.SetupRemove(() => Task.FromResult(_host.Responses.FailedWrite(HttpStatusCode.InternalServerError)));
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        await ConfirmAsync(cut);

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(MaybeSentText, StringComparison.Ordinal));
        RowNames(cut).ShouldContain(PatName);
        _host.Removes.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A 409 on an edit should reload both reads, close every editor, say so and never resend")]
    public async Task Edit_ShouldReloadEverything_WhenSaveConflicts()
    {
        // Arrange
        _host.SetupSave(() => _host.Responses.ProblemAsync<SetTaxPayAmountResponse>(
            HttpStatusCode.Conflict, "The amount changed or was removed. Reload and try again."));
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await ClickRowAsync(cut, TriName, "Edit");
        await TypeAmountAsync(cut, PatName, "5000");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(ReloadedText, StringComparison.Ordinal));
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.ShouldBe([Year, Year]);
        cut.FindAll("input[aria-label^='Amount for']").ShouldBeEmpty();
        IsDirty(cut).ShouldBeFalse();
        _host.Saves.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A 409 on a remove should reload both reads, close every editor and say so")]
    public async Task Remove_ShouldReloadEverything_WhenItConflicts()
    {
        // Arrange
        _host.SetupRemove(() => Task.FromResult(_host.Responses.ProblemWriteAsync(
            HttpStatusCode.Conflict, "The amount changed or was removed. Reload and try again.").GetAwaiter().GetResult()));
        var cut = RenderRows();
        await ClickRowAsync(cut, TriName, "Edit");
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        await ConfirmAsync(cut);

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(ReloadedText, StringComparison.Ordinal));
        _host.PayCalls.ShouldBe([Year, Year]);
        _host.CountCalls.ShouldBe([Year, Year]);
        cut.FindAll("input[aria-label^='Amount for']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A bowler who has since died should show the tag and still be editable and removable")]
    public async Task Deceased_ShouldStillBeEditableAndRemovable()
    {
        // Arrange
        _host.SetupSaveOk();
        _host.SetupRemove(() => Task.FromResult(_host.Responses.Accepted()));
        var cut = RenderRows();
        var tag = Row(cut, DevonName).TextContent;

        // Act
        await ClickRowAsync(cut, DevonName, "Edit");
        await TypeAmountAsync(cut, DevonName, "2600");
        await ClickRowAsync(cut, DevonName, "Save");
        await ClickRowAsync(cut, DevonName, "Remove");
        await ConfirmAsync(cut);

        // Assert
        tag.ShouldContain("Deceased");
        _host.Saves.ShouldHaveSingleItem().Request.Pay.ExpectedVersion.ShouldBe(2u);
        _host.Removes.ShouldHaveSingleItem().Version.ShouldBe(2u);
    }
}
```

Remove the two helper lines marked as unused when pasting: the `_unused` field is a leftover from drafting. Also, `Remove_ShouldReloadEverything_WhenItConflicts` blocks on `.GetAwaiter().GetResult()` inside a `Task.FromResult`. Replace it with `_host.SetupRemove(() => _host.Responses.ProblemWriteAsync(HttpStatusCode.Conflict, "..."))`, which already returns `Task<IApiResponse>`.

#### 2.6 `TaxPayCompletionTests.cs` (full)

```csharp
using System.Net;

using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayCompletionTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    private void SetupCompleteOk()
        => _host.SetupComplete(() => Task.FromResult(_host.Ok(MarkTaxPayCompleteResponseFactory.Create())));

    [Fact(DisplayName = "With no warnings Mark complete should send at once with warnings not acknowledged, then reload pay")]
    public async Task Complete_ShouldSendFalse_WhenPageSeesNoWarnings()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Pay(Payee(Pat, PatName, 4_800m))), _host.Ok(Completed(Payee(Pat, PatName, 4_800m))));
        SetupCompleteOk();
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);

        // Assert
        var (year, request) = _host.Completions.ShouldHaveSingleItem();
        year.ShouldBe(Year);
        request.Year.ShouldBe(Year);
        request.Completion.AcknowledgeWarnings.ShouldBeFalse();
        cut.FindAll(Confirm).ShouldBeEmpty();
        _host.PayCalls.ShouldBe([Year, Year]);
        HeaderText(cut).ShouldContain("Complete");
    }

    [Fact(DisplayName = "A year with nobody paid should be markable without a warning")]
    public async Task Complete_ShouldSend_WhenNobodyIsPaid()
    {
        // Arrange
        SetupCompleteOk();
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);

        // Assert
        _host.Completions.ShouldHaveSingleItem().Request.Completion.AcknowledgeWarnings.ShouldBeFalse();
    }

    [Fact(DisplayName = "A count that is not final should open the warning dialog, name each tournament, and send nothing yet")]
    public async Task Complete_ShouldWarn_WhenCountIsNotFinal()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(NotFinal()));
        SetupCompleteOk();
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);

        // Assert
        var text = Text(cut);
        text.ShouldContain("Mark pay complete with warnings?");
        text.ShouldContain("Count not final: 2 tournaments");
        text.ShouldContain("Fall Singles");
        text.ShouldContain("Baker Classic");
        _host.Completions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Marked amounts should open the warning dialog and say how many")]
    public async Task Complete_ShouldWarn_WhenAnAmountIsMarked()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(Pay(Payee(Pat, PatName, 4_800m, changed: true), Payee(Tri, TriName, 3_150m))));
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);

        // Assert
        Text(cut).ShouldContain("1 amount is marked");
        _host.Completions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Confirming the dialog should send with warnings acknowledged")]
    public async Task Complete_ShouldSendTrue_AfterConfirm()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(NotFinal()));
        SetupCompleteOk();
        var cut = _host.Render();
        await ClickAsync(cut, CompleteButton);

        // Act
        await ConfirmAsync(cut);

        // Assert
        _host.Completions.ShouldHaveSingleItem().Request.Completion.AcknowledgeWarnings.ShouldBeTrue();
        cut.FindAll(Confirm).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Cancelling the dialog should send nothing and leave the year open")]
    public async Task Complete_ShouldSendNothing_WhenDialogIsCancelled()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(NotFinal()));
        var cut = _host.Render();
        await ClickAsync(cut, CompleteButton);

        // Act
        await CancelDialogAsync(cut);

        // Assert
        _host.Completions.ShouldBeEmpty();
        HeaderText(cut).ShouldContain("In progress");
    }

    [Fact(DisplayName = "A 409 should reload both reads and never resend, and the next press should use what was reloaded")]
    public async Task Complete_ShouldReloadAndThenWarn_WhenAnyConflictHappens()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(Count(Line("Spring Open", 40))), _host.Ok(NotFinal()));
        var attempts = 0;
        _host.SetupComplete(() => ++attempts == 1
            ? _host.Responses.ProblemAsync<MarkTaxPayCompleteResponse>(
                HttpStatusCode.Conflict, "The count is not final or an amount is marked and the warnings were not acknowledged.")
            : Task.FromResult(_host.Ok(MarkTaxPayCompleteResponseFactory.Create())));
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);
        var afterConflict = (Alerts: Alerts(cut), Sent: _host.Completions.Count);
        await ClickAsync(cut, CompleteButton);
        var openedDialog = Text(cut).Contains("Count not final: 2 tournaments", StringComparison.Ordinal);
        var sentBeforeConfirm = _host.Completions.Count;
        await ConfirmAsync(cut);

        // Assert
        afterConflict.Alerts.ShouldContain(text => text.Contains(ReloadedText, StringComparison.Ordinal));
        afterConflict.Sent.ShouldBe(1);
        _host.PayCalls.ShouldBe([Year, Year, Year]);
        _host.CountCalls.ShouldBe([Year, Year, Year]);
        openedDialog.ShouldBeTrue();
        sentBeforeConfirm.ShouldBe(1);
        _host.Completions.Select(sent => sent.Request.Completion.AcknowledgeWarnings).ShouldBe([false, true]);
    }

    [Fact(DisplayName = "Mark complete should be blocked, with the reason, when the entry count did not load")]
    public async Task Complete_ShouldBeBlocked_WhenCountDidNotLoad()
    {
        // Arrange
        _host.SetupCount(Year, _host.Responses.Failed<Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount.TaxPayEntryCountResponse>(
            HttpStatusCode.InternalServerError));
        var cut = _host.Render();
        var button = PageButton(cut, CompleteButton);

        // Act
        await button.ClickAsync(new());

        // Assert
        IsBlocked(button).ShouldBeTrue();
        cut.Find(BlockedReason).TextContent.ShouldBe("The entry count did not load.");
        _host.Completions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Mark complete should be blocked while an amount is typed and not saved")]
    public async Task Complete_ShouldBeBlocked_WhenPageIsDirty()
    {
        // Arrange
        var cut = _host.Render();
        await TypeAsync(cut, AddAmountInput, "1200");
        var button = PageButton(cut, CompleteButton);

        // Act
        await button.ClickAsync(new());

        // Assert
        IsBlocked(button).ShouldBeTrue();
        cut.Find(BlockedReason).TextContent.ShouldBe("Save or cancel your open amounts first.");
        _host.Completions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Mark complete should be blocked while a save is running")]
    public async Task Complete_ShouldBeBlocked_WhileASaveRuns()
    {
        // Arrange
        var removing = new TaskCompletionSource<IApiResponse>();
        _host.SetupPay(Year, _host.Ok(Pay(Payee(Pat, PatName, 4_800m, version: 3))));
        _host.SetupRemove(() => removing.Task);
        var cut = _host.Render();
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        var running = ConfirmAsync(cut);
        var button = PageButton(cut, CompleteButton);
        var blocked = IsBlocked(button);
        var reason = cut.Find(BlockedReason).TextContent;
        await cut.InvokeAsync(() => removing.SetResult(_host.Responses.Accepted()));
        await running;

        // Assert
        blocked.ShouldBeTrue();
        reason.ShouldBe("Wait for the save to finish.");
    }

    [Fact(DisplayName = "A complete year should say who and when, say it opens again on change, and offer no button")]
    public void Complete_ShouldShowStatusLine_WhenYearIsComplete()
    {
        // Arrange
        _host.SetupPay(Year, _host.Ok(TaxPayResponseFactory.Create(
            year: Year,
            isComplete: true,
            completedByName: "Dana Reyes",
            completedAtUtc: new DateTimeOffset(2027, 1, 10, 3, 30, 0, TimeSpan.Zero),
            amounts: [Payee(Pat, PatName, 4_800m)])));

        // Act
        var cut = _host.Render();

        // Assert
        var text = Text(cut);
        text.ShouldContain("by Dana Reyes on Jan 9, 2027");
        text.ShouldContain("Changing an amount opens it again.");
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == CompleteButton);
    }

    [Theory(DisplayName = "A refused Mark complete should show the right words")]
    [InlineData(HttpStatusCode.Forbidden, NoPermissionText, TestDisplayName = "403")]
    [InlineData(HttpStatusCode.InternalServerError, MaybeSentText, TestDisplayName = "500")]
    public async Task Complete_ShouldShowError_WhenRefused(HttpStatusCode status, string expected)
    {
        // Arrange
        _host.SetupComplete(() => Task.FromResult(_host.Responses.Failed<MarkTaxPayCompleteResponse>(status)));
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, CompleteButton);

        // Assert
        Alerts(cut).ShouldContain(text => text.Contains(expected, StringComparison.Ordinal));
        _host.PayCalls.ShouldBe([Year]);
    }
}
```

#### 2.7 `TaxPayStartFromLastYearTests.cs` (full)

```csharp
using System.Net;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayStartFromLastYearTests : IDisposable
{
    private readonly List<TaxPayHost> _hosts = [];

    public void Dispose() => _hosts.ForEach(host => host.Dispose());

    private TaxPayHost Host(bool canEnter = true)
    {
        var host = new TaxPayHost(canEnter);
        _hosts.Add(host);
        return host;
    }

    // Last year: Pat 4,000 (version 9) with a filed return, Tri 3,000, and Devon who has died.
    private static void SetupLastYear(TaxPayHost host)
        => host.SetupPay(
            LastYear,
            host.Ok(PayFor(
                LastYear,
                Payee(Pat, PatName, 4_000m, version: 9, returnStatus: TaxReturnStatusValues.Filed),
                Payee(Tri, TriName, 3_000m, version: 4),
                Payee(Devon, DevonName, 2_000m, version: 2, deceased: true))));

    [Fact(DisplayName = "An empty year should offer to start from last year, and read nothing about last year until asked")]
    public void Offer_ShouldShow_WhenYearIsEmptyAndPersonMayEnter()
    {
        // Arrange
        var host = Host();

        // Act
        var cut = host.Render();

        // Assert
        PageButton(cut, StartButton).ShouldNotBeNull();
        host.PayCalls.ShouldBe([Year]);
    }

    [Fact(DisplayName = "A viewer should not be offered a starting list")]
    public void Offer_ShouldBeHidden_ForViewer()
    {
        // Arrange
        var host = Host(canEnter: false);

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == StartButton);
    }

    [Fact(DisplayName = "A year that already has amounts should not offer a starting list")]
    public void Offer_ShouldBeHidden_WhenYearHasAmounts()
    {
        // Arrange
        var host = Host();
        host.SetupPay(Year, host.Ok(Pay(Payee(Pat, PatName, 4_800m))));

        // Act
        var cut = host.Render();

        // Assert
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == StartButton);
    }

    [Fact(DisplayName = "The first tax year has no last year, so it should offer nothing and read nothing")]
    public void Offer_ShouldBeHidden_WhenLastYearIsBeforeTheFirstTaxYear()
    {
        // Arrange
        var host = Host();

        // Act
        var cut = host.Render("?year=2000");

        // Assert
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Trim() == StartButton);
        host.PayCalls.ShouldBe([2000]);
    }

    [Fact(DisplayName = "Starting should read last year, keep only bowlers who can be chosen, and show blank rows that send nothing")]
    public async Task Start_ShouldBuildBlankRows_WithoutSending()
    {
        // Arrange
        var host = Host();
        SetupLastYear(host);
        var cut = host.Render();

        // Act
        await ClickAsync(cut, StartButton);

        // Assert
        host.PayCalls.ShouldBe([Year, LastYear]);
        RowNames(cut).ShouldBe([PatName, TriName]);
        Row(cut, PatName).TextContent.ShouldContain(NotSavedYet);
        Row(cut, TriName).TextContent.ShouldContain(NotSavedYet);
        AmountValue(cut, PatName).ShouldBeEmpty();
        Text(cut).ShouldNotContain(DevonName);
        Text(cut).ShouldNotContain("$4,000.00");
        host.Saves.ShouldBeEmpty();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Saving a starter row should send an add with no version, even though last year's row had one")]
    public async Task Save_ShouldSendAdd_WithNoVersion()
    {
        // Arrange
        var host = Host();
        SetupLastYear(host);
        host.SetupPay(Year, host.Ok(Pay()), host.Ok(Pay(Payee(Pat, PatName, 4_500m, version: 1))));
        host.SetupSaveOk();
        var cut = host.Render();
        await ClickAsync(cut, StartButton);
        await TypeAmountAsync(cut, PatName, "4500");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        var (year, bowlerId, request) = host.Saves.ShouldHaveSingleItem();
        year.ShouldBe(Year);
        bowlerId.ShouldBe(Pat);
        request.Pay.Amount.ShouldBe(4_500m);
        request.Pay.ExpectedVersion.ShouldBeNull();
        Row(cut, PatName).TextContent.ShouldNotContain(NotSavedYet);
        Row(cut, TriName).TextContent.ShouldContain(NotSavedYet);
    }

    [Fact(DisplayName = "A starter row with no amount above zero should send nothing")]
    public async Task Save_ShouldSendNothing_WhenAmountIsNotAboveZero()
    {
        // Arrange
        var host = Host();
        SetupLastYear(host);
        var cut = host.Render();
        await ClickAsync(cut, StartButton);
        await TypeAmountAsync(cut, PatName, "0");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        host.Saves.ShouldBeEmpty();
        Row(cut, PatName).TextContent.ShouldContain(NotSavedYet);
    }

    [Fact(DisplayName = "Skip should drop a starter row and send nothing")]
    public async Task Skip_ShouldDropRow()
    {
        // Arrange
        var host = Host();
        SetupLastYear(host);
        var cut = host.Render();
        await ClickAsync(cut, StartButton);

        // Act
        await ClickRowAsync(cut, PatName, "Skip");

        // Assert
        RowNames(cut).ShouldBe([TriName]);
        host.Saves.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A last year with nobody paid should say so, and never block the page")]
    public async Task Start_ShouldSayNobody_WhenLastYearIsEmpty()
    {
        // Arrange
        var host = Host();
        var cut = host.Render();

        // Act
        await ClickAsync(cut, StartButton);

        // Assert
        Text(cut).ShouldContain("Nobody was paid in 2025."); // GUESS
        Alerts(cut).ShouldBeEmpty();
        cut.FindAll(PickerInput).ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A last year that fails to load should say so inline, and never block the page")]
    public async Task Start_ShouldSayItFailed_WhenLastYearFails()
    {
        // Arrange
        var host = Host();
        host.SetupPay(LastYear, host.Responses.Failed<Neba.Api.Contracts.TaxReporting.GetTaxPay.TaxPayResponse>(HttpStatusCode.InternalServerError));
        var cut = host.Render();

        // Act
        await ClickAsync(cut, StartButton);

        // Assert
        Text(cut).ShouldContain("Last year's list did not load."); // GUESS
        cut.FindAll(PickerInput).ShouldHaveSingleItem();
        Text(cut).ShouldContain("Nobody has pay entered for 2026.");
    }
}
```

#### 2.8 `TaxPayPermissionTests.cs` (full)

```csharp
using Neba.Api.Contracts.TaxReporting;
using Neba.Website.Server.Account.TwoFactor;
using Neba.TestFactory.Attributes;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayPermissionTests : IDisposable
{
    private readonly List<TaxPayHost> _hosts = [];

    public void Dispose() => _hosts.ForEach(host => host.Dispose());

    private TaxPayHost Host(bool canEnter)
    {
        var host = new TaxPayHost(canEnter);
        _hosts.Add(host);
        host.SetupPay(Year, host.Ok(Pay(Payee(Pat, PatName, 4_800m), Payee(Tri, TriName, 3_150m, returnStatus: TaxReturnStatusValues.Filed))));
        return host;
    }

    [Fact(DisplayName = "A viewer should see the amounts, the entry count and the status")]
    public void Viewer_ShouldSeeData()
    {
        // Arrange
        var host = Host(canEnter: false);

        // Act
        var cut = host.Render();

        // Assert
        RowNames(cut).ShouldBe([PatName, TriName]);
        Row(cut, PatName).TextContent.ShouldContain("$4,800.00");
        CountTable(cut).QuerySelector("tfoot")!.TextContent.ShouldContain("100");
        HeaderText(cut).ShouldContain("In progress");
    }

    [Fact(DisplayName = "A viewer should get no add form, no rate box, no edit or remove, no starting list and no Mark complete")]
    public void Viewer_ShouldGetNoWriteControls()
    {
        // Arrange
        var host = Host(canEnter: false);

        // Act
        var cut = host.Render();

        // Assert
        var buttons = cut.FindAll("button").Select(button => button.TextContent.Trim()).ToList();
        buttons.ShouldNotContain("Edit");
        buttons.ShouldNotContain("Remove");
        buttons.ShouldNotContain(AddButton);
        buttons.ShouldNotContain(CompleteButton);
        buttons.ShouldNotContain(StartButton);
        cut.FindAll(PickerInput).ShouldBeEmpty();
        cut.FindAll(AddAmountInput).ShouldBeEmpty();
        cut.FindAll(RateInput).ShouldBeEmpty();
        Text(cut).ShouldNotContain("Pay per entry");
        Text(cut).ShouldNotContain("Add a person");
        host.Bowlers.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A viewer should never make a write call, and never be dirty")]
    public void Viewer_ShouldMakeNoWriteCall()
    {
        // Arrange
        var host = Host(canEnter: false);

        // Act
        var cut = host.Render();

        // Assert
        host.Saves.ShouldBeEmpty();
        host.Removes.ShouldBeEmpty();
        host.Completions.ShouldBeEmpty();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Someone who may enter pay should get every write control")]
    public void Enterer_ShouldGetWriteControls()
    {
        // Arrange
        var host = Host(canEnter: true);

        // Act
        var cut = host.Render();

        // Assert
        var buttons = cut.FindAll("button").Select(button => button.TextContent.Trim()).ToList();
        buttons.ShouldContain("Edit");
        buttons.ShouldContain("Remove");
        buttons.ShouldContain(AddButton);
        buttons.ShouldContain(CompleteButton);
        cut.FindAll(PickerInput).ShouldHaveSingleItem();
        cut.FindAll(RateInput).ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "Pay should never ask for a two-factor code, even after a plain refusal")]
    public async Task Pay_ShouldNeverAskForCode()
    {
        // Arrange
        var host = Host(canEnter: true);
        host.SetupRemove(() => Task.FromResult(host.Responses.FailedWrite(System.Net.HttpStatusCode.Forbidden)));
        var cut = host.Render();
        await ClickRowAsync(cut, PatName, "Remove");

        // Act
        await ConfirmAsync(cut);

        // Assert
        cut.FindComponents<RecentCodeGate>().ShouldBeEmpty();
        Alerts(cut).ShouldContain(text => text.Contains(NoPermissionText, StringComparison.Ordinal));
    }
}
```

#### 2.9 `TaxPayDirtyGuardTests.cs` (full)

```csharp
using Neba.TestFactory.Attributes;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

/// <summary>
/// The page owns dirty tracking and hands it to DirtyFormGuard. A link click, browser Back and a refresh are proved
/// only in Playwright (TaxPay.spec.ts): the router is static, so bUnit cannot show a real navigation.
/// </summary>
[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayDirtyGuardTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    private Bunit.IRenderedComponent<Neba.Website.Server.Management.TaxReporting.Pay.TaxPayPage> RenderRows()
    {
        _host.SetupPay(Year, _host.Ok(Pay(Payee(Pat, PatName, 4_800m, version: 3), Payee(Tri, TriName, 3_150m, version: 5))));
        _host.SetupSearch("Hwa", Found(Alex, AlexName));
        return _host.Render();
    }

    [Fact(DisplayName = "A page that has just loaded should not be dirty")]
    public void Load_ShouldBeClean()
    {
        // Arrange
        // Act
        var cut = RenderRows();

        // Assert
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Choosing a bowler should make the page dirty, and choosing another with nothing typed should clean it")]
    public async Task Add_ShouldBeDirty_WhenBowlerIsChosen()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await _host.PickAsync(cut, "Hwa", AlexName);
        var dirtyWithBowler = IsDirty(cut);
        await cut.FindAll("a, button").Single(link => link.TextContent.Trim() == "Choose another").ClickAsync(new());

        // Assert
        dirtyWithBowler.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Typing in the add amount should make the page dirty, and emptying it should clean it")]
    public async Task Add_ShouldBeDirty_WhenAmountIsTyped()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await TypeAsync(cut, AddAmountInput, "1200");
        var dirtyWithText = IsDirty(cut);
        await TypeAsync(cut, AddAmountInput, "");

        // Assert
        dirtyWithText.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "An open editor should be clean until its text differs from the saved amount, and clean again when it matches")]
    public async Task Edit_ShouldBeDirty_OnlyWhileTextDiffers()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await ClickRowAsync(cut, PatName, "Edit");
        var cleanOnOpen = IsDirty(cut);
        await TypeAmountAsync(cut, PatName, "5000");
        var dirtyAfterTyping = IsDirty(cut);
        await TypeAmountAsync(cut, PatName, "4800");

        // Assert
        cleanOnOpen.ShouldBeTrue().ShouldBe(false.Equals(cleanOnOpen) ? true : cleanOnOpen); // replaced below
    }

    [Fact(DisplayName = "Cancelling an edit should leave the page clean")]
    public async Task Edit_ShouldBeClean_AfterCancel()
    {
        // Arrange
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, "5000");

        // Act
        await ClickRowAsync(cut, PatName, "Cancel");

        // Assert
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "A saved edit should leave the page clean before anything else happens")]
    public async Task Edit_ShouldBeClean_AfterSave()
    {
        // Arrange
        _host.SetupSaveOk();
        var cut = RenderRows();
        await ClickRowAsync(cut, PatName, "Edit");
        await TypeAmountAsync(cut, PatName, "5000");

        // Act
        await ClickRowAsync(cut, PatName, "Save");

        // Assert
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "Typed text in a starter row should make the page dirty, and skipping the row should clean it")]
    public async Task Starter_ShouldBeDirty_WhenTextIsTyped()
    {
        // Arrange
        _host.SetupPay(TaxPayHost.LastYear, _host.Ok(PayFor(LastYear, Payee(Pat, PatName, 4_000m))));
        var cut = _host.Render();
        await ClickAsync(cut, StartButton);
        var cleanWithBlankRow = IsDirty(cut);

        // Act
        await TypeAmountAsync(cut, PatName, "4500");
        var dirtyWithText = IsDirty(cut);
        await ClickRowAsync(cut, PatName, "Skip");

        // Assert
        cleanWithBlankRow.ShouldBeFalse();
        dirtyWithText.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "The rate box should never make the page dirty")]
    public async Task Rate_ShouldNeverBeDirty()
    {
        // Arrange
        var cut = RenderRows();

        // Act
        await TypeAsync(cut, RateInput, "5.50");

        // Assert
        IsDirty(cut).ShouldBeFalse();
    }

    [Fact(DisplayName = "A save that was added successfully should be clean before navigation")]
    public async Task Add_ShouldBeClean_AfterSave()
    {
        // Arrange
        _host.SetupSaveOk();
        var cut = RenderRows();
        await _host.PickAsync(cut, "Hwa", AlexName);
        await TypeAsync(cut, AddAmountInput, "2500");

        // Act
        await ClickAsync(cut, AddButton);

        // Assert
        IsDirty(cut).ShouldBeFalse();
    }
}
```

Fix the one broken assertion before pasting. The `Edit_ShouldBeDirty_OnlyWhileTextDiffers` Assert block should read:

```csharp
        // Assert
        cleanOnOpen.ShouldBeFalse();
        dirtyAfterTyping.ShouldBeTrue();
        IsDirty(cut).ShouldBeFalse();
```

(`cleanOnOpen` is the value of `IsDirty` right after opening, which must be false.)

#### 2.10 Skeletons for the rest of the Phase 2 list

Same folder, same traits. Each method has `DisplayName` and AAA comments. `host` is a `TaxPayHost`.

```csharp
// TaxPayEntryCountTests.cs   (plan group 4: the entry count panel)
[Fact(DisplayName = "Each tournament should show its end date, name, type, source and entries")]
public void Panel_ShouldListTournaments()
{ /* Arrange: Count(Line("Spring Open", 40), Line("Baker Open", 36, type: TournamentType.Baker)).
     Act: Render. Assert: CountTable rows[0] text has "Spring Open", "Squad scores", "40"; rows[1] has "Software check-ins (paid)". */ }

[Fact(DisplayName = "The total row should hold the sum of the entries")]
public void Panel_ShouldShowTotal() { /* Assert: tfoot text contains "76" (GUESS: also "entries" via Humanizer ToQuantity). */ }

[Theory(DisplayName = "The total should read as an entry or entries")]  // 1 -> "1 entry", 150 -> "150 entries"  (GUESS where Humanizer is used)
[Fact(DisplayName = "A tournament with no count should show a dash")]
public void Panel_ShouldShowDash_WhenEntriesAreNull()
{ /* Line("Baker Classic", null, gap: countMissing, type: Baker); row cell for Entries == "-" */ }

[Fact(DisplayName = "A count that is not final should name each gap tournament with its reason above the table")]
public void Panel_ShouldShowNotice_WhenCountIsNotFinal()
{ /* NotFinal(): Text contains "Count not final" and "Fall Singles (not finished yet)" and "Baker Classic (entry count missing)". Final count: no notice. */ }

[Fact(DisplayName = "A final count should show no notice")]
[Fact(DisplayName = "A gap shows under the tournament name, not in a column of its own")]
public void Panel_ShouldKeepThreeColumns()
{ /* CountTable thead th == ["Ended", "Tournament", "Entries"]; table has no class neba-data-table. */ }

[Fact(DisplayName = "The panel should say each rule once: one bowler in one squad is one entry")]  // heading "Entries in 2026" + helper text from the mockup
public void Panel_ShouldExplainTheRule() { /* Text contains "Doubles and trios count each bowler. A bowler in two squads counts twice." */ }

[Fact(DisplayName = "A reload should keep the list on screen until the new answer comes")]
public async Task Reload_ShouldKeepLines() { /* TCS for the second count; click the page's Reload; lines still shown while pending. */ }
```

```csharp
// TaxPayRateHelperTests.cs
[Fact(DisplayName = "Typing a rate should show rate times entries as the suggested total")]
public async Task Rate_ShouldShowSuggestion()
{ /* type "5.5" into RateInput; Text contains "Suggested total:" and "$550.00" (GUESS exact sentence; mockup: "Suggested total: 5.5 x 100 entries = $550.00") */ }
[Fact(DisplayName = "With no rate the box should say a rate is not saved")]      // "Type a rate to see a suggested total. It is not saved."
[Theory(DisplayName = "A rate of zero, negative or letters should show no suggestion")]
[Fact(DisplayName = "The box should be hidden when the count did not load or the total is zero")]   // mockup: viewOnly || !total
[Fact(DisplayName = "The box should be hidden from a viewer")]                    // also in the permission class
[Fact(DisplayName = "The rate should never send a request and never make the page dirty")]
public async Task Rate_ShouldSendNothing() { /* host.Saves/Removes/Completions empty, PayCalls == [Year], IsDirty false */ }
[Fact(DisplayName = "The suggestion should follow the entry count after a reload")]
[Fact(DisplayName = "The rate should offer 'Use $X' in an open editor and in a starter row, and fill the amount")]
```

```csharp
// BowlerPickerTests.cs   (the shared component, rendered inside TaxPayHost.Ctx so ApiExecutor, TimeProvider and IBowlersApi exist)
// Parameter names Id, Label, ExcludeIds, OnPicked come from the plan; their types are GUESS (IReadOnlyCollection<string>, EventCallback<BowlerSearchResponse>).
[Fact(DisplayName = "Fewer than 3 letters should send nothing and say so")]      // copy TinBowlerSearchTests.Search_ShouldSendNothing_WhenTooShort
[Fact(DisplayName = "A search should be sent once, after 300 ms")]                // copy ..._ShouldSendOnce; Time.Advance(300 ms); Invocations.Count == 1
[Fact(DisplayName = "Typing again within 300 ms should send only the later search")]
[Fact(DisplayName = "A search not yet answered should say it is searching")]
[Fact(DisplayName = "A failed search should say it is unavailable")]
[Fact(DisplayName = "ExcludeIds should leave those bowlers out of the options")]
[Fact(DisplayName = "Choosing an option should raise OnPicked with that bowler and keep the page where it is")]
[Fact(DisplayName = "An option should show the USBC id when the bowler has one")]
// TinBowlerSearchTests stays as it is (behavior unchanged); it is the regression pin for the extraction.
```

```csharp
// TaxPayRowsTests.cs   (payee extras decided in scoping: NEC return status, needs-correction note, Deceased tag, below-threshold mark)
[Fact(DisplayName = "A marked amount should show Count changed with the old and new counts")]
{ /* Payee(..., changed: true) with EntryCountWhenSet 1190 and total 100 -> "Count changed", "Entered with 1190 entries; now 100. Save again to confirm." */ }
[Theory(DisplayName = "A return should show its status label")]                    // filed, accepted, rejected, error -> TaxFilingDisplay.StatusLabel (GUESS: the Pay page reuses it)
[Fact(DisplayName = "A return that needs correction should say the filed amount differs and link to the NEC filing page")]
{ /* link href == "/management/tax/filing?year=2026&form=1099-nec" (TaxFilingModule.Href(year, "1099-nec"); G9) */ }
[Fact(DisplayName = "A deceased bowler should carry the Deceased tag")]
[Theory(DisplayName = "An amount below the threshold should say no 1099-NEC will be filed")]
{ /* threshold 2000: 650 -> "Below $2,000.00: no 1099-NEC"; 2000.00 and 4800 -> no mark */ }
[Fact(DisplayName = "With no threshold no amount should be marked below it")]      // GUESS G12
[Fact(DisplayName = "Who and when should show as the entered-by columns, in Eastern time")]
[Fact(DisplayName = "The table should carry neba-data-table, with six columns")]
{ /* PeopleTable has class neba-data-table; thead th texts == ["Bowler","Amount","Status","Entered by","Entered",""] (the last is sr-only "Actions") */ }
```

### Test code: Edits to existing test files

#### 3.1 `tests/Neba.Website.Tests/Services/ApiServicesTaxReportingClientTests.cs`

Add usings `using System.Text.Json.Nodes;` and the four Phase 1 namespaces are not needed (the calls use target-typed `new()`).

`CallAsync` gets five arms before the `_ =>` arm:

```csharp
            "GetTaxPay" => await Api.GetTaxPayAsync(Year, ct),
            "GetTaxPayEntryCount" => await Api.GetTaxPayEntryCountAsync(Year, ct),
            "SetTaxPayAmount" => await Api.SetTaxPayAmountAsync(
                Year, BowlerId,
                new() { Year = Year, BowlerId = BowlerId, Pay = new() { Amount = 1500.25m, ExpectedVersion = 7 } }, ct),
            "RemoveTaxPayAmount" => await Api.RemoveTaxPayAmountAsync(Year, BowlerId, 7, ct),
            "MarkTaxPayComplete" => await Api.MarkTaxPayCompleteAsync(
                Year, new() { Year = Year, Completion = new() { AcknowledgeWarnings = false } }, ct),
```

Add `InlineData` rows:

```csharp
// SafeCall_ShouldRetryThreeTimes (the two GETs):
    [InlineData("GetTaxPay", TestDisplayName = "Pay")]
    [InlineData("GetTaxPayEntryCount", TestDisplayName = "Entry count")]

// UnsafeCall_ShouldBeSentOnce (a DELETE is the first one; G2: DisableUnsafeRetries must cover DELETE):
    [InlineData("SetTaxPayAmount", TestDisplayName = "Save pay")]
    [InlineData("RemoveTaxPayAmount", TestDisplayName = "Remove pay")]
    [InlineData("MarkTaxPayComplete", TestDisplayName = "Mark pay complete")]

// Call_ShouldReachItsAddress:
    [InlineData("GetTaxPay", "/tax-years/2026/pay", TestDisplayName = "Pay")]
    [InlineData("GetTaxPayEntryCount", "/tax-years/2026/pay/entry-count", TestDisplayName = "Entry count")]
    [InlineData("SetTaxPayAmount", "/tax-years/2026/pay/amounts/" + BowlerId, TestDisplayName = "Save pay")]
    [InlineData("RemoveTaxPayAmount", "/tax-years/2026/pay/amounts/" + BowlerId + "?version=7", TestDisplayName = "Remove pay carries the version in the query")]
    [InlineData("MarkTaxPayComplete", "/tax-years/2026/pay/completion", TestDisplayName = "Mark pay complete")]

// FailedCall_ShouldNotLeakPrivateData (the two GETs; the writes are not in this list today):
    [InlineData("GetTaxPay", TestDisplayName = "Pay")]
    [InlineData("GetTaxPayEntryCount", TestDisplayName = "Entry count")]
```

`NetworkStub` also records bodies (change `SendAsync` to async):

```csharp
        // The body of each request sent, empty when there is none.
        public ConcurrentQueue<string> Bodies { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Enqueue(request.RequestUri?.PathAndQuery ?? string.Empty);
            Bodies.Enqueue(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            var content = new StringContent(_body, Encoding.UTF8);
            content.Headers.ContentType = new MediaTypeHeaderValue(_mediaType);

            return new HttpResponseMessage(_status) { Content = content, RequestMessage = request };
        }
```

New Fact:

```csharp
    [Fact(DisplayName = "A pay save should put the expected version inside the pay input, and leave it null for an add")]
    public async Task SetTaxPayAmount_ShouldSendExpectedVersionInsidePay()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _network.Respond(HttpStatusCode.NotFound, "application/problem+json", "{}");

        // Act
        using var edit = await Api.SetTaxPayAmountAsync(
            Year, BowlerId, new() { Year = Year, BowlerId = BowlerId, Pay = new() { Amount = 1500.25m, ExpectedVersion = 7 } }, ct);
        using var add = await Api.SetTaxPayAmountAsync(
            Year, BowlerId, new() { Year = Year, BowlerId = BowlerId, Pay = new() { Amount = 1500.25m } }, ct);

        // Assert
        var bodies = _network.Bodies.Select(body => JsonNode.Parse(body)!).ToList();
        bodies.Count.ShouldBe(2);
        bodies[0]["pay"]!["amount"]!.GetValue<decimal>().ShouldBe(1500.25m);
        bodies[0]["pay"]!["expectedVersion"]!.GetValue<uint>().ShouldBe(7u);
        bodies[1]["pay"]!["expectedVersion"].ShouldBeNull();
        bodies[0]["year"]!.GetValue<int>().ShouldBe(Year);
    }
```

Not added: a bearer-header test. This file has none today and uses no token. The plan's "bearer header" belongs to a different file.

#### 3.2 `ManagementModuleCatalogTests.cs` (the real-modules list)

```csharp
            ("Earnings", "Tax Reporting", "/management/tax/earnings", "receipt_long", Permissions.ViewTaxReadiness),
+           ("Pay", "Tax Reporting", "/management/tax/pay", "payments", Permissions.ViewTaxReadiness),
            ("1099 Filing", "Tax Reporting", "/management/tax/filing", "send", Permissions.ViewTaxReadiness),
```

#### 3.3 `Layout/ManagementSidebarTests.cs`, `Render_ShouldShowTaxReporting_WhenPersonMayViewTaxReadiness`

```csharp
-    [Fact(DisplayName = "Someone who may view tax readiness should see Tax Reporting with Earnings, before System")]
+    [Fact(DisplayName = "Someone who may view tax readiness should see Tax Reporting with Earnings, Pay and 1099 Filing, before System")]
 ...
         cut.FindAll("a").Select(link => link.GetAttribute("href"))
-            .ShouldBe(["management", "management/tax/earnings", "management/tax/filing", "management/users"]);
+            .ShouldBe(["management", "management/tax/earnings", "management/tax/pay", "management/tax/filing", "management/users"]);
         cut.Find("a[href='management/tax/earnings']").TextContent.ShouldContain("Earnings");
+        cut.Find("a[href='management/tax/pay']").TextContent.ShouldContain("Pay");
```

The fake "Pay" module in this file's constructor (`/management/pay`, group "Tax") does not collide: the real catalog is swapped in by `UseRealCatalog()`.

#### 3.4 `ManagementPortalPolicyTests.cs` (add one Fact; the waiting-work source list stays as it is: Pay has no Home line)

```csharp
    [Fact(DisplayName = "A person with only Tax.EnterPay should be refused: entering pay opens no module")]
    public async Task AccessPolicy_ShouldRefuse_WhenOnlyEnterTaxPay()
    {
        // Arrange
        var user = User([Permissions.EnterTaxPay]);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeFalse();
    }
```

#### 3.5 `ManagementPortalLockTests.cs` (add one Fact; the reflection test `PortalPages_ShouldDeclareTheirPolicy_WhenUnderPortal` already pins the page's `[Authorize]` once the module is registered)

```csharp
    [Fact(DisplayName = "The Pay page should get the Tax.ViewReadiness policy, and a page below it too")]
    public void Lock_ShouldGivePayThePolicy_WhenRealCatalogOwnsIt()
    {
        // Arrange
        // Act
        var page = Lock("/management/tax/pay", RealCatalog);
        var below = Lock("/management/tax/pay/{Id}", RealCatalog);

        // Assert
        page.ShouldHaveSingleItem().Policy.ShouldBe(Permissions.ViewTaxReadiness.PolicyName);
        below.ShouldHaveSingleItem().Policy.ShouldBe(Permissions.ViewTaxReadiness.PolicyName);
    }
```

#### 3.6 `TaxFilingModuleTests.cs`

```csharp
-    [Theory(DisplayName = "The page's address should carry the year only when given")]
-    [InlineData(null, "/management/tax/filing", TestDisplayName = "No year")]
-    [InlineData(2026, "/management/tax/filing?year=2026", TestDisplayName = "A year")]
-    public void Href_ShouldBuildAddress(int? year, string expected)
+    [Theory(DisplayName = "The page's address should carry the year and the form only when they are given and not the default")]
+    [InlineData(null, null, "/management/tax/filing", TestDisplayName = "No year")]
+    [InlineData(2026, null, "/management/tax/filing?year=2026", TestDisplayName = "A year")]
+    [InlineData(2026, TaxFormValues.Misc1099, "/management/tax/filing?year=2026", TestDisplayName = "The default form is left out")]
+    [InlineData(2026, TaxFormValues.Nec1099, "/management/tax/filing?year=2026&form=1099-nec", TestDisplayName = "NEC")]
+    [InlineData(null, TaxFormValues.Nec1099, "/management/tax/filing?form=1099-nec", TestDisplayName = "NEC with no year")]
+    public void Href_ShouldBuildAddress(int? year, string? form, string expected)
     {
         // Arrange
         // Act
-        var href = TaxFilingModule.Href(year);
+        var href = TaxFilingModule.Href(year, form);
```

Add `using Neba.Api.Contracts.TaxReporting;`. The query order `year` then `form` is a guess (G8).

#### 3.7 `TaxFilingHost.cs` (form parameter)

Add `using Neba.Api.Contracts.TaxReporting;` if missing (it is already imported). Replace the review setups and add recorders:

```csharp
    public List<int> ReviewYears { get; } = [];
    public List<string> ReviewForms { get; } = [];
    public List<int> ReadinessYears { get; } = [];

    // In the constructor, record readiness asks (a 1099-NEC page must ask none):
    Api.Setup(x => x.GetTaxYearReadinessAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync((int year, CancellationToken _) =>
        {
            ReadinessYears.Add(year);
            return Responses.Ok(TaxYearReadinessResponseFactory.Create(year: year));
        });

    /// <summary>The 1099-MISC review loads return <paramref name="reviews"/> in order, then repeat the last.</summary>
    public void SetupReviews(params FilingReviewResponse[] reviews)
        => SetupReviews(TaxFormValues.Misc1099, reviews);

    public void SetupReviews(string form, params FilingReviewResponse[] reviews)
        => SetupReviewAnswers(form, [.. reviews.Select(review => Responses.Ok(review))]);

    public void SetupReviewAnswers(params IApiResponse<FilingReviewResponse>[] responses)
        => SetupReviewAnswers(TaxFormValues.Misc1099, responses);

    public void SetupReviewAnswers(string form, params IApiResponse<FilingReviewResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<FilingReviewResponse>>(responses);
        Api.Setup(x => x.GetFilingReviewAsync(It.IsAny<int>(), form, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int year, string asked, CancellationToken _) =>
            {
                ReviewYears.Add(year);
                ReviewForms.Add(asked);
                return queue.Count > 1 ? queue.Dequeue() : queue.Peek();
            });
    }
```

`Review(...)` and two NEC builders:

```csharp
    public static FilingReviewResponse Review(
        FilingCandidateResponse[]? candidates = null,
        FilingCandidateResponse[]? blocked = null,
        LeftOutBowlerResponse[]? leftOut = null,
        FilingReturnResponse[]? returns = null,
        LatestFilingResponse? latest = null,
        bool isReady = true,
        bool isPrepareOpen = true,
        string form = TaxFormValues.Misc1099)
        => FilingReviewResponseFactory.Create(Year, form) with
        {
            SendBy = new DateOnly(2027, 1, 31),
            IrsDeadline = form == TaxFormValues.Nec1099 ? new DateOnly(2027, 2, 1) : new DateOnly(2027, 3, 31),
            AutomaticMailOn = new DateOnly(2027, 1, 25),
            IsReady = isReady,
            IsPrepareOpen = isPrepareOpen,
            Candidates = candidates ?? [],
            Blocked = blocked ?? [],
            LeftOut = leftOut ?? [],
            Returns = returns ?? [],
            LatestFiling = latest,
        };

    /// <summary>A 1099-NEC candidate: all pay, no prizes. Phase 1 sets the NEC total to the pay.</summary>
    public static FilingCandidateResponse NecCandidate(string bowlerId = Pat, string name = "Smith, Pat")
        => Candidate(bowlerId, name) with { TournamentPrizeMoney = 0m, SeriesPayouts = 0m, Pay = 2_500m };

    public static FilingReturnResponse NecReturn(string status, string bowlerId = Pat, string name = "Smith, Pat", string returnId = "01JSTR00000000000000000001")
        => Return(status, bowlerId, name, returnId) with { Pay = 2_500m };
```

The existing `Review()` set `TaxYear = Year` and `Form` directly, so the old calls keep working. Every existing MISC test stays as the regression pin.

#### 3.8 `TaxFilingPageTests.cs` additions (NEC)

```csharp
    private static readonly string Nec = TaxFormValues.Nec1099;

    [Fact(DisplayName = "With form 1099-nec in the address the page should read only the NEC review and ask for no readiness")]
    public void Render_ShouldReadOnlyNecReview_WhenFormIsNec()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(form: Nec, candidates: [NecCandidate()]));

        // Act
        var cut = host.Render("?year=2026&form=1099-nec");

        // Assert
        host.ReviewForms.ShouldBe([Nec]);
        host.ReadinessYears.ShouldBeEmpty();
        Body(cut).ShouldContain("Smith, Pat");
        cut.Find(".page-head").TextContent.ShouldContain("1099-NEC for tax year 2026");
    }

    [Theory(DisplayName = "An absent or unknown form should open 1099-MISC")]
    [InlineData("?year=2026", TestDisplayName = "Absent")]
    [InlineData("?year=2026&form=1099-xyz", TestDisplayName = "Unknown")]
    public void Render_ShouldOpenMisc_WhenFormIsAbsentOrUnknown(string query)
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate()]));

        // Act
        host.Render(query);

        // Assert
        host.ReviewForms.ShouldBe([TaxFormValues.Misc1099]);
        host.ReadinessYears.ShouldBe([2026]);
    }

    [Fact(DisplayName = "The form picker should offer both forms, show the open one, and change the address keeping the year")]
    public async Task FormPicker_ShouldSwitchForm_KeepingYear()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate()]));
        var cut = host.Render();
        var picker = cut.Find("select[aria-label='Tax form']"); // GUESS label

        // Act
        await picker.ChangeAsync(new() { Value = Nec });

        // Assert
        picker.QuerySelectorAll("option").Select(option => option.TextContent).ShouldBe(["1099-MISC", "1099-NEC"]);
        host.Navigation.Uri.ShouldEndWith("/management/tax/filing?year=2026&form=1099-nec");
    }

    [Fact(DisplayName = "Changing the year on the NEC page should keep the form")]
    public async Task YearPicker_ShouldKeepForm_OnNecPage()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(form: Nec, candidates: [NecCandidate()]));
        var cut = host.Render("?year=2026&form=1099-nec");

        // Act
        await cut.Find("select[aria-label='Tax year']").ChangeAsync(new() { Value = "2025" });

        // Assert
        host.Navigation.Uri.ShouldEndWith("/management/tax/filing?year=2025&form=1099-nec");
    }

    [Fact(DisplayName = "NEC tables should call the amount column Pay")]
    public void Render_ShouldNameAmountColumnPay_ForNec()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(form: Nec, candidates: [NecCandidate()]));

        // Act
        var cut = host.Render("?year=2026&form=1099-nec");

        // Assert
        cut.FindAll("thead th").Select(th => th.TextContent.Trim()).ShouldContain("Pay");
        cut.FindAll("thead th").Select(th => th.TextContent.Trim()).ShouldNotContain("Total");
    }

    [Fact(DisplayName = "An NEC year whose pay is not complete should say so with a link to Pay and keep Prepare off")]
    public async Task Render_ShouldBlockPrepare_WhenPayIsNotComplete()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(form: Nec, candidates: [NecCandidate()], isReady: false));
        var cut = host.Render("?year=2026&form=1099-nec");

        // Act
        var button = cut.Find("button[aria-label='Prepare 1 return']");
        await button.ClickAsync(new());

        // Assert
        Body(cut).ShouldContain("Pay for 2026 is not marked complete. Mark it complete before preparing or filing 1099-NEC returns.");
        cut.Find(".tf a[href='/management/tax/pay?year=2026']").ShouldNotBeNull();
        button.GetAttribute("aria-disabled").ShouldBe("true");
        cut.Find(".blockable-reason").TextContent.ShouldContain("Pay is not marked complete.");
    }

    [Fact(DisplayName = "An NEC year with nobody at the threshold should say so and link to Pay")]
    public void Render_ShouldSayNoPay_WhenNecHasNobody()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(form: Nec));

        // Act
        var cut = host.Render("?year=2026&form=1099-nec");

        // Assert
        Body(cut).ShouldContain("No pay at or over the threshold for 2026. See Pay.");
        cut.Find(".tf a[href='/management/tax/pay?year=2026']").ShouldNotBeNull();
    }

    [Fact(DisplayName = "The NEC deadline should show as the API gives it, February 1, 2027")]
    public void Render_ShouldShowNecDeadlineFromApi()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Nec, Review(form: Nec, candidates: [NecCandidate()]));

        // Act
        var cut = host.Render("?year=2026&form=1099-nec");

        // Assert
        cut.FindAll("ol.dates b").Select(date => date.TextContent)
            .ShouldBe(["Jan 25, 2027", "Jan 31, 2027, 10:00 AM EST", "Feb 1, 2027"]);
    }

    [Fact(DisplayName = "Changing the form should clear typed reasons")]
    public async Task FormPicker_ShouldClearReasons()
    {
        // Arrange
        var host = Host();
        host.SetupReviews(Review(candidates: [Candidate(needsReason: true)]));
        var cut = host.Render();
        await cut.Find("table input[aria-label='Reason for filing Smith, Pat without a verified address']")
            .InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Confirmed by phone." });

        // Act
        host.Navigation.NavigateTo("/management/tax/filing?year=2026&form=1099-nec");

        // Assert
        // The page keeps its reasons by (year, form); G11 is about how bUnit re-supplies the query.
        cut.FindComponent<Neba.Website.Server.Components.DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue(); // before the page reacts
    }
```

The last Fact is weak: bUnit does not re-run `OnParametersSet` on a plain `NavigateTo` for a component rendered directly. Prove "the form change clears typed reasons" in Playwright (a spec step in `TaxFilingNec.spec.ts` below), and delete this Fact if the page code does not expose a testable seam.

#### 3.9 `TaxFilingPageActionTests.cs` additions (NEC calls carry `Nec1099` in the route)

```csharp
    [Fact(DisplayName = "Prepare on the NEC page should call the NEC route")]
    public async Task Prepare_ShouldCallNecRoute_WhenFormIsNec()
    {
        // Arrange
        _host.SetupReviews(TaxFormValues.Nec1099, Review(form: TaxFormValues.Nec1099, candidates: [NecCandidate()]));
        _host.Api.Setup(x => x.PrepareTaxReturnsAsync(Year, TaxFormValues.Nec1099, It.IsAny<PrepareTaxReturnsRequest>(), It.IsAny<CancellationToken>()))
            .Returns((int _, string _, PrepareTaxReturnsRequest request, CancellationToken _) =>
            {
                _sent.Add(request);
                return AnswerAsync(HttpStatusCode.OK, PrepareTaxReturnsResponseFactory.Create() with { FilingId = FilingId, ReturnCount = 1 });
            });
        _host.SetupFilings(_host.Responses.Ok(FilingResult(TaxFilingKindValues.Prepare, TaxFilingStateValues.Running, TaxReturnStatusValues.Preparing)));
        var cut = _host.Render("?year=2026&form=1099-nec");

        // Act
        await ClickAsync(cut, "Prepare 1 return");

        // Assert
        _sent.ShouldHaveSingleItem().ShouldBeOfType<PrepareTaxReturnsRequest>().Form.ShouldBe(TaxFormValues.Nec1099);
        _host.ReviewForms.ShouldAllBe(form => form == TaxFormValues.Nec1099);
    }

    [Fact(DisplayName = "The File dialog on the NEC page should name the form")]
    public async Task File_ShouldNameForm_InDialog()
    {
        // Arrange
        _host.SetupReviews(TaxFormValues.Nec1099, Review(form: TaxFormValues.Nec1099, returns: [NecReturn(TaxReturnStatusValues.Prepared)]));
        var cut = _host.Render("?year=2026&form=1099-nec");
        await cut.Find("#filing-tab-2").ClickAsync(new());

        // Act
        await ClickAsync(cut, "File 1 return");

        // Assert
        cut.Markup.ShouldContain("File 1 1099-NEC return for 2026?"); // GUESS: the plan's example is "File 3 1099-NEC returns for 2026?"
    }
```

Also the Discard, Discard all, Mail and Correct actions on the NEC page: copy `SetupAction` with `TaxFormValues.Nec1099` in the `FileTaxReturnsAsync` and `DiscardTaxReturnDraftsAsync` setups. The `DiscardTaxReturnAsync`, `OrderMailedCopyAsync` and `MarkTaxReturnCorrectedAsync` calls take a return id, so they carry no form.

#### 3.10 `TaxFilingDisplayTests.cs` additions (G10, plus the finding in §0.3)

```csharp
    [Theory(DisplayName = "FormName should name each form as staff know it, and an unknown one as itself")]
    [InlineData(TaxFormValues.Misc1099, "1099-MISC", TestDisplayName = "MISC")]
    [InlineData(TaxFormValues.Nec1099, "1099-NEC", TestDisplayName = "NEC")]
    [InlineData("1099-new", "1099-new", TestDisplayName = "Unknown")]
    public void FormName_ShouldNameForm(string form, string expected)
    {
        // Arrange
        // Act
        var name = TaxFilingDisplay.FormName(form);

        // Assert
        name.ShouldBe(expected);
    }

    [Fact(DisplayName = "An out-of-date NEC draft should say the pay changed, with the current pay")]
    public void StaleReason_ShouldSayPayChanged_ForNec()
    {
        // Arrange
        // Act
        var text = TaxFilingDisplay.StaleReason(StaleDraftReasonValues.Amount, 2_750m, TaxFormValues.Nec1099);

        // Assert
        text.ShouldBe("Pay changed: now $2,750.00");
    }

    [Fact(DisplayName = "A sent NEC return that needs correction should say pay changed, with the current pay")]
    public void SentDetail_ShouldSayPayChanged_ForNec()
    {
        // Arrange
        var row = TaxFilingHost.NecReturn(TaxReturnStatusValues.Accepted) with { NeedsCorrection = true, CurrentPay = 2_900m };

        // Act
        var text = TaxFilingDisplay.SentDetail(row, TaxFormValues.Nec1099);

        // Assert
        text.ShouldBe("Correct in TaxBandits: pay changed to $2,900.00");
    }
```

If the page code adds `form` as an optional last parameter to `SentDetail`, edit the existing `SentDetail_ShouldPreferCorrectionThenMail` from `.Select(TaxFilingDisplay.SentDetail)` to `.Select(row => TaxFilingDisplay.SentDetail(row))`. A method group will not bind to a method with an optional parameter. The `StaleReason(reason, total)` call in `StaleReason_ShouldDescribeChange` keeps compiling.

#### 3.11 `TaxFilingWaitingWorkTests.cs` (four lines, G7)

Replace `SetupCounts`, add `SetupAllCounts`, and change the three tests that reach the count loop. `.ShouldBe(..., ignoreOrder: true)` keeps the order a guess nobody has to pin.

```csharp
    private void SetupCounts(int year, string form, int rejected = 0, int errors = 0, int changed = 0)
        => _api.Setup(x => x.GetTaxReturnCountsAsync(year, form, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(TaxReturnCountsResponseFactory.Create() with
            {
                RejectedCount = rejected,
                ErrorCount = errors,
                ChangedCount = changed,
            }));

    // Every year and form has an answer (zero), because the strict mock refuses an unset call whatever the loop order.
    private void SetupAllCounts()
    {
        foreach (var year in new[] { 2025, 2026 })
        {
            foreach (var form in TaxFormValues.All)
            {
                SetupCounts(year, form);
            }
        }
    }

    [Fact(DisplayName = "Home should count the previous and current year's returns, for each form, that need attention")]
    public async Task GetAsync_ShouldReturnALinePerYearAndForm()
    {
        // Arrange
        SetupYears();
        SetupCounts(2025, TaxFormValues.Misc1099, rejected: 1);
        SetupCounts(2025, TaxFormValues.Nec1099, errors: 1);
        SetupCounts(2026, TaxFormValues.Misc1099, rejected: 1, errors: 2, changed: 3);
        SetupCounts(2026, TaxFormValues.Nec1099, changed: 2);

        // Act
        var result = await _source.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        _source.Owner.ShouldBe(TaxFilingModule.Module);
        result.Value.Select(line => (line.Count, line.Href)).ShouldBe(
        [
            (1, "/management/tax/filing?year=2025"),
            (1, "/management/tax/filing?year=2025&form=1099-nec"),
            (6, "/management/tax/filing?year=2026"),
            (2, "/management/tax/filing?year=2026&form=1099-nec"),
        ], ignoreOrder: true);
        result.Value.Single(line => line.Href == "/management/tax/filing?year=2025").Text.ShouldBe("1099 return for 2025 needs attention");
        result.Value.Single(line => line.Href.EndsWith("2026&form=1099-nec", StringComparison.Ordinal)).Text
            .ShouldBe("1099-NEC returns for 2026 need attention"); // GUESS G7
    }

    // GetAsync_ShouldReturnError_WhenACountFails: call SetupAllCounts() first, then override
    // _api.Setup(x => x.GetTaxReturnCountsAsync(2026, TaxFormValues.Nec1099, ...)) with the 500 response.
    // Add a second Fact: the failing count is the MISC one for 2025.
    // GetAsync_ShouldReturnError_WhenNoYearIsCurrent: unchanged except the Verify, which stays valid
    //   (It.IsAny<string>() matches both forms).
```

#### 3.12 e2e sidebar assertions (they break when Pay is added)

```ts
// tests/e2e/ManagementPortal.spec.ts line 153
-    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Earnings/, /1099 Filing/]);
+    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Earnings/, /Pay/, /1099 Filing/]);
// line 175
-    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Addresses/, /Bowling Centers/, /Earnings/, /1099 Filing/]);
+    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Addresses/, /Bowling Centers/, /Earnings/, /Pay/, /1099 Filing/]);
// tests/e2e/TaxFiling.spec.ts line 176
-    await expect(menu.getByRole('link')).toHaveText([/Home/, /Earnings/, /1099 Filing/]);
+    await expect(menu.getByRole('link')).toHaveText([/Home/, /Earnings/, /Pay/, /1099 Filing/]);
```

`/Pay/` also matches "Payroll"-style text only if a link had it; none does.

### Test code: E2E mock

#### 4.1 `tests/e2e/mock-api/mock-tax-pay.ts` (new, full)

```ts
import type { IncomingMessage, ServerResponse } from 'node:http';
import { mockTaxEarnerName } from './mock-tax-reporting';

// Pay for work, for the 1099-NEC (#301). One data set per year, built on first use, changed by writes and restored by
// POST /__mock/tax-pay/reset?year=. Each spec owns its years, so the specs that run beside each other never meet:
//   2021 add, edit, remove, rate, guard (3 payees, final count, in progress)
//   2016 start from last year (empty). 2015, its last year: three payees, one of them has died
//   2019 warnings (count not final, one marked amount)
//   2010 nothing at all, and nothing the year before
//   2013 refusals: the entry count answers 400
// Any other year: no payees, a final count of 150 entries. Writes also answer 403 for a bearer token that lists
// permissions without Tax.EnterPay (the specs sign in with /__test/login, which sends none, so the website's own
// policy is the only gate there).
export const MOCK_PAY_YEAR = 2021;
export const MOCK_PAY_FOLLOW_UP_YEAR = 2016;
export const MOCK_PAY_WARNINGS_YEAR = 2019;
export const MOCK_PAY_EMPTY_YEAR = 2010;
export const MOCK_PAY_ERRORS_YEAR = 2013;
const STARTER_SOURCE_YEAR = MOCK_PAY_FOLLOW_UP_YEAR - 1;

const MAX_AMOUNT = 9_999_999.99;
const THRESHOLD = 2000;
const AT = '2027-01-09T19:14:00+00:00';
const NOW = '2027-01-10T15:00:00+00:00';
const STAFF = 'Dana Reyes';

const ulid = (tail: number) => `01JX00000000000000000${tail}`;
const bowlerId = (index: number) => ulid(50000 + index);
const tournamentId = (year: number, index: number) => ulid(80000 + (year - 2000) * 10 + index);
const nameOf = (index: number) => mockTaxEarnerName(index)!;

export const MOCK_PAY_FIRST = nameOf(0); // 4,800.00; first in name order
export const MOCK_PAY_SECOND = nameOf(1); // 3,150.00; its 1099-NEC is filed
export const MOCK_PAY_BELOW = nameOf(2); // 650.00, under the threshold
export const MOCK_PAY_DECEASED = nameOf(3); // paid last year, has since died
export const MOCK_PAY_UNFINISHED = 'Mock Fall Singles';
export const MOCK_PAY_NO_COUNT = 'Mock Baker Classic';
export const MOCK_PAY_FINAL_TOTAL = 150;

interface Tournament {
  tournamentId: string; name: string; endDate: string; type: string; entries: number | null; source: string;
  gap: string | null;
}

interface PayRow {
  bowlerId: string; bowlerName: string; amount: number; entryCountWhenSet: number; enteredByName: string;
  enteredAtUtc: string; version: number; canBeChosen: boolean; returnStatus: string | null; needsCorrection: boolean;
}

interface YearState {
  amounts: PayRow[];
  complete: { byName: string; atUtc: string } | null;
  tournaments: Tournament[];
}

function tournament(
  year: number, index: number, name: string, date: string, type: string, entries: number | null,
  extra: Partial<Tournament> = {}): Tournament {
  return {
    tournamentId: tournamentId(year, index), name, endDate: `${year}-${date}`, type, entries,
    source: type === 'Baker' ? 'softwareCheckIns' : 'squadScores', gap: null, ...extra,
  };
}

// 48 + 62 + 40 = 150
const finalTournaments = (year: number): Tournament[] => [
  tournament(year, 0, 'Mock Spring Singles', '03-13', 'Singles', 48),
  tournament(year, 1, 'Mock Summer Doubles', '06-12', 'Doubles', 62),
  tournament(year, 2, 'Mock Baker Open', '09-18', 'Baker', 40),
];

// 48 + 62 = 110; one tournament not finished, one Baker with no count.
const gapTournaments = (year: number): Tournament[] => [
  tournament(year, 0, 'Mock Spring Singles', '03-13', 'Singles', 48),
  tournament(year, 1, 'Mock Summer Doubles', '06-12', 'Doubles', 62),
  tournament(year, 2, MOCK_PAY_UNFINISHED, '10-02', 'Singles', 0, { gap: 'unfinished' }),
  tournament(year, 3, MOCK_PAY_NO_COUNT, '10-16', 'Baker', null, { gap: 'countMissing' }),
];

let versions = 100;

function row(index: number, amount: number, extra: Partial<PayRow> = {}): PayRow {
  return {
    bowlerId: bowlerId(index), bowlerName: nameOf(index), amount, entryCountWhenSet: MOCK_PAY_FINAL_TOTAL,
    enteredByName: STAFF, enteredAtUtc: AT, version: ++versions, canBeChosen: true, returnStatus: null,
    needsCorrection: false, ...extra,
  };
}

function seed(year: number): YearState {
  const state: YearState = { amounts: [], complete: null, tournaments: finalTournaments(year) };

  switch (year) {
    case MOCK_PAY_YEAR:
      state.amounts = [row(0, 4800), row(1, 3150, { returnStatus: 'filed' }), row(2, 650)];
      break;
    case STARTER_SOURCE_YEAR:
      state.amounts = [row(0, 4000), row(1, 3000), row(3, 2000, { canBeChosen: false })];
      state.complete = { byName: STAFF, atUtc: AT };
      break;
    case MOCK_PAY_WARNINGS_YEAR:
      state.tournaments = gapTournaments(year);
      state.amounts = [row(0, 2400, { entryCountWhenSet: 95 })]; // 95 was the count; now 110
      break;
    case MOCK_PAY_ERRORS_YEAR:
      state.amounts = [row(0, 1500)];
      break;
    default:
      break;
  }

  return state;
}

const years = new Map<number, YearState>();
const forbidden = new Set<number>();
const writes = new Map<number, number>();

function stateOf(year: number): YearState {
  let state = years.get(year);
  if (!state) {
    state = seed(year);
    years.set(year, state);
  }

  return state;
}

const total = (state: YearState) => state.tournaments.reduce((sum, t) => sum + (t.entries ?? 0), 0);
const isFinal = (state: YearState) => state.tournaments.every((t) => !t.gap);
const byName = (left: PayRow, right: PayRow) => left.bowlerName.localeCompare(right.bowlerName);

function payResponse(year: number): object {
  const state = stateOf(year);
  const current = total(state);
  const amounts = state.amounts.map((a) => ({ ...a, isCountChanged: a.entryCountWhenSet !== current })).sort(byName);

  return {
    year, threshold: THRESHOLD, isComplete: state.complete !== null, completedByName: state.complete?.byName ?? null,
    completedAtUtc: state.complete?.atUtc ?? null, hasMarkedAmounts: amounts.some((a) => a.isCountChanged), amounts,
  };
}

function countResponse(year: number): object {
  const state = stateOf(year);
  return { year, totalEntries: total(state), isFinal: isFinal(state), tournaments: state.tournaments };
}

export interface TaxPayMockDeps {
  readBody(req: IncomingMessage): Promise<string>;
  sendJson(res: ServerResponse, data: unknown, statusCode?: number): void;
  sendOverride(res: ServerResponse, pathname: string): boolean;
  record(key: string, body: string): void;
  bowlerName(id: string): string | undefined;
}

function sendEmpty(res: ServerResponse, status: number): true {
  res.writeHead(status);
  res.end();
  return true;
}

function sendProblem(res: ServerResponse, status: number, reason: string, name = 'generalErrors'): true {
  res.writeHead(status, { 'Content-Type': 'application/problem+json' });
  res.end(JSON.stringify({ status, errors: [{ name, reason }] }));
  return true;
}

const conflict = (res: ServerResponse, reason: string) => sendProblem(res, 409, reason);

// A token that lists permissions without Tax.EnterPay. No token (the specs' sign-in) or no list: not decided here.
function lacksEnterPay(req: IncomingMessage): boolean {
  const payload = req.headers.authorization?.split('.')[1];
  if (!payload) return false;
  const claims = JSON.parse(Buffer.from(payload, 'base64url').toString()) as { permission?: string | string[] };
  if (!claims.permission) return false;
  return !([] as string[]).concat(claims.permission).includes('Tax.EnterPay');
}

function isAmount(amount: unknown): amount is number {
  return typeof amount === 'number' && amount > 0 && amount <= MAX_AMOUNT
    && Math.abs(amount * 100 - Math.round(amount * 100)) < 1e-6;
}

// The specs' own controls, not part of the API.
function handleControl(req: IncomingMessage, res: ServerResponse, url: URL): boolean {
  const year = Number(url.searchParams.get('year'));

  if (req.method === 'POST' && url.pathname === '/__mock/tax-pay/reset') {
    years.delete(year);
    forbidden.delete(year);
    writes.delete(year);
    return sendEmpty(res, 204);
  }

  // Another tab saved the row: the version moves on, so a save with the old one is stale.
  if (req.method === 'POST' && url.pathname === '/__mock/tax-pay/bump') {
    const found = stateOf(year).amounts.find((a) => a.bowlerName === url.searchParams.get('name'));
    if (found) found.version = ++versions;
    return sendEmpty(res, 204);
  }

  // Every write in this year answers a plain 403, as an API call from someone without Tax.EnterPay does.
  if (req.method === 'POST' && url.pathname === '/__mock/tax-pay/forbid') {
    forbidden.add(year);
    return sendEmpty(res, 204);
  }

  // How many write requests reached the mock for this year: the rate box and a starting list must send none.
  if (req.method === 'GET' && url.pathname === '/__mock/tax-pay/writes') {
    return sendJsonControl(res, { writes: writes.get(year) ?? 0 });
  }

  return false;
}

function sendJsonControl(res: ServerResponse, data: object): true {
  res.writeHead(200, { 'Content-Type': 'application/json' });
  res.end(JSON.stringify(data));
  return true;
}

const PAY_ROUTE = /^\/tax-years\/(\d{4})\/pay(?:\/(entry-count|completion)|\/amounts\/([^/]+))?$/;

async function putAmount(
  req: IncomingMessage, res: ServerResponse, year: number, id: string, pathname: string,
  deps: TaxPayMockDeps): Promise<true> {
  const body = await deps.readBody(req);
  const input = JSON.parse(body) as { pay?: { amount?: unknown; expectedVersion?: number | null } };
  const amount = input.pay?.amount;
  const expected = input.pay?.expectedVersion ?? null;
  if (!isAmount(amount)) {
    return sendProblem(res, 400, 'Amount must be above zero, in whole cents, and at most 9,999,999.99.', 'pay.amount');
  }

  deps.record(`PUT ${pathname}`, body);
  const state = stateOf(year);
  const existing = state.amounts.find((a) => a.bowlerId === id);

  if (!existing && expected !== null) return conflict(res, 'The amount changed or was removed. Reload and try again.');
  if (existing && expected === null) {
    return conflict(res, 'This bowler already has an amount for the year. Reload and change it.');
  }
  if (existing && existing.version !== expected) {
    return conflict(res, 'The amount changed or was removed. Reload and try again.');
  }

  const current = total(state);
  const valueChanged = !existing || existing.amount !== amount;
  let saved = existing;

  if (existing) {
    Object.assign(existing, {
      amount, entryCountWhenSet: current, enteredByName: STAFF, enteredAtUtc: NOW, version: ++versions,
    });
  } else {
    saved = {
      bowlerId: id, bowlerName: deps.bowlerName(id) ?? 'Added Bowler', amount, entryCountWhenSet: current,
      enteredByName: STAFF, enteredAtUtc: NOW, version: ++versions, canBeChosen: true, returnStatus: null,
      needsCorrection: false,
    };
    state.amounts.push(saved);
  }

  // An add or a changed value reopens a completed year. Saving the same value does not.
  const yearReopened = valueChanged && state.complete !== null;
  if (yearReopened) state.complete = null;

  deps.sendJson(res, {
    amount, entryCountWhenSet: current, enteredByName: STAFF, enteredAtUtc: NOW, version: saved!.version, yearReopened,
  });
  return true;
}

function deleteAmount(res: ServerResponse, year: number, id: string, url: URL, deps: TaxPayMockDeps): true {
  const version = Number(url.searchParams.get('version'));
  if (!url.searchParams.has('version')) return sendProblem(res, 400, 'Version is required.', 'version');

  deps.record(`DELETE ${url.pathname}`, JSON.stringify({ version }));
  const state = stateOf(year);
  const existing = state.amounts.find((a) => a.bowlerId === id);
  if (!existing) return sendEmpty(res, 204); // already gone
  if (existing.version !== version) return conflict(res, 'The amount changed or was removed. Reload and try again.');

  state.amounts = state.amounts.filter((a) => a !== existing);
  state.complete = null;
  return sendEmpty(res, 204);
}

async function putCompletion(
  req: IncomingMessage, res: ServerResponse, year: number, pathname: string, deps: TaxPayMockDeps): Promise<true> {
  const body = await deps.readBody(req);
  deps.record(`PUT ${pathname}`, body);
  const acknowledged = (JSON.parse(body) as { completion?: { acknowledgeWarnings?: boolean } })
    .completion?.acknowledgeWarnings === true;
  const state = stateOf(year);

  if (state.complete) {
    deps.sendJson(res, { completedByName: state.complete.byName, completedAtUtc: state.complete.atUtc });
    return true;
  }

  const current = total(state);
  const hasWarnings = !isFinal(state) || state.amounts.some((a) => a.entryCountWhenSet !== current);
  if (hasWarnings && !acknowledged) {
    return conflict(res, 'The count is not final or an amount is marked. Confirm to mark the year complete.');
  }

  state.complete = { byName: STAFF, atUtc: NOW };
  deps.sendJson(res, { completedByName: STAFF, completedAtUtc: NOW });
  return true;
}

export async function handleTaxPayRequest(
  req: IncomingMessage, res: ServerResponse, url: URL, deps: TaxPayMockDeps): Promise<boolean> {
  const { pathname } = url;
  if (pathname.startsWith('/__mock/tax-pay/')) return handleControl(req, res, url);

  const match = PAY_ROUTE.exec(pathname);
  if (!match) return false;
  if (deps.sendOverride(res, pathname)) return true;

  const year = Number(match[1]);
  const part = match[2];
  const id = match[3];

  if (req.method === 'GET' && !part && !id) {
    deps.sendJson(res, payResponse(year));
    return true;
  }

  if (req.method === 'GET' && part === 'entry-count') {
    // A 4xx, never a 5xx: a 5xx is retried past the specs' timeout.
    if (year === MOCK_PAY_ERRORS_YEAR) return sendProblem(res, 400, 'The entry count could not be read.');
    deps.sendJson(res, countResponse(year));
    return true;
  }

  const isWrite = (req.method === 'PUT' && (part === 'completion' || id)) || (req.method === 'DELETE' && id);
  if (!isWrite) return sendEmpty(res, 404);

  writes.set(year, (writes.get(year) ?? 0) + 1);
  if (lacksEnterPay(req) || forbidden.has(year)) return sendEmpty(res, 403); // plain: no permission

  if (req.method === 'PUT' && id) return putAmount(req, res, year, id, pathname, deps);
  if (req.method === 'DELETE' && id) return deleteAmount(res, year, id, url, deps);
  return putCompletion(req, res, year, pathname, deps);
}
```

#### 4.2 Wiring in `tests/e2e/mock-api/mock-api-server.ts`

```ts
// next to the other imports (line ~23)
import { handleTaxPayRequest } from './mock-tax-pay';
export * from './mock-tax-pay';

// in handleRequest, right before `const handledFiling = ...` (so before handleTaxReportingRequest, which would
// also match /tax-years/{year}/...):
  const handledPay = await handleTaxPayRequest(req, res, requestUrl, {
    readBody: readRequestBody,
    sendJson: sendJsonResponse,
    sendOverride: sendMockOverrideErrorIfSet,
    record: (key, body) => lastRequestBodies.set(key, body),
    bowlerName: (id) => MOCK_BOWLER_SEARCH_RESULTS.find((bowler) => bowler.bowlerId === id)?.name,
  });
  if (handledPay) return;
```

Add `'Tax.EnterPay',` before `'Tax.File',` in the three permission lists (lines about 2876, 2908 and 2952). They are in alphabetical order. After the edit, run `CreateUser`, `EditUser` and `Users` specs, since they read these lists. No new bowler is needed: the add spec uses the existing "Nina Newcomer" (`MOCK_BOWLER_NEWCOMER_ID`). `MOCK_UPCOMING_TOURNAMENTS` stays empty.

#### 4.3 NEC changes in `tests/e2e/mock-api/mock-tax-filing.ts` (snippets; unchanged parts are left out)

```ts
// --- header comment: add -------------------------------------------------------------------------------------------
// 1099-NEC (#301). State is keyed by (form, year). Every control and route takes the form; MISC stays the default, so
// the existing specs are untouched. 2015: NEC ready, two candidates and one accepted return that needs a correction.
// 2014: NEC with pay not marked complete. Any other year: NEC with nobody (2017 is the empty year for both forms).
export const MOCK_FILING_NEC_YEAR = 2015;
export const MOCK_FILING_NEC_BLOCKED_YEAR = 2014;

type Form = 'misc' | 'nec';
const formOf = (value: string | null | undefined): Form => (value === 'nec' || value === '1099-nec' ? 'nec' : 'misc');
const keyOf = (form: Form, year: number) => `${form}:${year}`;

// NEC IRS deadline: Jan 31 of the next year, moved to the Monday when it falls on a weekend. Jan 31, 2016 is a
// Sunday and Jan 31, 2015 a Saturday. No other year's deadline is read by a spec.
const NEC_IRS_DEADLINE: Record<number, string> = { 2015: '2016-02-01', 2014: '2015-02-02' };

// --- interfaces ------------------------------------------------------------------------------------------------------
interface Candidate {
  // ... existing fields, then:
  pay: number;
}
interface Return {
  // ... existing fields, then:
  pay: number; currentPay: number | null;
}
interface YearState {
  form: Form;
  ready: boolean;
  // ... existing fields
}

// --- builders: pay defaults to 0, so a MISC row is unchanged -----------------------------------------------------------
function candidate(index: number, extra: Partial<Candidate> = {}): Candidate {
  return {
    bowlerId: bowlerId(index), bowlerName: bowlerName(index), tournamentPrizeMoney: 2500, seriesPayouts: 0, pay: 0,
    totalAmount: 2500, /* ...the rest as before... */ ...extra,
  };
}

// All pay: prizes and payouts are 0 and the total is the pay (Phase 1 sets the NEC total to the pay).
const necCandidate = (index: number, amount = 2500, extra: Partial<Candidate> = {}) =>
  candidate(index, { tournamentPrizeMoney: 0, seriesPayouts: 0, pay: amount, totalAmount: amount, ...extra });

function taxReturn(index: number, status: string, extra: Partial<Return> = {}): Return {
  return {
    // ...as before, plus:
    pay: 0, currentPay: null, ...extra,
  };
}

const necReturn = (index: number, status: string, amount = 2500, extra: Partial<Return> = {}) =>
  taxReturn(index, status, { totalAmount: amount, pay: amount, ...extra });

// --- seed(form, year) ------------------------------------------------------------------------------------------------
function seed(form: Form, year: number): YearState {
  const empty: YearState = { form, ready: true, candidates: [], blocked: [], leftOut: [], returns: [], latest: null };

  if (form === 'nec') {
    switch (year) {
      case MOCK_FILING_NEC_YEAR:
        return {
          ...empty,
          candidates: [necCandidate(0), necCandidate(1)],
          returns: [necReturn(6, 'accepted', 2500, { needsCorrection: true, currentTotalAmount: 2900, currentPay: 2900 })],
        };
      case MOCK_FILING_NEC_BLOCKED_YEAR:
        return { ...empty, ready: false, candidates: [necCandidate(0)] };
      default:
        return empty;
    }
  }

  switch (year) { /* ...the existing MISC switch, with `...empty` unchanged... */ }
}

// --- state maps keyed by (form, year) ---------------------------------------------------------------------------------
const years = new Map<string, YearState>();
const counts = new Map<string, { rejectedCount: number; errorCount: number; changedCount: number }>();

function stateOf(form: Form, year: number): YearState {
  let state = years.get(keyOf(form, year));
  if (!state) {
    state = seed(form, year);
    years.set(keyOf(form, year), state);
  }

  return state;
}

// --- review ------------------------------------------------------------------------------------------------------------
function review(form: Form, year: number): object {
  const { candidates, blocked, leftOut, returns, latest, ready } = stateOf(form, year);
  return {
    taxYear: year, form: form === 'nec' ? '1099-nec' : '1099-misc', sendBy: `${year + 1}-01-31`,
    irsDeadline: form === 'nec' ? (NEC_IRS_DEADLINE[year] ?? `${year + 1}-01-31`) : `${year + 1}-03-31`,
    automaticMailOn: `${year + 1}-01-25`, isReady: ready, isPrepareOpen: true, candidates, blocked, leftOut, returns,
    latestFiling: latest && { filingId: latest.filingId, kind: latest.kind, state: latest.state, failureCode: latest.failureCode },
  };
}

// --- Filing gets a form; start(), finish() and discard() read stateOf(filing.form, filing.year) --------------------------
interface Filing { /* ...existing... */ form: Form; }
function start(form: Form, year: number, kind: Filing['kind'], rows: Return[]): Filing { /* sets filing.form = form; stateOf(form, year).latest = filing */ }

// A discarded draft's bowler can be prepared again, at the current amount.
function discard(state: YearState, row: Return): void {
  state.returns = state.returns.filter((r) => r !== row);
  const index = Number(row.bowlerId.slice(-3));
  const amount = (state.form === 'nec' ? row.currentPay : row.currentTotalAmount) ?? row.totalAmount;
  state.candidates.push(state.form === 'nec'
    ? necCandidate(index, amount)
    : candidate(index, { totalAmount: amount, tournamentPrizeMoney: amount }));
}

// --- controls: an optional form, default MISC ---------------------------------------------------------------------------
function handleControl(res: ServerResponse, url: URL): boolean {
  const year = Number(url.searchParams.get('year'));
  const form = formOf(url.searchParams.get('form'));

  if (url.pathname === '/__mock/tax-filing/reset') {
    years.delete(keyOf(form, year));
    counts.delete(keyOf(form, year));
    return sendEmpty(res, 204);
  }

  if (url.pathname === '/__mock/tax-filing/counts') {
    counts.set(keyOf(form, year), { /* as before */ });
    return sendEmpty(res, 204);
  }

  return false;
}

// --- routes -------------------------------------------------------------------------------------------------------------------
const FORM_ROUTE =
  /^\/tax-years\/(\d{4})\/forms\/(1099-misc|1099-nec)\/(returns\/counts|returns|transmissions|drafts)$/;

// handleForm(req, res, form, year, action, pathname, deps): `const state = stateOf(form, year)`;
//   GET returns/counts -> counts.get(keyOf(form, year)) ?? NO_COUNTS
//   GET returns        -> review(form, year)
//   POST returns       -> if (!state.ready) return conflict(res, 'Pay is not marked complete.') before prepareReturns
// prepareReturns(req, res, form, year, pathname, deps) builds the new rows with
//   state.form === 'nec' ? necReturn(index, 'preparing', c.pay, { canDiscard: false })
//                        : taxReturn(index, 'preparing', { totalAmount: c.totalAmount, delivery: c.delivery, canDiscard: false })
// and calls start(form, year, 'prepare', rows). The problem-year checks (MOCK_FILING_PROBLEM_YEAR) are MISC only.
// In handleTaxFilingRequest: `if (form) return handleForm(req, res, formOf(form[2]), Number(form[1]), form[3], pathname, deps);`

// finish(): `finished` rows in a NEC filing keep their pay; the shape returned is unchanged.
```

Also change the `review()`/`handleForm` callers, the `hasRecentCode` use and the `RETURN_ROUTE` handler to `stateOf(...)` lookups by scanning `years.values()` (they already do, so `handleReturn` needs no change). Update the header comment of the file.

`tests/e2e/fixtures/tax-filing.ts` edits (optional form, default MISC):

```ts
-export const filingPage = (year: number) => `/management/tax/filing?year=${year}`;
+export const filingPage = (year: number, form?: '1099-nec') => `/management/tax/filing?year=${year}${form ? `&form=${form}` : ''}`;

-export async function resetFiling(page: Page, info: TestInfo, year: number): Promise<void> {
-  await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${year}`);
+export async function resetFiling(page: Page, info: TestInfo, year: number, form: 'misc' | 'nec' = 'misc'): Promise<void> {
+  await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${year}&form=${form}`);
```

### Test code: Playwright

#### 5.1 `tests/e2e/fixtures/tax-pay.ts` (new)

```ts
import { expect, type Locator, type Page } from '@playwright/test';
import { gotoInteractive } from '../blazor';

const MOCK_API = 'http://localhost:5151';

export const payPage = (year: number) => `/management/tax/pay?year=${year}`;
export const peopleTable = (page: Page) =>
  page.getByRole('table').filter({ has: page.getByRole('columnheader', { name: 'Bowler' }) });
export const countTable = (page: Page) =>
  page.getByRole('table').filter({ has: page.getByRole('columnheader', { name: 'Ended' }) });
export const payRow = (page: Page, name: string) => peopleTable(page).getByRole('row').filter({ hasText: name });
export const addAmount = (page: Page) => page.getByLabel('Amount (required)');
export const rateBox = (page: Page) => page.getByLabel('Rate', { exact: true });
export const menu = (page: Page) => page.getByRole('navigation', { name: 'Management' });

export async function resetPay(page: Page, year: number): Promise<void> {
  await page.request.post(`${MOCK_API}/__mock/tax-pay/reset?year=${year}`);
}

/** How many write requests the mock has received for the year since its reset. */
export async function writeCount(page: Page, year: number): Promise<number> {
  const response = await page.request.get(`${MOCK_API}/__mock/tax-pay/writes?year=${year}`);
  return ((await response.json()) as { writes: number }).writes;
}

export async function openPay(page: Page, year: number, permissions = 'Tax.ViewReadiness,Tax.EnterPay'): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions}`);
  await gotoInteractive(page, payPage(year));
}

export async function pickBowler(page: Page, term: string, name: RegExp | string): Promise<void> {
  const box = page.getByRole('combobox', { name: /^Bowler/ }); // GUESS: the picker's label
  await expect(box).toBeVisible();
  await box.pressSequentially(term);
  await page.getByRole('option', { name }).click();
}

// On a phone a row's fourth column, which holds Edit and Remove, is hidden until the row is opened.
export async function revealRow(page: Page, row: Locator, control: Locator): Promise<void> {
  if ((page.viewportSize()?.width ?? 0) < 768) {
    await expect(peopleTable(page)).toHaveAttribute('data-compact', 'expandable');
    if (!(await control.isVisible())) await row.getByRole('cell').nth(1).click();
  }

  await expect(control).toBeVisible();
}
```

#### 5.2 `tests/e2e/TaxPay.spec.ts` (full)

```ts
import { test, expect } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  addAmount, countTable, menu, openPay, payPage, payRow, peopleTable, pickBowler, rateBox, resetPay, revealRow,
  writeCount,
} from './fixtures/tax-pay';
import {
  MOCK_BOWLER_NEWCOMER_ID, MOCK_PAY_BELOW, MOCK_PAY_DECEASED, MOCK_PAY_FIRST, MOCK_PAY_FOLLOW_UP_YEAR,
  MOCK_PAY_NO_COUNT, MOCK_PAY_SECOND, MOCK_PAY_UNFINISHED, MOCK_PAY_WARNINGS_YEAR, MOCK_PAY_YEAR,
} from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

const MOCK_API = 'http://localhost:5151';

// These tests change the mock's pay years one at a time across projects. The refusal specs are in
// TaxPayErrors.spec.ts, which owns a year of its own.
useMockLock('tax-pay');

const lastRequest = async (page: import('@playwright/test').Page, method: string, path: string) =>
  (await page.request.get(`${MOCK_API}/__mock/last-request?method=${method}&path=${encodeURIComponent(path)}`)).json();
const editButton = (page: import('@playwright/test').Page, name: string) =>
  payRow(page, name).getByRole('button', { name: 'Edit' });
const removeButton = (page: import('@playwright/test').Page, name: string) =>
  payRow(page, name).getByRole('button', { name: 'Remove' });

test.describe('Pay', () => {
  test.beforeEach(async ({ page }) => {
    for (const year of [MOCK_PAY_YEAR, MOCK_PAY_FOLLOW_UP_YEAR, MOCK_PAY_WARNINGS_YEAR]) await resetPay(page, year);
  });

  test('opens on the year in the address with its payees and entry count', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await expect(page.getByRole('heading', { name: 'Pay', level: 1 })).toBeVisible();
    await expect(page.locator('.page-head p')).toContainText(`Pay for work in ${MOCK_PAY_YEAR}. Threshold $2,000.00.`);
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$4,800.00');
    await expect(payRow(page, MOCK_PAY_SECOND)).toContainText('Filed');
    await expect(payRow(page, MOCK_PAY_BELOW)).toContainText('Below $2,000.00: no 1099-NEC');
    await expect(countTable(page).locator('tfoot')).toContainText('150');
  });

  test('the year picker moves to another year', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await page.getByRole('combobox', { name: 'Tax year' }).selectOption('2026');

    await expect(page).toHaveURL(/\/management\/tax\/pay\?year=2026$/);
    await expect(page.locator('.page-head p')).toContainText('Pay for work in 2026');
  });

  test('add a payee end to end and check what was sent', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await pickBowler(page, 'Newc', /Nina Newcomer/);
    await addAmount(page).fill('2500');
    await page.getByRole('button', { name: 'Add person' }).click();

    await expect(payRow(page, 'Nina Newcomer')).toContainText('$2,500.00');
    const sent = await lastRequest(page, 'PUT', `/tax-years/${MOCK_PAY_YEAR}/pay/amounts/${MOCK_BOWLER_NEWCOMER_ID}`);
    expect(sent).toMatchObject({ year: MOCK_PAY_YEAR, bowlerId: MOCK_BOWLER_NEWCOMER_ID, pay: { amount: 2500 } });
    expect(sent.pay.expectedVersion ?? null).toBeNull();
  });

  test('edit in place, then remove', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await editButton(page, MOCK_PAY_FIRST).click();
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`).fill('5000');
    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$5,000.00');

    await revealRow(page, payRow(page, MOCK_PAY_BELOW), removeButton(page, MOCK_PAY_BELOW));
    await removeButton(page, MOCK_PAY_BELOW).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Remove amount' }).click();
    await expect(payRow(page, MOCK_PAY_BELOW)).toHaveCount(0);
  });

  test('Escape cancels an edit', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);
    await editButton(page, MOCK_PAY_FIRST).click();
    const input = page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`);
    await input.fill('9999');

    await input.press('Escape');

    await expect(input).toHaveCount(0);
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$4,800.00');
  });

  test('a removal of a filed payee warns before it goes', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await revealRow(page, payRow(page, MOCK_PAY_SECOND), removeButton(page, MOCK_PAY_SECOND));
    await removeButton(page, MOCK_PAY_SECOND).click();

    await expect(page.getByRole('dialog')).toContainText('A 1099-NEC was already sent for this bowler.');
    await page.getByRole('dialog').getByRole('button', { name: 'Cancel' }).click();
    await expect(payRow(page, MOCK_PAY_SECOND)).toHaveCount(1);
  });

  test('start from last year stores nothing until an amount is saved', async ({ page }) => {
    await openPay(page, MOCK_PAY_FOLLOW_UP_YEAR);

    await page.getByRole('button', { name: 'Start from last year' }).click();
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('Not saved yet');
    await expect(payRow(page, MOCK_PAY_SECOND)).toContainText('Not saved yet');
    await expect(payRow(page, MOCK_PAY_DECEASED)).toHaveCount(0);
    expect(await writeCount(page, MOCK_PAY_FOLLOW_UP_YEAR)).toBe(0);

    await gotoInteractive(page, payPage(MOCK_PAY_FOLLOW_UP_YEAR));
    await expect(page.getByText(`Nobody has pay entered for ${MOCK_PAY_FOLLOW_UP_YEAR}.`)).toBeVisible();

    await page.getByRole('button', { name: 'Start from last year' }).click();
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`).fill('4500');
    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$4,500.00');
    await expect(payRow(page, MOCK_PAY_FIRST)).not.toContainText('Not saved yet');
    expect(await writeCount(page, MOCK_PAY_FOLLOW_UP_YEAR)).toBe(1);
  });

  test('the rate box suggests a total and sends nothing', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);

    await rateBox(page).fill('5.5');

    await expect(page.getByText('Suggested total:')).toContainText('$825.00'); // 150 entries x 5.5
    expect(await writeCount(page, MOCK_PAY_YEAR)).toBe(0);
  });

  test('Mark complete with warnings asks first, closes by button and backdrop, then confirms', async ({ page }) => {
    await openPay(page, MOCK_PAY_WARNINGS_YEAR);
    await expect(page.getByRole('region', { name: 'Tournaments with entry counts' })).toContainText(MOCK_PAY_UNFINISHED);

    await page.getByRole('button', { name: 'Mark pay complete' }).click();
    const dialog = page.getByRole('dialog');
    await expect(dialog).toContainText('Mark pay complete with warnings?');
    await expect(dialog).toContainText(MOCK_PAY_UNFINISHED);
    await expect(dialog).toContainText(MOCK_PAY_NO_COUNT);
    await dialog.getByRole('button', { name: 'Cancel' }).click();
    await expect(dialog).toHaveCount(0);

    await page.getByRole('button', { name: 'Mark pay complete' }).click();
    await page.locator('.neba-modal-backdrop').click({ position: { x: 5, y: 5 } });
    await expect(dialog).toHaveCount(0);
    expect(await writeCount(page, MOCK_PAY_WARNINGS_YEAR)).toBe(0);

    await page.getByRole('button', { name: 'Mark pay complete' }).click();
    await dialog.getByRole('button', { name: 'Mark complete anyway' }).click();
    await expect(page.locator('.page-head')).toContainText('Complete');
    await expect(page.getByText('Changing an amount opens it again.')).toBeVisible();

    await editButton(page, MOCK_PAY_FIRST).click();
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`).fill('2500');
    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();
    await expect(page.locator('.page-head')).toContainText('In progress');
    await expect(page.getByText('Pay is open again. Mark it complete when you are done.')).toBeVisible();
  });

  test('a viewer sees pay and no write controls', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR, 'Tax.ViewReadiness');

    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$4,800.00');
    await expect(page.getByRole('button', { name: /^(Edit|Remove|Add person|Mark pay complete|Start from last year)$/ })).toHaveCount(0);
    await expect(page.getByText('Add a person')).toHaveCount(0);
    await expect(page.getByText('Pay per entry')).toHaveCount(0);
  });

  test('the picker works with the keyboard', async ({ page }) => {
    await openPay(page, MOCK_PAY_YEAR);
    const box = page.getByRole('combobox', { name: /^Bowler/ });
    await expect(box).toBeVisible();

    await box.pressSequentially('Newc');
    await expect(page.getByRole('option', { name: /Nina Newcomer/ })).toBeVisible();
    await page.keyboard.press('ArrowDown');
    await page.keyboard.press('Enter');

    await expect(page.getByText('Nina Newcomer')).toBeVisible();
    await expect(page.getByText('Choose another')).toBeVisible();
  });
});

test.describe('Pay from the portal', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  // Home gets no Pay line; that source list is pinned in bUnit (ManagementPortalPolicyTests).
  test('the sidebar opens Pay under Tax Reporting, between Earnings and 1099 Filing', async ({ page }) => {
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
    await gotoInteractive(page, '/management');

    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Earnings/, /Pay/, /1099 Filing/]);
    await menu(page).getByRole('link', { name: 'Pay' }).click();

    await expect(page.getByRole('heading', { name: 'Pay', level: 1 })).toBeVisible();
  });
});

test.describe('Pay on a phone', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('rows open to their actions, the entry list stays inside the screen, and nothing scrolls sideways', async ({ page }) => {
    await resetPay(page, MOCK_PAY_YEAR);
    await openPay(page, MOCK_PAY_YEAR);

    await expect(peopleTable(page)).toHaveAttribute('data-compact', 'expandable');
    await revealRow(page, payRow(page, MOCK_PAY_FIRST), editButton(page, MOCK_PAY_FIRST));
    await editButton(page, MOCK_PAY_FIRST).click();
    await expect(payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' })).toBeVisible();
    await expect(countTable(page)).toBeVisible();

    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
  });
});

test.describe('Pay: unsaved input', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await resetPay(page, MOCK_PAY_YEAR);
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness,Tax.EnterPay');
    await gotoInteractive(page, '/management');
    await menu(page).getByRole('link', { name: 'Pay' }).click();
    await expect(page.getByRole('heading', { name: 'Pay', level: 1 })).toBeVisible();
    // The guard watches only once the page is interactive, and anything typed before that is lost.
    await page.waitForFunction(() => 'nebaNavigationHold' in window);
    await addAmount(page).fill('1200');
  });

  test('a link asks first, Stay keeps the input, Leave goes', async ({ page }) => {
    const home = menu(page).getByRole('link', { name: 'Home' });
    await home.click();
    await expect(page.getByRole('dialog')).toContainText('Discard unsaved changes?');

    await page.locator('.confirm-action-modal-cancel').click();
    await expect(addAmount(page)).toHaveValue('1200');
    await expect(page).toHaveURL(/\/management\/tax\/pay/);

    await home.click();
    await page.locator('.confirm-action-modal-confirm').click();
    await expect(page).toHaveURL(/\/management$/);
  });

  test('the browser Back button asks first, Stay keeps the input, Leave goes back', async ({ page }) => {
    await page.goBack();
    await page.locator('.confirm-action-modal-cancel').click();
    await expect(addAmount(page)).toHaveValue('1200');
    await expect(page).toHaveURL(/\/management\/tax\/pay/);

    await page.goBack();
    await page.locator('.confirm-action-modal-confirm').click();
    await expect(page).toHaveURL(/\/management$/);
  });
});
```

#### 5.3 `tests/e2e/TaxPayErrors.spec.ts` (full)

```ts
import { test, expect } from '@playwright/test';
import { countTable, openPay, payRow, resetPay } from './fixtures/tax-pay';
import { MOCK_PAY_ERRORS_YEAR, MOCK_PAY_FIRST } from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

const MOCK_API = 'http://localhost:5151';

// One year holds every refusal, and its entry count always answers 400. A 4xx, never a 5xx: a 5xx is retried past the
// expect timeout. Each test resets that year, so they run one at a time.
useMockLock('tax-pay-errors');

test.describe('Pay refusals', () => {
  test.beforeEach(async ({ page }) => {
    await resetPay(page, MOCK_PAY_ERRORS_YEAR);
    await openPay(page, MOCK_PAY_ERRORS_YEAR);
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$1,500.00');
  });

  test('a stale save shows the reload message, closes the editor and keeps the saved amount', async ({ page }) => {
    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Edit' }).click();
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`).fill('1800');
    // Another tab saves the row first, so the version in this page is old.
    await page.request.post(`${MOCK_API}/__mock/tax-pay/bump?year=${MOCK_PAY_ERRORS_YEAR}&name=${encodeURIComponent(MOCK_PAY_FIRST)}`);

    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();

    await expect(page.getByRole('alert').filter({
      hasText: 'This changed while you were working. The page was reloaded. Check it, then try again.',
    })).toBeVisible();
    await expect(page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`)).toHaveCount(0);
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$1,500.00');
  });

  test('a 4xx on the entry count fails the panel only', async ({ page }) => {
    await expect(page.getByRole('alert').filter({ hasText: 'The entry count did not load' })).toBeVisible();
    await expect(countTable(page)).toHaveCount(0);
    await expect(payRow(page, MOCK_PAY_FIRST)).toBeVisible();
    await expect(page.getByRole('button', { name: 'Mark pay complete' })).toHaveAttribute('aria-disabled', 'true');
    await expect(page.locator('.blockable-reason')).toContainText('The entry count did not load.');
  });

  test('a permission refusal says so and changes nothing', async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-pay/forbid?year=${MOCK_PAY_ERRORS_YEAR}`);
    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Edit' }).click();
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`).fill('1800');

    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();

    await expect(page.getByRole('alert').filter({ hasText: 'You do not have permission to do this.' })).toBeVisible();
    await expect(page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`)).toHaveValue(/1800/);
  });
});
```

#### 5.4 `tests/e2e/TaxFilingNec.spec.ts` (full)

```ts
import { test, expect, type Page } from '@playwright/test';
import { enterCode, filingPage, panel, resetFiling, rowOf, signInToFile, stage } from './fixtures/tax-filing';
import {
  MOCK_FILING_EMPTY_YEAR, MOCK_FILING_NEC_BLOCKED_YEAR, MOCK_FILING_NEC_YEAR, MOCK_FILING_YEAR, mockTaxEarnerName,
} from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

const MOCK_API = 'http://localhost:5151';
const NEC = '1099-nec' as const;
const CLEAN = mockTaxEarnerName(0)!;
const CORRECTION = mockTaxEarnerName(6)!;

// The same lock name as TaxFiling.spec.ts: both sign in the one two-factor user and share the filing mock.
useMockLock('tax-filing');

const formPicker = (page: Page) => page.getByRole('combobox', { name: 'Tax form' }); // GUESS: the picker's label

async function viewer(page: Page, year: number, form?: typeof NEC): Promise<void> {
  await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
  await page.goto(filingPage(year, form));
}

test.describe('1099 Filing: 1099-NEC', () => {
  test('the form select opens MISC by default, switches to NEC and keeps the year, and back drops the form', async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${MOCK_FILING_YEAR}&form=misc`);
    await viewer(page, MOCK_FILING_YEAR);
    await expect(formPicker(page)).toHaveValue('1099-misc');

    await formPicker(page).selectOption(NEC);
    await expect(page).toHaveURL(new RegExp(`/management/tax/filing\\?year=${MOCK_FILING_YEAR}&form=1099-nec$`));
    await expect(page.getByText(`No pay at or over the threshold for ${MOCK_FILING_YEAR}. See Pay.`)).toBeVisible();

    await formPicker(page).selectOption('1099-misc');
    await expect(page).toHaveURL(new RegExp(`/management/tax/filing\\?year=${MOCK_FILING_YEAR}$`));
  });

  test('a ready NEC year shows a Pay column, the weekend-rolled deadline and the correction wording', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_NEC_YEAR, 'nec');
    await viewer(page, MOCK_FILING_NEC_YEAR, NEC);

    await expect(panel(page).getByRole('columnheader', { name: 'Pay' })).toBeVisible();
    await expect(rowOf(page, CLEAN)).toContainText('$2,500.00');
    // Jan 31, 2016 is a Sunday, so the IRS deadline moves to Monday, Feb 1.
    await expect(page.locator('ol.dates b')).toHaveText(['Jan 25, 2016', 'Jan 31, 2016, 10:00 AM EST', 'Feb 1, 2016']);

    await stage(page, 'Follow up').click();
    await expect(rowOf(page, CORRECTION)).toContainText('Correct in TaxBandits: pay changed to $2,900.00'); // GUESS: exact wording
  });

  test('prepare and file the 1099-NEC returns', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_NEC_YEAR, 'nec');
    await signInToFile(page, info, filingPage(MOCK_FILING_NEC_YEAR, NEC));
    await expect(stage(page, 'Prepare')).toHaveAttribute('aria-selected', 'true');

    await page.getByRole('button', { name: 'Prepare 2 returns' }).click();
    await enterCode(page);
    await expect(page.getByRole('status').filter({ hasText: '2 prepared.' })).toBeVisible({ timeout: 15_000 });
    await expect(stage(page, 'Check and file')).toHaveAttribute('aria-selected', 'true');

    await page.getByRole('button', { name: 'File 2 returns' }).click();
    const dialog = page.getByRole('dialog');
    await expect(dialog).toContainText('1099-NEC');
    await dialog.getByRole('textbox').fill('2');
    await dialog.getByRole('button', { name: 'File 2 returns' }).click();

    await expect(page.getByRole('status').filter({ hasText: '2 filed.' })).toBeVisible({ timeout: 15_000 });
    await stage(page, 'Follow up').click();
    await expect(rowOf(page, CLEAN)).toContainText('Filed');
  });

  test('a year whose pay is not complete says so, links to Pay and keeps Prepare off', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_NEC_BLOCKED_YEAR, 'nec');
    await signInToFile(page, info, filingPage(MOCK_FILING_NEC_BLOCKED_YEAR, NEC));

    await expect(page.getByText(`Pay for ${MOCK_FILING_NEC_BLOCKED_YEAR} is not marked complete.`)).toBeVisible();
    await expect(page.getByRole('button', { name: 'Prepare 1 return' })).toHaveAttribute('aria-disabled', 'true');
    await expect(page.locator('.blockable-reason')).toContainText('Pay is not marked complete.');

    await page.locator(`.tf a[href="/management/tax/pay?year=${MOCK_FILING_NEC_BLOCKED_YEAR}"]`).click();
    await expect(page).toHaveURL(new RegExp(`/management/tax/pay\\?year=${MOCK_FILING_NEC_BLOCKED_YEAR}$`));
  });

  test('a year with nobody at the threshold says so and links to Pay', async ({ page }) => {
    await viewer(page, MOCK_FILING_EMPTY_YEAR, NEC);

    await expect(page.getByText(`No pay at or over the threshold for ${MOCK_FILING_EMPTY_YEAR}. See Pay.`)).toBeVisible();
    await expect(page.locator(`.tf a[href="/management/tax/pay?year=${MOCK_FILING_EMPTY_YEAR}"]`)).toBeVisible();
  });
});

test.describe('1099 Filing: 1099-NEC from Home', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.afterEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-filing/reset?year=${MOCK_FILING_YEAR}&form=nec`);
  });

  test('Home links an NEC year with returns that need attention, with the form in the address', async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-filing/counts?year=${MOCK_FILING_YEAR}&form=nec&rejected=1`);
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
    await page.goto('/management');

    await page.getByRole('link', { name: new RegExp(`1099-NEC return for ${MOCK_FILING_YEAR} needs attention`) }).click(); // GUESS: wording

    await expect(page).toHaveURL(new RegExp(`/management/tax/filing\\?year=${MOCK_FILING_YEAR}&form=1099-nec$`));
  });
});
```

The step "the form change clears typed reasons" (from the plan) is not in this file because the NEC mock candidates carry no reason field. If the product owner wants it, give MISC `MOCK_FILING_YEAR` a typed reason, switch the form, and expect the reason field to be empty on return.

### Test code: Not drafted

- The docs-screenshot spec for the Pay help page (plan, e2e list), the `1099-pay` help page and the `docs/` edits.
- bUnit tests for `TaxPayEntryCountPanel`'s scroll region, which are only provable in a browser (covered by the phone spec's no-sideways-scroll check).
- The Phase 1 tests (reader, handlers, endpoints, migration, authorization).

### Test code: Every guess I could not verify

**Selectors and page copy**

- **G1** Field ids `#pay-bowler`, `#pay-add-amount`, `#pay-rate`; the BowlerPicker's accessible label starts with "Bowler" (e2e `getByRole('combobox', { name: /^Bowler/ })`).
- **G2** `DisableUnsafeRetries` covers a DELETE (the plan says Remove is sent once). This is the first DELETE on that client, so the Refit test proves it.
- **G3** Button text "Edit", "Remove", "Save", "Cancel", "Skip", "Choose another", "Add person", "Mark pay complete", "Start from last year", "Try again", "Reload years" (from the mockup; "Reload years" is borrowed from the Earnings page). The remove-dialog confirm is "Remove amount".
- **G4** Edit input `aria-label="Amount for NAME"` for edit and starter rows (the mockup). The add amount is labelled "Amount (required)".
- **G5** Section wording: "The pay page did not load", "The entry count did not load", "Nobody has pay entered for 2026.", "Entries in 2026", the helper line under it, "Pay per entry", "Suggested total:", "Use suggested $X", "Not saved yet", "Count changed", "Entered with N entries; now M. Save again to confirm." (all from the mockup, not from page code).
- **G6** Wording not in the mockup or plan: the gap label for `noResults` ("No results recorded"), the two inline last-year notes ("Nobody was paid in 2025.", "Last year's list did not load."), the toast title "Saved", the "Complete by NAME on DATE" shape (`ByLine` returns "by Dana Reyes on Jan 9, 2027"), "1 amount is marked" (from the mockup).
- **G7** Home lines: MISC wording stays "1099 return(s) for N ..."; NEC reads "1099-NEC return(s) for N ..."; the four lines come in no fixed order (tests use `ignoreOrder`).
- **G8** `TaxFilingModule.Href(year, form)` puts `year` before `form` in the query.
- **G9** The needs-correction note links to `TaxFilingModule.Href(year, "1099-nec")`.
- **G10** `TaxFilingDisplay.FormName`, `StaleReason(reason, total, form)` and `SentDetail(row, form)` signatures and the NEC wording ("Pay changed: now $X", "Correct in TaxBandits: pay changed to $X"). The first is from the plan; the signatures are guesses.
- **G11** `NavigateTo` in bUnit does not re-supply `[SupplyParameterFromQuery]` to a directly rendered page, so year and form changes are asserted by address only.
- **G12** No threshold means no "Below threshold" mark.
- **G13** The File dialog title "File 1 1099-NEC return for 2026?" is Humanizer's singular of the plan's example.
- **G14** The form select's accessible name "Tax form" and its labels "1099-MISC" and "1099-NEC".

**Component and API shapes**

- **G15** `TaxPayDisplay` method names and signatures (`Source(string)`, `Gap(string)`, `Entries(int?)`, `Suggested(decimal, int)` returning `decimal`, `TryParseAmount(string?, out decimal)`, `ParseRate(string?)` returning `decimal?`, `ErrorText(Error)`, `ByLine(string, DateTimeOffset)`), and that `TryParseAmount` accepts "1,234.50" and refuses "1e3" (the plan lists both as edges without saying which way).
- **G16** `TaxPayModule.Href(int?)` and `TaxPayModule.Module.Icon == "payments"`.
- **G17** `BowlerPicker` parameter types, and the option text.
- **G18** `ToastNotification.Title` and `.Message` property names (`Title` is verified from an existing test; `Message` is not).
- **G19** Escape cancels an edit through an `@onkeydown` handler on the input, so bUnit can fire it. If it is in a `.razor.js` module, delete `Escape_ShouldSendNothing` and keep the Playwright one.
- **G20** The page reads last year's pay only when "Start from last year" is clicked, not at load.
- **G21** The Mark complete block reasons come in this order: count did not load, then dirty, then save running. The save-running test uses a remove (not dirty) so the order does not matter there.
- **G22** The Add button does not block on an empty amount (the mockup greys it); tests only assert that nothing is sent.
- **G23** `TaxPayEntryCountPanel` heading, total markup and a `tfoot` for the Total row; `thead th` text "Bowler" and "Ended" identify the two tables.
- **G24** The count panel's accessible region name "Tournaments with entry counts" (taken from the mockup's `aria-label`).

**Plan and Phase 1 items I could not check**

- **G25** `TaxPayResponse`, `TaxPayAmountResponse` and the entry-count contract property names (from the Phase 1 plan text, not from code).
- **G26** The mock's JSON camelCase names match the Phase 1 contracts one for one; a `required` property I left out would fail Playwright deterministically (`feedback_required_contract_field_e2e_mock`).
- **G27** Whether the `/__test/login` flow sends no bearer token to the mock (the Filing fixture comment says so); if it does, `lacksEnterPay` needs the permission claim in `mockJwt`.

### Test code: Commands

```
dotnet test --filter-trait "Component=Website.Management.TaxPay"
dotnet test --filter-trait "Component=Website.Management.TaxFiling"
dotnet test --filter-trait "Component=Website.Services"
dotnet test --filter-trait "Component=Website.Management.ManagementPortalLock"
npx playwright test tests/e2e/TaxPay.spec.ts tests/e2e/TaxPayErrors.spec.ts tests/e2e/TaxFilingNec.spec.ts tests/e2e/TaxFiling.spec.ts tests/e2e/ManagementPortal.spec.ts
```

The Website tests need no Docker; the Phase 1 tests do.

### Mockups

Static HTML under `docs/plans/mockups/1099-nec-pay/`, built on the management portal styles (`docs/design/management-portal/portal.css`). Open each file in a browser. The bar at the bottom switches state and view-only; it is not part of the page.

- `pay-option-1.html`: Pay page, stacked. Entry count on top, then the rate box, the people table, the add form.
- `pay-option-2.html`: Pay page, side panel. People and add form on the left; the entry count and rate box stay in view on the right while amounts are typed.
- `pay-option-3.html`: Pay page, summary bar. One line shows total entries and whether the count is final; the tournament table folds away; the rate sits in the bar.
- `filing-nec.html`: 1099 Filing with the form select. Shows MISC unchanged, NEC ready, NEC blocked until pay is complete, NEC with nobody at the threshold, and NEC sent with a correction.

**Confirmed 2026-12-17: Pay option 2 (side panel).** The people table and add form sit on the left; the entry count (a vertical scroll list with the heading row and Total row fixed in view, 3 columns, no sideways scroll) and the rate box sit in a right column that stays in view. Below 1100 px the right column stacks under the left. The Filing mockup is confirmed as drawn. Options 1 and 3 are dropped; the files stay as a record.

### Not verified (Phase 2)

- Nothing was compiled or viewed. Phase 1 types do not exist yet.
- `EnterTaxPay.PolicyName` is assumed to be `Permission:Tax.EnterPay`.
- The Material Symbols name "payments" renders in the loaded font.
- How `NebaAutocomplete` keeps its display text once `Items` clears (the chip avoids relying on it).
- Whether tapping an input inside a `neba-data-table` row toggles the row on a phone.
- Whether `ApiExecutor` or the `HttpClient` pipeline logs request bodies (amounts).
- That `docs/help` filenames map to `HelpDocName` as assumed (`1099-pay`).
- The `.tin-tabs` style stays scoped to Earnings (no tabs are added).
- The e2e `/bowlers` mock fits the picker.

## Commit plan

Subjects follow the repo style (short, imperative, no prefix). Every commit ends with the trailer `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`. Each commit holds its code and its tests, builds, and passes its own tests. Layer sections named below are in "Phase 1: API" or "Phase 2: UI".

Order is for safety. Schema lands before readers, readers before endpoints, and the 1099-NEC form is accepted by the routes (`TaxFormValues.All`) only in the TaxBandits commit, after everything it needs exists. The Website only calls pay endpoints in Phase 2, after Phase 1 is done. Shared e2e infrastructure (the mock) lands before the pages that use it.

**Phase 1: API**

1. **Add the 1099-NEC pay plan and mockups**
   - Files: `docs/plans/1099-nec-pay.md`, `docs/plans/mockups/1099-nec-pay/` (all files).
   - Why: the plan travels with the branch, so a fresh session can read it.

2. **Add the Tax.EnterPay permission**
   - Files: `src/Neba.Api.Contracts/Security/Permission.cs`, `src/Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs`, and the existing tests that pin the permission list and role grants (find them with a grep for `FileTaxReturns` under `tests/`).
   - Sections: "Permission and seeder", the permission and seeder lines of "Security, inventory and architecture tests".
   - Why: a permission change stands alone; Admin gets it through `Permissions.List`, Webmaster and Manager are seeded.

3. **Add the pay domain types**
   - Files: `Features/TaxReporting/Domain/` new types (`TaxPayAmount`, `TaxPayAmountChange`, `TaxPayYear`, `TaxPayAmountId`, `TaxPayCountRules`, `TaxPayErrors`, `TaxPayTournamentFacts`, `TaxPayEntrySource`, `TaxPayCountGap`), factories under `tests/Neba.TestFactory/TaxReporting/`, domain unit tests, `TaxPaySaves`, `TaxPayRequestRules`, and `TaxPayEntrySourceValues` and `TaxPayCountGapValues` in Contracts (the SmartEnums need them) with their `ContractValuesTests` facts.
   - Sections: "Domain", "Feature-root helpers", "Factories", "Domain, unit".
   - Why: pure types with no database mapping yet; the invariants get tested before anything stores them.

4. **Add the pay tables and the temporary Baker entry count column**
   - Files: the three `Database/Configurations/TaxPay*Configuration.cs`, edits to `TournamentConfiguration.cs`, `TaxReturnConfiguration.cs`, `AppDbContext.cs`, `Auditing/AuditingConfiguration.cs`, the `AddTaxPay` migration and snapshot, the `Tournament` property and `RecordPaidEntryCount`, `YearlyEarningsTotal.Pay`, `ReturnAmounts.Pay` and the pay sum in `TaxFormAmounts` (the column mapping needs them), their factory edits (`TournamentFactory`, `YearlyEarningsTotalFactory`, `ReturnAmountsFactory`), the migration test, the bowler foreign key inventory snapshot.
   - Sections: "Database layer" (all of it, including "Edits to existing database files", "Migration", "Migration test", "Bowler foreign key inventory snapshot"), the Tournament parts of "Baker paid entry count" and "Domain".
   - Why: domain types, their mapping and the migration must land together or the model snapshot test fails. Order the new migration's columns by meaning (`.claude/skills/add-ef-migration`).
   - Proves: "Version read-back" and the client original value on `xmin`, in the migration test and the integration test in commit 7 (see "Before specific commits").

5. **Read pay and entry counts**
   - Files: `TaxPayEntryCountReader`, `TaxPayReader`, their DI registration and integration tests, the pay table configuration tests, and `TaxForm.Nec1099` with the `TaxFormValues.Nec1099` constant (not yet in `All`; the reader filters on it). The `xmin` proof passed here for update and delete; the audit interceptor part passed in commit 8 (`TaxFilingAuditTests`).
   - Sections: "Readers", "Writing with a client version (xmin)", "Reader and EF, integration".
   - Why: the endpoints and the NEC sources both read through these.

6. **Add the pay contracts and Refit methods**
   - Files: `src/Neba.Api.Contracts/TaxReporting/` new request and response types, the five methods on `ITaxReportingApi`, `PermissionTests`/contract-values tests that enumerate contracts.
   - Sections: "Contracts". Do not add `TaxFormValues.Nec1099` here (commit 10). The two `*Values` classes already exist (commit 3).
   - Why: contracts first so endpoints and the Website both compile against them. If a contract test needs a Website mock change for a required field, there is none: these types are new.

7. **Add the pay read endpoints**
   - Files: `GetTaxPay` and `GetTaxPayEntryCount` use-case folders (endpoint, summary, validator, query, handler), their unit and endpoint tests with Verify snapshots (seeds 7101 and 7102).
   - Sections: "Use cases" (GetTaxPay, GetTaxPayEntryCount), "Handlers, integration", "Endpoints, unit".
   - Why: read before write; both use `Tax.ViewReadiness`.

8. **Add the pay write endpoints**
   - Files: `PayAlerts`, `SetTaxPayAmount` and `RemoveTaxPayAmount` use cases, audit of amount changes (`TaxPayAmountChange`), tests including the optimistic-concurrency proof.
   - Sections: "Use cases" (SetTaxPayAmount, RemoveTaxPayAmount), "Handlers, integration", "Endpoints, unit", "Four full bodies".
   - Why: the version check is the one risky part; its proof test comes in this commit.

9. **Add marking pay complete**
   - Files: `MarkTaxPayComplete` use case, tests, and `TaxPayAuthorizationTests` (covers all five endpoints).
   - Sections: "Use cases" (MarkTaxPayComplete), "Authorization, integration", "Seeds".
   - Why: needs the amount and entry-count readers from earlier commits.

10. **Count pay as a third part of earnings and read amounts by form**
    - Files: `ITaxFormAmountSource.Form`, `PrizeAmountSource`, `PayAmountSource` (`YearlyEarningsTotal.Pay` exists from commit 4), `TaxFormAmounts`, `FormReadinessReader`, `FilingCandidateReader` and the other readers that take the new signatures, and the edits to existing tests for the new signatures.
    - Sections: "Filing the 1099-NEC through #299" (Form values except `All`, Amount sources, PayAmountSource, FormReadinessReader), "Filing (existing TaxReporting tests, edits and additions)".
    - Why: MISC behavior must stay unchanged; the existing MISC tests are the proof.

11. **Add the 1099-NEC deadline and review fields**
    - Files: `TaxFilingCalendar.IrsDeadline(form, year)`, the filing review contracts (`Pay`, `CurrentPay`), `TaxFilingAuditLog` (form, year and count only for the NEC), their tests.
    - Sections: "Deadline", "Review DTOs, contracts and audit".

12. **File the 1099-NEC through TaxBandits**
    - Files: `TaxBanditsReturnFiler.cs`, `TaxBanditsFilingWire.cs`, widen `TaxFormValues.All` to include `Nec1099` (in `ContractValuesTests`, the form test lists both values until then; put `All` back), the handler tests that prove NEC prepare is refused until pay is complete and that MISC and NEC prepare run together.
    - Sections: "TaxBandits", the Prepare handler lines of "Filing".
    - Why: last, because it opens the route to NEC. Every NEC field name is a guess; the sandbox proof list in "Not verified" runs before go-live, not before this commit.

13. **Copy the Baker's paid entry count from the Software**
    - Files: `Legacy/Tournaments/SyncPaidEntryCount*` (job, log messages, endpoint), `LegacyEndpoints` line, the trigger in `CompleteTournamentSyncJob`, legacy tests.
    - Sections: "Baker paid entry count (`/legacy`)" (all), "Legacy".
    - Why: reads only; the connection string already reads the whole Software database, so there is no grant script.

14. **Document pay entry and the 1099-NEC**
    - Files: `docs/policies/README.md`, `docs/ubiquitous-language.md`, `docs/learnings/backend.md`, `docs/go-live/v1.5.0.md`.
    - Sections: "Docs (their own commit)".

**Phase 2: UI**

15. **Test the pay calls on the Refit client**
    - Files: `tests/Neba.Website.Tests/Services/ApiServicesTaxReportingClientTests.cs`. No production edit: unsafe methods already send once.
    - Sections: Test code "Edits to existing test files" (ApiServicesTaxReportingClientTests), reconciliation item 3.
    - Proves: the `uint` DELETE query parameter renders as `?version=7`.

16. **Teach the e2e mock about pay and the NEC form**
    - Files: `tests/e2e/mock-api/mock-tax-pay.ts` (new), `mock-api-server.ts` wiring and `Tax.EnterPay` in the permission lists, `mock-tax-filing.ts` (form dimension), `tests/e2e/fixtures/tax-pay.ts`.
    - Sections: Test code "E2E mock", "fixtures/tax-pay.ts".
    - Why: before any page uses it; existing MISC specs must pass unchanged. Check a new mock file with the Docker `tsx` load check in `docs/learnings/testing.md`.

17. **Extract the bowler picker from TIN matching**
    - Files: `Management/TaxReporting/BowlerPicker.razor`, `TinBowlerSearch.razor` (thin wrapper), `BowlerPickerTests`; `TinBowlerSearchTests` pass unchanged.
    - Sections: "UI code: shared and Filing components" (BowlerPicker, TinBowlerSearch).

18. **Add the Pay page with the entry count**
    - Files: `Pay/TaxPayModule.cs`, `TaxPayDisplay.cs`, `TaxPayPage.razor(.cs/.css)` (loads, header, year change, default year, three loads, the right column), `TaxPayEntryCountPanel`, `TaxPayRateHelper`, `ManagementModuleCatalog.cs`, tests (`TaxPayDisplayTests`, `TaxPayModuleTests`, `TaxPayPageLoadTests`, entry count and rate tests, catalog, sidebar, policy and lock edits), the three e2e sidebar assertion edits.
    - Sections: "UI code: new Pay files" (those files), "edits to existing files" (catalog), Test code (host, those classes, "e2e sidebar assertions").
    - Why: the page file in the code draft holds every behavior; build only the members for this commit's behaviors and leave the payee list, forms and completion for commits 19 to 21. The Pay help link (`HelpDocName="1099-pay"`) resolves only after commit 27; that is expected.

19. **Add, edit and remove pay amounts**
    - Files: `TaxPayRows`, `TaxPayAddPayee`, the page members for save, edit (version captured when the editor opens), remove and the dirty guard, tests (`TaxPayAddPayeeTests`, `TaxPayEditRemoveTests`, `TaxPayPermissionTests`, `TaxPayDirtyGuardTests`).
    - Sections: reconciliation 2 and 4; "UI code" (rows, add form, page members); Test code (those classes).

20. **Start the year's pay list from last year**
    - Files: the page's starter members, `TaxPayStartFromLastYearTests`.
    - Sections: reconciliation 1 (last year is read on load of an empty year).

21. **Mark pay complete**
    - Files: `TaxPayCompletion`, `TaxPayCompleteWarning`, the page's completion members, `TaxPayCompletionTests`.
    - Sections: "Page behavior" (Mark complete), Test code (`TaxPayCompletionTests`). Any 409 reloads; the page never reads a problem code.

22. **Prove the Pay page in the browser**
    - Files: `tests/e2e/TaxPay.spec.ts`, `TaxPayErrors.spec.ts`, the navigation guard test.
    - Sections: Test code "Playwright" (5.2, 5.3).

23. **Add the form select and NEC to the 1099 Filing page**
    - Files: `Filing/TaxFormPicker`, `TaxFilingModule.cs`, `TaxFilingPage.razor(.cs)`, `PrepareSection`, `DraftsSection`, `FiledReturnsTable`, `FileConfirmModal`, `TaxFilingDisplay.cs`, tests (`TaxFilingHost`, `TaxFilingPageTests`, `TaxFilingPageActionTests`, `TaxFilingDisplayTests`, `TaxFilingModuleTests`).
    - Sections: "UI code: shared and Filing components" (TaxFormPicker), "edits to existing files" (all Filing files), Test code ("Edits to existing test files"), reconciliation 5.
    - Why: every existing MISC test runs unchanged as the regression pin.

24. **Show NEC returns on Home**
    - Files: `Filing/TaxFilingWaitingWork.cs`, `TaxFilingWaitingWorkTests`.
    - Sections: "UI code: edits to existing files" (TaxFilingWaitingWork), Test code (3.11).

25. **Prove NEC filing in the browser**
    - Files: `tests/e2e/TaxFilingNec.spec.ts`.
    - Sections: Test code "Playwright" (5.4).

26. **Document the Pay page and NEC filing**
    - Files: `docs/help/1099-pay.md` (very detailed), the NEC section of `docs/help/1099-filing.md`, `docs/help/management-portal.md`, `docs/architecture/management-portal.md` (Pay module), the Pay page in the `Tax.ViewReadiness` policy row, a docs-screenshot spec in `tests/e2e/docs-screenshots/` (copy `1099-filing.spec.ts`).
    - Why: help pages are written from the finished page (use the `help-documentation` skill).
