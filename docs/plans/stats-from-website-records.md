# Work out stats from the website's own records

Issue #387, release branch `release/v1.6.0`. Season stats and the Series Placement Round read the website's records wherever the website holds them, and read the management software (the Software, `nebamgmt-v3`) only for what it alone holds. Every later data move checks the list of stat sources.

## Implementing this plan

**Read, in this order:** this section, "Decisions locked in during scoping", "Sources today and after this ticket", "Commit plan", then only the sections the current commit needs (table below). Do not read the whole file: it is about 1,200 lines, most of it code drafts.

**When two parts disagree:** the decisions win, then the notes under the code drafts, then the code drafts, then issue #387. Where the repo and the plan disagree on a name, the repo wins; fix the plan.

**State of the drafts**

- None of the code was compiled or run.
- Checked against the repo by search: the domain members used (`Tournament`, `Match`, `MatchCompetitor`, `SquadScore`, `Gender.Female`), `PlacementPlay`, `MatchPlayFinish`, `IKeyedLockProvider`, `IDomainEventPublisher`, `IManualInterventionNotifier`, `DiscordFieldFormatter.JoinLines`, `CacheDescriptors.Stats.SeasonTag`, and that `IDomainEventJob<T>` handlers register by scanning. `Match.Round` is a `short`.
- `AlertAsync` in `SeasonStatsRegenerator` is not written out. Build it from the alerts `GenerateSeasonStatsJob` sends today.
- The end of `RegenerateAsync` is a comment: move the save, cache, event and alert code from the job.
- "Not yet checked" under Phase 1 lists what is assumed about data.

**For each commit**

1. Read the commit's entry and the sections the table names.
2. Make the changes in this session.
3. Run `dotnet build`, then only the tests for that area, from the repo root. Integration tests need Docker. Show failures, not whole logs.
4. Fix failures. If the code had to differ from the plan, update the plan.
5. Stage files by name, commit with the entry's bold text as the subject and the attribution lines the session gives, then tick the box.

