# Finalists and match play from the management software

Issue #315. Bring each singles tournament's finalists, seeds and matches from the management software (the Software, `nebamgmt-v3`) to the website, read only, and bring over 2019 to 2025 match play records. The structure must later hold every finals format, including team events.

## Implementing this plan

Do not read the whole file: it is about 2600 lines. Issue #315, release branch `release/v1.6.0`, working branch `315-feature-finalists-and-match-play-from-the-management-software`.

**Read first**, in order: this section; "Decisions locked in during scoping"; the Phase 1 rule sections (Pairing rules to Notes for the implementer); the Commit plan; then only the sections the current commit needs.

**When two parts disagree:** decisions, then the Phase 1 rule sections, then the code drafts, then issue #315 and other docs. The repo wins over the plan on a name that does not match; fix the plan when you find one.

**State of the drafts:** no code was compiled or run. Names were spot-checked against the repo, not all of them. Expect compile and analyzer fixes, above all in `LegacyMatchPlayBuilder` (method complexity) and the LINQPad entity names, which exist only once the migration is applied.

**Per commit:**

1. Read the commit's row and its sections.
2. Make the changes in this session.
3. Run `dotnet build`, then only that area's tests, for example `dotnet test --filter-class "*LegacyMatchPlayBuilderTests"` or `dotnet test --filter-trait "Component=Tournaments"`. Show failures, not whole logs.
4. Fix failures. Update the plan if the code drifted.
5. Stage files by name, commit with the subject and the attribution line, tick the box.

Run the full suite once, at the end.

**Do not:**

