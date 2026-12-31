# Tournament Portal: prize and award list (#317)

Staff record a tournament's side prizes in the Tournament Portal, and the website makes the list of every prize paid, as a public PDF and a staff-only copy for USBC.

## Implementing this plan

Build this in one session, with no subagents. The pull request goes to `release/v1.6.0`. The file is over 4,000 lines: do not read it whole.

**Read first, in order:** this section; "Decisions locked in during scoping" (with "Open items"); "Defaults taken" and the "Tests" list under Phase 1; "Commit plan"; "Notes from the code drafts" and "Notes from the page code draft"; then only the sections your commit needs.

**When two parts disagree:** decisions, then the report mockup for how a PDF looks, then notes, then code, then issue #317 and older docs. The page mockup shows layout; where the page code and it differ, "Notes from the page code draft" says so and the code wins. The repo wins over the plan on an existing name: use it and fix the plan.

**State of the drafts:** nothing has been compiled or run, and no migration generated. Some bodies are described, not written (see "Notes from the code drafts"). Production data was not checked.

**For each commit:**
1. Read its entry in the commit plan and the sections in the table below.
2. Make the changes and their tests.
3. Run `dotnet build`, then only that area's tests, for example `dotnet test --filter-trait "Component=Tournaments"`; bUnit tests are in `tests/Neba.Website.Tests`; browser tests run with `npm run test:e2e`. Show failures, not whole logs.
4. If the code had to differ from the plan, update the plan.
5. Stage files by name, commit with the entry's subject and the session's attribution lines, and tick its box.

Run the full suite once, after commit 16.