Tests to run (a filter that matches no tests in a project exits with code 8; read each project's summary line):

| Commits | Command |
|---|---|
| 2 | `dotnet test --filter-trait "Component=Legacy" --filter-trait "Component=Stats"` |
| 3, 4, 5 | the same, plus `dotnet test --filter-trait "Component=Architecture"` |
| 6 | `dotnet test --filter-trait "Component=Series" --filter-trait "Component=Legacy" --filter-trait "Component=Architecture"` |
| 7 | `dotnet test --filter-trait "Component=Legacy" --filter-trait "Component=Architecture"` |
| 9 | `dotnet test --filter-trait "Component=Stats" --filter-trait "Component=Architecture"` |
| 12 | the full suite, once |

New tests use `[Component("Stats")]` or `[Component("Series")]` to match the code they cover; tests under `Legacy/` use `[Component("Legacy")]`.

**Do not**

- Spawn subagents. Agents helped draft plans; they do not build this one.
- Turn any flag on, or set a `Truth` to anything but what production reads today.
- Change the calculator's arithmetic. Only types change.
- Delete the side cut rules, or any Software read.
- Add a UI, a permission, a migration or a response contract.
- Work out seasons before 2026, or let missing website data count as zero.
- Commit bowler names, forfeits or script output.
- Add a `vX.Y.Z- ` prefix to the comparison script.

**Before specific commits**

- Commit 2: run the `Legacy` and `Stats` tests first and see them pass. With all flags off, the expected values in `GenerateSeasonStatsJobTests` and the calculator tests must not change.
- Commit 2: there is no builder yet. The job builds `SeasonStatsInput` itself from `ISoftwareStatsSource`, website results and memberships, keeping today's rule that only linked tournaments and linked bowlers give results. Commit 3 moves that into `SeasonStatsBuilder`.
- Commit 8: the script cannot run until the route is deployed. Check it by reading it against the response record from commit 7.
- Commit 11: the `"switch": []` run goes at the top of the go-live file; the source comparisons after the match play section, since they need the ported match play.

**Commit to section map**

| Commit | Sections |
|---|---|
| 1 | none |
| 2 | "Domain and calculation"; `LegacyStatsSource.cs` under "Legacy"; the `ISoftwareStatsSource` line under "Source choice"; "Factories, tests, release" |
| 3 | `StatsSources.cs`; `SeasonStatsBuilder.cs`; `StatsFeatureConfiguration.cs`; "Source choice" (the flag list only) |
| 4 | `SeasonStatsRegenerator.cs`; `GenerateSeasonStatsJob.cs` |
| 5 | "Match play changes"; "New scores for a finished tournament" |
| 6 | "Series Placement Round", including "Source choice" |
| 7 | "Verifying a switch"; `CompareSeasonStats.cs`; `SeasonStatsComparison.cs` |
| 8 | `Compare Season Stats.linq` |
| 9 | "Data move check": the document and the test; "Sources today and after this ticket" |
| 10 | "Skills and `CLAUDE.md`" |
| 11 | "Verifying a switch"; "Factories, tests, release" |
| 12 | none |

In commit 9, the second test fact reads the script added in commit 8.

**Mockups:** none; there is no UI.

**Progress:** the checkboxes under "Commit plan". Start at the first unticked box.

## Decisions locked in during scoping

Dated 2026-12-28 and made by the product owner unless marked "default".

- **Match play switches per tournament.** Website records for singles; the Software only for team and round robin tournaments. *Supersedes* #387's rule that a figure moves only when the website holds all its data.
- **Side cuts are dropped from 2026.** Advancing by side cut no longer changes award points, once the comparison shows no 2026 Software row has a side cut.
- **Correctness bar.** A figure switches only after the 2026 season is worked out both ways for every bowler and figure, with each difference explained. The comparison writes no stats. Missing website data alerts staff and stops the run; it never counts as zero.
- **2019 to 2025 are not worked out again.** A request to do so is refused with an alert.
- **Data moves check stat sources.** A list of each figure and its source, a step in the planning skills, and a test that fails when stats code reads a Software table that is not on the list.
- **Partial data stops a run** (2026-12-29). While the Software still holds its rows, a switched source stops and alerts when the website has fewer qualifying or singles match play games than the Software for any bowler and tournament, or the Placement Round is short of what the Software shows. A wrong hand edit in the Software blocks the season until someone fixes it.
- (default) A forfeit (a Software score of 1) is no game, as the website stores it. It never counts as a missing game. Once `_MatchPlay` is on, the bowler's match play games and pinfall drop by that row: record it in #387 as an explained difference.
- (default) One tournament list. A website reader covers the listed tournaments that the website holds; a listed tournament with no website record keeps its Software rows; a tournament that is not listed counts nowhere.
- (default) While `_Bowlers` is off, a website bowler with no Software id is left out, as today. Once on, they count.
- (default) Baker tournaments keep their Software qualifying rows: five bowlers share each game, so the website has no score for each bowler.
- (default) With `_Qualifying` on, new scores for a finished tournament work the season out again, as new match play does with `_MatchPlay`. Any other rerun is by hand (see "Verifying a switch").
- No UI and no new permission.
- (default) The comparison is a read-only route under `/legacy`, behind the existing key, run by hand with a LINQPad script.
- **One flag for each source** (2026-12-29), so each switch is proven and reversed on its own: `StatsFromWebsite_Tournaments`, `_Bowlers`, `_Qualifying`, `_MatchPlay`, `_NoSideCuts`, `_PlacementPlay`. All off until compared. *Supersedes* the single `StatsFromWebsite` flag.
- **No flags** (2026-12-30). *Supersedes* every flag and switch in this plan: the website is the source wherever it holds the data, and the code for the other choice is removed. `docs/architecture/stats-sources.md` says what runs now.
- (default) *Supersedes* keeping the old calculator beside the new one: there is one calculator. The comparison checks it against the stored rows, which the old code wrote.
- (default) Credits and Cup earnings stay with the Software. The comparison lists each bowler's 2026 Software Cup results beside their website Series payouts; if they are the same money, a follow-up stops reading Cup results. No page or response sends Cup earnings today.
- (default) Differences are recorded in #387 by bowler ID, never by name, age or birth date (public repository).
- **The comparison script has no version prefix** (2026-12-29). In `data-migration/`, a `vX.Y.Z- ` prefix marks a script to run as part of that release. This one is run again after it.
- **The script lists each figure and where it comes from** (2026-12-29), as a smart enum `StatFigure`.

## Sources today and after this ticket

| Figure | Today | After | Why it stays |
|---|---|---|---|
| Membership, rookie | Website | Website | |
| Age, gender | Software `Bowlers` | Website `Bowler` | |
| Season's tournaments, dates, type, stats eligible | Software `Tournaments`, `Tournaments_SinglesTournament` | Website `Tournament` | |
| Place, prize money, points | Website | Website | |
| Qualifying pins, games, high game, high block, entries, field average | Software `Stats_QualifyingStats` | Website `SquadScore` | |
| Match play, finals: singles | Software `Stats_MatchPlayStats` | Website `Match` | |
| Match play, finals: team, round robin | Software | Software | Website does not record them |
| Placement Round: how far, qualifying block | Software (website blocks when present) | Website | |
| Side cut | Software `Stats_ResultsStats` | Not read | Dropped from 2026 |
| Cup earnings | Software `CupResults`, `Cups` | Software | Not yet shown to be the same as Series payouts |
| Credits | Software `Credits`, `Credits_BowlerCredit` | Software | Website holds no credits |

## Phase 1: API

Confirmed code draft. Nothing here was compiled or run. No migration. Paths under `src/Neba.Api/` unless they say otherwise.

### Verifying a switch

The route writes nothing. The product owner runs `data-migration/Compare Season Stats.linq` against production, which calls `POST /legacy/tournaments/stats/compare` with the legacy API key.

```json
{ "seasonYear": 2026, "switch": ["Qualifying"] }
```

It works out the season three ways and reports two sets of differences:

| Set | Compares | Proves |
|---|---|---|
| `storedDifferences` | stored rows against the live flags | the new calculator matches what the old code saved |
| `switchDifferences` | the live flags against the live flags plus `switch` | what switching those sources would change, and nothing else |

`identical` is true only when both sets are empty and there is no stop. Placement Round differences and problems count too, when `PlacementPlay` is on or in `switch`. Bowlers the Software has and the website does not are left out of both sets and listed in `unmappedSoftwareBowlerIds`.

Order for one source:

1. Before the deploy, export the 2026 rows of the season stats table and keep the file outside the repository.
2. First thing after the deploy, run with `"switch": []`. Until it is done, do not finish a tournament or save stats in the Software. `storedAsOf` must be earlier than the deploy, so the stored rows still come from the old code. `storedDifferences` must be empty. A difference means a wrong refactor, or data changed since the rows were saved; tell which before going on. If `storedAsOf` is later than the deploy, a run has replaced the rows: compare them with the export by hand.
3. Run with `"switch": ["Qualifying"]` (one source).
4. Explain every difference and stop: fix the data or the code, or record it in #387 as a fix. Run again.
5. When all sources are explained, run once with all of them, since they interact (field average, age on a tournament's date).
6. Set the flag in `appsettings.json` and `Truth` on the script's `StatFigure` in one commit, then deploy.
7. Work the season out again, then run with `"switch": []`. Both sets must be empty, with no stops. The Placement Round list may hold only differences already recorded in #387, since it always reads the Software against the website.

**To work a season out again,** set `RegenerateTournamentId` in the script to the Software id of any finished tournament in that season and run it. It calls `POST /legacy/tournaments/stats/update`.

To go back, turn the flag off, deploy and work the season out again. The Software still holds its rows.

The comparison proves only the data present when it runs. Afterwards, the stops catch data that is missing, not data that is wrong. A later port runs the same steps with its own source.

### Domain and calculation

#### `Features/Stats/Calculation/StatsSources.cs` (new)

```csharp
[Flags]
internal enum StatsSources
{
    None = 0,
    Tournaments = 1,
    Bowlers = 2,
    Qualifying = 4,
    MatchPlay = 8,
    NoSideCuts = 16,
    PlacementPlay = 32,
}

internal static class StatsSourceFlags
{
    public static async Task<StatsSources> ReadStatsSourcesAsync(this IFeatureManager features)
    {
        var sources = StatsSources.None;
        foreach (var source in Enum.GetValues<StatsSources>().Where(s => s != StatsSources.None))
        {
            if (await features.IsEnabledAsync($"StatsFromWebsite_{source}"))
            {
                sources |= source;
            }
        }

        return sources;
    }
}
```

#### `Features/Stats/Calculation/SeasonStatsInput.cs` (new)

```csharp
internal sealed record SeasonTournament(
    TournamentId Id, DateOnly StartDate, DateOnly EndDate, bool StatsEligible, TournamentType? Type);
internal sealed record QualifyingRow(BowlerId BowlerId, TournamentId TournamentId, int Score, int Games, int HighGame);
internal sealed record MatchPlayRow(
    BowlerId BowlerId, TournamentId TournamentId, int Score, int Games, int HighGame, bool Winner);
internal sealed record ResultRow(
    BowlerId BowlerId, TournamentId TournamentId, int Place, decimal PrizeMoney, int Points, int? SideCut);
internal sealed record BowlerFacts(BowlerId BowlerId, bool IsWoman, DateOnly? DateOfBirth);
internal sealed record MembershipRow(BowlerId BowlerId, MembershipType Type, DateOnly EndDate);
internal sealed record CreditRow(BowlerId BowlerId, decimal Amount);
internal sealed record CupResultRow(BowlerId BowlerId, decimal Payout, DateOnly CupEnd);

internal sealed record SeasonStatsInput(
    IReadOnlyCollection<SeasonTournament> Tournaments,
    IReadOnlyCollection<QualifyingRow> Qualifying,
    IReadOnlyCollection<MatchPlayRow> MatchPlay,
    IReadOnlyCollection<ResultRow> Results,
    IReadOnlyCollection<BowlerFacts> Bowlers,
    IReadOnlyCollection<MembershipRow> Memberships,
    IReadOnlyCollection<CreditRow> Credits,
    IReadOnlyCollection<CupResultRow> CupResults);
```

#### `Features/Stats/Calculation/BowlerSeasonStatsCalculator.cs` (moved from `Legacy/Tournaments/Stats/LegacySeasonStatsCalculator.cs`)

`git mv`, then change only types. The arithmetic stays.

| Today | New |
|---|---|
| `int` bowler and tournament ids | `BowlerId`, `TournamentId` |
| `LegacySeasonStatsInput` and `Legacy*Row` | the records above |
| `SinglesTournamentType == SeniorType` and the other type codes | `Type == TournamentType.Senior`, `NonChampions`, `Women`, `TournamentOfChampions`, `Youth`, `SeniorAndWomen` |
| `t.Start.Date == t.End.Date`, `DateOnly.FromDateTime(t.End)` | `t.StartDate == t.EndDate`, `t.EndDate` |
| `YearlyStatEligible` | `StatsEligible` |
| `bowler?.Gender == 1` | `bowler?.IsWoman == true` |
| `excludedTournamentId` as `int?` from `GetValueOrDefault` | `TryGetValue`, so no entry stays `null`, not `default(TournamentId)` |
| `LegacyBowlerSeasonStatsResult` | `SeasonStatsResult`, `BowlerId BowlerId` |

`Features/Stats/GetSeasonStats/SeasonStatsCalculator.cs` is a different class; leave it alone.

**Delete in commit 2:** `LegacySeasonStatsCalculator.cs`, `LegacyBowlerResultRow.cs`, `LegacyBowlerSeasonStatsResult.cs` and `MembershipRow.cs` in `Legacy/Tournaments/Stats/`. The last would hide the new `MembershipRow`. The other `Legacy*Row` files stay: `LegacyStatsSource` reads into them.

`SeasonStatsResult` is a record with the same fields as `LegacyBowlerSeasonStatsResult`.

The side cut rules stay until `StatsFromWebsite_NoSideCuts` is removed: the source sends `SideCut = null` instead.

#### `Features/Stats/Calculation/SoftwareStats.cs` (new)

```csharp
internal interface ISoftwareStatsSource
{
    /// <summary>Everything stats can still read from the Software, keyed by website ids.</summary>
    Task<SoftwareStats> ReadAsync(Season season, IReadOnlyCollection<BowlerId> resultBowlers, CancellationToken ct);
}

internal sealed record SoftwareMatchPlayRow(MatchPlayRow Row, bool IsRoundRobin);

internal sealed record SoftwareStats(
    IReadOnlyCollection<SeasonTournament> Tournaments,
    IReadOnlyCollection<QualifyingRow> Qualifying,
    IReadOnlyCollection<SoftwareMatchPlayRow> MatchPlay,
    IReadOnlyDictionary<(BowlerId, TournamentId), int?> SideCuts,
    IReadOnlyCollection<BowlerFacts> Bowlers,
    IReadOnlyCollection<CreditRow> Credits,
    IReadOnlyCollection<CupResultRow> CupResults,
    IReadOnlyDictionary<BowlerId, int> UnmappedBowlers,
    IReadOnlySet<BowlerId> LinkedBowlers,
    int SideCutRows);
```

`LinkedBowlers` is every website bowler with a Software id. `SideCutRows` counts the season's Software rows with a side cut, before duplicates are dropped from `SideCuts`.

A Software bowler or tournament with no website record gets a placeholder `BowlerId.New()` or `TournamentId.New()`, one for each Software id. Its rows still count toward field averages, as they do today. `UnmappedBowlers` names the placeholders so they are never saved.

### Handlers and jobs

#### `Features/Stats/Calculation/SeasonStatsBuilder.cs` (new)

Reads only. The job and the comparison both use it.

```csharp
internal sealed record SeasonStatsBuild(
    IReadOnlyCollection<SeasonStatsResult> Results,
    IReadOnlyList<string> Stops,
    IReadOnlyDictionary<BowlerId, int> UnmappedBowlers,
    int SideCutRows);

internal sealed class SeasonStatsBuilder(AppDbContext db, ISoftwareStatsSource software)
{
    public async Task<SeasonStatsBuild> BuildAsync(Season season, StatsSources website, CancellationToken ct)
    {
        var tournaments = await db.Tournaments.AsNoTracking()
            .Include(t => t.Results)
            .Include(t => t.Squads)
            .Include(t => t.Finalists)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            .Where(t => t.SeasonId == season.Id)
            .ToListAsync(ct);

        var resultBowlers = tournaments.SelectMany(t => t.Results).Select(r => r.BowlerId).Distinct().ToList();
        var old = await software.ReadAsync(season, resultBowlers, ct);
        var stops = new List<string>();

        // Today a website bowler with no Software id is left out of stats.
        bool Counts(BowlerId id) => website.HasFlag(StatsSources.Bowlers) || old.LinkedBowlers.Contains(id);

        var seasonTournaments = website.HasFlag(StatsSources.Tournaments)
            ? [.. tournaments.Select(t => new SeasonTournament(t.Id, t.StartDate, t.EndDate, t.StatsEligible, t.TournamentType))]
            : old.Tournaments;

        // Website readers cover the listed tournaments the website holds; the rest keep their Software rows.
        var listed = seasonTournaments.Select(t => t.Id).ToHashSet();
        var covered = tournaments.Where(t => listed.Contains(t.Id)).ToList();

        // Today only linked tournaments give results. With website tournaments, all of them do.
        var results = tournaments
            .Where(t => website.HasFlag(StatsSources.Tournaments) || t.LegacyId is not null)
            .SelectMany(t => t.Results, (t, r) => new ResultRow(
                r.BowlerId, t.Id, r.Place, r.PrizeMoney, r.Points,
                website.HasFlag(StatsSources.NoSideCuts) ? null : old.SideCuts.GetValueOrDefault((r.BowlerId, t.Id))))
            .Where(r => Counts(r.BowlerId))
            .ToList();

        var qualifying = website.HasFlag(StatsSources.Qualifying)
            ? await QualifyingAsync(covered, listed, old.Qualifying, Counts, stops, ct)
            : old.Qualifying;

        var matchPlay = website.HasFlag(StatsSources.MatchPlay)
            ? MatchPlay(covered, listed, old.MatchPlay, Counts, stops)
            : [.. old.MatchPlay.Select(m => m.Row)];

        var participants = qualifying.Select(q => q.BowlerId)
            .Concat(matchPlay.Select(m => m.BowlerId))
            .Concat(results.Select(r => r.BowlerId))
            .ToHashSet();
        var bowlers = website.HasFlag(StatsSources.Bowlers)
            ? await ReadBowlersAsync(participants, ct)
            : old.Bowlers;
        var memberships = await ReadMembershipsAsync(participants, ct);

        var computed = BowlerSeasonStatsCalculator.Compute(season.EndDate, new SeasonStatsInput(
            seasonTournaments, qualifying, matchPlay, results, bowlers, memberships, old.Credits, old.CupResults));

        return new SeasonStatsBuild(computed, stops, old.UnmappedBowlers, old.SideCutRows);
    }

    private async Task<List<QualifyingRow>> QualifyingAsync(
        List<Tournament> covered, HashSet<TournamentId> listed, IReadOnlyCollection<QualifyingRow> old,
        Func<BowlerId, bool> counts, List<string> stops, CancellationToken ct)
    {
        // Baker: five bowlers share a game, so there is no score for each bowler.
        var scored = covered.Where(t => t.TournamentType != TournamentType.Baker).ToList();
        var scoredIds = scored.Select(t => t.Id).ToHashSet();
        var read = (await ReadQualifyingAsync(scored, ct)).Where(q => counts(q.BowlerId)).ToList();

        stops.AddRange(MissingScores(scored, read, counts));
        stops.AddRange(FewerGames(
            "qualifying", scored,
            read.Select(q => (q.BowlerId, q.TournamentId, q.Games)),
            old.Where(q => scoredIds.Contains(q.TournamentId)).Select(q => (q.BowlerId, q.TournamentId, q.Games))));

        return [.. read, .. old.Where(q => listed.Contains(q.TournamentId) && !scoredIds.Contains(q.TournamentId))];
    }

    private async Task<List<QualifyingRow>> ReadQualifyingAsync(List<Tournament> tournaments, CancellationToken ct)
    {
        var tournamentBySquad = tournaments
            .SelectMany(t => t.Squads, (t, s) => (SquadId: s.Id, TournamentId: t.Id))
            .ToDictionary(x => x.SquadId, x => x.TournamentId);
        var squadIds = tournamentBySquad.Keys.ToList();

        var blocks = await db.SquadScores.AsNoTracking()
            .Where(s => squadIds.Contains(s.SquadId))
            .GroupBy(s => new { s.SquadId, s.BowlerId })
            .Select(g => new
            {
                g.Key.SquadId,
                g.Key.BowlerId,
                Score = g.Sum(s => s.Score),
                Games = g.Count(),
                HighGame = g.Max(s => s.Score),
            })
            .ToListAsync(ct);

        return [.. blocks.Select(b => new QualifyingRow(
            b.BowlerId, tournamentBySquad[b.SquadId], b.Score, b.Games, b.HighGame))];
    }

    private static IEnumerable<string> MissingScores(
        List<Tournament> tournaments, IReadOnlyCollection<QualifyingRow> qualifying, Func<BowlerId, bool> counts)
    {
        var scored = qualifying.Select(q => (q.BowlerId, q.TournamentId)).ToHashSet();

        foreach (var tournament in tournaments)
        {
            var missing = tournament.Results.Count(r => counts(r.BowlerId) && !scored.Contains((r.BowlerId, tournament.Id)));
            if (missing > 0)
            {
                yield return $"{tournament.Name}: {missing} bowlers have a result and no squad score.";
            }
        }
    }

    // A Software bowler the website does not know has a placeholder id, so they show as short here too.
    private static IEnumerable<string> FewerGames(
        string what, List<Tournament> tournaments,
        IEnumerable<(BowlerId BowlerId, TournamentId TournamentId, int Games)> website,
        IEnumerable<(BowlerId BowlerId, TournamentId TournamentId, int Games)> old)
    {
        var held = website.GroupBy(x => (x.BowlerId, x.TournamentId)).ToDictionary(g => g.Key, g => g.Sum(x => x.Games));
        var names = tournaments.ToDictionary(t => t.Id, t => t.Name);

        return old.GroupBy(x => (x.BowlerId, x.TournamentId))
            .Where(g => held.GetValueOrDefault(g.Key) < g.Sum(x => x.Games))
            .GroupBy(g => g.Key.TournamentId)
            .Select(t => $"{names[t.Key]}: {t.Count()} bowlers have fewer {what} games on the website than in the management software.");
    }

    private static List<MatchPlayRow> MatchPlay(
        List<Tournament> covered, HashSet<TournamentId> listed, IReadOnlyCollection<SoftwareMatchPlayRow> old,
        Func<BowlerId, bool> counts, List<string> stops)
    {
        var coveredIds = covered.Select(t => t.Id).ToHashSet();
        var oldByTournament = old.ToLookup(m => m.Row.TournamentId);

        // Listed tournaments with no website record stay as they are.
        var rows = old.Where(m => listed.Contains(m.Row.TournamentId) && !coveredIds.Contains(m.Row.TournamentId))
            .Select(m => m.Row)
            .ToList();

        foreach (var tournament in covered)
        {
            var software = oldByTournament[tournament.Id].ToList();

            if (tournament.TournamentType.TeamSize == 1 && tournament.Matches.Count > 0)
            {
                var read = FromMatches(tournament).Where(m => counts(m.BowlerId)).ToList();
                stops.AddRange(FewerGames(
                    "match play", [tournament],
                    read.Select(m => (m.BowlerId, m.TournamentId, m.Games)),
                    // A forfeit (score 1) and an unscored row (0) have no game on the website.
                    software.Where(m => !m.IsRoundRobin && m.Row.Score > 1).Select(m => (m.Row.BowlerId, m.Row.TournamentId, m.Row.Games))));
                rows.AddRange(read);
            }
            else if (tournament.TournamentType.TeamSize > 1
                || !tournament.IsFinished
                || software.TrueForAll(m => m.IsRoundRobin))
            {
                rows.AddRange(software.Select(m => m.Row));
            }
            else
            {
                stops.Add($"{tournament.Name}: match play has not reached the website.");
            }
        }

        return rows;
    }

    private static IEnumerable<MatchPlayRow> FromMatches(Tournament tournament)
    {
        var bowlerByFinalist = tournament.Finalists.ToDictionary(f => f.Id, f => f.BowlerId);

        return tournament.Matches.SelectMany(m => m.Competitors).Select(c => new MatchPlayRow(
            bowlerByFinalist[c.TournamentFinalistId],
            tournament.Id,
            c.Scores.Sum(s => s.Score),
            c.Scores.Count,
            c.Scores.Count == 0 ? 0 : c.Scores.Max(s => s.Score),
            c.Won));
    }
}
```

`ReadBowlersAsync` projects `Bowlers` to `BowlerFacts` (`IsWoman` is `Gender == Gender.Female`). `ReadMembershipsAsync` is the job's query today, keyed on `BowlerId`.

#### `Features/Stats/SeasonStatsRegenerator.cs` (new)

```csharp
internal sealed class SeasonStatsRegenerator(
    AppDbContext db,
    SeasonStatsBuilder builder,
    IFeatureManager features,
    IKeyedLockProvider locks,
    IFusionCache cache,
    IDomainEventPublisher domainEventPublisher,
    IManualInterventionNotifier notifier)
{
    private const int FirstSeasonYear = 2026;
    private static readonly TimeSpan LockWait = TimeSpan.FromMinutes(1);

    public async Task RegenerateAsync(SeasonId seasonId, CancellationToken ct)
    {
        using var held = await locks.TryAcquireAsync($"season-stats:{seasonId}", LockWait, ct)
            ?? throw new InvalidOperationException($"Another stats run holds season {seasonId}.");

        var season = await db.Seasons.SingleAsync(s => s.Id == seasonId, ct);

        // 2019 to 2025 are stored; the website does not hold the records to work them out again.
        if (season.EndDate.Year < FirstSeasonYear)
        {
            await AlertAsync("Season stats not regenerated", "Seasons before 2026 are not worked out again.", season, ct);
            return;
        }

        var build = await builder.BuildAsync(season, await features.ReadStatsSourcesAsync(), ct);
        if (build.Stops.Count > 0)
        {
            await AlertAsync("Season stats not regenerated", DiscordFieldFormatter.JoinLines(build.Stops), season, ct);
            return;
        }

        // Then, as GenerateSeasonStatsJob does today: remove the season's rows, add one for each result
        // whose bowler is not in UnmappedBowlers, save once, RemoveByTagAsync(Stats.SeasonTag),
        // publish SeasonStatsGenerated, and alert with the unmapped legacy ids.
    }
}
```

#### `Features/Stats/StatsFeatureConfiguration.cs` (new)

Stats has no configuration file yet. Add one like `Features/Series/SeriesFeatureConfiguration.cs`, with `AddStats()` called beside `builder.Services.AddSeries()` in `InfrastructureConfiguration.cs`. It registers `SeasonStatsBuilder` (commit 3) and `SeasonStatsRegenerator` (commit 4) as scoped. A test resolves each from the service collection, since the job tests build the job by hand.

#### `Legacy/Tournaments/Stats/GenerateSeasonStatsJob.cs` (edit)

Keeps its name and arguments, so queued jobs still run. Its body becomes: find the tournament by `LegacyId` (alert as today if none), enter the legacy actor scope, call `regenerator.RegenerateAsync(tournament.SeasonId, ct)`.

#### Match play changes

`Features/Tournaments/Domain/MatchPlayReplaced.cs` (new):

```csharp
/// <summary>Raised after a tournament's match play was replaced by the legacy sync. Published by the job.</summary>
public sealed record MatchPlayReplaced : IDomainEvent
{
    public required TournamentId TournamentId { get; init; }
}
```

`Legacy/Tournaments/SyncMatchPlay.cs` (edit): inject `IDomainEventPublisher`; in `SaveAsync`, when `replaced` is not an error, `domainEventPublisher.Publish(new MatchPlayReplaced { TournamentId = id })`. `ReplaceAsync` returns the `TournamentId` instead of `Success`. Update the job's existing tests for the new constructor argument.

`Features/Stats/RegenerateOnMatchPlayReplaced/RegenerateOnMatchPlayReplaced.cs` (new):

```csharp
internal sealed class RegenerateOnMatchPlayReplaced(
    AppDbContext db, IFeatureManager features, SeasonStatsRegenerator regenerator)
    : IDomainEventJob<MatchPlayReplaced>
{
    public async Task HandleAsync(MatchPlayReplaced domainEvent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        if (!(await features.ReadStatsSourcesAsync()).HasFlag(StatsSources.MatchPlay))
        {
            return;
        }

        var tournament = await db.Tournaments.AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == domainEvent.TournamentId, ct);
        if (tournament is { IsFinished: true })
        {
            await regenerator.RegenerateAsync(tournament.SeasonId, ct);
        }
    }
}
```

#### New scores for a finished tournament

`SquadScoresReplaced` already has its one handler, in Series, and `FeatureBoundaryTests` allows no second. So a second event, following `MatchPlayReplaced`:

- `Features/Tournaments/Domain/FinishedScoresReplaced.cs` (new): `public sealed record FinishedScoresReplaced : IDomainEvent` with `required TournamentId TournamentId`.
- `Legacy/Tournaments/SyncSquadScores.cs` (edit): after publishing `SquadScoresReplaced`, when `tournament.IsFinished`, publish `FinishedScoresReplaced`. Its tests use a strict publisher mock: add the set-up.
- `Features/Stats/RegenerateOnFinishedScoresReplaced/RegenerateOnFinishedScoresReplaced.cs` (new): the same as `RegenerateOnMatchPlayReplaced`, checking `StatsSources.Qualifying`.

### Series Placement Round

#### `Features/Series/WebsitePlacementPlaySource.cs` (new)

```csharp
internal sealed class WebsitePlacementPlaySource(AppDbContext appDbContext) : IPlacementPlaySource
{
    private static readonly HashSet<int> EliminationRounds = [64, 56, 48, 40, 32, 24, 16, 12, 8, 6, 4, 2];

    public async Task<PlacementPlay> ReadAsync(
        TournamentId tournamentId, IReadOnlyCollection<BowlerId> field, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments.AsNoTracking()
            .Include(t => t.Squads)
            .Include(t => t.Finalists)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            .SingleAsync(t => t.Id == tournamentId, cancellationToken);

        if (tournament.Matches.Count == 0)
        {
            return PlacementPlay.Unavailable("Match play has not reached the website.");
        }

        if (tournament.Matches.Any(m => m.BracketSide is not null || !EliminationRounds.Contains(m.Round)))
        {
            return PlacementPlay.Unavailable("Its finals format is not supported.");
        }

        var bowlerByFinalist = tournament.Finalists.ToDictionary(f => f.Id, f => f.BowlerId);
        var finishes = tournament.Matches
            .SelectMany(m => m.Competitors, (m, c) => (
                Bowler: bowlerByFinalist[c.TournamentFinalistId],
                m.Round,
                c.Won,
                Score: c.Scores.Count == 0 ? (int?)null : c.Scores.Sum(s => s.Score)))
            .GroupBy(x => x.Bowler)
            .ToDictionary(g => g.Key, g =>
            {
                // Out in the furthest round lost. No loss means champion, with the last match's score.
                var furthestFirst = g.OrderBy(x => x.Round).ToList();
                var lost = furthestFirst.FindIndex(x => !x.Won);
                return lost < 0
                    ? new MatchPlayFinish(MatchPlayFinish.ChampionRound, furthestFirst[0].Score)
                    : new MatchPlayFinish(furthestFirst[lost].Round, furthestFirst[lost].Score);
            });

        var squadIds = tournament.Squads.Select(s => s.Id).ToList();
        var blocks = await appDbContext.SquadScores.AsNoTracking()
            .Where(s => squadIds.Contains(s.SquadId))
            .GroupBy(s => new { s.SquadId, s.BowlerId })
            .Select(g => new { g.Key.BowlerId, Total = g.Sum(s => s.Score), HighGame = g.Max(s => s.Score) })
            .ToListAsync(cancellationToken);

        // Anyone with no loss reads as champion, so a missing final would give two.
        if (finishes.Values.Count(f => f.Round == MatchPlayFinish.ChampionRound) != 1)
        {
            return PlacementPlay.Unavailable("Match play is not finished on the website.");
        }

        return !finishes.Keys.All(bowler => blocks.Any(b => b.BowlerId == bowler))
            ? PlacementPlay.Unavailable("Squad scores have not reached the website.")
            : new PlacementPlay
            {
                MatchPlay = finishes,
                Blocks = blocks.GroupBy(b => b.BowlerId).ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(b => b.Total).ThenByDescending(b => b.HighGame)
                        .Select(b => new QualifyingBlock(b.Total, b.HighGame))
                        .First()),
            };
    }
}
```

#### Source choice

`Features/Series/FlaggedPlacementPlaySource.cs` (new) implements `IPlacementPlaySource`. It takes the Software one as `[FromKeyedServices("software")] IPlacementPlaySource`, so Series never names a `Legacy` type. When `StatsFromWebsite_PlacementPlay` is off it returns the Software's answer. When on, it reads both and returns the website's, unless the website is short:

```csharp
var website = await websiteSource.ReadAsync(tournamentId, field, cancellationToken);
if (website.Problem is not null)
{
    return website;
}

// A Software read that fails says nothing about the website.
var old = await softwareSource.ReadAsync(tournamentId, field, cancellationToken);
var isShort = old.Problem is null
    && (old.MatchPlay.Any(o => !website.MatchPlay.TryGetValue(o.Key, out var finish) || finish.Round != o.Value.Round)
        || !old.Blocks.Keys.All(website.Blocks.ContainsKey));

return isShort
    ? PlacementPlay.Unavailable("The website's match play or squad scores do not match the management software.")
    : website;
```

`Legacy/LegacyConfiguration.cs` (edit), replacing the current registration:

```csharp
builder.Services.AddKeyedScoped<IPlacementPlaySource, LegacyPlacementPlaySource>("software");
builder.Services.AddScoped<ISoftwareStatsSource, LegacyStatsSource>();
builder.Services.AddScoped<SeasonStatsComparison>();
```

The route takes only the source names as written: a number or a comma list is refused.

Each line lands with its class: `ISoftwareStatsSource` in commit 2, the keyed source in commit 6, `SeasonStatsComparison` in commit 7.

Register `WebsitePlacementPlaySource` and `IPlacementPlaySource → FlaggedPlacementPlaySource` with the Series services (`Features/Series/SeriesFeatureConfiguration.cs`). `appsettings.json` lists the six flags under `FeatureManagement`, all `false`. `FlaggedPlacementPlaySource` asks `IFeatureManager` for the flag by name: Series code does not reference `Features/Stats`.

`tests/Neba.Api.Tests/Legacy/LegacyConfigurationTests.cs` asserts that `IPlacementPlaySource` is `LegacyPlacementPlaySource`; change it to assert the keyed registration.

### Legacy

#### `Legacy/Tournaments/Stats/LegacyStatsSource.cs` (new)

Implements `ISoftwareStatsSource`. Move `BuildInClauseParameters`, the four fetch methods' SQL and the duplicate side cut warning from `GenerateSeasonStatsJob`, unchanged except:

- The match play query adds `m.Round`; `IsRoundRobin` is `Round == 999`.
- Bowler, credit and Cup queries cover the Software ids of `resultBowlers` as well as those in the qualifying and match play rows.
- Map ids once, as above. Software tournament type: 1 `NonChampions`, 2 `Senior`, 3 `Women`, 4 `TournamentOfChampions`, 7 `Youth`, 8 `SeniorAndWomen`, anything else `null`.
- `LegacyMatchPlayStatsRow` became a class with properties, so Dapper takes whatever integer width `Round` has. The side cut warning moved to `LegacyStatsSourceLogMessages`.

#### `Legacy/Tournaments/Stats/CompareSeasonStats.cs` (new)

Route, request, comparison and report in one file, deleted at sunset.

```csharp
internal sealed record CompareSeasonStatsRequest(int SeasonYear, IReadOnlyList<string> Switch);

internal sealed record StatDifference(BowlerId BowlerId, string Figure, string? Before, string? After);

internal sealed record CompareSeasonStatsResponse(
    bool Identical,
    DateTimeOffset? StoredAsOf,
    string Live,
    string Candidate,
    IReadOnlyDictionary<string, int> DifferenceCountByFigure,
    IReadOnlyList<StatDifference> StoredDifferences,
    IReadOnlyList<StatDifference> SwitchDifferences,
    IReadOnlyList<string> Stops,
    IReadOnlyList<string> PlacementDifferences,
    IReadOnlyList<CupAgainstPayout> CupAgainstSeriesPayouts,
    int SideCutRows,
    IReadOnlyList<int> UnmappedSoftwareBowlerIds);

internal sealed record CupAgainstPayout(BowlerId BowlerId, decimal CupEarnings, decimal SeriesPayouts);

// Inside MapCompareSeasonStats. Services come from the request, so other /legacy tests need no new registrations.
app.MapPost("/tournaments/stats/compare", async (CompareSeasonStatsRequest request, HttpContext http) =>
{
    var names = request.Switch ?? [];
    if (request.SeasonYear < 2026 || names.Any(n => !Enum.TryParse<StatsSources>(n, out _)))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["request"] = ["seasonYear must be 2026 or later, and switch must name stats sources."],
        });
    }

    var comparison = http.RequestServices.GetRequiredService<SeasonStatsComparison>();
    var response = await comparison.CompareAsync(request.SeasonYear, names, http.RequestAborted);
    return response is null ? Results.NotFound() : Results.Ok(response);
});
```

#### `Legacy/Tournaments/Stats/SeasonStatsComparison.cs` (new)

```csharp
internal sealed class SeasonStatsComparison(
    AppDbContext db,
    SeasonStatsBuilder builder,
    IFeatureManager features,
    [FromKeyedServices("software")] IPlacementPlaySource softwarePlacement,
    WebsitePlacementPlaySource websitePlacement)
{
    public async Task<CompareSeasonStatsResponse?> CompareAsync(
        int seasonYear, IReadOnlyList<string> names, CancellationToken ct)
    {
        var season = await db.Seasons.AsNoTracking().SingleOrDefaultAsync(s => s.EndDate.Year == seasonYear, ct);
        if (season is null)
        {
            return null;
        }

        var live = await features.ReadStatsSourcesAsync();
        var candidate = names.Aggregate(live, (sources, name) => sources | Enum.Parse<StatsSources>(name));
        var before = await builder.BuildAsync(season, live, ct);
        var after = candidate == live ? before : await builder.BuildAsync(season, candidate, ct);

        var rows = await db.BowlerSeasonStats.AsNoTracking().Where(s => s.SeasonId == season.Id).ToListAsync(ct);
        var unmapped = before.UnmappedBowlers.Keys.Concat(after.UnmappedBowlers.Keys).ToHashSet();

        var stored = Differences(rows.Select(ToResult), before.Results, unmapped);
        var switched = Differences(before.Results, after.Results, unmapped);
        var (placement, placementProblems) = await ComparePlacementAsync(season.Id, ct);

        var placementCounts = candidate.HasFlag(StatsSources.PlacementPlay);
        List<string> stops = [.. after.Stops, .. placementCounts ? placementProblems : []];

        return new CompareSeasonStatsResponse(
            stored.Count == 0 && switched.Count == 0 && stops.Count == 0 && (!placementCounts || placement.Count == 0),
            rows.Count == 0 ? null : rows.Max(r => r.LastUpdatedUtc),
            live.ToString(),
            candidate.ToString(),
            stored.Concat(switched).GroupBy(d => d.Figure).ToDictionary(g => g.Key, g => g.Count()),
            stored,
            switched,
            stops,
            [.. placement, .. placementCounts ? [] : placementProblems],
            await CupAgainstPayoutsAsync(season.Id, after.Results, ct),
            after.SideCutRows,
            [.. before.UnmappedBowlers.Values.Order()]);
    }

    private async Task<(List<string> Differences, List<string> Problems)> ComparePlacementAsync(
        SeasonId seasonId, CancellationToken ct)
    {
        var allSeries = await db.Series.AsNoTracking()
            .Include(s => s.Stages)
            .Include(s => s.FieldEntries)
            .Where(s => s.SeasonId == seasonId)
            .ToListAsync(ct);
        List<string> differences = [];
        List<string> problems = [];

        foreach (var series in allSeries)
        {
            foreach (var stage in series.Stages.Where(s => s.Kind == StageKind.Placement))
            {
                List<BowlerId> field = [.. series.FieldEntries.Select(e => e.BowlerId)];
                var old = await softwarePlacement.ReadAsync(stage.TournamentId, field, ct);
                var read = await websitePlacement.ReadAsync(stage.TournamentId, field, ct);

                if (old.Problem is not null || read.Problem is not null)
                {
                    problems.AddRange(new[] { old.Problem, read.Problem }
                        .OfType<string>()
                        .Select(problem => $"{series.Name}: {problem}"));
                    continue;
                }

                // The Software holds a forfeit as a score of 1; the website holds no score.
                var oldFinishes = old.MatchPlay.ToDictionary(
                    f => f.Key, f => f.Value.Score <= 1 ? f.Value with { Score = null } : f.Value);

                // Only finishes: the facts reader takes blocks from website squad scores with either source.
                differences.AddRange(oldFinishes.Keys.Union(read.MatchPlay.Keys)
                    .Where(id => !Equals(oldFinishes.GetValueOrDefault(id), read.MatchPlay.GetValueOrDefault(id)))
                    .Select(id => $"{series.Name}, bowler {id}: {oldFinishes.GetValueOrDefault(id)} "
                        + $"then {read.MatchPlay.GetValueOrDefault(id)}"));
            }
        }

        return (differences, problems);
    }

    // The same payout read GetSeasonStatsQueryHandler adds to winnings.
    private async Task<List<CupAgainstPayout>> CupAgainstPayoutsAsync(
        SeasonId seasonId, IReadOnlyCollection<SeasonStatsResult> results, CancellationToken ct)
    {
        var payouts = (await db.Series.AsNoTracking()
                .Where(series => series.SeasonId == seasonId)
                .SelectMany(series => series.Payouts, (_, payout) => new { payout.BowlerId, payout.Amount })
                .ToListAsync(ct))
            .GroupBy(p => p.BowlerId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        var cups = results.Where(r => r.CupEarnings != 0).ToDictionary(r => r.BowlerId, r => r.CupEarnings);

        return [.. cups.Keys.Union(payouts.Keys)
            .Select(id => new CupAgainstPayout(id, cups.GetValueOrDefault(id), payouts.GetValueOrDefault(id)))];
    }

    private static List<StatDifference> Differences(
        IEnumerable<SeasonStatsResult> before, IEnumerable<SeasonStatsResult> after, HashSet<BowlerId> unmapped)
    {
        var old = before.Where(r => !unmapped.Contains(r.BowlerId)).ToDictionary(r => r.BowlerId, Rounded);
        var now = after.Where(r => !unmapped.Contains(r.BowlerId)).ToDictionary(r => r.BowlerId, Rounded);
        var properties = typeof(SeasonStatsResult).GetProperties()
            .Where(p => p.Name is not (nameof(SeasonStatsResult.BowlerId) or nameof(SeasonStatsResult.LastUpdatedUtc)))
            .ToList();
        List<StatDifference> differences = [];

        foreach (var id in old.Keys.Union(now.Keys))
        {
            var hasOld = old.TryGetValue(id, out var a);
            var hasNow = now.TryGetValue(id, out var b);
            if (!hasOld || !hasNow)
            {
                differences.Add(new StatDifference(id, "Bowler", hasOld ? "row" : null, hasNow ? "row" : null));
                continue;
            }

            // Compare values, not text: 1.50 and 1.5 are equal.
            differences.AddRange(properties
                .Where(p => !Equals(p.GetValue(a), p.GetValue(b)))
                .Select(p => new StatDifference(id, p.Name,
                    Convert.ToString(p.GetValue(a), CultureInfo.InvariantCulture),
                    Convert.ToString(p.GetValue(b), CultureInfo.InvariantCulture))));
        }

        return differences;
    }

    // The columns hold 2 and 1 decimal places.
    private static SeasonStatsResult Rounded(SeasonStatsResult r) => r with
    {
        FieldAverage = Math.Round(r.FieldAverage, 2, MidpointRounding.AwayFromZero),
        AverageFinish = r.AverageFinish is { } finish ? Math.Round(finish, 1, MidpointRounding.AwayFromZero) : null,
    };
}
```

`ToResult` copies each `BowlerSeasonStats` column into a `SeasonStatsResult`, the reverse of the mapping in `GenerateSeasonStatsJob.AddBowlerSeasonStatsAsync`.

Added after review: a Software qualifying block with no website block is a Placement Round problem, as `FlaggedPlacementPlaySource` would refuse the website records then.

Changed after review: a tournament with any round robin row keeps all its Software match play rows, as the sync skips it whole. `ISoftwareStatsSource.ReadAsync` takes every website participant (results, squad scores, finalists), not only those with results.

#### `data-migration/Compare Season Stats.linq` (new)

`Program` query, no database connection, NuGet `Ardalis.SmartEnum`, password `neba.legacy.apikey` as in the Match Play Port script. `StatFigure` is the product owner's list of what can be tested and where each figure comes from today. Change `Truth` in the same commit that turns a flag on or off.

```csharp
const int SeasonYear = 2026;
const string BaseUrl = "https://api.bowlneba.com/";

// Software id of a finished tournament: works its season out again instead of comparing. 0 compares.
const int RegenerateTournamentId = 0;

// What to test. Empty: only check the saved stats against today's sources.
static readonly StatFigure[] Switch = [];   // e.g. [StatFigure.Qualifying]

async Task Main()
{
    StatFigure.List.OrderBy(f => f.Value)
        .Select(f => new { f.Name, SourceOfTruth = f.Truth.ToString(), CanTest = f.Flag is not null, f.Note, Stats = string.Join(", ", f.Stats) })
        .Dump("Where each figure comes from");

    var untestable = Switch.Where(f => f.Flag is null).Select(f => f.Name).ToList();
    if (untestable.Count > 0)
    {
        $"Nothing to switch for: {string.Join(", ", untestable)}".Dump("Stopped");
        return;
    }

    using var http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
    http.DefaultRequestHeaders.Add("X-Api-Key", Util.GetPassword("neba.legacy.apikey"));

    if (RegenerateTournamentId != 0)
    {
        (await http.PostAsJsonAsync("legacy/tournaments/stats/update", new { tournamentId = RegenerateTournamentId }))
            .EnsureSuccessStatusCode();
        "Queued. Watch for an alert, then compare.".Dump();
        return;
    }

    var response = await http.PostAsJsonAsync("legacy/tournaments/stats/compare",
        new { seasonYear = SeasonYear, @switch = Switch.Select(f => f.Flag).ToArray() });
    response.EnsureSuccessStatusCode();
    var result = await response.Content.ReadFromJsonAsync<CompareResult>();

    // The list above is written by hand; production's flags are the fact.
    var live = result.Live.Split(", ").ToHashSet();
    StatFigure.List.Where(f => f.Flag is not null && (f.Truth != Truth.Software) != live.Contains(f.Flag))
        .Select(f => new { f.Name, ListSays = f.Truth.ToString(), FlagOnInProduction = live.Contains(f.Flag) })
        .ToList()
        .ForEach(row => row.Dump("WARNING: this list does not match production"));

    new { result.Identical, result.StoredAsOf, result.Live, result.Candidate }.Dump("Result");
    result.Stops.Dump("Would stop");
    ByFigure(result.StoredDifferences).Dump("Saved stats against today's sources");
    // With one source switched, it is the cause of every change.
    (Switch.Length == 1
        ? (object)result.SwitchDifferences.OrderBy(d => d.Figure).ToList()
        : ByFigure(result.SwitchDifferences)).Dump("What the switch would change");
    result.PlacementDifferences.Dump("Placement Round");
    result.CupAgainstSeriesPayouts.Dump("Cup earnings against Series payouts");
    result.SideCutRows.Dump("Side cut rows in the Software");
    result.UnmappedSoftwareBowlerIds.Dump("Software bowlers the website does not have (left out above)");
}

static object ByFigure(IEnumerable<Difference> differences)
    => differences
        .GroupBy(d => StatFigure.List.FirstOrDefault(f => f.Stats.Contains(d.Figure))?.Name ?? "Other")
        .Select(g => new { Source = g.Key, Count = g.Count(), Differences = g.OrderBy(d => d.Figure).ToList() })
        .ToList();

public record Difference(string BowlerId, string Figure, string Before, string After);
public record CupPayout(string BowlerId, decimal CupEarnings, decimal SeriesPayouts);
public record CompareResult(
    bool Identical, DateTimeOffset? StoredAsOf, string Live, string Candidate,
    List<Difference> StoredDifferences, List<Difference> SwitchDifferences, List<string> Stops,
    List<string> PlacementDifferences, List<CupPayout> CupAgainstSeriesPayouts, int SideCutRows,
    List<int> UnmappedSoftwareBowlerIds);

public enum Truth { Website, Software, NotRead }

public sealed class StatFigure : SmartEnum<StatFigure>
{
    public static readonly StatFigure Tournaments = new("Tournaments, dates and type", 1, Truth.Software, "Tournaments",
        "", "EligibleTournaments", "TotalTournaments");
    public static readonly StatFigure Bowlers = new("Age and gender", 2, Truth.Software, "Bowlers",
        "", "IsSenior", "IsSuperSenior", "IsWoman", "IsYouth",
        "SeniorOfTheYearPoints", "SuperSeniorOfTheYearPoints", "WomanOfTheYearPoints", "YouthOfTheYearPoints");
    public static readonly StatFigure Qualifying = new("Qualifying", 3, Truth.Software, "Qualifying",
        "", "EligibleEntries", "TotalEntries", "TotalGames", "TotalPinfall", "FieldAverage", "QualifyingHighGame", "HighBlock");
    public static readonly StatFigure SinglesMatchPlay = new("Singles match play", 4, Truth.Software, "MatchPlay",
        "", "Finals", "MatchPlayWins", "MatchPlayLosses", "MatchPlayGames", "MatchPlayPinfall", "MatchPlayHighGame");
    public static readonly StatFigure SideCuts = new("Side cut points", 5, Truth.Software, "NoSideCuts",
        "Switching stops reading them", "BowlerOfTheYearPoints");
    public static readonly StatFigure PlacementRound = new("Series Placement Round", 6, Truth.Software, "PlacementPlay",
        "Uses website squad scores already when present");
    public static readonly StatFigure Membership = new("Membership and rookie", 7, Truth.Website, null,
        "Moved before #387", "IsMember", "IsRookie");
    public static readonly StatFigure Results = new("Place, prize money and points", 8, Truth.Website, null,
        "Moved before #387", "Cashes", "HighFinish", "AverageFinish", "TournamentWinnings");
    public static readonly StatFigure TeamMatchPlay = new("Team and round robin match play", 9, Truth.Software, null,
        "Website does not record it");
    public static readonly StatFigure Credits = new("Credits", 10, Truth.Software, null,
        "Website does not hold credits", "Credits");
    public static readonly StatFigure CupEarnings = new("Cup earnings", 11, Truth.Software, null,
        "Not yet shown to equal Series payouts", "CupEarnings");

    private StatFigure(string name, int value, Truth truth, string flag, string note, params string[] stats)
        : base(name, value) => (Truth, Flag, Note, Stats) = (truth, flag, note, stats);

    public Truth Truth { get; }
    public string Flag { get; }     // null: nothing to test
    public string Note { get; }
    public string[] Stats { get; }  // the difference names this source explains
}
```

A difference can have more than one cause (tournament type also changes award points); the grouping names the likeliest source. Running one source at a time gives the true cause. Side cuts set `Truth.NotRead` once switched.

### Data move check

#### `docs/architecture/stats-sources.md` (new)

The "Sources today and after this ticket" table; then a table of each Software table stats still reads and what would let it go; then the "Verifying a switch" steps.

```markdown
## Software tables still read

| Table | Read for | Goes when |
|---|---|---|
| `Tournaments`, `Tournaments_SinglesTournament` | season's tournaments | `_Tournaments` flag removed |
| `Stats`, `Stats_QualifyingStats` | qualifying, placement blocks | `_Qualifying` and `_PlacementPlay` removed |
| `Stats_MatchPlayStats` | team and round robin match play | website records both |
| `Stats_ResultsStats` | side cut | `_NoSideCuts` removed |
| `Bowlers` | age, gender | `_Bowlers` removed |
| `Credits`, `Credits_BowlerCredit` | credits | website holds credits |
| `CupResults`, `Cups` | Cup earnings | shown to equal Series payouts |
```

#### `tests/Neba.Api.Tests/Architecture/StatsSoftwareReadTests.cs` (new)

```csharp
[UnitTest]
[Component("Stats")]
public sealed partial class StatsSoftwareReadTests
{
    [GeneratedRegex(@"\b(?:FROM|JOIN)\s+(?<table>[A-Z]\w+)")]
    private static partial Regex TableInSql();

    [GeneratedRegex(@"`(?<table>[A-Z]\w+)`")]
    private static partial Regex TableInDocument();

    [Fact(DisplayName = "Stats read only the Software tables listed in stats-sources.md")]
    public void SoftwareTables_ShouldMatchTheList()
    {
        // Arrange
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "global.json"))) // tests/ has its own Directory.Build.props
        {
            root = root.Parent;
        }

        // Every file in the stats folder, so a new reader is caught. Other /legacy syncs read Software
        // tables to copy them, not to work out stats.
        string[] sources =
        [
            .. Directory.GetFiles(Path.Combine(root.FullName, "src/Neba.Api/Legacy/Tournaments/Stats"), "*.cs"),
            Path.Combine(root.FullName, "src/Neba.Api/Legacy/Tournaments/LegacyPlacementPlaySource.cs"),
        ];
        var section = File.ReadAllText(Path.Combine(root.FullName, "docs/architecture/stats-sources.md"))
            .Split("## Software tables still read")[1].Split("\n## ")[0];
        var listed = section.Split('\n').Where(line => line.StartsWith('|'))
            .SelectMany(line => TableInDocument().Matches(line.Split('|')[1]))
            .Select(m => m.Groups["table"].Value)
            .ToHashSet();

        // Act
        var read = sources
            .SelectMany(file => TableInSql().Matches(File.ReadAllText(file)))
            .Select(m => m.Groups["table"].Value)
            .ToHashSet();

        // Assert
        read.ShouldBe(listed, ignoreOrder: true);
    }
}
```

A second fact in the same class reads `appsettings.json` and the compare script, and fails when a `StatFigure` with a flag says `Truth.Software` while its flag is on, or the reverse.

A stats reader placed outside that folder must be added to `sources`; the document says so. A comment holding `from` or `join` before a capitalised word would count as a table: reword it.

#### Skills and `CLAUDE.md`

Add to `.claude/skills/feature-plan` (Step 3), `backdoor-feature` (step 2) and `add-ef-migration` (the porting bullet):

> If this brings Software data to the website, read `docs/architecture/stats-sources.md`. For each figure it unblocks: add a website reader and flag, compare, and switch in the same change, or record in that file why not.

In `CLAUDE.md`, "Software data migration", end the "Each data move reviews where stats come from" line with: "The list and the compare steps are in `docs/architecture/stats-sources.md`."

### Factories, tests, release

- `Neba.TestFactory/Stats/`: one factory for each input record, with `Create` and `Bogus`.
- `BowlerSeasonStatsCalculatorTests`: moved from `LegacySeasonStatsCalculatorTests`, rekeyed. Expected values do not change.
- `GenerateSeasonStatsJobTests`: expected values do not change with all flags off. Add `Round` to its match play table. Add a refused 2025 season.
- New: `SeasonStatsBuilderTests` (each source on alone; each row of the match play rule; each stop), `WebsitePlacementPlaySourceTests`, `CompareSeasonStatsTests` (stored equal and unequal, rounding, a switch that changes one figure), `RegenerateOnMatchPlayReplacedTests`.
- `docs/go-live/v1.6.0.md`: the "Verifying a switch" steps as boxes. Steps 1 and 2 go at the top of the file, before and right after the deploy; the rest after the match play section.
- Also test: a forfeit (no stop), a missing final in the Placement Round, a stop for fewer games (qualifying, match play, Placement Round), a Baker tournament, an unlinked bowler, a listed tournament with no website record, `RegenerateOnFinishedScoresReplaced`.
- #387: the table of rows updated with each decision.

### Deferred

- Removing each flag and its Software read, once it has run in production.
- Team match play, credits, Cup earnings.

### Not yet checked

- That 2026 squad scores are complete. Files in `data-migration/qualifying-scores` cover January to August and the sync has run since late August; only the comparison can prove it. Staff can also edit the Software's qualifying totals by hand.
- Whether the 2026 forfeit is in a Placement Stage tournament.
- `DiscordFieldFormatter` and `IKeyedLockProvider` registration as used here; `TournamentType` equality inside the calculator.
- Live data in either database.

## Phase 2: UI

None. No page, component or contract changes.

## Commit plan

Order matters: each commit builds and passes its own tests, and all flags stay off.

- [x] 1. **Add the stats from website records plan.** This file, so the work can be picked up from it.
- [x] 2. **Work out season stats from website ids.** One input shape for both sources. Input records, `BowlerSeasonStatsCalculator`, `ISoftwareStatsSource`, `LegacyStatsSource`, `GenerateSeasonStatsJob`, `LegacyConfiguration` (register `ISoftwareStatsSource`), the deletions, factories, moved calculator tests, job tests.
- [x] 3. **Read season stats sources from the website behind flags.** So each source can be tried alone. `StatsSources`, `SeasonStatsBuilder`, `StatsFeatureConfiguration`, `appsettings.json`, job, `SeasonStatsBuilderTests`.
- [x] 4. **Keep stored stats when data is missing or before 2026.** Protects saved seasons. `SeasonStatsRegenerator`, service registration, job, tests.
- [x] 5. **Regenerate season stats when match play or finished scores change.** Neither change sends a stats call. `MatchPlayReplaced`, `FinishedScoresReplaced`, `SyncMatchPlay`, `SyncSquadScores`, both handlers, tests.
- [x] 6. **Read the Placement Round from website records behind a flag.** `WebsitePlacementPlaySource`, `FlaggedPlacementPlaySource`, `LegacyConfiguration`, Series registration, `appsettings.json`, tests.
- [x] 7. **Add the season stats comparison.** Proof before any switch. `CompareSeasonStats`, `SeasonStatsComparison`, `Legacy/LegacyEndpoints.cs`, `LegacyConfiguration` (register `SeasonStatsComparison`), tests.
- [x] 8. **Add the comparison script.** How the product owner runs it and tracks sources. `data-migration/Compare Season Stats.linq` (no version prefix).
- [x] 9. **List where each stat comes from.** `docs/architecture/stats-sources.md`, `StatsSoftwareReadTests`.
- [x] 10. **Check stat sources on each data move.** `feature-plan`, `backdoor-feature` and `add-ef-migration` skills, `CLAUDE.md`.
- [x] 11. **Add stats go-live steps.** `docs/go-live/v1.6.0.md`.
- [x] 12. **Run `dotnet format`.** Run it at the repo root and commit what it changed, by name.

Not a commit: update the rows of #387 with each decision.
