# Series Payouts and Finale Positions (Vincent Hall Memorial Series, Phase 3)

GitHub issue: [#260](https://github.com/bowlneba/neba-website/issues/260) (parent [#257](https://github.com/bowlneba/neba-website/issues/257))

Admins set an amount for each Series Position, handle Finale replacements, and record the Finale finishing order. Marking the Placement Round or the Finale Official saves the payouts for the positions that step settles. Saved payouts count in the bowler's season winnings, and the public Series page shows standings, amounts and the Series Champion once they are Official.

## Implementing this plan

### Read first, in this order

1. This section.
2. "Decisions locked in during scoping", including "Confirmed UI flow".
3. "Phase 1 notes", "Phase 2 notes" and "Decisions taken in this phase".
4. "Commit plan".
5. Then only the sections your commit needs (see the map below).

**Do not read the whole file.** It is about 4,900 lines. Find a section by searching for its heading.

### What matters most

The user judges the **API design and endpoints** most important. Build Phase 1 as drafted, and ask before changing a route, a contract, a permission or a business rule. The screens make sense on paper but the user expects to adjust them after trying them: build Phase 2 as drafted, keep it simple to change, and do not polish beyond the mockups.

### Precedence

When two parts disagree: decisions, then phase notes, then code drafts and mockups, then issues #257 and #260 and older docs. For looks and behavior on screen, a mockup beats a code draft unless a decision or a note says otherwise. For a name that does not match the repo, the repo wins; fix the plan when you find one.

### State of the drafts

- **No code here has been compiled, run or tested.** Expect small errors: usings, analyzer warnings, nullability, EF translation. The "Not verified" and "Not checked" lists in both phase notes name the likely places.
- The mockups were clicked through in a browser. Dark mode was not checked.
- Code blocks show the final form of each method. Where a later commit adds a parameter, write the method without it first.
- Names checked against the repo: `ToOrdinal`, `IsUlid` (in `SeriesRequestRules`), `RunWithoutFactsAsync`, `AdminLockWait`, `SeriesAdvancementResultSender`, `CacheDescriptors.Stats.SeasonTag`, `MakeReadyStagesOfficial`, `EnsureVersion`, `MakeOfficial`.
- Phase 2 cannot build before commits 5, 8, 9, 12, 13 and 14 add the contracts and Refit methods it calls.

### For each commit

1. Read the commit's entry and its sections.
2. Make the changes in this session.
3. Build and run only that area's tests. Show failures, not whole logs. Integration tests need Docker.
   ```bash
   dotnet build Neba.Website.slnx
   dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Series"
   dotnet test --project tests/Neba.Website.Tests --filter-trait "Component=Series"
   npm run test:e2e -- tests/e2e/SeriesPayouts.spec.ts tests/e2e/SeriesAdvancement.spec.ts tests/e2e/Series.spec.ts
   ```
   Tests outside `Component=Series` (permissions, role seeder, auditing, season stats, architecture) need `--filter-class` with their class names. Run the whole solution's tests once before any push.
4. Fix failures.
5. If the code drifted from the plan, update the plan.
6. Tick the box under "Progress".
7. Stage files by name (include this plan), commit with the entry's subject and the trailer in "Commit plan".

### Do not

- Spawn subagents. Agents helped draft this plan; they do not build it.
- Push or open a pull request without asking.
- Add a feature flag or a 1099 export.
- Add tied positions or "T-7th". Ties split money only.
- Require override amounts to add up to the prize fund. The pop-up warns only.
- Let a prize fund edit change a saved payout, or let any side effect delete payouts.
- Change `GenerateSeasonStatsJob` or `bowler_season_stats`.
- Build from `public-option-2.html` or the "own section" admin layout.

### Before specific commits

- **Commit 4:** `dotnet ef` needs the dummy connection string shown with the migration. Read the generated file against the checklist there.
- **Commit 6:** change `MakeReadyStagesOfficial` and the seed helpers in the same commit, or many tests fail.
- **Commit 8:** check which member of `Permissions` holds the claim string before writing the permission check.
- **Commit 24:** the screenshots need the local stack running.
- **Before release (tell the user):** confirm no Placement Round is Official in production.

### Commit to section map

| Commit | Sections |
|---|---|
| 1 | none |
| 2 | Ship order; Code draft: `SeriesStageResultsTable.razor` |
| 3 | Permissions; API layer: Authorization; Docs |
| 4 | Database layer (all but the season stats handler); API layer: `SeriesPayoutRules`, entities, `SeriesPayoutErrors`, `Series.Payouts.cs` (collections), `SeriesPosition.cs` edits, `SameOutput` |
| 5 | API layer: `Series.Payouts.cs` (`SetPrizeFund`), `AdvanceResult`, Shared handler pieces, `EditPrizeFund`, `GetPrizeFund`, Refit |
| 6 | API layer: `Series.Payouts.cs` (`SavePayouts` onward), `Series.Advancement.cs` edits, `ConfirmationRequired`, `RunCoreAsync`, log classes, Other summary text; Tests: `MakeReadyStagesOfficial` |
| 7 | Database layer: `GetSeasonStatsQueryHandler` |
| 8, 9 | API layer: Payout amounts; `Series.Payouts.cs` (`SetPayoutAmounts`, `RepeatedMark`) |
| 10, 11, 12 | API layer: `Series.Payouts.cs`, The other writes, log classes, Refit |
| 13, 14 | API layer: Admin and public reads; Tests: factories |
| 15 | Docs |
| 16 | Code draft: view models, `SeriesMappingExtensions`, `SeriesDisplay`, `PayoutAmountsFormModel` |
| 17 | Code draft: `PrizeFundFormModel`, `SeriesPrizeFund.razor`, header link in `SeriesDetail.razor` |
| 18, 19 | Code draft: `ConfirmActionModal`, `SeriesPayoutList`, `SeriesDetail.razor` and both code-behind files |
| 20, 21 | Code draft: `SeriesFinalePanel`, `FinaleReplaceModal`, `FinaleOrderModal`, `SeriesDetail.Finale.razor.cs` |
| 22, 23 | Code draft: `SeriesFinalStandings`, `SeriesChampionBanner`, `SeriesStageOutput`, `EditPayoutsModal`, `SeriesDetail.razor.css` |
| 24 | Phase 2: Help |

Phase 1 commits also read "Phase 1 > Tests"; Phase 2 commits read "Phase 2 > Tests" for their bUnit, e2e and mock items.

### Mockups

In `docs/plans/mockups/series-payouts/`; the bar at the top of each switches state.

- `public-option-1.html` (chosen public layout): commits 2 and 22.
- `admin.html` (standings inside the Placement card): commits 18 to 23.
- `prize-fund.html`: commit 17.

### Progress

- [x] 1. Add the Series payouts plan and mockups
- [x] 2. Show hidden finalists on the public Series page
- [x] 3. Add the payout and Finale permissions
- [x] 4. Add prize fund and payout tables
- [x] 5. Add prize fund read and save
- [x] 6. Pay positions when the Placement Round is Official
- [x] 7. Count Series payouts in season winnings
- [x] 8. Allow overriding amounts at Mark official
- [x] 9. Add correcting saved payouts
- [x] 10. Add finalist replacement
- [x] 11. Add the Finale finishing order
- [x] 12. Add marking the Finale official
- [x] 13. Show payouts and the Finale on the admin advancement read
- [x] 14. Add amounts and the Champion to public standings
- [x] 15. Describe payouts in the ubiquitous language
- [x] 16. Add payout view models, mapping and text
- [x] 17. Add the Prize Fund page
- [x] 18. Confirm and override payouts at Mark official
- [x] 19. List what Recompute clears
- [x] 20. Add the Finale panel with finalist replacement
- [x] 21. Enter the finishing order and mark the Finale official
- [x] 22. Show final standings and the Champion
- [x] 23. Show standings in the admin Placement card and edit payouts
- [x] 24. Add Series payouts help
- [x] 25. Add the prize fund to the public standings read
- [ ] 26. Show the prize fund on the Series page
- [ ] 27. Warn about gaps on the Prize Fund page
- [ ] 28. Document the public prize fund

### Public prize fund (commits 25 to 28, agreed 2026-11-28)

- `GET /series/{id}/advancers` gains `prizeFund: [{ position, amount }]`. The API sends only what shows: every saved amount until the Placement Round is Official; then the Finale positions only; nothing once the Finale is Official, or once the Placement Round is Official on a Series with no Finale. No new route or permission.
- Saving the prize fund evicts the public cache.
- The Series page shows one "Prize fund" card to everyone, above the tournament cards, with the line "Prize fund is subject to change until results are official." Finale and Placement columns; equal neighbors group into a range; every position up to the highest saved one is listed, holes as "TBA"; the total shows only with no holes.
- The Prize Fund page warns about gaps and does not block saving.

## Decisions locked in during scoping

Dated 2026-11-27. Where these differ from issues #257 and #260, `vincent-hall-series-ul.md` or the older Series plans, these win.

### Scope

- **Release:** advancement, the advancement fix and payouts all ship together in **1.4.0**. Of the Series work, only creating and editing Series is in production, so no production data has advancement output, an Official Placement Stage or public standings.
- **No feature flag.** Supersedes the `series-payouts` flag in #257 and #260. Phase 2 shipped without a flag as well.
- **No 1099 export.** Supersedes the CSV export in #260. The website has no 1099 report yet. Phase 3 only stores payouts per bowler and season so a later report can match them.
- **Earnings are added when read.** The season stats query adds saved Series payouts to winnings for the season. Supersedes "requests the season stats recompute" and "at the next stats recompute" in #260. No change to `GenerateSeasonStatsJob` or `bowler_season_stats`.
- **No result or payout is public until Official.** The prize fund is public from the first saved amount (decided 2026-11-28). Supersedes #260's deferral of public pages for payouts and the Series Champion.
- **No payment status** and no sponsor funding tracking (as in #260).
- **Finale without a Placement Round is not supported** for replacement, order entry or payouts, because no Series Positions exist. The Finale panel shows a note.
- Branch `260-feature-series-payouts-payout-schedule-finale-positions-and-earnings-phase-3`, from `release/v1.4.0`. `Directory.Build.props` already says 1.4.0.

### Rules

- **Prize fund:** an amount per Series Position, zero or more. A missing row means "not set", which differs from zero. Editable at any time. Rows beyond the Placement field are ignored.
- **Official pays.** Supersedes the separate "Record payouts" action in #260.
  - Marking the Placement Round Official saves payouts for the positions below the finalist cut, or for every position when the Series has no Finale.
  - Marking the Finale Official saves payouts for the finalist positions.
  - Marking Official is refused when any position it settles has no prize amount, and the error names the positions. The mark and its payouts save together or not at all.
- **Prize amounts are defaults; payouts are what was paid.** Editing the prize fund never changes a saved payout, and any prize row can be changed or removed. *Supersedes* the earlier "edit a paid amount with confirmation" rule.
- **Override at Mark official:** the confirmation pre-fills each payee's amount from the prize fund and lets a holder of `Series.ManagePayouts` change it (a tie: 7th pays $200 and 8th $150, so each gets $175). Only changed amounts are sent. Every settled position still needs a prize amount.
- **Correct a payout later:** a holder of `Series.ManagePayouts` can change the amounts of saved payouts at any time. It changes no position, payee or Official mark.
- **No total rule.** The pop-ups warn when the amounts add up to something other than the prize fund total for those positions; the warning does not block.
- **A repeated Mark official with different amounts is refused** (`Series.Payouts.AlreadySaved`), so a split is never dropped in silence.
- **Priority:** the user judges the API design and endpoints most important and expects to adjust the screens after trying them.
- **Ties split money only.** Positions stay distinct (7th and 8th); there is no tied position or "T-7th".
- A Recompute, or a change to an Official Finale order, clears the payouts with their overrides. A replacement moves the saved amount with its position.
- **Replacement:** only with a Finale, only after the Placement Round is Official (supersedes "computed" in #260, because a job can rewrite a computed Stage and undo a swap), and until the Finale is Official (supersedes "blocked once the Finale result is recorded"). The best-placed non-finalist is pre-selected; a later one can be chosen. The two swap Series Position and finalist status. A saved payout stays with its position, so it moves to the other bowler. A replacement clears an entered, not yet Official, Finale order. Swapping the same two back undoes it.
- **Finale order:** requires an Official Placement Round. It contains exactly the current finalists and sets positions 1 to N. It is saved but not public until marked Official. Changing an Official order asks for confirmation, clears the finalist payouts and returns the Finale to not Official.
- **Recompute** that reaches the Placement Round needs confirmation and clears saved payouts, replacements and the Finale order. The message says what will be cleared.
- **Series Champion:** Finale position 1 once the Finale is Official; without a Finale, Placement position 1 once the Placement Round is Official.

### Public view

| State | Public Series page |
|---|---|
| Before the Placement Round is Official | As today, plus the prize fund |
| Placement Official, with a Finale | Standings and amounts below the cut. Finalists show "In the Finale" with no order or amount. The prize fund shows the Finale positions only |
| Finale entered, not Official | No change |
| Finale Official, or Placement Official with no Finale | Full final standings, amounts and the Series Champion |

### Permissions

No new role.

| Action | Permission | Held by |
|---|---|---|
| Set the prize fund, override and correct payouts, view the prize fund and saved payouts | new `Series.ManagePayouts` | Admin, Webmaster, Manager |
| Replace a finalist, enter the Finale order | new `Series.ManageFinale` | Admin, Webmaster, Manager, Tournament Director |
| Mark the Placement Round or Finale Official (saves payouts) | existing `Series.MakeStageOfficial` | Admin, Webmaster, Manager, Tournament Director |
| Recompute (may clear payouts, after confirmation) | existing `Series.EditSeries` | Admin, Webmaster, Manager |
| Public standings | anonymous | everyone |

### Non-functional targets

- **Performance:** about 20 paid positions per Series (never more than about 100), one or two Series a season. No paging. Season stats stay cached; every payout change evicts that season's entry.
- **Concurrency:** prize fund saves, payout corrections, replacement, Finale order and both Mark official actions check `Series.Version` (409 on mismatch) and take the per-Series lock `SeriesAdvancement.LockKey`.
- **Correctness:** at most one saved payout per Series Position and per bowler, enforced by unique indexes. One transaction. No background job writes money.
- **Security:** winnings per bowler are already public, so no new data classification. Logs carry IDs, not names.
- **Audit:** every change to a prize amount, saved payout, replacement or Finale order records who, when and the old value (Audit.NET opt-in, with tests).
- **Availability:** no outside dependency. A failed cache eviction does not fail the write.
- **Retention:** payouts are kept for good. No side effect may delete them (restrict-delete foreign keys). Only a confirmed Recompute or a confirmed Finale order change clears them. A future bowler merge must move them.

### Confirmed UI flow

1. **Prize fund page** `/series/{id}/prize-fund` (`Series.ManagePayouts`). Its own page, not a section on the Series page (supersedes #260), for unsaved-changes protection. A grid of positions and amounts; blank is "not set"; paid positions are marked. Needs the Series, the prize fund, saved payouts and the expected number of positions.
2. **Mark the Placement Round official** (Series page, existing button). The confirmation lists what will be paid, with each amount editable for `ManagePayouts`; missing prize amounts refuse it.
3. **Finale panel** (Series page, with a Finale, after the Placement Round is Official): Replace; enter the finishing order; Mark the Finale official (confirmation lists finalist payouts); change an Official order.
4. **Recompute** confirmation says what will be cleared.
4a. **Edit payouts** (Series page, Placement card, `ManagePayouts`): correct what bowlers were paid, any time after payouts exist.
5. **Public** Series page as in the table above, with amounts per position.

### Answers from the database draft (2026-11-27)

- **Every payee has a season stats row.** A bowler must bowl a tournament to qualify for a payout, so no handling for a missing row.
- **No double counting.** Staff never enter Series money in the Software as tournament prize money.
- **No Placement Round will be Official in production before this ships**, so no backfill of payouts and no extra action. Check this before release.
- Defaults taken (correct any of these):
  - The Finale order is `series_positions.finale_position`; the computed placing is kept in `series_positions.computed_position` so a replacement does not make the Placement Round look Stale.
  - The prize fund and the saved payouts are two tables (`series_prizes`, `series_payouts`).
  - Uniqueness of the Finale order is enforced by the domain, not by an index (an index would break reordering).
  - While the Placement Round is Stale, replacement is allowed and marking the Finale Official is refused.
  - Before the Placement Round computes, the prize fund page offers as many rows as the last Survivor Round's advancing count (none when there is no Survivor Round); the admin can add rows.

### Answers from the API draft (2026-11-27)

- **Anyone who can see the admin season view sees prize amounts**, including a Tournament Director without `Series.ManagePayouts`. Only `ManagePayouts` can change them. The amounts travel on `GET /series/{id}/advancement`; there is no preview endpoint.
- **A Stale Placement Round blocks marking the Finale Official.** Replacement and order entry stay allowed.
- **The public masking changes behavior in the current code:** `GET /series/{id}/advancers` returns the finalists' order and tournament places once the Placement Round is Official. It is not live (see Release below). The Placement tournament's own results stay public, so the masking covers the Series page only.
- Defaults taken (correct any of these):
  - Public standings extend `/advancers`; the admin Finale panel extends `/advancement`; the prize fund is its own resource, `GET`/`PUT /series/{id}/prize-fund`, replaced as a whole grid.
  - A prize amount of zero saves a zero payout row.
  - Positions and prize fund rows are capped at 200.
  - `Series.ManageFinale` joins `SeriesAdvancementViewPermissions`; `ManagePayouts` does not.
  - "Series has no Finale" is a 422.
  - The Recompute 409 names what will be cleared in its description only.

### Naming (2026-11-27)

- The amounts a Series sets aside by position are its **Prize Fund** (`Series.PrizeFund`, table `series_prizes`, page and route `prize-fund`). Each entry is a **`SeriesPrize`**: what a position is worth, with no bowler. **`SeriesPayout`** is what a bowler was awarded. *Supersedes* the "payout schedule" of #260.
- Permission stays `Series.ManagePayouts`; it covers the prize fund and the saved payouts. The feature, branch, migration `AddSeriesPayouts`, help doc `series-payouts` and `series_payouts` table keep their names.
- A Series Prize Fund is not a tournament's prize fund (the money a tournament pays out, which NEBA Added Money goes into). The glossary entry must say so.

### Mockup requirements (from the user)

Show both what an admin (the person entering) sees and what the public sees. The most attention goes to how payouts look when everything is Official: there is a lot of data on screen, most of it in collapsible sections.

## Phase 1: API

Code draft. Never compiled or run. API paths are under `src/Neba.Api/`, contracts under `src/Neba.Api.Contracts/`.

### Endpoints

All in `SeriesEndpointGroup`, version 1.0, with `WithName`. Writes return 204 with 400, 401, 403, 404, 409, 422.

| Name | Route | Permission |
|---|---|---|
| `GetPrizeFund` | `GET series/{id}/prize-fund` (200) | `Series.ManagePayouts` |
| `EditPrizeFund` | `PUT series/{id}/prize-fund` | `Series.ManagePayouts` |
| `ReplaceFinalist` | `POST series/{id}/finale/replacements` | `Series.ManageFinale` |
| `SetFinaleOrder` | `PUT series/{id}/finale/finishing-order` | `Series.ManageFinale` |
| `MakeFinaleOfficial` | `PUT series/{id}/finale/official` | `Series.MakeStageOfficial`; `Amounts` also needs `Series.ManagePayouts` |
| `EditPayouts` | `PUT series/{id}/payouts` | `Series.ManagePayouts` |
| `MakeStageOfficial` (existing) | unchanged; optional `Amounts` override, missing-amounts 409 | unchanged; `Amounts` also needs `Series.ManagePayouts` |
| `RecomputeSeriesAdvancement` (existing) | unchanged; richer 409 text | `Series.EditSeries` |

Existing `Series.Version.Conflict`, `Series.Advancement.Busy`, `Series.ConcurrentChange`, `Series.Save.Conflict` (409) and `Series.NotFound` (404) apply to every write.

### Database layer

Money is `numeric(7,2)`. One migration, `AddSeriesPayouts` (so this cannot ship through `hotfix.yml`). Paths are under `src/Neba.Api/`.

#### `Database/Configurations/SeriesPrizeConfiguration.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class SeriesPrizeConfiguration
    : IEntityTypeConfiguration<SeriesPrize>
{
    public void Configure(EntityTypeBuilder<SeriesPrize> builder)
    {
        builder.ToTable("series_prizes", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_series_prizes_position_positive", "position > 0");
            table.HasCheckConstraint("ck_series_prizes_amount_not_negative", "amount >= 0");
        });

        // series_id int -> series.id, cascade (set in SeriesConfiguration).
        builder.Property<int>(SeriesConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(prize => prize.Position)
            .ValueGeneratedNever();

        // One amount per Series Position. Update in place; never delete and re-add a key in one save.
        builder.HasKey(SeriesConfiguration.ForeignKeyName, nameof(SeriesPrize.Position));

        builder.Property(prize => prize.Amount)
            .HasPrecision(7, 2)
            .IsRequired();
    }
}
```

#### `Database/Configurations/SeriesPayoutConfiguration.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class SeriesPayoutConfiguration
    : IEntityTypeConfiguration<SeriesPayout>
{
    public void Configure(EntityTypeBuilder<SeriesPayout> builder)
    {
        builder.ToTable("series_payouts", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_series_payouts_position_positive", "position > 0");
            table.HasCheckConstraint("ck_series_payouts_amount_not_negative", "amount >= 0");
        });

        // series_id int -> series.id, ClientCascade (set in SeriesConfiguration).
        builder.Property<int>(SeriesConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(payout => payout.Position)
            .ValueGeneratedNever();

        // Keyed by position, not bowler: a replacement moves the row to another bowler.
        builder.HasKey(SeriesConfiguration.ForeignKeyName, nameof(SeriesPayout.Position));

        builder.Property(payout => payout.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName)
            .IsRequired();

        builder.HasOne(payout => payout.Bowler)
            .WithMany()
            .HasForeignKey(payout => payout.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Restrict);

        // One payout per bowler per Series.
        builder.HasIndex(SeriesConfiguration.ForeignKeyName, nameof(SeriesPayout.BowlerId))
            .IsUnique();

        // Bowler delete and merge lookups.
        builder.HasIndex(payout => payout.BowlerId);

        builder.Property(payout => payout.Amount)
            .HasPrecision(7, 2)
            .IsRequired();
    }
}
```

`IsUlid` calls `ValueGeneratedNever`, which does not stop `BowlerId` from being updated.

#### `Database/Configurations/SeriesPositionConfiguration.cs`

Replace the `ToTable` call:

```csharp
        builder.ToTable("series_positions", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_series_positions_position_positive", "position > 0");
            table.HasCheckConstraint("ck_series_positions_computed_position_positive", "computed_position > 0");
            table.HasCheckConstraint(
                "ck_series_positions_finale_position",
                "finale_position IS NULL OR (finale_position > 0 AND is_finalist IS TRUE)");
        });
```

Add after `builder.Property(position => position.IsFinalist);`:

```csharp
        // What the Placement compute produced. Position differs from it after a finalist replacement.
        builder.Property(position => position.ComputedPosition)
            .IsRequired();

        // The entered Finale finishing order. No index: a reorder swaps values between rows.
        builder.Property(position => position.FinalePosition);
```

The existing `(series_id, position)` index stays non-unique.

#### `Database/Configurations/SeriesConfiguration.cs`

Replace the `ToTable` call:

```csharp
        builder.ToTable("series", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint(
                "ck_series_finale_all_or_none",
                "(finale_finalist_count IS NULL AND finale_date IS NULL AND finale_start_time IS NULL) OR " +
                "(finale_finalist_count IS NOT NULL AND finale_date IS NOT NULL AND finale_start_time IS NOT NULL)");

            table.HasCheckConstraint(
                "ck_series_finale_official_requires_finale",
                "finale_official_at_utc IS NULL OR finale_finalist_count IS NOT NULL");
        });
```

Add before the two `builder.Ignore` lines:

```csharp
        // On the Series, not the owned Finale, which ReplaceConfiguration replaces on every rename or reschedule.
        builder.Property(series => series.FinaleOfficialAt)
            .HasColumnName("finale_official_at_utc");

        builder.HasMany(series => series.PrizeFund)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(series => series.PrizeFund)
            .HasField("_prizeFund")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // ClientCascade: removing a payout from the collection deletes the row, and the database still refuses a
        // Series delete. Never load Payouts and then remove the Series.
        builder.HasMany(series => series.Payouts)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.ClientCascade);

        builder.Navigation(series => series.Payouts)
            .HasField("_payouts")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
```

#### `Database/AppDbContext.cs`

Add after `ApplyConfiguration(new SeriesPositionConfiguration())`. No `DbSet` or converter registration is needed.

```csharp
        modelBuilder.ApplyConfiguration(new SeriesPrizeConfiguration());
        modelBuilder.ApplyConfiguration(new SeriesPayoutConfiguration());
```

#### Migration `AddSeriesPayouts`

From `src/Neba.Api` (stop and report if it warns about the `dotnet ef` tool version):

```bash
ConnectionStrings__bowlneba="Host=localhost;Database=dummy" dotnet ef migrations add AddSeriesPayouts --context AppDbContext --output-dir Database/Migrations
```

Replace the generated `AddColumn<int>` for `computed_position` (expected `nullable: false, defaultValue: 0`) with this, before the `AddCheckConstraint` calls. Add no `defaultValue` to the `AlterColumn`. `Down` needs no edit.

```csharp
            migrationBuilder.AddColumn<int>(
                name: "computed_position",
                schema: "app",
                table: "series_positions",
                type: "integer",
                nullable: true);

            // Backfill: no replacement exists yet, so every stored position is the computed one.
            migrationBuilder.Sql(
                """
                UPDATE app.series_positions
                SET computed_position = position
                WHERE computed_position IS NULL;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "computed_position",
                schema: "app",
                table: "series_positions",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
```

Check the generated file: all seven new check constraints (`ck_series_prizes_*`, `ck_series_payouts_*`, `ck_series_positions_computed_position_positive`, `ck_series_positions_finale_position`, `ck_series_finale_official_requires_finale`); payouts to `series` is not `ReferentialAction.Cascade`; payouts to `bowlers` is `Restrict` on `domain_id`; amounts to `series` is `Cascade`; `ck_series_finale_all_or_none` is not dropped and re-added with changed SQL.

#### `Auditing/AuditingConfiguration.cs`

In `ConfigureAppDbContextAuditing`, after `.Include<StageOverride>()`:

```csharp
            .Include<SeriesPosition>()
            .Include<SeriesPrize>()
            .Include<SeriesPayout>()
```

#### `Features/Stats/GetSeasonStats/GetSeasonStatsQueryHandler.cs`

In `ComputeSeasonStatsAsync`, rename `var bowlerStats = await _bowlerSeasonStats` to `var storedStats = ...` (query unchanged), then add after it (and `using Neba.Api.Features.Bowlers.Domain;`):

```csharp
        // Series payouts are added when read; bowler_season_stats does not hold them.
        var seriesWinnings = await ReadSeriesWinningsAsync(seasonId, cancellationToken);

        var bowlerStats = storedStats.ConvertAll(stat => stat with
        {
            TournamentWinnings = stat.TournamentWinnings + seriesWinnings.GetValueOrDefault(stat.BowlerId)
        });
```

```csharp
    // Every saved Series payout in the season, summed per bowler. About 100 rows at most, so the sum runs here.
    private async Task<Dictionary<BowlerId, decimal>> ReadSeriesWinningsAsync(
        SeasonId seasonId,
        CancellationToken cancellationToken)
    {
        var payouts = await appDbContext.Series.AsNoTracking()
            .Where(series => series.SeasonId == seasonId)
            .SelectMany(series => series.Payouts, (_, payout) => new { payout.BowlerId, payout.Amount })
            .ToListAsync(cancellationToken);

        return payouts
            .GroupBy(payout => payout.BowlerId)
            .ToDictionary(group => group.Key, group => group.Sum(payout => payout.Amount));
    }
```

Do not write the type name `Series` in this file; it resolves to the feature namespace (`appDbContext.Series` is fine). Update the XML summary of `BowlerSeasonStatsDto.TournamentWinnings`:

```csharp
    /// <summary>
    /// Cash prize money earned in the Season: tournament prize money plus saved Series payouts. Excludes Cup earnings.
    /// </summary>
```

### API layer

Deliberate choices in this code:

- **The request id is `Id`, not `SeriesId`**, so it binds from the `{id}` route as every Series command request does.
- **`PaidAmount` matches by bowler. `PrizeAmount` reads position `FinalePosition ?? Position`.** A finalist's payout position is the finale position.
- **Added `AdvanceResult.PayoutOnly`** to keep payout writes out of the "0 computed" log.
- **Payout cache eviction is wrapped in try/catch**, so a failed eviction cannot fail the write whatever FusionCache does.

#### Domain (`Features/Series/Domain`)

##### `SeriesPayoutRules.cs` (new)
```csharp
namespace Neba.Api.Features.Series.Domain;

internal enum PayoutStep
{
    Placement,
    Finale,
}

/// <summary>Payout rules the writes and the reads share.</summary>
internal static class SeriesPayoutRules
{
    public const int MaxPosition = 200;
    public const decimal MaxAmount = 99_999.99m;

    public static bool IsValidPosition(int position)
        => position is > 0 and <= MaxPosition;

    public static bool IsValidAmount(decimal amount)
        => amount is >= 0 and <= MaxAmount && decimal.Round(amount, 2) == amount;

    public static bool? IsFinalist(int computedPosition, int? finalistCount)
        => finalistCount is { } count ? computedPosition <= count : null;

    public static PayoutStep SettledBy(int position, int? finalistCount)
        => position <= (finalistCount ?? 0) ? PayoutStep.Finale : PayoutStep.Placement;

    public static bool HidesFinalist(bool? isFinalist, bool finaleOfficial)
        => isFinalist == true && !finaleOfficial;

    public static bool IsChampion(
        int position, int? finalePosition, bool hasFinale, bool placementOfficial, bool finaleOfficial)
        => hasFinale
            ? finaleOfficial && finalePosition == 1
            : placementOfficial && position == 1;

    public static int ExpectedPositionCount(int positionCount, int? lastSurvivorAdvancingCount)
        => positionCount > 0 ? positionCount : Math.Min(lastSurvivorAdvancingCount ?? 0, MaxPosition);

    public static Error? MakeFinaleOfficialBlocker(bool placementOfficial, bool placementStale, bool orderEntered)
    {
        if (!placementOfficial)
        {
            return SeriesPayoutErrors.PlacementNotOfficial;
        }

        if (placementStale)
        {
            return SeriesPayoutErrors.PlacementStale;
        }

        return orderEntered ? null : SeriesPayoutErrors.OrderNotEntered;
    }
}
```
(`using ErrorOr;`)

##### `SeriesPrize.cs`, `SeriesPayout.cs`, `SeriesPrizeDefinition.cs`, `SeriesPayoutAmountDefinition.cs` (new)
```csharp
/// <summary>The prize amount for one Series Position.</summary>
public sealed class SeriesPrize
{
    /// <summary>The Series Position.</summary>
    public required int Position { get; init; }

    /// <summary>The amount. Zero is valid.</summary>
    public decimal Amount { get; private set; }

    private SeriesPrize()
    { }

    internal static ErrorOr<SeriesPrize> Create(int position, decimal amount)
    {
        if (!SeriesPayoutRules.IsValidPosition(position))
        {
            return SeriesPayoutErrors.PositionInvalid;
        }

        var created = new SeriesPrize { Position = position };
        var changed = created.ChangeAmount(amount);

        return changed.IsError ? changed.Errors : created;
    }

    internal ErrorOr<Updated> ChangeAmount(decimal amount)
    {
        if (!SeriesPayoutRules.IsValidAmount(amount))
        {
            return SeriesPayoutErrors.AmountInvalid;
        }

        Amount = amount;

        return Result.Updated;
    }
}
```
```csharp
/// <summary>A saved payout. It belongs to a position; a replacement moves it to another bowler.</summary>
public sealed class SeriesPayout
{
    /// <summary>The Series Position; for a finalist, the Finale finishing position.</summary>
    public required int Position { get; init; }

    /// <summary>The payee.</summary>
    public BowlerId BowlerId { get; private set; }

    internal Bowler Bowler { get; init; } = null!;

    /// <summary>The amount paid.</summary>
    public decimal Amount { get; private set; }

    private SeriesPayout()
    { }

    internal static ErrorOr<SeriesPayout> Create(int position, BowlerId bowlerId, decimal amount)
    {
        if (!SeriesPayoutRules.IsValidPosition(position))
        {
            return SeriesPayoutErrors.PositionInvalid;
        }

        var created = new SeriesPayout { Position = position, BowlerId = bowlerId };
        var changed = created.ChangeAmount(amount);

        return changed.IsError ? changed.Errors : created;
    }

    internal ErrorOr<Updated> ChangeAmount(decimal amount)
    {
        if (!SeriesPayoutRules.IsValidAmount(amount))
        {
            return SeriesPayoutErrors.AmountInvalid;
        }

        Amount = amount;

        return Result.Updated;
    }

    internal void MoveTo(BowlerId bowlerId)
        => BowlerId = bowlerId;
}
```
```csharp
/// <summary>An amount for one saved or about-to-be-saved payout.</summary>
public sealed record SeriesPayoutAmountDefinition
{
    /// <summary>The Series Position; for a finalist, the finishing position.</summary>
    public required int Position { get; init; }

    /// <summary>The amount to pay.</summary>
    public required decimal Amount { get; init; }
}

/// <summary>One submitted prize fund row.</summary>
public sealed record SeriesPrizeDefinition
{
    /// <summary>The Series Position.</summary>
    public required int Position { get; init; }

    /// <summary>The amount.</summary>
    public required decimal Amount { get; init; }
}
```
Usings: `ErrorOr`, `Neba.Api.Features.Bowlers.Domain`.

##### `SeriesPayoutErrors.cs` (new)
```csharp
using ErrorOr;

namespace Neba.Api.Features.Series.Domain;

internal static class SeriesPayoutErrors
{
    public const string PayoutPositionsKey = "PayoutPositions";

    public static readonly Error PositionInvalid = Error.Validation(
        code: "Series.PrizeFund.PositionInvalid",
        description: $"A position must be from 1 to {SeriesPayoutRules.MaxPosition}.");

    public static readonly Error AmountInvalid = Error.Validation(
        code: "Series.PrizeFund.AmountInvalid",
        description: "An amount must be from 0 to 99,999.99 with at most two decimals.");

    public static readonly Error DuplicatePosition = Error.Validation(
        code: "Series.PrizeFund.DuplicatePosition",
        description: "A position is listed more than once.");

    public static Error AmountsMissing(int[] positions) => Error.Conflict(
        code: "Series.PrizeFund.Missing",
        description: $"Set a payout amount for position(s) {string.Join(", ", positions)} first.",
        metadata: Positions(positions));

    public static Error NotPaid(int[] positions) => Error.Conflict(
        code: "Series.Payouts.NotPaid",
        description: $"Position(s) {string.Join(", ", positions)} have no saved payout.",
        metadata: Positions(positions));

    public static Error NotSettledHere(int[] positions) => Error.Validation(
        code: "Series.Payouts.NotSettledHere",
        description: $"Position(s) {string.Join(", ", positions)} are not paid by this step.");

    public static Error AlreadySaved(int[] positions) => Error.Conflict(
        code: "Series.Payouts.AlreadySaved",
        description: $"Position(s) {string.Join(", ", positions)} were already saved with a different amount. Reload, then correct the payout.",
        metadata: Positions(positions));

    public static readonly Error AmountsNotAllowed = Error.Forbidden(
        code: "Series.Payouts.AmountsNotAllowed",
        description: "Changing a payout amount requires Series.ManagePayouts.");

    public static readonly Error NoFinale = Error.Validation(
        code: "Series.Finale.None",
        description: "This Series has no Finale.");

    public static readonly Error PlacementNotOfficial = Error.Conflict(
        code: "Series.Finale.PlacementNotOfficial",
        description: "The Placement tournament must be official first.");

    public static readonly Error FinaleAlreadyOfficial = Error.Conflict(
        code: "Series.Finale.AlreadyOfficial",
        description: "The Finale is official, so finalists can no longer be replaced.");

    public static readonly Error PlacementStale = Error.Conflict(
        code: "Series.Finale.PlacementStale",
        description: "The Placement tournament is stale. Recompute it before marking the Finale official.");

    public static readonly Error OrderNotEntered = Error.Conflict(
        code: "Series.Finale.OrderNotEntered",
        description: "Enter the Finale finishing order first.");

    public static readonly Error OrderConfirmationRequired = Error.Conflict(
        code: "Series.Finale.OrderConfirmationRequired",
        description: "The Finale is official. Changing the order clears the finalist payouts and the Official mark. Confirm to continue.");

    public static readonly Error BowlerNotPositioned = Error.Validation(
        code: "Series.Finale.BowlerNotPositioned",
        description: "A bowler has no Series Position.");

    public static readonly Error NotCurrentFinalists = Error.Conflict(
        code: "Series.Finale.Order.NotCurrentFinalists",
        description: "The finishing order must list exactly the current finalists.");

    public static readonly Error OutgoingNotFinalist = Error.Conflict(
        code: "Series.Finale.Replacement.OutgoingNotFinalist",
        description: "The bowler being replaced is not a finalist.");

    public static readonly Error IncomingAlreadyFinalist = Error.Conflict(
        code: "Series.Finale.Replacement.IncomingAlreadyFinalist",
        description: "The replacement bowler is already a finalist.");

    private static Dictionary<string, object> Positions(int[] positions)
        => new() { { PayoutPositionsKey, positions } };
}
```

##### `Series.Payouts.cs` (new partial)
```csharp
using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Series.Domain;

public sealed partial class Series
{
    private readonly List<SeriesPrize> _prizeFund = [];

    /// <summary>The prize fund.</summary>
    public IReadOnlyCollection<SeriesPrize> PrizeFund
        => _prizeFund.AsReadOnly();

    private readonly List<SeriesPayout> _payouts = [];

    /// <summary>The saved payouts.</summary>
    public IReadOnlyCollection<SeriesPayout> Payouts
        => _payouts.AsReadOnly();

    /// <summary>When the Finale became Official. On the Series because <see cref="Finale"/> is replaced on every edit.</summary>
    public DateTimeOffset? FinaleOfficialAt { get; private set; }

    /// <summary>Replaces the whole prize fund. Saved payouts never change.</summary>
    public ErrorOr<AdvanceResult> SetPrizeFund(
        IReadOnlyList<SeriesPrizeDefinition> amounts, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(amounts);

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        List<Error> invalid = [];
        if (amounts.Any(a => !SeriesPayoutRules.IsValidPosition(a.Position)))
        {
            invalid.Add(SeriesPayoutErrors.PositionInvalid);
        }

        if (amounts.Any(a => !SeriesPayoutRules.IsValidAmount(a.Amount)))
        {
            invalid.Add(SeriesPayoutErrors.AmountInvalid);
        }

        if (amounts.DistinctBy(a => a.Position).Count() != amounts.Count)
        {
            invalid.Add(SeriesPayoutErrors.DuplicatePosition);
        }

        if (invalid.Count > 0)
        {
            return invalid;
        }

        var submitted = amounts.ToDictionary(a => a.Position, a => a.Amount);

        if (_prizeFund.Count == submitted.Count
            && _prizeFund.TrueForAll(a => submitted.TryGetValue(a.Position, out var amount) && amount == a.Amount))
        {
            return AdvanceResult.None;
        }

        // Sync on position: update in place, never delete and re-add one key in one save.
        _prizeFund.RemoveAll(a => !submitted.ContainsKey(a.Position));

        foreach (var (position, amount) in submitted)
        {
            var existing = _prizeFund.Find(a => a.Position == position);
            if (existing is null)
            {
                _prizeFund.Add(SeriesPrize.Create(position, amount).Value);
            }
            else
            {
                _ = existing.ChangeAmount(amount).Value;
            }
        }

        return Finish(new FoldTrace { Changed = true, PayoutOnly = true });
    }

    /// <summary>Corrects saved payouts, for example to split a tie. The prize fund does not change.</summary>
    public ErrorOr<AdvanceResult> SetPayoutAmounts(IReadOnlyList<SeriesPayoutAmountDefinition> amounts, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(amounts);

        var invalid = ValidatePayoutAmounts(amounts);
        if (invalid.Count > 0)
        {
            return invalid;
        }

        var unpaid = amounts.Where(a => !_payouts.Exists(p => p.Position == a.Position))
            .Select(a => a.Position).Order().ToArray();
        var changed = amounts.Where(a => _payouts.Exists(p => p.Position == a.Position && p.Amount != a.Amount)).ToList();

        if (unpaid.Length == 0 && changed.Count == 0)
        {
            return AdvanceResult.None; // before the version check, so a retry never conflicts
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        if (unpaid.Length > 0)
        {
            return SeriesPayoutErrors.NotPaid(unpaid);
        }

        foreach (var amount in changed)
        {
            _ = _payouts.Single(p => p.Position == amount.Position).ChangeAmount(amount.Amount).Value;
        }

        return Finish(new FoldTrace
        {
            Changed = true,
            PayoutOnly = true,
            PayoutsOrStandingsChanged = true,
            PayoutsSaved = changed.Count,
        });
    }

    private static List<Error> ValidatePayoutAmounts(IReadOnlyList<SeriesPayoutAmountDefinition> amounts)
    {
        List<Error> invalid = [];
        if (amounts.Any(a => !SeriesPayoutRules.IsValidPosition(a.Position)))
        {
            invalid.Add(SeriesPayoutErrors.PositionInvalid);
        }

        if (amounts.Any(a => !SeriesPayoutRules.IsValidAmount(a.Amount)))
        {
            invalid.Add(SeriesPayoutErrors.AmountInvalid);
        }

        if (amounts.DistinctBy(a => a.Position).Count() != amounts.Count)
        {
            invalid.Add(SeriesPayoutErrors.DuplicatePosition);
        }

        return invalid;
    }

    // Overrides on a mark that already happened: the same amounts are a retry, different ones must not vanish.
    private ErrorOr<AdvanceResult> RepeatedMark(IReadOnlyList<SeriesPayoutAmountDefinition> amounts)
    {
        var different = amounts.Where(a => !_payouts.Exists(p => p.Position == a.Position && p.Amount == a.Amount))
            .Select(a => a.Position).Order().ToArray();

        return different.Length > 0 ? SeriesPayoutErrors.AlreadySaved(different) : AdvanceResult.None;
    }

    /// <summary>Swaps a finalist with a bowler below the cut. Swapping the same two back undoes it.</summary>
    public ErrorOr<AdvanceResult> ReplaceFinalist(BowlerId outgoingBowlerId, BowlerId incomingBowlerId, int expectedVersion)
    {
        if (Finale is null)
        {
            return SeriesPayoutErrors.NoFinale;
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        if (FindPlacementStage()?.Status != StageStatus.Official)
        {
            return SeriesPayoutErrors.PlacementNotOfficial;
        }

        if (FinaleOfficialAt is not null)
        {
            return SeriesPayoutErrors.FinaleAlreadyOfficial;
        }

        var outgoing = _positions.Find(p => p.BowlerId == outgoingBowlerId);
        var incoming = _positions.Find(p => p.BowlerId == incomingBowlerId);
        if (outgoing is null || incoming is null)
        {
            return SeriesPayoutErrors.BowlerNotPositioned;
        }

        if (outgoing.IsFinalist != true)
        {
            return SeriesPayoutErrors.OutgoingNotFinalist;
        }

        if (incoming.IsFinalist == true)
        {
            return SeriesPayoutErrors.IncomingAlreadyFinalist;
        }

        var finalistPosition = outgoing.Position;
        var belowCutPosition = incoming.Position;
        var payout = _payouts.Find(p => p.Position == belowCutPosition);

        outgoing.TakePlace(belowCutPosition, isFinalist: false);
        incoming.TakePlace(finalistPosition, isFinalist: true);
        payout?.MoveTo(outgoing.BowlerId); // the payout stays with its position

        foreach (var position in _positions)
        {
            position.SetFinalePosition(null);
        }

        return Finish(new FoldTrace { Changed = true, PayoutOnly = true, PayoutsOrStandingsChanged = true });
    }

    /// <summary>Records the finalists' finishing order. It is not public until the Finale is Official.</summary>
    public ErrorOr<AdvanceResult> SetFinaleOrder(
        IReadOnlyList<BowlerId> bowlerIds, bool confirmChangeOfficial, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(bowlerIds);

        if (Finale is null)
        {
            return SeriesPayoutErrors.NoFinale;
        }

        var current = _positions.Where(p => p.FinalePosition is not null)
            .OrderBy(p => p.FinalePosition)
            .Select(p => p.BowlerId);

        if (bowlerIds.Count > 0 && current.SequenceEqual(bowlerIds))
        {
            return AdvanceResult.None; // before the version check, so a retry never conflicts
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        if (FindPlacementStage()?.Status != StageStatus.Official)
        {
            return SeriesPayoutErrors.PlacementNotOfficial;
        }

        if (bowlerIds.Any(id => !_positions.Exists(p => p.BowlerId == id)))
        {
            return SeriesPayoutErrors.BowlerNotPositioned;
        }

        var finalists = _positions.Where(p => p.IsFinalist == true).Select(p => p.BowlerId).ToHashSet();
        if (bowlerIds.Count != finalists.Count || !finalists.SetEquals(bowlerIds))
        {
            return SeriesPayoutErrors.NotCurrentFinalists;
        }

        var trace = new FoldTrace { Changed = true, PayoutOnly = true };

        if (FinaleOfficialAt is not null)
        {
            if (!confirmChangeOfficial)
            {
                return SeriesPayoutErrors.OrderConfirmationRequired;
            }

            var finalistCount = Finale.FinalistCount;
            trace.PayoutsCleared = _payouts.RemoveAll(p => p.Position <= finalistCount);
            trace.PayoutsOrStandingsChanged = true;
            FinaleOfficialAt = null;
        }

        for (var index = 0; index < bowlerIds.Count; index++)
        {
            _positions.Single(p => p.BowlerId == bowlerIds[index]).SetFinalePosition(index + 1);
        }

        return Finish(trace);
    }

    /// <summary>Marks the Finale Official and saves the finalists' payouts; <c>amounts</c> overrides the prize fund. Doing it again does nothing.</summary>
    public ErrorOr<AdvanceResult> MakeFinaleOfficial(
        int expectedVersion, DateTimeOffset now, IReadOnlyList<SeriesPayoutAmountDefinition>? amounts = null)
    {
        if (Finale is null)
        {
            return SeriesPayoutErrors.NoFinale;
        }

        if (FinaleOfficialAt is not null)
        {
            return RepeatedMark(amounts ?? []); // before the version check
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        var placement = FindPlacementStage();
        var finalists = _positions.Where(p => p.IsFinalist == true).ToList();

        if (SeriesPayoutRules.MakeFinaleOfficialBlocker(
                placement?.Status == StageStatus.Official,
                placement?.IsStale == true,
                finalists.Count > 0 && finalists.TrueForAll(p => p.FinalePosition is not null)) is { } blocker)
        {
            return blocker;
        }

        var trace = new FoldTrace { Changed = true, PayoutOnly = true, PayoutsOrStandingsChanged = true };

        var saved = SavePayouts([.. finalists.Select(p => (p.FinalePosition!.Value, p.BowlerId))], amounts ?? [], trace);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        FinaleOfficialAt = now;

        return Finish(trace);
    }

    private SeriesStage? FindPlacementStage()
        => _stages.Find(s => s.Kind == StageKind.Placement);

    // All or nothing: nothing is added unless every payee's position has an amount.
    private ErrorOr<Success> SavePayouts(
        IReadOnlyList<(int Position, BowlerId BowlerId)> payees,
        IReadOnlyList<SeriesPayoutAmountDefinition> overrides,
        FoldTrace trace)
    {
        var invalid = ValidatePayoutAmounts(overrides);
        if (invalid.Count > 0)
        {
            return invalid;
        }

        var notSettled = overrides.Where(o => !payees.Any(p => p.Position == o.Position))
            .Select(o => o.Position).Order().ToArray();
        if (notSettled.Length > 0)
        {
            return SeriesPayoutErrors.NotSettledHere(notSettled);
        }

        var missing = payees.Where(p => !_prizeFund.Exists(a => a.Position == p.Position))
            .Select(p => p.Position).Order().ToArray();
        if (missing.Length > 0)
        {
            return SeriesPayoutErrors.AmountsMissing(missing);
        }

        var created = payees
            .Select(p => SeriesPayout.Create(
                p.Position,
                p.BowlerId,
                overrides.FirstOrDefault(o => o.Position == p.Position)?.Amount
                    ?? _prizeFund.Single(a => a.Position == p.Position).Amount))
            .ToList();

        var errors = created.Where(c => c.IsError).SelectMany(c => c.Errors).ToList();
        if (errors.Count > 0)
        {
            return errors;
        }

        _payouts.AddRange(created.Select(c => c.Value));
        trace.PayoutsSaved += created.Count;

        return Result.Success;
    }

    // What an Official Placement Stage carries. A Recompute names these before it clears them.
    private List<string> PlacementCommitments()
    {
        List<string> commitments = [];

        if (_payouts.Count > 0)
        {
            commitments.Add(_payouts.Count == 1 ? "1 saved payout" : $"{_payouts.Count} saved payouts");
        }

        if (_positions.Exists(p => p.Position != p.ComputedPosition))
        {
            commitments.Add("the finalist replacements");
        }

        if (_positions.Exists(p => p.FinalePosition is not null))
        {
            commitments.Add("the Finale finishing order");
        }

        if (FinaleOfficialAt is not null)
        {
            commitments.Add("the Finale's Official mark");
        }

        return commitments;
    }

    private void ClearPlacementCommitments(FoldTrace trace)
    {
        trace.PayoutsCleared += _payouts.Count;
        trace.PayoutsOrStandingsChanged = true;

        _payouts.Clear();
        FinaleOfficialAt = null;

        foreach (var position in _positions)
        {
            position.ResetToComputed(Finale?.FinalistCount);
        }
    }
}
```

##### `SeriesPosition.cs` edits
`Create` keeps its signature. Add the two properties, replace `Update` and `ToDraft`, add three methods.
```csharp
    /// <summary>The position the last compute gave. A replacement does not change it.</summary>
    public int ComputedPosition { get; private set; }

    /// <summary>The entered Finale finishing position, or null.</summary>
    public int? FinalePosition { get; private set; }

    internal ErrorOr<Updated> Update(int position, bool bowled, bool? isFinalist)
    {
        if (position <= 0)
        {
            return SeriesAdvancementErrors.PositionInvalid;
        }

        Position = position;
        ComputedPosition = position;
        FinalePosition = null;
        Bowled = bowled;
        IsFinalist = isFinalist;

        return Result.Updated;
    }

    internal void TakePlace(int position, bool isFinalist)
    {
        Position = position;
        IsFinalist = isFinalist;
    }

    internal void SetFinalePosition(int? finalePosition)
        => FinalePosition = finalePosition;

    internal void ResetToComputed(int? finalistCount)
    {
        Position = ComputedPosition;
        IsFinalist = SeriesPayoutRules.IsFinalist(ComputedPosition, finalistCount);
        FinalePosition = null;
    }

    // Compares as computed, so a replacement never makes the Official Placement Stage stale.
    internal PositionDraft ToDraft(int? finalistCount)
        => new(BowlerId, ComputedPosition, Bowled, SeriesPayoutRules.IsFinalist(ComputedPosition, finalistCount));
```

##### `Series.Advancement.cs` edits

`FoldTrace`, add:
```csharp
        public bool PayoutsOrStandingsChanged { get; set; }
        public bool PayoutOnly { get; set; }
        public int PayoutsSaved { get; set; }
        public int PayoutsCleared { get; set; }
```
`Finish`, add to the initializer:
```csharp
            PayoutsOrStandingsChanged = trace.PayoutsOrStandingsChanged,
            PayoutOnly = trace.PayoutOnly,
            PayoutsSavedCount = trace.PayoutsSaved,
            PayoutsClearedCount = trace.PayoutsCleared,
```
`Recompute`, replace the confirmation block:
```csharp
        if (officialOrders.Count > 0 && !confirmResetOfficial)
        {
            var reachesOfficialPlacement = _stages.Exists(s => s.Order >= stage.Order
                && s.Kind == StageKind.Placement && s.Status == StageStatus.Official);

            return SeriesAdvancementErrors.ConfirmationRequired(
                officialOrders, reachesOfficialPlacement ? PlacementCommitments() : []);
        }
```
`MakeOfficial` gains a last parameter `IReadOnlyList<SeriesPayoutAmountDefinition>? amounts = null`. Its existing already-Official early return becomes `return RepeatedMark(amounts ?? []);`. A non-Placement Stage given amounts returns `SeriesPayoutErrors.NotSettledHere` with those positions, before it changes anything. Then replace from `stage.MarkOfficial(now);` to the end:
```csharp
        var trace = new FoldTrace { Changed = true, StatusChanged = true };

        if (stage.Kind == StageKind.Placement)
        {
            var payees = _positions
                .Where(p => SeriesPayoutRules.SettledBy(p.Position, Finale?.FinalistCount) == PayoutStep.Placement)
                .Select(p => (p.Position, p.BowlerId))
                .ToList();

            var saved = SavePayouts(payees, amounts ?? [], trace);
            if (saved.IsError)
            {
                return saved.Errors;
            }

            trace.PayoutsOrStandingsChanged = true; // standings go public even when nothing is paid
        }

        stage.MarkOfficial(now);
        trace.Official.Add(stage.Id);

        return Finish(trace);
```
`EvaluateStage`, first branch (cannot compute):
```csharp
            if (mode == FoldMode.ResetOfficial && stage.Status == StageStatus.Official)
            {
                if (stage.Kind == StageKind.Placement)
                {
                    ClearPlacementCommitments(trace);
                }

                stage.MarkComputed(now);
                trace.Changed = true;
                trace.StatusChanged = true;
            }
```
`EvaluateStage`, third branch, before `ApplyComputation`:
```csharp
            var statusBefore = stage.Status;

            // Official reaches here only in ResetOfficial mode, so jobs never clear.
            if (statusBefore == StageStatus.Official && stage.Kind == StageKind.Placement)
            {
                ClearPlacementCommitments(trace);
            }
```
`SameOutput`, Placement branch:
```csharp
            return SameSet(_positions.Select(p => p.ToDraft(Finale?.FinalistCount)), computed.Positions, d => d.BowlerId);
```

##### `AdvanceResult.cs`, add
```csharp
    /// <summary>True when saved payouts or public standings changed. Evicts the season stats and Series caches.</summary>
    public bool PayoutsOrStandingsChanged { get; init; }

    /// <summary>True for a prize fund or Finale write, which computes nothing.</summary>
    public bool PayoutOnly { get; init; }

    /// <summary>Payouts added or amended.</summary>
    public int PayoutsSavedCount { get; init; }

    /// <summary>Payouts deleted.</summary>
    public int PayoutsClearedCount { get; init; }
```

##### `SeriesAdvancementErrors.ConfirmationRequired`
```csharp
    public static Error ConfirmationRequired(IReadOnlyCollection<int> officialOrders, IReadOnlyList<string>? alsoCleared = null)
    {
        var one = officialOrders.Count == 1;
        var cleared = alsoCleared switch
        {
            null or { Count: 0 } => string.Empty,
            { Count: 1 } => $" This also clears {alsoCleared[0]}.",
            _ => $" This also clears {string.Join(", ", alsoCleared.Take(alsoCleared.Count - 1))} and {alsoCleared[^1]}.",
        };

        return Error.Conflict(
            code: "Series.Recompute.ConfirmationRequired",
            description: $"{(one ? "Tournament" : "Tournaments")} {string.Join(", ", officialOrders)} {(one ? "is" : "are")} official. Recomputing resets {(one ? "it" : "them")} to Computed.{cleared} Confirm to continue.",
            metadata: new Dictionary<string, object> { { OfficialStageOrdersKey, officialOrders.ToArray() } });
    }
```

---

#### Shared handler pieces (`Features/Series`)

##### `SeriesAdvancement.RunCoreAsync`
Add after `.Include(s => s.Positions)`:
```csharp
            .Include(s => s.PrizeFund)
            .Include(s => s.Payouts)
```
Replace everything after the `saved.IsError` block:
```csharp
        var result = outcome.Value;

        // First, and not tied to the request: the write is already saved.
        if (result.PayoutsOrStandingsChanged)
        {
            await EvictPayoutCachesAsync(series);
        }

        if (result.StatusChanged)
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Tournaments.Tag, token: cancellationToken);
        }

        if (!result.PayoutOnly)
        {
            logger.LogAdvancementApplied(seriesId, result.ComputedStageIds.Count, result.StaleStageIds.Count, result.Version);
        }

        if (result.PayoutsSavedCount > 0)
        {
            logger.LogPayoutsSaved(seriesId, result.PayoutsSavedCount, result.Version);
        }

        if (result.PayoutsClearedCount > 0)
        {
            logger.LogPayoutsCleared(seriesId, result.PayoutsClearedCount, result.Version);
        }

        return outcome;
```
New method:
```csharp
    private async Task EvictPayoutCachesAsync(SeriesAggregate series)
    {
#pragma warning disable CA1031 // A failed eviction must not fail a saved write.
        try
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Stats.SeasonTag(series.SeasonId), token: CancellationToken.None);
            await cache.RemoveByTagAsync(CacheDescriptors.Series.Tag, token: CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogPayoutCacheEvictionFailed(exception, series.Id);
        }
#pragma warning restore CA1031
    }
```

##### Log classes: `SeriesPayoutLogMessages.cs`, `SeriesFinaleLogMessages.cs`
```csharp
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.Series;

internal static partial class SeriesPayoutLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId} prize fund saved: {Rows} row(s), version {Version}.")]
    public static partial void LogPrizeFundSaved(this ILogger logger, SeriesId seriesId, int rows, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: {Count} payout(s) saved, version {Version}.")]
    public static partial void LogPayoutsSaved(this ILogger logger, SeriesId seriesId, int count, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: {Count} payout(s) cleared, version {Version}.")]
    public static partial void LogPayoutsCleared(this ILogger logger, SeriesId seriesId, int count, int version);

    [LoggerMessage(Level = LogLevel.Error, Message = "Series {SeriesId}: payout cache eviction failed.")]
    public static partial void LogPayoutCacheEvictionFailed(this ILogger logger, Exception exception, SeriesId seriesId);
}
```
```csharp
internal static partial class SeriesFinaleLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: finalist {OutgoingBowlerId} replaced by {IncomingBowlerId}, version {Version}.")]
    public static partial void LogFinalistReplaced(this ILogger logger, SeriesId seriesId, BowlerId outgoingBowlerId, BowlerId incomingBowlerId, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: Finale order saved, version {Version}.")]
    public static partial void LogFinaleOrderSet(this ILogger logger, SeriesId seriesId, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: Official Finale reopened by an order change, version {Version}.")]
    public static partial void LogFinaleReopened(this ILogger logger, SeriesId seriesId, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: Finale marked official, version {Version}.")]
    public static partial void LogFinaleOfficial(this ILogger logger, SeriesId seriesId, int version);
}
```

##### `SeriesAdvancementResultSender`
Insert before the final `return`:
```csharp
        // Payout conflicts carry positions.
        if (first.Metadata is { } payoutMetadata
            && payoutMetadata.TryGetValue(SeriesPayoutErrors.PayoutPositionsKey, out var positionsValue)
            && positionsValue is int[] positions)
        {
            foreach (var position in positions)
            {
                addError(new ValidationFailure($"Series.PrizeFund[{position - 1}]", first.Description) { ErrorCode = first.Code });
            }

            return sendErrorsAsync(StatusCodes.Status409Conflict, ct);
        }
```

---

#### `EditPrizeFund` (full)

##### Contracts: `Series/EditPrizeFund/`
```csharp
namespace Neba.Api.Contracts.Series.EditPrizeFund;

/// <summary>Edit prize fund request.</summary>
public sealed record EditPrizeFundRequest
{
    /// <summary>The series id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string Id { get; init; }

    /// <summary>The whole prize fund.</summary>
    public required EditPrizeFundInput PrizeFund { get; init; }
}

/// <summary>The whole prize fund. A position left out is not set.</summary>
public sealed record EditPrizeFundInput
{
    /// <summary>The Version from the last GET.</summary>
    /// <example>3</example>
    public required int Version { get; init; }

    /// <summary>One row per set position.</summary>
    public required IReadOnlyList<SeriesPrizeInput> Amounts { get; init; }
}

/// <summary>One prize amount.</summary>
public sealed record SeriesPrizeInput
{
    /// <summary>The Series Position, 1 to 200.</summary>
    /// <example>1</example>
    public required int Position { get; init; }

    /// <summary>The amount, 0 to 99999.99.</summary>
    /// <example>500.00</example>
    public required decimal Amount { get; init; }
}
```
(One record per file, as the repo does.)

##### `Features/Series/EditPrizeFund/`
```csharp
internal sealed record EditPrizeFundCommand
    : ICommand<Updated>
{
    public required SeriesId SeriesId { get; init; }

    public required int Version { get; init; }

    public required IReadOnlyList<SeriesPrizeDefinition> Amounts { get; init; }
}
```
```csharp
internal sealed class EditPrizeFundCommandHandler(
        SeriesAdvancement advancement, ILogger<EditPrizeFundCommandHandler> logger)
    : ICommandHandler<EditPrizeFundCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(EditPrizeFundCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await advancement.RunWithoutFactsAsync(
            command.SeriesId,
            (series, _, _) => series.SetPrizeFund(command.Amounts, command.Version),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        if (result.Value.Changed)
        {
            logger.LogPrizeFundSaved(command.SeriesId, command.Amounts.Count, result.Value.Version);
        }

        return Result.Updated;
    }
}
```
```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Series.EditPrizeFund;
using Neba.Api.Features.Series.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Series.EditPrizeFund;

internal sealed class EditPrizeFundEndpoint(Messaging.ICommandHandler<EditPrizeFundCommand, Updated> commandHandler)
    : Endpoint<EditPrizeFundRequest>
{
    private readonly Messaging.ICommandHandler<EditPrizeFundCommand, Updated> _commandHandler = commandHandler;

    public override void Configure()
    {
        Put("{id}/prize-fund");
        Group<SeriesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Series")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManagePayouts.PolicyName);

        Description(description => description
            .WithName("EditPrizeFund")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(EditPrizeFundRequest req, CancellationToken ct)
    {
        var result = await _commandHandler.HandleAsync(
            new EditPrizeFundCommand
            {
                SeriesId = new SeriesId(req.Id),
                Version = req.PrizeFund.Version,
                Amounts = [.. req.PrizeFund.Amounts.Select(a => new SeriesPrizeDefinition { Position = a.Position, Amount = a.Amount })],
            }, ct);

        if (result.IsError)
        {
            await SeriesAdvancementResultSender.SendAsync(result.Errors, failure => AddError(failure), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
```
```csharp
internal sealed class EditPrizeFundRequestValidator : Validator<EditPrizeFundRequest>
{
    public EditPrizeFundRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "EditPrizeFundRequest.Id");

        RuleFor(r => r.PrizeFund).NotNull()
            .WithErrorCode("EditPrizeFundRequest.PrizeFundRequired").WithMessage("Prize fund is required.");

        When(r => r.PrizeFund is not null, () =>
        {
            RuleFor(r => r.PrizeFund.Version).GreaterThanOrEqualTo(0)
                .WithErrorCode("EditPrizeFundRequest.VersionInvalid").WithMessage("Version must be zero or more.");

            RuleFor(r => r.PrizeFund.Amounts).Cascade(CascadeMode.Stop)
                .NotNull().WithErrorCode("EditPrizeFundRequest.AmountsRequired").WithMessage("Amounts are required.")
                .Must(rows => rows.Count <= SeriesPayoutRules.MaxPosition)
                .WithErrorCode("EditPrizeFundRequest.TooManyRows").WithMessage($"At most {SeriesPayoutRules.MaxPosition} rows are allowed.")
                .Must(rows => rows.Where(a => a is not null).DistinctBy(a => a.Position).Count() == rows.Count(a => a is not null))
                .WithErrorCode("EditPrizeFundRequest.DuplicatePosition").WithMessage("A position is listed more than once.");

            RuleForEach(r => r.PrizeFund.Amounts)
                .NotNull().WithErrorCode("EditPrizeFundRequest.RowRequired").WithMessage("A row is empty.")
                .ChildRules(row =>
                {
                    row.RuleFor(a => a.Position).InclusiveBetween(1, SeriesPayoutRules.MaxPosition)
                        .WithErrorCode("EditPrizeFundRequest.PositionInvalid")
                        .WithMessage($"A position must be from 1 to {SeriesPayoutRules.MaxPosition}.");

                    row.RuleFor(a => a.Amount).Must(SeriesPayoutRules.IsValidAmount)
                        .WithErrorCode("EditPrizeFundRequest.AmountInvalid")
                        .WithMessage("An amount must be from 0 to 99,999.99 with at most two decimals.");
                });
        });
    }
}
```
Usings: `FastEndpoints`, `FluentValidation`, the contracts namespace, `Neba.Api.Features.Series.Domain`.
```csharp
internal sealed class EditPrizeFundSummary : Summary<EditPrizeFundEndpoint>
{
    public EditPrizeFundSummary()
    {
        Summary = "Saves a Series' prize fund.";
        Description = "Replaces the whole prize fund; a position left out is not set. Saved payouts never change; correct those with EditPayouts. Requires the Series.ManagePayouts permission.";

        ExampleRequest = new EditPrizeFundRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIJ",
            PrizeFund = new EditPrizeFundInput
            {
                Version = 3,
                Amounts = [new SeriesPrizeInput { Position = 1, Amount = 500m }],
            },
        };

        Response(204, "The prize fund was saved (or nothing changed).");
        Response(400, "The request is structurally invalid.");
        Response(401, "The caller is not authenticated.");
        Response(403, "The caller lacks Series.ManagePayouts.");
        Response(404, "Series not found.");
        Response(409, "The Version is stale or advancement is running.");
        Response(422, "A row breaks a payout rule.");
    }
}
```

---

#### The other writes: only what differs
Same folder shape, endpoint body, `ProducesProblemDetails` list and result sender. Each endpoint's `WithName` is the folder name. Each validator has `RuleFor(r => r.Id).IsUlid("Series ID", "{Request}.Id")`, a `NotNull` on the wrapper (`{Request}.{Wrapper}Required`), then `When(wrapper is not null)` with Version `>= 0` (`{Request}.VersionInvalid`).

| | `ReplaceFinalist` | `SetFinaleOrder` | `MakeFinaleOfficial` |
|---|---|---|---|
| Route | `Post("{id}/finale/replacements")` | `Put("{id}/finale/finishing-order")` | `Put("{id}/finale/official")` |
| Policy | `ManageFinale` | `ManageFinale` | `MakeStageOfficial` |
| Request | `ReplaceFinalistRequest {Id, Replacement}` | `SetFinaleOrderRequest {Id, FinishingOrder}` | `MakeFinaleOfficialRequest {Id, Official}` |
| Input | `ReplaceFinalistInput {Version, OutgoingBowlerId, IncomingBowlerId}` | `SetFinaleOrderInput {Version, IReadOnlyList<string> BowlerIds, bool ConfirmChangeOfficial}` | `MakeFinaleOfficialInput {Version, IReadOnlyList<SeriesPayoutAmountInput>? Amounts}` |
| Command (all `ICommand<Updated>`, with `SeriesId`, `Version`) | `BowlerId OutgoingBowlerId`, `BowlerId IncomingBowlerId` | `IReadOnlyList<BowlerId> BowlerIds`, `bool ConfirmChangeOfficial` | `IReadOnlyList<SeriesPayoutAmountDefinition> Amounts`, `IReadOnlyCollection<string> CallerPermissions` |

Contract namespaces: `Neba.Api.Contracts.Series.{UseCase}`, all `required` except `ConfirmChangeOfficial` and `Amounts` on a mark. Handlers are the `EditPrizeFund` handler with these two parts swapped:

```csharp
// ReplaceFinalist
(series, _, _) => series.ReplaceFinalist(command.OutgoingBowlerId, command.IncomingBowlerId, command.Version)
logger.LogFinalistReplaced(command.SeriesId, command.OutgoingBowlerId, command.IncomingBowlerId, result.Value.Version);

// SetFinaleOrder
(series, _, _) => series.SetFinaleOrder(command.BowlerIds, command.ConfirmChangeOfficial, command.Version)
logger.LogFinaleOrderSet(command.SeriesId, result.Value.Version);
if (result.Value.PayoutsOrStandingsChanged) { logger.LogFinaleReopened(command.SeriesId, result.Value.Version); }

// MakeFinaleOfficial
// after the permission check below
(series, _, now) => series.MakeFinaleOfficial(command.Version, now, command.Amounts)
logger.LogFinaleOfficial(command.SeriesId, result.Value.Version);
```
All logging stays inside `if (result.Value.Changed)`.

Endpoint mapping: `new BowlerId(req.Replacement.OutgoingBowlerId)`, `new BowlerId(req.Replacement.IncomingBowlerId)`, `[.. req.FinishingOrder.BowlerIds.Select(id => new BowlerId(id))]`.

Extra validator rules:
```csharp
// ReplaceFinalist, inside When
RuleFor(r => r.Replacement.OutgoingBowlerId).IsUlid("Outgoing bowler ID", "ReplaceFinalistRequest.OutgoingBowlerId");
RuleFor(r => r.Replacement.IncomingBowlerId).IsUlid("Incoming bowler ID", "ReplaceFinalistRequest.IncomingBowlerId")
    .NotEqual(r => r.Replacement.OutgoingBowlerId)
    .WithErrorCode("ReplaceFinalistRequest.SameBowler").WithMessage("Choose two different bowlers.");

// SetFinaleOrder, inside When
RuleFor(r => r.FinishingOrder.BowlerIds).Cascade(CascadeMode.Stop)
    .NotNull().WithErrorCode("SetFinaleOrderRequest.BowlerIdsRequired").WithMessage("Bowler IDs are required.")
    .Must(ids => ids.Count <= SeriesPayoutRules.MaxPosition)
    .WithErrorCode("SetFinaleOrderRequest.TooManyBowlers").WithMessage($"At most {SeriesPayoutRules.MaxPosition} bowlers are allowed.")
    .Must(ids => ids.Distinct(StringComparer.Ordinal).Count() == ids.Count)
    .WithErrorCode("SetFinaleOrderRequest.DuplicateBowler").WithMessage("A bowler is listed more than once.");
RuleForEach(r => r.FinishingOrder.BowlerIds).IsUlid("Bowler ID", "SetFinaleOrderRequest.BowlerId");
```
Summaries (each with `ExampleRequest` and `Response` lines for 204, 400, 401, 403 naming the permission, 404, 409, 422):
- Replace: "Replaces a finalist." Needs a Finale, an Official Placement tournament and a Finale not yet Official. The two swap position and finalist status, a saved payout moves, and an entered order clears.
- Order: "Saves the Finale finishing order." Exactly the current finalists, first place first. Changing an Official order needs `ConfirmChangeOfficial`.
- Official: "Marks the Finale Official." Saves the finalist payouts; refused while stale, with no order or with missing amounts. Doing it again does nothing.

---

#### Payout amounts: `EditPayouts` and the two Mark official use cases

Contracts. `SeriesPayoutAmountInput` lives in `Series/` (namespace `Neba.Api.Contracts.Series`) because three use cases send it.
```csharp
/// <summary>An amount for one payout.</summary>
public sealed record SeriesPayoutAmountInput
{
    /// <summary>The Series Position, 1 to 200.</summary>
    /// <example>7</example>
    public required int Position { get; init; }

    /// <summary>The amount, 0 to 99999.99.</summary>
    /// <example>175.00</example>
    public required decimal Amount { get; init; }
}

// Series/EditPayouts/
public sealed record EditPayoutsRequest
{
    public required string Id { get; init; }
    public required EditPayoutsInput Payouts { get; init; }
}

public sealed record EditPayoutsInput
{
    public required int Version { get; init; }
    public required IReadOnlyList<SeriesPayoutAmountInput> Amounts { get; init; }
}

// MakeStageOfficialInput (existing) and MakeFinaleOfficialInput gain:
    /// <summary>Amounts that differ from the prize fund. Needs Series.ManagePayouts. Leave out to pay the prize fund.</summary>
    public IReadOnlyList<SeriesPayoutAmountInput>? Amounts { get; init; }
```
`EditPayouts`: same folder shape and endpoint body as `EditPrizeFund`; `Put("{id}/payouts")`, `Policies(ManagePayouts)`, `WithName("EditPayouts")`. Command `EditPayoutsCommand { SeriesId, Version, IReadOnlyList<SeriesPayoutAmountDefinition> Amounts }`. Handler runs `series.SetPayoutAmounts(command.Amounts, command.Version)` through `RunWithoutFactsAsync` and, when changed, logs `LogPayoutsSaved` (already done by `RunCoreAsync`, so the handler adds no log of its own). Validator: Id; `Payouts` required (`EditPayoutsRequest.PayoutsRequired`); Version `>= 0`; `Amounts` not empty (`EditPayoutsRequest.AmountsRequired`), at most `MaxPosition`, no duplicate position, and the row rules of `EditPrizeFundRequestValidator` with `EditPayoutsRequest.*` codes. Summary: "Corrects saved payouts." 204, 400, 401, 403, 404, 409 (stale version, busy, a position with no payout), 422.

Mark official (both use cases):
- Command gains `IReadOnlyList<SeriesPayoutAmountDefinition> Amounts` (empty when the input has none) and `IReadOnlyCollection<string> CallerPermissions`. The endpoint fills it from `User.CallerPermissions`, as `CreateUserEndpoint` does.
- Handler, before it runs:
```csharp
if (command.Amounts.Count > 0
    && !command.CallerPermissions.Contains(Contracts.Security.Permissions.ManagePayouts.Value))
{
    return SeriesPayoutErrors.AmountsNotAllowed;
}
```
  Check the member that holds a `Permissions` value's claim string when you write this; `CallerPermissions` is a list of claim strings.
- `SeriesAdvancementResultSender` or the endpoint maps `ErrorType.Forbidden` to `Send.ForbiddenAsync`, as `EditSeriesEndpoint` does. Add `ProducesProblemDetails(422)` to `MakeStageOfficial`.
- `MakeStageOfficial` handler calls `series.MakeOfficial(command.StageId, command.Version, now, command.Amounts)`.
- Validators: when `Amounts` is present, the same row and duplicate rules. The row rules are the `ValidPayoutAmount` extension in `Features/Series/SeriesPayoutAmountRules.cs`; `EditPayouts` and `MakeFinaleOfficial` use it too.

---

#### `GetPrizeFund`

##### Contracts: `Series/GetPrizeFund/`
```csharp
/// <summary>A Series' prize fund and saved payouts.</summary>
public sealed record PrizeFundResponse
{
    /// <summary>Concurrency token for writes.</summary>
    public required int Version { get; init; }
    /// <summary>Rows to offer: the positions once computed, else the last Survivor advancing count, else 0.</summary>
    public required int ExpectedPositionCount { get; init; }
    /// <summary>The finalist count, or null with no Finale.</summary>
    public int? FinalistCount { get; init; }
    /// <summary>Positions with an amount or a payout, in order.</summary>
    public required IReadOnlyList<PrizeFundRowResponse> Positions { get; init; }
}

/// <summary>One prize fund row.</summary>
public sealed record PrizeFundRowResponse
{
    /// <summary>The position.</summary>
    public required int Position { get; init; }
    /// <summary>The prize amount, or null when not set.</summary>
    public decimal? Amount { get; init; }
    /// <summary>The saved payout, or null.</summary>
    public SavedPayoutResponse? Payout { get; init; }
}

/// <summary>A saved payout.</summary>
public sealed record SavedPayoutResponse
{
    /// <summary>The payee.</summary>
    public required string BowlerId { get; init; }
    /// <summary>The payee's name.</summary>
    public required string BowlerName { get; init; }
    /// <summary>The amount.</summary>
    public required decimal Amount { get; init; }
}
```

##### `Features/Series/GetPrizeFund/`
- `GetPrizeFundRequest`: `[BindFrom("id")] public required string SeriesId { get; set; }`.
- Validator: `RuleFor(r => r.SeriesId).IsUlid("Series ID", "GetPrizeFundRequest.SeriesId");`
- `GetPrizeFundQuery : IQuery<ErrorOr<PrizeFundDto>>` with `required SeriesId SeriesId`. Not cached.
- DTOs:
```csharp
internal sealed record PrizeFundDto(int Version, int ExpectedPositionCount, int? FinalistCount, IReadOnlyList<PrizeFundRowDto> Positions);
internal sealed record PrizeFundRowDto(int Position, decimal? Amount, SavedPayoutDto? Payout);
internal sealed record SavedPayoutDto(BowlerId BowlerId, string BowlerName, decimal Amount);
```
- Handler:
```csharp
internal sealed class GetPrizeFundQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<GetPrizeFundQuery, ErrorOr<PrizeFundDto>>
{
    public async Task<ErrorOr<PrizeFundDto>> HandleAsync(GetPrizeFundQuery query, CancellationToken cancellationToken)
    {
        var series = appDbContext.Series.AsNoTracking().Where(s => s.Id == query.SeriesId);

        // Version first: a write that lands after this makes the next save a 409.
        var header = await series
            .Select(s => new
            {
                s.Version,
                FinalistCount = s.Finale == null ? null : (int?)s.Finale.FinalistCount,
                PositionCount = s.Positions.Count,
                LastSurvivorCount = s.Stages.Where(stage => stage.Kind == StageKind.Survivor)
                    .OrderByDescending(stage => stage.Order)
                    .Select(stage => stage.AdvancingCount)
                    .FirstOrDefault(),
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (header is null)
        {
            return SeriesErrors.NotFound(query.SeriesId);
        }

        var amounts = await series.SelectMany(s => s.PrizeFund)
            .Select(a => new { a.Position, a.Amount })
            .ToDictionaryAsync(a => a.Position, a => a.Amount, cancellationToken);

        var payouts = await series.SelectMany(s => s.Payouts)
            .Select(p => new { p.Position, p.BowlerId, p.Bowler.Name, p.Amount })
            .ToDictionaryAsync(p => p.Position, cancellationToken);

        var rows = amounts.Keys.Union(payouts.Keys).Order()
            .Select(position => new PrizeFundRowDto(
                position,
                amounts.TryGetValue(position, out var amount) ? amount : null,
                payouts.TryGetValue(position, out var payout)
                    ? new SavedPayoutDto(payout.BowlerId, payout.Name.ToDisplayName(), payout.Amount)
                    : null))
            .ToList();

        return new PrizeFundDto(
            header.Version,
            SeriesPayoutRules.ExpectedPositionCount(header.PositionCount, header.LastSurvivorCount),
            header.FinalistCount,
            rows);
    }
}
```
Note: `amounts.TryGetValue(...) ? amount : null` needs a `(decimal?)` cast on `amount` if the compiler cannot infer the target type.
- Endpoint: copy `ListStageSquadsEndpoint`. `Get("{id}/prize-fund")`, `Policies(PermissionCatalog.ManagePayouts.PolicyName)`, `WithName("GetPrizeFund")`, `WithTags("Admin")`, `Produces<PrizeFundResponse>(200)`, problem details 400, 401, 403, 404. Any error sends `Send.NotFoundAsync`. Map field for field; `BowlerId.Value.ToString()`.
- Summary: "Gets a Series' prize fund and saved payouts." with a 200 example and 400, 401, 403, 404.

---

#### Admin and public reads

##### `SeriesAdvancementReader`
```csharp
internal sealed record AdvancementHeaderRow(int Version, DateOnly? BackfillAsOf, int? FinalistCount = null, DateTimeOffset? FinaleOfficialAt = null);

internal sealed record AdvancementPayoutRow(BowlerId BowlerId, decimal Amount);

internal sealed record AdvancementPrizeRow(int Position, decimal Amount);
```
- `AdvancementPositionRow`: give it a body with `public int ComputedPosition { get; init; }` and `public int? FinalePosition { get; init; }`.
- `SeriesAdvancementRows`: add `IReadOnlyList<AdvancementPayoutRow> Payouts, IReadOnlyList<AdvancementPrizeRow> PrizeFund` at the end.
- `ReadCoreAsync`: add a `readPrizes` delegate beside `readOverrides`. `ReadAsync` passes `ReadPrizesAsync`; `ReadPublicAsync` passes `NoPrizesAsync`, so the public path never loads the prize fund. Add both reads to the `new SeriesAdvancementRows(...)` inside the retry loop.
```csharp
    // ReadHeaderAsync projection
    .Select(series => new AdvancementHeaderRow(
        series.Version,
        series.BackfillAsOf,
        series.Finale == null ? null : (int?)series.Finale.FinalistCount,
        series.FinaleOfficialAt))

    // ReadPositionsAsync projection
    .Select(position => new AdvancementPositionRow(
        position.BowlerId, position.Bowler.Name, position.Position, position.Bowled, position.IsFinalist, null)
    {
        ComputedPosition = position.ComputedPosition,
        FinalePosition = position.FinalePosition,
    })

    private static async Task<IReadOnlyList<AdvancementPayoutRow>> ReadPayoutsAsync(
        AppDbContext appDbContext, SeriesId seriesId, CancellationToken cancellationToken)
        => await appDbContext.Series.AsNoTracking()
            .Where(series => series.Id == seriesId)
            .SelectMany(series => series.Payouts)
            .Select(payout => new AdvancementPayoutRow(payout.BowlerId, payout.Amount))
            .ToListAsync(cancellationToken);

    private static async Task<IReadOnlyList<AdvancementPrizeRow>> ReadPrizesAsync(
        AppDbContext appDbContext, SeriesId seriesId, CancellationToken cancellationToken)
        => await appDbContext.Series.AsNoTracking()
            .Where(series => series.Id == seriesId)
            .SelectMany(series => series.PrizeFund)
            .Select(row => new AdvancementPrizeRow(row.Position, row.Amount))
            .ToListAsync(cancellationToken);

    private static Task<IReadOnlyList<AdvancementPrizeRow>> NoPrizesAsync(
        AppDbContext appDbContext, SeriesId seriesId, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<AdvancementPrizeRow>>([]);
```

##### `GetSeriesAdvancement`
DTO changes:
```csharp
// in SeriesAdvancementDto's body
    public AdvancementFinaleDto? Finale { get; init; }

internal sealed record AdvancementFinaleDto(
    int FinalistCount, DateTimeOffset? OfficialAt, bool CanReplace, bool CanEnterOrder, bool CanMarkOfficial);

// SeriesPositionDto body
    public required int ComputedPosition { get; init; }
    public int? FinalePosition { get; init; }
    public required string SettledBy { get; init; }
    public decimal? PrizeAmount { get; init; }
    public decimal? PaidAmount { get; init; }
```
Handler, replacing the final `return`:
```csharp
        var finalistCount = rows.Header.FinalistCount;
        var prizes = rows.PrizeFund.ToDictionary(a => a.Position, a => a.Amount);
        var paid = rows.Payouts.ToDictionary(p => p.BowlerId, p => p.Amount); // one payout per bowler

        var positions = rows.Positions
            .OrderBy(p => p.Position)
            .ThenBy(p => p.BowlerId.Value)
            .Select(p => new SeriesPositionDto(p.BowlerId, p.BowlerName.ToDisplayName(), p.Position, p.Bowled, p.IsFinalist, p.TournamentPlace)
            {
                ComputedPosition = p.ComputedPosition,
                FinalePosition = p.FinalePosition,
                SettledBy = SeriesPayoutRules.SettledBy(p.Position, finalistCount).ToString(),
                PrizeAmount = prizes.TryGetValue(p.FinalePosition ?? p.Position, out var amount) ? amount : null,
                PaidAmount = paid.TryGetValue(p.BowlerId, out var paidAmount) ? paidAmount : null,
            })
            .ToList();

        AdvancementFinaleDto? finale = null;
        if (finalistCount is { } count)
        {
            var placement = rows.Stages.FirstOrDefault(s => s.Kind == StageKind.Placement);
            var placementOfficial = placement?.Status == StageStatus.Official;
            var finalists = rows.Positions.Where(p => p.IsFinalist == true).ToList();
            var officialAt = rows.Header.FinaleOfficialAt;

            finale = new AdvancementFinaleDto(
                count,
                officialAt,
                CanReplace: placementOfficial && officialAt is null && finalists.Count > 0 && finalists.Count < rows.Positions.Count,
                CanEnterOrder: placementOfficial && finalists.Count > 0,
                CanMarkOfficial: officialAt is null
                    && SeriesPayoutRules.MakeFinaleOfficialBlocker(
                        placementOfficial,
                        placement?.IsStale == true,
                        finalists.Count > 0 && finalists.TrueForAll(p => p.FinalePosition is not null)) is null);
        }

        return new SeriesAdvancementDto(rows.Header.Version, rows.Header.BackfillAsOf, targetField, stages, positions)
        {
            Finale = finale,
        };
```
(`decimal?` casts as noted above.) `CanMakeOfficial` on Stages does not change, so missing amounts leave the button showing.

Endpoint mapping, added:
```csharp
            Finale = dto.Finale is { } finale
                ? new AdvancementFinaleResponse
                {
                    FinalistCount = finale.FinalistCount,
                    OfficialAt = finale.OfficialAt,
                    CanReplace = finale.CanReplace,
                    CanEnterOrder = finale.CanEnterOrder,
                    CanMarkOfficial = finale.CanMarkOfficial,
                }
                : null,
            // in each SeriesPositionResponse
                ComputedPosition = p.ComputedPosition,
                FinalePosition = p.FinalePosition,
                SettledBy = p.SettledBy,
                PrizeAmount = p.PrizeAmount,
                PaidAmount = p.PaidAmount,
```
Contracts (`Series/GetSeriesAdvancement/`):
```csharp
/// <summary>The Finale's state.</summary>
public sealed record AdvancementFinaleResponse
{
    /// <summary>The configured finalist count.</summary>
    public required int FinalistCount { get; init; }
    /// <summary>When the Finale became Official.</summary>
    public DateTimeOffset? OfficialAt { get; init; }
    /// <summary>A finalist can be replaced.</summary>
    public required bool CanReplace { get; init; }
    /// <summary>The finishing order can be entered or changed.</summary>
    public required bool CanEnterOrder { get; init; }
    /// <summary>The Finale can be marked Official, subject to amounts being set.</summary>
    public required bool CanMarkOfficial { get; init; }
}

// SeriesAdvancementResponse
    /// <summary>The Finale's state, or null with no Finale.</summary>
    public AdvancementFinaleResponse? Finale { get; init; }

// SeriesPositionResponse
    /// <summary>The position the last compute gave.</summary>
    public required int ComputedPosition { get; init; }
    /// <summary>The entered Finale finishing position.</summary>
    public int? FinalePosition { get; init; }
    /// <summary>The step that pays this position: Placement or Finale.</summary>
    public required string SettledBy { get; init; }
    /// <summary>The prize amount for FinalePosition, else Position. Null when not set.</summary>
    public decimal? PrizeAmount { get; init; }
    /// <summary>The amount saved for this bowler.</summary>
    public decimal? PaidAmount { get; init; }
```
Summary: `Description` adds amounts and the Finale state; both it and the 403 line name `Series.ManageFinale`.

##### `GetSeriesAdvancers` (public masking)
DTOs:
```csharp
// SeriesAdvancersDto body
    public SeriesChampionDto? Champion { get; init; }

internal sealed record SeriesChampionDto(BowlerId BowlerId, string BowlerName);

// AdvancerDto body
    public decimal? Amount { get; init; }
```
Handler, replacing `return new SeriesAdvancersDto(stages);`:
```csharp
        var finaleOfficial = rows.Header.FinaleOfficialAt is not null;
        var placementOfficial = rows.Stages.Any(s => s.Kind == StageKind.Placement && s.Status == StageStatus.Official);

        var champion = placementOfficial
            ? rows.Positions.FirstOrDefault(p => SeriesPayoutRules.IsChampion(
                p.Position, p.FinalePosition, rows.Header.FinalistCount is not null, placementOfficial, finaleOfficial))
            : null;

        return new SeriesAdvancersDto(stages)
        {
            Champion = champion is null ? null : new SeriesChampionDto(champion.BowlerId, champion.BowlerName.ToDisplayName()),
        };
```
Replace the Placement part of `AdvancersOf` with `return PlacementAdvancers(rows);`:
```csharp
    // Until the Finale is Official, finalists carry no order, place or amount, and are listed by name so row order says nothing.
    private static List<AdvancerDto> PlacementAdvancers(SeriesAdvancementRows rows)
    {
        var finaleOfficial = rows.Header.FinaleOfficialAt is not null;
        var paid = rows.Payouts.ToDictionary(p => p.BowlerId, p => p.Amount);

        var hidden = rows.Positions
            .Where(p => SeriesPayoutRules.HidesFinalist(p.IsFinalist, finaleOfficial))
            .OrderBy(p => p.BowlerName.LastName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.BowlerName.FirstName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.BowlerId.Value)
            .Select(p => new AdvancerDto(p.BowlerId, p.BowlerName.ToDisplayName(), null, null, false, true, null)
            {
                IsFinalist = true,
            });

        var ranked = rows.Positions
            .Where(p => !SeriesPayoutRules.HidesFinalist(p.IsFinalist, finaleOfficial))
            .Select(p => (Row: p, Standing: finaleOfficial ? p.FinalePosition ?? p.Position : p.Position))
            .OrderBy(x => x.Standing)
            .ThenBy(x => x.Row.BowlerId.Value)
            .Select(x => new AdvancerDto(x.Row.BowlerId, x.Row.BowlerName.ToDisplayName(), x.Row.TournamentPlace, null, false, x.Row.IsFinalist == true, null)
            {
                Position = x.Standing,
                Bowled = x.Row.Bowled,
                IsFinalist = x.Row.IsFinalist,
                Amount = paid.TryGetValue(x.Row.BowlerId, out var amount) ? amount : null,
            });

        return [.. hidden.Concat(ranked)];
    }
```
Endpoint mapping: `Amount = a.Amount,` and
```csharp
            Champion = result.Value.Champion is { } champion
                ? new SeriesChampionResponse { BowlerId = champion.BowlerId.Value.ToString(), BowlerName = champion.BowlerName }
                : null,
```
Contracts (`Series/GetSeriesAdvancers/`):
```csharp
/// <summary>The Series Champion.</summary>
public sealed record SeriesChampionResponse
{
    /// <summary>The bowler id.</summary>
    public required string BowlerId { get; init; }
    /// <summary>The bowler name.</summary>
    public required string BowlerName { get; init; }
}

// SeriesAdvancersResponse
    /// <summary>The Series Champion, or null until decided.</summary>
    public SeriesChampionResponse? Champion { get; init; }

// AdvancerResponse
    /// <summary>The saved payout. Null when none is saved or the finalist is still hidden.</summary>
    public decimal? Amount { get; init; }
```
Update the XML docs on `Position`, `Place` and `Bowled` (null for a finalist until the Finale is Official), and the query comment (payout writes also clear it).

##### Other summary text
- `MakeStageOfficialSummary`: the Placement tournament saves payouts below the finalist cut (all with no Finale); 409 adds missing amounts.
- `RecomputeSeriesAdvancementSummary`: a confirmed reset of the Official Placement tournament clears payouts, replacements and the Finale order; the 409 says what.

---

#### Refit (`ISeriesApi`)
```csharp
    /// <summary>Gets the prize fund and saved payouts. Requires Series.ManagePayouts.</summary>
    [Get("/series/{seriesId}/prize-fund")]
    Task<IApiResponse<PrizeFundResponse>> GetPrizeFundAsync(string seriesId, CancellationToken cancellationToken = default);

    /// <summary>Replaces the prize fund. Requires Series.ManagePayouts.</summary>
    [Put("/series/{seriesId}/prize-fund")]
    Task<IApiResponse> EditPrizeFundAsync(string seriesId, EditPrizeFundRequest request, CancellationToken cancellationToken = default);

    /// <summary>Corrects saved payouts. Requires Series.ManagePayouts.</summary>
    [Put("/series/{seriesId}/payouts")]
    Task<IApiResponse> EditPayoutsAsync(string seriesId, EditPayoutsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Swaps a finalist with a bowler below the cut. Requires Series.ManageFinale.</summary>
    [Post("/series/{seriesId}/finale/replacements")]
    Task<IApiResponse> ReplaceFinalistAsync(string seriesId, ReplaceFinalistRequest request, CancellationToken cancellationToken = default);

    /// <summary>Saves the Finale finishing order. Requires Series.ManageFinale.</summary>
    [Put("/series/{seriesId}/finale/finishing-order")]
    Task<IApiResponse> SetFinaleOrderAsync(string seriesId, SetFinaleOrderRequest request, CancellationToken cancellationToken = default);

    /// <summary>Marks the Finale Official and saves finalist payouts. Requires Series.MakeStageOfficial.</summary>
    [Put("/series/{seriesId}/finale/official")]
    Task<IApiResponse> MakeFinaleOfficialAsync(string seriesId, MakeFinaleOfficialRequest request, CancellationToken cancellationToken = default);
```
Add the six `using` lines. Also update comments: `GetSeriesAdvancementAsync` (add `Series.ManageFinale`), `GetSeriesAdvancersAsync` (amounts, champion), `MakeStageOfficialAsync`.

#### Authorization

`Contracts/Security/Permission.cs`, after `MakeStageOfficial`. **These must sit above `SeriesAdvancementViewPermissions`**: static fields initialize in file order, and a later field would put null in the list.
```csharp
    /// <summary>
    /// Permission to set a Series' prize fund, override and correct payouts, and view saved payouts. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions ManagePayouts = new("Series.ManagePayouts", "Manage Series Payouts");

    /// <summary>
    /// Permission to replace a finalist and enter the Finale order. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ManageFinale = new("Series.ManageFinale", "Manage Series Finale");

    /// <summary>
    /// Permissions that let a caller read a Series' advancement: the editors, those who mark Stages Official
    /// and those who run the Finale.
    /// </summary>
    public static readonly IReadOnlyCollection<Permissions> SeriesAdvancementViewPermissions =
    [
        EditSeries,
        MakeStageOfficial,
        ManageFinale
    ];
```
`SecurityRoleSeeder`:
```csharp
// Webmaster and Manager, after Permissions.MakeStageOfficial
            Permissions.ManagePayouts,
            Permissions.ManageFinale,

// Tournament Director, after Permissions.MakeStageOfficial
            Permissions.ManageFinale
```
Admin gets both from `Permissions.List`. `PolicyExtensions` needs no edit.

### Tests

(U) unit, (I) integration. Series tests are under `tests/Neba.Api.Tests/Features/Series/`.

1. **Permissions (U):** `PermissionsTests` (view permissions go from 2 to 3), `PolicyExtensionsTests` (`ManageFinale` views advancement, `ManagePayouts` alone does not), `SecurityRoleSeederTests` (role lists; strict mocks).
2. **Schema (I and U):** new `AddSeriesPayoutsMigrationTests` (backfill), `SeriesPrizeConfigurationTests`, `SeriesPayoutConfigurationTests`; edit `SeriesPositionConfigurationTests`, `SeriesConfigurationTests`, `SeriesPositionTests`; the `BowlerForeignKeyInventoryTests` snapshot gains `series_payouts.bowler_id`.
3. **Audit (I):** `EfAuditIntegrationTests` insert, update with old value, and delete for amounts, payouts and positions. That file builds its own include list, so also pin the real `AuditingConfiguration`.
4. **Prize Fund domain (U):** new `SeriesPrizeFundTests` (a prize edit or removal leaves saved payouts alone).
4a. **Payout amounts (U):** new `SeriesPayoutAmountTests`: correct, no-op retry before the version check, unpaid position, override at each mark, override for a position the step does not pay, repeat mark with the same and with different amounts, tie split.
5. **Placement pays (U):** edit `SeriesMakeOfficialTests`; new `SeriesPlacementPayoutTests`.
6. **Finale domain (U):** new `SeriesFinalistReplacementTests`, `SeriesFinaleOrderTests`, `SeriesMakeFinaleOfficialTests` (include a field smaller than the finalist count, and zero amounts).
7. **Recompute (U):** `SeriesStateMachineTests`, `SeriesVersionTests`: clearing in both branches, jobs never clear, a replacement alone does not make Placement Stale.
8. **Use cases:** handler (I), endpoint, validator and summary (U) tests for the six new use cases, plus the 403 for override amounts without `ManagePayouts` on both Mark official use cases; both caches evicted; a failed eviction still succeeds.
9. **MakeStageOfficial (I):** mark and payouts save together or not at all.
10. **HTTP wiring (I):** new `SeriesPayoutEndpointsTests` (401, 403 by role, 204, 404, 400, 409, 422); edit `SeriesAdvancementBusyEndpointTests`, `SeriesConcurrencyTests`, `SeriesApiHost`.
11. **Admin read:** `GetSeriesAdvancement` handler, endpoint, summary, reader and read-endpoint tests.
12. **Public read:** `GetSeriesAdvancers` tests for every row of the public view table; seed names whose name order differs from finish order.
13. **Season stats (I):** `GetSeasonStatsQueryHandlerTests`; season stats endpoint snapshots should not change.
14. **Delete (I):** consider pinning in `DeleteSeriesCommandHandlerTests` that a Series with payouts is refused.

#### Factories (`tests/Neba.TestFactory/Series`, namespace `Neba.TestFactory.Series`)

One file per type, `{Type}Factory.cs`. Each has `Create(...)` with nullable parameters, `internal static` `Bogus(int count, Faker faker)` and `public static Bogus(int count, int? seed = null)`. Domain, command, input and request factories return `IReadOnlyCollection<T>`; DTO and response factories return `IReadOnlyList<T>`. Command and DTO factories are `internal`, the rest `public`. "new id" is `Ulid.NewUlid().ToString()` or `X.New()`; Bogus uses `Ulid.BogusString(faker)` and passes the shared faker to child factories.

Domain (defaults: position 1, amount 500.00m):

| Factory | `Create` parameters |
|---|---|
| `SeriesPrizeFactory` | `int? position, decimal? amount` |
| `SeriesPayoutFactory` | `int? position, BowlerId? bowlerId, decimal? amount` |
| `SeriesPrizeDefinitionFactory` | `int? position, decimal? amount` |

The first two call the internal `Create` and throw on error, as `SeriesPositionFactory` does. Bogus: positions 1..count (count at most 200), `faker.Finance.Amount(0, 2000, 2)`, a new bowler per payout. A payout persists only through the Series and needs a stored bowler.

Writes (version default 3, confirm flag false):

| Factory | `Create` parameters |
|---|---|
| `EditPrizeFundCommandFactory` | `SeriesId? seriesId, int? version, IReadOnlyList<SeriesPrizeDefinition>? amounts` (one definition) |
| `EditPayoutsCommandFactory` | `SeriesId? seriesId, int? version, IReadOnlyList<SeriesPayoutAmountDefinition>? amounts` (one) |
| `SeriesPayoutAmountDefinitionFactory`, `SeriesPayoutAmountInputFactory` | `int? position, decimal? amount` |
| `EditPayoutsInputFactory`, `EditPayoutsRequestFactory` | `int? version, IReadOnlyList<SeriesPayoutAmountInput>? amounts`; request `string? id, payouts` |
| `ReplaceFinalistCommandFactory` | `SeriesId? seriesId, int? version, BowlerId? outgoingBowlerId, BowlerId? incomingBowlerId` |
| `SetFinaleOrderCommandFactory` | `SeriesId? seriesId, int? version, IReadOnlyList<BowlerId>? bowlerIds, bool? confirmChangeOfficial` (`SeriesFinaleDefinitionFactory.ValidFinalistCount` ids) |
| `MakeFinaleOfficialCommandFactory` | `SeriesId? seriesId, int? version, IReadOnlyList<SeriesPayoutAmountDefinition>? amounts` (empty), `IReadOnlyCollection<string>? callerPermissions` (empty). The existing `MakeStageOfficialCommandFactory` gains the same two |
| `SeriesPrizeInputFactory` | `int? position, decimal? amount` |
| `EditPrizeFundInputFactory` | `int? version, IReadOnlyList<SeriesPrizeInput>? amounts` |
| `ReplaceFinalistInputFactory` | `int? version, string? outgoingBowlerId, string? incomingBowlerId` (two different ids) |
| `SetFinaleOrderInputFactory` | `int? version, IReadOnlyList<string>? bowlerIds, bool? confirmChangeOfficial` (4 ids) |
| `MakeFinaleOfficialInputFactory` | `int? version, IReadOnlyList<SeriesPayoutAmountInput>? amounts` (null). `MakeStageOfficialInputFactory` the same |
| `{UseCase}RequestFactory` (four) | `string? id`, then the input (`prizeFund`, `replacement`, `finishingOrder`, `official`); defaults are a new id and the input factory's `Create()` |

Reads (version 1, amount 500.00m, position 1, expected position count 8, bowler name "Dave Smith", response bowler id `01JBQ5Y7K3M9N2P4R6T8V0W4A1`):

| Factory | `Create` parameters |
|---|---|
| `SavedPayout{Dto,Response}Factory` | `bowlerId, bowlerName, amount` |
| `PrizeFundRow{Dto,Response}Factory` | `int? position, decimal? amount, payout, bool omitAmount = false` (amount 500.00m unless omitted) |
| `PrizeFund{Dto,Response}Factory` | `int? version, int? expectedPositionCount, int? finalistCount, positions` (DTO default empty, response one row) |
| `AdvancementFinale{Dto,Response}Factory` | `int? finalistCount (4), DateTimeOffset? officialAt, bool? canReplace, bool? canEnterOrder, bool? canMarkOfficial` (flags false) |
| `SeriesChampion{Dto,Response}Factory` | `bowlerId, bowlerName` |

Row Bogus uses positions 1..count; a payout, when present, carries the row's amount.

Changed factories (parameters appended last):

- `SeriesPositionFactory`: `int? computedPosition` (defaults to position), `int? finalePosition`.
- `SeriesPositionDtoFactory`: `computedPosition`, `finalePosition`, `PayoutStep? settledBy` (default `Placement`, assigned with `.ToString()`), `prizeAmount`, `paidAmount`. `SeriesPositionResponseFactory`: the same with `string? settledBy` (default "Placement").
- `SeriesAdvancement{Dto,Response}Factory`: `finale`. `AdvancerResponseFactory`: `amount`. `SeriesAdvancersResponseFactory`: `champion`.
- Bogus: position Bogus sets `computedPosition = position`. Draw the new fields after the existing draws, and `finalePosition` only when `isFinalist` is true.

```csharp
// SeriesPositionFactory.Create: build as computed, then move.
var place = position ?? ValidPosition;
var computed = computedPosition ?? place;
var result = SeriesPosition.Create(bowlerId ?? BowlerId.New(), computed, bowled, isFinalist);
// throw on result.IsError, as today
if (place != computed)
{
    // throw if place <= 0, or isFinalist is null (no Finale means no replacement)
    result.Value.TakePlace(place, isFinalist.Value);
}
if (finalePosition is not null)
{
    // throw unless finalePosition > 0 and isFinalist == true (ck_series_positions_finale_position)
    result.Value.SetFinalePosition(finalePosition);
}
```

#### `SeriesOfficialExtensions.MakeReadyStagesOfficial`

```csharp
var official = new List<SeriesStageId>();
var payoutsSaved = 0;
var changedStandings = false;
foreach (var stage in series.Stages.OrderBy(s => s.Order))
{
    if (stage.Status == StageStatus.Official) continue;
    if (series.MakeOfficialBlocker(stage) is not null) break;   // before touching amounts
    if (stage.Kind == StageKind.Placement) SetMissingPlacementAmounts(series);
    var result = series.MakeOfficial(stage.Id, series.Version, now);
    if (result.IsError) throw new InvalidOperationException(result.FirstError.Description); // no silent stop
    official.Add(stage.Id);
    payoutsSaved += result.Value.PayoutsSavedCount;
    changedStandings |= result.Value.PayoutsOrStandingsChanged;
}
// return as today, adding PayoutsSavedCount and PayoutsOrStandingsChanged (the run uses them to evict and log)

private static void SetMissingPlacementAmounts(SeriesAggregate series)
{
    var missing = series.Positions
        .Where(p => SeriesPayoutRules.SettledBy(p.Position, series.Finale?.FinalistCount) == PayoutStep.Placement
            && series.PrizeFund.All(a => a.Position != p.Position))
        .Select(p => SeriesPrizeDefinitionFactory.Create(p.Position))
        .ToList();
    if (missing.Count == 0) return;
    // SetPrizeFund replaces the whole grid, so send existing rows too
    var rows = series.PrizeFund
        .Select(a => SeriesPrizeDefinitionFactory.Create(a.Position, a.Amount))
        .Concat(missing).ToList();
    var set = series.SetPrizeFund(rows, series.Version);
    if (set.IsError) throw new InvalidOperationException(set.FirstError.Description);
}
```

This bumps `Version` once more when amounts were missing. Tests of the refusal call `MakeOfficial` directly. `SeriesFactory.CreateWithAdvancement(official: true)` also gets amounts when it has a Placement Stage. Also edit the seed helpers `SeriesAdvancementTestData.cs` and `AdvancementReadSeed.cs`. `MakeReadyStagesOfficial` users: `AdvancementHarness`, `AdvancementJobSupport`, `AdvancementWriteContext`, `SeriesAdvancementTests`, `Series2025ReplayTests`, `SeriesAdvancementWriteEndpointsTests`, `BackfillOnSeasonStatsGeneratedTests`. Check that none relies on it stopping quietly.

Two Verify snapshots change (`GetSeriesAdvancement` and `GetSeriesAdvancers` endpoint tests).

E2E mock (`tests/e2e/mock-api/mock-api-server.ts`): position fields and the Finale block on the advancement response; `amount`, `champion` and finalist masking on the advancers response. New routes wait for Phase 2. Run `SeriesAdvancement.spec.ts` and `Series.spec.ts`.

### Docs

- `docs/ubiquitous-language.md`: add Prize Fund (distinct from a tournament's prize fund), Series Prize, payout override (ties split money only), Finale Finishing Order, Finalist Replacement, Computed Position; update Series Payout, Series Champion, Series Position, Finale, Placement Round, Stage Status, Recompute, Version, tournament winnings and the "phase 3" notes.
- `docs/policies/README.md`: rows for the two permissions; update `CanViewSeriesAdvancement`, `Series.MakeStageOfficial`, `Series.EditSeries`, and the "later phase" line under `CanUploadSeriesLogo`. Also `docs/architecture/permission-based-security.md`.
- Help: new `docs/help/series-payouts.md`; update `series-advancement.md`.

### Phase 1 notes

- The Phase 1 contract changes touch the public Series page: `SeriesStageResultsTable.razor` would show a hidden finalist's "Bowled" as "No" and an empty position. The page change must land with or before the masking.
- Release check: no Placement Round is Official in production. One that is cannot be paid without a Recompute.
- Not verified, database: `dotnet ef` and the generated migration; EF behaviour by test (`ClientCascade` orphan delete, insert detection for the composite-key children, moving `BowlerId` on a payout); that the winnings `SelectMany` translates; Audit.NET output for composite keys; legacy bowler delete and sync paths against the new restrict key; Website tests that build changed responses with `new`.
- Not verified, API:
  - Nothing was compiled. Watch for conditional `decimal?` typing, analyzer warnings (CA1031 pragma, CA1305 on interpolated ints, member order) and the `Validator` rule chains.
  - EF translation of `s.Positions.Count`, the `Finale == null ? ...` projections and object-initializer projection on a positional record.
  - `RemoveByTagAsync` failure behaviour in FusionCache; I did not consult its docs.
  - FastEndpoints binding of the `{id}` route into the new `Id` request properties; I followed the existing command contracts and did not open every one.
  - Existing tests that build `SeriesAdvancementRows`, call `ToDraft`, or pin summary text; `SeriesPosition` factory construction.
  - Website code that builds the changed responses.
  - I did not run `FeatureBoundaryTests`. The new code stays inside `Features/Series` plus domain types, so I expect no violation.

## Phase 2: UI

Code draft. Never compiled, run or viewed in a browser. All code is in `src/Neba.Website.Server/`; no new `.razor.js`. Uses the Phase 1 Refit methods as drafted. The mockups are the source of truth for looks and behavior.

### Decisions taken in this phase (2026-11-27)

- **Finale order entry:** one native select per finishing place, nothing pre-filled the first time. Picking a used bowler moves them.
- **The public page shows the total paid out** as well as each amount. While only the Placement Round is Official, label it as the total so far. The UI sums the amounts it receives.
- **Where the standings sit:** the public page has its own Final standings section above the tournament cards. The admin page shows them inside the Placement card once it is Official (before that, the position table with its Amount column).
- Defaults taken (correct any of these): the order input is a modal with `DirtyFormGuard` on the Series page while it has changes; the admin page also calls `GetSeriesAdvancersAsync` for the Champion; the admin Finale panel sits above the season rail once the Placement Round is Official (the admin standings are inside the Placement card); money shows no cents when whole, else two decimals.

- **Cancel on a changed pop-up asks "Discard changes?"** (Mark official amounts, Edit payouts, Replace, finishing order), as `StageOverrideModal` does. *Supersedes* the mockup, which closes at once.
- **Prize Fund save clash:** keep what was typed, show the API text and "Reload prize fund". A second Save does not overwrite.
- **Wording kept from today's page:** the Finale heading caption ("Top 4 of the Placement Round") and the Recompute title, sentence and "Recompute from here" button.

### Ship order

`SeriesStageResultsTable.razor` goes first, before or with the API masking: a finalist with a null `Position` shows "In the Finale"; null `Place` and null `Bowled` show a dash, never "No". Safe against the current API.

### API use and authorization

| Action | Call | Shown when |
|---|---|---|
| Prize Fund page | `GetSeriesAsync`, `GetPrizeFundAsync`, `EditPrizeFundAsync` | `Series.ManagePayouts` |
| "Prize fund" header link | none | `Series.ManagePayouts` |
| Edit payouts | `EditPayoutsAsync` | `Series.ManagePayouts` and a saved payout exists |
| Change amounts in a Mark official pop-up | `Amounts` on the mark request | `Series.ManagePayouts` |
| Replace | `ReplaceFinalistAsync` | `Series.ManageFinale` and `Finale.CanReplace` |
| Enter or change order | `SetFinaleOrderAsync` | `Series.ManageFinale` and `Finale.CanEnterOrder` |
| Mark Finale official | `MakeFinaleOfficialAsync` | `Series.MakeStageOfficial` and `Finale.CanMarkOfficial` |
| Mark Placement official, Recompute | existing | existing permissions |

Everyone with the admin view sees amounts and the Finale panel read-only. Writes send `_version`, go through `SettleWriteAsync`, respect `_isWriting`, then reload advancement and advancers.

### Code draft

##### 1. `Series/SeriesStageResultsTable.razor` (hidden finalists; ships first)
In the last (Placement) branch replace the Position and Bowled cells. The Place cell already shows a dash for null.
```razor
<td class="series-results__num">
    @if (row.Position is null && row.IsFinalist == true)
    {
        <span class="series-results__in-finale">@SeriesDisplay.InTheFinale</span>
    }
    else
    {
        @SeriesDisplay.OrdinalPlace(row.Position)
    }
</td>
<td>@row.BowlerName</td>
<td class="series-results__num">@SeriesDisplay.OrdinalPlace(row.Place)</td>
<td>@SeriesDisplay.YesNo(row.Bowled)</td>
```
`Series/SeriesStageResultsTable.razor.css`, add:
```css
.series-results__in-finale { color: var(--neba-blue-600); font-weight: 600; white-space: nowrap; }
.dark .series-results__in-finale { color: var(--neba-blue-300); }
```
`Series/SeriesDisplay.cs`, same commit:
```csharp
public const string InTheFinale = "In the Finale";

public static string YesNo(bool? value) => value switch { true => "Yes", false => "No", _ => "—" };
```

##### `Components/ConfirmActionModal.razor`
```razor
<ChildContent>
    <p>@Message</p>
    @ChildContent
</ChildContent>
<FooterContent>
    <div class="flex justify-end gap-2">
        <button type="button" class="neba-btn neba-btn-secondary confirm-action-modal-cancel" @onclick="OnCancel" disabled="@IsBusy">@CancelLabel</button>
        <button type="button" class="neba-btn @ConfirmButtonClass confirm-action-modal-confirm" @onclick="OnConfirm" disabled="@(IsBusy || ConfirmDisabled)">
            @(IsBusy ? BusyLabel : ConfirmLabel)
        </button>
    </div>
</FooterContent>
```
```csharp
[Parameter]
public RenderFragment? ChildContent { get; set; }

[Parameter]
public bool ConfirmDisabled { get; set; }

[Parameter]
public string ConfirmButtonClass { get; set; } = "neba-btn-danger";
```

##### `Series/SeriesAdvancementViewModel.cs`
```csharp
internal readonly record struct AdvancementAccess(
    bool CanView, bool CanEdit, bool CanManage, bool CanMakeOfficial, bool CanManageFinale = false, bool CanManagePayouts = false);

// in SeriesAdvancementViewModel
public AdvancementFinaleViewModel? Finale { get; init; }

public StageAdvancementViewModel? PlacementStage => Stages.FirstOrDefault(s => s.Kind == StageKinds.Placement);

public bool IsPlacementOfficial => PlacementStage?.Status == StageStatuses.Official;

public bool IsFinaleOfficial => Finale?.OfficialAt is not null;

/// <summary>Finalists: by finishing place once entered, else by seed.</summary>
public IReadOnlyList<PositionViewModel> Finalists
    => [.. Positions.Where(p => p.IsFinalist == true).OrderBy(p => p.PayPosition)];

public IReadOnlyList<PositionViewModel> NonFinalists
    => [.. Positions.Where(p => p.IsFinalist == false).OrderBy(p => p.Position)];

public IReadOnlyList<PositionViewModel> Paid
    => [.. Positions.Where(p => p.PaidAmount is not null).OrderBy(p => p.PayPosition)];

/// <summary>Standings for the Official Placement card. Finalists have no place or amount until the Finale is Official.</summary>
public IReadOnlyList<SeriesStandingViewModel> Standings()
    => [.. Positions
        .Select(p =>
        {
            var hidden = p.IsFinalist == true && !IsFinaleOfficial;
            int? standing = null;
            if (!hidden)
            {
                standing = IsFinaleOfficial ? p.PayPosition : p.Position;
            }

            return (Seed: p.Position, Row: new SeriesStandingViewModel(
                p.BowlerId, p.BowlerName, standing, hidden ? null : p.PaidAmount, p.TournamentPlace, p.Bowled, p.IsFinalist == true));
        })
        .OrderBy(x => x.Row.Position ?? x.Seed)
        .Select(x => x.Row)];

// replaces PositionViewModel
public sealed record PositionViewModel(
    string BowlerId, string BowlerName, int Position, bool Bowled, bool? IsFinalist, int? TournamentPlace = null,
    int? ComputedPosition = null, int? FinalePosition = null, string SettledBy = PayoutSteps.Placement,
    decimal? PrizeAmount = null, decimal? PaidAmount = null)
{
    /// <summary>The position the prize and any saved payout belong to.</summary>
    public int PayPosition => FinalePosition ?? Position;

    /// <summary>A replacement moved this bowler.</summary>
    public bool IsReplaced => ComputedPosition is { } computed && computed != Position;
}

public sealed record AdvancementFinaleViewModel(
    int FinalistCount, DateTimeOffset? OfficialAt, bool CanReplace, bool CanEnterOrder, bool CanMarkOfficial);

/// <summary>The values of SeriesPositionResponse.SettledBy.</summary>
public static class PayoutSteps
{
    public const string Placement = "Placement";
    public const string Finale = "Finale";
}
```

##### `Series/SeriesStandingViewModel.cs` (new)
```csharp
namespace Neba.Website.Server.Series;

/// <summary>One standings row. A null Position is a finalist still "In the Finale".</summary>
public sealed record SeriesStandingViewModel(
    string BowlerId, string BowlerName, int? Position, decimal? Amount, int? TournamentPlace, bool? Bowled, bool IsFinalist);

internal sealed record SeriesStandingsGroup(
    string Key, string Title, string Note, string Sum, IReadOnlyList<SeriesStandingViewModel> Rows)
{
    public const string AllKey = "all";
    public const string FinaleKey = "fin";
    public const string BelowKey = "below";
}
```

##### `Series/SeriesAdvancersViewModel.cs`
Append `decimal? Amount = null` as the last parameter of `AdvancerViewModel`, and add:
```csharp
public sealed record SeriesChampionViewModel(string BowlerId, string BowlerName);

public sealed record SeriesAdvancersViewModel(IReadOnlyList<StageAdvancersViewModel> Stages, SeriesChampionViewModel? Champion)
{
    /// <summary>The Placement Round's standings; empty until it is Official.</summary>
    public IReadOnlyList<SeriesStandingViewModel> Standings
        => [.. Stages.Where(s => s.Kind == StageKinds.Placement)
            .SelectMany(s => s.Advancers)
            .Select(a => new SeriesStandingViewModel(
                a.BowlerId, a.BowlerName, a.Position, a.Amount, a.Place, a.Bowled, a.IsFinalist == true))];
}
```

##### `Series/SeriesDetailViewModel.cs`
```csharp
/// <summary>The season's start year, for "2025 Series Champion".</summary>
public int SeasonYear { get; init; }
```

##### `Series/SeriesMappingExtensions.cs`
In `SeriesDetailResponse.ToViewModel` add `SeasonYear = response.SeasonStartDate.Year,`. In the advancement mapping, replace `Positions = ...` with:
```csharp
Positions = [.. response.Positions.OrderBy(p => p.Position)
    .Select(p => new PositionViewModel(
        p.BowlerId, p.BowlerName, p.Position, p.Bowled, p.IsFinalist, p.TournamentPlace,
        p.ComputedPosition, p.FinalePosition, p.SettledBy, p.PrizeAmount, p.PaidAmount))],
Finale = response.Finale is { } finale
    ? new AdvancementFinaleViewModel(
        finale.FinalistCount, finale.OfficialAt, finale.CanReplace, finale.CanEnterOrder, finale.CanMarkOfficial)
    : null,
```
Replace the advancers extension:
```csharp
extension(SeriesAdvancersResponse response)
{
    public SeriesAdvancersViewModel ToViewModel()
        => new(
            [.. response.Stages.OrderBy(s => s.Order).Select(s => new StageAdvancersViewModel(
                s.StageId, s.Order, s.Kind,
                [.. s.Advancers.Select(a => new AdvancerViewModel(a.BowlerId, a.BowlerName, a.Place, a.BlockTotal, a.IsBackfill, a.Advanced, a.AlreadyAdvancedFromOrder,
                    a.BackfillPoints, a.Position, a.Bowled, a.IsFinalist, a.Amount))]))],
            response.Champion is { } champion ? new SeriesChampionViewModel(champion.BowlerId, champion.BowlerName) : null);
}
```

##### `Series/SeriesDisplay.cs`
Change the `StatusPillClass` summary (a Placement Stage can be Official). Replace `PlacementSummary` and add the rest:
```csharp
public const string NotSet = "Not set";

public static SummaryLine PlacementSummary(int ranked, bool hasFinalists, bool finaleOfficial = false)
{
    var detail = " These positions are final.";
    if (hasFinalists)
    {
        detail = finaleOfficial ? string.Empty : " Finalist positions are provisional until the Finale is recorded.";
    }

    return new(Bowler.ToQuantity(ranked, formatProvider: DisplayCulture.English) + " ranked.", detail);
}

/// <summary>"$5,000", or "$175.50" when there are cents.</summary>
public static string Money(decimal amount)
    => amount.ToString(amount == decimal.Truncate(amount) ? "C0" : "C2", Culture);

public static string AdminMoney(decimal? amount) => amount is { } value ? Money(value) : NotSet;

public static string PublicMoney(decimal? amount) => amount is { } value ? Money(value) : "—";

public static string TotalLabel(bool decided) => decided ? "Total paid" : "Total paid so far";

public static string TotalPaid(IEnumerable<SeriesStandingViewModel> rows) => Money(rows.Sum(r => r.Amount ?? 0));

public static string BowlerCountTotal(int count) => "Total, " + Bowler.ToQuantity(count, formatProvider: DisplayCulture.English);

public static string Ordinals(IEnumerable<int> positions) => string.Join(", ", positions.Select(p => p.ToOrdinal()));

public static string DefaultStandingsGroup(IReadOnlyList<SeriesStandingViewModel> rows)
{
    if (!rows.Any(r => r.IsFinalist))
    {
        return SeriesStandingsGroup.AllKey;
    }

    return rows.Where(r => r.IsFinalist).All(r => r.Position is not null)
        ? SeriesStandingsGroup.FinaleKey
        : SeriesStandingsGroup.BelowKey;
}

public static IReadOnlyList<SeriesStandingsGroup> StandingsGroups(IReadOnlyList<SeriesStandingViewModel> rows, bool listedByLastName)
{
    var finalists = rows.Where(r => r.IsFinalist).ToList();
    var rest = rows.Where(r => !r.IsFinalist).ToList();
    if (finalists.Count == 0)
    {
        return [Group(SeriesStandingsGroup.AllKey, "All positions", rows)];
    }

    var decided = finalists.TrueForAll(r => r.Position is not null);
    List<SeriesStandingsGroup> groups =
    [
        decided
            ? Group(SeriesStandingsGroup.FinaleKey, "Finale", finalists)
            : new(SeriesStandingsGroup.FinaleKey, InTheFinale,
                Bowler.ToQuantity(finalists.Count, formatProvider: DisplayCulture.English) + (listedByLastName ? ", listed by last name" : string.Empty),
                "Not decided", finalists),
    ];

    if (rest.Count > 0)
    {
        groups.Add(Group(SeriesStandingsGroup.BelowKey, Range(rest), rest, rangeInNote: false));
    }

    return groups;
}

private static SeriesStandingsGroup Group(string key, string title, IReadOnlyList<SeriesStandingViewModel> rows, bool rangeInNote = true)
{
    var count = Bowler.ToQuantity(rows.Count, formatProvider: DisplayCulture.English);
    return new(key, title, rangeInNote ? Range(rows) + ", " + count : count, TotalPaid(rows), rows);
}

private static string Range(IReadOnlyList<SeriesStandingViewModel> rows)
{
    var first = rows.Min(r => r.Position) ?? 0;
    var last = rows.Max(r => r.Position) ?? 0;
    return first == last ? first.ToOrdinal() : first.ToOrdinal() + " to " + last.ToOrdinal();
}

// ---- Payout dialogs ----
public const string MarkPlacementTitle = "Mark the Placement round official?";
public const string MarkFinaleTitle = "Mark the Finale official?";
public const string FinalistReplacedMessage = "Finalist replaced.";
public const string OrderSavedMessage = "Finishing order saved.";
public const string PayoutsSavedMessage = "Payouts saved.";

public static string MarkPlacementMessage(string? championName, bool canChangeAmounts)
    => (championName is null
            ? "These payouts are saved and the standings go public. Finalists show as \"" + InTheFinale + "\"."
            : "These payouts are saved and the final standings go public. " + championName + " becomes the Series Champion.")
        + (canChangeAmounts ? " Change an amount to split a tie." : string.Empty);

public static string MarkFinaleMessage(string championName)
    => championName + " becomes the Series Champion. These payouts are saved and the final standings go public.";

public static string PlacementMarkedMessage(int count)
    => "Placement round marked official. " + "payout".ToQuantity(count, formatProvider: DisplayCulture.English) + " saved.";

public static string FinaleMarkedMessage(int count)
    => "Finale marked official. " + "payout".ToQuantity(count, formatProvider: DisplayCulture.English) + " saved.";

public static string PrizeDifference(decimal prizeTotal, decimal total)
    => "The prize fund has " + Money(prizeTotal) + " for these positions. This is "
        + Money(Math.Abs(total - prizeTotal)) + (total > prizeTotal ? " more." : " less.");

public static string ClearedPayouts(int count, decimal total)
    => "saved payout".ToQuantity(count, formatProvider: DisplayCulture.English) + ", " + Money(total) + " in all";
```

##### `Series/PayoutAmountsFormModel.cs` (new)
```csharp
using System.Globalization;

using Neba.Api.Contracts.Series;

namespace Neba.Website.Server.Series;

internal static class PayoutAmountText
{
    private const decimal Max = 99_999.99m;
    private const NumberStyles Styles = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign
        | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;

    public static string Format(decimal? amount) => amount?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>Null when the text is blank or a valid amount.</summary>
    public static string? Error(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (!decimal.TryParse(text, Styles, CultureInfo.InvariantCulture, out var value) || value < 0 || value > Max)
        {
            return "Enter 0 to 99,999.99.";
        }

        return decimal.Round(value, 2) == value ? null : "Use at most two decimals.";
    }

    public static decimal? Parse(string text)
        => !string.IsNullOrWhiteSpace(text) && Error(text) is null
            ? decimal.Parse(text, Styles, CultureInfo.InvariantCulture)
            : null;
}

/// <summary>One payout line. A null BaseAmount means no prize amount is set.</summary>
public sealed class PayoutAmountRowModel
{
    public required int Position { get; init; }
    public required string BowlerName { get; init; }
    public decimal? PrizeAmount { get; init; }
    public decimal? BaseAmount { get; init; }
    public string Text { get; set; } = string.Empty;

    public decimal? Amount => PayoutAmountText.Parse(Text);
    public bool IsInvalid => BaseAmount is not null && Amount is null;
    public bool IsChanged => BaseAmount is not null && Amount != BaseAmount;
}

public sealed class PayoutAmountsFormModel
{
    public required IReadOnlyList<PayoutAmountRowModel> Rows { get; init; }

    public IReadOnlyList<int> MissingPositions => [.. Rows.Where(r => r.BaseAmount is null).Select(r => r.Position)];
    public bool IsBlocked => Rows.Any(r => r.BaseAmount is null || r.IsInvalid);
    public bool HasInvalid => Rows.Any(r => r.IsInvalid);
    public bool IsChanged => Rows.Any(r => r.IsChanged);
    public decimal Total => Rows.Sum(r => r.Amount ?? 0);
    public decimal PrizeTotal => Rows.Sum(r => r.PrizeAmount ?? 0);

    /// <summary>Only the amounts that differ; null when none do.</summary>
    public IReadOnlyList<SeriesPayoutAmountInput>? ChangedAmounts()
    {
        List<SeriesPayoutAmountInput> changed =
            [.. Rows.Where(r => r.IsChanged && r.Amount is not null)
                .Select(r => new SeriesPayoutAmountInput { Position = r.Position, Amount = r.Amount!.Value })];
        return changed.Count == 0 ? null : changed;
    }

    /// <summary>Lines that start from the prize amount (Mark official).</summary>
    public static PayoutAmountsFormModel FromPrizes(IEnumerable<PositionViewModel> positions)
        => From(positions, p => p.PrizeAmount);

    /// <summary>Lines that start from the saved payout (Edit payouts and the "cleared" lists).</summary>
    public static PayoutAmountsFormModel FromPaid(IEnumerable<PositionViewModel> positions)
        => From(positions, p => p.PaidAmount);

    public static PayoutAmountsFormModel From(IEnumerable<PositionViewModel> positions, Func<PositionViewModel, decimal?> start)
        => new()
        {
            Rows = [.. positions.OrderBy(p => p.PayPosition).Select(p => new PayoutAmountRowModel
            {
                Position = p.PayPosition,
                BowlerName = p.BowlerName,
                PrizeAmount = p.PrizeAmount,
                BaseAmount = start(p),
                Text = PayoutAmountText.Format(start(p)),
            })],
        };
}
```

##### `Series/SeriesPayoutList.razor` (new)
`@oninput` only stores the text and refreshes totals; no key filtering.
```razor
<div class="payout-list__scroll">
    <table class="neba-table payout-list" aria-label="@Label">
        <thead>
            <tr><th scope="col">Position</th><th scope="col">Bowler</th><th scope="col" class="payout-list__amt">Amount</th></tr>
        </thead>
        <tbody>
            @foreach (var row in Model.Rows)
            {
                <tr @key="row.Position">
                    <td class="payout-list__num">@row.Position.ToOrdinal()</td>
                    <td>@row.BowlerName</td>
                    <td class="payout-list__amt">
                        @if (row.BaseAmount is null)
                        {
                            <span class="payout-list__unset">@SeriesDisplay.NotSet</span>
                        }
                        else if (Editable)
                        {
                            <input class="neba-input payout-list__input" inputmode="decimal" value="@row.Text"
                                   aria-label="@("Amount for " + row.Position.ToOrdinal() + ", " + row.BowlerName)"
                                   aria-required="true" aria-invalid="@(row.IsInvalid ? "true" : "false")"
                                   @oninput="@(e => HandleInputAsync(row, e))" />
                            @if (row.IsInvalid)
                            {
                                <span class="payout-list__error">@(PayoutAmountText.Error(row.Text) ?? "Enter an amount.")</span>
                            }
                            else if (row.IsChanged)
                            {
                                <span class="payout-list__was">@BaseLabel @SeriesDisplay.Money(row.BaseAmount.Value)</span>
                            }
                        }
                        else
                        {
                            @SeriesDisplay.AdminMoney(row.Amount)
                        }
                    </td>
                </tr>
            }
        </tbody>
    </table>
</div>
<div class="payout-list__sum">
    <span>@SeriesDisplay.BowlerCountTotal(Model.Rows.Count)</span>
    <span data-testid="payout-total">@SeriesDisplay.Money(Model.Total)</span>
</div>
@if (ShowDifference && !Model.HasInvalid && Model.Total != Model.PrizeTotal)
{
    <p class="payout-list__warn" role="status">@SeriesDisplay.PrizeDifference(Model.PrizeTotal, Model.Total)</p>
}

@code {
    [Parameter, EditorRequired]
    public PayoutAmountsFormModel Model { get; set; } = default!;

    [Parameter, EditorRequired]
    public string Label { get; set; } = string.Empty;

    [Parameter]
    public bool Editable { get; set; }

    [Parameter]
    public string BaseLabel { get; set; } = "Prize";

    [Parameter]
    public bool ShowDifference { get; set; }

    [Parameter]
    public EventCallback OnChanged { get; set; }

    private Task HandleInputAsync(PayoutAmountRowModel row, ChangeEventArgs e)
    {
        row.Text = e.Value?.ToString() ?? string.Empty;
        return OnChanged.InvokeAsync();
    }
}
```
`Series/SeriesPayoutList.razor.css`
```css
.payout-list__scroll { max-height: 16.25rem; overflow: auto; border: 1px solid var(--neba-border); border-radius: var(--neba-radius-lg); }
.payout-list { font-size: 0.875rem; }
.payout-list thead th { position: sticky; top: 0; background: var(--neba-surface-high); color: var(--neba-text-muted); font-size: 0.8125rem; }
.payout-list__num { font-variant-numeric: tabular-nums; white-space: nowrap; }
.payout-list__amt { text-align: right; font-weight: 600; font-variant-numeric: tabular-nums; }
.payout-list thead th.payout-list__amt { text-align: right; }
.payout-list__input { width: 6.5rem; text-align: right; }
.payout-list__input[aria-invalid="true"] { border-color: var(--neba-accent-red); }
.payout-list__was { display: block; font-size: 0.78125rem; font-weight: 400; color: var(--neba-text-muted); }
.payout-list__error { display: block; font-size: 0.8125rem; font-weight: 400; color: var(--neba-accent-red); }
.payout-list__sum { display: flex; justify-content: space-between; padding: 0.625rem 0.75rem; font-weight: 600; font-variant-numeric: tabular-nums; }
.payout-list__unset { color: color-mix(in srgb, var(--neba-warning) 75%, black); font-weight: 600; }
.payout-list__warn { border-radius: var(--neba-radius); padding: 0.625rem 0.75rem; font-size: 0.875rem;
    background: color-mix(in srgb, var(--neba-warning) 12%, transparent); color: color-mix(in srgb, var(--neba-warning) 75%, black); }
.dark .payout-list__unset, .dark .payout-list__warn { color: color-mix(in srgb, var(--neba-warning) 55%, white); }
@media (max-width: 767px) {
    .payout-list__input { width: 5.25rem; }
    .payout-list th, .payout-list td { padding-left: 0.375rem; padding-right: 0.375rem; }
}
```

##### `Series/EditPayoutsModal.razor` (new)
```razor
@using ErrorOr
@using Neba.Api.Contracts.Series

<DirtyFormGuard IsDirty="@(Model?.IsChanged == true)" />

<ConfirmActionModal IsOpen="@_isDiscardOpen"
                    Title="Discard changes?"
                    Message="You have not saved this change. Closing now loses what you typed."
                    ConfirmLabel="Discard"
                    CancelLabel="Keep editing"
                    OnConfirm="ConfirmDiscardAsync"
                    OnCancel="@(() => _isDiscardOpen = false)" />

<NebaModal IsOpen="@(Model is not null)" OnClose="@HandleCloseAsync" Title="Edit payouts" MaxWidth="480px" CompactSize="true">
    <ChildContent>
        @if (Model is not null)
        {
            <p>Change what a bowler was paid, for example to split a tie. Positions and the prize fund stay as they are.</p>
            @if (_error is not null)
            {
                <NebaAlert Severity="NotifySeverity.Error" Title="Couldn't save the payouts" Message="@_error" />
            }
            <SeriesPayoutList Model="@Model" Label="Payout amounts" Editable="true" BaseLabel="Was" ShowDifference="true" />
        }
    </ChildContent>
    <FooterContent>
        <div class="flex justify-end gap-2">
            <button type="button" class="neba-btn neba-btn-secondary" disabled="@_isSubmitting" @onclick="HandleCloseAsync">Cancel</button>
            <button type="button" class="neba-btn neba-btn-primary" data-testid="edit-payouts-save" disabled="@(!CanSave)" @onclick="SaveAsync">
                @(_isSubmitting ? "Saving..." : "Save payouts")
            </button>
        </div>
    </FooterContent>
</NebaModal>

@code {
    /// <summary>Null while closed. The page builds a new one on each open.</summary>
    [Parameter]
    public PayoutAmountsFormModel? Model { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    [Parameter, EditorRequired]
    public Func<IReadOnlyList<SeriesPayoutAmountInput>, Task<ErrorOr<Success>>> OnSubmitRequestedAsync { get; set; } = default!;

    private bool _isSubmitting;
    private string? _error;
    private PayoutAmountsFormModel? _shown;

    private bool CanSave => !_isSubmitting && Model is { IsChanged: true, HasInvalid: false };

    protected override void OnParametersSet()
    {
        if (!ReferenceEquals(Model, _shown))
        {
            _shown = Model;
            _error = null;
            _isDiscardOpen = false;
        }
    }

    private bool _isDiscardOpen;

    private Task HandleCloseAsync()
    {
        if (_isSubmitting)
        {
            return Task.CompletedTask;
        }

        if (Model?.IsChanged == true)
        {
            _isDiscardOpen = true;
            return Task.CompletedTask;
        }

        return OnClose.InvokeAsync();
    }

    private Task ConfirmDiscardAsync()
    {
        _isDiscardOpen = false;
        return OnClose.InvokeAsync();
    }

    private async Task SaveAsync()
    {
        if (!CanSave || Model!.ChangedAmounts() is not { } amounts)
        {
            return;
        }

        _isSubmitting = true;
        _error = null;
        var result = await OnSubmitRequestedAsync(amounts);
        _isSubmitting = false;

        if (result.IsError)
        {
            _error = result.FirstError.Description;
            return;
        }

        await OnClose.InvokeAsync();
    }
}
```

##### `Series/FinaleReplaceModal.razor` (new)
```razor
@using ErrorOr

<DirtyFormGuard IsDirty="@(Outgoing is not null && _incomingId != DefaultId)" />

<ConfirmActionModal IsOpen="@_isDiscardOpen"
                    Title="Discard changes?"
                    Message="You have not saved this change. Closing now loses what you typed."
                    ConfirmLabel="Discard"
                    CancelLabel="Keep editing"
                    OnConfirm="ConfirmDiscardAsync"
                    OnCancel="@(() => _isDiscardOpen = false)" />

<div class="finale-replace">
    <NebaModal IsOpen="@(Outgoing is not null)" OnClose="@HandleCloseAsync" Title="@("Replace " + Outgoing?.BowlerName)" MaxWidth="480px" CompactSize="true">
        <ChildContent>
            <div class="finale-replace__body">
                @if (Outgoing is { } outgoing)
                {
                    @if (_error is not null)
                    {
                        <NebaAlert Severity="NotifySeverity.Error" Title="Couldn't replace the finalist" Message="@_error" />
                    }
                    <FormLabel TValue="string" TargetId="finale-incoming" Required="true">Replacement bowler</FormLabel>
                    <NebaAutocomplete Id="finale-incoming" TValue="string" TItem="PositionViewModel"
                                      Value="@_incomingId"
                                      ValueChanged="@((string? id) => _incomingId = id)"
                                      Items="@Candidates"
                                      DisplayText="@(p => p.BowlerName + " (" + p.Position.ToOrdinal() + ")")"
                                      ItemValue="@(p => p.BowlerId)"
                                      Placeholder="Type a name"
                                      EmptyLabel="Type a name"
                                      NoResultsText="No bowler matches." />
                    @if (Incoming is { } incoming)
                    {
                        <ul class="finale-replace__effect" data-testid="replace-effect">
                            <li><strong>@incoming.BowlerName</strong> takes @outgoing.Position.ToOrdinal() and goes to the Finale.</li>
                            <li><strong>@outgoing.BowlerName</strong> moves to @incoming.Position.ToOrdinal().</li>
                            @if (incoming.PaidAmount is { } paid)
                            {
                                <li>The @SeriesDisplay.Money(paid) saved payout for @incoming.Position.ToOrdinal() moves to @outgoing.BowlerName.</li>
                            }
                            @if (HasOrder)
                            {
                                <li>The finishing order you entered is cleared.</li>
                            }
                            <li>Swap the same two back to undo this.</li>
                        </ul>
                    }
                }
            </div>
        </ChildContent>
        <FooterContent>
            <div class="flex justify-end gap-2">
                <button type="button" class="neba-btn neba-btn-secondary" disabled="@_isSubmitting" @onclick="HandleCloseAsync">Cancel</button>
                <button type="button" class="neba-btn neba-btn-primary" data-testid="replace-save" disabled="@(_isSubmitting || Incoming is null)" @onclick="SaveAsync">
                    @(_isSubmitting ? "Saving..." : "Replace finalist")
                </button>
            </div>
        </FooterContent>
    </NebaModal>
</div>

@code {
    [Parameter]
    public PositionViewModel? Outgoing { get; set; }

    /// <summary>Non-finalists, best position first.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<PositionViewModel> Candidates { get; set; } = [];

    [Parameter, EditorRequired]
    public bool HasOrder { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    [Parameter, EditorRequired]
    public Func<string, Task<ErrorOr<Success>>> OnSubmitRequestedAsync { get; set; } = default!;

    private string? _shownFor;
    private string? _incomingId;
    private string? _error;
    private bool _isSubmitting;

    private string? DefaultId => Candidates.Count > 0 ? Candidates[0].BowlerId : null;

    private PositionViewModel? Incoming => Candidates.FirstOrDefault(p => p.BowlerId == _incomingId);

    protected override void OnParametersSet()
    {
        if (Outgoing?.BowlerId != _shownFor)
        {
            _shownFor = Outgoing?.BowlerId;
            _incomingId = DefaultId;
            _error = null;
            _isDiscardOpen = false;
        }
    }

    private bool _isDiscardOpen;

    private Task HandleCloseAsync()
    {
        if (_isSubmitting)
        {
            return Task.CompletedTask;
        }

        if (Outgoing is not null && _incomingId != DefaultId)
        {
            _isDiscardOpen = true;
            return Task.CompletedTask;
        }

        return OnClose.InvokeAsync();
    }

    private Task ConfirmDiscardAsync()
    {
        _isDiscardOpen = false;
        return OnClose.InvokeAsync();
    }

    private async Task SaveAsync()
    {
        if (_isSubmitting || Incoming is not { } incoming)
        {
            return;
        }

        _isSubmitting = true;
        _error = null;
        var result = await OnSubmitRequestedAsync(incoming.BowlerId);
        _isSubmitting = false;

        if (result.IsError)
        {
            _error = result.FirstError.Description;
            return;
        }

        await OnClose.InvokeAsync();
    }
}
```
`Series/FinaleReplaceModal.razor.css` (the list opens inline, as `StageOverrideModal` does)
```css
.finale-replace__effect { margin: 0.75rem 0 0; padding-left: 1.25rem; list-style: disc; font-size: 0.875rem; }
.finale-replace__body ::deep .neba-autocomplete-panel { position: static; margin-top: 0.375rem; max-height: 12rem; }
```

##### `Series/FinaleOrderModal.razor` (new)
```razor
@using ErrorOr

<DirtyFormGuard IsDirty="@(IsOpen && HasChanged)" />

<ConfirmActionModal IsOpen="@_isDiscardOpen"
                    Title="Discard changes?"
                    Message="You have not saved this change. Closing now loses what you typed."
                    ConfirmLabel="Discard"
                    CancelLabel="Keep editing"
                    OnConfirm="ConfirmDiscardAsync"
                    OnCancel="@(() => _isDiscardOpen = false)" />

<NebaModal IsOpen="@IsOpen" OnClose="@HandleCloseAsync" Title="@(HadOrder ? "Change the finishing order" : "Enter the finishing order")" MaxWidth="480px" CompactSize="true">
    <ChildContent>
        <p>Pick who finished in each place. Choosing a bowler who is already placed moves them.</p>
        @if (_error is not null)
        {
            <NebaAlert Severity="NotifySeverity.Error" Title="Couldn't save the order" Message="@_error" />
        }
        @for (var i = 0; i < _chosen.Length; i++)
        {
            var index = i;
            var place = index + 1;
            <div class="finale-order__field" @key="place">
                <div class="finale-order__label">
                    <FormLabel TValue="string" TargetId="@("finale-place-" + place)" Required="true">@(place.ToOrdinal() + " place")</FormLabel>
                    <span class="finale-order__prize">@SeriesDisplay.AdminMoney(PrizeFor(place))</span>
                </div>
                <select id="@("finale-place-" + place)" class="neba-select" value="@_chosen[index]" @onchange="@(e => Choose(index, e))">
                    <option value="">Choose a finalist</option>
                    @foreach (var finalist in Finalists)
                    {
                        <option value="@finalist.BowlerId">@finalist.BowlerName</option>
                    }
                </select>
            </div>
        }
    </ChildContent>
    <FooterContent>
        <div class="flex justify-end gap-2">
            <button type="button" class="neba-btn neba-btn-secondary" disabled="@_isSubmitting" @onclick="HandleCloseAsync">Cancel</button>
            <button type="button" class="neba-btn neba-btn-primary" data-testid="order-save" disabled="@(!CanSave)" @onclick="RequestSaveAsync">
                @(_isSubmitting ? "Saving..." : "Save order")
            </button>
        </div>
    </FooterContent>
</NebaModal>

<ConfirmActionModal IsOpen="@_isConfirming"
                    Title="Change an official result?"
                    Message="The Finale goes back to not official, the Champion leaves the public page and these payouts are cleared."
                    ConfirmLabel="Change order"
                    BusyLabel="Saving..."
                    ConfirmButtonClass="neba-btn-primary"
                    IsBusy="@_isSubmitting"
                    OnConfirm="@(() => SaveAsync(true))"
                    OnCancel="@(() => _isConfirming = false)">
    @if (_isConfirming)
    {
        <SeriesPayoutList Model="@PayoutAmountsFormModel.FromPaid(Finalists.Where(f => f.PaidAmount is not null))" Label="Payouts to be cleared" />
    }
</ConfirmActionModal>

@code {
    [Parameter, EditorRequired]
    public bool IsOpen { get; set; }

    [Parameter, EditorRequired]
    public IReadOnlyList<PositionViewModel> Finalists { get; set; } = [];

    [Parameter, EditorRequired]
    public bool IsOfficial { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    /// <summary>Bowler IDs, first place first, and whether an Official order change is confirmed.</summary>
    [Parameter, EditorRequired]
    public Func<IReadOnlyList<string>, bool, Task<ErrorOr<Success>>> OnSubmitRequestedAsync { get; set; } = default!;

    private string[] _chosen = [];
    private string[] _initial = [];
    private bool _wasOpen;
    private bool _isSubmitting;
    private bool _isConfirming;
    private string? _error;

    private bool HadOrder => _initial.Any(id => id.Length > 0);

    private bool HasChanged => !_chosen.SequenceEqual(_initial);

    private bool CanSave => !_isSubmitting && HasChanged && _chosen.All(id => id.Length > 0);

    protected override void OnParametersSet()
    {
        if (IsOpen && !_wasOpen)
        {
            _initial = [.. Enumerable.Range(1, Finalists.Count)
                .Select(place => Finalists.FirstOrDefault(f => f.FinalePosition == place)?.BowlerId ?? string.Empty)];
            _chosen = [.. _initial];
            _error = null;
            _isConfirming = false;
            _isDiscardOpen = false;
        }

        _wasOpen = IsOpen;
    }

    // Finalist pay positions are 1 to N both before and after an order, so each place has one prize.
    private decimal? PrizeFor(int place) => Finalists.FirstOrDefault(f => f.PayPosition == place)?.PrizeAmount;

    private void Choose(int index, ChangeEventArgs e)
    {
        var id = e.Value?.ToString() ?? string.Empty;
        var was = Array.IndexOf(_chosen, id);
        if (id.Length > 0 && was >= 0)
        {
            _chosen[was] = string.Empty;
        }

        _chosen[index] = id;
    }

    private bool _isDiscardOpen;

    private Task HandleCloseAsync()
    {
        if (_isSubmitting)
        {
            return Task.CompletedTask;
        }

        if (IsOpen && HasChanged)
        {
            _isDiscardOpen = true;
            return Task.CompletedTask;
        }

        return OnClose.InvokeAsync();
    }

    private Task ConfirmDiscardAsync()
    {
        _isDiscardOpen = false;
        return OnClose.InvokeAsync();
    }

    private Task RequestSaveAsync()
    {
        if (!CanSave)
        {
            return Task.CompletedTask;
        }

        if (IsOfficial)
        {
            _isConfirming = true;
            return Task.CompletedTask;
        }

        return SaveAsync(false);
    }

    private async Task SaveAsync(bool confirmChangeOfficial)
    {
        if (_isSubmitting)
        {
            return;
        }

        _isSubmitting = true;
        _error = null;
        var result = await OnSubmitRequestedAsync([.. _chosen], confirmChangeOfficial);
        _isSubmitting = false;
        _isConfirming = false;

        if (result.IsError)
        {
            _error = result.FirstError.Description;
            return;
        }

        await OnClose.InvokeAsync();
    }
}
```
`Series/FinaleOrderModal.razor.css`
```css
.finale-order__field { margin-bottom: 0.75rem; }
.finale-order__label { display: flex; justify-content: space-between; align-items: baseline; gap: 0.75rem; }
.finale-order__prize { color: var(--neba-text-muted); font-size: 0.875rem; font-variant-numeric: tabular-nums; }
```

##### `Series/SeriesFinalePanel.razor` (new)
```razor
<section aria-labelledby="series-finale-title" data-testid="series-finale-panel">
    <h2 class="series-finale-panel__title" id="series-finale-title">
        Finale <span>@SeriesDisplay.FinaleCaption(Finale.FinalistCount)</span>
        <HelpButton DocName="series-payouts" />
    </h2>
    <div class="neba-card series-finale-panel">
        <div class="series-finale-panel__head">
            <b>@When</b>
            <span class="series-finale-panel__host">@Host</span>
            @if (HasPlacementStage)
            {
                <span class="@PillClass" data-testid="finale-status">@PillText</span>
            }
        </div>

        @if (!HasPlacementStage)
        {
            <p class="series-finale-panel__note">Replacing finalists, entering the finishing order and payouts need a Placement tournament.</p>
        }
        else
        {
            @if (IsPlacementStale && Finale.OfficialAt is null)
            {
                <p class="series-finale-panel__warn">The Placement round is out of date. Recompute it before you mark the Finale official.</p>
            }

            @if (!HasOrder)
            {
                <p class="series-finale-panel__note">Finalists in seed order. Replace one if they cannot bowl.</p>
                <table class="neba-table" aria-label="Finalists">
                    <thead><tr><th scope="col">Seed</th><th scope="col">Bowler</th><th scope="col"><span class="sr-only">Actions</span></th></tr></thead>
                    <tbody>
                        @foreach (var finalist in Finalists)
                        {
                            <tr @key="finalist.BowlerId">
                                <td>@finalist.Position.ToOrdinal()</td>
                                <td>
                                    @finalist.BowlerName
                                    @if (finalist.IsReplaced)
                                    {
                                        <span class="series-finale-panel__tag">Replacement</span>
                                    }
                                </td>
                                <td class="series-finale-panel__action">
                                    @if (CanReplaceNow)
                                    {
                                        <button type="button" class="series-finale-panel__link" disabled="@IsBusy"
                                                aria-label="@("Replace " + finalist.BowlerName)" @onclick="@(() => OnReplace.InvokeAsync(finalist))">Replace</button>
                                    }
                                </td>
                            </tr>
                        }
                    </tbody>
                </table>
            }
            else
            {
                <SeriesPayoutList Label="Finale finishing order"
                                  Model="@PayoutAmountsFormModel.From(Finalists, p => p.PaidAmount ?? p.PrizeAmount)" />
            }

            <div class="series-finale-panel__actions">
                @if (ShowMarkOfficial)
                {
                    <button type="button" class="neba-btn neba-btn-primary" data-testid="finale-mark-official"
                            disabled="@(IsBusy || !Finale.CanMarkOfficial)" @onclick="OnMarkOfficial">Mark Finale official</button>
                }
                @if (CanManageFinale && Finale.CanEnterOrder)
                {
                    <button type="button" class="neba-btn @OrderButtonClass" data-testid="finale-order" disabled="@IsBusy" @onclick="OnEnterOrder">@OrderButtonText</button>
                }
                @if (HasOrder && CanReplaceNow)
                {
                    @foreach (var finalist in Finalists)
                    {
                        <button @key="finalist.BowlerId" type="button" class="series-finale-panel__link" disabled="@IsBusy"
                                @onclick="@(() => OnReplace.InvokeAsync(finalist))">Replace @finalist.BowlerName</button>
                    }
                }
            </div>
        }
    </div>
</section>

@code {
    [Parameter, EditorRequired] public AdvancementFinaleViewModel Finale { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyList<PositionViewModel> Finalists { get; set; } = [];
    [Parameter, EditorRequired] public string When { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string Host { get; set; } = string.Empty;
    [Parameter, EditorRequired] public bool HasPlacementStage { get; set; }
    [Parameter, EditorRequired] public bool IsPlacementStale { get; set; }
    [Parameter, EditorRequired] public bool CanManageFinale { get; set; }
    [Parameter, EditorRequired] public bool CanMakeOfficial { get; set; }
    [Parameter, EditorRequired] public bool IsBusy { get; set; }
    [Parameter, EditorRequired] public EventCallback<PositionViewModel> OnReplace { get; set; }
    [Parameter, EditorRequired] public EventCallback OnEnterOrder { get; set; }
    [Parameter, EditorRequired] public EventCallback OnMarkOfficial { get; set; }

    private bool HasOrder => Finalists.Any(f => f.FinalePosition is not null);
    private bool CanReplaceNow => CanManageFinale && Finale.CanReplace;
    private bool ShowMarkOfficial => CanMakeOfficial && HasOrder && Finale.OfficialAt is null;
    private string OrderButtonClass => HasOrder ? "neba-btn-secondary" : "neba-btn-primary";

    private string OrderButtonText
    {
        get
        {
            if (!HasOrder)
            {
                return "Enter finishing order";
            }

            return Finale.OfficialAt is null ? "Change order" : "Change finishing order";
        }
    }

    private string PillText
    {
        get
        {
            if (Finale.OfficialAt is not null)
            {
                return "Official";
            }

            return HasOrder ? "Order entered, not public" : "No finishing order";
        }
    }

    private string PillClass
    {
        get
        {
            if (Finale.OfficialAt is not null)
            {
                return "series-finale-panel__pill series-finale-panel__pill--official";
            }

            return HasOrder ? "series-finale-panel__pill series-finale-panel__pill--computed" : "series-finale-panel__pill";
        }
    }
}
```
`Series/SeriesFinalePanel.razor.css` (inherits the `--series-*` tokens from `.series-detail`)
```css
.series-finale-panel__title { display: flex; flex-wrap: wrap; align-items: baseline; gap: 0.625rem; margin: 2.25rem 0 0.75rem; font: 700 1.125rem/1.3 var(--neba-font-display); }
.series-finale-panel__title span { font: 400 0.875rem var(--neba-font-base); color: var(--neba-text-muted); }
.series-finale-panel { padding: 1rem 1.125rem; }
.series-finale-panel__head { display: flex; flex-wrap: wrap; gap: 0.5rem 1.25rem; align-items: center; margin-bottom: 0.75rem; }
.series-finale-panel__host, .series-finale-panel__note { color: var(--neba-text-muted); }
.series-finale-panel__note { font-size: 0.875rem; margin: 0 0 0.5rem; }
.series-finale-panel__warn { background: var(--series-warn-bg); color: var(--series-warn-fg); border-radius: var(--neba-radius); padding: 0.625rem 0.75rem; font-size: 0.875rem; }
.series-finale-panel__pill { margin-left: auto; padding: 0.3rem 0.625rem; border-radius: 999px; font-size: 0.78125rem; font-weight: 600; background: var(--series-pending-bg); color: var(--series-pending-fg); }
.series-finale-panel__pill--computed { background: var(--series-computed-bg); color: var(--series-computed-fg); }
.series-finale-panel__pill--official { background: var(--series-official-bg); color: var(--series-official-fg); }
.series-finale-panel__tag { display: block; font-size: 0.78125rem; color: var(--neba-text-muted); }
.series-finale-panel__action { text-align: right; }
.series-finale-panel__actions { display: flex; flex-wrap: wrap; gap: 0.5rem; align-items: center; margin-top: 0.75rem; }
.series-finale-panel__link { background: none; border: 0; padding: 0.375rem 0; min-height: 2rem; font: 600 0.84375rem var(--neba-font-base); color: var(--neba-blue-600); cursor: pointer; }
.dark .series-finale-panel__link { color: var(--neba-blue-300); }
.series-finale-panel__link:disabled { color: var(--neba-text-muted); cursor: not-allowed; }
@media (max-width: 767px) { .series-finale-panel__link { min-height: 2.75rem; } }
```

##### `Series/SeriesFinalStandings.razor` (new)
```razor
<div class="series-standings">
    @foreach (var group in SeriesDisplay.StandingsGroups(Rows, ListedByLastName))
    {
        var isOpen = OpenGroups.Contains(group.Key);
        var panelId = "series-standings-" + group.Key;
        <div class="series-standings__group" @key="group.Key" data-testid="standings-group" data-group="@group.Key">
            <button type="button" class="series-standings__header" aria-expanded="@(isOpen ? "true" : "false")"
                    aria-controls="@(isOpen ? panelId : null)" @onclick="@(() => OnToggle.InvokeAsync(group.Key))">
                <svg class="series-standings__chev" width="12" height="12" viewBox="0 0 12 12" aria-hidden="true"><path d="M4 2l4 4-4 4" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" /></svg>
                <span><b>@group.Title</b><small>@group.Note</small></span>
                <span class="series-standings__sum">@group.Sum</span>
            </button>
            @if (isOpen)
            {
                <div class="series-standings__body" id="@panelId">
                    <table class="neba-table neba-data-table" aria-label="@group.Title">
                        <thead>
                            <tr>
                                <th scope="col">Position</th>
                                <th scope="col">Bowler</th>
                                <th scope="col" class="series-standings__amt">Amount</th>
                                <th scope="col">Tournament place</th>
                                <th scope="col">Bowled</th>
                            </tr>
                        </thead>
                        <tbody>
                            @foreach (var row in group.Rows)
                            {
                                <tr @key="row.BowlerId" class="@(row.BowlerId == ChampionBowlerId ? "series-standings__champ" : null)">
                                    <td class="series-standings__num">@SeriesDisplay.OrdinalPlace(row.Position)</td>
                                    <td>
                                        @row.BowlerName
                                        @if (row.Position is null)
                                        {
                                            <span class="series-standings__in-finale">@SeriesDisplay.InTheFinale</span>
                                        }
                                    </td>
                                    <td class="series-standings__amt">@SeriesDisplay.PublicMoney(row.Amount)</td>
                                    <td class="series-standings__num">@SeriesDisplay.OrdinalPlace(row.TournamentPlace)</td>
                                    <td>@SeriesDisplay.YesNo(row.Bowled)</td>
                                </tr>
                            }
                        </tbody>
                    </table>
                </div>
            }
        </div>
    }
</div>

@code {
    [Parameter, EditorRequired] public IReadOnlyList<SeriesStandingViewModel> Rows { get; set; } = [];
    [Parameter, EditorRequired] public IReadOnlySet<string> OpenGroups { get; set; } = new HashSet<string>();
    [Parameter, EditorRequired] public EventCallback<string> OnToggle { get; set; }
    [Parameter] public string? ChampionBowlerId { get; set; }

    /// <summary>The public read lists hidden finalists by last name.</summary>
    [Parameter] public bool ListedByLastName { get; set; }
}
```
`Series/SeriesFinalStandings.razor.css`
```css
.series-standings__group + .series-standings__group { border-top: 1px solid var(--neba-border); }
.series-standings__header { width: 100%; display: grid; grid-template-columns: 2rem 1fr auto; gap: 0.75rem; align-items: center; text-align: left; background: transparent; border: 0; padding: 0.75rem 1.125rem; cursor: pointer; color: var(--neba-text); }
.series-standings__header:focus-visible { outline: 2px solid var(--neba-blue-500); outline-offset: -2px; }
.series-standings__header b { display: block; font: 700 1rem var(--neba-font-display); }
.series-standings__header small { display: block; font-size: 0.8125rem; color: var(--neba-text-muted); }
.series-standings__chev { justify-self: center; color: var(--neba-text-muted); transition: transform 0.15s; }
.series-standings__header[aria-expanded="true"] .series-standings__chev { transform: rotate(90deg); }
.series-standings__sum { font-weight: 600; font-variant-numeric: tabular-nums; }
.series-standings__body { padding: 0 1.125rem 1rem; }
.series-standings__num { font-variant-numeric: tabular-nums; white-space: nowrap; }
.series-standings__amt, th.series-standings__amt { text-align: right; font-weight: 600; font-variant-numeric: tabular-nums; white-space: nowrap; }
.series-standings__champ td { background: color-mix(in srgb, var(--neba-gold) 16%, transparent); }
.series-standings__champ td:first-child { box-shadow: inset 3px 0 0 var(--neba-gold-deep); }
.series-standings__in-finale { display: block; font-size: 0.78125rem; font-weight: 600; color: var(--neba-blue-600); }
.dark .series-standings__in-finale { color: var(--neba-blue-300); }
@media (max-width: 767px) { .series-standings__header, .series-standings__body { padding-left: 0.75rem; padding-right: 0.75rem; } }
@media (prefers-reduced-motion: reduce) { .series-standings__chev { transition: none; } }
```

##### `Series/SeriesChampionBanner.razor` (new)
```razor
<div class="series-champion" data-testid="series-champion">
    <p>@Year Series Champion<strong>@Name</strong></p>
    @if (Amount is { } amount)
    {
        <span class="series-champion__money">@SeriesDisplay.Money(amount)</span>
    }
</div>

@code {
    [Parameter, EditorRequired] public int Year { get; set; }
    [Parameter, EditorRequired] public string Name { get; set; } = string.Empty;
    [Parameter] public decimal? Amount { get; set; }
}
```
`Series/SeriesChampionBanner.razor.css` (gold fill with `--neba-on-gold` is the same in both themes)
```css
.series-champion { display: flex; flex-wrap: wrap; gap: 0.5rem 1.5rem; align-items: flex-end; justify-content: space-between; margin-top: 0.5rem; padding: 1.25rem 1.5rem; border-radius: var(--neba-radius-xl); background: linear-gradient(105deg, var(--neba-gold-light), var(--neba-gold)); color: var(--neba-on-gold); }
.series-champion p { margin: 0; font-weight: 600; font-size: 0.9375rem; }
.series-champion strong { display: block; font: 800 clamp(1.75rem, 6vw, 2.75rem)/1.1 var(--neba-font-display); overflow-wrap: anywhere; }
.series-champion__money { font: 800 clamp(1.5rem, 4vw, 2rem)/1.1 var(--neba-font-display); font-variant-numeric: tabular-nums; }
```

##### `Series/SeriesStageOutput.razor`
In the Placement branch, after the `Positions.Count == 0` block, replace the `else`:
```razor
else if (Stage.Status == StageStatuses.Official && OfficialPlacement is not null)
{
    @OfficialPlacement
}
else
{
    var hasFinalists = Positions.Any(p => p.IsFinalist is not null);
    var summary = SeriesDisplay.PlacementSummary(Positions.Count, hasFinalists, FinaleOfficial);
    ...
```
Header becomes Position, Bowler, `<th scope="col" class="series-output__amount">Amount</th>`, Tournament place, Bowled, Finalist. After the Bowler cell:
```razor
<td class="series-output__amount">
    @if (position.PrizeAmount is { } prize)
    {
        @SeriesDisplay.Money(prize)
    }
    else
    {
        <span class="series-output__inactive">@SeriesDisplay.NotSet</span>
    }
</td>
```
```csharp
/// <summary>The standings that replace the position table once the Placement Round is Official.</summary>
[Parameter]
public RenderFragment? OfficialPlacement { get; set; }

[Parameter]
public bool FinaleOfficial { get; set; }
```
`.razor.css`: `.series-output__amount { text-align: right; font-weight: 600; font-variant-numeric: tabular-nums; white-space: nowrap; }`

##### `Series/SeriesPublicStages.razor`
No change. The Placement card keeps today's table (fixed in item 1).

##### `Series/SeriesDetail.razor`
Header, before the Edit `AuthorizeView`:
```razor
<AuthorizeView Policy="@Permissions.ManagePayouts.PolicyName">
    <a href="@PrizeFundHref" class="neba-btn neba-btn-secondary">Prize fund</a>
</AuthorizeView>
```
After the `SeriesFieldChart` block and the progress-failed section:
```razor
@if (_champion is { } champion)
{
    <SeriesChampionBanner Year="@_model.SeasonYear" Name="@champion.BowlerName" Amount="@ChampionAmount" />
}

@if (ShowFinaleControls)
{
    @FinalePanel
}
```
In the `<SeriesStageOutput>` call add:
```razor
FinaleOfficial="@_advancement.IsFinaleOfficial"
OfficialPlacement="@(stage.Kind == StageKinds.Placement ? OfficialPlacement : null)"
```
Replace the public `else` branch:
```razor
else
{
    if (_advancers.Standings.Count > 0)
    {
        <section aria-labelledby="series-standings-title" data-testid="series-standings">
            <h2 class="series-group-title" id="series-standings-title">
                @(_champion is null ? "Standings" : "Final standings")
                <span class="series-detail__total">@SeriesDisplay.TotalLabel(_champion is not null)<b>@SeriesDisplay.TotalPaid(_advancers.Standings)</b></span>
            </h2>
            <div class="neba-card series-detail__standings">
                <SeriesFinalStandings Rows="@_advancers.Standings" OpenGroups="@_openGroups" OnToggle="ToggleGroup"
                                      ChampionBowlerId="@_champion?.BowlerId" ListedByLastName="true" />
            </div>
        </section>
    }

    <SeriesPublicStages Stages="@PublicStages" ExpandedIds="@_expandedStageIds" OnToggle="@ToggleStageById" />
}
```
Replace the bottom Finale section:
```razor
@if (_model.Finale is { } finale && !ShowFinaleControls)
{
    @if (_canView && _advancement is { Finale: not null, PlacementStage: null })
    {
        @FinalePanel
    }
    else
    {
        @* the existing Finale section, unchanged *@
    }
}
```
Existing recompute dialog: add `ChildContent`:
```razor
<ConfirmActionModal ... OnCancel="CancelRecompute">
    @if (RecomputeClearsPlacement)
    {
        <p><strong>This also clears:</strong></p>
        <ul class="series-detail__cleared">
            @if (_advancement!.Paid.Count > 0)
            {
                <li>@SeriesDisplay.ClearedPayouts(_advancement.Paid.Count, _advancement.Paid.Sum(p => p.PaidAmount ?? 0))</li>
            }
            @if (_advancement.Positions.Any(p => p.IsReplaced))
            {
                <li>Finalist replacements: @string.Join(", ", _advancement.Positions.Where(p => p.IsReplaced).Select(p => p.BowlerName))</li>
            }
            @if (_advancement.Positions.Any(p => p.FinalePosition is not null))
            {
                <li>The Finale finishing order</li>
            }
            @if (_advancement.IsFinaleOfficial)
            {
                <li>The Finale's official mark and the Champion</li>
            }
        </ul>
        @if (_advancement.Paid.Count > 0)
        {
            <SeriesPayoutList Model="@PayoutAmountsFormModel.FromPaid(_advancement.Paid)" Label="Payouts to be cleared" />
        }
    }
</ConfirmActionModal>
```
After the recompute dialog, still inside `@if (_canView)`:
```razor
<DirtyFormGuard IsDirty="@(_payoutDialog?.Amounts.IsChanged == true)" />

<ConfirmActionModal IsOpen="@_isDiscardPayoutsOpen"
                    Title="Discard changes?"
                    Message="You have not saved this change. Closing now loses what you typed."
                    ConfirmLabel="Discard"
                    CancelLabel="Keep editing"
                    OnConfirm="DiscardPayoutDialog"
                    OnCancel="@(() => _isDiscardPayoutsOpen = false)" />

<ConfirmActionModal IsOpen="@(_payoutDialog is not null)"
                    Title="@(_payoutDialog?.IsFinale == true ? SeriesDisplay.MarkFinaleTitle : SeriesDisplay.MarkPlacementTitle)"
                    Message="@PayoutDialogMessage"
                    ConfirmLabel="Mark official"
                    BusyLabel="Saving..."
                    ConfirmButtonClass="neba-btn-primary"
                    ConfirmDisabled="@(_payoutDialog?.Amounts.IsBlocked != false)"
                    IsBusy="@_isWriting"
                    OnConfirm="ConfirmPayoutDialogAsync"
                    OnCancel="CancelPayoutDialog">
    @if (_payoutDialog is { } dialog)
    {
        @if (_payoutDialogError is not null)
        {
            <NebaAlert Severity="NotifySeverity.Error" Title="Couldn't mark it official" Message="@_payoutDialogError" />
        }
        @if (dialog.Amounts.MissingPositions.Count > 0)
        {
            <p class="series-detail__warn" data-testid="payout-missing">
                No amount is set for @SeriesDisplay.Ordinals(dialog.Amounts.MissingPositions).
                @if (_canManagePayouts)
                {
                    <a href="@PrizeFundHref">Set it in the prize fund.</a>
                }
                else
                {
                    <text>Ask an Admin, Webmaster or Manager to set it.</text>
                }
            </p>
        }
        <SeriesPayoutList Model="@dialog.Amounts" Label="Payout amounts" Editable="@_canManagePayouts" ShowDifference="true" />
    }
</ConfirmActionModal>

<EditPayoutsModal Model="@_editPayouts" OnClose="@(() => _editPayouts = null)" OnSubmitRequestedAsync="SubmitEditPayoutsAsync" />

<FinaleReplaceModal Outgoing="@_replaceTarget"
                    Candidates="@(_advancement?.NonFinalists ?? [])"
                    HasOrder="@(_advancement?.Finalists.Any(f => f.FinalePosition is not null) == true)"
                    OnClose="@(() => _replaceTarget = null)"
                    OnSubmitRequestedAsync="SubmitReplaceAsync" />

<FinaleOrderModal IsOpen="@_isOrderOpen"
                  Finalists="@(_advancement?.Finalists ?? [])"
                  IsOfficial="@(_advancement?.IsFinaleOfficial == true)"
                  OnClose="@(() => _isOrderOpen = false)"
                  OnSubmitRequestedAsync="SubmitOrderAsync" />
```
In the existing `ResetAdvancementFor` nothing in markup changes. `@code` additions:
```csharp
private string PrizeFundHref => "/series/" + Id + "/prize-fund";
```

##### `Series/SeriesDetail.razor.cs` (changed parts)
`_advancers` changes type:
```csharp
private SeriesAdvancersViewModel _advancers = new([], null);
```
`ResetAdvancementFor`: replace `_advancers = [];` with `_advancers = new([], null);` and add `ResetPayoutState();`.

In `LoadAdvancementForViewerAsync`, both permission-reset blocks also clear `_canManageFinale` and `_canManagePayouts` (same in `HandleAdvancementLoadError`'s 403 block). Add:
```csharp
_canManageFinale = (await AuthorizationService.AuthorizeAsync(authState.User, Permissions.ManageFinale.PolicyName)).Succeeded;
_canManagePayouts = (await AuthorizationService.AuthorizeAsync(authState.User, Permissions.ManagePayouts.PolicyName)).Succeeded;
...
await LoadAdvancementAsync();
await LoadAdvancersAsync(); // the Champion; also the public view after a 403
```
```csharp
private async Task LoadAdvancersAsync()
{
    var result = await ApiExecutor.ExecuteAsync(ApiName, "GetSeriesAdvancers", ct => SeriesApi.GetSeriesAdvancersAsync(Id, ct));
    var firstLoad = _advancers.Stages.Count == 0;
    _advancers = result.IsError ? new([], null) : result.Value.ToViewModel();

    if (_canView && _advancementState != AdvancementState.Failed)
    {
        return; // the rail owns its own expansion
    }

    var standings = _advancers.Standings;
    SyncStandingsGroups(standings);

    // Today's auto-expand applies only while there are no standings to show.
    if (firstLoad && standings.Count == 0)
    {
        foreach (var stage in _advancers.Stages)
        {
            _expandedStageIds.Add(stage.Id);
        }
    }
}
```
`PublicStages` uses `_advancers.Stages.ToDictionary(...)`.

End of `LoadAdvancementAsync`: `_advancement = response.ToViewModel(new AdvancementAccess(_canView, _canEdit, _canManage, _canMakeOfficial, _canManageFinale, _canManagePayouts), localTimes);` and after `_advancementState = Loaded;` add `ApplyPayoutView();`.

`SettleWriteAsync`: add `await LoadAdvancersAsync();` after each `await LoadAdvancementAsync();`.

`OpenMakeOfficial`:
```csharp
if (_isWriting || !_canMakeOfficial)
{
    return;
}

if (stage.Kind == StageKinds.Placement)
{
    OpenPlacementPayouts(stage);
    return;
}

_makeOfficialTarget = new MakeOfficialTarget(stage.Id, stage.Order);
```

##### `Series/SeriesDetail.Finale.razor.cs` (new)
```csharp
using ErrorOr;

using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.EditPayouts;
using Neba.Api.Contracts.Series.MakeFinaleOfficial;
using Neba.Api.Contracts.Series.MakeStageOfficial;
using Neba.Api.Contracts.Series.ReplaceFinalist;
using Neba.Api.Contracts.Series.SetFinaleOrder;
using Neba.Website.Server.Notifications;

using Refit;

namespace Neba.Website.Server.Series;

public partial class SeriesDetail
{
    private sealed record PayoutDialog(bool IsFinale, string? StageId, PayoutAmountsFormModel Amounts);

    private bool _canManageFinale;
    private bool _canManagePayouts;
    private PayoutDialog? _payoutDialog;
    private string? _payoutDialogError;
    private PayoutAmountsFormModel? _editPayouts;
    private PositionViewModel? _replaceTarget;
    private bool _isOrderOpen;
    private bool _isPlacementExpansionSet;
    private string? _defaultGroup;
    private readonly HashSet<string> _openGroups = [];

    private bool ShowFinaleControls
        => _canView && _model?.Finale is not null && _advancement is { Finale: not null, IsPlacementOfficial: true };

    private SeriesChampionViewModel? _champion => _advancers.Champion;

    private decimal? ChampionAmount
        => _advancers.Standings.FirstOrDefault(r => r.BowlerId == _champion?.BowlerId)?.Amount;

    private string PayoutDialogMessage
    {
        get
        {
            if (_payoutDialog is not { } dialog)
            {
                return string.Empty;
            }

            var first = dialog.Amounts.Rows.Count > 0 ? dialog.Amounts.Rows[0].BowlerName : string.Empty;
            if (dialog.IsFinale)
            {
                return SeriesDisplay.MarkFinaleMessage(first);
            }

            return SeriesDisplay.MarkPlacementMessage(_advancement?.Finale is null ? first : null, _canManagePayouts);
        }
    }

    private bool RecomputeClearsPlacement
        => _recomputeTarget is { } target
            && _advancement?.PlacementStage is { Status: StageStatuses.Official } placement
            && placement.Order >= target.Order;

    private void ResetPayoutState()
    {
        _canManageFinale = false;
        _canManagePayouts = false;
        _payoutDialog = null;
        _editPayouts = null;
        _replaceTarget = null;
        _isOrderOpen = false;
        _isPlacementExpansionSet = false;
        _defaultGroup = null;
        _openGroups.Clear();
    }

    // Opens the group that matters when the state changes, and keeps whatever the viewer already opened.
    private void SyncStandingsGroups(IReadOnlyList<SeriesStandingViewModel> rows)
    {
        var key = rows.Count == 0 ? null : SeriesDisplay.DefaultStandingsGroup(rows);
        if (key is not null && key != _defaultGroup)
        {
            _openGroups.Add(key);
        }

        _defaultGroup = key;
    }

    private void ApplyPayoutView()
    {
        if (_advancement is not { PlacementStage: { } placement } advancement)
        {
            return;
        }

        SyncStandingsGroups(advancement.IsPlacementOfficial ? advancement.Standings() : []);

        var decided = advancement.IsFinaleOfficial || (advancement.Finale is null && advancement.IsPlacementOfficial);
        if (!_isPlacementExpansionSet && (placement.Status == StageStatuses.Computed || decided))
        {
            _expandedStageIds.Add(placement.Id);
        }

        _isPlacementExpansionSet = true;
    }

    private void ToggleGroup(string key)
    {
        if (!_openGroups.Remove(key))
        {
            _openGroups.Add(key);
        }
    }

    // ---- Mark official with payouts ----

    private void OpenPlacementPayouts(StageAdvancementViewModel stage)
    {
        _payoutDialogError = null;
        _payoutDialog = new PayoutDialog(false, stage.Id, PayoutAmountsFormModel.FromPrizes(
            _advancement!.Positions.Where(p => p.SettledBy == PayoutSteps.Placement)));
    }

    private void OpenFinalePayouts()
    {
        if (_isWriting || !_canMakeOfficial || _advancement is null)
        {
            return;
        }

        _payoutDialogError = null;
        _payoutDialog = new PayoutDialog(true, null, PayoutAmountsFormModel.FromPrizes(_advancement.Finalists));
    }

    private bool _isDiscardPayoutsOpen;

    private void CancelPayoutDialog()
    {
        if (_isWriting)
        {
            return;
        }

        if (_payoutDialog?.Amounts.IsChanged == true)
        {
            _isDiscardPayoutsOpen = true; // typed overrides are not lost on a slip
            return;
        }

        _payoutDialog = null;
    }

    private void DiscardPayoutDialog()
    {
        _isDiscardPayoutsOpen = false;
        _payoutDialog = null;
    }

    private async Task ConfirmPayoutDialogAsync()
    {
        if (_payoutDialog is not { } dialog || _isWriting || dialog.Amounts.IsBlocked)
        {
            return;
        }

        var amounts = _canManagePayouts ? dialog.Amounts.ChangedAmounts() : null;
        var count = dialog.Amounts.Rows.Count;
        var placementId = _advancement?.PlacementStage?.Id;
        _payoutDialogError = null;
        _isWriting = true;
        try
        {
            var result = dialog.IsFinale
                ? await MakeFinaleOfficialAsync(amounts)
                : await MakePlacementOfficialAsync(dialog.StageId!, amounts);

            var outcome = await SettleWriteAsync(result,
                dialog.IsFinale ? "Finale Official" : "Tournament Official",
                dialog.IsFinale ? SeriesDisplay.FinaleMarkedMessage(count) : SeriesDisplay.PlacementMarkedMessage(count));

            if (outcome == WriteOutcome.Failed && result.FirstError.Type == ErrorType.Validation)
            {
                _payoutDialogError = result.FirstError.Description;
                return;
            }

            if (outcome == WriteOutcome.Failed)
            {
                ToastService.Show("Mark Official Failed", result.FirstError.Description, NotifySeverity.Error);
            }
            else if (outcome == WriteOutcome.Saved && placementId is not null)
            {
                _expandedStageIds.Add(placementId);
            }

            _payoutDialog = null;
        }
        finally
        {
            _isWriting = false;
        }
    }

    private Task<ErrorOr<Success>> MakePlacementOfficialAsync(string stageId, IReadOnlyList<SeriesPayoutAmountInput>? amounts)
    {
        var request = new MakeStageOfficialRequest
        {
            Id = Id,
            StageId = stageId,
            Official = new MakeStageOfficialInput { Version = _version, Amounts = amounts },
        };
        return ApiExecutor.ExecuteAsync(ApiName, "MakeStageOfficial", ct => SeriesApi.MakeStageOfficialAsync(Id, stageId, request, ct));
    }

    private Task<ErrorOr<Success>> MakeFinaleOfficialAsync(IReadOnlyList<SeriesPayoutAmountInput>? amounts)
    {
        var request = new MakeFinaleOfficialRequest
        {
            Id = Id,
            Official = new MakeFinaleOfficialInput { Version = _version, Amounts = amounts },
        };
        return ApiExecutor.ExecuteAsync(ApiName, "MakeFinaleOfficial", ct => SeriesApi.MakeFinaleOfficialAsync(Id, request, ct));
    }

    // ---- Dialog writes: a 422 stays in the dialog; a 409 toasts, reloads and closes ----

    private async Task<ErrorOr<Success>> SubmitDialogAsync(
        string operation, Func<CancellationToken, Task<IApiResponse>> call, string title, string message, string failTitle)
    {
        if (_isWriting)
        {
            return Result.Success;
        }

        _isWriting = true;
        StateHasChanged();
        try
        {
            var result = await ApiExecutor.ExecuteAsync(ApiName, operation, call);
            if (await SettleWriteAsync(result, title, message) != WriteOutcome.Failed)
            {
                return Result.Success;
            }

            if (result.FirstError.Type == ErrorType.Validation)
            {
                return result;
            }

            ToastService.Show(failTitle, result.FirstError.Description, NotifySeverity.Error);
            return Result.Success;
        }
        finally
        {
            _isWriting = false;
        }
    }

    private void OpenEditPayouts()
    {
        if (!_isWriting && _canManagePayouts && _advancement is not null)
        {
            _editPayouts = PayoutAmountsFormModel.FromPaid(_advancement.Paid);
        }
    }

    private Task<ErrorOr<Success>> SubmitEditPayoutsAsync(IReadOnlyList<SeriesPayoutAmountInput> amounts)
    {
        var request = new EditPayoutsRequest { Id = Id, Payouts = new EditPayoutsInput { Version = _version, Amounts = amounts } };
        return SubmitDialogAsync("EditPayouts", ct => SeriesApi.EditPayoutsAsync(Id, request, ct),
            "Payouts Saved", SeriesDisplay.PayoutsSavedMessage, "Save Payouts Failed");
    }

    private void OpenReplace(PositionViewModel outgoing)
    {
        if (!_isWriting && _canManageFinale)
        {
            _replaceTarget = outgoing;
        }
    }

    private Task<ErrorOr<Success>> SubmitReplaceAsync(string incomingBowlerId)
    {
        var request = new ReplaceFinalistRequest
        {
            Id = Id,
            Replacement = new ReplaceFinalistInput
            {
                Version = _version,
                OutgoingBowlerId = _replaceTarget!.BowlerId,
                IncomingBowlerId = incomingBowlerId,
            },
        };
        return SubmitDialogAsync("ReplaceFinalist", ct => SeriesApi.ReplaceFinalistAsync(Id, request, ct),
            "Finalist Replaced", SeriesDisplay.FinalistReplacedMessage, "Replace Failed");
    }

    private void OpenOrder()
    {
        if (!_isWriting && _canManageFinale)
        {
            _isOrderOpen = true;
        }
    }

    private Task<ErrorOr<Success>> SubmitOrderAsync(IReadOnlyList<string> bowlerIds, bool confirmChangeOfficial)
    {
        var request = new SetFinaleOrderRequest
        {
            Id = Id,
            FinishingOrder = new SetFinaleOrderInput { Version = _version, BowlerIds = bowlerIds, ConfirmChangeOfficial = confirmChangeOfficial },
        };
        return SubmitDialogAsync("SetFinaleOrder", ct => SeriesApi.SetFinaleOrderAsync(Id, request, ct),
            "Order Saved", SeriesDisplay.OrderSavedMessage, "Save Order Failed");
    }
}
```
`_champion` is written as a property above; name it `Champion` in the final code, here and in the markup, to match naming rules.

The two fragments used by the markup, added to `SeriesDetail.razor`'s `@code`:
```razor
private RenderFragment FinalePanel => __builder =>
{
    var advancement = _advancement!;
    var finale = _model!.Finale!;
    <SeriesFinalePanel Finale="@advancement.Finale!"
                       Finalists="@advancement.Finalists"
                       When="@SeriesDisplay.FinaleWhen(finale.Date, finale.StartTime)"
                       Host="@(finale.Host ?? "Host center to be announced")"
                       HasPlacementStage="@(advancement.PlacementStage is not null)"
                       IsPlacementStale="@(advancement.PlacementStage?.IsStale == true)"
                       CanManageFinale="@_canManageFinale"
                       CanMakeOfficial="@_canMakeOfficial"
                       IsBusy="@_isWriting"
                       OnReplace="OpenReplace"
                       OnEnterOrder="OpenOrder"
                       OnMarkOfficial="OpenFinalePayouts" />
};

private RenderFragment OfficialPlacement => __builder =>
{
    var rows = _advancement!.Standings();
    if (_canManagePayouts && _advancement.Paid.Count > 0)
    {
        <button type="button" class="neba-btn neba-btn-secondary series-detail__edit-payouts" disabled="@_isWriting" @onclick="OpenEditPayouts">Edit payouts</button>
    }
    <div class="series-detail__standings">
        <SeriesFinalStandings Rows="@rows" OpenGroups="@_openGroups" OnToggle="ToggleGroup" ChampionBowlerId="@_champion?.BowlerId" />
    </div>
    <div class="series-detail__sum">
        <span>@SeriesDisplay.TotalLabel(_advancement.IsFinaleOfficial || _advancement.Finale is null)</span>
        <span>@SeriesDisplay.TotalPaid(rows)</span>
    </div>
};
```

##### `Series/SeriesDetail.razor.css` (add)
```css
.series-group-title .series-detail__total { margin-left: auto; color: var(--neba-text); }
.series-detail__total b { margin-left: 0.375rem; font: 800 1.125rem var(--neba-font-display); font-variant-numeric: tabular-nums; }
.series-detail__standings { padding: 0; border: 1px solid var(--neba-border); border-radius: var(--neba-radius-lg); }
.series-detail__sum { display: flex; justify-content: space-between; padding: 0.625rem 0.75rem; font-weight: 600; font-variant-numeric: tabular-nums; }
.series-detail__edit-payouts { margin-bottom: 0.75rem; }
.series-detail__warn { background: color-mix(in srgb, var(--neba-warning) 12%, transparent); color: color-mix(in srgb, var(--neba-warning) 75%, black); border-radius: var(--neba-radius); padding: 0.625rem 0.75rem; font-size: 0.875rem; }
.series-detail__warn a { color: inherit; font-weight: 600; text-decoration: underline; }
.dark .series-detail__warn { color: color-mix(in srgb, var(--neba-warning) 55%, white); }
.series-detail__cleared { padding-left: 1.25rem; list-style: disc; }
```
Dialog content sits outside `.series-detail`, so the warn and list rules use theme tokens only.

##### `Series/PrizeFundFormModel.cs` (new)
```csharp
namespace Neba.Website.Server.Series;

public sealed class PrizeFundRowModel
{
    public required int Position { get; init; }
    public string Text { get; set; } = string.Empty;
    public string? PaidTo { get; init; }
    public decimal? PaidAmount { get; init; }
    public string? Error => PayoutAmountText.Error(Text);
}

public sealed class PrizeFundFormModel
{
    public const int MaxPosition = 200;
    public List<PrizeFundRowModel> Rows { get; } = [];
}
```

##### `Series/SeriesPrizeFund.razor` (new)
```razor
@page "/series/{Id}/prize-fund"
@using Neba.Api.Contracts.Security
@using Neba.Api.Contracts.Series
@using Neba.Api.Contracts.Series.EditPrizeFund
@using Neba.Api.Contracts.Series.GetPrizeFund
@using Neba.Website.Server.Services
@implements IDisposable
@rendermode @(new InteractiveServerRenderMode(prerender: false))

@inject ApiExecutor ApiExecutor
@inject ISeriesApi SeriesApi
@inject NavigationManager Navigation
@inject ToastService ToastService

<PageTitle>Prize Fund - BowlNEBA</PageTitle>

<AuthorizeView Policy="@Permissions.ManagePayouts.PolicyName" Context="authContext">
    <Authorized>
        <div class="page-title-bar">
            <div class="page-title-inner">
                <h1>Prize fund</h1>
                <p>@_seriesName</p>
            </div>
            <div class="page-title-help"><HelpButton DocName="series-payouts" Light="true" /></div>
        </div>

        <div class="prize-fund">
            <a href="@SeriesHref" class="neba-link">Back to the Series</a>

            @if (_notFound)
            {
                <p>This Series doesn't exist. It may have been deleted.</p>
            }
            else if (_loadError is not null)
            {
                <NebaAlert Severity="NotifySeverity.Error" Title="Unable to load the prize fund" Message="@_loadError" />
                <button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadAsync">Retry</button>
            }
            else if (_editContext is null)
            {
                <NebaSkeletonLoader Type="SkeletonType.Card" />
            }
            else
            {
                <p>Set what each position pays. A blank amount is not set. Enter 0 to pay nothing. Changes here do not change saved payouts; correct those with Edit payouts on the Series page.</p>

                @if (_saveError is not null)
                {
                    <div data-testid="prize-fund-error">
                        <NebaAlert Severity="NotifySeverity.Warning" Title="The prize fund was not saved" Message="@_saveError" />
                        @if (_isConflict)
                        {
                            <p>Your amounts are still here.</p>
                            <button type="button" class="neba-btn neba-btn-secondary" @onclick="RequestReloadAsync">Reload prize fund</button>
                        }
                    </div>
                }

                <EditForm EditContext="_editContext" OnSubmit="SaveAsync">
                    @if (_model.Rows.Count == 0)
                    {
                        <p>No positions yet.</p>
                    }

                    @foreach (var group in Groups)
                    {
                        @if (group.Title is not null)
                        {
                            <h2 class="prize-fund__group">@group.Title</h2>
                        }
                        <table class="neba-table prize-fund__table" aria-label="@(group.Title ?? "Prize fund")">
                            <thead><tr><th scope="col">Position</th><th scope="col">Amount</th><th scope="col">Paid to</th></tr></thead>
                            <tbody>
                                @foreach (var row in group.Rows)
                                {
                                    var position = row.Position;
                                    <tr @key="position">
                                        <td>@position.ToOrdinal()</td>
                                        <td>
                                            <span class="prize-fund__money">
                                                $<input @ref="_inputs[position]" class="neba-input" inputmode="decimal" placeholder="Not set"
                                                        value="@row.Text" aria-label="@("Amount for " + position.ToOrdinal())"
                                                        aria-invalid="@(row.Error is null ? "false" : "true")"
                                                        @oninput="@(e => HandleInput(row, e))" />
                                            </span>
                                            @if (row.Error is not null)
                                            {
                                                <span class="prize-fund__error">@row.Error</span>
                                            }
                                            @if (IsBeyondField(position))
                                            {
                                                <span class="prize-fund__hint">Beyond the Placement field; ignored.</span>
                                            }
                                        </td>
                                        <td>
                                            @if (row.PaidAmount is { } paid)
                                            {
                                                @row.PaidTo
                                                <span class="prize-fund__paid">Paid @SeriesDisplay.Money(paid)</span>
                                            }
                                            else
                                            {
                                                <span class="prize-fund__hint">Not paid yet</span>
                                            }
                                        </td>
                                    </tr>
                                }
                            </tbody>
                        </table>
                    }

                    <button type="button" class="neba-btn neba-btn-secondary prize-fund__add" disabled="@(NextPosition > PrizeFundFormModel.MaxPosition)" @onclick="AddPosition">Add position</button>

                    <div class="prize-fund__foot">
                        <span class="prize-fund__sum" data-testid="prize-fund-sum">@Summary</span>
                        <button type="button" class="neba-btn neba-btn-secondary" @onclick="@(() => Navigation.NavigateTo(SeriesHref))">Cancel</button>
                        <button type="submit" class="neba-btn neba-btn-primary" disabled="@_isSaving">@(_isSaving ? "Saving..." : "Save prize fund")</button>
                    </div>
                </EditForm>

                <DirtyFormGuard IsDirty="@_isDirty" />

                <ConfirmActionModal IsOpen="@_isReloadConfirmOpen" Title="Discard unsaved changes?"
                                    Message="Reloading replaces what you typed with the saved prize fund."
                                    ConfirmLabel="Reload" BusyLabel="Reloading..."
                                    OnConfirm="LoadAsync" OnCancel="@(() => _isReloadConfirmOpen = false)" />
            }
        </div>
    </Authorized>
    <NotAuthorized>
        <p class="neba-content-wrapper">You don't have permission to manage this prize fund.</p>
    </NotAuthorized>
</AuthorizeView>

@code {
    private sealed record RowGroup(string? Title, IReadOnlyList<PrizeFundRowModel> Rows);

    [Parameter, EditorRequired]
    public string Id { get; set; } = string.Empty;

    private PrizeFundFormModel _model = new();
    private EditContext? _editContext;
    private readonly Dictionary<int, ElementReference> _inputs = [];
    private string? _loadedId;
    private string _seriesName = string.Empty;
    private int _version;
    private int _expected;
    private int? _finalistCount;
    private int? _focusPosition;
    private bool _notFound;
    private bool _isDirty;
    private bool _isSaving;
    private bool _isConflict;
    private bool _isReloadConfirmOpen;
    private string? _loadError;
    private string? _saveError;

    private string SeriesHref => "/series/" + Id;
    private int NextPosition => _model.Rows.Count == 0 ? 1 : _model.Rows.Max(r => r.Position) + 1;

    private string Summary
    {
        get
        {
            var set = _model.Rows.Where(r => PayoutAmountText.Parse(r.Text) is not null).ToList();
            return set.Count.ToString(DisplayCulture.English) + " of " + _model.Rows.Count.ToString(DisplayCulture.English)
                + " set, " + SeriesDisplay.Money(set.Sum(r => PayoutAmountText.Parse(r.Text)!.Value));
        }
    }

    private IEnumerable<RowGroup> Groups
    {
        get
        {
            if (_model.Rows.Count == 0)
            {
                return [];
            }

            if (_finalistCount is not { } count)
            {
                return [new RowGroup(null, _model.Rows)];
            }

            RowGroup[] groups =
            [
                new("Finalists, paid when the Finale is Official", [.. _model.Rows.Where(r => r.Position <= count)]),
                new("Paid when the Placement round is Official", [.. _model.Rows.Where(r => r.Position > count)]),
            ];
            return groups.Where(g => g.Rows.Count > 0);
        }
    }

    private bool IsBeyondField(int position) => _expected > 0 && position > _expected;

    protected override async Task OnParametersSetAsync()
    {
        if (_loadedId != Id)
        {
            _loadedId = Id;
            await LoadAsync();
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusPosition is { } position && _inputs.TryGetValue(position, out var input))
        {
            _focusPosition = null;
            await input.FocusAsync();
        }
    }

    public void Dispose() => Unsubscribe();

    private void Unsubscribe()
    {
        if (_editContext is not null)
        {
            _editContext.OnFieldChanged -= HandleFieldChanged;
        }
    }

    private async Task LoadAsync()
    {
        Unsubscribe();
        _editContext = null;
        _notFound = false;
        _loadError = null;
        _saveError = null;
        _isConflict = false;
        _isDirty = false;
        _isReloadConfirmOpen = false;

        var series = await ApiExecutor.ExecuteAsync("SeriesApi", "GetSeries", ct => SeriesApi.GetSeriesAsync(Id, ct));
        if (series.IsError)
        {
            SetLoadError(series.FirstError);
            return;
        }

        var fund = await ApiExecutor.ExecuteAsync("SeriesApi", "GetPrizeFund", ct => SeriesApi.GetPrizeFundAsync(Id, ct));
        if (fund.IsError)
        {
            SetLoadError(fund.FirstError);
            return;
        }

        _seriesName = series.Value.Name;
        _version = fund.Value.Version;
        _expected = fund.Value.ExpectedPositionCount;
        _finalistCount = fund.Value.FinalistCount;
        _model = BuildModel(fund.Value);
        _editContext = new EditContext(_model);
        _editContext.OnFieldChanged += HandleFieldChanged;
    }

    private void SetLoadError(ErrorOr.Error error)
    {
        _notFound = error.Type == ErrorOr.ErrorType.NotFound;
        _loadError = _notFound ? null : error.Description;
    }

    private static PrizeFundFormModel BuildModel(PrizeFundResponse response)
    {
        var saved = response.Positions.ToDictionary(r => r.Position);
        var last = Math.Max(response.ExpectedPositionCount, saved.Count == 0 ? 0 : saved.Keys.Max());
        var model = new PrizeFundFormModel();
        model.Rows.AddRange(Enumerable.Range(1, last).Select(position =>
        {
            var row = saved.GetValueOrDefault(position);
            return new PrizeFundRowModel
            {
                Position = position,
                Text = PayoutAmountText.Format(row?.Amount),
                PaidTo = row?.Payout?.BowlerName,
                PaidAmount = row?.Payout?.Amount,
            };
        }));
        return model;
    }

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs e) => _isDirty = true;

    private void HandleInput(PrizeFundRowModel row, ChangeEventArgs e)
    {
        row.Text = e.Value?.ToString() ?? string.Empty;
        _editContext!.NotifyFieldChanged(new FieldIdentifier(row, nameof(PrizeFundRowModel.Text)));
    }

    private void AddPosition()
    {
        var position = NextPosition;
        if (position > PrizeFundFormModel.MaxPosition)
        {
            return;
        }

        _model.Rows.Add(new PrizeFundRowModel { Position = position });
        _focusPosition = position;
        _isDirty = true;
    }

    private Task RequestReloadAsync()
    {
        if (_isDirty)
        {
            _isReloadConfirmOpen = true;
            return Task.CompletedTask;
        }

        return LoadAsync();
    }

    private async Task SaveAsync()
    {
        if (_isSaving)
        {
            return;
        }

        if (_model.Rows.FirstOrDefault(r => r.Error is not null) is { } invalid)
        {
            _focusPosition = invalid.Position;
            return;
        }

        _isSaving = true;
        _saveError = null;
        _isConflict = false;

        var request = new EditPrizeFundRequest
        {
            Id = Id,
            PrizeFund = new EditPrizeFundInput
            {
                Version = _version,
                Amounts = [.. _model.Rows.Where(r => PayoutAmountText.Parse(r.Text) is not null)
                    .Select(r => new SeriesPrizeInput { Position = r.Position, Amount = PayoutAmountText.Parse(r.Text)!.Value })],
            },
        };

        var result = await ApiExecutor.ExecuteAsync("SeriesApi", "EditPrizeFund", ct => SeriesApi.EditPrizeFundAsync(Id, request, ct));
        _isSaving = false;

        if (result.IsError)
        {
            if (result.FirstError.Type is ErrorOr.ErrorType.Conflict or ErrorOr.ErrorType.Validation)
            {
                _isConflict = result.FirstError.Type == ErrorOr.ErrorType.Conflict;
                _saveError = result.FirstError.Description;
            }
            else
            {
                ToastService.Show("Save Failed", result.FirstError.Description, NotifySeverity.Error);
            }

            return;
        }

        ToastService.Show("Prize Fund Saved", "Prize fund saved.", NotifySeverity.Success);

        // Let the guard see IsDirty=false before navigating.
        _isDirty = false;
        StateHasChanged();
        await Task.Yield();
        Navigation.NavigateTo(SeriesHref);
    }
}
```
`Series/SeriesPrizeFund.razor.css`
```css
.prize-fund { max-width: 45rem; margin: 0 auto; padding: 1rem; }
.prize-fund__group { margin: 2rem 0 0.75rem; font: 700 1.125rem var(--neba-font-display); }
.prize-fund__table { table-layout: fixed; }
.prize-fund__table th:nth-child(1) { width: 20%; }
.prize-fund__table th:nth-child(2) { width: 40%; }
.prize-fund__money { display: flex; align-items: center; gap: 0.375rem; }
.prize-fund__money input { width: 8rem; text-align: right; font-variant-numeric: tabular-nums; }
.prize-fund__money input[aria-invalid="true"] { border-color: var(--neba-accent-red); }
.prize-fund__error { display: block; font-size: 0.8125rem; color: var(--neba-accent-red); }
.prize-fund__hint { display: block; font-size: 0.8125rem; color: var(--neba-text-muted); }
.prize-fund__paid { display: block; font-size: 0.78125rem; font-weight: 600; color: color-mix(in srgb, var(--neba-success) 75%, black); }
.dark .prize-fund__paid { color: color-mix(in srgb, var(--neba-success) 55%, white); }
.prize-fund__add { margin-top: 0.75rem; }
.prize-fund__foot { position: sticky; bottom: 0; display: flex; flex-wrap: wrap; gap: 0.5rem; align-items: center; margin-top: 1rem; padding: 0.75rem 0; background: var(--neba-bg); border-top: 1px solid var(--neba-border); }
.prize-fund__sum { margin-right: auto; font-weight: 600; font-variant-numeric: tabular-nums; }
@media (max-width: 767px) {
    .prize-fund__sum { flex-basis: 100%; }
    .prize-fund__foot .neba-btn { flex: 1; }
    .prize-fund__money input { width: 5rem; }
}
```

### Help

New `docs/help/series-payouts.md` (buttons on the prize fund page and Finale panel). Update `series-advancement.md`: Mark official, Recompute, what visitors see, Placement Round, who can do what, screenshots.

### Tests

bUnit under `tests/Neba.Website.Tests/Series`, in commit order:

1. Hidden finalists (`SeriesAdvancersTests`).
2. `ConfirmActionModal` new parameters.
3. View models and mapping (`SeriesAdvancementMappingTests`, `SeriesMappingExtensionsTests`).
4. Display text and money (`SeriesAdvancementDisplayTests`).
5. Amount column (`SeriesAdvancementOutputTests`).
6. Prize Fund page load (new `SeriesPrizeFundPageTests`).
7. Prize Fund page save (new `SeriesPrizeFundSaveTests`).
8. Header link only with `ManagePayouts`.
9. Mark official dialog, with overrides and the total warning (`SeriesMakeOfficialTests`); 10. Recompute dialog (`SeriesRecomputeTests`).
9a. Edit payouts (new `SeriesEditPayoutsTests`).

Each changed pop-up also has a test that Cancel asks to discard, and that an unchanged one closes at once.
11. Finale panel; 12. Replace modal; 13. Order modal; 14. Mark Finale official (new `SeriesFinaleOfficialTests`).
15. `SeriesPayoutList`; 16. standings and champion banner; 17. public wiring; 18. admin wiring (a Tournament Director sees amounts but no prize fund link).

Factories: check the Phase 1 response factories exist; new `PayoutAmountsFormModelFactory`; extend `PositionViewModelFactory` and `SeriesAdvancementViewModelFactory`; new `PrizeFundFormModelFactory`, `PrizeFundRowModelFactory`, `AdvancementFinaleViewModelFactory` (`SeriesFinaleViewModelFactory` is taken), `SeriesStandingViewModelFactory`, `SeriesChampionViewModelFactory` (names follow the types).

Likely to break: `SeriesDetailHost` (add `ManageFinale`, `ManagePayouts` to the sign-in helpers; Tournament Director gets `ManageFinale` only); `SeriesAdvancersTests` (table counts); `SeriesAdvancementOutputTests` (exact headers); `SeriesAdvancementDisplayTests`; `SeriesRecomputeTests` reads the modal's first `<p>` exactly; `Advancers_ShouldNotLoad_ForEditSeriesHolder` (the admin page now calls `/advancers`).

Playwright (new `tests/e2e/SeriesPayouts.spec.ts` unless noted):

- E1 prize fund page save survives reload. E2 mocked 409 keeps input, dirty leave prompt, no access without permission.
- E3 (in `SeriesAdvancement.spec.ts`) Mark Placement official refused for missing amounts, then succeeds with a tie split (two amounts changed), then Edit payouts corrects one.
- E4 replace, enter order by keyboard, mark official. E5 change an Official order; Recompute lists what it clears.
- E6 anonymous: each public state, groups open and close, no-Finale champion, one phone-width test.

Mock API: prize fund GET and PUT, `PUT /series/{id}/payouts`, `amounts` on both mark routes, and the three Finale routes (204, version 409, handled before the generic `PUT /series/` branch); extend `ADV_PATH`, `isAdvancementWriteRoute`; position fields; state for the prize fund, payouts and Finale Official; `handleMakeOfficial` saves payouts or 409s; `handleRecompute` clears; fixtures for partial amounts, Placement Official with Finale, Finale Official and no Finale. Check `Series.spec.ts` and `SeriesAdvancement.spec.ts`.

### Mockups

Static files in `docs/plans/mockups/series-payouts/`. Open them in a browser; the bar at the top switches state. Names and amounts are invented. They use `../series-management/mockup.css`. Reviewed 2026-11-27.

- `public-option-1.html`: the **chosen** public layout, with a Final standings section above the tournament cards. States: Finale Official, Placement Official only, no Finale, before Official.
- `public-option-2.html`: not chosen. Kept for the record; do not build from it.
- `admin.html`: admin Series page with header link, Champion banner, Finale panel, standings inside the Placement card (the chosen admin layout, and the file's default), and the Mark official (editable amounts), Edit payouts, Replace, finishing order, change Official order and Recompute dialogs. Switches between Admin and Tournament Director.
- `prize-fund.html`: the Prize Fund page and its 409 notice.

Also accepted from the mockups: a subtotal on each standings group header, and a bottom bar on the Prize Fund page with "N of M set" and the total beside Cancel and Save.

### Phase 2 notes

**Contract check.** Every field read or sent exists in the Phase 1 draft contracts. `MakeStageOfficialInput.Amounts`, the new position fields, `Finale`, `Champion` and `Amount` are not in the repo yet. Gaps, with nothing invented:
- No bowler last name on `SeriesPositionResponse`. `admin.html` labels buttons "Replace Doyle"; the code uses the full name, because splitting a display name breaks on suffixes.
- `SeriesChampionResponse` has no amount; the UI takes it from the matching advancer row.
- `ApiExecutor` drops error codes, so the UI cannot tell a "busy" 409 from a stale version.

**Plan versus mockups, as drafted.** Where this list differs from the decisions at the top of this phase, the decisions win.


- Amount inputs are text boxes with `@oninput`, not `InputNumber`, because the mockups update totals, errors and button state as you type. The prize fund page still uses an `EditContext` with `OnFieldChanged`.
- `ConfirmActionModal` also gains `ConfirmButtonClass`: the mockups show a blue confirm button, not red.
- Placement not Official: no admin Finale panel or note; the existing date card stays, as in `admin.html`. The plan asks for a note.
- Public page with standings: tournament cards start closed in the "Placement only" state too, as in `public-option-1.html`. The plan turns auto-expand off only with a Champion. Before the Placement Round is Official it works as today.
- No-Finale group title is "All positions" (mockup), not "Final standings" (plan); the section heading already says that.
- Missing-amount text says "set it" (mockup), not "set them" (plan).
- The admin page now opens the Placement card on first load when it is Computed or the result is decided (mockup); today every rail card starts closed.
- Replace uses `NebaAutocomplete` (plan), where `admin.html` draws an always-open list.
- Replacement and finishing-place fields show "(required)" (repo rule); the mockups do not. Table amount inputs use `aria-required` only.
- `FinaleReplaceModal` also has a `DirtyFormGuard`.
- Mockup differs from today's page: the Placement table in `public-option-1.html` has no Finalist column. The code leaves today's table.
- `admin.html` has no state for "Finale but no Placement tournament"; the code follows the plan's note.
- E3 lives in `SeriesPayouts.spec.ts` (it shares that file's fixture), and `SeriesPayoutList` is tested through the pop-up.
- The payout pop-ups pass `OnChanged` to `SeriesPayoutList`: without it the parent never re-renders, so Save stayed disabled (found by E3).
- The Placement card opens on load, so tests and specs that press its expander check `aria-expanded` first.
- Prize Fund "Back to the Series" is a button, not the drafted link: a link leaves without the unsaved-changes prompt (found by E2).
- Edit payouts counts a removed prize amount as zero in the difference warning, as the mockup does.
- Files not in the plan's list: `SeriesStandingViewModel.cs`, `SeriesDetailViewModel.cs` (`SeasonYear`).

**Not drafted as code.**

- `docs/help/series-payouts.md` and the `series-advancement.md` update. Without the first, both new help buttons show "Help content isn't available".
- Tests (the plan lists them). Also expect `SeriesAdvancementMappingTests` to fail where it compares a whole `PositionViewModel`, and any test that reads the advancers mapping as a list.
- Mock API changes are as the plan lists them.

**Not checked.**

- Nothing was compiled, run or viewed in a browser. Likely trouble spots: `@ref` into a dictionary, the `RenderFragment` properties in `@code`, `FormLabel`'s `TargetId` with an expression, `Result`/`Error` name clashes between `ErrorOr` and component members, analyzer warnings.
- `@oninput` with a `value` binding on short number fields under network lag.
- `neba-data-table` on rows that appear when a group opens, its champion highlight on phones, and its light-only phone colors in dark mode (`neba-data-table.css` has no `.dark` rules that I saw).
- `NebaModal` in dark mode, stacked modals (order confirm over order dialog), two or more `DirtyFormGuard`s dirty at once, and the autocomplete inside a modal.
- That finalist positions are always 1 to N, that every payout write bumps `Version`, and that `/advancers` lists the Placement tournament only once Official.
- Existing Series specs and most bUnit files; `series-management/mockup.css`; `public-option-2.html` (not chosen).
- I did not invoke the `dotnet-blazor` skills or consult library docs.

## Commit plan

All commits go on branch `260-feature-series-payouts-payout-schedule-finale-positions-and-earnings-phase-3`. `<Version>` is already 1.4.0, so no version commit. Each commit builds and passes the tests it touches. Each ends with:

```
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
```

The code blocks above show each method in its final form; where a later commit adds a parameter (overrides in commit 8), the earlier commit writes the method without it.

"Tests 4" and the like point at the numbered list under Phase 1 "Tests"; "bUnit 5" and "E1" at the lists under Phase 2 "Tests". Each commit also adds or changes the test factories its types need. API paths are under `src/Neba.Api/`, UI paths under `src/Neba.Website.Server/`.

### Groundwork

1. **Add the Series payouts plan and mockups**
   `docs/plans/series-payouts.md`, `docs/plans/mockups/series-payouts/`.
   Why: the work and its source of truth travel together.

2. **Show hidden finalists on the public Series page**
   `Series/SeriesStageResultsTable.razor` (+css), `SeriesDisplay.InTheFinale` and `YesNo`, bUnit 1.
   Why: the page must handle a finalist with no position before the API hides one.

3. **Add the payout and Finale permissions**
   Contracts `Security/Permission.cs` (both fields above `SeriesAdvancementViewPermissions`), `SecurityRoleSeeder`, Tests 1, `docs/policies/README.md`, `docs/architecture/permission-based-security.md`.
   Why: every later endpoint uses them.

### Data and domain

4. **Add prize fund and payout tables**
   `SeriesPayoutRules`, `SeriesPrize`, `SeriesPayout`, the two definition records, `SeriesPayoutErrors`, the collections and `FinaleOfficialAt` in `Series.Payouts.cs`, `SeriesPosition` edits and the `SameOutput` change that calls the new `ToDraft`, both new configurations and the two changed ones, `AppDbContext`, migration `AddSeriesPayouts`, `AuditingConfiguration`, Tests 2 and 3, entity factories.
   Why: schema alone, with the entities it maps and no behavior that uses them.

5. **Add prize fund read and save**
   `SetPrizeFund`, `FoldTrace` and `AdvanceResult` additions, the new `Include`s in `SeriesAdvancement.RunCoreAsync`, `SeriesPayoutLogMessages`, the positions case in `SeriesAdvancementResultSender`, `GetPrizeFund` and `EditPrizeFund` (contracts, use case folders, two Refit methods), Tests 4, their part of Tests 8 and 10.
   Why: amounts must be settable before anything can pay them.

6. **Pay positions when the Placement Round is Official**
   `SavePayouts`, the `MakeOfficial` payout step, `PlacementCommitments` and `ClearPlacementCommitments`, the Recompute and `EvaluateStage` edits, `ConfirmationRequired` text, cache eviction and payout logs, `MakeReadyStagesOfficial` and the seed helpers it names, both summaries, Tests 5, 7 and 9.
   Why: paying and clearing land together, so no commit can leave payouts behind a reset. Test helpers change here because this rule breaks them.

7. **Count Series payouts in season winnings**
   `GetSeasonStatsQueryHandler`, the DTO comment, Tests 13.
   Why: a small change to a public number, easy to check alone.

8. **Allow overriding amounts at Mark official**
   `SeriesPayoutAmountInput`, the `Amounts` input on `MakeStageOfficial` (contract, validator, command, handler, 403 and 422), `RepeatedMark`, the amount checks, their part of Tests 4a and 8.
   Why: the tie split, separate from the basic pay rule.

9. **Add correcting saved payouts**
   `SetPayoutAmounts`, `EditPayouts` (contracts, use case folder, Refit), rest of Tests 4a, its part of Tests 8 and 10.
   Why: its own endpoint and permission.

10. **Add finalist replacement**
    `ReplaceFinalist` (domain and use case), `SeriesFinaleLogMessages`, Refit, Tests 6 for replacement, its part of Tests 7, 8 and 10.
    Why: one Finale action at a time.

11. **Add the Finale finishing order**
    `SetFinaleOrder` (domain and use case), Refit, Tests 6 for order, its part of Tests 8 and 10.
    Why: as above.

12. **Add marking the Finale official**
    `MakeFinaleOfficial` with `Amounts` (domain and use case), Refit, rest of Tests 6, 8 and 10, Tests 14.
    Why: needs the order, the payout step and the override.

### Reads

13. **Show payouts and the Finale on the admin advancement read**
    `SeriesAdvancementReader`, `GetSeriesAdvancement` DTOs, contracts and mapping, Tests 11, the Verify snapshot, response factories, the new fields in `tests/e2e/mock-api/mock-api-server.ts`.
    Why: the admin page needs these fields; the contract and the mock change together.

14. **Add amounts and the Champion to public standings**
    `GetSeriesAdvancers` (masking, `Amount`, `Champion`), Tests 12, the Verify snapshot, factories, mock API.
    Why: changes what visitors receive, so it can be reviewed alone. Commit 2 already handles it.

15. **Describe payouts in the ubiquitous language**
    `docs/ubiquitous-language.md` as listed under Phase 1 "Docs".
    Why: the API terms are now final.

### Website

16. **Add payout view models, mapping and text**
    `SeriesAdvancementViewModel.cs`, `SeriesStandingViewModel.cs`, `SeriesAdvancersViewModel.cs`, `SeriesDetailViewModel.cs`, `SeriesMappingExtensions.cs`, `SeriesDisplay.cs`, `PayoutAmountsFormModel.cs`, the call sites the new advancers mapping breaks, bUnit 3 and 4.
    Why: shared by every page change that follows; nothing visible yet.

17. **Add the Prize Fund page**
    `SeriesPrizeFund.razor` (+css), `PrizeFundFormModel.cs`, the "Prize fund" header link, bUnit 6, 7 and 8, E1 and E2, prize fund mock routes.
    Why: the first screen an admin needs.

18. **Confirm and override payouts at Mark official**
    `ConfirmActionModal` parameters, `SeriesPayoutList.razor`, the Mark official pop-up and its discard prompt, `SeriesDetail.Finale.razor.cs` (payout dialog part), bUnit 2, 9 and 15, first half of E3, mock `handleMakeOfficial`.
    Why: one pop-up and the list it uses.

19. **List what Recompute clears**
    The Recompute pop-up changes, bUnit 10, mock `handleRecompute`.
    Why: separate behavior, same list component.

20. **Add the Finale panel with finalist replacement**
    `SeriesFinalePanel.razor` (+css) with the Replace action, `FinaleReplaceModal.razor` (+css), handlers, bUnit 11 and 12, replacement mock route.
    Why: the panel's shell and its first action.

21. **Enter the finishing order and mark the Finale official**
    `FinaleOrderModal.razor` (+css), the order and Mark Finale official parts of the panel and handlers, bUnit 13 and 14, E4 and the order half of E5, the two mock routes.
    Why: finishes the Finale flow.

22. **Show final standings and the Champion**
    `SeriesFinalStandings.razor` (+css), `SeriesChampionBanner.razor` (+css), the public section and the admin Champion in `SeriesDetail.razor`, collapse state, bUnit 16 and 17, E6 and the Recompute half of E5, standings mock fixtures.
    Why: what visitors see.

23. **Show standings in the admin Placement card and edit payouts**
    `SeriesStageOutput.razor` (+css), `EditPayoutsModal.razor`, handlers, bUnit 5, 9a and 18, rest of E3, the `PUT /series/{id}/payouts` mock route.
    Why: the admin half of the standings, and the one action that lives there.

24. **Add Series payouts help**
    `docs/help/series-payouts.md` (new), `docs/help/series-advancement.md`, screenshots (`help-documentation` skill).
    Why: screenshots need the finished pages.