**Do not:** spawn subagents; add an API feature flag; change the management software; add teams to the website; build the money breakdown (#318), the USBC form figures (#319), the ball raffle draw (#408) or Champions entry tracking (#409); track ball values.

**Before specific commits:**
- Commit 1: bring the branch up to date with `release/v1.6.0` first.
- Commit 6: `dotnet ef` needs the local stack's database settings (`.claude/skills/add-ef-migration`).
- Commit 11: ImageSharp needs `sixlabors.lic` only for Release builds. The report mockup is what to build. The product owner has sent it to the Tournament Director; ask whether changes came back before opening the pull request, not before building.

**Commit to section map** (headings as written below):

| Commit | Sections |
| --- | --- |
| 1 | None |
| 2 | Permission; Permission and seeder |
| 3 | Shared qualifying order |
| 4 | Domain: ids and enums; TournamentSidePrize; input, facts and event; TournamentPrizeList; errors; Title order; Contracts (the four constant classes only) |
| 5 | Suggester; First-out suggestion; Tournament types |
| 6 | Code draft: database; TournamentArtifact changes |
| 7 | Season winnings; input, facts and event |
| 8 | YearlyEarningsReader sections; GetBowlerYearlyEarnings; from Phase 2, E2E mock (the `mock-tax-reporting.ts` part) and Earnings page (the factory note) |
| 9 | Entry count; PrizeListReader; PrizeListModelBuilder; Fields the page needs; Title order (`LoadWinnersAsync`) |
| 10 | Use cases GetPrizeList and SavePrizeList; Fields the page needs; Contracts |
| 11 | PrizeListWriter; Use case MakePrizeList; PDF; Mockups |
| 12 | Phase 2: The page, Code draft: UI (all but the last two parts), Behavior, Phone and accessibility, Phase 2 Tests |
| 13 | Earnings page: side prize list |
| 14 | E2E mock; Phase 2 Tests |
| 15 | Docs; Also |
| 16 | None |

**Mockups:** `docs/plans/mockups/tournament-prize-list/prize-list.html` (commit 12) and `reports.html` (commit 11). Both have one view each; there are no alternatives to choose from.

**Progress:** tick the boxes in "Commit plan" and resume at the first unticked one.

## Decisions locked in during scoping

All confirmed by the product owner on 2026-12-30. Where these differ from #317 or D-68 in `docs/design/tournament-portal/README.md`, these **supersede** them.

### Place prizes

- Place, prize money and points come from `TournamentResult`, synced from the management software (the Software). Corrections are made in the Software and reach the website through its "Sync Tournament Results" action. The website does not edit them.
- The Software's paste-in adds $75 and 5 points to the high qualifier's result. The list shows that bowler's place prize as recorded money less $75, with the $75 on its own line. No points are added.
- The amount is editable on the page and starts at $75. The place line subtracts whatever is entered, so staff who change it must change the bowler's money in the Software to match; the page says so. The high qualifier amount never counts in 1099 totals. Where text below says $75, read the entered amount.
- The page warns when the high qualifier's recorded money is under the high qualifier amount.
- In team events each partner gets the $75.

### High qualifier

- The number 1 seed: top qualifying score, ties broken by the website's seeding order (total, high game, next highest games, name). It is never shared.
- Filled in from squad scores for singles. Staff can change it. Staff pick the partners by hand in team events.

### High side cut

- One cash prize per tournament across all side cuts combined. *Supersedes* #317's one per side cut.
- Default winner: the best qualifying score among side cut bowlers who are out of the money (no place money, not in match play) and did not get the first-out ball.
- Staff enter the total prize and can pick anyone else. The page lists every side cut bowler out of the money with score and side cut.
- A tie splits the total, each share rounded up to a whole dollar ($51 ten ways is $6 each). The page shows the split. *Supersedes* any text below where staff type each winner's amount.
- The raffle winner can also win it.
- Team events have no side cuts.
- The Software does not record this prize anywhere, so the website is its only record.

### Balls

- Each tournament gives two: one to the first bowler out of the money and one by raffle. #317's "ball by score" and "first out" are the same ball.
- The USBC copy leaves balls out; only the public list shows them.
- A winner gets a certificate. No value is stored. *Supersedes* "each with the ball's value": NEBA has never reported a value to USBC, because the bowler picks the ball and NEBA cannot know it.
- Staff can add more than two, for a tie or any other reason.
- A ball tie is broken by high game.
- Doubles: no raffle. Each partner on the first team out gets a certificate. Trios and Baker: no balls.
- Team events have no defaults. Staff pick.
- First-out ball goes first: a bowler who gets it does not also get the high side cut by default.

### Missed roll call

The website has no record of roll call. It suggests from what happened (match play and place money) and staff correct it. A is a side cut bowler who made the finals and misses roll call, B the first at-large bowler out, C the next bowler in A's side cut pool.

| How A got in | Takes the spot | Gets the first-out ball |
|---|---|---|
| Squad cut or at large | B | A |
| Side cut, C available | C | B |
| Side cut, nobody left in the pool | B | The bowler right behind B |

A can win the high side cut after missing roll call if A did not get the ball. Side cuts that share a priority are one pool.

### Money, SMART and 1099

- High side cut cash counts in 1099-MISC yearly earnings, unless marked SMART. Balls never count.
- All side cash (high side cut, unused entry, team title entry) counts in a bowler's season winnings, SMART included, as SMART place money does. Balls never count. There is no youth side cut today, though a bowler under 18 can be in the Women side cut.
- The Tournament of Champions entry line shows only for tournaments that earn a title (`Tournament.TitleEligible`). Each winner gets one (two in doubles, three in trios). See "Tournament of Champions entry" below.
- SMART: a tick beside each cash prize won by a bowler under 18 on the tournament's end date, ticked to start. On a place prize it is the existing `TournamentResult.IsScholarship`, the same mark the tax earnings page sets.
- The public list marks SMART prizes, as today's printout does.
- 2026 tournaments are entered through the same page, and their lists are made with it. All 2026 high side cut winners are under the $2,000 threshold.

### Tournament of Champions entry

- Only a title-earning tournament gives one. Each winner gets one (two in doubles, three in trios), youth winners included.
- It pays for the next Tournament of Champions held after the win. A Tournament of Champions title pays toward the one after it.
- A further title before that event pays cash instead. **One-bowler events:** staff add it to that bowler's first place money in the Software, so 1099 totals and season winnings already hold it. The website only splits it onto its own line and never adds it again.
- **Team events:** the Software does not include it. The website records it for each partner owed it, and it counts in season winnings, and in 1099 totals unless marked SMART (its own flag). 2026 is the same. The later prize fund work must account for it.
- The Software money never includes the free entry, which is not 1099 income.
- The split amount defaults to the entry fee of the latest Tournament of Champions on the website. Staff can change it.
- In one-bowler events a youth winner's cash follows the place prize's SMART mark.
- A paid registration uses the entry, even if the holder never bowls: it counts toward entries and cuts, with no refund. A refund deletes the registration, which leaves the entry unused.
- An unused entry that is not paid out goes into that Tournament of Champions' prize fund. #318's money breakdown must count it there. Staff may pay it as cash, only on that Tournament of Champions' prize list. The Software does not hold it, so it counts in season winnings, and in 1099 totals unless marked SMART.
- Tracking entries and using them at registration is #409 (v1.10.0).

### Permission

One new permission, "Manage prize list", held by Tournament Director, Manager, Admin and Webmaster. It covers seeing the page, side prizes, SMART, and making both copies. Holders can therefore change a youth bowler's 1099 total without access to the tax pages.

### Quality targets

- One tournament at a time, at most a few hundred bowlers. No paging or caching.
- Two people editing: the last save wins. Change history shows who saved what.
- USBC IDs appear only on the staff-only USBC copy.
- If making the list fails, show an error and keep the previous saved copy. Saving does not depend on making the list.
- Side prizes are kept as long as tournament results are.

### Confirmed screen flow

A "Prize list" page in the Tournament Portal, open for entry once the tournament is completed and results have arrived.

1. High qualifier, filled in, with the amount ($75 to start).
2. High side cut, with the candidate list.
3. Balls: two rows to start (first out, raffle), and **Add a ball**.
4. Place prizes, shown only: place, bowler, qualifying total, points, money.
5. SMART ticks.
6. Save, with a warning on leaving with unsaved changes.
7. **Make prize list**: one button makes both copies and saves them as tournament artifacts. The page shows when they were made and warns if anything changed since.

Any workbook printout already uploaded for a 2026 tournament is deleted by hand.

### Out of scope

- Teams on the website (a later release brings over the team table).
- Drawing the raffle from reservations: #408.
- Setting the prize for each place (prize fund).

### Printed lists

- Public place columns: Place, Bowler, Qualifying, Points, Prize. Money paid in place of a Champions entry prints as "ToC Entry Paid out $x"; a held entry prints as "+ ToC Entry".
- USBC place columns: Place, Bowler, USBC ID, Total Pins, Games, Prize. Total Pins and Games count every game bowled, re-entries and match play included, with no roll-off scores. The prize is one amount with entry cash added in; a held entry is not shown.
- The USBC copy has the USBC logo centered above the tournament name, legal names, and no bowling balls.
- Defaults taken (correct any): side prizes on the USBC copy keep the Score column; "SMART" prints on both copies; the high side cut total starts at $50; the "Unused entries" section on the page has no mockup.

### Open items (2026-12-30)

- **Money breakdown on both copies.** The public list and the USBC copy both need the tournament's income and expenses (entries, added money, lineage, per-entry expenses, prize fund). #318 (v1.6.0) owns this and adds it to these two PDFs; this plan does not build it. The USBC copy is not complete until it does. When #318 adds it, the breakdown must go into the saved copy's fingerprint. Keep `PrizeListDocument` able to take another section after the side prizes.
- **The USBC copy helps fill in USBC's online form.** Staff type that form by hand, so the USBC copy should end up showing its figures (#319: entries, cash awards, trophies and awards, scholarship winnings, added money received) and the #318 breakdown. #318 and #319 own this; this plan does not build it.
- **A held Tournament of Champions entry has a money value** (confirmed 2026-12-30: the $125 between prizes listed and the prize fund on the October 2026 sheet). #318 counts it in prizes paid and #319 reports it as a non-cash award. It stays off the USBC copy's place lines. #318 must work it out from the Champions entry fee, as `PrizeListReader`'s `titleCashAmount` does, and decide whether to store it so a later fee change does not move an old tournament's figures.
- **Tournament Director's input** on the report mockups and the breakdown is pending.

## Phase 1: API

Paths are under `src/Neba.Api/` unless stated. No management software change.

### Defaults taken (correct any)

- Side prizes live in their own aggregate, one `TournamentPrizeList` per tournament, so "never saved" (show suggestions) differs from "saved with no winner". `Tournament` is unchanged, apart from place SMART through `SetResultScholarship`.
- Nothing is stored until the first save. After that the saved rows count, including their absence.
- Two more kinds: `TitleEntryCash` (second-title cash: in one-bowler events a split of place money, never counted again, SMART follows the result; in team events extra money that counts, with its own SMART flag) and `UnusedEntry` (only on a Tournament of Champions, counts in earnings, own SMART flag).
- Each row stores `CountsAsEarnings`, set by the domain: true for high side cut, unused entry and team title entry cash; false for high qualifier, balls and one-bowler title entry cash. The earnings queries filter on it and on SMART, with no tournament type logic in SQL.
- The high qualifier row stores the entered amount (75 to start). It never counts in 1099 totals (it is already in the result's money), and its SMART follows the result's mark.
- No feature flag in the API (D-87 and D-111 set that for portal work).
- Making the list before any save is refused: "Save the prize list first".
- Where there is no finals cut (Invitational, Masters, Youth, Tournament of Champions from 2027, missing ratio), first out is still suggested from scores and match play, without the missed-roll-call rule.
- Team events: the header counts finalist teams; qualifying totals show only where a bowler has scores.
- The header's lane pattern is each pattern's name and length.
- A place prize's SMART box shows the stored mark. A bowler under 18 on January 1 who already has the mark keeps the box.
- Deceased bowlers stay as winners. Pickers list this tournament's bowlers.
- Deleting a tournament deletes its prize list. A bowler with a side prize cannot be deleted.

### First-out suggestion

The best bowler by seeding order with no place money and not in match play, leaving out anyone who reached the finals only through a side cut (`FinalsPoolMark.SideCutOnly`). This gives all three rows of the roll call table. The high qualifier's money counts as place money only above the high qualifier amount.

### Tournament types

| Type | Suggestions | Side cuts | Balls |
|---|---|---|---|
| Singles, Non-Champions, Senior, Women, Senior / Women (2026 on) | All, using the finals cut | Yes | Any reason |
| Tournament of Champions 2026 | All | If it has any | Any reason |
| Other one-bowler formats, and Tournament of Champions from 2027 | From scores and match play | If any | Any reason |
| Doubles, Over/Under 50 and 40 Doubles | Title entry cash only | None | No raffle |
| Trios, Baker | Title entry cash only | None | None |

### Code draft: database

#### `Database/Configurations/TournamentPrizeListConfiguration.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TournamentPrizeListConfiguration
    : IEntityTypeConfiguration<TournamentPrizeList>
{
    internal const string ForeignKeyName = "tournament_prize_list_id";

    public void Configure(EntityTypeBuilder<TournamentPrizeList> builder)
    {
        // Financial: holds 1099 amounts.
        builder.ToTable("tournament_prize_lists", AppDbContext.FinancialSchema);

        builder.ConfigureShadowId();

        builder.Property(list => list.Id)
            .IsUlid();

        builder.HasAlternateKey(list => list.Id);

        builder.Property(list => list.TournamentId)
            .IsUlid("tournament_id")
            .IsRequired();

        builder.Property(list => list.HighSideCutTotal)
            .HasPrecision(6, 2);

        builder.ToTable(table => table.HasCheckConstraint(
            "ck_tournament_prize_lists_high_side_cut_total", "high_side_cut_total > 0"));

        builder.Property(list => list.SavedAtUtc)
            .IsRequired();

        builder.HasOne<Tournament>()
            .WithMany()
            .HasForeignKey(list => list.TournamentId)
            .HasPrincipalKey(tournament => tournament.Id)
            .OnDelete(DeleteBehavior.Cascade);

        // One list per tournament.
        builder.HasIndex(list => list.TournamentId)
            .IsUnique();

        builder.HasMany(list => list.SidePrizes)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(list => list.SidePrizes)
            .HasField("_sidePrizes")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
```

#### `Database/Configurations/TournamentSidePrizeConfiguration.cs` (new)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TournamentSidePrizeConfiguration
    : IEntityTypeConfiguration<TournamentSidePrize>
{
    public void Configure(EntityTypeBuilder<TournamentSidePrize> builder)
    {
        // The numbers are SidePrizeKind and BallPrizeReason values.
        // Kinds: 1 high qualifier, 2 high side cut, 3 ball, 4 title entry cash, 5 unused entry.
        builder.ToTable("tournament_side_prizes", AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_tournament_side_prizes_kind_known", "kind IN (1, 2, 3, 4, 5)");
            table.HasCheckConstraint("ck_tournament_side_prizes_ball_reason_known", "ball_reason IN (1, 2, 3)");
            table.HasCheckConstraint(
                "ck_tournament_side_prizes_ball_reason_for_ball", "(kind = 3) = (ball_reason IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_tournament_side_prizes_amount_for_cash",
                "CASE WHEN kind = 3 THEN amount IS NULL ELSE amount IS NOT NULL AND amount > 0 END");
            // Title entry cash (4) goes either way: the domain decides by team size.
            table.HasCheckConstraint(
                "ck_tournament_side_prizes_counts_as_earnings",
                "(kind NOT IN (2, 5) OR counts_as_earnings) AND (kind NOT IN (1, 3) OR NOT counts_as_earnings)");
            // Only a prize that counts has its own SMART mark; the others follow the result's.
            table.HasCheckConstraint(
                "ck_tournament_side_prizes_scholarship_only_when_counted",
                "NOT is_scholarship OR counts_as_earnings");
        });

        builder.ConfigureShadowId();

        builder.Property(prize => prize.Id)
            .IsUlid();

        builder.HasAlternateKey(prize => prize.Id);

        builder.Property<int>(TournamentPrizeListConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(prize => prize.Kind)
            .IsRequired();

        builder.Property(prize => prize.BallReason);

        builder.Property(prize => prize.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(prize => prize.Amount)
            .HasPrecision(6, 2);

        builder.Property(prize => prize.CountsAsEarnings)
            .IsRequired();

        builder.Property(prize => prize.IsScholarship)
            .IsRequired()
            .HasDefaultValue(false);

        // NoAction: a prize is money history, so deleting a bowler must not remove it.
        builder.HasOne(prize => prize.Bowler)
            .WithMany()
            .HasForeignKey(prize => prize.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.NoAction);

        // The filtered indexes below cover only some rows, so both foreign keys keep their own.
        builder.HasIndex(TournamentPrizeListConfiguration.ForeignKeyName)
            .HasDatabaseName("ix_tournament_side_prizes_tournament_prize_list_id");

        builder.HasIndex(prize => prize.BowlerId)
            .HasDatabaseName("ix_tournament_side_prizes_bowler_id");

        builder.HasIndex(
                TournamentPrizeListConfiguration.ForeignKeyName,
                nameof(TournamentSidePrize.BowlerId),
                nameof(TournamentSidePrize.Kind))
            .IsUnique()
            .HasFilter("kind IN (1, 2, 4, 5)")
            .HasDatabaseName("ix_tournament_side_prizes_list_bowler_cash_kind");

        // Ball index: covers first out and raffle only. The domain also refuses two "Other" balls for one bowler.
        builder.HasIndex(
                TournamentPrizeListConfiguration.ForeignKeyName,
                nameof(TournamentSidePrize.BowlerId),
                nameof(TournamentSidePrize.BallReason))
            .IsUnique()
            .HasFilter("ball_reason IN (1, 2)")
            .HasDatabaseName("ix_tournament_side_prizes_list_bowler_ball_reason");
    }
}
```

#### `Database/Configurations/TournamentArtifactConfiguration.cs` (changes)

The numbers assume `PrizeListCopy` Public = 1, Usbc = 2.

Inside the `ToTable` lambda, after the existing checks:

```csharp
table.HasCheckConstraint("ck_tournament_artifacts_prize_list_copy_known", "prize_list_copy IN (1, 2)");
table.HasCheckConstraint(
    "ck_tournament_artifacts_one_generated_kind", "report IS NULL OR prize_list_copy IS NULL");
// The USBC copy carries USBC IDs.
table.HasCheckConstraint(
    "ck_tournament_artifacts_usbc_copy_staff_only", "prize_list_copy IS DISTINCT FROM 2 OR audience = 2");
```

After the `OutdatedAtUtc` property:

```csharp
builder.Property(artifact => artifact.PrizeListCopy).HasColumnName("prize_list_copy");
builder.Property(artifact => artifact.SourceFingerprint)
    .HasColumnName("source_fingerprint")
    .HasMaxLength(64)
    .IsFixedLength();
```

After the report index:

```csharp
// One of each prize list copy.
builder.HasIndex(artifact => new { artifact.TournamentId, artifact.PrizeListCopy })
    .IsUnique()
    .HasFilter("prize_list_copy IS NOT NULL");
```

#### `Database/AppDbContext.cs`

With the other `DbSet`s:

```csharp
/// <summary>Each tournament's saved side prizes.</summary>
internal DbSet<TournamentPrizeList> TournamentPrizeLists
    => Set<TournamentPrizeList>();
```

In `OnModelCreating`, after `TournamentResultConfiguration`:

```csharp
modelBuilder.ApplyConfiguration(new TournamentPrizeListConfiguration());
modelBuilder.ApplyConfiguration(new TournamentSidePrizeConfiguration());
```

In `ConfigureConventions` (`ConfigureSmartEnum()` already maps the two enums to integers):

```csharp
configurationBuilder.Properties<TournamentPrizeListId>()
    .HaveConversion<UlidTypedIdConverter<TournamentPrizeListId>>();

configurationBuilder.Properties<TournamentSidePrizeId>()
    .HaveConversion<UlidTypedIdConverter<TournamentSidePrizeId>>();
```

#### `Auditing/AuditingConfiguration.cs`

Append to `AppDbContextAuditedTypes`:

```csharp
typeof(TournamentArtifact), typeof(TournamentPrizeList), typeof(TournamentSidePrize)
```

Update two snapshots:

- `tests/Neba.Api.Tests/Auditing/AuditClassificationInventoryTests...verified.txt`
- `tests/Neba.Api.Tests/Database/BowlerForeignKeyInventoryTests...verified.txt`, adding `tournament_side_prizes.bowler_id (TournamentSidePrize)`

#### Migration `AddTournamentPrizeList`: expected shape

```
dotnet ef migrations add AddTournamentPrizeList --context AppDbContext --output-dir Database/Migrations
```

Reorder the columns by hand to match this.

```
financial.tournament_prize_lists
  id                integer identity always   pk_tournament_prize_lists
  domain_id         character(26)             ak_tournament_prize_lists_domain_id
  tournament_id     character(26)             fk -> app.tournaments(domain_id), cascade
  high_side_cut_total  numeric(6,2) null      check > 0
  saved_at_utc      timestamptz
  unique index (tournament_id)

financial.tournament_side_prizes
  id                        integer identity always   pk_tournament_side_prizes
  domain_id                 character(26)             ak_tournament_side_prizes_domain_id
  tournament_prize_list_id  integer                   fk -> financial.tournament_prize_lists(id), cascade
  kind                      integer
  ball_reason               integer null
  bowler_id                 character(26)             fk -> app.bowlers(domain_id), no action
  amount                    numeric(6,2) null
  counts_as_earnings        boolean
  is_scholarship            boolean default false
  checks:  kind_known, ball_reason_known, ball_reason_for_ball, amount_for_cash,
           counts_as_earnings, scholarship_only_when_counted
  indexes: (tournament_prize_list_id); (bowler_id);
           unique (list, bowler_id, kind) where kind IN (1, 2, 4, 5);
           unique (list, bowler_id, ball_reason) where ball_reason IN (1, 2)

app.tournament_artifacts (alter)
  + prize_list_copy     integer null
  + source_fingerprint  character(64) null
  + checks:  prize_list_copy_known, one_generated_kind, usbc_copy_staff_only
  + unique index (tournament_id, prize_list_copy) where prize_list_copy IS NOT NULL
```

Existing rows: artifacts get two nulls and pass the new checks. No backfill. `Down` drops the new tables and columns, which loses any saved prize lists. It cannot ship as a hotfix. Add the deploy step to `docs/go-live/v1.6.0.md`.

#### `Features/TaxReporting/YearlyEarningsReader.cs`: class summary

```csharp
/// <summary>
/// Per-bowler earnings for a tax year, summed in SQL: tournament prize money, side prizes that count as earnings and
/// Series payouts, each counted only when above zero. Scholarship money counts as zero, so its bowler stays listed and
/// the mark can be undone. Read fresh on every request; never cached.
/// </summary>
```

#### `Classify`

Replace the `parts` statement. Side prize money goes into `TournamentPrizeMoney`, so everything downstream is unchanged.

```csharp
var parts = TournamentSources(window)
    .Select(source => new EarningsPart { BowlerId = source.BowlerId, TournamentPrizeMoney = source.IsScholarship ? 0m : source.Amount, SeriesPayouts = 0m })
    .Concat(SidePrizeSources(window)
        .Select(source => new EarningsPart { BowlerId = source.BowlerId, TournamentPrizeMoney = source.IsScholarship ? 0m : source.Amount, SeriesPayouts = 0m }))
    .Concat(PayoutSources(window)
        .Select(source => new EarningsPart { BowlerId = source.BowlerId, TournamentPrizeMoney = 0m, SeriesPayouts = source.Amount }));
```

#### New `SidePrizeSources`

```csharp
private IQueryable<SidePrizeSource> SidePrizeSources(TaxYearWindow window)
{
    var start = window.Start;
    var end = window.End;

    var prizes = appDbContext.TournamentPrizeLists.AsNoTracking()
        .SelectMany(list => list.SidePrizes
            // The domain decides what counts, so no kind or tournament type is read here.
            .Where(prize => prize.CountsAsEarnings && prize.Amount > 0)
            .Select(prize => new { list.TournamentId, prize.BowlerId, prize.Kind, prize.Amount, prize.IsScholarship }));

    // Copies TournamentEarningsRules.Counts and TaxYearWindow.Contains.
    var tournaments = appDbContext.Tournaments.AsNoTracking()
        .Where(tournament =>
            (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
            && tournament.EndDate >= start
            && tournament.EndDate < end);

    return prizes.Join(tournaments, prize => prize.TournamentId, tournament => tournament.Id,
        (prize, tournament) => new SidePrizeSource
        {
            BowlerId = prize.BowlerId,
            TournamentId = tournament.Id,
            TournamentName = tournament.Name,
            EndDate = tournament.EndDate,
            Kind = prize.Kind,
            Amount = prize.Amount!.Value,
            IsScholarship = prize.IsScholarship,
        });
}
```

With the other query-only shapes:

```csharp
private sealed record SidePrizeSource
{
    public required BowlerId BowlerId { get; init; }
    public required TournamentId TournamentId { get; init; }
    public required string TournamentName { get; init; }
    public required DateOnly EndDate { get; init; }
    public required SidePrizeKind Kind { get; init; }
    public required decimal Amount { get; init; }
    public required bool IsScholarship { get; init; }
}
```

#### `ReadBowlerAsync`

After the `payouts` query:

```csharp
var sidePrizes = await SidePrizeSources(window)
    .Where(source => source.BowlerId == bowlerId)
    .OrderBy(source => source.EndDate)
    .ThenBy(source => source.TournamentName)
    .ThenBy(source => source.Kind)
    .ToListAsync(cancellationToken);
```

In the returned `BowlerYearlyEarnings`:

```csharp
SidePrizes = [.. sidePrizes.Select(source => new SidePrizeEarningRow(
    source.TournamentId, source.TournamentName, source.EndDate, source.Kind, source.Amount, source.IsScholarship))],
```

#### `Features/TaxReporting/SidePrizeEarningRow.cs` (new) and `BowlerYearlyEarnings.cs`

```csharp
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A side prize that counts as earnings. Read-only here; it is edited on the tournament's prize list.</summary>
internal sealed record SidePrizeEarningRow(
    TournamentId TournamentId, string TournamentName, DateOnly EndDate, SidePrizeKind Kind, decimal Amount, bool IsScholarship);
```

```csharp
public required IReadOnlyCollection<SidePrizeEarningRow> SidePrizes { get; init; }
```

The DTO, endpoint, contract and Summary for this list belong to the API draft.

### Code draft: domain, endpoints, contracts, PDF, stats

#### Domain: ids and enums (`Features/Tournaments/Domain/`)

One file each.

Commit 4 also adds `SidePrizeKindNames`, `SidePrizeKindValues`, `BallPrizeReasonNames` and `BallPrizeReasonValues` (shown under Contracts below) to `src/Neba.Api.Contracts/Tournaments/PrizeList/`, one file each, since these enums use them. The enum file needs `using Neba.Api.Contracts.Tournaments.PrizeList;`.

```csharp
[StronglyTypedId("ulid-full")]
public readonly partial struct TournamentPrizeListId;

[StronglyTypedId("ulid-full")]
public readonly partial struct TournamentSidePrizeId;

public sealed class SidePrizeKind : SmartEnum<SidePrizeKind>
{
    public static readonly SidePrizeKind HighQualifier = new(SidePrizeKindNames.HighQualifier, SidePrizeKindValues.HighQualifier);
    public static readonly SidePrizeKind HighSideCut = new(SidePrizeKindNames.HighSideCut, SidePrizeKindValues.HighSideCut);
    public static readonly SidePrizeKind Ball = new(SidePrizeKindNames.Ball, SidePrizeKindValues.Ball);
    public static readonly SidePrizeKind TitleEntryCash = new(SidePrizeKindNames.TitleEntryCash, SidePrizeKindValues.TitleEntryCash);
    public static readonly SidePrizeKind UnusedEntry = new(SidePrizeKindNames.UnusedEntry, SidePrizeKindValues.UnusedEntry);

    private SidePrizeKind(string name, int value) : base(name, value) { }
}

public sealed class BallPrizeReason : SmartEnum<BallPrizeReason>
{
    public static readonly BallPrizeReason FirstOut = new(BallPrizeReasonNames.FirstOut, BallPrizeReasonValues.FirstOut);
    public static readonly BallPrizeReason Raffle = new(BallPrizeReasonNames.Raffle, BallPrizeReasonValues.Raffle);
    public static readonly BallPrizeReason Other = new(BallPrizeReasonNames.Other, BallPrizeReasonValues.Other);

    private BallPrizeReason(string name, int value) : base(name, value) { }
}

/// <summary>Which copy of the prize list an artifact is.</summary>
public sealed class PrizeListCopy : SmartEnum<PrizeListCopy>
{
    public static readonly PrizeListCopy Public = new("Public", 1, "Prize List", ArtifactCategory.Results, ArtifactAudience.Public);
    public static readonly PrizeListCopy Usbc = new("Usbc", 2, "Prize List (USBC)", ArtifactCategory.Usbc, ArtifactAudience.StaffOnly);

    private PrizeListCopy(string name, int value, string title, ArtifactCategory category, ArtifactAudience audience)
        : base(name, value)
        => (Title, Category, Audience) = (title, category, audience);

    public string Title { get; }
    public ArtifactCategory Category { get; }
    public ArtifactAudience Audience { get; }
}
```

#### Domain: `TournamentSidePrize.cs`

```csharp
/// <summary>One prize on a tournament's list that its results do not hold on their own line.</summary>
public sealed class TournamentSidePrize
{
    /// <summary>What the high qualifier is paid.</summary>
    public const decimal DefaultHighQualifierAmount = 75m;

    public required TournamentSidePrizeId Id { get; init; }
    public required SidePrizeKind Kind { get; init; }
    public BallPrizeReason? BallReason { get; init; }
    public required BowlerId BowlerId { get; init; }
    internal Bowler Bowler { get; init; } = null!;
    public decimal? Amount { get; private set; }

    /// <summary>Whether the money is earnings that no result already holds.</summary>
    public bool CountsAsEarnings { get; private set; }

    public bool IsScholarship { get; private set; }

    internal static ErrorOr<TournamentSidePrize> Create(SidePrizeDefinition definition, bool teamEvent)
    {
        var prize = new TournamentSidePrize
        {
            Id = TournamentSidePrizeId.New(),
            Kind = definition.Kind,
            BallReason = definition.BallReason,
            BowlerId = definition.BowlerId
        };

        var set = prize.Set(definition, teamEvent);

        return set.IsError ? set.Errors : prize;
    }

    internal ErrorOr<Success> Set(SidePrizeDefinition definition, bool teamEvent)
    {
        if ((Kind == SidePrizeKind.Ball) != (definition.BallReason is not null))
        {
            return TournamentPrizeListErrors.BallReason;
        }

        var cashStaffEnter = Kind == SidePrizeKind.HighQualifier
            || Kind == SidePrizeKind.HighSideCut
            || Kind == SidePrizeKind.TitleEntryCash
            || Kind == SidePrizeKind.UnusedEntry;

        if (cashStaffEnter && definition.Amount is not > 0)
        {
            return TournamentPrizeListErrors.AmountRequired;
        }

        // One-bowler title cash is inside the place money, which already counts.
        var counts = Kind == SidePrizeKind.HighSideCut
            || Kind == SidePrizeKind.UnusedEntry
            || (Kind == SidePrizeKind.TitleEntryCash && teamEvent);

        if (definition.IsScholarship && !counts)
        {
            return TournamentPrizeListErrors.NoScholarshipOfItsOwn;
        }

        Amount = cashStaffEnter ? definition.Amount : null;
        CountsAsEarnings = counts;
        IsScholarship = definition.IsScholarship;

        return Result.Success;
    }
}
```

#### Domain: input, facts and event

```csharp
internal sealed record SidePrizeDefinition(
    SidePrizeKind Kind, BallPrizeReason? BallReason, BowlerId BowlerId, decimal? Amount, bool IsScholarship);

/// <summary>What the handler looked up for the aggregate to judge.</summary>
internal sealed record SidePrizeFacts(
    TournamentType TournamentType,
    TournamentStatus Status,
    DateTimeOffset? ResultsRecordedAt,
    DateOnly EndDate,
    bool TitleEligible,
    IReadOnlySet<BowlerId> BowlerIds,
    IReadOnlySet<BowlerId> FirstPlaceIds,
    IReadOnlySet<BowlerId> UnusedEntryHolderIds,
    IReadOnlyDictionary<BowlerId, DateOnly?> DatesOfBirth);

/// <summary>Raised when the side cash that counts toward season winnings changes.</summary>
public sealed record SidePrizeCashChanged : IDomainEvent
{
    public required TournamentId TournamentId { get; init; }
}
```

#### Domain: `TournamentPrizeList.cs`

```csharp
public sealed class TournamentPrizeList : AggregateRoot
{
    private readonly List<TournamentSidePrize> _sidePrizes = [];

    private TournamentPrizeList() { }

    public TournamentPrizeListId Id { get; private init; }
    public TournamentId TournamentId { get; private init; }
    public DateTimeOffset SavedAtUtc { get; private set; }

    /// <summary>The high side cut prize before it is split; null when nobody has it.</summary>
    public decimal? HighSideCutTotal { get; private set; }

    public IReadOnlyCollection<TournamentSidePrize> SidePrizes => _sidePrizes;

    /// <summary>Each winner's share, rounded up to a whole dollar.</summary>
    public static decimal Share(decimal total, int winners) => decimal.Ceiling(total / winners);

    public static TournamentPrizeList Create(TournamentId tournamentId)
        => new() { Id = TournamentPrizeListId.New(), TournamentId = tournamentId };

    public static bool IsOpen(TournamentStatus status, DateTimeOffset? resultsRecordedAt)
        => (status == TournamentStatus.Completed || status == TournamentStatus.Truncated)
            && resultsRecordedAt is not null;

    internal ErrorOr<Success> ReplaceSidePrizes(
        IReadOnlyCollection<SidePrizeDefinition> definitions, decimal? highSideCutTotal, SidePrizeFacts facts,
        DateTimeOffset now)
    {
        if (!IsOpen(facts.Status, facts.ResultsRecordedAt))
        {
            return TournamentPrizeListErrors.NotOpen;
        }

        // High side cut rows arrive with no amount; the total is split here.
        var winners = definitions.Count(d => d.Kind == SidePrizeKind.HighSideCut);
        if (winners > 0)
        {
            if (highSideCutTotal is not > 0)
            {
                return TournamentPrizeListErrors.AmountRequired;
            }

            var share = Share(highSideCutTotal.Value, winners);
            definitions = [.. definitions.Select(d => d.Kind == SidePrizeKind.HighSideCut ? d with { Amount = share } : d)];
        }

        var checkedList = Check(definitions, facts);
        if (checkedList.IsError)
        {
            return checkedList.Errors;
        }

        var teamEvent = facts.TournamentType.TeamSize > 1;
        var next = new List<TournamentSidePrize>(definitions.Count);

        // Built in full before anything changes, so a refusal leaves the list as it was.
        foreach (var definition in definitions)
        {
            var created = TournamentSidePrize.Create(definition, teamEvent);
            if (created.IsError)
            {
                return created.Errors;
            }

            next.Add(created.Value);
        }

        var before = WinningsCash();

        // Rows that stay keep their id, so change history reads as an edit and no unique key is reused.
        _sidePrizes.RemoveAll(old => !definitions.Any(d => Same(old, d)));
        foreach (var (definition, created) in definitions.Zip(next))
        {
            var existing = _sidePrizes.Find(p => Same(p, definition));
            if (existing is null)
            {
                _sidePrizes.Add(created);
            }
            else
            {
                existing.Set(definition, teamEvent);
            }
        }

        SavedAtUtc = now;
        HighSideCutTotal = winners > 0 ? highSideCutTotal : null;

        if (!before.SequenceEqual(WinningsCash()))
        {
            AddDomainEvent(new SidePrizeCashChanged { TournamentId = TournamentId });
        }

        return Result.Success;
    }

    private static bool Same(TournamentSidePrize prize, SidePrizeDefinition d)
        => prize.BowlerId == d.BowlerId && prize.Kind == d.Kind && prize.BallReason == d.BallReason;

    private List<(string Bowler, int Kind, decimal Amount)> WinningsCash()
        => [.. _sidePrizes
            .Where(p => p.CountsAsEarnings)
            .Select(p => (p.BowlerId.ToString(), p.Kind.Value, p.Amount ?? 0m))
            .Order()];

    private static ErrorOr<Success> Check(IReadOnlyCollection<SidePrizeDefinition> definitions, SidePrizeFacts facts)
    {
        var type = facts.TournamentType;

        if (definitions.DistinctBy(d => (d.BowlerId, d.Kind, d.BallReason)).Count() != definitions.Count)
        {
            return TournamentPrizeListErrors.Duplicate;
        }

        if (definitions.Count(d => d.Kind == SidePrizeKind.HighQualifier) > type.TeamSize)
        {
            return TournamentPrizeListErrors.TooManyHighQualifiers;
        }

        foreach (var d in definitions)
        {
            // An unused entry goes to a holder who did not bowl, so they are not one of this tournament's bowlers.
            if (d.Kind == SidePrizeKind.UnusedEntry)
            {
                if (type != TournamentType.TournamentOfChampions)
                {
                    return TournamentPrizeListErrors.UnusedEntryOnlyAtChampions;
                }

                if (!facts.UnusedEntryHolderIds.Contains(d.BowlerId))
                {
                    return TournamentPrizeListErrors.NoUnusedEntry;
                }
            }
            else if (!facts.BowlerIds.Contains(d.BowlerId))
            {
                return TournamentPrizeListErrors.NotInTournament;
            }

            if (d.Kind == SidePrizeKind.HighSideCut && type.TeamSize > 1)
            {
                return TournamentPrizeListErrors.NoSideCutsInTeamEvents;
            }

            if (d.Kind == SidePrizeKind.Ball && type.TeamSize > 2)
            {
                return TournamentPrizeListErrors.NoBalls;
            }

            if (d.BallReason == BallPrizeReason.Raffle && type.TeamSize == 2)
            {
                return TournamentPrizeListErrors.NoRaffleInDoubles;
            }

            if (d.Kind == SidePrizeKind.TitleEntryCash
                && (!facts.TitleEligible || !facts.FirstPlaceIds.Contains(d.BowlerId)))
            {
                return TournamentPrizeListErrors.TitleCashNeedsTitle;
            }

            // The same rule as the tax earnings page.
            if (d.IsScholarship && !TournamentResult.AllowsScholarship(
                    facts.DatesOfBirth.GetValueOrDefault(d.BowlerId), facts.EndDate.Year))
            {
                return TournamentResultErrors.ScholarshipNotAllowed;
            }
        }

        return Result.Success;
    }
}
```

#### Domain: errors

`TournamentPrizeListErrors.cs`, codes `TournamentPrizeList.*`.

| Member | Type | Text |
|---|---|---|
| `NotOpen` | Conflict | The tournament must be completed and have its results. |
| `NotSaved` | Conflict | Save the prize list first. |
| `Busy` | Conflict | Someone else is saving or making this list. Try again. |
| `Duplicate` | Validation | A bowler has the same prize twice. |
| `TooManyHighQualifiers` | Validation | Too many high qualifiers for this format. |
| `BallReason` | Validation | A ball needs a reason, and only a ball has one. |
| `AmountRequired` | Validation | Enter an amount above zero. |
| `NoScholarshipOfItsOwn` | Validation | This prize takes no SMART mark of its own. |
| `NotInTournament` | Validation | That bowler is not in this tournament. |
| `NoSideCutsInTeamEvents` | Validation | Team events have no side cuts. |
| `NoBalls` | Validation | This format gives no balls. |
| `NoRaffleInDoubles` | Validation | Doubles has no raffle ball. |
| `TitleCashNeedsTitle` | Validation | Title entry cash goes to a title winner. |
| `UnusedEntryOnlyAtChampions` | Validation | An unused entry is paid only on a Tournament of Champions. |
| `NoUnusedEntry` | Validation | That bowler holds no unused entry for this tournament. |

`Error.NotFound` reuses `TournamentErrors.TournamentNotFound(id)`.

#### Shared qualifying order: `Domain/QualifyingOrder.cs`

```csharp
/// <summary>A bowler's best finished squad.</summary>
internal sealed record QualifyingPerformance(Ulid Id, int Total, int[] Games, int NameIndex, SquadId SquadId);

/// <summary>The seeding order: total, high game, next highest games, name.</summary>
internal static class QualifyingOrder
{
    public static readonly Comparer<QualifyingPerformance> Comparer =
        System.Collections.Generic.Comparer<QualifyingPerformance>.Create((x, y) =>
        {
            var byTotal = y.Total.CompareTo(x.Total);
            if (byTotal != 0)
            {
                return byTotal;
            }

            var byGames = y.Games.AsSpan().SequenceCompareTo(x.Games.AsSpan());
            return byGames != 0 ? byGames : x.NameIndex.CompareTo(y.NameIndex);
        });

    public static bool IsScored(SquadStandings standings)
        => standings.Finished.Count > 0 && !standings.IsPartlyImported;

    public static IReadOnlyList<QualifyingPerformance> Rank(
        IEnumerable<SquadStandings> squads, IReadOnlyDictionary<Ulid, int> nameIndex)
    {
        Dictionary<Ulid, QualifyingPerformance> best = [];

        foreach (var squad in squads.Where(IsScored))
        {
            foreach (var standing in squad.Finished)
            {
                var performance = new QualifyingPerformance(
                    standing.CompetitorId,
                    standing.Total,
                    [.. standing.Games.Select(g => g.Score).OrderDescending()],
                    nameIndex[standing.CompetitorId],
                    squad.SquadId);

                if (!best.TryGetValue(performance.Id, out var other) || Comparer.Compare(performance, other) < 0)
                {
                    best[performance.Id] = performance;
                }
            }
        }

        return [.. best.Values.Order(Comparer)];
    }
}
```

`Domain/FinalsCuts/FinalsCutCalculator.cs`:
- Delete `Ranked`, `ScoreOrder` and `IsScored`; use `QualifyingPerformance` and `QualifyingOrder`.
- `RankBowlers` becomes:

```csharp
_order = [.. QualifyingOrder.Rank(_squads.Select(s => s.Standings), _nameIndex)];
_best = _order.ToDictionary(r => r.Id);
_qualified.UnionWith(_squads.Where(s => QualifyingOrder.IsScored(s.Standings))
    .SelectMany(s => s.Standings.Finished).Where(s => s.Advances).Select(s => s.CompetitorId));
_in.UnionWith(_qualified);
```

`_best` loses `readonly`.

#### Title order: `Domain/ChampionsEntry.cs`

```csharp
/// <summary>Whether a title gives the Tournament of Champions entry or cash.</summary>
internal static class ChampionsEntry
{
    /// <summary>
    /// The titles that hold an entry for the next Tournament of Champions: from the last one held (its winner
    /// included) up to, not including, <paramref name="before"/>.
    /// </summary>
    public static bool HoldsEntry(IEnumerable<NebaTitle> titles, DateOnly? previousChampionsEnd, DateOnly before)
        => titles.Any(t => t.EndDate < before
            && (previousChampionsEnd is not { } since || t.EndDate >= since));

    /// <summary>A further title before the event pays cash. A Champions title never does: it pays the one after.</summary>
    public static bool PaysCash(
        TournamentType type, IEnumerable<NebaTitle> titles, DateOnly? previousChampionsEnd, DateOnly endDate)
        => type != TournamentType.TournamentOfChampions && HoldsEntry(titles, previousChampionsEnd, endDate);
}
```

`BowlerTitlesReader` keeps `LoadAsync`. Add the query it lacks, with the same two sources:

```csharp
/// <summary>Who won a title that ended in [from, before).</summary>
public async Task<IReadOnlySet<BowlerId>> LoadWinnersAsync(
    DateOnly? from, DateOnly before, CancellationToken cancellationToken)
{
    var since = from ?? DateOnly.MinValue;

    var historical = await appDbContext.HistoricalTournamentChampions.AsNoTracking()
        .Where(c => c.Tournament.EndDate >= since && c.Tournament.EndDate < before)
        .Select(c => c.Bowler.Id)
        .ToListAsync(cancellationToken);

    var recorded = await appDbContext.Tournaments.AsNoTracking()
        .Where(t => t.TitleEligible && t.EndDate >= since && t.EndDate < before)
        .SelectMany(t => t.Results.Where(r => r.Place == 1).Select(r => r.Bowler.Id))
        .ToListAsync(cancellationToken);

    return historical.Concat(recorded).ToHashSet();
}
```

#### Suggester: `Domain/SidePrizeSuggester.cs`

```csharp
internal sealed record SuggestionResult(BowlerId BowlerId, int Place, decimal PrizeMoney);

internal sealed record SideCutCandidate(BowlerId BowlerId, int Total, string SideCutName);

internal sealed record SuggestionInput(
    TournamentType TournamentType,
    IReadOnlyList<QualifyingPerformance> Order,
    IReadOnlyList<SuggestionResult> Results,
    IReadOnlySet<BowlerId> FinalistIds,
    IReadOnlySet<BowlerId> SideCutOnlyIds,               // empty where there is no finals cut
    IReadOnlyDictionary<BowlerId, string> SideCutNames,  // bowlers in a side cut
    bool TitleEligible,
    IReadOnlySet<BowlerId> CashTitleIds,                 // first place with an earlier title
    decimal? TitleCashAmount,
    IReadOnlyCollection<SidePrizeDefinition>? Saved);

internal sealed record SidePrizeSuggestions(
    IReadOnlyList<SidePrizeDefinition> Prizes, IReadOnlyList<SideCutCandidate> Candidates);

internal static class SidePrizeSuggester
{
    public static SidePrizeSuggestions Suggest(SuggestionInput input, IReadOnlySet<BowlerId> minors)
    {
        List<SidePrizeDefinition> prizes = [];

        if (input.TitleEligible)
        {
            prizes.AddRange(input.CashTitleIds.OrderBy(id => id.ToString()).Select(id => new SidePrizeDefinition(
                SidePrizeKind.TitleEntryCash, null, id, input.TitleCashAmount,
                input.TournamentType.TeamSize > 1 && minors.Contains(id))));
        }

        if (input.TournamentType.TeamSize > 1)
        {
            return new(prizes, []);
        }

        var order = input.Order;
        var highQualifier = order.Count > 0 ? new BowlerId(order[0].Id.ToString()) : (BowlerId?)null;

        // The high qualifier's cash sits inside their recorded money and is not place money.
        var highQualifierAmount = input.Saved?.FirstOrDefault(d => d.Kind == SidePrizeKind.HighQualifier)?.Amount
            ?? TournamentSidePrize.DefaultHighQualifierAmount;
        var cashed = input.Results
            .Where(r => r.PrizeMoney - (r.BowlerId == highQualifier ? highQualifierAmount : 0m) > 0)
            .Select(r => r.BowlerId)
            .ToHashSet();

        var outOfMoney = order
            .Select(p => (Id: new BowlerId(p.Id.ToString()), p.Total))
            .Where(p => !cashed.Contains(p.Id) && !input.FinalistIds.Contains(p.Id))
            .ToList();

        if (highQualifier is { } top)
        {
            prizes.Add(new(SidePrizeKind.HighQualifier, null, top, TournamentSidePrize.DefaultHighQualifierAmount, false));
        }

        // Someone in only through a side cut who missed roll call does not get the ball.
        var firstOut = outOfMoney
            .Where(p => !input.SideCutOnlyIds.Contains(p.Id))
            .Select(p => (BowlerId?)p.Id)
            .FirstOrDefault();

        if (firstOut is { } out1)
        {
            prizes.Add(new(SidePrizeKind.Ball, BallPrizeReason.FirstOut, out1, null, false));
        }

        var candidates = outOfMoney
            .Where(p => input.SideCutNames.ContainsKey(p.Id))
            .Select(p => new SideCutCandidate(p.Id, p.Total, input.SideCutNames[p.Id]))
            .ToList();

        // What staff saved as first out outranks the suggestion.
        var ballWinners = input.Saved?.Where(d => d.BallReason == BallPrizeReason.FirstOut)
            .Select(d => d.BowlerId).ToHashSet()
            ?? (firstOut is { } f ? [f] : []);

        var eligible = candidates.Where(c => !ballWinners.Contains(c.BowlerId)).ToList();
        if (eligible.Count > 0)
        {
            var best = eligible.Max(c => c.Total);
            prizes.AddRange(eligible.Where(c => c.Total == best).Select(c => new SidePrizeDefinition(
                SidePrizeKind.HighSideCut, null, c.BowlerId, null, minors.Contains(c.BowlerId))));
        }

        return new(prizes, candidates);
    }
}
```

The raffle row is not a definition (it has no bowler); the page shows it empty.

#### TournamentArtifact changes

```csharp
public PrizeListCopy? PrizeListCopy { get; private init; }

/// <summary>A hash of what the file was made from.</summary>
public string? SourceFingerprint { get; private set; }

public static TournamentArtifact CreateFromPrizeList(
    TournamentId tournamentId, PrizeListCopy copy, StoredFile file, string fingerprint, DateTimeOffset addedAtUtc)
    => new()
    {
        Id = TournamentArtifactId.New(),
        TournamentId = tournamentId,
        PrizeListCopy = copy,
        Name = copy.Title,
        Category = copy.Category,
        Audience = copy.Audience,
        File = file,
        SourceFingerprint = fingerprint,
        AddedBy = ReportAuthor,
        AddedAtUtc = addedAtUtc
    };

public void ReplacePrizeListFile(StoredFile file, string fingerprint, DateTimeOffset addedAtUtc)
{
    ReplaceFile(file, addedAtUtc);
    SourceFingerprint = fingerprint;
}

// in Update, before anything is assigned
if (PrizeListCopy == Domain.PrizeListCopy.Usbc && details.Audience == ArtifactAudience.Public)
{
    return TournamentArtifactErrors.UsbcCopyStaysStaffOnly;
}
```

`TournamentArtifactErrors.UsbcCopyStaysStaffOnly` = `Error.Validation("TournamentArtifact.UsbcCopyStaysStaffOnly", "The USBC copy holds member IDs and cannot be public.")`. The edit endpoint already sends 422.

#### Entry count: `Features/Tournaments/TournamentEntryCountReader.cs`

Moved out of `GetTournamentQueryHandler`, which then calls it.

```csharp
internal sealed class TournamentEntryCountReader(AppDbContext appDbContext)
{
    public async Task<int?> ReadAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments.AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new
            {
                DbId = EF.Property<int>(t, ShadowIdConfiguration.DefaultPropertyName),
                t.TournamentType,
                SquadIds = t.Squads.Select(s => s.Id).ToList()
            })
            .SingleAsync(cancellationToken);

        var historical = await appDbContext.HistoricalTournamentEntries.AsNoTracking()
            .Where(e => e.TournamentId == tournament.DbId)
            .Select(e => (int?)e.Entries)
            .SingleOrDefaultAsync(cancellationToken);

        if (historical is not null)
        {
            return historical;
        }

        var pairs = await appDbContext.SquadScores.AsNoTracking()
            .Where(s => tournament.SquadIds.Contains(s.SquadId))
            .Select(s => new { s.SquadId, s.BowlerId })
            .Distinct()
            .CountAsync(cancellationToken);

        return pairs > 0 ? pairs / tournament.TournamentType.TeamSize : null;
    }
}
```

#### `Features/Tournaments/PrizeListReader.cs`

```csharp
internal sealed record PrizeListBowler(Name Name, Gender? Gender, DateOnly? DateOfBirth, string? UsbcId);

internal sealed record PrizeListResult(BowlerId BowlerId, int Place, decimal PrizeMoney, int Points, bool IsScholarship);

internal sealed record PrizeListData(
    TournamentId TournamentId, string TournamentName, string? CenterName, DateOnly StartDate, DateOnly EndDate,
    TournamentType TournamentType, TournamentStatus Status, DateTimeOffset? ResultsRecordedAt, bool TitleEligible,
    int? Entries, int Finalists, IReadOnlyList<string> LanePatterns,
    IReadOnlyDictionary<BowlerId, PinTotal> PinTotals,
    IReadOnlyList<PrizeListResult> Results,
    IReadOnlyDictionary<BowlerId, PrizeListBowler> Bowlers,
    IReadOnlySet<BowlerId> TournamentBowlerIds,
    IReadOnlySet<BowlerId> UnusedEntryHolderIds,
    SuggestionInput Suggestion,          // Saved is filled from SavedPrizes
    DateTimeOffset? SavedAtUtc,
    IReadOnlyList<SidePrizeDefinition>? SavedPrizes,
    decimal? HighSideCutTotal,          // from the saved list
    decimal? TitleCashAmount,           // latest Champions entry fee
    decimal? UnusedEntryAmount,         // this tournament's fee, Champions only
    IReadOnlyDictionary<BowlerId, HeldEntry> HeldEntries)
{
    public bool IsOpen => TournamentPrizeList.IsOpen(Status, ResultsRecordedAt);

    public IReadOnlySet<BowlerId> Minors
        => Bowlers.Where(b => b.Value.DateOfBirth is { } born && born.AddYears(18) > EndDate)
            .Select(b => b.Key).ToHashSet();

    public SidePrizeFacts ToFacts() => new(
        TournamentType, Status, ResultsRecordedAt, EndDate, TitleEligible, TournamentBowlerIds,
        Results.Where(r => r.Place == 1).Select(r => r.BowlerId).ToHashSet(),
        UnusedEntryHolderIds,
        Bowlers.ToDictionary(b => b.Key, b => b.Value.DateOfBirth));
}

internal sealed class PrizeListReader(
    AppDbContext appDbContext,
    QualifyingFieldReader fieldReader,
    FinalsCutReader cutReader,
    BowlerTitlesReader titlesReader,
    TournamentEntryCountReader entryCountReader,
    FinalsMatchPlayReader matchPlayReader)
{
    public async Task<ErrorOr<PrizeListData>> ReadAsync(TournamentId id, CancellationToken ct);
}
```

`ReadAsync`, in order:
1. `fieldReader.ReadTournamentAsync` (returns not found).
2. One projection from `Tournaments` with `IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])`: name, center name, end date, `TitleEligible`, `ResultsRecordedAt`, results, finalist bowler ids, `OilPatterns.Select(p => new { p.OilPattern.Name, p.OilPattern.Length })`.
3. The non-trivial part:

```csharp
var field = await fieldReader.ReadFieldAsync(tournament, ct);
var nameIndex = field.NameOrder.Select((b, i) => (b, i)).ToDictionary(x => x.b, x => x.i);

IReadOnlyList<QualifyingPerformance> order = [];
Dictionary<BowlerId, string> sideCutNames = [];
HashSet<BowlerId> sideCutOnly = [];

// Team events have no squad cut calculator yet.
if (tournament.TournamentType.TeamSize == 1)
{
    order = QualifyingOrder.Rank(
        SquadCutCalculatorFactory.For(tournament.TournamentType)
            .Calculate(field.Squads, tournament.GamesPerSquad, cutRatio: null),
        nameIndex);

    var sideCuts = await fieldReader.ReadSideCutsAsync(tournament, ct);
    var starts = tournament.Squads.ToDictionary(s => s.Id, s => s.BowlingDateTimeUtc);

    foreach (var performance in order)
    {
        var bowler = field.Bowlers[performance.Id];
        // Ages count on the day the squad bowls.
        var placement = SideCutPlacement.Place(
            sideCuts, bowler.Gender, bowler.DateOfBirth, EasternTimeZone.DateOf(starts[performance.SquadId]));

        if (placement.SideCutId is { } sideCutId)
        {
            sideCutNames[new BowlerId(performance.Id.ToString())] =
                sideCuts.First(s => s.SideCutId == sideCutId).SideCut.Name;
        }
    }

    // No cut (no rule, no ratio) only means the roll call rule cannot apply.
    var cut = await cutReader.ReadAsync(tournament, ct);
    if (!cut.IsError)
    {
        sideCutOnly = cut.Value.Cut.Pools.SelectMany(p => p.Bowlers)
            .Where(b => b.Mark == FinalsPoolMark.SideCutOnly)
            .Select(b => new BowlerId(b.CompetitorId.ToString()))
            .ToHashSet();
    }
}

var previousChampionsEnd = await appDbContext.Tournaments.AsNoTracking()
    .Where(t => t.TournamentType == TournamentType.TournamentOfChampions
        && t.Status != TournamentStatus.Cancelled
        && t.EndDate < header.EndDate)
    .MaxAsync(t => (DateOnly?)t.EndDate, ct);

// The latest Champions on the website, which may still be to come.
var titleCashAmount = await appDbContext.Tournaments.AsNoTracking()
    .Where(t => t.TournamentType == TournamentType.TournamentOfChampions && t.Status != TournamentStatus.Cancelled)
    .OrderByDescending(t => t.StartDate)
    .Select(t => (decimal?)t.EntryFee)
    .FirstOrDefaultAsync(ct);

var winners = header.Results.Where(r => r.Place == 1).Select(r => r.BowlerId).ToList();
var titles = await titlesReader.LoadAsync(winners, ct);
var cashTitleIds = header.TitleEligible
    ? winners.Where(w => ChampionsEntry.PaysCash(
            tournament.TournamentType, titles[w], previousChampionsEnd, header.EndDate))
        .ToHashSet()
    : [];

HashSet<BowlerId> unused = [];
if (tournament.TournamentType == TournamentType.TournamentOfChampions)
{
    var holders = await titlesReader.LoadWinnersAsync(previousChampionsEnd, tournament.StartDate, ct);
    unused = holders.Except(header.Results.Select(r => r.BowlerId)).ToHashSet();
}
```

4. `TournamentBowlerIds` = results, field bowlers and finalists.
5. Load the saved list (`Include(l => l.SidePrizes)`, no tracking).
6. One `Bowlers` query for `TournamentBowlerIds`, saved rows and `unused` together.
7. `Finalists = finalistIds.Count / TeamSize`. `LanePatterns` = `"{Name}, {Length} ft"`, ordered by name.

`PaidCompetitors` and scores come from `ReadFieldAsync`, so no second registration query.

8. Every game bowled, for the USBC copy (`FinalsMatchPlayReader` is already registered). All squads count, so re-entries are in; so are unfinished squads. This does not use the seeding order, so it works for team events too.

```csharp
var matchPlay = await matchPlayReader.ReadAsync(id, ct);

var qualifyingGames = field.Squads
    .SelectMany(s => s.Scored)
    .SelectMany(c => c.Games.Select(g => (Bowler: c.CompetitorId, g.Score)));
var matchGames = matchPlay.Matches
    .SelectMany(m => m.Competitors)
    .SelectMany(c => c.Games.Select(score => (Bowler: c.BowlerId, Score: score)));

var pinTotals = qualifyingGames.Concat(matchGames)
    .GroupBy(g => new BowlerId(g.Bowler.ToString()), g => g.Score)
    .ToDictionary(g => g.Key, g => new PinTotal(g.Count(), g.Sum()));
```

Forfeits have no games, and `TieBreakerScore` (roll-off) is not added. Set it on `PrizeListData.PinTotals`.

#### `Features/Tournaments/PrizeListModelBuilder.cs`

```csharp
internal sealed record PinTotal(int Games, int Pins);

internal sealed record PrizeListPlaceRow(
    int Place, BowlerId BowlerId, string Name, string LegalName, string? UsbcId, int? QualifyingTotal, int Points,
    decimal PlaceMoney, decimal? TitleEntryCash, bool ChampionsEntry, bool IsScholarship,
    PinTotal? Played);      // every game bowled; null without scores

internal sealed record PrizeListSideRow(
    string Kind, string? BallReason, BowlerId BowlerId, string Name, string LegalName, string? UsbcId, int? QualifyingTotal,
    string? SideCutName, decimal? Amount, bool IsScholarship);

internal sealed record PrizeListModel(
    string TournamentName, string? CenterName, DateOnly StartDate, DateOnly EndDate, int? Entries, int Finalists,
    IReadOnlyList<string> LanePatterns,
    IReadOnlyList<PrizeListPlaceRow> Places, IReadOnlyList<PrizeListSideRow> SidePrizes);

internal static class PrizeListModelBuilder
{
    public static PrizeListModel Build(PrizeListData data, IReadOnlyCollection<SidePrizeDefinition> prizes)
    {
        var totals = data.Suggestion.Order.ToDictionary(p => new BowlerId(p.Id.ToString()), p => p.Total);
        var highQualifiers = prizes.Where(p => p.Kind == SidePrizeKind.HighQualifier)
            .ToDictionary(p => p.BowlerId, p => p.Amount ?? 0m);
        var titleCash = prizes.Where(p => p.Kind == SidePrizeKind.TitleEntryCash)
            .ToDictionary(p => p.BowlerId, p => p.Amount);
        var oneBowler = data.TournamentType.TeamSize == 1;

        var places = data.Results
            .Where(r => r.PrizeMoney > 0 || (data.TitleEligible && r.Place == 1))
            .Select(r =>
            {
                var cash = titleCash.GetValueOrDefault(r.BowlerId);
                var money = r.PrizeMoney
                    - highQualifiers.GetValueOrDefault(r.BowlerId)
                    - (oneBowler ? cash ?? 0m : 0m);

                return new PrizeListPlaceRow(
                    r.Place, r.BowlerId,
                    data.Bowlers[r.BowlerId].Name.ToDisplayName(),
                    data.Bowlers[r.BowlerId].Name.ToLegalName(),
                    data.Bowlers[r.BowlerId].UsbcId,
                    totals.TryGetValue(r.BowlerId, out var total) ? total : null,
                    r.Points,
                    Math.Max(money, 0m),
                    // A team's cash has its own side line.
                    oneBowler ? cash : null,
                    data.TitleEligible && r.Place == 1 && cash is null,
                    r.IsScholarship,
                    data.PinTotals.GetValueOrDefault(r.BowlerId));
            })
            .OrderBy(r => r.Place).ThenBy(r => r.Name, StringComparer.Ordinal)
            .ToList();

        var results = data.Results.ToDictionary(r => r.BowlerId);
        var sides = prizes
            .Where(p => !(oneBowler && p.Kind == SidePrizeKind.TitleEntryCash))
            .Select(p => new PrizeListSideRow(
                p.Kind.Name, p.BallReason?.Name, p.BowlerId,
                data.Bowlers[p.BowlerId].Name.ToDisplayName(),
                data.Bowlers[p.BowlerId].Name.ToLegalName(),
                data.Bowlers[p.BowlerId].UsbcId,
                totals.TryGetValue(p.BowlerId, out var total) ? total : null,
                p.Kind == SidePrizeKind.HighSideCut
                    ? data.Suggestion.SideCutNames.GetValueOrDefault(p.BowlerId) : null,
                p.Amount,
                p.Kind == SidePrizeKind.HighQualifier
                    ? results.GetValueOrDefault(p.BowlerId)?.IsScholarship ?? false
                    : p.IsScholarship))
            .OrderBy(p => SidePrizeKind.FromName(p.Kind).Value)
            .ThenBy(p => p.BallReason, StringComparer.Ordinal)
            .ThenBy(p => p.Name, StringComparer.Ordinal)
            .ToList();

        return new(data.TournamentName, data.CenterName, data.StartDate, data.EndDate, data.Entries,
            data.Finalists, data.LanePatterns, places, sides);
    }

    /// <summary>A hash of what a copy prints. The public copy prints no member IDs, so they do not count there.</summary>
    public static string Fingerprint(PrizeListModel model, PrizeListCopy copy)
    {
        // Each copy hashes only what it prints: USBC has pins and games, public has qualifying and points.
        var printed = copy == PrizeListCopy.Usbc ? model with
        {
            Places = [.. model.Places.Select(p => p with { QualifyingTotal = null, Points = 0 })],
            SidePrizes = [.. model.SidePrizes.Where(p => SidePrizeKind.FromName(p.Kind) != SidePrizeKind.Ball)]
        } : model with
        {
            Places = [.. model.Places.Select(p => p with { UsbcId = null, Played = null })],
            SidePrizes = [.. model.SidePrizes.Select(p => p with { UsbcId = null })]
        };

        return Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(printed)));
    }
}
```

`BowlerId` must serialize as its value (check its JSON converter); otherwise map ids to strings in the rows.

#### `Features/Tournaments/PrizeListReports/PrizeListWriter.cs`

```csharp
internal sealed record SavedPrizeListCopy(TournamentArtifactId ArtifactId, DateTimeOffset MadeAtUtc);
internal sealed record SavedPrizeListCopies(SavedPrizeListCopy Public, SavedPrizeListCopy Usbc);

internal sealed class PrizeListWriter(
    AppDbContext appDbContext,
    PrizeListReader reader,
    ReportHeadingReader headingReader,
    IFileStorageService fileStorageService,
    IKeyedLockProvider keyedLocks,
    IBackgroundJobScheduler backgroundJobScheduler,
    IFusionCache cache,
    TimeProvider timeProvider)
{
    public async Task<ErrorOr<SavedPrizeListCopies>> MakeAsync(TournamentId id, CancellationToken ct)
    {
        using var held = await keyedLocks.TryAcquireAsync(PrizeListLock.Key(id), TimeSpan.FromSeconds(30), ct);
        if (held is null)
        {
            return TournamentPrizeListErrors.Busy;
        }

        var data = await reader.ReadAsync(id, ct);
        if (data.IsError)
        {
            return data.Errors;
        }

        if (!data.Value.IsOpen)
        {
            return TournamentPrizeListErrors.NotOpen;
        }

        if (data.Value.SavedPrizes is not { } prizes)
        {
            return TournamentPrizeListErrors.NotSaved;
        }

        var model = PrizeListModelBuilder.Build(data.Value, prizes);
        var heading = await headingReader.ReadAsync(id, ct);
        var now = timeProvider.GetUtcNow();
        var printedAt = TimeZoneInfo.ConvertTime(now, EasternTimeZone.Instance);

        List<(PrizeListCopy Copy, StoredFile File)> uploaded = [];
        List<StoredFile> replaced = [];
        Dictionary<PrizeListCopy, TournamentArtifact> saved = [];

        try
        {
            foreach (var copy in PrizeListCopy.List.OrderBy(c => c.Value))
            {
                var pdf = PrizeListDocument.Generate(heading, printedAt, PrizeListContent.From(model, copy));
                uploaded.Add((copy, await UploadAsync(pdf, copy, data.Value.StartDate, ct)));
            }

            var existing = await appDbContext.TournamentArtifacts
                .Where(a => a.TournamentId == id && a.PrizeListCopy != null)
                .ToListAsync(ct);

            foreach (var (copy, file) in uploaded)
            {
                var fingerprint = PrizeListModelBuilder.Fingerprint(model, copy);
                var artifact = existing.Find(a => a.PrizeListCopy == copy);

                if (artifact is null)
                {
                    artifact = TournamentArtifact.CreateFromPrizeList(id, copy, file, fingerprint, now);
                    appDbContext.TournamentArtifacts.Add(artifact);
                }
                else
                {
                    replaced.Add(artifact.File);
                    artifact.ReplacePrizeListFile(file, fingerprint, now);
                }

                saved[copy] = artifact;
            }

            // Both copies or neither.
            await appDbContext.SaveChangesAsync(ct);
        }
        catch
        {
            foreach (var (_, file) in uploaded)
            {
                await fileStorageService.DeleteAsync(file.Container, file.Path, CancellationToken.None);
            }

            throw;
        }

        await cache.RemoveByTagAsync($"neba:tournaments:{id}", token: CancellationToken.None);

        if (replaced.Count > 0)
        {
            backgroundJobScheduler.Enqueue(new DeleteStoredFilesJob
            {
                Files = [.. replaced.Select(f => new BlobReference { Container = f.Container, Path = f.Path })]
            });
        }

        return new SavedPrizeListCopies(
            new(saved[PrizeListCopy.Public].Id, now), new(saved[PrizeListCopy.Usbc].Id, now));
    }

    // UploadAsync: as SavedReportWriter.UploadAsync, path
    // $"{TournamentArtifactFiles.Folder}/reports/{Ulid.NewUlid()}-{startDate:yyyy-MM-dd}-prize-list[-usbc].pdf".
}
```

`ApplicationConfiguration.AddServices`: `AddScoped` for `TournamentEntryCountReader`, `PrizeListReader`, `PrizeListWriter`.

#### Use case `GetPrizeList`

```csharp
internal sealed record GetPrizeListQuery : IQuery<ErrorOr<PrizeListDto>>
{
    public required TournamentId TournamentId { get; init; }
}

internal sealed record PrizeListDto
{
    public required bool IsOpen { get; init; }
    public required string TournamentType { get; init; }
    public required int TeamSize { get; init; }
    public required DateTimeOffset? SavedAtUtc { get; init; }
    public required IReadOnlyCollection<SidePrizeDto> SidePrizes { get; init; }
    public required IReadOnlyCollection<SidePrizeDto> Suggestions { get; init; }
    public required IReadOnlyCollection<SideCutCandidateDto> SideCutCandidates { get; init; }
    public required IReadOnlyCollection<PrizeBowlerDto> Bowlers { get; init; }
    public required IReadOnlyCollection<PrizeBowlerDto> UnusedEntryHolders { get; init; }
    public required IReadOnlyCollection<PlacePrizeDto> PlacePrizes { get; init; }
    public required SavedCopyDto? PublicCopy { get; init; }
    public required SavedCopyDto? UsbcCopy { get; init; }
    public required bool TitleEligible { get; init; }
    public required decimal? HighSideCutTotal { get; init; }
    public required decimal? DefaultTitleEntryCash { get; init; }
    public required decimal? UnusedEntryAmount { get; init; }
    public required IReadOnlyCollection<TitleWinnerDto> TitleWinners { get; init; }
}

internal sealed record SidePrizeDto(string Kind, string? BallReason, string BowlerId, decimal? Amount, bool IsScholarship);
internal sealed record SideCutCandidateDto(string BowlerId, int Total, string SideCutName);
internal sealed record PrizeBowlerDto(
    string BowlerId, string Name, bool MayTakeScholarship, int? QualifyingTotal, bool IsRemoved);
internal sealed record TitleWinnerDto(string BowlerId, string? EarlierTitleName, DateOnly? EarlierTitleEndDate);
internal sealed record PlacePrizeDto(
    int Place, string BowlerId, string Name, int? QualifyingTotal, int Points, decimal PlaceMoney,
    decimal RecordedMoney, decimal? TitleEntryCash, bool ChampionsEntry, bool IsScholarship);
internal sealed record SavedCopyDto(string ArtifactId, DateTimeOffset MadeAtUtc, bool IsOutOfDate);
```

Handler core:

```csharp
var read = await reader.ReadAsync(query.TournamentId, ct);
if (read.IsError)
{
    return read.Errors;
}

var data = read.Value;
var suggestions = data.IsOpen
    ? SidePrizeSuggester.Suggest(data.Suggestion, data.Minors)
    : new SidePrizeSuggestions([], []);

// Until the first save the page shows what is suggested.
var shown = data.SavedPrizes ?? suggestions.Prizes;
var model = PrizeListModelBuilder.Build(data, shown);

var results = data.Results.ToDictionary(r => r.BowlerId);

var copies = await appDbContext.TournamentArtifacts.AsNoTracking()
    .Where(a => a.TournamentId == query.TournamentId && a.PrizeListCopy != null)
    .Select(a => new { a.PrizeListCopy, a.Id, a.AddedAtUtc, a.SourceFingerprint })
    .ToListAsync(ct);

SavedCopyDto? Copy(PrizeListCopy copy)
    => copies.Find(c => c.PrizeListCopy == copy) is { } c
        ? new(c.Id.ToString(), c.AddedAtUtc,
            data.SavedPrizes is null || c.SourceFingerprint != PrizeListModelBuilder.Fingerprint(model, copy))
        : null;
```

The rest of the handler (bowler lists, title winners) is under "Fields the page needs" below.

Request, validator and summary:

```csharp
internal sealed class GetPrizeListRequest
{
    public required string TournamentId { get; set; }
}

internal sealed class GetPrizeListRequestValidator : Validator<GetPrizeListRequest>
{
    public GetPrizeListRequestValidator()
        => RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "GetPrizeListRequest.TournamentId");
}
```

Endpoint: `internal sealed class GetPrizeListEndpoint : Endpoint<GetPrizeListRequest, PrizeListResponse>`, shaped as `ListFinalsReportsEndpoint`: `Get("{tournamentId}/prize-list")`, `Group<TournamentsEndpointGroup>()`, version set "Tournaments" 1.0, `Policies(PermissionCatalog.ManagePrizeList.PolicyName)`, `PreProcessor<NoStorePreProcessor<GetPrizeListRequest>>()`, `WithName("GetPrizeList")`, `WithTags("Admin")`, 200/400/401/403/404/500; 404 on `ErrorType.NotFound`; maps DTO to response one to one.

Summary (all three): "Gets / Saves / Makes a tournament's prize list.", `ExampleRequest` with ULID `01JZ8K3M4N5P6Q7R8S9T0V1W2X`, one `Response` per status; bodies typed `Response<PrizeListResponse>(200, ...)`, `Response<MadePrizeListResponse>(200, ...)`, problems `Response<ProblemDetails>(code, ..., contentType: MediaTypeNames.Application.ProblemJson)`.

#### Fields the page needs

The DTOs above already hold the new properties. `BowlerTitlesReader` (`NebaTitle` holds dates only, so the name needs its own query):

```csharp
internal sealed record HeldEntry(BowlerId BowlerId, string TournamentName, DateOnly EndDate);

/// <summary>The first title each bowler won in [from, before).</summary>
public async Task<IReadOnlyDictionary<BowlerId, HeldEntry>> LoadHeldEntriesAsync(
    IReadOnlyCollection<BowlerId> bowlerIds, DateOnly? from, DateOnly before, CancellationToken cancellationToken)
{
    var ids = bowlerIds.ToArray();
    var since = from ?? DateOnly.MinValue;

    var historical = await appDbContext.HistoricalTournamentChampions.AsNoTracking()
        .Where(c => ids.Contains(c.Bowler.Id) && c.Tournament.EndDate >= since && c.Tournament.EndDate < before)
        .Select(c => new { BowlerId = c.Bowler.Id, c.Tournament.Name, c.Tournament.EndDate })
        .ToListAsync(cancellationToken);

    var recorded = await appDbContext.Tournaments.AsNoTracking()
        .Where(t => t.TitleEligible && t.EndDate >= since && t.EndDate < before)
        .SelectMany(t => t.Results
            .Where(r => r.Place == 1 && ids.Contains(r.Bowler.Id))
            .Select(r => new { BowlerId = r.Bowler.Id, t.Name, t.EndDate }))
        .ToListAsync(cancellationToken);

    return historical.Concat(recorded)
        .GroupBy(row => row.BowlerId)
        .ToDictionary(
            group => group.Key,
            group => group.OrderBy(row => row.EndDate)
                .Select(row => new HeldEntry(row.BowlerId, row.Name, row.EndDate))
                .First());
}
```

`PrizeListData` holds `HighSideCutTotal` (from the saved list), `TitleCashAmount` (already read in `ReadAsync`), `UnusedEntryAmount` (`EntryFee` in the header projection, only for a Tournament of Champions) and `HeldEntries` (`LoadHeldEntriesAsync(winners, previousChampionsEnd, header.EndDate)`; empty for a Tournament of Champions and when not title eligible). `cashTitleIds` stays as written, from `ChampionsEntry.PaysCash`; `HeldEntries` only names the title. Map `DefaultTitleEntryCash` from `TitleCashAmount`, `TitleEligible` and `HighSideCutTotal` from the data.

`GetPrizeListQueryHandler`:

```csharp
var saved = data.SavedPrizes ?? [];

PrizeBowlerDto Bowler(BowlerId id, bool removed) => new(
    id.ToString(),
    data.Bowlers[id].Name.ToDisplayName(),
    data.Minors.Contains(id)
        || (results.GetValueOrDefault(id)?.IsScholarship ?? false)
        || saved.Any(p => p.BowlerId == id && p.IsScholarship),
    totals.TryGetValue(id, out var total) ? total : null,
    removed);

var bowlers = data.TournamentBowlerIds
    .Union(saved.Where(p => p.Kind != SidePrizeKind.UnusedEntry).Select(p => p.BowlerId))
    .Select(id => Bowler(id, !data.TournamentBowlerIds.Contains(id)))
    .OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
    .ToList();

var holders = data.UnusedEntryHolderIds
    .Union(saved.Where(p => p.Kind == SidePrizeKind.UnusedEntry).Select(p => p.BowlerId))
    .Select(id => Bowler(id, !data.UnusedEntryHolderIds.Contains(id)))
    .OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
    .ToList();

var titleWinners = !data.TitleEligible
    ? []
    : data.Results.Where(r => r.Place == 1)
        .Select(r => data.HeldEntries.GetValueOrDefault(r.BowlerId) is { } held
            ? new TitleWinnerDto(r.BowlerId.ToString(), held.TournamentName, held.EndDate)
            : new TitleWinnerDto(r.BowlerId.ToString(), null, null))
        .ToList();
// totals: data.Suggestion.Order, keyed by BowlerId, as in PrizeListModelBuilder.
```

#### Use case `SavePrizeList`

`Features/Tournaments/PrizeListLock.cs` (commit 10; the writer in commit 11 uses it too):

```csharp
/// <summary>One save or make at a time for a tournament's prize list.</summary>
internal static class PrizeListLock
{
    public static string Key(TournamentId id) => $"prize-list:{id}";
}
```

```csharp
internal sealed record SavePrizeListCommand : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }
    public required IReadOnlyCollection<SidePrizeDefinition> SidePrizes { get; init; }
    public required decimal? HighSideCutTotal { get; init; }
    public required IReadOnlyCollection<PlaceScholarshipMark> PlaceMarks { get; init; }
}

internal sealed record PlaceScholarshipMark(BowlerId BowlerId, bool IsScholarship);

internal sealed class SavePrizeListCommandHandler(
    AppDbContext db, PrizeListReader reader, IKeyedLockProvider locks, IFusionCache cache, TimeProvider clock)
    : ICommandHandler<SavePrizeListCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(SavePrizeListCommand command, CancellationToken ct)
    {
        using var held = await locks.TryAcquireAsync(
            PrizeListLock.Key(command.TournamentId), TimeSpan.FromSeconds(30), ct);
        if (held is null)
        {
            return TournamentPrizeListErrors.Busy;
        }

        var data = await reader.ReadAsync(command.TournamentId, ct);
        if (data.IsError)
        {
            return data.Errors;
        }

        var list = await db.Set<TournamentPrizeList>()
            .Include(l => l.SidePrizes)
            .SingleOrDefaultAsync(l => l.TournamentId == command.TournamentId, ct);
        if (list is null)
        {
            list = TournamentPrizeList.Create(command.TournamentId);
            db.Add(list);
        }

        var replaced = list.ReplaceSidePrizes(command.SidePrizes, command.HighSideCutTotal, data.Value.ToFacts(), clock.GetUtcNow());
        if (replaced.IsError)
        {
            return replaced.Errors;
        }

        Tournament? tournament = null;
        if (command.PlaceMarks.Count > 0)
        {
            var ids = command.PlaceMarks.Select(m => m.BowlerId).ToList();
            tournament = await db.Tournaments
                .Include(t => t.Results.Where(r => ids.Contains(r.BowlerId)))
                .SingleAsync(t => t.Id == command.TournamentId, ct);

            foreach (var mark in command.PlaceMarks)
            {
                var set = tournament.SetResultScholarship(
                    mark.BowlerId, mark.IsScholarship,
                    data.Value.Bowlers.GetValueOrDefault(mark.BowlerId)?.DateOfBirth);
                if (set.IsError)
                {
                    return set.Errors;
                }
            }
        }

        await db.SaveChangesAsync(ct);

        if (tournament is not null)
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Stats.SeasonTag(tournament.SeasonId), token: CancellationToken.None);
        }

        return Result.Updated;
    }
}
```

`db.Set<TournamentPrizeList>()`: use the DbSet name if the configuration draft adds one.

Request (Contracts, bound as `EditTournamentArtifactRequest` is) and validator:

```csharp
public sealed record SavePrizeListRequest
{
    /// <summary>The tournament, from the route.</summary>
    public required string TournamentId { get; init; }

    /// <summary>The side prizes and the changed place ticks.</summary>
    public required PrizeListInput PrizeList { get; init; }
}

public sealed record MakePrizeListRequest
{
    /// <summary>The tournament, from the route.</summary>
    public required string TournamentId { get; init; }
}
```

```csharp
internal sealed class SavePrizeListRequestValidator : Validator<SavePrizeListRequest>
{
    public SavePrizeListRequestValidator()
    {
        RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "SavePrizeListRequest.TournamentId");
        RuleFor(r => r.PrizeList).NotNull();

        When(r => r.PrizeList is not null, () =>
        {
            RuleFor(r => r.PrizeList.SidePrizes).NotNull();
            RuleFor(r => r.PrizeList.HighSideCutTotal).GreaterThan(0).LessThanOrEqualTo(9999.99m)
                .PrecisionScale(6, 2, ignoreTrailingZeros: true)
                .When(r => r.PrizeList.HighSideCutTotal is not null);
            RuleFor(r => r.PrizeList.PlaceMarks).NotNull()
                .Must(m => m is null || m.Select(x => x.BowlerId).Distinct().Count() == m.Count)
                .WithMessage("Mark each bowler once.");

            RuleForEach(r => r.PrizeList.SidePrizes).ChildRules(prize =>
            {
                prize.RuleFor(p => p.BowlerId).Must(BowlerIdFormat.IsUlid).WithMessage("Bowler ID is not a ULID.");
                prize.RuleFor(p => p.Kind).Must(v => SidePrizeKind.TryFromValue(v, out _));
                prize.RuleFor(p => p.BallReason)
                    .Must(v => v is null || BallPrizeReason.TryFromValue(v.Value, out _));
                prize.RuleFor(p => p.Amount).GreaterThan(0).LessThanOrEqualTo(9999.99m)
                    .PrecisionScale(6, 2, ignoreTrailingZeros: true).When(p => p.Amount is not null);
            });
            RuleForEach(r => r.PrizeList.PlaceMarks).ChildRules(mark =>
                mark.RuleFor(m => m.BowlerId).Must(BowlerIdFormat.IsUlid).WithMessage("Bowler ID is not a ULID."));
        });
    }
}
```

"Reason present exactly on a ball" stays in the domain (422), not here.

Endpoint: `Put("{tournamentId}/prize-list")`, same group, policy and no-store; 204/400/401/403/404/409/422/500. Maps with `SidePrizeKind.FromValue` and `BallPrizeReason.FromValue`, and `req.PrizeList.HighSideCutTotal` to the command's `HighSideCutTotal`. Errors: `TournamentArtifactResultSender.SendAsync` already maps 404, 409, 422; copy it to `PrizeListResultSender` so the name fits, then `Send.NoContentAsync`.

#### Use case `MakePrizeList`

```csharp
internal sealed record MakePrizeListCommand : ICommand<SavedPrizeListCopies>
{
    public required TournamentId TournamentId { get; init; }
}

internal sealed class MakePrizeListCommandHandler(PrizeListWriter writer)
    : ICommandHandler<MakePrizeListCommand, SavedPrizeListCopies>
{
    public Task<ErrorOr<SavedPrizeListCopies>> HandleAsync(MakePrizeListCommand command, CancellationToken ct)
        => writer.MakeAsync(command.TournamentId, ct);
}
```

`SavedPrizeListCopies` is the use case's result type and sits with the writer, as `SavedReport` does; add a `MadePrizeListDto` if the handler should own its DTO. Request and validator as `GetPrizeList`. Endpoint: `Put("{tournamentId}/prize-list/saved-copies")`, `.Accepts<MakePrizeListRequest>("*/*")`, `Description(..., clearDefaults: true)`, 200/400/401/403/404/409/500.

#### Contracts (`src/Neba.Api.Contracts/Tournaments/PrizeList/`)

```csharp
public interface IPrizeListApi
{
    [Get("/tournaments/{tournamentId}/prize-list")]
    Task<IApiResponse<PrizeListResponse>> GetPrizeListAsync(string tournamentId, CancellationToken cancellationToken = default);

    [Put("/tournaments/{tournamentId}/prize-list")]
    Task<IApiResponse> SavePrizeListAsync(
        string tournamentId, [Body] SavePrizeListRequest request, CancellationToken cancellationToken = default);

    [Put("/tournaments/{tournamentId}/prize-list/saved-copies")]
    Task<IApiResponse<MadePrizeListResponse>> MakePrizeListAsync(string tournamentId, CancellationToken cancellationToken = default);
}

public static class SidePrizeKindValues
{
    public const int HighQualifier = 1;
    public const int HighSideCut = 2;
    public const int Ball = 3;
    public const int TitleEntryCash = 4;
    public const int UnusedEntry = 5;
}

public static class SidePrizeKindNames
{
    public const string HighQualifier = "HighQualifier";
    public const string HighSideCut = "HighSideCut";
    public const string Ball = "Ball";
    public const string TitleEntryCash = "TitleEntryCash";
    public const string UnusedEntry = "UnusedEntry";
}

public static class BallPrizeReasonValues { public const int FirstOut = 1; public const int Raffle = 2; public const int Other = 3; }
public static class BallPrizeReasonNames { public const string FirstOut = "FirstOut"; public const string Raffle = "Raffle"; public const string Other = "Other"; }

public sealed record SidePrizeInput
{
    public required int Kind { get; init; }
    public int? BallReason { get; init; }
    public required string BowlerId { get; init; }
    public decimal? Amount { get; init; }
    public bool IsScholarship { get; init; }
}

public sealed record PlaceScholarshipInput
{
    public required string BowlerId { get; init; }
    public required bool IsScholarship { get; init; }
}
```

The input and response records, one file each. Each needs XML `<summary>` and `<example>` on every property (some are left out here). No USBC ID or birth date. Register `IPrizeListApi` with `AddRefitGeneratedClient<IPrizeListApi>()`.

```csharp
public sealed record PrizeListInput
{
    public required IReadOnlyCollection<SidePrizeInput> SidePrizes { get; init; }

    /// <summary>The high side cut prize before it is split; null when nobody has it.</summary>
    public decimal? HighSideCutTotal { get; init; }

    /// <summary>Only the place prize ticks staff changed.</summary>
    public required IReadOnlyCollection<PlaceScholarshipInput> PlaceMarks { get; init; }
}
```

```csharp
namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>A tournament's prize list as the portal page needs it.</summary>
public sealed record PrizeListResponse
{
    /// <summary>Whether prizes can be entered.</summary>
    public required bool IsOpen { get; init; }

    /// <summary>The format's name.</summary>
    /// <example>Singles</example>
    public required string TournamentType { get; init; }

    /// <summary>Bowlers per entry.</summary>
    /// <example>1</example>
    public required int TeamSize { get; init; }

    /// <summary>Whether first place earns a title.</summary>
    public required bool TitleEligible { get; init; }

    /// <summary>When the list was last saved; null when never.</summary>
    public DateTimeOffset? SavedAtUtc { get; init; }

    /// <summary>The saved high side cut total.</summary>
    public decimal? HighSideCutTotal { get; init; }

    /// <summary>The starting amount for title entry cash.</summary>
    public decimal? DefaultTitleEntryCash { get; init; }

    /// <summary>The starting amount for an unused entry; null unless this is a Tournament of Champions.</summary>
    public decimal? UnusedEntryAmount { get; init; }

    /// <summary>The saved side prizes.</summary>
    public required IReadOnlyCollection<SidePrizeResponse> SidePrizes { get; init; }

    /// <summary>What the scores suggest.</summary>
    public required IReadOnlyCollection<SidePrizeResponse> Suggestions { get; init; }

    /// <summary>Side cut bowlers out of the money.</summary>
    public required IReadOnlyCollection<SideCutCandidateResponse> SideCutCandidates { get; init; }

    /// <summary>The tournament's bowlers, by name.</summary>
    public required IReadOnlyCollection<PrizeBowlerResponse> Bowlers { get; init; }

    /// <summary>Holders of an entry who did not bowl this Tournament of Champions.</summary>
    public required IReadOnlyCollection<PrizeBowlerResponse> UnusedEntryHolders { get; init; }

    /// <summary>Place prizes, by place.</summary>
    public required IReadOnlyCollection<PlacePrizeResponse> PlacePrizes { get; init; }

    /// <summary>First place winners of a title-earning tournament.</summary>
    public required IReadOnlyCollection<TitleWinnerResponse> TitleWinners { get; init; }

    /// <summary>The saved public list.</summary>
    public SavedPrizeListCopyResponse? PublicCopy { get; init; }

    /// <summary>The saved USBC copy.</summary>
    public SavedPrizeListCopyResponse? UsbcCopy { get; init; }
}

public sealed record SidePrizeResponse
{
    /// <example>HighSideCut</example>
    public required string Kind { get; init; }

    /// <example>FirstOut</example>
    public string? BallReason { get; init; }

    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string BowlerId { get; init; }

    /// <example>50</example>
    public decimal? Amount { get; init; }

    public required bool IsScholarship { get; init; }
}

public sealed record SideCutCandidateResponse
{
    public required string BowlerId { get; init; }

    /// <example>1042</example>
    public required int Total { get; init; }

    /// <example>Senior</example>
    public required string SideCutName { get; init; }
}

public sealed record PrizeBowlerResponse
{
    public required string BowlerId { get; init; }

    /// <summary>The display name.</summary>
    public required string Name { get; init; }

    public required bool MayTakeScholarship { get; init; }

    /// <summary>Best qualifying total, when there is one.</summary>
    public int? QualifyingTotal { get; init; }

    /// <summary>True for a saved winner the tournament's records no longer support.</summary>
    public required bool IsRemoved { get; init; }
}

public sealed record PlacePrizeResponse
{
    public required int Place { get; init; }
    public required string BowlerId { get; init; }
    public required string Name { get; init; }
    public int? QualifyingTotal { get; init; }
    public required int Points { get; init; }

    /// <summary>Place money after the other lines come off.</summary>
    public required decimal PlaceMoney { get; init; }

    /// <summary>The money the result holds.</summary>
    public required decimal RecordedMoney { get; init; }

    public decimal? TitleEntryCash { get; init; }
    public required bool ChampionsEntry { get; init; }
    public required bool IsScholarship { get; init; }
}

public sealed record TitleWinnerResponse
{
    public required string BowlerId { get; init; }

    /// <summary>The earlier title that holds their entry; null when none.</summary>
    public string? EarlierTitleName { get; init; }

    public DateOnly? EarlierTitleEndDate { get; init; }
}

public sealed record SavedPrizeListCopyResponse
{
    public required string ArtifactId { get; init; }
    public required DateTimeOffset MadeAtUtc { get; init; }
    public required bool IsOutOfDate { get; init; }
}

public sealed record MadePrizeListResponse
{
    public required SavedPrizeListCopyResponse Public { get; init; }
    public required SavedPrizeListCopyResponse Usbc { get; init; }
}
```

#### Permission and seeder

`src/Neba.Api.Contracts/Security/Permission.cs`, Tournaments region, not in `TournamentManagementPermissions`:

```csharp
/// <summary>
/// Permission to record side prizes and SMART marks and make the prize list. Held by Admin, Webmaster, Manager and
/// Tournament Director.
/// </summary>
public static readonly Permissions ManagePrizeList = new("Tournaments.ManagePrizeList", "Manage Prize List");
```

`Security/Infrastructure/SecurityRoleSeeder.cs`: add `Permissions.ManagePrizeList,` after `Permissions.PrintFinalsReports` in the Webmaster, Manager and TournamentDirector lists. Admin takes `Permissions.List`.

#### PDF (`Features/Tournaments/PrizeListReports/`)

`PrizeListContent.From(model, copy)` turns the model into printable strings; `PrizeListDocument` only lays them out.

```csharp
// Public places: Score is qualifying, Points is set, Games is "".
// USBC places: Score is total pins, Games is set, Points is "".
internal sealed record PrizeListLine(
    string Place, string Name, string? UsbcId, string Score, string Games, string Points, string Prize, bool Smart);

internal sealed record PrizeListContent(
    IReadOnlyList<string> Facts, IReadOnlyList<PrizeListLine> Places, IReadOnlyList<PrizeListLine> SidePrizes,
    bool ShowsUsbcIds)
{
    public static PrizeListContent From(PrizeListModel model, PrizeListCopy copy);
}
```

Rules in `From`:
- Facts: `Entries: n`, `Finalists: n`, `Lane pattern: a; b` (left out when unknown or empty).
- Place prize text: money as `$#,##0.##` when above 0; then, on the public copy, `ToC Entry Paid out $x` or `+ ToC Entry` on its own line.
- A place line with no place money left, no title entry cash and no Tournament of Champions entry is left out here, not in the model: the page needs every result.
- Shared places print the number on the first of the group only.
- The USBC copy has no ball lines (`From` drops them for `PrizeListCopy.Usbc`).
- USBC place lines print one amount: place money plus title entry cash. A team's `TitleEntryCash` side line is added to that winner's place line and dropped from the side table. A used entry prints nothing, so no "Tournament of Champions entry" text.
- Side prize label: High qualifier, High side cut ({side cut name}), ToC Entry Paid out, Unused Tournament of Champions entry. A ball's label is its reason: "First out of the money", "Raffle", or "Other"; its award is "Bowling ball certificate", with no value.
- The USBC copy passes `ReportDocument.UsbcLogo` as the heading's `TopLogo`; the public copy passes none.
- Names: the public copy prints `Name` (display name), the USBC copy `LegalName`. The page and API show display names only.
- `UsbcId` set only for the USBC copy (blank when the bowler has none).
- `Smart` prints as "SMART" beside the money, with a key line under the table.

```csharp
internal static class PrizeListDocument
{
    public static byte[] Generate(TournamentReportHeading heading, DateTimeOffset printedAt, PrizeListContent content)
        => Build(heading, printedAt, content).GeneratePdf();

    internal static IDocument Build(TournamentReportHeading heading, DateTimeOffset printedAt, PrizeListContent content)
        => ReportDocument.Create(
            new ReportHeading(heading.TournamentName, Subtitle(heading), heading.Logo, printedAt,
                TopLogo: content.ShowsUsbcIds ? ReportDocument.UsbcLogo : null),
            page => page.Column(column =>
            {
                column.Spacing(9);
                column.Item().Text(string.Join("   ", content.Facts));
                column.Item().Element(item => Table(item, "Place prizes", content.Places, content.ShowsUsbcIds, showPoints: true));

                if (content.SidePrizes.Count > 0)
                {
                    column.Item().Element(item => Table(item, "Side prizes", content.SidePrizes, content.ShowsUsbcIds, showPoints: false));
                }
            }));

    // Subtitle: "Prize list, {center}, {dates}", one date when start and end match.
    // Table: QuestPDF table with a repeating header row.
    //   Public places: place | bowler | qualifying | points | prize.
    //   USBC places:   place | bowler | USBC ID | total pins | games | prize.
    //   Side prizes:   prize | bowler | USBC ID (USBC only) | score | award.
}
```

Report header changes (commit 11):

```csharp
// Reports/ReportHeading.cs: add as the last parameter, with its <param> line.
byte[]? TopLogo = null

// Reports/ReportDocument.cs, first lines of Titles:
if (heading.TopLogo is not null)
{
    column.Item().AlignCenter().Height(36).Image(heading.TopLogo).FitArea();
}

// UsbcLogo: loaded like NebaLogo, from "Neba.Api.Reports.Assets.usbc-logo.png".
internal static byte[] UsbcLogo { get; } = LoadLogo("usbc-logo.png");
```

Turn `LoadNebaLogo` into `LoadLogo(string fileName)` and use it for both. In `Neba.Api.csproj` add `<EmbeddedResource Include="Reports\Assets\usbc-logo.png" />`.

#### `GetBowlerYearlyEarnings`: side prize list

Assumed from the reader draft: `BowlerYearlyEarnings.SidePrizes` of
`SidePrizeEarningRow(TournamentId TournamentId, string TournamentName, DateOnly EndDate, SidePrizeKind Kind, decimal Amount, bool IsScholarship)`, holding rows with `CountsAsEarnings`, SMART ones included.

```csharp
// BowlerYearlyEarningsDto
public required IReadOnlyCollection<SidePrizeEarningDto> SidePrizes { get; init; }

internal sealed record SidePrizeEarningDto
{
    public required TournamentId TournamentId { get; init; }
    public required string TournamentName { get; init; }
    public required DateOnly EndDate { get; init; }
    public required string Kind { get; init; }
    public required decimal Amount { get; init; }
    public required bool IsScholarship { get; init; }
}

// handler
SidePrizes = [.. earnings.SidePrizes.Select(p => new SidePrizeEarningDto
{
    TournamentId = p.TournamentId, TournamentName = p.TournamentName, EndDate = p.EndDate,
    Kind = p.Kind.Name, Amount = p.Amount, IsScholarship = p.IsScholarship
})],

// endpoint
SidePrizeEarnings = [.. dto.SidePrizes.Select(p => new SidePrizeEarningResponse
{
    TournamentId = p.TournamentId.Value.ToString(), TournamentName = p.TournamentName, EndDate = p.EndDate,
    Kind = p.Kind, Amount = p.Amount, IsScholarship = p.IsScholarship
})],
```

Contract: `public required IReadOnlyCollection<SidePrizeEarningResponse> SidePrizeEarnings { get; init; }` in `BowlerYearlyEarningsResponse.cs`, plus the record with the same six properties. Summary example: `SidePrizeEarnings = []`. Description adds "side prize".

#### Season winnings

`Features/Stats/Calculation/SeasonStatsInput.cs`:

```csharp
// Side cash that no result holds, SMART included.
internal sealed record SideCashRow(BowlerId BowlerId, TournamentId TournamentId, decimal Amount);
// last parameter of SeasonStatsInput
IReadOnlyCollection<SideCashRow> SideCash
```

`SeasonStatsBuilder.BuildAsync`:

```csharp
var tournamentIds = tournaments.Where(t =>
        t.Status == TournamentStatus.Completed || t.Status == TournamentStatus.Truncated)
    .Select(t => t.Id).ToList();

var sideCash = await db.Set<TournamentPrizeList>().AsNoTracking()
    .Where(l => tournamentIds.Contains(l.TournamentId))
    .SelectMany(l => l.SidePrizes
        .Where(p => p.CountsAsEarnings)
        .Select(p => new SideCashRow(p.BowlerId, l.TournamentId, p.Amount!.Value)))
    .ToListAsync(ct);
```

Also: add `sideCash` ids to `participants`, to `ReadParticipantsAsync` (so the Software's details are read for them), and pass `sideCash` to `Compute`. An unused entry holder may have no other row in the season.

`BowlerSeasonStatsCalculator.Compute`:

```csharp
var sideCashByBowlerId = input.SideCash.GroupBy(c => c.BowlerId).ToDictionary(g => g.Key, g => g.Sum(c => c.Amount));
// bowlerIds: add .Concat(input.SideCash.Select(c => c.BowlerId))
var tournamentWinnings = bowlerResults.Sum(r => r.PrizeMoney) + sideCashByBowlerId.GetValueOrDefault(bowlerId);
```

Side cash adds nothing to cashes, finals or tournament counts. `GetSeasonStatsQueryHandler` reads the stored figure, so it does not change.

When to work out again: `Features/Stats/RegenerateOnSidePrizeCashChanged/RegenerateOnSidePrizeCashChanged.cs` (found by the job scan):

```csharp
internal sealed class RegenerateOnSidePrizeCashChanged(AppDbContext db, SeasonStatsRegenerator regenerator)
    : IDomainEventJob<SidePrizeCashChanged>
{
    public async Task HandleAsync(SidePrizeCashChanged domainEvent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        var tournament = await db.Tournaments.AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == domainEvent.TournamentId, ct);
        if (tournament is { IsFinished: true })
        {
            await regenerator.RegenerateAsync(tournament.SeasonId, ct);
        }
    }
}
```

A place SMART tick alone needs only the cache eviction: winnings include all place money, and the scholarship total is read live.

### Tests

- Domain: aggregate and child rules; suggester by roll call row, tie and type; shared seeding order (finals cut tests stay green); USBC audience refusal.
- Database: round trip, checks, unique indexes, delete behaviour.
- Endpoints, handlers, validators, summaries, authorization; lock; failed make keeps old copies; fingerprint.
- Earnings: side cut counts; SMART is 0 with the bowler listed; high qualifier not counted twice; balls never count; year and status; a sent return is flagged after a change.
- PDF content. A factory for every new type.
- The fingerprint differs when only a bowler changes (proves typed IDs serialize to their values).
- Season winnings include all side cash, SMART included.
- The USBC copy prints legal names, the public copy display names.
- The USBC copy has no ball lines.
- USBC place prize columns: Place, Bowler, USBC ID, Total Pins, Games, Prize. No points and no qualifying column. Total Pins and Games count every game the bowler bowled: all qualifying squads including re-entries, plus match play. No roll-off scores. The prize is one amount, with title entry cash added in; a used entry is not mentioned.
- Entry or cash by title order, including a Tournament of Champions win and doubles partners; title entry cash counted once: from place money in one-bowler events, from the side prize row in team events.

### Also

- Ubiquitous language: Prize List, Side Prize, High Qualifier, High Side Cut, First Out; extend Scholarship Prize. Permission row in `docs/policies/`.

### Not verified

- Whether every 2026 tournament has `ResultsRecordedAt`, finalists and squad scores on production. Without the first, its page stays closed until results are synced again.
- Whether squad scores arrive for team events, Tournament of Champions, Invitational, Masters and Youth.

### Notes from the code drafts

- An unused entry holder who bowled the Tournament of Champions but has no result would be listed as unused. The Software records a result for every entrant, so this is unlikely.
- Two bowlers with the same display name look alike in a picker.
- Nothing has been compiled and no migration generated; the migration shape below is expected, not EF output.
- Described but not written out, so build them with the `new-endpoint` skill: endpoint bodies, Summaries, response records, the `PrizeListReader` method, `PrizeListContent.From`, the PDF table and `UploadAsync`.
- Check while building: EF translates the three-part earnings union, the side cash `SelectMany` and `LoadWinnersAsync`; `SquadCutCalculator` accepts a null ratio; new `financial` tables need no role grants; how the audit classifies `Amount`.
- A season rework can stop with a "not regenerated" alert (missing scores), and a side prize save would then raise it. The compare-with-Software stats route may show side cash as a winnings difference.

## Phase 2: UI

Paths are under `src/Neba.Website.Server/`.

### The page

- Route `/tournaments/{Id}/portal/prize-list`, `<PageTitle>Prize List - BowlNEBA</PageTitle>`, `InteractiveServer` with `prerender: false`, policy `TournamentAreas.PrizeListPolicy`, `ManagementPageHeader` with `HelpDocName="prize-list"`, `DirtyFormGuard`. No JS module.
- Sidebar: "Prize List" in Wrap-up, above Reports, shown for team events too.
- Order: high qualifier, high side cut, balls, title entry cash, unused entry, place prizes (with SMART ticks), Save, Make prize list.

### Code draft: UI

Nothing here has been compiled. The code is the detail; "Behavior" after it is the intent. The contracts are in Phase 1.

#### `Tournaments/Portal/TournamentAreas.cs`

```csharp
/// <summary>The value of <c>Permissions.ManagePrizeList.PolicyName</c>, which an attribute cannot read.</summary>
public const string PrizeListPolicy = "Permission:Tournaments.ManagePrizeList";

public static readonly TournamentArea PrizeList = new()
{
    Name = "Prize List",
    Group = TournamentAreaGroups.WrapUp,
    Path = "prize-list",
    Icon = "emoji_events",
    Permission = Permissions.ManagePrizeList
};
```

`TournamentAreaCatalog.Registered`, last line (Reports stays last):

```csharp
TournamentAreas.Fines, TournamentAreas.PrizeList, TournamentAreas.Reports
```

#### `Services/ApiServicesConfiguration.cs`

```csharp
using Neba.Api.Contracts.Tournaments.PrizeList;

// in CarriesPrivateData, after IsSquadRegistrations(path)
    || IsPrizeList(path);

// Names beside money and SMART marks.
private static bool IsPrizeList(string path)
    => path.Split('/') is ["", "tournaments", _, "prize-list", ..];

// in AddApiServices, after ITournamentReportsApi
services.RegisterApiEndpoint<IPrizeListApi>(resilience: options =>
{
    // Making the list builds and uploads two PDFs, and may wait on another save.
    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(60);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(70);
    // Circuit breaker sampling duration must be at least double the attempt timeout.
    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(120);
    // A save or a make that timed out may still be running.
    DisableUnsafeRetries(options);
});
```

#### `Tournaments/Portal/PrizeList/PrizeListForm.cs` (new)

```csharp
using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.Website.Server.Tournaments.Portal.PrizeList;

/// <summary>The prize list as it is being edited.</summary>
public sealed class PrizeListForm
{
    /// <summary>What the high qualifier is paid unless staff change it.</summary>
    public const decimal DefaultHighQualifierAmount = 75m;

    /// <summary>The high side cut prize unless staff change it.</summary>
    public const decimal DefaultHighSideCutTotal = 50m;

    private const decimal MaxAmount = 9999.99m;
    private const string AmountMessage = "Enter an amount above 0, up to $9,999.99, with at most 2 decimals.";

    private readonly Dictionary<string, PrizeBowlerResponse> _bowlers = new(StringComparer.Ordinal);
    private int _nextBallKey;

    private PrizeListForm(PrizeListResponse response)
    {
        Response = response;

        foreach (var bowler in response.Bowlers.Concat(response.UnusedEntryHolders))
        {
            _bowlers.TryAdd(bowler.BowlerId, bowler);
        }

        var source = response.SavedAtUtc is null ? response.Suggestions : response.SidePrizes;

        HighQualifierIds = new string?[response.TeamSize];
        HighQualifierAmount = Text(DefaultHighQualifierAmount);
        FillHighQualifiers(source);

        SideCutTotal = Text(response.HighSideCutTotal ?? DefaultHighSideCutTotal);
        FillSideCuts(source);
        FillBalls(source);
        FillTitleLines(source);
        FillUnusedLines(source);

        // The result's own mark: a sync starts a minor's ticked.
        Places = [.. response.PlacePrizes.Select(place => new PlaceRow(place))];
    }

    public static PrizeListForm From(PrizeListResponse response) => new(response);

    public PrizeListResponse Response { get; }

    public bool IsTeamEvent => Response.TeamSize > 1;
    public bool ShowsHighSideCut => Response.TeamSize == 1;
    public bool ShowsBalls => Response.TeamSize <= 2;
    public bool ShowsRaffle => Response.TeamSize == 1;
    public bool ShowsTitleEntry => TitleLines.Count > 0;
    public bool ShowsUnusedEntry => UnusedLines.Count > 0;

    public IReadOnlyCollection<PrizeBowlerResponse> Bowlers => Response.Bowlers;

    public string?[] HighQualifierIds { get; }
    public string HighQualifierAmount { get; set; }
    public string SideCutTotal { get; set; }
    public List<SideCutRow> SideCuts { get; } = [];
    public List<BallRow> Balls { get; } = [];
    public List<CashLine> TitleLines { get; } = [];
    public List<CashLine> UnusedLines { get; } = [];
    public IReadOnlyList<PlaceRow> Places { get; }

    public PrizeBowlerResponse? Bowler(string? bowlerId)
        => bowlerId is null ? null : _bowlers.GetValueOrDefault(bowlerId);

    public string Name(string bowlerId) => Bowler(bowlerId)?.Name ?? "Unknown bowler";

    public bool MayTakeScholarship(string bowlerId) => Bowler(bowlerId)?.MayTakeScholarship ?? false;

    public BallRow AddBall(string reason, string? bowlerId = null)
    {
        var row = new BallRow { Key = _nextBallKey++, Reason = reason, BowlerId = bowlerId };
        Balls.Add(row);

        return row;
    }

    public void AddSideCutWinner(string bowlerId)
    {
        var row = SideCuts.Find(existing => existing.BowlerId == bowlerId);

        if (row is null)
        {
            row = SideCutRowFor(bowlerId);
            SideCuts.Add(row);
        }

        row.IsSelected = true;
    }

    /// <summary>The split to show: on a tie, or when rounding up changes a lone winner's share.</summary>
    public string? SplitText
    {
        get
        {
            var winners = SideCuts.Where(row => row.IsSelected).Select(row => Name(row.BowlerId)).ToList();

            if (winners.Count == 0 || !TryAmount(SideCutTotal, out var total))
            {
                return null;
            }

            // The same rounding as TournamentPrizeList.Share in the API.
            var share = decimal.Ceiling(total / winners.Count);

            if (winners.Count == 1)
            {
                return share == total ? null : $"{winners[0]} receives {Money(share)}.";
            }

            return $"Split {winners.Count.ToString(CultureInfo.InvariantCulture)} ways, each share rounded up to a whole dollar: "
                + $"{winners.Humanize("and")} receive {Money(share)} each, {Money(share * winners.Count)} in all.";
        }
    }

    public decimal HighQualifierCash(string bowlerId)
        => HighQualifierIds.Contains(bowlerId) && TryAmount(HighQualifierAmount, out var amount) ? amount : 0m;

    /// <summary>Title cash that is part of the place money. In team events it is extra money.</summary>
    public decimal? TitleCashInPlaceMoney(string bowlerId)
        => !IsTeamEvent
            && TitleLines.Find(line => line.BowlerId == bowlerId && line.IsCash) is { } line
            && TryAmount(line.Amount, out var amount)
                ? amount
                : null;

    public decimal PlaceMoney(PlaceRow row)
        => Math.Max(
            row.Place.RecordedMoney
                - HighQualifierCash(row.Place.BowlerId)
                - (TitleCashInPlaceMoney(row.Place.BowlerId) ?? 0m),
            0m);

    public IEnumerable<string> HighQualifierWarnings
    {
        get
        {
            if (!TryAmount(HighQualifierAmount, out var amount))
            {
                yield break;
            }

            foreach (var bowlerId in HighQualifierIds.OfType<string>())
            {
                var recorded = Places.FirstOrDefault(row => row.Place.BowlerId == bowlerId)?.Place.RecordedMoney ?? 0m;

                if (recorded < amount)
                {
                    yield return $"{Name(bowlerId)} is recorded with less than {Money(amount)}.";
                }
            }
        }
    }

    /// <summary>What stops a save, in page order.</summary>
    public IReadOnlyList<PrizeListProblem> Check()
    {
        List<PrizeListProblem> problems = [];

        CheckHighQualifiers(problems);
        CheckSideCuts(problems);
        CheckBalls(problems);
        CheckLines(problems, TitleLines, "pl-title-");
        CheckLines(problems, UnusedLines, "pl-unused-");

        return problems;
    }

    /// <summary>The request to save. Call only when <see cref="Check"/> finds nothing.</summary>
    public SavePrizeListRequest ToRequest(string tournamentId)
    {
        List<SidePrizeInput> prizes = [];

        prizes.AddRange(HighQualifierIds.OfType<string>().Select(id => new SidePrizeInput
        {
            Kind = SidePrizeKindValues.HighQualifier,
            BowlerId = id,
            Amount = Amount(HighQualifierAmount)
        }));

        var winners = SideCuts.Where(row => row.IsSelected).ToList();

        // The API splits the total, so winners carry no amount.
        prizes.AddRange(winners.Select(row => new SidePrizeInput
        {
            Kind = SidePrizeKindValues.HighSideCut,
            BowlerId = row.BowlerId,
            IsScholarship = MayTakeScholarship(row.BowlerId) && row.IsScholarship
        }));

        prizes.AddRange(Balls.Where(row => row.BowlerId is not null).Select(row => new SidePrizeInput
        {
            Kind = SidePrizeKindValues.Ball,
            BallReason = ReasonValue(row.Reason),
            BowlerId = row.BowlerId!
        }));

        prizes.AddRange(TitleLines.Where(line => line.IsCash).Select(line => new SidePrizeInput
        {
            Kind = SidePrizeKindValues.TitleEntryCash,
            BowlerId = line.BowlerId,
            Amount = Amount(line.Amount),
            // One-bowler cash follows the place prize's mark.
            IsScholarship = IsTeamEvent && MayTakeScholarship(line.BowlerId) && line.IsScholarship
        }));

        prizes.AddRange(UnusedLines.Where(line => line.IsCash).Select(line => new SidePrizeInput
        {
            Kind = SidePrizeKindValues.UnusedEntry,
            BowlerId = line.BowlerId,
            Amount = Amount(line.Amount),
            IsScholarship = MayTakeScholarship(line.BowlerId) && line.IsScholarship
        }));

        return new SavePrizeListRequest
        {
            TournamentId = tournamentId,
            PrizeList = new PrizeListInput
            {
                SidePrizes = prizes,
                HighSideCutTotal = winners.Count > 0 ? Amount(SideCutTotal) : null,
                PlaceMarks = [.. Places
                    .Where(row => row.IsScholarship != row.Place.IsScholarship)
                    .Select(row => new PlaceScholarshipInput
                    {
                        BowlerId = row.Place.BowlerId,
                        IsScholarship = row.IsScholarship
                    })]
            }
        };
    }

    public static string Money(decimal value) => "$" + value.ToString("#,##0.##", CultureInfo.InvariantCulture);

    private static string Text(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static bool TryAmount(string text, out decimal amount)
        => decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out amount)
            && amount > 0
            && amount <= MaxAmount
            && decimal.Round(amount, 2) == amount;

    private static decimal Amount(string text)
        => TryAmount(text, out var amount) ? amount : throw new InvalidOperationException("Check the form first.");

    private static int ReasonValue(string reason) => reason switch
    {
        BallPrizeReasonNames.FirstOut => BallPrizeReasonValues.FirstOut,
        BallPrizeReasonNames.Raffle => BallPrizeReasonValues.Raffle,
        _ => BallPrizeReasonValues.Other
    };

    private void FillHighQualifiers(IReadOnlyCollection<SidePrizeResponse> source)
    {
        var rows = source.Where(p => p.Kind == SidePrizeKindNames.HighQualifier).Take(Response.TeamSize).ToList();

        // Team events have no default: staff pick.
        if (IsTeamEvent && Response.SavedAtUtc is null)
        {
            return;
        }

        for (var i = 0; i < rows.Count; i++)
        {
            HighQualifierIds[i] = rows[i].BowlerId;
        }

        if (rows.Count > 0 && rows[0].Amount is { } amount)
        {
            HighQualifierAmount = Text(amount);
        }
    }

    private void FillSideCuts(IReadOnlyCollection<SidePrizeResponse> source)
    {
        if (!ShowsHighSideCut)
        {
            return;
        }

        SideCuts.AddRange(Response.SideCutCandidates.Select(candidate => new SideCutRow
        {
            BowlerId = candidate.BowlerId,
            SideCutName = candidate.SideCutName,
            Score = candidate.Total,
            IsScholarship = MayTakeScholarship(candidate.BowlerId)
        }));

        foreach (var prize in source.Where(p => p.Kind == SidePrizeKindNames.HighSideCut))
        {
            AddSideCutWinner(prize.BowlerId);
            SideCuts.Find(row => row.BowlerId == prize.BowlerId)!.IsScholarship = prize.IsScholarship;
        }
    }

    private SideCutRow SideCutRowFor(string bowlerId) => new()
    {
        BowlerId = bowlerId,
        Score = Bowler(bowlerId)?.QualifyingTotal,
        IsScholarship = MayTakeScholarship(bowlerId)
    };

    private void FillBalls(IReadOnlyCollection<SidePrizeResponse> source)
    {
        if (!ShowsBalls)
        {
            return;
        }

        foreach (var prize in source.Where(p => p.Kind == SidePrizeKindNames.Ball))
        {
            AddBall(prize.BallReason!, prize.BowlerId);
        }

        if (Response.SavedAtUtc is not null)
        {
            return;
        }

        // A first out for each partner; one-bowler events add the raffle.
        while (Balls.Count(row => row.Reason == BallPrizeReasonNames.FirstOut) < Response.TeamSize)
        {
            AddBall(BallPrizeReasonNames.FirstOut);
        }

        if (ShowsRaffle)
        {
            AddBall(BallPrizeReasonNames.Raffle);
        }
    }

    private void FillTitleLines(IReadOnlyCollection<SidePrizeResponse> source)
    {
        var cash = source.Where(p => p.Kind == SidePrizeKindNames.TitleEntryCash)
            .ToDictionary(p => p.BowlerId, StringComparer.Ordinal);

        foreach (var winner in Response.TitleWinners)
        {
            var saved = cash.GetValueOrDefault(winner.BowlerId);
            cash.Remove(winner.BowlerId);
            TitleLines.Add(Line(winner.BowlerId, saved, Response.DefaultTitleEntryCash, winner));
        }

        // Saved for someone who is no longer first: shown so staff can take it off.
        TitleLines.AddRange(cash.Values.Select(saved =>
            Line(saved.BowlerId, saved, Response.DefaultTitleEntryCash, winner: null)));
    }

    private void FillUnusedLines(IReadOnlyCollection<SidePrizeResponse> source)
    {
        var cash = source.Where(p => p.Kind == SidePrizeKindNames.UnusedEntry)
            .ToDictionary(p => p.BowlerId, StringComparer.Ordinal);

        UnusedLines.AddRange(Response.UnusedEntryHolders.Select(holder =>
            Line(holder.BowlerId, cash.GetValueOrDefault(holder.BowlerId), Response.UnusedEntryAmount, winner: null)));

        foreach (var line in UnusedLines)
        {
            line.IsStale = Bowler(line.BowlerId)?.IsRemoved ?? false;
        }
    }

    private CashLine Line(string bowlerId, SidePrizeResponse? saved, decimal? starting, TitleWinnerResponse? winner)
    {
        var amount = saved?.Amount ?? starting;

        return new CashLine
        {
            BowlerId = bowlerId,
            EarlierTitleName = winner?.EarlierTitleName,
            EarlierTitleEndDate = winner?.EarlierTitleEndDate,
            IsStale = winner is null,
            IsCash = saved is not null,
            Amount = amount is { } value ? Text(value) : string.Empty,
            IsScholarship = saved?.IsScholarship ?? MayTakeScholarship(bowlerId)
        };
    }

    private bool IsRemoved(string bowlerId) => Bowler(bowlerId)?.IsRemoved ?? false;

    private string RemovedMessage(string bowlerId)
        => $"{Name(bowlerId)} is no longer in this tournament's records. Take them off.";

    private void CheckHighQualifiers(List<PrizeListProblem> problems)
    {
        for (var i = 0; i < HighQualifierIds.Length; i++)
        {
            if (HighQualifierIds[i] is { } id && IsRemoved(id))
            {
                problems.Add(new("pl-hq-" + i.ToString(CultureInfo.InvariantCulture), RemovedMessage(id)));
            }
        }

        if (HighQualifierIds.Any(id => id is not null) && !TryAmount(HighQualifierAmount, out _))
        {
            problems.Add(new("pl-hq-amount", AmountMessage));
        }
    }

    private void CheckSideCuts(List<PrizeListProblem> problems)
    {
        if (!SideCuts.Exists(row => row.IsSelected))
        {
            return;
        }

        if (!TryAmount(SideCutTotal, out _))
        {
            problems.Add(new("pl-cut-total", AmountMessage));
        }

        problems.AddRange(SideCuts
            .Where(row => row.IsSelected && IsRemoved(row.BowlerId))
            .Select(row => new PrizeListProblem("pl-cut-" + row.BowlerId, RemovedMessage(row.BowlerId))));
    }

    private void CheckBalls(List<PrizeListProblem> problems)
    {
        HashSet<(string, string)> seen = [];

        foreach (var row in Balls)
        {
            var field = "pl-ball-" + row.Key.ToString(CultureInfo.InvariantCulture);

            if (row.BowlerId is null)
            {
                problems.Add(new(field, "Choose the bowler for this ball, or remove it."));
            }
            else if (IsRemoved(row.BowlerId))
            {
                problems.Add(new(field, RemovedMessage(row.BowlerId)));
            }
            else if (!seen.Add((row.BowlerId, row.Reason)))
            {
                problems.Add(new(field, $"{Name(row.BowlerId)} already has a ball for this reason."));
            }
        }
    }

    private void CheckLines(List<PrizeListProblem> problems, List<CashLine> lines, string prefix)
    {
        foreach (var line in lines.Where(line => line.IsCash))
        {
            if (line.IsStale)
            {
                problems.Add(new(prefix + line.BowlerId, RemovedMessage(line.BowlerId)));
            }
            else if (!TryAmount(line.Amount, out _))
            {
                problems.Add(new(prefix + line.BowlerId, AmountMessage));
            }
        }
    }
}

/// <summary>Something that stops a save, and the field it belongs to.</summary>
public sealed record PrizeListProblem(string FieldId, string Message);

public sealed class SideCutRow
{
    public required string BowlerId { get; init; }

    /// <summary>Null for someone staff added from outside the list.</summary>
    public string? SideCutName { get; init; }

    public int? Score { get; init; }
    public bool IsSelected { get; set; }
    public bool IsScholarship { get; set; }
}

public sealed class BallRow
{
    public required int Key { get; init; }
    public required string Reason { get; set; }
    public string? BowlerId { get; set; }
}

public sealed class CashLine
{
    public required string BowlerId { get; init; }
    public string? EarlierTitleName { get; init; }
    public DateOnly? EarlierTitleEndDate { get; init; }
    public bool IsStale { get; set; }
    public bool IsCash { get; set; }
    public required string Amount { get; set; }
    public bool IsScholarship { get; set; }
}

public sealed class PlaceRow(PlacePrizeResponse place)
{
    public PlacePrizeResponse Place { get; } = place;
    public bool IsScholarship { get; set; } = place.IsScholarship;
}
```

#### `PrizeList/PrizeListFocus.cs` (new)

```csharp
using Microsoft.AspNetCore.Components;

namespace Neba.Website.Server.Tournaments.Portal.PrizeList;

/// <summary>The field to focus after the next render. The section that holds it takes it.</summary>
public sealed class PrizeListFocus
{
    public string? Pending { get; set; }

    public async Task TakeAsync(IReadOnlyDictionary<string, ElementReference> fields)
    {
        if (Pending is { } id && fields.TryGetValue(id, out var field))
        {
            Pending = null;
            await field.FocusAsync();
        }
    }
}
```

#### `PrizeList/PrizeListPage.razor`

```razor
@page "/tournaments/{Id}/portal/prize-list"
@using System.Globalization
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management
@using Neba.Website.Server.Time
@attribute [Authorize(Policy = TournamentAreas.PrizeListPolicy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Prize List - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Prize List" HelpDocName="prize-list" />

<DelayedSkeleton IsLoading="@IsLoading" Label="Loading the prize list">
    <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Text" Rows="8" /></div></Skeleton>
    <ChildContent>
        @if (_isRefused)
        {
            <NebaAlert Severity="NotifySeverity.Warning" Title="No Access" Dismissible="false"
                       Message="You no longer have access to this prize list. Sign in again, or ask an admin." />
        }
        else if (_loadError is not null)
        {
            <NebaAlert Severity="NotifySeverity.Error" Title="Unable to Load" Message="@_loadError" Dismissible="false" />
            <button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadAsync">Try again</button>
        }
        else if (_form is not null)
        {
            <div class="pl">
                @if (!_form.Response.IsOpen)
                {
                    <p>@ClosedReason</p>
                    @if (_form.Response.PublicCopy is not null || _form.Response.UsbcCopy is not null)
                    {
                        <PrizeListCopies TournamentId="@_tournamentId" PublicCopy="@_form.Response.PublicCopy"
                                         UsbcCopy="@_form.Response.UsbcCopy" />
                    }
                }
                else
                {
                    <p class="pl-saved" role="status">@SavedText</p>

                    <fieldset class="pl-all" disabled="@IsBusy">
                        <HighQualifierSection Form="@_form" Problems="@_problems" Focus="_focus" OnChanged="Changed" />

                        @if (_form.ShowsHighSideCut)
                        {
                            <HighSideCutSection Form="@_form" Problems="@_problems" Focus="_focus" OnChanged="Changed" />
                        }
                        @if (_form.ShowsBalls)
                        {
                            <BallsSection Form="@_form" Problems="@_problems" Focus="_focus" OnChanged="Changed" />
                        }
                        @if (_form.ShowsTitleEntry)
                        {
                            <TitleEntrySection Form="@_form" Problems="@_problems" Focus="_focus" OnChanged="Changed" />
                        }
                        @if (_form.ShowsUnusedEntry)
                        {
                            <UnusedEntrySection Form="@_form" Problems="@_problems" Focus="_focus" OnChanged="Changed" />
                        }
                        <PlacePrizesTable Form="@_form" OnChanged="Changed" />
                    </fieldset>

                    @if (_actionError is not null)
                    {
                        <NebaAlert Severity="NotifySeverity.Error" Title="@_actionErrorTitle" Message="@_actionError"
                                   Dismissible="false" />
                    }

                    <div class="pl-actions">
                        <button type="button" class="neba-btn neba-btn-primary" disabled="@(!CanSave)" @onclick="SaveAsync">
                            @(_isSaving ? "Saving..." : "Save")
                        </button>
                        <button type="button" class="neba-btn neba-btn-secondary" disabled="@(MakeBlocked is not null)"
                                aria-describedby="pl-make-why" @onclick="MakeAsync">
                            @(_isMaking ? "Making..." : "Make prize list")
                        </button>
                        <span class="pl-hint" id="pl-make-why">@MakeBlocked</span>
                    </div>

                    <PrizeListCopies TournamentId="@_tournamentId" PublicCopy="@_form.Response.PublicCopy"
                                     UsbcCopy="@_form.Response.UsbcCopy" IsDirty="@_isDirty" />
                }
            </div>
        }
    </ChildContent>
</DelayedSkeleton>

<DirtyFormGuard IsDirty="@_isDirty" />
```

#### `PrizeList/PrizeListPage.razor.cs`

```csharp
using System.Globalization;

using ErrorOr;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Tournaments.Portal.PrizeList;

/// <summary>A tournament's side prizes, and the list of every prize paid.</summary>
public sealed partial class PrizeListPage : ComponentBase, IDisposable
{
    private const string Api = "PrizeList";

    private readonly PrizeListFocus _focus = new();
    private Dictionary<string, string> _problems = new(StringComparer.Ordinal);
    private CancellationTokenSource? _work;
    private bool _isDisposed;
    private string? _openId;

    // The API's own spelling of the ID, for the file links.
    private string _tournamentId = string.Empty;
    private string _status = string.Empty;
    private PrizeListForm? _form;
    private string? _loadError;
    private string? _actionError;
    private string _actionErrorTitle = string.Empty;
    private bool _isRefused;
    private bool _isDirty;
    private bool _isSaving;
    private bool _isMaking;

    [Inject] private ApiExecutor Executor { get; set; } = default!;

    [Inject] private IPrizeListApi PrizeListApi { get; set; } = default!;

    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;

    [Inject] private ToastService Toasts { get; set; } = default!;

    /// <summary>The tournament's ID, from the address.</summary>
    [Parameter]
    public string Id { get; set; } = string.Empty;

    private bool IsLoading => _form is null && _loadError is null && !_isRefused;

    private bool IsBusy => _isSaving || _isMaking;

    private bool CanSave => !IsBusy && _form is not null && (_isDirty || _form.Response.SavedAtUtc is null);

    private string? MakeBlocked
    {
        get
        {
            if (IsBusy)
            {
                return "Working...";
            }

            return _isDirty || _form?.Response.SavedAtUtc is null ? "Save before making the list." : null;
        }
    }

    private string SavedText
        => _form?.Response.SavedAtUtc is { } saved
            ? "Saved " + EasternTime.From(saved).ToString("MMMM d 'at' h:mm tt", CultureInfo.InvariantCulture) + "."
            : "Not saved yet. These are suggestions from the scores.";

    private string ClosedReason => _status switch
    {
        "Cancelled" => "This tournament was cancelled, so no prizes can be entered.",
        "Completed" or "Truncated"
            => "Prizes can be entered once this tournament's results arrive from the management software.",
        _ => "Prizes can be entered once the tournament is completed and its results have arrived from the management software."
    };

    // Blazor can reuse the page for another tournament. The load cancels the one before it.
    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        if (Id == _openId)
        {
            return Task.CompletedTask;
        }

        _openId = Id;

        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        _work?.Cancel();
        _work?.Dispose();
        _work = new CancellationTokenSource();
        var token = _work.Token;

        _form = null;
        _loadError = null;
        _actionError = null;
        _isRefused = false;
        _isDirty = false;
        _isSaving = false;
        _isMaking = false;
        _problems.Clear();
        _focus.Pending = null;

        var tournamentTask = TournamentLoader.LoadAsync(Id, token);
        var listTask = Executor.ExecuteAsync(Api, "GetPrizeList",
            ct => PrizeListApi.GetPrizeListAsync(Id, ct), token);
        await Task.WhenAll(tournamentTask, listTask);

        var tournament = await tournamentTask;
        var list = await listTask;

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (tournament.IsError)
        {
            _loadError = tournament.FirstError.Description;
        }
        else if (list.IsError)
        {
            ShowLoadError(list.FirstError);
        }
        else
        {
            _tournamentId = tournament.Value.Id;
            _status = tournament.Value.Status;
            _form = PrizeListForm.From(list.Value);
        }
    }

    // Reads again without the skeleton, so the page stays where it is.
    private async Task ReloadAsync()
    {
        var id = Id;
        var list = await Executor.ExecuteAsync(Api, "GetPrizeList",
            ct => PrizeListApi.GetPrizeListAsync(id, ct), _work!.Token);

        if (_isDisposed || id != Id)
        {
            return;
        }

        if (list.IsError)
        {
            _form = null;
            ShowLoadError(list.FirstError);
            return;
        }

        _form = PrizeListForm.From(list.Value);
    }

    private void Changed()
    {
        _isDirty = true;
        _actionError = null;

        // Clears messages as they are fixed; adds none before the next Save.
        if (_problems.Count > 0)
        {
            var left = _form!.Check().Select(problem => problem.FieldId).ToHashSet(StringComparer.Ordinal);
            _problems = _problems.Where(p => left.Contains(p.Key))
                .ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
        }
    }

    private async Task SaveAsync()
    {
        var problems = _form!.Check();
        _problems = problems.GroupBy(p => p.FieldId, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Message, StringComparer.Ordinal);
        _actionError = null;

        if (problems.Count > 0)
        {
            _focus.Pending = problems[0].FieldId;
            return;
        }

        var id = Id;
        var request = _form.ToRequest(id);
        _isSaving = true;

        // Not the load's token: a save that has started runs to its end.
        var saved = await Executor.ExecuteAsync(Api, "SavePrizeList",
            ct => PrizeListApi.SavePrizeListAsync(id, request, ct), CancellationToken.None);

        if (_isDisposed || id != Id)
        {
            return;
        }

        if (saved.IsError)
        {
            ShowActionError("Not Saved", saved.FirstError, "Not saved. Try again.");
        }
        else
        {
            // Cleared before the reload, so a failed reload does not ask to discard saved work.
            _isDirty = false;
            Toasts.Show("Prize List Saved", "The prize list was saved.", NotifySeverity.Success);
            await ReloadAsync();
        }

        _isSaving = false;
    }

    private async Task MakeAsync()
    {
        var id = Id;
        _actionError = null;
        _isMaking = true;

        var made = await Executor.ExecuteAsync(Api, "MakePrizeList",
            ct => PrizeListApi.MakePrizeListAsync(id, ct), CancellationToken.None);

        if (_isDisposed || id != Id)
        {
            return;
        }

        if (made.IsError)
        {
            ShowActionError("List Not Made", made.FirstError, "The list could not be made. The last copy is kept.");
        }
        else
        {
            Toasts.Show("Prize List Made", "Both copies were saved.", NotifySeverity.Success);
            await ReloadAsync();
        }

        _isMaking = false;
    }

    private static bool IsRefusal(Error error)
        => error.Type == ErrorType.Unauthorized || error.IsPermissionRefusal;

    private void ShowLoadError(Error error)
    {
        _isRefused = IsRefusal(error);

        if (!_isRefused)
        {
            _loadError = error.Description;
        }
    }

    private void ShowActionError(string title, Error error, string fallback)
    {
        if (IsRefusal(error))
        {
            _isRefused = true;
            _isDirty = false;
            return;
        }

        _actionErrorTitle = title;
        _actionError = error.Type is ErrorType.Conflict or ErrorType.Validation ? error.Description : fallback;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        _work?.Cancel();
        _work?.Dispose();
        _work = null;
    }
}
```

#### `PrizeList/HighQualifierSection.razor`

```razor
@using System.Globalization
@using Neba.Api.Contracts.Tournaments.PrizeList

<fieldset>
    <legend>High qualifier</legend>
    <div class="pl-line">
        @for (var i = 0; i < Form.HighQualifierIds.Length; i++)
        {
            var index = i;
            var id = "pl-hq-" + index.ToString(CultureInfo.InvariantCulture);

            <div class="pl-field pl-wide" @ref="_fields[id]" tabindex="-1">
                <label for="@id"><span class="sr-only">High qualifier </span>@Label(index)</label>
                <NebaAutocomplete Id="@id" TValue="string" TItem="PrizeBowlerResponse"
                                  Value="@Form.HighQualifierIds[index]"
                                  ValueChanged="@(value => ChooseAsync(index, value))"
                                  Items="@Choices(index)"
                                  DisplayText="@Display"
                                  ItemValue="@(bowler => bowler.BowlerId)"
                                  EmptyLabel="Choose a bowler"
                                  Invalid="@Problems.ContainsKey(id)"
                                  DescribedBy="@(Problems.ContainsKey(id) ? id + "-problem" : null)" />
                @if (Problems.TryGetValue(id, out var problem))
                {
                    <p class="pl-problem" id="@(id + "-problem")">@problem</p>
                }
            </div>
        }
        <div class="pl-field pl-amount">
            <label for="pl-hq-amount"><span class="sr-only">High qualifier </span>Amount</label>
            <input @ref="_fields[AmountId]" id="pl-hq-amount" class="neba-input" type="text" inputmode="decimal"
                   autocomplete="off" @bind="Form.HighQualifierAmount" @bind:event="oninput" @bind:after="OnChanged.InvokeAsync"
                   aria-invalid="@(Problems.ContainsKey(AmountId) ? "true" : null)"
                   aria-describedby="@(Problems.ContainsKey(AmountId) ? "pl-hq-amount-problem pl-hq-hint" : "pl-hq-hint")" />
            @if (Problems.TryGetValue(AmountId, out var amountProblem))
            {
                <p class="pl-problem" id="pl-hq-amount-problem">@amountProblem</p>
            }
        </div>
    </div>
    <p class="pl-hint" id="pl-hq-hint">
        The management software adds $75 to @(Form.IsTeamEvent ? "each bowler's" : "this bowler's") money.
        If you change the amount, change their money there too.
    </p>
    <div aria-live="polite">
        @foreach (var warning in Form.HighQualifierWarnings)
        {
            <p class="pl-warn">@warning</p>
        }
    </div>
</fieldset>

@code {
    private const string AmountId = "pl-hq-amount";

    private readonly Dictionary<string, ElementReference> _fields = new(StringComparer.Ordinal);

    [Parameter, EditorRequired] public PrizeListForm Form { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, string> Problems { get; set; } = default!;
    [Parameter, EditorRequired] public PrizeListFocus Focus { get; set; } = default!;
    [Parameter, EditorRequired] public EventCallback OnChanged { get; set; }

    protected override Task OnAfterRenderAsync(bool firstRender) => Focus.TakeAsync(_fields);

    private string Label(int index)
    {
        if (Form.HighQualifierIds.Length == 1)
        {
            return "Bowler";
        }

        if (Form.HighQualifierIds.Length == 2)
        {
            return index == 0 ? "Bowler" : "Partner";
        }

        return "Bowler " + (index + 1).ToString(CultureInfo.InvariantCulture);
    }

    // A bowler already chosen for another box is left out.
    private IEnumerable<PrizeBowlerResponse> Choices(int index)
        => Form.Bowlers.Where(bowler => bowler.BowlerId == Form.HighQualifierIds[index]
            || (!bowler.IsRemoved && !Form.HighQualifierIds.Contains(bowler.BowlerId)));

    private static string Display(PrizeBowlerResponse bowler)
        => bowler.QualifyingTotal is { } total
            ? bowler.Name + " (" + total.ToString("N0", CultureInfo.InvariantCulture) + ")"
            : bowler.Name;

    private Task ChooseAsync(int index, string? bowlerId)
    {
        Form.HighQualifierIds[index] = bowlerId;

        return OnChanged.InvokeAsync();
    }
}
```

#### `PrizeList/HighSideCutSection.razor`

Five columns in the mockup; SMART moves under the bowler's name here, so that the tick stays in the three columns a phone shows.

```razor
@using System.Globalization
@using Neba.Api.Contracts.Tournaments.PrizeList

<fieldset>
    <legend>High side cut</legend>
    <div class="pl-field pl-amount">
        <label for="pl-cut-total"><span class="sr-only">High side cut </span>Total prize</label>
        <input @ref="_fields[TotalId]" id="pl-cut-total" class="neba-input" type="text" inputmode="decimal" autocomplete="off"
               @bind="Form.SideCutTotal" @bind:event="oninput" @bind:after="OnChanged.InvokeAsync"
               aria-invalid="@(Problems.ContainsKey(TotalId) ? "true" : null)"
               aria-describedby="@(Problems.ContainsKey(TotalId) ? "pl-cut-total-problem" : null)" />
        @if (Problems.TryGetValue(TotalId, out var totalProblem))
        {
            <p class="pl-problem" id="pl-cut-total-problem">@totalProblem</p>
        }
    </div>
    <p class="pl-hint">Side cut bowlers out of the money. Tick the winner; tick more than one for a tie.</p>

    @if (Form.SideCuts.Count == 0)
    {
        <p>No side cut bowler finished out of the money.</p>
    }
    else
    {
        <table class="pl-table neba-data-table">
            <thead>
                <tr><th scope="col">Winner</th><th scope="col">Bowler</th><th scope="col">Score</th><th scope="col">Side cut</th></tr>
            </thead>
            <tbody>
                @foreach (var row in Form.SideCuts)
                {
                    var name = Form.Name(row.BowlerId);
                    var id = "pl-cut-" + row.BowlerId;

                    <tr @key="row.BowlerId" class="@(row.IsSelected ? "pl-on" : null)">
                        <td>
                            <input @ref="_fields[id]" type="checkbox" @bind="row.IsSelected" @bind:after="OnChanged.InvokeAsync"
                                   aria-label="@(name + " wins high side cut")" />
                        </td>
                        <td>
                            @name
                            @if (Form.MayTakeScholarship(row.BowlerId))
                            {
                                <small>Under 18</small>
                                <label class="pl-tick">
                                    <input type="checkbox" @bind="row.IsScholarship" @bind:after="OnChanged.InvokeAsync" />
                                    SMART<span class="sr-only"> for @name's high side cut share</span>
                                </label>
                            }
                            @if (Problems.TryGetValue(id, out var problem))
                            {
                                <small class="pl-problem">@problem</small>
                            }
                        </td>
                        <td>@row.Score?.ToString("N0", CultureInfo.InvariantCulture)</td>
                        <td>@row.SideCutName</td>
                    </tr>
                }
            </tbody>
        </table>
    }

    <div aria-live="polite">
        @if (Form.SplitText is { } split)
        {
            <p class="pl-split">@split</p>
        }
    </div>

    @if (_isPicking)
    {
        <div class="pl-field pl-wide">
            <label for="pl-cut-other"><span class="sr-only">High side cut winner, </span>Someone else</label>
            <NebaAutocomplete Id="pl-cut-other" TValue="string" TItem="PrizeBowlerResponse"
                              Value="@null" ValueChanged="AddAsync"
                              Items="@Others"
                              DisplayText="@(bowler => bowler.Name)"
                              ItemValue="@(bowler => bowler.BowlerId)"
                              EmptyLabel="Choose a bowler" />
        </div>
    }
    else
    {
        <p><button type="button" class="pl-link" @onclick="() => _isPicking = true">Someone else</button></p>
    }
</fieldset>

@code {
    private const string TotalId = "pl-cut-total";

    private readonly Dictionary<string, ElementReference> _fields = new(StringComparer.Ordinal);
    private bool _isPicking;

    [Parameter, EditorRequired] public PrizeListForm Form { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, string> Problems { get; set; } = default!;
    [Parameter, EditorRequired] public PrizeListFocus Focus { get; set; } = default!;
    [Parameter, EditorRequired] public EventCallback OnChanged { get; set; }

    private IEnumerable<PrizeBowlerResponse> Others
        => Form.Bowlers.Where(bowler => !bowler.IsRemoved && Form.SideCuts.TrueForAll(row => row.BowlerId != bowler.BowlerId));

    protected override Task OnAfterRenderAsync(bool firstRender) => Focus.TakeAsync(_fields);

    private Task AddAsync(string? bowlerId)
    {
        if (bowlerId is null)
        {
            return Task.CompletedTask;
        }

        Form.AddSideCutWinner(bowlerId);
        _isPicking = false;
        Focus.Pending = "pl-cut-" + bowlerId;

        return OnChanged.InvokeAsync();
    }
}
```

#### `PrizeList/BallsSection.razor`

```razor
@using System.Globalization
@using Neba.Api.Contracts.Tournaments.PrizeList

<fieldset>
    <legend>Bowling balls</legend>
    <p class="pl-hint">
        @(Form.ShowsRaffle
            ? "One for the first bowler out of the money and one by raffle. A tie for first out goes to the higher game."
            : "One certificate for each partner on the first team out. Doubles has no raffle.")
    </p>

    @foreach (var row in Form.Balls)
    {
        var number = (Form.Balls.IndexOf(row) + 1).ToString(CultureInfo.InvariantCulture);
        var key = row.Key.ToString(CultureInfo.InvariantCulture);
        var field = "pl-ball-" + key;
        var who = field + "-bowler";

        <div @key="row.Key" class="pl-line">
            <div class="pl-field">
                <label for="@(field + "-reason")"><span class="sr-only">Ball @number </span>Reason</label>
                <select @ref="_fields[field]" id="@(field + "-reason")" class="neba-select"
                        @bind="row.Reason" @bind:after="OnChanged.InvokeAsync">
                    <option value="@BallPrizeReasonNames.FirstOut">First out</option>
                    @if (Form.ShowsRaffle)
                    {
                        <option value="@BallPrizeReasonNames.Raffle">Raffle</option>
                    }
                    <option value="@BallPrizeReasonNames.Other">Other</option>
                </select>
            </div>
            <div class="pl-field pl-wide">
                <label for="@who"><span class="sr-only">Ball @number </span>Bowler</label>
                <NebaAutocomplete Id="@who" TValue="string" TItem="PrizeBowlerResponse"
                                  Value="@row.BowlerId"
                                  ValueChanged="@(value => ChooseAsync(row, value))"
                                  Items="@Choices(row)"
                                  DisplayText="@(bowler => bowler.Name)"
                                  ItemValue="@(bowler => bowler.BowlerId)"
                                  EmptyLabel="Choose a bowler"
                                  Invalid="@Problems.ContainsKey(field)"
                                  DescribedBy="@(Problems.ContainsKey(field) ? field + "-problem" : null)" />
                @if (Problems.TryGetValue(field, out var problem))
                {
                    <p class="pl-problem" id="@(field + "-problem")">@problem</p>
                }
            </div>
            <span class="pl-tick">Certificate</span>
            <button type="button" class="pl-link" aria-label="@("Remove ball " + number)" @onclick="() => RemoveAsync(row)">
                Remove
            </button>
        </div>
    }

    <p><button @ref="_add" type="button" class="pl-link" @onclick="AddAsync">Add a ball</button></p>
</fieldset>

@code {
    private readonly Dictionary<string, ElementReference> _fields = new(StringComparer.Ordinal);
    private ElementReference _add;
    private bool _focusAdd;

    [Parameter, EditorRequired] public PrizeListForm Form { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, string> Problems { get; set; } = default!;
    [Parameter, EditorRequired] public PrizeListFocus Focus { get; set; } = default!;
    [Parameter, EditorRequired] public EventCallback OnChanged { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusAdd)
        {
            _focusAdd = false;
            await _add.FocusAsync();
            return;
        }

        await Focus.TakeAsync(_fields);
    }

    private IEnumerable<PrizeBowlerResponse> Choices(BallRow row)
        => Form.Bowlers.Where(bowler => bowler.BowlerId == row.BowlerId
            || (!bowler.IsRemoved
                && !Form.Balls.Exists(other => other.Reason == row.Reason && other.BowlerId == bowler.BowlerId)));

    private Task ChooseAsync(BallRow row, string? bowlerId)
    {
        row.BowlerId = bowlerId;

        return OnChanged.InvokeAsync();
    }

    private Task AddAsync()
    {
        var row = Form.AddBall(BallPrizeReasonNames.Other);
        Focus.Pending = "pl-ball-" + row.Key.ToString(CultureInfo.InvariantCulture);

        return OnChanged.InvokeAsync();
    }

    private Task RemoveAsync(BallRow row)
    {
        var index = Form.Balls.IndexOf(row);
        Form.Balls.Remove(row);
        _fields.Remove("pl-ball-" + row.Key.ToString(CultureInfo.InvariantCulture));

        if (Form.Balls.Count == 0)
        {
            _focusAdd = true;
        }
        else
        {
            var next = Form.Balls[Math.Min(index, Form.Balls.Count - 1)];
            Focus.Pending = "pl-ball-" + next.Key.ToString(CultureInfo.InvariantCulture);
        }

        return OnChanged.InvokeAsync();
    }
}
```

#### `PrizeList/TitleEntrySection.razor`

```razor
@using System.Globalization

<fieldset>
    <legend>Tournament of Champions entry</legend>
    <p class="pl-hint">Each winner gets an entry to the next Tournament of Champions. A winner who already holds one is paid cash instead.</p>

    @foreach (var line in Form.TitleLines)
    {
        var name = Form.Name(line.BowlerId);
        var id = "pl-title-" + line.BowlerId;

        <div @key="line.BowlerId" class="pl-line">
            <div class="pl-who">
                <strong>@name</strong><br />
                <span class="pl-hint">@Why(line)</span>
            </div>
            <label class="pl-tick">
                <input @ref="_fields[id + "-cash"]" type="checkbox" @bind="line.IsCash" @bind:after="OnChanged.InvokeAsync" />
                Paid as cash instead of an entry<span class="sr-only"> for @name</span>
            </label>
            @if (line.IsCash)
            {
                <div class="pl-field pl-amount">
                    <label for="@id">Amount<span class="sr-only"> of title entry cash</span> for @name</label>
                    <input @ref="_fields[id]" id="@id" class="neba-input" type="text" inputmode="decimal" autocomplete="off"
                           @bind="line.Amount" @bind:event="oninput" @bind:after="OnChanged.InvokeAsync"
                           aria-invalid="@(Problems.ContainsKey(id) ? "true" : null)"
                           aria-describedby="@(Problems.ContainsKey(id) ? id + "-problem" : null)" />
                </div>
                @if (Form.IsTeamEvent && Form.MayTakeScholarship(line.BowlerId))
                {
                    <label class="pl-tick">
                        <input type="checkbox" @bind="line.IsScholarship" @bind:after="OnChanged.InvokeAsync" />
                        SMART<span class="sr-only"> for @name's title entry cash</span>
                    </label>
                }
            }
            @if (Problems.TryGetValue(id, out var problem))
            {
                <p class="pl-problem pl-full" id="@(id + "-problem")">@problem</p>
            }
        </div>
    }

    @if (!Form.IsTeamEvent && Form.TitleLines.Exists(line => line.IsCash))
    {
        <p class="pl-hint">Cash also goes into the winner's first place money in the management software.</p>
    }
</fieldset>

@code {
    private readonly Dictionary<string, ElementReference> _fields = new(StringComparer.Ordinal);

    [Parameter, EditorRequired] public PrizeListForm Form { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, string> Problems { get; set; } = default!;
    [Parameter, EditorRequired] public PrizeListFocus Focus { get; set; } = default!;
    [Parameter, EditorRequired] public EventCallback OnChanged { get; set; }

    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        // A stale line can show a problem with no amount box; its checkbox takes the focus.
        if (Focus.Pending is { } id && !_fields.ContainsKey(id) && _fields.ContainsKey(id + "-cash"))
        {
            Focus.Pending = id + "-cash";
        }

        return Focus.TakeAsync(_fields);
    }

    private static string Why(CashLine line)
    {
        if (line.IsStale)
        {
            return "No longer a first place winner of this tournament.";
        }

        return line.EarlierTitleName is { } title && line.EarlierTitleEndDate is { } won
            ? "Won the " + title + " on " + won.ToString("MMMM d", CultureInfo.InvariantCulture) + ", so already holds an entry."
            : "No earlier title since the last Tournament of Champions.";
    }
}
```

#### `PrizeList/UnusedEntrySection.razor`

Not in the mockup; it copies the title entry lines.

```razor
<fieldset>
    <legend>Unused entries</legend>
    <p class="pl-hint">These bowlers held an entry and did not bowl. An unused entry is usually lost. Tick one to pay it as cash.</p>

    @foreach (var line in Form.UnusedLines)
    {
        var name = Form.Name(line.BowlerId);
        var id = "pl-unused-" + line.BowlerId;

        <div @key="line.BowlerId" class="pl-line">
            <div class="pl-who"><strong>@name</strong></div>
            <label class="pl-tick">
                <input @ref="_fields[id + "-cash"]" type="checkbox" @bind="line.IsCash" @bind:after="OnChanged.InvokeAsync" />
                Paid as cash<span class="sr-only"> to @name</span>
            </label>
            @if (line.IsCash)
            {
                <div class="pl-field pl-amount">
                    <label for="@id">Amount<span class="sr-only"> of unused entry cash</span> for @name</label>
                    <input @ref="_fields[id]" id="@id" class="neba-input" type="text" inputmode="decimal" autocomplete="off"
                           @bind="line.Amount" @bind:event="oninput" @bind:after="OnChanged.InvokeAsync"
                           aria-invalid="@(Problems.ContainsKey(id) ? "true" : null)"
                           aria-describedby="@(Problems.ContainsKey(id) ? id + "-problem" : null)" />
                </div>
                @if (Form.MayTakeScholarship(line.BowlerId))
                {
                    <label class="pl-tick">
                        <input type="checkbox" @bind="line.IsScholarship" @bind:after="OnChanged.InvokeAsync" />
                        SMART<span class="sr-only"> for @name's unused entry</span>
                    </label>
                }
            }
            @if (Problems.TryGetValue(id, out var problem))
            {
                <p class="pl-problem pl-full" id="@(id + "-problem")">@problem</p>
            }
        </div>
    }
</fieldset>

@code {
    private readonly Dictionary<string, ElementReference> _fields = new(StringComparer.Ordinal);

    [Parameter, EditorRequired] public PrizeListForm Form { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyDictionary<string, string> Problems { get; set; } = default!;
    [Parameter, EditorRequired] public PrizeListFocus Focus { get; set; } = default!;
    [Parameter, EditorRequired] public EventCallback OnChanged { get; set; }

    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        if (Focus.Pending is { } id && !_fields.ContainsKey(id) && _fields.ContainsKey(id + "-cash"))
        {
            Focus.Pending = id + "-cash";
        }

        return Focus.TakeAsync(_fields);
    }
}
```

#### `PrizeList/PlacePrizesTable.razor`

```razor
@using System.Globalization

<fieldset>
    <legend>Place prizes</legend>
    <table class="pl-table neba-data-table">
        <thead>
            <tr>
                <th scope="col">Place</th>
                <th scope="col">Bowler</th>
                <th scope="col">Money</th>
                <th scope="col">Qualifying</th>
                <th scope="col">Points</th>
            </tr>
        </thead>
        <tbody>
            @foreach (var row in Form.Places)
            {
                var bowlerId = row.Place.BowlerId;
                var titleCash = Form.TitleCashInPlaceMoney(bowlerId);

                <tr @key="bowlerId">
                    <td>@row.Place.Place</td>
                    <td>
                        @row.Place.Name
                        @if (Form.HighQualifierCash(bowlerId) is var high && high > 0)
                        {
                            <small>High qualifier @PrizeListForm.Money(high) on its own line</small>
                        }
                        @if (titleCash is { } cash)
                        {
                            <small>Entry cash @PrizeListForm.Money(cash) on its own line</small>
                        }
                        else if (GetsEntry(row))
                        {
                            <small>Tournament of Champions entry</small>
                        }
                        @if (Form.MayTakeScholarship(bowlerId) || row.Place.IsScholarship)
                        {
                            <label class="pl-tick">
                                <input type="checkbox" @bind="row.IsScholarship" @bind:after="OnChanged.InvokeAsync" />
                                SMART (under 18)<span class="sr-only"> for @row.Place.Name's place prize</span>
                            </label>
                        }
                    </td>
                    <td>@PrizeListForm.Money(Form.PlaceMoney(row))</td>
                    <td>@row.Place.QualifyingTotal?.ToString("N0", CultureInfo.InvariantCulture)</td>
                    <td>@row.Place.Points</td>
                </tr>
            }
        </tbody>
    </table>
</fieldset>

@code {
    [Parameter, EditorRequired] public PrizeListForm Form { get; set; } = default!;
    [Parameter, EditorRequired] public EventCallback OnChanged { get; set; }

    private bool GetsEntry(PlaceRow row)
        => Form.Response.TitleEligible
            && row.Place.Place == 1
            && !Form.TitleLines.Exists(line => line.BowlerId == row.Place.BowlerId && line.IsCash);
}
```

#### `PrizeList/PrizeListCopies.razor`

```razor
@using System.Globalization
@using Neba.Api.Contracts.Tournaments.PrizeList
@using Neba.Website.Server.Time

<ul class="pl-copies" aria-live="polite">
    @foreach (var (label, copy) in Copies)
    {
        <li>
            <strong>@label</strong>
            @if (copy is null)
            {
                <span class="pl-hint">Not made yet</span>
            }
            else
            {
                <span class="pl-hint">Made @Made(copy).</span>
                <AuthorizeView Policy="@TournamentAreas.ArtifactsPolicy">
                    <a class="neba-link" href="@ArtifactFileEndpoint.Href(TournamentId, copy.ArtifactId)" target="_blank" rel="noopener">
                        Open<span class="sr-only"> the @label, opens in a new tab</span>
                    </a>
                </AuthorizeView>
                @if (copy.IsOutOfDate || IsDirty)
                {
                    <span class="pl-warn">Out of date: make the list again.</span>
                }
            }
        </li>
    }
</ul>

@code {
    [Parameter, EditorRequired] public string TournamentId { get; set; } = string.Empty;
    [Parameter] public SavedPrizeListCopyResponse? PublicCopy { get; set; }
    [Parameter] public SavedPrizeListCopyResponse? UsbcCopy { get; set; }
    [Parameter] public bool IsDirty { get; set; }

    private IEnumerable<(string Label, SavedPrizeListCopyResponse? Copy)> Copies
        => [("Public list", PublicCopy), ("USBC copy (staff only)", UsbcCopy)];

    private static string Made(SavedPrizeListCopyResponse copy)
        => EasternTime.From(copy.MadeAtUtc).ToString("MMMM d 'at' h:mm tt", CultureInfo.InvariantCulture);
}
```

`ArtifactFileEndpoint` is in `Tournaments/`, already imported.

#### `PrizeList/PrizeListPage.razor.css`

The sections are child components, so their rules go through `::deep` from `.pl`. The mockup's `.line`, `.tick`, `.sr`, `.grow`, `.money`, `.switch` become `pl-` names or `sr-only`.

```css
.pl { max-width: 820px; }
.pl-saved { margin: 0 0 1.125rem; color: var(--neba-text-muted); }
.pl fieldset.pl-all { min-width: 0; margin: 0; padding: 0; border: 0; }

.pl ::deep fieldset { min-width: 0; margin: 0 0 1.375rem; padding: 0; border: 0; border-top: 2px solid var(--neba-blue-700); }
.pl ::deep legend { float: left; width: 100%; padding: 0.5rem 0 0.375rem; font: 700 1.0625rem/1.3 var(--neba-font-display); }
.pl ::deep fieldset > * { clear: both; }

.pl ::deep .pl-hint { color: var(--neba-text-muted); font-size: 0.84375rem; }
.pl ::deep .pl-line { display: flex; flex-wrap: wrap; gap: 0.625rem 1rem; align-items: flex-end; padding: 0.625rem 0; border-top: 1px solid var(--neba-border); }
.pl ::deep .pl-line:first-of-type { border-top: 0; }
.pl ::deep .pl-field { display: grid; gap: 0.1875rem; font-size: 0.84375rem; font-weight: 600; }
.pl ::deep .pl-field select { min-width: 150px; }
.pl ::deep .pl-wide, .pl ::deep .pl-who { flex: 1 1 240px; }
.pl ::deep .pl-amount { width: 190px; }
.pl ::deep .pl-full { flex-basis: 100%; }
.pl ::deep .pl-tick { display: inline-flex; gap: 0.375rem; align-items: center; min-height: 36px; font-size: 0.875rem; }
.pl ::deep input[type=checkbox] { width: 18px; height: 18px; }
.pl ::deep .pl-link { padding: 0.375rem 0; border: 0; background: none; color: var(--neba-blue-700); font-size: 0.875rem; font-weight: 600; cursor: pointer; }
.pl ::deep .pl-problem { margin: 0.25rem 0 0; color: var(--neba-accent-red); font-size: 0.875rem; font-weight: 600; }
.pl ::deep .pl-warn { color: #9a4407; font-size: 0.875rem; font-weight: 600; }
.pl ::deep .pl-split { margin: 0.5rem 0 0; padding: 0.625rem 0.75rem; border-left: 4px solid var(--neba-gold); background: var(--neba-surface); font-weight: 600; }

.pl ::deep .pl-table { width: 100%; border-collapse: collapse; font-variant-numeric: tabular-nums; }
.pl ::deep .pl-table th, .pl ::deep .pl-table td { padding: 0.5rem 0.625rem 0.5rem 0; border-bottom: 1px solid var(--neba-border); text-align: left; vertical-align: top; }
.pl ::deep .pl-table th { color: var(--neba-text-muted); font-size: 0.8125rem; }
.pl ::deep .pl-table small { display: block; color: var(--neba-text-muted); }
.pl ::deep .pl-table tr.pl-on { background: rgb(62 79 217 / 0.09); }

.pl-actions { display: flex; flex-wrap: wrap; gap: 0.625rem 0.875rem; align-items: center; padding: 0.875rem 0; border-top: 2px solid var(--neba-blue-700); }
.pl-actions .pl-hint { color: var(--neba-text-muted); font-size: 0.84375rem; }
.pl ::deep .pl-copies { margin: 0; padding: 0; list-style: none; }
.pl ::deep .pl-copies li { display: flex; flex-wrap: wrap; gap: 0.25rem 0.625rem; padding: 0.5rem 0; border-top: 1px solid var(--neba-border); }

.dark .pl ::deep .pl-warn { color: var(--neba-gold); }
.dark .pl ::deep .pl-link { color: var(--neba-blue-300); }
.dark .pl ::deep .pl-problem { color: #ff7b7c; }

@media (max-width: 767px) {
    .pl ::deep .pl-field { flex: 1 1 100%; width: auto; }
}
```

#### Earnings page: side prize list

`Management/TaxReporting/Earnings/BowlerEarningsSources.razor`. Change the empty check:

```razor
else if (Sources.Earnings.TournamentEarnings.Count == 0
    && Sources.Earnings.SidePrizeEarnings.Count == 0
    && Sources.Earnings.SeriesPayoutEarnings.Count == 0)
```

Between Tournaments and Series payouts:

```razor
if (Sources.Earnings.SidePrizeEarnings.Count > 0)
{
    <h2 class="src-head">Side prizes</h2>
    <ul class="src-list">
        @foreach (var prize in Sources.Earnings.SidePrizeEarnings)
        {
            <li @key="(prize.TournamentId, prize.Kind)">
                <span>@prize.TournamentName<span class="mgmt-muted mgmt-small">@SidePrizeNote(prize)</span></span>
                <b class="src-amount">@TaxEarningsDisplay.Money(prize.Amount)</b>
            </li>
        }
    </ul>
}
```

In `@code` (add `@using Neba.Api.Contracts.Tournaments.PrizeList`):

```csharp
private static string SidePrizeNote(SidePrizeEarningResponse prize)
    => " ended " + TaxEarningsDisplay.Date(prize.EndDate) + ", " + SidePrizeName(prize.Kind)
        + (prize.IsScholarship ? ", scholarship, not counted" : string.Empty);

private static string SidePrizeName(string kind) => kind switch
{
    SidePrizeKindNames.HighSideCut => "high side cut",
    SidePrizeKindNames.UnusedEntry => "unused Tournament of Champions entry",
    SidePrizeKindNames.TitleEntryCash => "title entry cash",
    _ => "side prize"
};
```

`BowlerYearlyEarningsResponseFactory` gains `sidePrizeEarnings` (default `[]`), with a `SidePrizeEarningResponseFactory`.

#### E2E mock: `tests/e2e/mock-api/mock-prize-list.ts` (new)

```ts
// Prize list (#317). PortalPrizeList.spec.ts reads MOCK_PRIZE_LIST_TOURNAMENT_ID and never writes it. Saving and making
// write a tournament of the project's own; POST /__mock/prize-list/reset?id= puts it back.
import type { IncomingMessage, ServerResponse } from 'node:http';
import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

export const MOCK_PRIZE_LIST_TOURNAMENT_ID = '01JX0000000000000000031700';
export const MOCK_DOUBLES_PRIZE_LIST_TOURNAMENT_ID = '01JX0000000000000000031701';
export const MOCK_CLOSED_PRIZE_LIST_TOURNAMENT_ID = '01JX0000000000000000031702';

const savingId = (index: number) => `01JX000000000000000003171${index}`;
const failingId = (fails: 'load' | 'save' | 'make', index: number) =>
  `01JX00000000000000000317${{ load: 2, save: 3, make: 4 }[fails]}${index}`;
const WRITABLE_IDS = new Set(E2E_PROJECT_NAMES.flatMap((_, index) =>
  [savingId(index), failingId('save', index), failingId('make', index), failingId('load', index)]));

export const mockSavingPrizeListTournament = (projectName: string) => savingId(e2eProjectIndex(projectName));
export const mockFailingPrizeListTournament = (fails: 'load' | 'save' | 'make', projectName: string) =>
  failingId(fails, e2eProjectIndex(projectName));

const bowlerId = (n: number) => `01JX000000000000000003179${n}`;
const bowler = (n: number, name: string, total: number, minor = false) =>
  ({ bowlerId: bowlerId(n), name, mayTakeScholarship: minor, qualifyingTotal: total, isRemoved: false });

const BOWLERS = [
  bowler(1, 'Alex Kim', 1121), bowler(2, 'Dana Ruiz', 1187), bowler(3, 'Chris Vale', 1098, true),
  bowler(4, 'Sam Ortiz', 1164), bowler(5, 'Morgan Lee', 1076), bowler(6, 'Pat Quinn', 1042),
  bowler(7, 'Jo Bennett', 1042, true), bowler(8, 'Ray Holt', 1017),
];

const place = (n: number, position: number, money: number, points: number, isScholarship = false) => {
  const who = BOWLERS[n - 1];
  return { place: position, bowlerId: who.bowlerId, name: who.name, qualifyingTotal: who.qualifyingTotal, points,
    placeMoney: money, recordedMoney: money, championsEntry: position === 1, isScholarship };
};

const prize = (kind: string, n: number, extra: object = {}) =>
  ({ kind, bowlerId: bowlerId(n), isScholarship: false, ...extra });

interface SavedState { savedAtUtc?: string; highSideCutTotal?: number; sidePrizes: object[]; madeAtUtc?: string; outOfDate: boolean }
const saved = new Map<string, SavedState>();

function listFor(id: string): object | null {
  const doubles = id === MOCK_DOUBLES_PRIZE_LIST_TOURNAMENT_ID;
  const closed = id === MOCK_CLOSED_PRIZE_LIST_TOURNAMENT_ID;
  if (!doubles && !closed && id !== MOCK_PRIZE_LIST_TOURNAMENT_ID && !WRITABLE_IDS.has(id)) return null;

  const state = saved.get(id);
  const copy = state?.madeAtUtc
    ? { artifactId: '01JX0000000000000000031780', madeAtUtc: state.madeAtUtc, isOutOfDate: state.outOfDate }
    : undefined;

  return {
    isOpen: !closed,
    tournamentType: doubles ? 'Doubles' : 'Singles',
    teamSize: doubles ? 2 : 1,
    titleEligible: true,
    savedAtUtc: state?.savedAtUtc,
    highSideCutTotal: state?.highSideCutTotal,
    defaultTitleEntryCash: 100,
    sidePrizes: state?.sidePrizes ?? [],
    suggestions: closed || doubles ? [] : [
      prize('TitleEntryCash', 1, { amount: 100 }),
      prize('HighQualifier', 2, { amount: 75 }),
      prize('Ball', 5, { ballReason: 'FirstOut' }),
      prize('HighSideCut', 6),
    ],
    sideCutCandidates: doubles ? [] : [
      { bowlerId: bowlerId(6), total: 1042, sideCutName: 'Senior' },
      { bowlerId: bowlerId(7), total: 1042, sideCutName: 'Women' },
      { bowlerId: bowlerId(8), total: 1017, sideCutName: 'Super Senior' },
    ],
    bowlers: BOWLERS,
    unusedEntryHolders: [],
    placePrizes: doubles
      ? [place(1, 1, 600, 50), place(5, 1, 600, 50)]
      : [place(1, 1, 1300, 100), place(2, 2, 775, 95), place(3, 3, 450, 85, true), place(4, 4, 300, 80)],
    titleWinners: [
      { bowlerId: bowlerId(1), earlierTitleName: doubles ? undefined : 'Spring Open', earlierTitleEndDate: doubles ? undefined : '2026-04-11' },
      ...(doubles ? [{ bowlerId: bowlerId(5), earlierTitleName: 'Spring Open', earlierTitleEndDate: '2026-04-11' }] : []),
    ],
    publicCopy: copy,
    usbcCopy: copy,
  };
}

/** The tournament page's facts for a prize list tournament, or null. */
export function mockPrizeListTournament(id: string) {
  if (!listFor(id)) return null;
  const doubles = id === MOCK_DOUBLES_PRIZE_LIST_TOURNAMENT_ID;
  return {
    id, name: doubles ? 'Mock Prize Doubles' : 'Mock Prize Singles', startDate: '2026-10-17', endDate: '2026-10-18',
    status: id === MOCK_CLOSED_PRIZE_LIST_TOURNAMENT_ID ? 'Scheduled' : 'Completed',
    tournamentType: doubles ? 'Doubles' : 'Singles', teamSize: doubles ? 2 : 1,
  };
}

interface PrizeListHelpers {
  readBody: (req: IncomingMessage) => Promise<string>;
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  sendOverride: (res: ServerResponse, pathname: string) => boolean;
  record: (key: string, body: string) => void;
}

const KINDS = ['', 'HighQualifier', 'HighSideCut', 'Ball', 'TitleEntryCash', 'UnusedEntry'];
const REASONS = ['', 'FirstOut', 'Raffle', 'Other'];

export async function handlePrizeListRequest(
  req: IncomingMessage, res: ServerResponse, requestUrl: URL, helpers: PrizeListHelpers,
): Promise<boolean> {
  if (req.method === 'POST' && requestUrl.pathname === '/__mock/prize-list/reset') {
    saved.delete(requestUrl.searchParams.get('id') ?? '');
    res.writeHead(200);
    res.end();
    return true;
  }

  const match = /^\/tournaments\/([^/]+)\/prize-list(\/saved-copies)?$/.exec(requestUrl.pathname);
  if (!match) return false;
  if (helpers.sendOverride(res, requestUrl.pathname)) return true;

  const [, id, copies] = match;

  if (req.method === 'GET' && !copies) {
    const list = listFor(id);
    helpers.sendJson(res, list ?? { status: 404 }, list ? 200 : 404);
    return true;
  }

  if (req.method !== 'PUT') return false;

  if (copies) {
    const state = saved.get(id) ?? { sidePrizes: [], outOfDate: false };
    saved.set(id, { ...state, madeAtUtc: '2026-10-19T18:15:00Z', outOfDate: false });
    const made = { artifactId: '01JX0000000000000000031780', madeAtUtc: '2026-10-19T18:15:00Z', isOutOfDate: false };
    helpers.sendJson(res, { public: made, usbc: made });
    return true;
  }

  const body = await helpers.readBody(req);
  helpers.record(requestUrl.pathname, body);
  const input = JSON.parse(body).prizeList as {
    highSideCutTotal?: number;
    sidePrizes: { kind: number; ballReason?: number; bowlerId: string; amount?: number; isScholarship: boolean }[];
  };
  const winners = input.sidePrizes.filter((p) => p.kind === 2).length;
  saved.set(id, {
    savedAtUtc: '2026-10-19T18:14:00Z',
    highSideCutTotal: input.highSideCutTotal,
    sidePrizes: input.sidePrizes.map((p) => ({
      ...p,
      kind: KINDS[p.kind],
      ballReason: p.ballReason ? REASONS[p.ballReason] : undefined,
      amount: p.kind === 2 ? Math.ceil((input.highSideCutTotal ?? 0) / winners) : p.amount,
    })),
    madeAtUtc: saved.get(id)?.madeAtUtc,
    outOfDate: Boolean(saved.get(id)?.madeAtUtc),
  });
  res.writeHead(204);
  res.end();
  return true;
}
```

Saving with the suggestions needs the raffle row filled or removed first; the spec does that.

`mock-api-server.ts`:

```ts
import { handlePrizeListRequest, mockPrizeListTournament } from './mock-prize-list';

// resolveTournamentDetail, on the fineTournament chain
    ?? mockPrizeListTournament(tournamentId);

// handleRequest, after the reports handler
  const handledPrizeList = await handlePrizeListRequest(req, res, requestUrl, {
    readBody: readRequestBody,
    sendJson: sendJsonResponse,
    sendOverride: sendMockOverrideErrorIfSet,
    record: (key, body) => lastRequestBodies.set(key, body),
  });
  if (handledPrizeList) return;
```

`mock-tax-reporting.ts`, in `bowlerSources`:

```ts
    sidePrizeEarnings: found?.index === 0
      ? [{ tournamentId: tournamentId(year, 0), tournamentName: TOURNAMENTS[0][0], endDate: `${year}-${TOURNAMENTS[0][1]}`,
          kind: 'HighSideCut', amount: 50, isScholarship: false }]
      : [],
```

(The bowler's row total does not include that 50; adjust the earner if a spec compares them.)

### Behavior

- Start from the saved rows, or the suggestions if never saved. Untouched suggestions are not dirty; every change, pickers included, is. Save is on when dirty or never saved.
- Send only changed place ticks. A new row for a bowler who may take SMART starts ticked.
- Pickers are `NebaAutocomplete` over the tournament's bowlers (holders for unused entry); a bowler already chosen for that prize is left out.
- The page works out the under-amount warning itself, so it follows a changed high qualifier.
- Title entry: every first place winner is listed. The checkbox starts ticked when the website finds a title since the last Tournament of Champions, and names it; staff can change it. Ticked is a `TitleEntryCash` row; unticked is an entry.
- Team events have no default high qualifier: the pickers start empty.
- Title entry cash amount starts at the latest Tournament of Champions fee; unused entry at this tournament's fee.
- High side cut: one total field, starting at $50, a tick per winner. With more than one, show each share (the total divided, rounded up to a whole dollar).

| State | Shows |
|---|---|
| Loading, load failed, refused | As on Reports |
| Not open | Which reason: not completed, cancelled, or results not arrived. Existing copy links stay |
| Never saved | "Not saved yet. These are suggestions." |
| Saved | "Saved {Eastern time}" |
| Page checks | Missing or bad amount (over 0, at most $9,999.99, 2 decimals), ball reason with no winner. Error by the field, focus moves to it |
| Save refused or failed | The reason, or "Not saved. Try again."; input is kept |
| Make | Off when never saved, unsaved or busy, with the reason shown; failure keeps the old copies |
| Copies | "Not made yet", or time made and a link; "out of date" warning when data changed. No link without `Tournaments.ViewArtifacts` |

| Type | High qualifier | High side cut | Balls | Cash rows |
|---|---|---|---|---|
| One-bowler | 1, suggested | Shown; says when there are no candidates | First out suggested, raffle empty, add more | Title cash splits place money |
| Tournament of Champions | As above | As above | As above | Also unused entry |
| Doubles | 2, empty | Hidden | Two empty first out rows, no raffle | Title cash is extra money |
| Trios, Baker | One per partner, empty | Hidden | Hidden | As doubles |

The title entry section shows only on title-earning tournaments.

### Phone and accessibility

- Place table uses `neba-data-table`: place, bowler, money with SMART, then qualifying total and points, so the tick stays visible on a phone.
- Side sections are stacked `fieldset`s with `legend`s, not tables. Every control's label names the prize and bowler.
- "Add a ball" focuses the new row; removing a row moves focus on. Warnings and copy status are polite live regions.

### Tests

- bUnit: `PrizeListForm` (place money, warning, SMART defaults, changed marks only, rows by type); page states and type differences; earnings side prizes; area, policy and private-data rules.
- Playwright `PortalPrizeList.spec.ts`: sidebar, refusal, suggestions, save and make, out of date, failures (4xx), leaving unsaved, doubles, phone. `TaxEarnings.spec.ts`: side prizes. Screenshots `docs-screenshots/prize-list.spec.ts`.
- Mock: new `mock-api/mock-prize-list.ts` wired into `mock-api-server.ts`; `mock-tax-reporting.ts` and test builders return `sidePrizeEarnings`.

Cases by class:

- `PrizeListFormTests`: rows by team size; never saved against saved; team high qualifier empty; raffle and first out starting rows; title cash ticked from rows, stale line; a saved cash row on a tournament no longer title eligible still shows and can be unticked; split text (tie, $51 ten ways, lone winner with cents); live place money and warning; each page check; request (changed marks only, no side cut amounts, SMART only where allowed).
- `PrizeListPageTests` (bUnit): loading, load failed, refused, each closed reason, Save and Make enablement, save and make failures, type differences, links without `ViewArtifacts`.
- `BowlerEarningsSourcesTests`: side prizes, and side prizes alone is not "No earnings".
- `TournamentAreaCatalogTests`: Prize List by permission, shown for team events, before Reports; policy string. `ApiServicesConfigurationTests`: both prize list paths are private.

### Docs

- New `docs/help/prize-list.md` (who, when, what comes from the Software and what only the website holds, each section, team events, save against make, the two copies, deleting old 2026 uploads, messages).
- Update `docs/help/1099-earnings.md`, `tournament-artifacts.md`, `can-access-tournament-portal.md`, `docs/policies/README.md`; add the old-printout delete to `docs/go-live/v1.6.0.md`.

### Mockups

- `docs/plans/mockups/tournament-prize-list/reports.html`: the public list and USBC copy (with the Tournament Director for comment). Where it differs from the PDF code draft, the mockup wins: the USBC logo centered at the top, above the tournament name, in place of a "USBC copy" box (`src/Neba.Api/Reports/Assets/usbc-logo.png`, already added; embed it in `Neba.Api.csproj` beside `neba-logo.png`, and give `ReportDocument` an optional centered logo above the title), side prize columns Prize, Bowler, Score, Award, place columns ending in Prize, "ToC Entry Paid out $x" or "+ ToC Entry" under a winner's money on the public list, "First out of the money" and "Raffle" as ball labels with "Bowling ball certificate" as the award, and a SMART key line.
- `docs/plans/mockups/tournament-prize-list/prize-list.html`: the whole page, with singles, doubles and not-open views. Plain dropdowns stand in for `NebaAutocomplete`; names and scores are made up.

### Notes from the page code draft

- The API sends no warnings; the page works them out, so they follow unsaved edits.
- Split text shows on a tie, or when rounding changes a lone winner's share.
- The page refuses two "Other" balls for one bowler, as the domain does; the unique index is looser.
- Doubles place rows show "Tournament of Champions entry" for a partner not paid cash. The page mockup shows nothing there.
- The "Unused entries" section, the other "not open" reasons and the error messages have no mockup.
- Check first when building: `@ref` into a dictionary entry, `@bind:after="OnChanged.InvokeAsync"`, the scoped CSS (light, dark, phone), rows with checkboxes on a phone, the e2e mock's override fields and IDs, and that a `ViewArtifacts` holder can open the staff-only copy through the link.

## Commit plan

Do these in order, in one session, with no subagents. Each commit holds its code and tests and builds and passes on its own. Stage files by name.

1. [x] **Add the prize list plan and mockups**
   So the work and its decisions are in the repo before any code. The USBC logo goes with them, since the mockup shows it.
   Files: `docs/plans/tournament-prize-list.md`, `docs/plans/mockups/tournament-prize-list/`, `src/Neba.Api/Reports/Assets/usbc-logo.png`
2. [x] **Add the manage prize list permission**
   Endpoints and the portal area need the policy to exist.
   Files: `src/Neba.Api.Contracts/Security/Permission.cs`, `Security/Infrastructure/SecurityRoleSeeder.cs`, `docs/policies/README.md`, `docs/go-live/v1.6.0.md`, their tests
   Go-live step: after the deploy, tell Admins, Webmasters, Managers and Tournament Directors to sign in again to get `Tournaments.ManagePrizeList`.
3. [x] **Share the qualifying seeding order**
   The suggestions and the finals cut must rank bowlers the same way.
   Files: `Domain/QualifyingOrder.cs`, `Domain/FinalsCuts/FinalsCutCalculator.cs`; existing finals cut tests stay green
4. [x] **Add the tournament prize list aggregate**
   The prize rules, with no database yet. Leave out `SidePrizeCashChanged` and the line that raises it: `FeatureBoundaryTests` demands a job for every event, and the job comes in commit 7.
   Files: Prize list ids, enums, `TournamentSidePrize`, `TournamentPrizeList`, input and fact records, errors, `Domain/ChampionsEntry.cs`; factories and unit tests
5. [x] **Suggest side prizes from the scores**
   Pure logic, reviewed against the roll call table.
   Files: `Domain/SidePrizeSuggester.cs` and its tests
6. [x] **Store prize lists and saved copies**
   One migration for the new tables and artifact columns.
   Files: Both new configurations, `TournamentArtifactConfiguration.cs`, the `TournamentArtifact` changes, `AppDbContext.cs`, `AuditingConfiguration.cs`, migration `AddTournamentPrizeList`, database and migration tests, `docs/go-live/v1.6.0.md`
   Go-live steps: the migration, and after the deploy check that each completed 2026 tournament has results recorded (`app.tournaments.results_recorded_at_utc`); sync the results of any that does not, or its prize page stays closed.
7. [x] **Count side prize cash in season winnings**
   The season figures must be ready before anything can save a side prize. The aggregate starts raising `SidePrizeCashChanged` here.
   Files: `SidePrizeCashChanged`, the raise in `TournamentPrizeList`, `RegenerateOnSidePrizeCashChanged`, the season winnings changes, tests
8. [x] **Count side prize cash in 1099 earnings**
   The response gains a required list, so the e2e mock and test builders change here too.
   Files: `YearlyEarningsReader.cs`, `SidePrizeEarningRow.cs`, `BowlerYearlyEarnings.cs`, the yearly earnings DTO, handler, endpoint and response, `tests/e2e/mock-api/mock-tax-reporting.ts`, test builders and tests
9. [x] **Read a tournament's prize list**
   One reader and model for the page and the PDFs.
   Files: `TournamentEntryCountReader.cs`, `GetTournamentQueryHandler.cs` and its tests, `PrizeListReader.cs`, `PrizeListModelBuilder.cs`, the `BowlerTitlesReader` queries, `ApplicationConfiguration.cs`, tests
10. [x] **Add get and save prize list endpoints**
   The page's read and write calls, before the page.
   Files: Use cases `GetPrizeList` and `SavePrizeList`, contracts, `IPrizeListApi`, tests
11. [x] **Make the public and USBC prize lists**
   The PDFs and their saved copies.
   Files: `PrizeListReports/` (content, document, writer), use case `MakePrizeList`, `Reports/ReportDocument.cs`, `Reports/ReportHeading.cs`, `Neba.Api.csproj` (embed the logo), `ApplicationConfiguration.cs`, tests
12. [x] **Add the prize list portal page**
   Staff can now use the endpoints.
   Files: `TournamentAreas.cs`, `TournamentAreaCatalog.cs`, `ApiServicesConfiguration.cs`, `Tournaments/Portal/PrizeList/`, bUnit tests
13. [x] **Show side prizes on the earnings page**
   So a 1099 total can be traced to its parts.
   Files: `Management/TaxReporting/Earnings/BowlerEarningsSources.razor` and its tests
14. [x] **Add prize list browser tests**
   Real browser and HTTP behaviour: saving, leaving unsaved, phone width.
   Files: `tests/e2e/mock-api/mock-prize-list.ts`, `mock-api-server.ts`, `PortalPrizeList.spec.ts`, `TaxEarnings.spec.ts`
15. [x] **Add prize list help and terms**
   Staff need the steps, and the glossary the new words.
   Files: `docs/help/prize-list.md` and screenshots, `tests/e2e/docs-screenshots/prize-list.spec.ts`, `docs/help/1099-earnings.md`, `tournament-artifacts.md`, `docs/policies/can-access-tournament-portal.md`, `docs/ubiquitous-language.md`, `docs/go-live/v1.6.0.md`
16. [x] **Run `dotnet format`**
   CI fails an unformatted pull request. Run it at the repo root and commit the files it changed, by name. If nothing changed, tick the box without committing.