- Spawn subagents. Agents drafted this plan; one session builds it.
- Build a UI, a public read endpoint or a new permission.
- Add lane pairs, how a finalist advanced, team matches, Challonge ids or bonus pins.
- Move season stats or Series placement off the Software (#387).
- Write any bowler, forfeit or rule breach into a committed file.
- Change the Software. Its session uses "Prompt for the Software".

**Before specific commits:**

- Commit 4: use the `add-ef-migration` skill. Check the generated `matches` unique index has `Npgsql:NullsDistinct = false`.
- Commit 7: the Masters rows are under "Masters fixture rows".
- Commit 8: the job tests create the Software's match play tables themselves.
- Commit 9: the script needs LINQPad passwords `neba.legacy.apikey` and `nebamgmtv3.connectionstring`. Running it is the product owner's step, not part of the build.

**Commit to sections:**

| Commit | Sections |
|---|---|
| 1 | The plan file |
| 2 | API layer: Domain, Factories, Tests. Notes for the implementer |
| 3 | API layer: Domain (`BracketLayout`), Tests. Pairing rules |
| 4 | Database layer: Entity and configurations, `AppDbContext`, Auditing, column order, factory signatures. API layer: Domain (the collections) |
| 5 | API layer: Domain (`Tournament.MatchPlay.cs`), Tests |
| 6 | API layer: Delete handler, Tests |
| 7 | Pairing rules, Half-entered data, Other cases. API layer: Legacy, Factories, Masters fixture rows, Tests |
| 8 | Alerts, Other cases, the job paragraph. API layer: Legacy, Tests |
| 9 | Database layer: the LINQPad script |
| 10 | Other website changes. General rules to add to `CLAUDE.md`. Decisions: Model |
| 11 | Reading the Software. Issue #315, "First, write it down" |
| 12 | Other website changes |
| 13 | None |

**Progress:**

- [x] 1. Add the match play plan
- [x] 2. Add match play types
- [x] 3. Add the bracket layout
- [x] 4. Add the match play tables
- [x] 5. Add match play rules to Tournament
- [x] 6. Keep tournaments with match play from being deleted
- [x] 7. Build matches from the Software's rows
- [x] 8. Sync match play from the Software
- [x] 9. Add the match play port script
- [ ] 10. Document match play
- [ ] 11. Write down how the Software runs finals
- [ ] 12. Add match play go-live steps
- [ ] 13. Run `dotnet format`

## Decisions locked in during scoping

All dated 2026-12-28 and made by the product owner unless marked "default".

### Scope

- Singles match play for 2026 onward comes over as finalists and matches.
- Team match play stays in the Software until team tournaments reach the website (planned for 1.7.0). This includes 2026 team events. No per-bowler copy of 2026 rows.
- 2019 to 2025 rows (round, score, won) go to a table in the `historical` schema, filled by a LINQPad script in this ticket. They are for later display. Season stats for those years are already stored on the website. Supersedes #315's "past finals come over later with a port plan".
- How each finalist advanced moves to #320. Supersedes #315. #315's open questions Q1 to Q3 (a bowler who bowls two squads) move with it (default).
- Lane pairs wait until the website runs match play; a nullable column comes then. Supersedes #315.
- Season stats and Series placement keep reading the Software. #387 moves them. This is an exception to the `CLAUDE.md` rule that a port also moves its readers.
- #315's write-up in the design guide of how the Software works out finalists and the bracket stays in this ticket (default).

### Permissions, UI, safeguards

- No new permission. The only new route is under `/legacy`, behind the existing key.
- No UI. #320 shows the bracket.
- Critical for correctness: a sync replaces one tournament's matches completely or not at all; running it twice gives the same result; two syncs for one tournament cannot overlap; a failed check saves nothing and alerts staff (`IManualInterventionNotifier`).

### Model

- **Tournament Finalist** (`TournamentFinalist`; "finalist" alone already means a Series finalist in the glossary): one competitor in a tournament's finals, with a seed. A bowler today, a team later. Matches point to the finalist, never to a bowler, so teams need no change to the match tables.
- **Match**: the competitors compared with each other. A head-to-head is one match of two; an eliminator round is one match of everyone; a three-person or super match play match is one match of three or four. It stores how many advance. Do not assume half.
- **Match competitor**: a finalist in a match, with won, forfeited and an optional forfeit reason.
- **Match game score**: one game's score for a match competitor. It names the bowler; empty later for a Baker game.
- Masters (double elimination) needs bracket (winners, losers, final), round and match number.
- Future, not built: super match play bonus pins, lane pair, Challonge ids (#386).

### Reading the Software

Match play is `Stats` joined to `Stats_MatchPlayStats`: one row per bowler per round (`Round`, `Score`, `Games`, `HighGame`, `Winner`). No match, pairing, seed, lane or forfeit is stored. The Software saves pasted rows one at a time, so `Stats.Id` rises in paste order.

- Round codes: the number of competitors left (64, 56, 48, 40, 32, 24, 16, 12, 8, 6, 4, 2). Masters uses 101 to 105, -101 to -106, and 107 for the final. Invitational round robin uses 999.
- **Bracket pairing**: take consecutive `Id`s in the first round only. Build every later round from winners: the winners of matches 1 and 2 meet, then 3 and 4. With play-ins, the first full (power of two) round also takes `Id` order. Do not trust `Id` order in later rounds: in the 2026-09 Dexter Singles the round of 16 was partly missed in the paste and added later. Ascending order pairs two losers; descending order passes a win/loss check with the wrong opponents.
- **Seeds**: from position in the first round, using standard bracket order (1, 32, 16, 17, ...), including byes. The printed roll call is not reliable (a missed roll call moves seeds).
- **Eliminator**: the whole round is one match; a fresh game each round; the top half advance. Byes match the bracket's. Row order does not matter and is not reliable (product owner, 2026-12-28). Eliminator bowlers are seeded (byes go by seed), but the rows cannot give the seed: see Seeds below.
- **Hand-entered rounds**: before the spreadsheet paste, staff sometimes entered winners first, then losers. A bracket entered that way fails the pairing check; the fix is to delete and repaste the first round.
- **Tournament of Champions**: two games. Game scores are `HighGame` and `Score - HighGame`. Their order does not matter.
- **Scores**: 1 means a forfeit (stored as forfeited, no game score, left out of averages). 0 means no score (Baker; team events). Both rules live only in the `Legacy` namespace.
- One 2026 forfeit is already entered as a score of 1. The LINQPad script asks for the tournament, bowler, round and reason when run, so no bowler or breach is written into this public repository (2026-12-28). A later sync must keep a forfeit reason.
- The forfeit reason is not shown publicly without a separate decision (default).

### Software changes

Only route calls. After every add, edit and delete of match play, whether or not the tournament is completed, call the new `/legacy` match play sync. Today's `NotifyTournamentStatsUpdated` fires only for completed tournaments and never on delete.

- **Reported by the Software after it built the call (2026-12-28).** It calls `POST /legacy/tournaments/match-play/sync` after every add, edit and delete, open or completed, team tournaments included. It tries 3 times, then only logs. `Score`, `Games` and `HighGame` are 0 when only results were recorded. Calls can arrive close together, after nothing changed, or after a partly failed add.
- **Round code 0** is bad data from an old edit bug on Masters and round robin rows. It is never a round: the sync saves nothing and alerts, naming the fix (pick the round again in the Software). The LINQPad script reports 0 rows and leaves them out of the historical table; fix them and run it again.
- **Re-sync**: run the LINQPad script with `RequestSync`. It is safe to repeat, and covers lost calls and a bowler merge (`Scripts/Merge Bowler.sql` does not call the website). A merge does not move bowlers in the historical table.

### General rules to add to `CLAUDE.md`

- When the website takes over a step, that step is disabled in the Software. Where later steps stay in the Software, the website writes rows into the Software's database as if done there.
- Each data move reviews where stats come from, and whether each figure should now be worked out from website data.

### Database defaults taken (2026-12-28, default; correct any)

- `Tournament` stays the aggregate root and owns finalists and matches, in a partial file `Tournament.MatchPlay.cs`.
- A forfeit reason stays on the match competitor. A sync carries it over by bowler, bracket side and round, and alerts if one would be dropped. A failed check saves nothing, so deleting and repasting a round keeps it.
- A sync updates finalists by bowler (ids stay stable for #320 and #386) and replaces the matches.
- `bracket_side` is null for single elimination and eliminator. Only double elimination sets it (product owner, 2026-12-28).
- In double elimination, the match between the two bracket winners is `Final`. If the winners bracket winner loses it, the second match is each bowler's deciding loss and is stored on the `Losers` side as its next round (product owner, 2026-12-28). The Software allows one row per bowler per round, so staff enter the first final as round 105 and the second match as Finals (107), as in 2023.
- Seed is nullable: null when position cannot give it.
- A bowler cannot be deleted while a finalist. A tournament with finalists or historical match play cannot be deleted.
- The historical table also keeps games and high game, and includes 2019 to 2025 team events (one row per bowler, as stored).
- 2026 singles come over by calling the new sync once per tournament, so the pairing rule is written once. The LINQPad script fills the historical table, sets the forfeit reason and reports.
- A bracket entered round by round is valid as far as it goes.

### Not yet checked

- Live column types in both databases (read from the Software's model only).
- A bowler merge in the Software (`Scripts/Merge Bowler.sql`) moves ids without calling the website.
- Whether Invitational round robin rows can form matches. Plan to skip them and report.
- A LINQPad check must list every bracket round where the pairing rule does not give one winner and one loser per match.

## Phase 1: API

*(Code draft, approved 2026-12-28. Never compiled.)*

### Pairing rules

- N = highest round code present, P = largest power of two below N. If N is a power of two, N rows and no byes; else 2(N-P) rows, N-P play-ins, 2P-N byes. Matches `TournamentRules2026.CalculateNumberOfByes`. Allowed rounds: N, P, then halves to 2.
- Bracket format only. First round: consecutive ids, ascending (the first row pasted is bracket position 1, confirmed on Dexter). Seeds from the slots of standard order, skipping bye pairs.
- First full round after play-ins: consecutive ids; position i is slot i. A play-in slot must hold that play-in's winner.
- Later rounds: ignore ids; winners of matches 1 and 2 meet, then 3 and 4.
- Bracket match: two competitors, one winner, advancing 1, and the winner's score not lower than the loser's (ties allowed for roll-offs, forfeits exempt). Run this check over past data first.
- Eliminator: one match per round; entrants are the previous winners plus byes; advancing is half the competitors and equals the winners; no loser's score is above the lowest winner's (ties allowed; skipped when there are no scores). Row order is not checked, by the sync or the LINQPad report (product owner, 2026-12-28).
- Legacy only: score 1 forfeited (a winner with 1 fails); 0 no game score; Champions two games are `HighGame` and `Score - HighGame`; a singles row with more than 2 games fails.

- **Masters** (tournament type 6; ignores finals format): a field of 16 (a larger first round, or any code outside this list, saves nothing and alerts; a short round 101 with nothing later just waits). Consecutive ids in every round, checked by hand against 2023 (62 rows, 31 matches) and 2024 (60 rows, 30 matches). Codes: 101 to 104 winners rounds 1 to 4; -101 to -106 losers rounds 1 to 6; 105 the `Final` between the two bracket winners; 107 the second match, present only when the winners bracket winner lost the final, stored as `Losers` round 7. 107 without 105, or with a final the winners bracket winner won, fails. Checks: each bowler is eligible from the feeding round. Winners rounds take the winners of consecutive matches. Losers round 1 takes losers of consecutive winners round 1 matches; even losers rounds take one dropped winners-round loser and one losers winner; odd later rounds take winners of consecutive losers matches; the final takes both bracket winners. Do not assume which dropped loser meets which. A tie in score is allowed (roll-off): 2023 losers round 6 was 213 to 213, 2024 winners round 1 had 188 to 188. Use the 2023 and 2024 rows (Software `Stats.Id` 29322 to 29383 and 35646 to 35705) as test fixtures. Public bracket for 2023: https://challonge.com/nebaMasters2023
- **Seeds (default)**: from position for bracket format only. Null from the sync for eliminator and Masters. For 2026 the LINQPad script sets them from the Roll-Call list. A sync keeps an existing seed it cannot work out. Eliminators after release have no seed unless that step is run.

### Half-entered data

| State | Result |
|---|---|
| First round short, nothing later | Quiet, nothing saved |
| First full round after play-ins short | Save the play-ins only |
| Latest round: a match lacks rows | Save complete matches only |
| Latest eliminator or Masters round short | Omit that whole round (pairing is by id, so one missing row shifts every later pair) |
| Earlier round incomplete while a later one exists | Fail |
| Too many rows, two winners or losers, unexpected bowler or code | Fail |

Fail saves nothing.

### Other cases

| Case | Result |
|---|---|
| Team tournament, or ends before 2026 | Skip, quiet |
| Invitational round robin (999) | Skip, one Info alert |
| Tournament or bowler not linked | Save nothing, alert with ids only |
| A forfeit reason would be lost (including an empty answer) | Save nothing, alert |
| Empty answer otherwise | Clear matches and finalists |

### Alerts (default)

A failed check does not alert at once: the job runs again in 15 minutes, then alerts once per tournament and problem per 6 hours (`IFusionCache`). The Software syncs after every single edit, so a result being corrected passes through a broken state.

### Other website changes

- `DeleteTournamentCommandHandler.HasHistoricalRecordsAsync` adds finalists and historical match play (409).
- No public read endpoint, permission, Contracts, Refit or e2e change.
- Docs: ubiquitous language (Tournament Finalist, Match, Match Competitor, Match Game Score, Match Bracket Side, Seed, Forfeit); the two rules in `CLAUDE.md`; the design guide write-up; the v1.6.0 go-live checklist (deploy the website, then the Software; run the LINQPad script with `Commit` and `RequestSync` true, which syncs the 2026 singles tournaments).

Job: actor scope; lock `match-play:{Software tournament id}` (throws on timeout so Hangfire retries); read header (`[End]`, `TournamentType` 4 Champions, 5 Invitational, 6 Masters, `FinalsFormat` 0 bracket, 1 eliminator, team table means skip); read rows ordered by `Stats.Id`; map bowlers; build and check; one transaction under `CreateExecutionStrategy`, 50 entities per save; alert or reschedule after it. No cache eviction, no domain event.

### Notes for the implementer

- Nothing in the code below has been compiled or run.
- Match ids change on every sync (matches are replaced); finalist ids stay. #386 needs to know this.
- `CheckMatchPlay` returns the definition with kept seeds and forfeit reasons filled in.
- Competitor and score relationships are required with cascade, so removing from a collection deletes the row.
- `LegacyMatchPlayErrors.cs` holds errors about Software data.
- Analyzers may flag the builder for method complexity; split it if so.
- `AuditingConfiguration.AppDbContextAuditedTypes` is opt-in: add the four match play types and review the changed `AuditClassificationInventoryTests` snapshot. `MatchCompetitor.ForfeitReason` is `[PrivateData]`, as a fine's waive reason is.

### Database layer

#### Entity and configurations

`Database/Entities/HistoricalMatchPlayResult.cs`

```csharp
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Entities;

internal sealed class HistoricalMatchPlayResult
{
    public int TournamentId { get; init; }
    public Tournament Tournament { get; init; } = null!;
    public int BowlerId { get; init; }
    public Bowler Bowler { get; init; } = null!;
    public short Round { get; init; }
    public int? Score { get; init; }
    public int? Games { get; init; }
    public int? HighGame { get; init; }
    public bool Won { get; init; }
    public bool Forfeited { get; init; }
}
```

The files below all use `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Metadata.Builders`, namespace `Neba.Api.Database.Configurations`, and the `Bowlers.Domain` / `Tournaments.Domain` namespaces as needed.

`HistoricalMatchPlayResultConfiguration.cs`

```csharp
internal sealed class HistoricalMatchPlayResultConfiguration : IEntityTypeConfiguration<HistoricalMatchPlayResult>
{
    public void Configure(EntityTypeBuilder<HistoricalMatchPlayResult> builder)
    {
        builder.ToTable("match_play_results", AppDbContext.HistoricalSchema);

        builder.HasKey(result => new { result.TournamentId, result.BowlerId, result.Round })
            .HasName("pk_historical_match_play_results");

        builder.Property(result => result.Won).IsRequired();
        builder.Property(result => result.Forfeited).IsRequired();

        builder.HasOne(result => result.Tournament)
            .WithMany()
            .HasForeignKey(result => result.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(result => result.Bowler)
            .WithMany()
            .HasForeignKey(result => result.BowlerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(result => result.BowlerId)
            .HasDatabaseName("ix_historical_match_play_results_bowler_id");
    }
}
```

`TournamentFinalistConfiguration.cs`

```csharp
internal sealed class TournamentFinalistConfiguration : IEntityTypeConfiguration<TournamentFinalist>
{
    public void Configure(EntityTypeBuilder<TournamentFinalist> builder)
    {
        builder.ToTable("tournament_finalists", AppDbContext.DefaultSchema, table =>
            table.HasCheckConstraint("ck_tournament_finalists_seed", "seed IS NULL OR seed >= 1"));

        builder.ConfigureShadowId();
        builder.Property(finalist => finalist.Id).IsUlid();
        builder.HasAlternateKey(finalist => finalist.Id);

        builder.Property<int>(TournamentConfiguration.ForeignKeyName).IsRequired();

        builder.Property(finalist => finalist.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName)
            .IsRequired();

        builder.HasOne(finalist => finalist.Bowler)
            .WithMany()
            .HasForeignKey(finalist => finalist.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(finalist => finalist.Seed)
            .HasColumnName("seed")
            .HasConversion<short>();

        builder.HasIndex(TournamentConfiguration.ForeignKeyName, nameof(TournamentFinalist.BowlerId)).IsUnique();
        builder.HasIndex(TournamentConfiguration.ForeignKeyName, nameof(TournamentFinalist.Seed)).IsUnique();
        builder.HasIndex(finalist => finalist.BowlerId);
    }
}
```

`MatchConfiguration.cs`

```csharp
internal sealed class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    internal const string ForeignKeyName = "match_id";

    public void Configure(EntityTypeBuilder<Match> builder)
    {
        builder.ToTable("matches", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_matches_round", "round >= 1");
            table.HasCheckConstraint("ck_matches_match_number", "match_number >= 1");
            table.HasCheckConstraint("ck_matches_advancing_count", "advancing_count >= 1");
        });

        builder.ConfigureShadowId();
        builder.Property(match => match.Id).IsUlid();
        builder.HasAlternateKey(match => match.Id);

        builder.Property<int>(TournamentConfiguration.ForeignKeyName).IsRequired();

        builder.Property(match => match.BracketSide).HasColumnName("bracket_side");
        builder.Property(match => match.Round).HasColumnName("round").IsRequired();
        builder.Property(match => match.MatchNumber).HasColumnName("match_number").IsRequired();
        builder.Property(match => match.AdvancingCount).HasColumnName("advancing_count").IsRequired();

        // Single elimination has no side, so two nulls must collide.
        builder.HasIndex(
                TournamentConfiguration.ForeignKeyName,
                nameof(Match.BracketSide), nameof(Match.Round), nameof(Match.MatchNumber))
            .IsUnique()
            .AreNullsDistinct(false);

        builder.HasMany(match => match.Competitors)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(match => match.Competitors)
            .HasField("_competitors")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
```

`MatchCompetitorConfiguration.cs`

```csharp
internal sealed class MatchCompetitorConfiguration : IEntityTypeConfiguration<MatchCompetitor>
{
    internal const string ForeignKeyName = "match_competitor_id";
    private const string FinalistForeignKey = "finalist_id";

    public void Configure(EntityTypeBuilder<MatchCompetitor> builder)
    {
        builder.ToTable("match_competitors", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_match_competitors_reason_needs_forfeit", "forfeit_reason IS NULL OR forfeited");
            table.HasCheckConstraint("ck_match_competitors_not_won_and_forfeited", "NOT (won AND forfeited)");
        });

        builder.ConfigureShadowId();
        builder.Property<int>(MatchConfiguration.ForeignKeyName).IsRequired();

        builder.Property(competitor => competitor.TournamentFinalistId)
            .IsUlid(FinalistForeignKey)
            .IsRequired();

        // NoAction, not Restrict: a tournament delete cascades to finalists and matches in one statement.
        builder.HasOne<TournamentFinalist>()
            .WithMany()
            .HasForeignKey(competitor => competitor.TournamentFinalistId)
            .HasPrincipalKey(finalist => finalist.Id)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(competitor => competitor.Won).HasColumnName("won").IsRequired();

        // False is the CLR default too, so the database default is safe.
        builder.Property(competitor => competitor.Forfeited)
            .HasColumnName("forfeited").HasDefaultValue(false).IsRequired();

        builder.Property(competitor => competitor.ForfeitReason)
            .HasColumnName("forfeit_reason").HasMaxLength(200);

        builder.HasIndex(MatchConfiguration.ForeignKeyName, nameof(MatchCompetitor.TournamentFinalistId)).IsUnique();
        builder.HasIndex(competitor => competitor.TournamentFinalistId);

        builder.HasMany(competitor => competitor.Scores)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(competitor => competitor.Scores)
            .HasField("_scores")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
```

If the domain has a max-length constant for the reason, use it in place of 200.

`MatchGameScoreConfiguration.cs`

```csharp
internal sealed class MatchGameScoreConfiguration : IEntityTypeConfiguration<MatchGameScore>
{
    public void Configure(EntityTypeBuilder<MatchGameScore> builder)
    {
        builder.ToTable("match_game_scores", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_match_game_scores_game_number", "game_number >= 1");
            table.HasCheckConstraint("ck_match_game_scores_score", "score BETWEEN 0 AND 300");
        });

        builder.ConfigureShadowId();
        builder.Property<int>(MatchCompetitorConfiguration.ForeignKeyName).IsRequired();

        builder.Property(score => score.GameNumber).HasColumnName("game_number").IsRequired();

        // Nullable ID: mapped by hand, as Tournament.PreviousTournamentId is. Null for a Baker game.
        builder.Property(score => score.BowlerId)
            .HasColumnName(BowlerConfiguration.ForeignKeyName)
            .HasMaxLength(26)
            .IsFixedLength();

        builder.HasOne<Bowler>()
            .WithMany()
            .HasForeignKey(score => score.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(score => score.Score).HasColumnName("score").IsRequired();

        builder.HasIndex(MatchCompetitorConfiguration.ForeignKeyName, nameof(MatchGameScore.GameNumber)).IsUnique();
        builder.HasIndex(score => score.BowlerId);
    }
}
```

Add to `TournamentConfiguration.Configure`:

```csharp
builder.HasMany(tournament => tournament.Finalists)
    .WithOne()
    .HasForeignKey(ForeignKeyName)
    .OnDelete(DeleteBehavior.Cascade);
builder.Navigation(tournament => tournament.Finalists)
    .HasField("_finalists")
    .UsePropertyAccessMode(PropertyAccessMode.Field);

builder.HasMany(tournament => tournament.Matches)
    .WithOne()
    .HasForeignKey(ForeignKeyName)
    .OnDelete(DeleteBehavior.Cascade);
builder.Navigation(tournament => tournament.Matches)
    .HasField("_matches")
    .UsePropertyAccessMode(PropertyAccessMode.Field);
```

#### `AppDbContext`

`MatchBracketSide` is a `SmartEnum<MatchBracketSide>` with int values: `Winners` 1, `Losers` -1, `Final` 0. Zero is safe: "not set" is null and the column has no default.

```csharp
internal DbSet<HistoricalMatchPlayResult> HistoricalMatchPlayResults
    => Set<HistoricalMatchPlayResult>();

// OnModelCreating, after TournamentConfiguration
modelBuilder.ApplyConfiguration(new TournamentFinalistConfiguration());
modelBuilder.ApplyConfiguration(new MatchConfiguration());
modelBuilder.ApplyConfiguration(new MatchCompetitorConfiguration());
modelBuilder.ApplyConfiguration(new MatchGameScoreConfiguration());
// with the other Historical* lines
modelBuilder.ApplyConfiguration(new HistoricalMatchPlayResultConfiguration());

// ConfigureConventions
configurationBuilder.Properties<TournamentFinalistId>()
    .HaveConversion<UlidTypedIdConverter<TournamentFinalistId>>();
configurationBuilder.Properties<MatchId>()
    .HaveConversion<UlidTypedIdConverter<MatchId>>();
// MatchBracketSide needs no line: ConfigureSmartEnum() stores its int value.
```

#### Auditing

`Auditing/AuditingConfiguration.AppDbContextAuditedTypes` is an opt-in list. Add the four new `app` types:

```csharp
typeof(TournamentFinalist), typeof(Match), typeof(MatchCompetitor), typeof(MatchGameScore)
```

`AuditClassificationInventoryTests` has a verified snapshot that changes (the new audited columns, and a "not audited" line for the historical entity), so `test-writer` must review and approve the new lines.

#### `AddMatchPlay` column order

Generate with `dotnet ef`, then reorder only the `columns:` blocks to match.

| Table | Order |
|---|---|
| `app.tournament_finalists` | id, domain_id, tournament_id, bowler_id, seed (smallint, null) |
| `app.matches` | id, domain_id, tournament_id, bracket_side (integer, null), round, match_number, advancing_count |
| `app.match_competitors` | id, match_id, finalist_id (char(26)), won, forfeited (default false), forfeit_reason (varchar(200), null) |
| `app.match_game_scores` | id, match_competitor_id, game_number, bowler_id (char(26), null), score |
| `historical.match_play_results` | tournament_id, bowler_id, round, score (null), games (null), high_game (null), won, forfeited |

Check that the generated `matches` unique index carries `Npgsql:NullsDistinct = false`, and that the foreign keys to `bowlers` and `finalist_id` have no cascade.

#### `data-migration/v1.6.0- Match Play Port.linq`

The LINQPad entity names (`TournamentFinalists`, `Matches`, `MatchCompetitors`, `MatchPlayResults`) are what I expect the driver to generate (it adds a schema prefix only when two tables share a name). Check them once the migration is applied. The `<Connection>` block is the one in the Registration Port.

```csharp
<Query Kind="Program">
  <Connection>
    <ID>e34b0eb3-dca3-44a7-a425-2099814c6c2d</ID>
    <NamingServiceVersion>3</NamingServiceVersion>
    <Persist>true</Persist>
    <Driver Assembly="(internal)" PublicKeyToken="no-strong-name">LINQPad.Drivers.EFCore.DynamicDriver</Driver>
    <AllowDateOnlyTimeOnly>true</AllowDateOnlyTimeOnly>
    <SqlSecurity>true</SqlSecurity>
    <Server>localhost</Server>
    <UserName>postgres</UserName>
    <DisplayName>neba-website (localhost)</DisplayName>
    <Database>bowlneba</Database>
    <DriverData>
      <EncryptSqlTraffic>True</EncryptSqlTraffic>
      <PreserveNumeric1>True</PreserveNumeric1>
      <EFProvider>Npgsql.EntityFrameworkCore.PostgreSQL</EFProvider>
      <ExtraCxOptions>Include Error Detail=true;</ExtraCxOptions>
      <Port>19630</Port>
    </DriverData>
  </Connection>
  <NuGetReference>Microsoft.Data.SqlClient</NuGetReference>
  <Namespace>System.Net.Http</Namespace>
  <Namespace>System.Net.Http.Json</Namespace>
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

using Microsoft.Data.SqlClient;

// Match play (docs/plans/match-play.md, #315). Restates parts of Neba.Api; this script cannot reference it.
//
// 1. Copies 2019-2025 match play rows into historical.match_play_results (inserts missing rows only).
// 2. Asks the website to sync each singles match play tournament ending 2026 or later.
// 3. Records a forfeit reason you type in.
// 4. Sets eliminator and Masters seeds from pasted Roll-Call lists.
// 5. Reports rounds that break the match play rules.
//
// Commit = false writes nothing and posts nothing. Safe to run again. All writes are one transaction.
// Point the saved connection and BaseUrl at the same environment.
// The output and RollCalls hold bowler names: clear RollCalls before committing this file.

const bool Commit = false;
const bool RequestSync = false;   // only honored with Commit
const string BaseUrl = "https://api.bowlneba.com/";

const int Invitational = 5;
const int Masters = 6;
const int Eliminator = 1;
const int RoundRobin = 999;

// Forfeit details are typed in when run. Never write them into this file: the repository is public.

// Software tournament id => the Roll-Call "Export to CSV" text (Seed,Name).
static readonly Dictionary<int, string> RollCalls = new()
{
	// [123] = """
	// Seed,Name
	// 1,First M. Last
	// """,
};

async Task Main()
{
	(Commit ? "COMMIT" : "DRY RUN - nothing will be written or posted.").Dump("Mode");

	var rows = await GetRowsAsync();
	var tournaments = Tournaments.Where(t => t.LegacyId != null).ToList()
		.ToDictionary(t => t.LegacyId!.Value, t => t.Id);
	var bowlers = Bowlers.Where(b => b.LegacyId != null).ToList()
		.ToDictionary(b => b.LegacyId!.Value, b => b.Id);

	ReportRules(rows);

	var toSync = rows.Where(r => r.EndYear >= 2026 && !r.IsTeam && r.Type != Invitational
			&& tournaments.ContainsKey(r.TournamentId))
		.Select(r => r.TournamentId).Distinct().Order().ToList();
	toSync.Dump("Tournaments to sync (Software ids)");

	// The website still has matches, but the Software has no rows: a delete call was lost.
	var withRows = rows.Select(r => r.TournamentId).ToHashSet();
	var onWebsite = Matches.Select(m => m.TournamentId).Distinct().ToList().ToHashSet();
	var emptied = tournaments.Where(t => onWebsite.Contains(t.Value) && !withRows.Contains(t.Key))
		.Select(t => t.Key).ToList();
	emptied.Dump("Tournaments to clear (no rows left in the Software)");

	if (Commit && RequestSync)
	{
		await SyncAsync(toSync, emptied, tournaments);
	}

	using var transaction = Commit ? Database.BeginTransaction() : null;

	PortHistory(rows.Where(r => r.EndYear is >= 2019 and <= 2025).ToList(), tournaments, bowlers);
	SetForfeitReason(tournaments);
	var seeds = await PlanSeedsAsync(rows, tournaments);

	if (!Commit)
	{
		return;
	}

	// Clear first, so a swapped seed does not hit the unique index.
	foreach (var (finalist, _) in seeds) finalist.Seed = null;
	await SaveChangesAsync();
	foreach (var (finalist, seed) in seeds) finalist.Seed = seed;
	await SaveChangesAsync();

	transaction!.Commit();
	"Committed".Dump();
}

void PortHistory(List<Row> rows, Dictionary<int, int> tournaments, Dictionary<int, int> bowlers)
{
	rows.Where(r => !tournaments.ContainsKey(r.TournamentId))
		.GroupBy(r => new { r.TournamentId, r.TournamentName })
		.Select(g => new { g.Key.TournamentId, g.Key.TournamentName, Rows = g.Count() })
		.Dump("History: tournaments not on the website (skipped)");
	rows.Where(r => !bowlers.ContainsKey(r.BowlerId))
		.GroupBy(r => r.BowlerId)
		.Select(g => new { SoftwareBowlerId = g.Key, Rows = g.Count() })
		.Dump("History: bowlers not on the website (skipped)");

	rows.Where(r => r.Round == 0).Dump("History: rows with no round (skipped; fix in the Software and run again)");

	var mapped = rows
		.Where(r => r.Round != 0 && tournaments.ContainsKey(r.TournamentId) && bowlers.ContainsKey(r.BowlerId))
		.GroupBy(r => (Tournament: tournaments[r.TournamentId], Bowler: bowlers[r.BowlerId], Round: (short)r.Round))
		.ToList();

	mapped.Where(g => g.Count() > 1).SelectMany(g => g)
		.Dump("History: two Software rows for one key (all skipped; fix and run again)");
	rows.Where(r => r.Score == 1 && r.Winner).Dump("History: a winner with a forfeit score (check)");

	var existing = MatchPlayResults
		.Select(h => new { h.TournamentId, h.BowlerId, h.Round }).ToList()
		.Select(h => (h.TournamentId, h.BowlerId, h.Round))
		.ToHashSet();

	var toInsert = mapped
		.Where(g => g.Count() == 1 && !existing.Contains(g.Key))
		.Select(g => (g.Key, Row: g.Single()))
		.ToList();

	new { Rows = rows.Count, AlreadyLoaded = mapped.Count(g => existing.Contains(g.Key)), ToInsert = toInsert.Count }
		.Dump("History summary");

	if (!Commit)
	{
		return;
	}

	MatchPlayResults.AddRange(toInsert.Select(x =>
	{
		// 1 is a forfeit, 0 is no score: neither is a game bowled.
		var bowled = x.Row.Score > 1;
		return new MatchPlayResults
		{
			TournamentId = x.Key.Tournament,
			BowlerId = x.Key.Bowler,
			Round = x.Key.Round,
			Score = bowled ? x.Row.Score : null,
			Games = bowled && x.Row.Games > 0 ? x.Row.Games : null,
			HighGame = bowled && x.Row.HighGame > 0 ? x.Row.HighGame : null,
			Won = x.Row.Winner,
			Forfeited = x.Row.Score == 1
		};
	}));
}

async Task SyncAsync(List<int> softwareIds, List<int> emptied, Dictionary<int, int> tournaments)
{
	using var http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
	http.DefaultRequestHeaders.Add("X-Api-Key", Util.GetPassword("neba.legacy.apikey"));

	// Match ids change on every sync, so a new id shows that the queued job has finished.
	var lastMatchId = Matches.Select(m => (int?)m.Id).Max() ?? 0;

	// Emptied tournaments are posted but not waited for: they get no new match ids.
	foreach (var id in softwareIds.Concat(emptied))
	{
		using var response = await http.PostAsJsonAsync("legacy/tournaments/match-play/sync", new { tournamentId = id });
		response.EnsureSuccessStatusCode();
	}

	// The route only queues. A tournament that fails a check is retried later and alerts staff.
	List<int> Missing() => softwareIds.Where(id =>
	{
		var websiteId = tournaments[id];
		return !Matches.Any(m => m.TournamentId == websiteId && m.Id > lastMatchId);
	}).ToList();

	for (var attempt = 0; attempt < 24 && Missing().Count > 0; attempt++)
	{
		await Task.Delay(TimeSpan.FromSeconds(5));
	}

	Missing().Dump("Sync: not finished (check alerts, then run again before setting seeds or reasons)");
}

void SetForfeitReason(Dictionary<int, int> tournaments)
{
	var softwareTournament = Util.ReadLine<int?>("Forfeit reason: Software tournament id (empty to skip)");
	if (softwareTournament is null)
	{
		return;
	}

	var forfeitBowler = Util.ReadLine<int>("Software bowler id");
	var roundCode = Util.ReadLine<int>("Software round code");

	// Masters codes are stored as a side (1 winners, -1 losers, 0 final) and a round on that side.
	(int? side, int forfeitRound) = roundCode switch
	{
		105 => (0, 1),
		107 => (-1, 7),
		> 100 => (1, roundCode - 100),
		< 0 => (-1, -roundCode - 100),
		_ => ((int?)null, roundCode),
	};
	var reason = Util.ReadLine("Reason (200 characters at most)")?.Trim();

	if (string.IsNullOrEmpty(reason) || reason.Length > 200)
	{
		"A reason of 1 to 200 characters is needed".Dump("Forfeit reason");
		return;
	}

	if (!tournaments.TryGetValue(softwareTournament.Value, out var tournamentId))
	{
		"That tournament is not on the website".Dump("Forfeit reason");
		return;
	}

	var competitor = (
		from c in MatchCompetitors
		join m in Matches on c.MatchId equals m.Id
		join f in TournamentFinalists on c.FinalistId equals f.DomainId
		join b in Bowlers on f.BowlerId equals b.DomainId
		where m.TournamentId == tournamentId && m.BracketSide == side && m.Round == forfeitRound
			&& b.LegacyId == forfeitBowler
		select c).SingleOrDefault();

	if (competitor is null || !competitor.Forfeited)
	{
		(competitor is null ? "Row not on the website yet" : "Row is not marked forfeited").Dump("Forfeit reason");
		return;
	}

	if (competitor.ForfeitReason is not null)
	{
		competitor.ForfeitReason.Dump("Forfeit reason already set");
		return;
	}

	competitor.ForfeitReason = reason;   // saved only on commit
	reason.Dump("Forfeit reason to set");
}

async Task<List<(TournamentFinalists Finalist, short Seed)>> PlanSeedsAsync(List<Row> rows, Dictionary<int, int> tournaments)
{
	var names = await GetSoftwareNamesAsync();
	var legacyBowlers = Bowlers.Where(b => b.LegacyId != null).ToList()
		.ToDictionary(b => b.DomainId, b => b.LegacyId!.Value);
	var planned = new List<(TournamentFinalists, short)>();

	rows.Where(r => r.EndYear >= 2026 && !r.IsTeam && (r.Type == Masters || r.Format == Eliminator))
		.Select(r => new { r.TournamentId, r.TournamentName }).Distinct()
		.Where(t => !RollCalls.ContainsKey(t.TournamentId))
		.Dump("Seeds: eliminator or Masters with no Roll-Call list");

	foreach (var (softwareId, text) in RollCalls)
	{
		var first = rows.FirstOrDefault(r => r.TournamentId == softwareId);
		if (first is null || (first.Type != Masters && first.Format != Eliminator)
			|| !tournaments.TryGetValue(softwareId, out var tournamentId))
		{
			softwareId.Dump("Seeds: list ignored (unknown, unlinked, or seeds come from the bracket)");
			continue;
		}

		var finalists = TournamentFinalists.Where(f => f.TournamentId == tournamentId).ToList();
		var byName = finalists
			.Where(f => legacyBowlers.ContainsKey(f.BowlerId))
			.ToLookup(f => Normalize(names[legacyBowlers[f.BowlerId]]), StringComparer.OrdinalIgnoreCase);

		var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Where(line => !line.StartsWith("Seed,", StringComparison.OrdinalIgnoreCase))
			.Select(line => line.Split(',', 2))
			.Select(parts => (Seed: short.Parse(parts[0]), Name: Normalize(parts[1])))
			.ToList();

		var matched = lines
			.Where(line => byName[line.Name].Count() == 1)
			.Select(line => (Finalist: byName[line.Name].Single(), line.Seed))
			.ToList();

		var unmatchedLines = lines.Where(line => byName[line.Name].Count() != 1).ToList();
		var unseeded = finalists.Except(matched.Select(m => m.Finalist)).Count();
		var repeated = lines.GroupBy(line => line.Seed).Any(g => g.Count() > 1)
			|| matched.Select(m => m.Finalist).Distinct().Count() != matched.Count;

		if (finalists.Count == 0 || unmatchedLines.Count > 0 || unseeded > 0 || repeated)
		{
			new { softwareId, Finalists = finalists.Count, unmatchedLines, unseeded, repeated }
				.Dump("Seeds: not set for this tournament");
			continue;
		}

		new { softwareId, Count = matched.Count }.Dump("Seeds to set");
		planned.AddRange(matched);
	}

	return planned;
}

static string Normalize(string name)
	=> string.Join(' ', name.Replace(",", "").Split(' ', StringSplitOptions.RemoveEmptyEntries));

void ReportRules(List<Row> rows)
{
	var problems = new List<Problem>();
	var unchecked_ = new List<object>();

	foreach (var group in rows.GroupBy(r => r.TournamentId))
	{
		var first = group.First();

		if (first.IsTeam || first.Type == Invitational || group.Any(r => r.Round == RoundRobin))
		{
			unchecked_.Add(new { first.TournamentId, first.TournamentName, Why = first.IsTeam ? "Team" : "Round robin" });
		}
		else if (first.Type == Masters)
		{
			foreach (var round in group.GroupBy(r => r.Round))
			{
				CheckPairs(round.OrderBy(r => r.Id).ToList(), problems);
			}
		}
		else if (first.Format == Eliminator)
		{
			foreach (var round in group.GroupBy(r => r.Round))
			{
				CheckEliminator(round.ToList(), problems);
			}
		}
		else
		{
			CheckBracket(group.ToList(), problems);
		}
	}

	problems.OrderBy(p => p.TournamentId).ThenByDescending(p => p.Round).Dump("Rounds that break the rules", 1);
	unchecked_.Dump("Not checked", 1);
}

// Consecutive ids make a match. Returns the winners in match order.
static List<int> CheckPairs(List<Row> ordered, List<Problem> problems)
{
	var winners = new List<int>();

	foreach (var pair in ordered.Chunk(2))
	{
		var problem = MatchProblem(pair);
		if (problem is null)
		{
			winners.Add(pair.Single(r => r.Winner).BowlerId);
		}
		else
		{
			problems.Add(Problem.For(pair[0], $"{problem}: bowlers {string.Join(", ", pair.Select(r => r.BowlerId))}"));
		}
	}

	return winners;
}

static string? MatchProblem(IReadOnlyCollection<Row> pair)
{
	if (pair.Count != 2) return "Not two bowlers";
	if (pair.Count(r => r.Winner) != 1) return "Not one winner and one loser";

	var won = pair.Single(r => r.Winner);
	var lost = pair.Single(r => !r.Winner);
	if (won.Score == 1) return "Winner has a forfeit score";

	// A tie is a roll-off. A forfeit (1) is below any score.
	return won.Score < lost.Score ? "Winner scored less" : null;
}

static void CheckBracket(List<Row> rows, List<Problem> problems)
{
	var byRound = rows.GroupBy(r => r.Round).ToDictionary(g => g.Key, g => g.OrderBy(r => r.Id).ToList());
	var top = byRound.Keys.Max();
	if (top < 2)
	{
		problems.Add(Problem.For(rows[0], "Unexpected round code"));
		return;
	}

	var full = 1 << (int)Math.Log2(top);

	var expected = new List<int> { top };
	for (var r = full == top ? top / 2 : full; r >= 2; r /= 2) expected.Add(r);

	foreach (var code in byRound.Keys.Except(expected))
	{
		problems.Add(Problem.For(byRound[code][0], "Unexpected round code"));
	}

	List<int> winners = [];
	foreach (var code in expected)
	{
		if (!byRound.TryGetValue(code, out var round))
		{
			if (byRound.Keys.Any(k => k < code))
			{
				problems.Add(new Problem(rows[0].TournamentId, rows[0].TournamentName, code, "Round is missing"));
			}
			return;
		}

		var before = problems.Count;

		if (code == top || code == full)
		{
			// The first round, and the first full round after play-ins, go by id.
			var playInWinners = winners;
			winners = CheckPairs(round, problems);
			foreach (var lost in playInWinners.Except(round.Select(r => r.BowlerId)))
			{
				problems.Add(Problem.For(round[0], $"Play-in winner {lost} is missing"));
			}
		}
		else
		{
			// Later rounds ignore ids: winners of matches 1 and 2 meet, then 3 and 4.
			var next = new List<int>();
			foreach (var meeting in winners.Chunk(2))
			{
				var pair = round.Where(r => meeting.Contains(r.BowlerId)).ToList();
				var problem = MatchProblem(pair);
				if (problem is null) next.Add(pair.Single(r => r.Winner).BowlerId);
				else problems.Add(Problem.For(round[0], $"{problem}: bowlers {string.Join(", ", meeting)}"));
			}
			if (round.Count != winners.Count) problems.Add(Problem.For(round[0], "Row count does not fit the round before"));
			winners = next;
		}

		if (problems.Count > before) return;   // later rounds cannot be worked out
	}
}

// No order check: half win, and no loser outscores the lowest winner.
static void CheckEliminator(List<Row> round, List<Problem> problems)
{
	var won = round.Where(r => r.Winner).ToList();
	var lost = round.Where(r => !r.Winner).ToList();

	if (won.Count != lost.Count)
	{
		problems.Add(Problem.For(round[0], $"{won.Count} winners, {lost.Count} losers"));
	}
	else if (won.Any(r => r.Score == 1))
	{
		problems.Add(Problem.For(round[0], "A winner has a forfeit score"));
	}
	else if (round.Any(r => r.Score > 1) && lost.Max(r => r.Score) > won.Min(r => r.Score))
	{
		problems.Add(Problem.For(round[0], "A loser outscored a winner"));
	}
}

record Row(
	int Id, int TournamentId, string TournamentName, int EndYear, int? Type, int? Format, bool IsTeam,
	int BowlerId, int Round, int Score, int Games, int HighGame, bool Winner);

record Problem(int TournamentId, string TournamentName, int Round, string What)
{
	public static Problem For(Row row, string what) => new(row.TournamentId, row.TournamentName, row.Round, what);
}

async Task<List<Row>> GetRowsAsync()
{
	var table = await QuerySoftwareDatabaseAsync("""
		select s.Id, s.TournamentId, t.Name, year(t.[End]) as EndYear, st.TournamentType, st.FinalsFormat,
			cast(case when tt.Id is null then 0 else 1 end as bit) as IsTeam,
			s.BowlerId, m.Round, m.Score, m.Games, m.HighGame, m.Winner
		from dbo.Stats s
		join dbo.Stats_MatchPlayStats m on m.Id = s.Id
		join dbo.Tournaments t on t.Id = s.TournamentId
		left join dbo.Tournaments_SinglesTournament st on st.Id = t.Id
		left join dbo.Tournaments_TeamTournament tt on tt.Id = t.Id
		where t.[End] >= '20190101'
		order by s.Id
		""");

	return [.. table.AsEnumerable().Select(r => new Row(
		r.Field<int>("Id"), r.Field<int>("TournamentId"), r.Field<string>("Name")!, r.Field<int>("EndYear"),
		r.Field<int?>("TournamentType"), r.Field<int?>("FinalsFormat"), r.Field<bool>("IsTeam"),
		r.Field<int>("BowlerId"), r.Field<int>("Round"), r.Field<int>("Score"), r.Field<int>("Games"),
		r.Field<int>("HighGame"), r.Field<bool>("Winner")))];
}

// As the Software's Bowler.GetName, with the commas its CSV export removes.
async Task<Dictionary<int, string>> GetSoftwareNamesAsync()
{
	var table = await QuerySoftwareDatabaseAsync("select Id, FirstName, MiddleInitial, LastName, Suffix from dbo.Bowlers");

	return table.AsEnumerable().ToDictionary(
		r => r.Field<int>("Id"),
		r =>
		{
			var middle = r.Field<string>("MiddleInitial")?.Trim();
			return $"{r.Field<string>("FirstName")} {(string.IsNullOrEmpty(middle) ? "" : middle + ".")} "
				+ $"{r.Field<string>("LastName")} {r.Field<string>("Suffix")}";
		});
}

#region Database Queries

public async Task<DataTable> QuerySoftwareDatabaseAsync(string query)
{
	using SqlConnection connection = new(Util.GetPassword("nebamgmtv3.connectionstring"));
	await connection.OpenAsync();

	using SqlCommand command = new(query, connection);
	DataTable table = new();
	await Task.Run(() => new SqlDataAdapter(command).Fill(table));
	return table;
}

#endregion
```

Go-live note: this script does the syncing, so go-live is one run with `Commit` and `RequestSync` both true.

#### Test factory signatures (`tests/Neba.TestFactory/Tournaments/`)

```csharp
// HistoricalMatchPlayResultFactory
public const short ValidRound = 2;
public const int ValidScore = 200, ValidGames = 1, ValidHighGame = 200;
internal static HistoricalMatchPlayResult Create(Bowler? bowler = null, Tournament? tournament = null,
    short? round = null, int? score = null, int? games = null, int? highGame = null,
    bool won = true, bool forfeited = false);
internal static IReadOnlyCollection<HistoricalMatchPlayResult> Bogus(int count,
    IReadOnlyCollection<Bowler>? bowlers = null, IReadOnlyCollection<Tournament>? tournaments = null, int? seed = null);
```


The delete-handler change (refuse deleting a tournament with finalists or historical match play) is outside this layer; it belongs to the handler.

#### Not checked

- Nothing was compiled or run, and no migration was generated.
- The LINQPad entity names, and whether the Roll-Call CSV names match `Bowler.GetName` exactly. I read the CSV export but not how the seeding list builds `Name`. The dry run lists any line that does not match.
- Software enum values for eliminator format come from the plan. Column types come from the Software's model, not the live database.

### API layer

#### Domain (`Features/Tournaments/Domain`)

`Tournament.cs`: change to `public sealed partial class Tournament`.

Typed ids, one file each (`TournamentFinalistId`, `MatchId`):
```csharp
using StronglyTypedIds;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Unique identifier for a tournament finalist.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct TournamentFinalistId;
```

`MatchBracketSide.cs`
```csharp
using Ardalis.SmartEnum;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>The side of a double elimination bracket. Null on a match of any other format.</summary>
public sealed class MatchBracketSide : SmartEnum<MatchBracketSide>
{
    /// <summary>Bowlers with no loss.</summary>
    public static readonly MatchBracketSide Winners = new(nameof(Winners), 1);
    /// <summary>Bowlers with one loss, and the second final.</summary>
    public static readonly MatchBracketSide Losers = new(nameof(Losers), -1);
    /// <summary>The match between the two bracket winners.</summary>
    public static readonly MatchBracketSide Final = new(nameof(Final), 0);

    private MatchBracketSide(string name, int value) : base(name, value) { }
}
```

`TournamentFinalist.cs`
```csharp
using ErrorOr;
using Neba.Api.Features.Bowlers.Domain;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>One competitor in a tournament's finals.</summary>
public sealed class TournamentFinalist
{
    /// <summary>Unique identifier.</summary>
    public required TournamentFinalistId Id { get; init; }
    /// <summary>The bowler.</summary>
    public required BowlerId BowlerId { get; init; }
    internal Bowler Bowler { get; init; } = null!;
    /// <summary>Finals seed; null when unknown.</summary>
    public int? Seed { get; private set; }

    internal static ErrorOr<TournamentFinalist> Create(BowlerId bowlerId, int? seed)
        => seed < 1
            ? MatchPlayErrors.SeedInvalid(bowlerId, seed.Value)
            : new TournamentFinalist { Id = TournamentFinalistId.New(), BowlerId = bowlerId, Seed = seed };

    internal ErrorOr<Updated> SetSeed(int? seed)
    {
        if (seed < 1)
        {
            return MatchPlayErrors.SeedInvalid(BowlerId, seed.Value);
        }

        Seed = seed;
        return Result.Updated;
    }
}
```

`Match.cs`
```csharp
using ErrorOr;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>The finalists compared with each other in one round.</summary>
public sealed class Match
{
    private readonly List<MatchCompetitor> _competitors = [];

    /// <summary>Unique identifier.</summary>
    public required MatchId Id { get; init; }
    /// <summary>Double elimination side; otherwise null.</summary>
    public MatchBracketSide? BracketSide { get; init; }
    /// <summary>Competitors left, or the ordinal within a Masters side.</summary>
    public required short Round { get; init; }
    /// <summary>Position within the round, from 1.</summary>
    public required short MatchNumber { get; init; }
    /// <summary>How many competitors advance.</summary>
    public required short AdvancingCount { get; init; }
    /// <summary>The competitors.</summary>
    public IReadOnlyCollection<MatchCompetitor> Competitors => _competitors.AsReadOnly();

    internal static ErrorOr<Match> Create(MatchBracketSide? bracketSide, short round, short matchNumber, short advancingCount)
        => round < 1 || matchNumber < 1 || advancingCount < 1
            ? MatchPlayErrors.MatchNumbersInvalid(round, matchNumber)
            : new Match
            {
                Id = MatchId.New(),
                BracketSide = bracketSide,
                Round = round,
                MatchNumber = matchNumber,
                AdvancingCount = advancingCount
            };

    internal ErrorOr<Success> AddCompetitor(MatchCompetitor competitor)
    {
        if (_competitors.Exists(c => c.TournamentFinalistId == competitor.TournamentFinalistId))
        {
            return MatchPlayErrors.CompetitorDuplicated(Round, MatchNumber);
        }

        _competitors.Add(competitor);
        return Result.Success;
    }

    internal void RemoveCompetitor(MatchCompetitor competitor) => _competitors.Remove(competitor);
}
```

`MatchCompetitor.cs`
```csharp
using ErrorOr;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A finalist's part in a match.</summary>
public sealed class MatchCompetitor
{
    /// <summary>Longest forfeit reason.</summary>
    public const int ForfeitReasonMaxLength = 200;
    private readonly List<MatchGameScore> _scores = [];

    /// <summary>The finalist.</summary>
    public required TournamentFinalistId TournamentFinalistId { get; init; }
    /// <summary>Whether the finalist advanced.</summary>
    public bool Won { get; init; }
    /// <summary>Whether the finalist forfeited.</summary>
    public bool Forfeited { get; init; }
    /// <summary>Why; only on a forfeit.</summary>
    public string? ForfeitReason { get; init; }
    /// <summary>Game scores; empty when none was recorded.</summary>
    public IReadOnlyCollection<MatchGameScore> Scores => _scores.AsReadOnly();

    internal static ErrorOr<MatchCompetitor> Create(
        TournamentFinalistId finalistId, bool won, bool forfeited, string? forfeitReason,
        IReadOnlyCollection<MatchGameScoreDefinition> scores)
    {
        if (won && forfeited)
        {
            return MatchPlayErrors.WonAndForfeited;
        }

        if (forfeitReason is not null
            && (!forfeited || string.IsNullOrWhiteSpace(forfeitReason) || forfeitReason.Length > ForfeitReasonMaxLength))
        {
            return MatchPlayErrors.ForfeitReasonInvalid;
        }

        if (scores.Select(s => s.GameNumber).Distinct().Count() != scores.Count)
        {
            return MatchPlayErrors.GameDuplicated;
        }

        var competitor = new MatchCompetitor
        {
            TournamentFinalistId = finalistId,
            Won = won,
            Forfeited = forfeited,
            ForfeitReason = forfeitReason
        };

        foreach (var score in scores)
        {
            var created = MatchGameScore.Create(score.GameNumber, score.BowlerId, score.Score);
            if (created.IsError)
            {
                return created.Errors;
            }

            competitor._scores.Add(created.Value);
        }

        return competitor;
    }
}
```

`MatchGameScore.cs`
```csharp
using ErrorOr;
using Neba.Api.Features.Bowlers.Domain;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>One game's score for a match competitor.</summary>
public sealed class MatchGameScore
{
    /// <summary>Game within the match, from 1.</summary>
    public required short GameNumber { get; init; }
    /// <summary>Who bowled it; null for a Baker game.</summary>
    public BowlerId? BowlerId { get; init; }
    /// <summary>Pins, 0 to 300.</summary>
    public required int Score { get; init; }

    internal static ErrorOr<MatchGameScore> Create(short gameNumber, BowlerId? bowlerId, int score)
        => gameNumber < 1 || score is < 0 or > 300
            ? MatchPlayErrors.GameScoreInvalid(gameNumber, score)
            : new MatchGameScore { GameNumber = gameNumber, BowlerId = bowlerId, Score = score };
}
```

`MatchPlayDefinition.cs`
```csharp
using Neba.Api.Features.Bowlers.Domain;
namespace Neba.Api.Features.Tournaments.Domain;

internal sealed record MatchPlayDefinition(
    IReadOnlyList<TournamentFinalistDefinition> Finalists, IReadOnlyList<MatchDefinition> Matches)
{
    public static MatchPlayDefinition Empty { get; } = new([], []);
}

internal sealed record TournamentFinalistDefinition(BowlerId BowlerId, int? Seed);

internal sealed record MatchDefinition(
    MatchBracketSide? BracketSide, short Round, short MatchNumber, short AdvancingCount,
    IReadOnlyList<MatchCompetitorDefinition> Competitors);

internal sealed record MatchCompetitorDefinition(
    BowlerId BowlerId, bool Won, bool Forfeited, string? ForfeitReason, IReadOnlyList<MatchGameScoreDefinition> Scores);

internal sealed record MatchGameScoreDefinition(short GameNumber, BowlerId? BowlerId, int Score);
```

`MatchPlayErrors.cs`
```csharp
using ErrorOr;
using Neba.Api.Features.Bowlers.Domain;
namespace Neba.Api.Features.Tournaments.Domain;

internal static class MatchPlayErrors
{
    public static Error NotSingles => Error.Validation("Tournament.MatchPlay.NotSingles", "Match play is recorded for singles tournaments only.");
    public static Error WonAndForfeited => Error.Validation("MatchCompetitor.WonAndForfeited", "A forfeit cannot be a win.");
    public static Error ForfeitReasonInvalid => Error.Validation("MatchCompetitor.ForfeitReason.Invalid", "A reason needs a forfeit and at most 200 characters.");
    public static Error GameDuplicated => Error.Validation("MatchCompetitor.Scores.Duplicated", "A game number appears twice.");

    public static Error SeedInvalid(BowlerId bowlerId, int seed)
        => Error.Validation("TournamentFinalist.Seed.Invalid", "A seed must be 1 or more.",
            new() { ["BowlerId"] = bowlerId.ToString(), ["Seed"] = seed });

    public static Error FinalistDuplicated(BowlerId bowlerId)
        => Error.Validation("Tournament.Finalists.Duplicated", "A bowler is a finalist twice.",
            new() { ["BowlerId"] = bowlerId.ToString() });

    public static Error SeedDuplicated(int seed)
        => Error.Validation("Tournament.Finalists.SeedDuplicated", "Two finalists have one seed.", new() { ["Seed"] = seed });

    public static Error GameScoreInvalid(short gameNumber, int score)
        => Error.Validation("MatchGameScore.Invalid", "A game is 1 or more and a score is 0 to 300.",
            new() { ["Game"] = gameNumber, ["Score"] = score });

    public static Error MatchNumbersInvalid(short round, short match) => ForMatch("Match.Numbers.Invalid", "Round, match and advancing count must be 1 or more.", round, match);
    public static Error MatchDuplicated(short round, short match) => ForMatch("Tournament.Matches.Duplicated", "A match appears twice.", round, match);
    public static Error CompetitorDuplicated(short round, short match) => ForMatch("Match.Competitors.Duplicated", "A finalist is in a match twice.", round, match);
    public static Error CompetitorNotFinalist(short round, short match) => ForMatch("Match.Competitors.NotFinalist", "A competitor is not a finalist of this tournament.", round, match);
    public static Error AdvancingInvalid(short round, short match) => ForMatch("Match.AdvancingCount.Invalid", "More advance than compete, or more won than advance.", round, match);

    public static Error ForfeitReasonDropped(BowlerId bowlerId, short round)
        => Error.Conflict("Tournament.MatchPlay.ForfeitReasonDropped", "This change would lose a recorded forfeit reason.",
            new() { ["BowlerId"] = bowlerId.ToString(), ["Round"] = round });

    private static Error ForMatch(string code, string description, short round, short match)
        => Error.Validation(code, description, new() { ["Round"] = round, ["Match"] = match });
}
```

`BracketLayout.cs`
```csharp
using System.Numerics;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>The shape of a single elimination field.</summary>
internal static class BracketLayout
{
    private static readonly int[] FieldSizes = [2, 4, 6, 8, 12, 16, 24, 32, 40, 48, 56, 64];

    public static bool IsSupportedFieldSize(int fieldSize) => FieldSizes.Contains(fieldSize);

    public static bool HasPlayIns(int fieldSize) => !BitOperations.IsPow2(fieldSize);

    /// <summary>The field itself, or the largest power of two below it.</summary>
    public static int FirstFullRound(int fieldSize)
        => HasPlayIns(fieldSize) ? (int)BitOperations.RoundUpToPowerOf2((uint)fieldSize) / 2 : fieldSize;

    public static int ByeCount(int fieldSize) => (int)BitOperations.RoundUpToPowerOf2((uint)fieldSize) - fieldSize;

    public static IReadOnlyList<int> Rounds(int fieldSize)
    {
        var rounds = new List<int> { fieldSize };
        for (var next = HasPlayIns(fieldSize) ? FirstFullRound(fieldSize) : fieldSize / 2; next >= 2; next /= 2)
        {
            rounds.Add(next);
        }

        return rounds;
    }

    public static int BowlersInRound(int round, int fieldSize)
        => round == fieldSize && HasPlayIns(fieldSize) ? 2 * (fieldSize - FirstFullRound(fieldSize)) : round;

    /// <summary>Standard order: 1, 32, 16, 17 and so on. The size is a power of two.</summary>
    public static IReadOnlyList<int> SeedOrder(int size)
    {
        List<int> order = [1];
        for (var width = 2; width <= size; width *= 2)
        {
            order = [.. order.SelectMany(seed => new[] { seed, width + 1 - seed })];
        }

        return order;
    }

    /// <summary>The seeds that meet in the first round played, in bracket order.</summary>
    public static IReadOnlyList<(int Higher, int Lower)> OpeningPairs(int fieldSize)
    {
        var half = (int)BitOperations.RoundUpToPowerOf2((uint)fieldSize) / 2;

        return [.. SeedOrder(half).Select(seed => (Higher: seed, Lower: 2 * half + 1 - seed)).Where(pair => pair.Lower <= fieldSize)];
    }
}
```
"Which winners meet" is matches 2k-1 and 2k of the previous round. It is one line in the builder.

`Tournament.MatchPlay.cs`
```csharp
using ErrorOr;
using Neba.Api.Features.Bowlers.Domain;
namespace Neba.Api.Features.Tournaments.Domain;

public sealed partial class Tournament
{
    private readonly List<TournamentFinalist> _finalists = [];
    /// <summary>The finals field.</summary>
    public IReadOnlyCollection<TournamentFinalist> Finalists => _finalists.AsReadOnly();

    private readonly List<Match> _matches = [];
    /// <summary>The finals matches.</summary>
    public IReadOnlyCollection<Match> Matches => _matches.AsReadOnly();

    // Changes nothing. Returns the definition with the kept seeds and forfeit reasons filled in.
    internal ErrorOr<MatchPlayDefinition> CheckMatchPlay(MatchPlayDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (TournamentType.TeamSize > 1)
        {
            return MatchPlayErrors.NotSingles;
        }

        var bowlers = new HashSet<BowlerId>();
        var seeds = new HashSet<int>();
        foreach (var finalist in definition.Finalists)
        {
            var created = TournamentFinalist.Create(finalist.BowlerId, finalist.Seed);
            if (created.IsError)
            {
                return created.Errors;
            }

            if (!bowlers.Add(finalist.BowlerId))
            {
                return MatchPlayErrors.FinalistDuplicated(finalist.BowlerId);
            }

            if (finalist.Seed is { } seed && !seeds.Add(seed))
            {
                return MatchPlayErrors.SeedDuplicated(seed);
            }
        }

        var identities = new HashSet<(MatchBracketSide?, short, short)>();
        foreach (var match in definition.Matches)
        {
            var checkedMatch = CheckMatch(match, bowlers);
            if (checkedMatch.IsError)
            {
                return checkedMatch.Errors;
            }

            if (!identities.Add((match.BracketSide, match.Round, match.MatchNumber)))
            {
                return MatchPlayErrors.MatchDuplicated(match.Round, match.MatchNumber);
            }
        }

        var matches = CarryForfeitReasons(definition.Matches);
        if (matches.IsError)
        {
            return matches.Errors;
        }

        // A seed the sync cannot work out is kept, unless this definition gives it to someone else.
        var kept = _finalists.ToDictionary(f => f.BowlerId, f => f.Seed);
        var finalists = definition.Finalists
            .Select(f => f.Seed is null && kept.GetValueOrDefault(f.BowlerId) is { } old && !seeds.Contains(old)
                ? f with { Seed = old }
                : f)
            .ToList();

        return new MatchPlayDefinition(finalists, matches.Value);
    }

    /// Removes up to maxRows competitor, score and match rows, so one save stays small. 0 when nothing is left.
    internal int RemoveMatchPlayRows(int maxRows)
    {
        var removed = 0;
        foreach (var match in _matches.ToList())
        {
            foreach (var competitor in match.Competitors.ToList())
            {
                var rows = 1 + competitor.Scores.Count;
                if (removed > 0 && removed + rows > maxRows)
                {
                    return removed;
                }

                match.RemoveCompetitor(competitor);
                removed += rows;
            }

            if (removed >= maxRows)
            {
                return removed;
            }

            _matches.Remove(match);
            removed++;
        }

        return removed;
    }

    // Call after the matches are gone, saving after each call until it returns 0. Changed seeds are cleared
    // before PutFinalist sets them, so a swap does not hit the unique index.
    internal int PrepareFinalists(MatchPlayDefinition definition, int limit)
    {
        var seeds = definition.Finalists.ToDictionary(f => f.BowlerId, f => f.Seed);

        var gone = _finalists.Where(f => !seeds.ContainsKey(f.BowlerId)).Take(limit).ToList();
        foreach (var finalist in gone)
        {
            _finalists.Remove(finalist);
        }

        var cleared = _finalists
            .Where(f => seeds.ContainsKey(f.BowlerId) && f.Seed is not null && f.Seed != seeds[f.BowlerId])
            .Take(limit - gone.Count)
            .ToList();
        foreach (var finalist in cleared)
        {
            _ = finalist.SetSeed(null);
        }

        return gone.Count + cleared.Count;
    }

    internal ErrorOr<Success> PutFinalist(TournamentFinalistDefinition definition)
    {
        var existing = _finalists.Find(f => f.BowlerId == definition.BowlerId);
        if (existing is not null)
        {
            var updated = existing.SetSeed(definition.Seed);
            return updated.IsError ? updated.Errors : Result.Success;
        }

        var created = TournamentFinalist.Create(definition.BowlerId, definition.Seed);
        if (created.IsError)
        {
            return created.Errors;
        }

        _finalists.Add(created.Value);
        return Result.Success;
    }

    internal ErrorOr<MatchId> AddMatch(MatchDefinition definition)
    {
        var created = Match.Create(definition.BracketSide, definition.Round, definition.MatchNumber, definition.AdvancingCount);
        if (created.IsError)
        {
            return created.Errors;
        }

        _matches.Add(created.Value);
        return created.Value.Id;
    }

    // Returns the number of rows added.
    internal ErrorOr<int> AddMatchCompetitor(MatchId matchId, MatchCompetitorDefinition definition)
    {
        var match = _matches.Single(m => m.Id == matchId);
        var finalist = _finalists.Single(f => f.BowlerId == definition.BowlerId);

        var created = MatchCompetitor.Create(
            finalist.Id, definition.Won, definition.Forfeited, definition.ForfeitReason, definition.Scores);
        if (created.IsError)
        {
            return created.Errors;
        }

        var added = match.AddCompetitor(created.Value);
        return added.IsError ? added.Errors : 1 + definition.Scores.Count;
    }

    private static ErrorOr<Success> CheckMatch(MatchDefinition match, HashSet<BowlerId> finalists)
    {
        var created = Match.Create(match.BracketSide, match.Round, match.MatchNumber, match.AdvancingCount);
        if (created.IsError)
        {
            return created.Errors;
        }

        if (match.Competitors.Any(c => !finalists.Contains(c.BowlerId)))
        {
            return MatchPlayErrors.CompetitorNotFinalist(match.Round, match.MatchNumber);
        }

        if (match.Competitors.Select(c => c.BowlerId).Distinct().Count() != match.Competitors.Count)
        {
            return MatchPlayErrors.CompetitorDuplicated(match.Round, match.MatchNumber);
        }

        if (match.AdvancingCount > match.Competitors.Count || match.Competitors.Count(c => c.Won) > match.AdvancingCount)
        {
            return MatchPlayErrors.AdvancingInvalid(match.Round, match.MatchNumber);
        }

        foreach (var competitor in match.Competitors)
        {
            var row = MatchCompetitor.Create(
                TournamentFinalistId.New(), competitor.Won, competitor.Forfeited, competitor.ForfeitReason, competitor.Scores);
            if (row.IsError)
            {
                return row.Errors;
            }
        }

        return Result.Success;
    }

    // Carried by bowler, bracket side and round.
    private ErrorOr<IReadOnlyList<MatchDefinition>> CarryForfeitReasons(IReadOnlyList<MatchDefinition> incoming)
    {
        var bowlerIds = _finalists.ToDictionary(f => f.Id, f => f.BowlerId);
        var matches = incoming.ToList();

        foreach (var match in _matches)
        {
            foreach (var old in match.Competitors.Where(c => c.ForfeitReason is not null))
            {
                var bowlerId = bowlerIds[old.TournamentFinalistId];
                var index = matches.FindIndex(m => m.BracketSide == match.BracketSide && m.Round == match.Round
                    && m.Competitors.Any(c => c.BowlerId == bowlerId && c.Forfeited));
                if (index < 0)
                {
                    return MatchPlayErrors.ForfeitReasonDropped(bowlerId, match.Round);
                }

                matches[index] = matches[index] with
                {
                    Competitors = [.. matches[index].Competitors.Select(c => c.BowlerId == bowlerId
                        ? c with { ForfeitReason = c.ForfeitReason ?? old.ForfeitReason }
                        : c)]
                };
            }
        }

        return matches;
    }
}
```
`TournamentErrors.HasHistoricalRecords` description becomes "This tournament has recorded championship, entry, result, or match play history and cannot be deleted."

#### Legacy (`Legacy/Tournaments`)

`LegacyMatchPlayRow.cs`
```csharp
namespace Neba.Api.Legacy.Tournaments;

internal sealed record LegacyMatchPlayHeaderRow(DateTime End, int? SinglesTournamentType, int? FinalsFormat, int? TeamSize);

internal sealed record LegacyMatchPlayRow(int Id, int BowlerId, int Round, int Score, int Games, int HighGame, bool Winner);
```

`LegacyMatchPlayErrors.cs`
```csharp
using ErrorOr;
namespace Neba.Api.Legacy.Tournaments;

internal static class LegacyMatchPlayErrors
{
    public static Error NotLinked => Error.Validation("MatchPlaySync.TournamentNotLinked", "No website tournament is linked to this Software tournament.");

    public static Error BowlersNotLinked(IEnumerable<int> legacyBowlerIds)
        => Error.Validation("MatchPlaySync.BowlersNotLinked", "Some bowlers are not linked to the website.",
            new() { ["LegacyBowlerIds"] = Discord.DiscordFieldFormatter.JoinIds(legacyBowlerIds) });

    public static Error NoRound(LegacyMatchPlayRow row) => ForRow("MatchPlaySync.NoRound", "A row has no round. Pick its round again in the Software.", row);
    public static Error TooManyGames(LegacyMatchPlayRow row) => ForRow("MatchPlaySync.TooManyGames", "A singles row has more than 2 games.", row);
    public static Error ForfeitWon(LegacyMatchPlayRow row) => ForRow("MatchPlaySync.ForfeitWon", "A score of 1 (forfeit) is marked as a win.", row);
    public static Error DuplicateRow(LegacyMatchPlayRow row) => ForRow("MatchPlaySync.DuplicateRow", "A bowler is in a round twice.", row);
    public static Error UnexpectedBowler(LegacyMatchPlayRow row) => ForRow("MatchPlaySync.UnexpectedBowler", "A bowler in this round did not advance to it, or is in the wrong position.", row);

    public static Error UnknownRound(int round) => ForRound("MatchPlaySync.UnknownRound", "A round does not fit this finals.", round);
    public static Error TooManyRows(int round) => ForRound("MatchPlaySync.TooManyRows", "A round has too many rows.", round);
    public static Error IncompleteEarlierRound(int round) => ForRound("MatchPlaySync.IncompleteEarlierRound", "A round is incomplete but a later one has rows.", round);
    public static Error WinnerCount(int round) => ForRound("MatchPlaySync.WinnerCount", "A match or round has the wrong number of winners.", round);
    public static Error LowerScoreWon(int round) => ForRound("MatchPlaySync.LowerScoreWon", "A winner scored less than someone who lost.", round);
    public static Error SecondFinalNotDue => ForRound("MatchPlaySync.SecondFinalNotDue", "A second final is entered, but the winners bracket winner won the first.", 107);

    private static Error ForRow(string code, string description, LegacyMatchPlayRow row)
        => Error.Validation(code, description, new() { ["Round"] = row.Round, ["LegacyBowlerId"] = row.BowlerId });

    private static Error ForRound(string code, string description, int round)
        => Error.Validation(code, description, new() { ["Round"] = round });
}
```

`LegacyMatchPlayBuilder.cs`
```csharp
using ErrorOr;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
namespace Neba.Api.Legacy.Tournaments;

// Definition null and not round robin: still being entered, save nothing.
internal sealed record LegacyMatchPlayBuild(MatchPlayDefinition? Definition, bool IsRoundRobin)
{
    public static LegacyMatchPlayBuild Wait { get; } = new(null, false);
    public static LegacyMatchPlayBuild RoundRobin { get; } = new(null, true);
}

internal static class LegacyMatchPlayBuilder
{
    private const int Masters = 6;
    private const int Eliminator = 1;
    private const int RoundRobinCode = 999;

    private sealed record Played(MatchBracketSide? Side, int Round, int Number, int Advancing, IReadOnlyList<LegacyMatchPlayRow> Rows)
    {
        public int Winner => Rows.Single(r => r.Winner).BowlerId;
        public int Loser => Rows.Single(r => !r.Winner).BowlerId;
    }

    private sealed record Plan(IReadOnlyList<Played> Matches, IReadOnlyDictionary<int, int> Seeds);

    private sealed record Node(int Code, MatchBracketSide Side, int Round, int Matches, int[] Feeders);

    // In an order where every feeder comes first.
    private static readonly Node[] MastersNodes =
    [
        new(101, MatchBracketSide.Winners, 1, 8, []),
        new(-101, MatchBracketSide.Losers, 1, 4, [101]),
        new(102, MatchBracketSide.Winners, 2, 4, [101]),
        new(-102, MatchBracketSide.Losers, 2, 4, [102, -101]),
        new(103, MatchBracketSide.Winners, 3, 2, [102]),
        new(-103, MatchBracketSide.Losers, 3, 2, [-102]),
        new(-104, MatchBracketSide.Losers, 4, 2, [103, -103]),
        new(104, MatchBracketSide.Winners, 4, 1, [103]),
        new(-105, MatchBracketSide.Losers, 5, 1, [-104]),
        new(-106, MatchBracketSide.Losers, 6, 1, [104, -105]),
        new(105, MatchBracketSide.Final, 1, 1, [104, -106]),
        new(107, MatchBracketSide.Losers, 7, 1, [105]),
    ];

    public static ErrorOr<LegacyMatchPlayBuild> Build(
        LegacyMatchPlayHeaderRow header, IReadOnlyList<LegacyMatchPlayRow> rows, IReadOnlyDictionary<int, BowlerId> bowlerIds)
    {
        if (rows.Count == 0)
        {
            return new LegacyMatchPlayBuild(MatchPlayDefinition.Empty, false);
        }

        // 0 comes from an old edit bug in the Software. It is never a round.
        if (rows.FirstOrDefault(r => r.Round == 0) is { } noRound)
        {
            return LegacyMatchPlayErrors.NoRound(noRound);   // "A row has no round. Pick its round again in the Software."
        }

        if (rows.Any(r => r.Round == RoundRobinCode))
        {
            return LegacyMatchPlayBuild.RoundRobin;
        }

        var seen = new HashSet<(int, int)>();
        foreach (var row in rows)
        {
            if (row.Games > 2) return LegacyMatchPlayErrors.TooManyGames(row);
            if (row.Score == 1 && row.Winner) return LegacyMatchPlayErrors.ForfeitWon(row);
            if (!seen.Add((row.BowlerId, row.Round))) return LegacyMatchPlayErrors.DuplicateRow(row);
        }

        var rounds = rows.GroupBy(r => r.Round)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<LegacyMatchPlayRow>)[.. g.OrderBy(r => r.Id)]);

        var plan = header.SinglesTournamentType == Masters ? BuildMasters(rounds)
            : header.FinalsFormat == Eliminator ? BuildEliminator(rounds)
            : BuildBracket(rounds);

        if (plan.IsError)
        {
            return plan.Errors;
        }

        return plan.Value.Matches.Count == 0
            ? LegacyMatchPlayBuild.Wait
            : new LegacyMatchPlayBuild(ToDefinition(plan.Value, bowlerIds), false);
    }

    private static ErrorOr<Plan> BuildBracket(IReadOnlyDictionary<int, IReadOnlyList<LegacyMatchPlayRow>> rounds)
    {
        var field = rounds.Keys.Max();
        if (!BracketLayout.IsSupportedFieldSize(field)) return LegacyMatchPlayErrors.UnknownRound(field);

        var expected = BracketLayout.Rounds(field);
        var unknown = rounds.Keys.Where(code => !expected.Contains(code)).ToList();
        if (unknown.Count > 0)
        {
            return LegacyMatchPlayErrors.UnknownRound(unknown[0]);
        }

        var lowest = rounds.Keys.Min();
        var matches = new List<Played>();
        var seeds = new Dictionary<int, int>();
        var previous = new List<Played>();

        foreach (var round in expected)
        {
            if (!rounds.TryGetValue(round, out var rows))
            {
                if (round > lowest) return LegacyMatchPlayErrors.IncompleteEarlierRound(round);
                break;
            }

            var bowlers = BracketLayout.BowlersInRound(round, field);
            if (rows.Count > bowlers) return LegacyMatchPlayErrors.TooManyRows(round);

            var isShort = rows.Count < bowlers;
            if (isShort && round != lowest) return LegacyMatchPlayErrors.IncompleteEarlierRound(round);

            var opening = round == field;
            var firstFull = !opening && BracketLayout.HasPlayIns(field) && round == BracketLayout.FirstFullRound(field);
            if (isShort && (opening || firstFull)) break;

            List<Played> current = [];
            if (opening)
            {
                var pairs = BracketLayout.OpeningPairs(field);
                for (var i = 0; i < pairs.Count; i++)
                {
                    current.Add(new Played(null, round, i + 1, 1, [rows[2 * i], rows[2 * i + 1]]));
                    seeds[rows[2 * i].BowlerId] = pairs[i].Higher;
                    seeds[rows[2 * i + 1].BowlerId] = pairs[i].Lower;
                }
            }
            else if (firstFull)
            {
                var slots = BracketLayout.SeedOrder(round);
                var playInSeeds = BracketLayout.OpeningPairs(field).Select(p => p.Higher).ToList();
                var playedIn = previous.SelectMany(m => m.Rows).Select(r => r.BowlerId).ToHashSet();

                for (var i = 0; i < rows.Count; i++)
                {
                    var playIn = playInSeeds.IndexOf(slots[i]);
                    if (playIn >= 0 ? rows[i].BowlerId != previous[playIn].Winner : playedIn.Contains(rows[i].BowlerId))
                    {
                        return LegacyMatchPlayErrors.UnexpectedBowler(rows[i]);
                    }

                    if (playIn < 0) seeds[rows[i].BowlerId] = slots[i];
                }

                current = [.. rows.Chunk(2).Select((pair, i) => new Played(null, round, i + 1, 1, pair))];
            }
            else
            {
                var winners = previous.Select(m => m.Winner).ToList();
                if (rows.FirstOrDefault(r => !winners.Contains(r.BowlerId)) is { } stray)
                {
                    return LegacyMatchPlayErrors.UnexpectedBowler(stray);
                }

                // The winners of matches 1 and 2 meet, then 3 and 4.
                for (var i = 0; i + 1 < winners.Count; i += 2)
                {
                    var pair = rows.Where(r => r.BowlerId == winners[i] || r.BowlerId == winners[i + 1]).ToList();
                    if (pair.Count == 2) current.Add(new Played(null, round, i / 2 + 1, 1, pair));
                }
            }

            foreach (var match in current)
            {
                if (CheckHeadToHead(match) is { } error) return error;
            }

            matches.AddRange(current);
            previous = current;
        }

        return new Plan(matches, seeds);
    }

    private static ErrorOr<Plan> BuildEliminator(IReadOnlyDictionary<int, IReadOnlyList<LegacyMatchPlayRow>> rounds)
    {
        var field = rounds.Keys.Max();
        if (!BracketLayout.IsSupportedFieldSize(field)) return LegacyMatchPlayErrors.UnknownRound(field);

        var expected = BracketLayout.Rounds(field);
        var unknown = rounds.Keys.Where(code => !expected.Contains(code)).ToList();
        if (unknown.Count > 0)
        {
            return LegacyMatchPlayErrors.UnknownRound(unknown[0]);
        }

        var lowest = rounds.Keys.Min();
        var matches = new List<Played>();
        HashSet<int>? advanced = null;

        foreach (var round in expected)
        {
            if (!rounds.TryGetValue(round, out var rows))
            {
                if (round > lowest) return LegacyMatchPlayErrors.IncompleteEarlierRound(round);
                break;
            }

            var bowlers = BracketLayout.BowlersInRound(round, field);
            if (rows.Count > bowlers) return LegacyMatchPlayErrors.TooManyRows(round);
            if (rows.Count < bowlers)
            {
                if (round != lowest) return LegacyMatchPlayErrors.IncompleteEarlierRound(round);
                break;
            }

            if (advanced is not null)
            {
                var byesDue = BracketLayout.HasPlayIns(field) && round == BracketLayout.FirstFullRound(field);
                var played = byesDue ? rounds[field].Select(r => r.BowlerId).ToHashSet() : null;
                var present = rows.Select(r => r.BowlerId).ToHashSet();

                var stray = rows.FirstOrDefault(r => !advanced.Contains(r.BowlerId) && (played is null || played.Contains(r.BowlerId)));
                if (stray is not null) return LegacyMatchPlayErrors.UnexpectedBowler(stray);
                if (!advanced.IsSubsetOf(present)) return LegacyMatchPlayErrors.WinnerCount(round);
            }

            if (rows.Count(r => r.Winner) * 2 != rows.Count) return LegacyMatchPlayErrors.WinnerCount(round);
            if (LowerScoreWon(rows)) return LegacyMatchPlayErrors.LowerScoreWon(round);

            matches.Add(new Played(null, round, 1, rows.Count / 2, rows));
            advanced = [.. rows.Where(r => r.Winner).Select(r => r.BowlerId)];
        }

        return new Plan(matches, new Dictionary<int, int>());
    }

    private static ErrorOr<Plan> BuildMasters(IReadOnlyDictionary<int, IReadOnlyList<LegacyMatchPlayRow>> rounds)
    {
        var unknown = rounds.Keys.Where(code => !MastersNodes.Any(n => n.Code == code)).ToList();
        if (unknown.Count > 0)
        {
            return LegacyMatchPlayErrors.UnknownRound(unknown[0]);
        }

        var complete = new Dictionary<int, List<Played>>();

        foreach (var node in MastersNodes)
        {
            if (!rounds.TryGetValue(node.Code, out var rows)) continue;

            if (node.Feeders.FirstOrDefault(f => !complete.ContainsKey(f)) is var missing and not 0)
            {
                return LegacyMatchPlayErrors.IncompleteEarlierRound(missing);
            }

            if (rows.Count > node.Matches * 2) return LegacyMatchPlayErrors.TooManyRows(node.Code);

            // Pairing is by id, so a short round cannot be paired. A later round that needs it fails above.
            if (rows.Count < node.Matches * 2) continue;

            if (node.Code == 107 && complete[105][0].Winner == complete[104][0].Winner)
            {
                return LegacyMatchPlayErrors.SecondFinalNotDue;
            }

            var current = new List<Played>();
            foreach (var (pair, index) in rows.Chunk(2).Select((pair, index) => (pair, index)))
            {
                var number = MastersMatchNumber(node, pair, index, complete);
                if (number is null) return LegacyMatchPlayErrors.UnexpectedBowler(pair[0]);

                var match = new Played(node.Side, node.Round, number.Value, 1, pair);
                if (CheckHeadToHead(match) is { } error) return error;

                current.Add(match);
            }

            complete[node.Code] = [.. current.OrderBy(m => m.Number)];
        }

        return new Plan([.. complete.Values.SelectMany(m => m)], new Dictionary<int, int>());
    }

    // Null when these two cannot meet here.
    private static int? MastersMatchNumber(
        Node node, LegacyMatchPlayRow[] pair, int index, IReadOnlyDictionary<int, List<Played>> complete)
    {
        var ids = pair.Select(r => r.BowlerId).ToHashSet();

        int? FromConsecutive(IReadOnlyList<int> entrants)
        {
            for (var i = 0; i + 1 < entrants.Count; i += 2)
            {
                if (ids.SetEquals([entrants[i], entrants[i + 1]])) return i / 2 + 1;
            }

            return null;
        }

        // Even losers rounds: one dropped winners loser and one losers winner. Which meets which is not assumed.
        int? OneEach(int winnersCode, int losersCode)
        {
            var dropped = complete[winnersCode].Select(m => m.Loser).ToHashSet();
            var stayed = complete[losersCode].Select(m => m.Winner).ToHashSet();
            return ids.Count(dropped.Contains) == 1 && ids.Count(stayed.Contains) == 1 ? index + 1 : null;
        }

        return node.Code switch
        {
            101 => index + 1,
            102 or 103 or 104 => FromConsecutive([.. complete[node.Feeders[0]].Select(m => m.Winner)]),
            -101 => FromConsecutive([.. complete[101].Select(m => m.Loser)]),
            -103 or -105 => FromConsecutive([.. complete[node.Feeders[0]].Select(m => m.Winner)]),
            -102 or -104 or -106 => OneEach(node.Feeders[0], node.Feeders[1]),
            105 => ids.SetEquals([complete[104][0].Winner, complete[-106][0].Winner]) ? 1 : null,
            _ => ids.SetEquals(complete[105][0].Rows.Select(r => r.BowlerId)) ? 1 : null,
        };
    }

    private static Error? CheckHeadToHead(Played match)
        => match.Rows.Count(r => r.Winner) != 1 ? LegacyMatchPlayErrors.WinnerCount(match.Rows[0].Round)
            : LowerScoreWon(match.Rows) ? LegacyMatchPlayErrors.LowerScoreWon(match.Rows[0].Round)
            : null;

    // Ties pass (roll-offs). Forfeits (1) and missing scores (0) are left out.
    private static bool LowerScoreWon(IReadOnlyList<LegacyMatchPlayRow> rows)
    {
        var scored = rows.Where(r => r.Score > 1).ToList();
        var winners = scored.Where(r => r.Winner).ToList();

        return winners.Count > 0 && scored.Any(r => !r.Winner && r.Score > winners.Min(w => w.Score));
    }

    private static MatchPlayDefinition ToDefinition(Plan plan, IReadOnlyDictionary<int, BowlerId> bowlerIds)
    {
        var finalists = plan.Matches.SelectMany(m => m.Rows).Select(r => r.BowlerId).Distinct()
            .Select(id => new TournamentFinalistDefinition(
                bowlerIds[id], plan.Seeds.TryGetValue(id, out var seed) ? seed : null))
            .ToList();

        var matches = plan.Matches
            .Select(m => new MatchDefinition(m.Side, (short)m.Round, (short)m.Number, (short)m.Advancing,
                [.. m.Rows.Select(r => new MatchCompetitorDefinition(
                    bowlerIds[r.BowlerId], r.Winner, r.Score == 1, null, Scores(r, bowlerIds[r.BowlerId])))]))
            .ToList();

        return new MatchPlayDefinition(finalists, matches);
    }

    // 0 is no score and 1 is a forfeit; both rules exist only here.
    private static IReadOnlyList<MatchGameScoreDefinition> Scores(LegacyMatchPlayRow row, BowlerId bowlerId)
        => row.Score <= 1 ? []
            : row.Games == 2 ? [new(1, bowlerId, row.HighGame), new(2, bowlerId, row.Score - row.HighGame)]
            : [new(1, bowlerId, row.Score)];
}
```

`SyncMatchPlay.cs`
```csharp
using System.Data;
using System.Globalization;
using Dapper;
using ErrorOr;
using FluentValidation;
using Hangfire;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Legacy.Tournaments;

internal static class SyncMatchPlayEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapSyncMatchPlay()
        {
            app.MapPost("/tournaments/match-play/sync", (
                SyncMatchPlayRequest request,
                [FromServices] IValidator<SyncMatchPlayRequest> validator,
                [FromServices] IBackgroundJobClient jobs) =>
            {
                var validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.ValidationProblem(validation.ToDictionary());
                }

                jobs.Enqueue<SyncMatchPlaySyncJob>(job => job.SyncAsync(request.TournamentId, false, CancellationToken.None));

                return Results.Accepted();
            });
        }
    }
}

internal sealed record SyncMatchPlayRequest(int TournamentId);

internal sealed class SyncMatchPlayRequestValidator : AbstractValidator<SyncMatchPlayRequest>
{
    public SyncMatchPlayRequestValidator()
    {
        RuleFor(request => request.TournamentId).GreaterThan(0);
    }
}

internal sealed class SyncMatchPlaySyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IKeyedLockProvider locks,
    IFusionCache cache,
    IBackgroundJobClient jobs,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<SyncMatchPlaySyncJob> logger)
{
    private const int FirstYear = 2026;
    private const int SaveBatchSize = 50;
    private static readonly TimeSpan LockWait = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RecheckDelay = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RepeatAlertInterval = TimeSpan.FromHours(6);

    public async Task SyncAsync(int legacyTournamentId, bool isRecheck, CancellationToken ct)
    {
        using var actor = LegacyActor.EnterActorScope();
        using var held = await locks.TryAcquireAsync($"match-play:{Text(legacyTournamentId)}", LockWait, ct)
            ?? throw new InvalidOperationException($"Another match play sync holds tournament {Text(legacyTournamentId)}.");

        var header = await ReadHeaderAsync(legacyTournamentId, ct);
        if (header is null || header.TeamSize is not null || header.SinglesTournamentType is null || header.End.Year < FirstYear)
        {
            logger.LogMatchPlaySyncSkipped(legacyTournamentId);
            return;
        }

        var rows = await ReadRowsAsync(legacyTournamentId, ct);

        if (!await db.Tournaments.AnyAsync(t => t.LegacyId == legacyTournamentId, ct))
        {
            if (rows.Count > 0)
            {
                await FailAsync(legacyTournamentId, isRecheck, LegacyMatchPlayErrors.NotLinked, ct);
            }

            return;
        }

        var legacyBowlerIds = rows.Select(r => r.BowlerId).Distinct().ToList();
        var bowlerIds = await db.Bowlers
            .Where(b => b.LegacyId != null && legacyBowlerIds.Contains(b.LegacyId.Value))
            .ToDictionaryAsync(b => b.LegacyId!.Value, b => b.Id, ct);

        var unlinked = legacyBowlerIds.Where(id => !bowlerIds.ContainsKey(id)).ToList();
        if (unlinked.Count > 0)
        {
            await FailAsync(legacyTournamentId, isRecheck, LegacyMatchPlayErrors.BowlersNotLinked(unlinked), ct);
            return;
        }

        var build = LegacyMatchPlayBuilder.Build(header, rows, bowlerIds);
        if (build.IsError)
        {
            await FailAsync(legacyTournamentId, isRecheck, build.FirstError, ct);
            return;
        }

        if (build.Value.IsRoundRobin)
        {
            await AlertOnceAsync(legacyTournamentId, "round-robin", new DiscordAlert(
                DiscordAlertSeverity.Info,
                "Match play not synced: round robin",
                "The website cannot record a round robin yet. Nothing was changed.",
                new Dictionary<string, string> { ["LegacyTournamentId"] = Text(legacyTournamentId) }), ct);
            return;
        }

        if (build.Value.Definition is not { } definition)
        {
            logger.LogMatchPlayStillBeingEntered(legacyTournamentId);
            return;
        }

        var strategy = db.Database.CreateExecutionStrategy();
        var replaced = await strategy.ExecuteAsync(() => ReplaceAsync(legacyTournamentId, definition, ct));
        if (replaced.IsError)
        {
            await FailAsync(legacyTournamentId, isRecheck, replaced.FirstError, ct);
        }
    }

    // Each attempt starts clean, since the strategy may run it again. Leaving early rolls back.
    private async Task<ErrorOr<Success>> ReplaceAsync(int legacyTournamentId, MatchPlayDefinition definition, CancellationToken ct)
    {
        db.ChangeTracker.Clear();

        var tournament = await db.Tournaments
            .Include(t => t.Finalists)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            .SingleAsync(t => t.LegacyId == legacyTournamentId, ct);

        var checkedDefinition = tournament.CheckMatchPlay(definition);
        if (checkedDefinition.IsError)
        {
            return checkedDefinition.Errors;
        }

        var target = checkedDefinition.Value;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        while (tournament.RemoveMatchPlayRows(SaveBatchSize) > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        while (tournament.PrepareFinalists(target, SaveBatchSize) > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        foreach (var batch in target.Finalists.Chunk(SaveBatchSize))
        {
            foreach (var finalist in batch)
            {
                var put = tournament.PutFinalist(finalist);
                if (put.IsError)
                {
                    return put.Errors;
                }
            }

            await db.SaveChangesAsync(ct);
        }

        var pending = 0;
        foreach (var match in target.Matches)
        {
            var matchId = tournament.AddMatch(match);
            if (matchId.IsError)
            {
                return matchId.Errors;
            }

            pending++;
            foreach (var competitor in match.Competitors)
            {
                var added = tournament.AddMatchCompetitor(matchId.Value, competitor);
                if (added.IsError)
                {
                    return added.Errors;
                }

                pending += added.Value;
                if (pending >= SaveBatchSize - 3)
                {
                    await db.SaveChangesAsync(ct);
                    pending = 0;
                }
            }
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Result.Success;
    }

    // A result being corrected passes through a broken state, so look again before telling staff.
    private async Task FailAsync(int legacyTournamentId, bool isRecheck, Error error, CancellationToken ct)
    {
        logger.LogMatchPlaySyncFailed(legacyTournamentId, error.Code);

        if (!isRecheck)
        {
            jobs.Schedule<SyncMatchPlaySyncJob>(
                job => job.SyncAsync(legacyTournamentId, true, CancellationToken.None), RecheckDelay);
            return;
        }

        var metadata = (error.Metadata ?? [])
            .ToDictionary(m => m.Key, m => Convert.ToString(m.Value, CultureInfo.InvariantCulture) ?? string.Empty);
        metadata["LegacyTournamentId"] = Text(legacyTournamentId);

        await AlertOnceAsync(legacyTournamentId, error.Code, new DiscordAlert(
            DiscordAlertSeverity.Warning,
            "Match play not synced",
            $"{error.Description} Nothing was changed. Fix the match play in the Software; the next save syncs it again.",
            metadata), ct);
    }

    // Sent inside the factory: if sending fails nothing is stored, and the retry tries again.
    private async Task AlertOnceAsync(int legacyTournamentId, string problem, DiscordAlert alert, CancellationToken ct)
        => await cache.GetOrSetAsync<bool>(
            $"legacy:match-play-alert:{Text(legacyTournamentId)}:{problem}",
            async (_, token) =>
            {
                await manualInterventionNotifier.NotifyAsync(alert, token);
                return true;
            },
            new FusionCacheEntryOptions(RepeatAlertInterval),
            token: ct);

    private Task<LegacyMatchPlayHeaderRow?> ReadHeaderAsync(int legacyTournamentId, CancellationToken ct)
    {
        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        return legacyConnection.QuerySingleOrDefaultAsync<LegacyMatchPlayHeaderRow>(new CommandDefinition(
            """
            SELECT t.[End], s.TournamentType AS SinglesTournamentType, s.FinalsFormat, tm.TeamSize
            FROM Tournaments t
            LEFT JOIN Tournaments_SinglesTournament s ON s.Id = t.Id
            LEFT JOIN Tournaments_TeamTournament tm ON tm.Id = t.Id
            WHERE t.Id = @Id
            """,
            new { Id = legacyTournamentId }, cancellationToken: ct));
#pragma warning restore DAP005
    }

    private async Task<List<LegacyMatchPlayRow>> ReadRowsAsync(int legacyTournamentId, CancellationToken ct)
    {
#pragma warning disable DAP005
        var rows = await legacyConnection.QueryAsync<LegacyMatchPlayRow>(new CommandDefinition(
            """
            SELECT s.Id, s.BowlerId, m.Round, m.Score, m.Games, m.HighGame, m.Winner
            FROM Stats s
            INNER JOIN Stats_MatchPlayStats m ON s.Id = m.Id
            WHERE s.TournamentId = @Id
            ORDER BY s.Id
            """,
            new { Id = legacyTournamentId }, cancellationToken: ct));
#pragma warning restore DAP005

        return [.. rows];
    }

    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);
}

internal static partial class SyncMatchPlaySyncJobLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Match play for legacy tournament {LegacyTournamentId} is not synced (team, before 2026, or not found).")]
    public static partial void LogMatchPlaySyncSkipped(this ILogger<SyncMatchPlaySyncJob> logger, int legacyTournamentId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Match play for legacy tournament {LegacyTournamentId} is still being entered; nothing saved.")]
    public static partial void LogMatchPlayStillBeingEntered(this ILogger<SyncMatchPlaySyncJob> logger, int legacyTournamentId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Match play sync for legacy tournament {LegacyTournamentId} failed a check ({ErrorCode}); nothing saved.")]
    public static partial void LogMatchPlaySyncFailed(this ILogger<SyncMatchPlaySyncJob> logger, int legacyTournamentId, string errorCode);
}
```

Registration:
```csharp
// LegacyEndpoints.MapLegacyEndpoints, after MapSyncSquadScores()
app.MapSyncMatchPlay();
// LegacyConfiguration.AddLegacy
builder.Services.AddScoped<IValidator<SyncMatchPlayRequest>, SyncMatchPlayRequestValidator>();
```

#### Delete handler
```csharp
        return await appDbContext.HistoricalTournamentChampions
                .AnyAsync(c => c.TournamentId == tournamentDbId, cancellationToken)
            || await appDbContext.HistoricalTournamentEntries
                .AnyAsync(e => e.TournamentId == tournamentDbId, cancellationToken)
            || await appDbContext.HistoricalTournamentResults
                .AnyAsync(r => r.TournamentId == tournamentDbId, cancellationToken)
            || await appDbContext.HistoricalMatchPlayResults
                .AnyAsync(r => r.TournamentId == tournamentDbId, cancellationToken)
            || await appDbContext.Tournaments
                .AnyAsync(t => t.Id == tournament.Id && t.Finalists.Any(), cancellationToken);
```

#### Factories (`tests/Neba.TestFactory`)

Each `Create` goes through the domain factory and throws on error, as `SquadScoreFactory` does. Each also gets `Bogus(int count, int? seed = null)`.

| Signature | Defaults |
|---|---|
| `TournamentFinalistFactory.Create(BowlerId? bowlerId = null, int? seed = null)` | new bowler id; **seed null**, so two defaults never collide |
| `MatchFactory.Create(MatchBracketSide? bracketSide = null, short? round = null, short? matchNumber = null, short? advancingCount = null, IReadOnlyCollection<MatchCompetitor>? competitors = null)` | null side, 2, 1, 1, none |
| `MatchCompetitorFactory.Create(TournamentFinalistId? finalistId = null, bool? won = null, bool? forfeited = null, string? forfeitReason = null, IReadOnlyCollection<MatchGameScoreDefinition>? scores = null)` | new id, false, false, null, one 200 game |
| `MatchGameScoreFactory.Create(short? gameNumber = null, BowlerId? bowlerId = null, int? score = null, bool baker = false)` | 1, new bowler id (null if `baker`), 200 |
| `MatchPlayDefinitionFactory.Create(finalists?, matches?)`, `.Finalist(bowlerId?, seed?)`, `.Match(side?, round?, matchNumber?, advancingCount?, competitors?)`, `.Competitor(bowlerId?, won?, forfeited?, forfeitReason?, scores?)` | a two-bowler final: 210 wins, 190 loses |
| `LegacyMatchPlayRowFactory.Create(int? id = null, int? bowlerId = null, int? round = null, int? score = null, int? games = null, int? highGame = null, bool? winner = null)` | 1, `BowlerFactory.ValidSoftwareLegacyId`, 2, 200, 1, score, true |
| `LegacyMatchPlayHeaderRowFactory.Create(DateTime? end = null, int? singlesTournamentType = null, int? finalsFormat = null, int? teamSize = null)` | 2026-10-04, 0, 0, null |
| `LegacyMatchPlaySamples.Masters2023()` and `.Masters2024()` | Software ids 29322 to 29383 and 35646 to 35705; games 1, high game = score |
| `HistoricalMatchPlayResultFactory` | see the database layer |

#### Masters fixture rows

`LegacyMatchPlaySamples` holds these. Each line is: first `Stats.Id`, round code, then pairs of `bowler:score`, `W` for the winner. Ids rise by one per bowler, left to right. Games 1 and high game = score throughout. The bowler ids are the Software's.

2023:

```text
29322 101 1236:202W 4725:201 | 4234:151W 4209:135 | 3405:172 2543:199W | 1739:223W 2453:147
29330 101 4138:152 4709:210W | 1441:226W 2894:166 | 4036:194 3621:221W | 3554:234W 1207:157
29338 102 1236:223W 4234:164 | 2543:179 1739:247W | 4709:218 1441:267W | 3621:182 3554:260W
29346 -101 4725:170 4209:180W | 3405:207W 2453:147 | 4138:202W 2894:185 | 4036:210W 1207:197
29354 -102 3621:231W 4209:186 | 4709:247W 3405:164 | 2543:143 4138:180W | 4234:168W 4036:151
29362 103 1236:279W 1739:266 | 1441:191 3554:248W
29366 -103 3621:180 4709:228W | 4138:194W 4234:182
29370 -104 1739:203 4709:264W | 1441:166W 4138:150
29374 104 1236:212W 3554:193
29376 -105 4709:220W 1441:209
29378 -106 3554:213W 4709:213
29380 105 1236:210 3554:258W
29382 107 1236:168 3554:223W
```

2024:

```text
35646 101 1702:258W 3864:186 | 1357:171W 2709:137 | 2578:219W 1309:185 | 339:179W 2955:150
35654 101 1236:188W 2975:188 | 2203:152 498:174W | 4234:181 934:220W | 4252:189W 4435:174
35662 102 1702:240W 1357:184 | 2578:168 339:180W | 1236:146 498:215W | 934:192 4252:212W
35670 -101 3864:181W 2709:158 | 1309:166 2955:187W | 2975:122 2203:195W | 4234:173 4435:214W
35678 -102 934:165 3864:248W | 1236:156W 2955:153 | 2578:180W 2203:151 | 1357:174 4435:235W
35686 103 1702:180 339:204W | 498:191W 4252:189
35690 -103 3864:203W 1236:166 | 2578:140 4435:237W
35694 -104 1702:226W 3864:197 | 4252:171 4435:257W
35698 104 339:132 498:220W
35700 -105 1702:192 4435:221W
35702 -106 339:189W 4435:170
35704 105 498:181W 339:165
```

#### Tests

**`TournamentFinalistTests`, `MatchTests`, `MatchCompetitorTests`, `MatchGameScoreTests`** (unit)
- `Create_ShouldReturnError_WhenSeedIsBelowOne`
- `Create_ShouldReturnError_WhenAnyNumberIsBelowOne`
- `AddCompetitor_ShouldReturnError_WhenFinalistIsAlreadyInMatch`
- `Create_ShouldReturnError_WhenForfeitAlsoWon`
- `Create_ShouldReturnError_WhenReasonGivenWithoutForfeit`
- `Create_ShouldReturnError_WhenReasonIsTooLong`
- `Create_ShouldReturnError_WhenGameNumberRepeats`
- `Create_ShouldReturnError_WhenScoreIsOutOfRange`

**`BracketLayoutTests`** (unit)
- `SeedOrder_ShouldReturnStandardOrder_ForSize`
- `OpeningPairs_ShouldSkipByes_ForFieldSize`
- `Rounds_ShouldFollowPlayInsWithFullRounds`
- `BowlersInRound_ShouldCountOnlyPlayIns_ForOpeningRound`
- `ByeCount_ShouldMatchSoftwareRules`

**`TournamentMatchPlayTests`** (unit)
- `CheckMatchPlay_ShouldReturnError_WhenTournamentIsTeam`
- `CheckMatchPlay_ShouldReturnError_WhenFinalistOrSeedOrMatchRepeats`
- `CheckMatchPlay_ShouldReturnError_WhenCompetitorIsNotAFinalist`
- `CheckMatchPlay_ShouldReturnError_WhenWinnersExceedAdvancing`
- `CheckMatchPlay_ShouldCarryForfeitReason_WhenForfeitRemains`
- `CheckMatchPlay_ShouldReturnError_WhenForfeitReasonWouldBeDropped`
- `CheckMatchPlay_ShouldKeepExistingSeed_WhenDefinitionHasNone`
- `CheckMatchPlay_ShouldChangeNothing_WhenItFails`
- `PrepareFinalists_ShouldClearChangedSeedsAndKeepIds`
- `PrepareFinalists_ShouldStayWithinLimit_WhenFieldIsRemoved`
- `RemoveMatchPlayRows_ShouldStayWithinLimit_ForLargeEliminatorRound`

**`LegacyMatchPlayBuilderTests`** (unit)
- `Build_ShouldSeedFromOpeningOrder_ForBracket`
- `Build_ShouldPlaceByesAndPlayInWinners_ForFieldSize` (6, 12, 24, 40, 56)
- `Build_ShouldPairFromWinners_WhenLaterRoundWasPastedLate`
- `Build_ShouldWait_WhenOpeningRoundIsShort`
- `Build_ShouldSaveOnlyPlayIns_WhenFirstFullRoundIsShort`
- `Build_ShouldSaveCompleteMatches_WhenLatestRoundIsShort`
- `Build_ShouldFail_WhenEarlierRoundIsIncomplete`
- `Build_ShouldFail_WhenEnteredWinnersThenLosers`
- `Build_ShouldFail_WhenLowerScoreWon`
- `Build_ShouldFail_WhenRoundCodeIsUnknown`
- `Build_ShouldAllowTiedScore`
- `Build_ShouldHalveEachRound_ForEliminator`
- `Build_ShouldIgnoreRowOrder_ForEliminator`
- `Build_ShouldOmitShortRound_ForEliminator`
- `Build_ShouldMarkForfeitWithoutScore_WhenScoreIsOne`
- `Build_ShouldRecordNoScore_WhenScoreIsZero`
- `Build_ShouldSplitTwoGames`
- `Build_ShouldBuild31Matches_ForMasters2023`
- `Build_ShouldBuild30Matches_ForMasters2024`
- `Build_ShouldStoreSecondFinalAsLosersRoundSeven`
- `Build_ShouldFail_WhenSecondFinalIsNotDue`
- `Build_ShouldOmitShortRound_ForMasters`
- `Build_ShouldReturnRoundRobin_ForCode999`
- `Build_ShouldFail_WhenARowHasRoundZero`
- `Build_ShouldAcceptRowsWithNoScores` (results only: score, games and high game all 0)

**`SyncMatchPlaySyncJobTests`** (integration, `LegacySqlServerFixture`, five tables created by the class; strict mocks for lock, job client and notifier)
- `SyncAsync_ShouldSaveFinalistsAndMatches`
- `SyncAsync_ShouldReloadFinalSideAsFinal_NotNull` (its value is 0)
- `SyncAsync_ShouldGiveSameResultAndKeepFinalistIds_WhenRunTwice`
- `SyncAsync_ShouldSwapSeeds`
- `SyncAsync_ShouldSave64FieldInBatches`
- `SyncAsync_ShouldRollBack_WhenASaveFails`
- `SyncAsync_ShouldClear_WhenSoftwareHasNoRows`
- `SyncAsync_ShouldSkip_WhenTeamOrBefore2026`
- `SyncAsync_ShouldScheduleRecheck_WhenCheckFailsFirstTime`
- `SyncAsync_ShouldAlertOnce_WhenRecheckFails`
- `SyncAsync_ShouldAlert_WhenBowlerOrTournamentNotLinked`
- `SyncAsync_ShouldKeepData_WhenForfeitReasonWouldBeDropped`
- `SyncAsync_ShouldThrow_WhenLockIsHeld`

**Endpoint, validator, delete**
- `SyncMatchPlay_ShouldReturnAccepted_AndEnqueueJob`
- `SyncMatchPlay_ShouldReturnBadRequest_WhenTournamentIdIsNotPositive`
- `Validate_ShouldFail_WhenTournamentIdIsNotPositive`
- `HandleAsync_ShouldReturnConflict_WhenTournamentHasFinalists`
- `HandleAsync_ShouldReturnConflict_WhenTournamentHasHistoricalMatchPlay`

### Not checked

- No build, tests or migration have been run.
- The two Masters fixture tests are the real check of the Masters rules. The score rule could also fail on old data.
- Live column types in the Software, including whether `Score` can be null. The website's placement reader allows a null; if it can happen, make the row's `Score` an `int?` and treat null as 0.
- The LINQPad entity names, and whether Roll-Call names match the Software's `Bowler.GetName`.

## Phase 2: UI

No UI. #320 shows the cut sheet and bracket.

## Prompt for the Software (nebamgmt-v3)


> **Goal.** The website now keeps singles match play. Tell it whenever match play is added, edited or deleted. Send only a tournament id; the website reads the rows itself. No screen, menu or database change.
>
> **Release order.** The website deploys first. Confirm the route is live before releasing this.
>
> **Route.** `POST /legacy/tournaments/match-play/sync`, body `{"tournamentId": <int>}`, with the same base URL and `X-Api-Key` settings as the other syncs. It answers 202; the work runs later.
>
> **Adapter.** In `Common/NEBA.Common/Adapters/WebsiteSyncAdapter.cs`, add `public static void NotifyMatchPlaySynced(int tournamentId)`. Model it on the private `NotifyBowlerMembership`: read `WebsiteSyncUrl` and `WebsiteSyncApiKey`, return if either is blank, call `Send`, and wrap everything in try/catch with `Trace.TraceError`, so a saved change never looks failed. No awaitable version and no Jobs menu item.
>
> **Call sites** (all in `Tournaments/NEBA.Tournaments.UI.Presenters/Stats`). Send it whether or not the tournament is completed.
> 1. `MatchPlayStatsPresenter.cs`, `MatchPlay.AddAsync`: set a `saveAttempted` flag just before the save task starts, and call in a `finally` when it is set. Rows are saved one at a time, so this covers full success, some rejected rows, and an exception partway. No call when there are no new rows.
> 2. `MatchPlayStatsPresenter.cs`, `MatchPlay.Delete`: call in the branch where the delete succeeded, with `_view.TournamentId`.
> 3. `UpdateMatchPlayStatsPresenter.cs`, `UpdateMatchPlay.Execute`: call in the success branch, with `mapped.TournamentId`.
>
> Keep the existing `NotifyTournamentStatsUpdated` calls and their `Completed` checks. The new call is separate and has no such check.
>
> **Paths that need no call.** Clipboard paste (it saves through `AddAsync`), grid sorting, and qualifying or results stats. The 2026 backfill is sent from the website side.
>
> **Check, do not assume.**
> - Whether anything else writes `Stats_MatchPlayStats` or deletes match play rows (tournament delete, completion, `TournamentRepository`, bowler mappers). Report what you find.
> - `Scripts/Merge Bowler.sql` moves bowler ids without telling the website. Note it in your summary; do not change it.
> - `MatchPlayStatsForm.EditToolStripMenuItem_Click` opens the edit form without the tournament type, so it loads standard round names. Editing a Masters or round robin row may save the wrong round code. Confirm it, and ask before fixing.
>
> **Tests.** The adapter is static and sends nothing without a configured URL, so add no test that needs a call to be observed. Run the existing tests. By hand, with a test URL, check add, a partly failed add, edit and delete on an open tournament and an edit on a completed one, then read `C:\neba\website-sync.log`.
>
> This repository is public: put no login, key or server name in code, commits or the PR.

## Commit plan

In this order. Each commit builds and passes its own tests, and holds the tests for its code. Each message ends with the attribution line the session gives.

| # | Commit | Files | Why |
|---|---|---|---|
| 1 | Add the match play plan | `docs/plans/match-play.md` | The reference for the rest |
| 2 | Add match play types | `TournamentFinalistId`, `MatchId`, `MatchBracketSide`, `TournamentFinalist`, `Match`, `MatchCompetitor`, `MatchGameScore`, `MatchPlayDefinition.cs` (the child factories take its score record), `MatchPlayErrors`, their factories and tests | Field rules before anything uses them |
| 3 | Add the bracket layout | `BracketLayout.cs`, `BracketLayoutTests` | Pure rules, reused by the sync and later by #320 |
| 4 | Add the match play tables | `Tournament` (partial), `Tournament.MatchPlay.cs` with only the two collections, configurations, `HistoricalMatchPlayResult`, `AppDbContext`, `AddMatchPlay` migration, auditing list and snapshot, historical factory, persistence test `SaveMatchPlay_ShouldRoundTripFinalistsMatchesAndScores` | The collections and their mapping land together, or EF maps them by convention |
| 5 | Add match play rules to Tournament | the methods in `Tournament.MatchPlay.cs`, `TournamentErrors`, definition factory, `TournamentMatchPlayTests` | All-or-nothing checks in one place |
| 6 | Keep tournaments with match play from being deleted | `DeleteTournamentCommandHandler` and tests | A cascade would remove match play without a word |
| 7 | Build matches from the Software's rows | `LegacyMatchPlayRow.cs`, `LegacyMatchPlayBuilder.cs`, `LegacyMatchPlayErrors.cs`, row factories, Masters samples, builder tests | Pairing is the riskiest logic, so it gets its own review |
| 8 | Sync match play from the Software | `SyncMatchPlay.cs`, `LegacyEndpoints`, `LegacyConfiguration`, job and endpoint tests (each test class creates its own Software tables; `LegacySqlServerFixture` holds none) | The route the Software and the script call |
| 9 | Add the match play port script | `data-migration/v1.6.0- Match Play Port.linq` | Needs the tables and the route |
| 10 | Document match play | `docs/ubiquitous-language.md`, the two handover rules in `CLAUDE.md` | New terms and standing rules |
| 11 | Write down how the Software runs finals | `docs/design/tournament-portal/README.md` | #315 asks for it. Read `nebamgmt-v3` (`Cuts/MatchPlaySeeding.cs`, the finalist calculators): finalists, at large, side cuts, seeding, byes, lanes, forfeits, roll-offs |
| 12 | Add match play go-live steps | `docs/go-live/v1.6.0.md` | Deploy the website, then the Software, then run the script with `Commit` and `RequestSync` |
| 13 | Run `dotnet format` | Whatever it changes; tick the box with no commit if nothing changes | CI fails an unformatted pull request |
