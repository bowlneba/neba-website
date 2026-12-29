# Squad scores and cut lines on the tournament page

Show each squad's scores, with the squad cut line, on the public tournament page (#311). Scores already arrive from the
management software. This work adds the squad cut ratio, games per squad and side cut abbreviations.

## Implementing this plan

Issue #311. Release branch `release/v1.6.0`; work on `311-feature-squad-scores-and-cut-lines-on-the-tournament-page`.

### Read first

This file is about 1,500 lines. Do not read it all. In order:

1. This section.
2. "Decisions locked in during scoping", including "UI flow".
3. The top of each phase, "Decisions in this draft" (Phase 2) and both "Not checked" lists.
4. "Commit plan".
5. Then only the sections the current commit needs (table below). Find them by heading.

### Precedence

When two parts disagree: the decisions, then the phase notes, then the code drafts, then #311 and the docs. On a name
(type, method, namespace, path) the repo wins over the plan: fix the plan when you find one. The mockup settles looks;
the code drafts and the decisions settle behavior and words.

### State of the drafts

- No code here has been compiled. Treat it as close, not exact. Expect to add `using`s (the Razor files use
  `System.Globalization`) and to fix analyzer warnings.
- Snippets leave out some declarations: parameters on `SquadScoresSection`, registrations, XML comments.
- The endpoint, validator, summary and contracts follow `ListLaneAssignments`; build them from that use case.
- The API must land (commit 6) before the Refit method the page calls exists.

### Per-commit procedure

1. Read the commit's entry and its sections.
2. Make the changes yourself, in this session.
3. `dotnet build`, then only that area's tests, once. Show failures, not whole logs.
   - API: `dotnet test --project tests/Neba.Api.Tests --filter-class "*{ClassName}*"` (repeat `--filter-class` for more).
     Integration tests need Docker.
   - Website: `dotnet test --project tests/Neba.Website.Tests --filter-class "*{ClassName}*"`.
   - Browser: `npm run test:e2e -- SquadScores`.
4. Fix failures. If the code had to differ from the plan, update the plan.
5. Stage that commit's files by name, commit with the entry's subject and your session's attribution lines.
6. Tick the box here and in "Commit plan". The plan file goes in the next commit.

After the last commit, run the full suite once.

### Do not

- Spawn subagents to build it (agents helped draft the plan; you have what they knew). `/critique` at the end is fine.
- Change the management software (`nebamgmt-v3`); it is read only.
- Add at large or side cuts, charts, place or lane numbers, a staff view or printing (#368), live updates, a cache on
  the new query, a new permission, a details table, ARIA tabs, or a did-not-finish flag.
- Add a key for 300, the 800 block or the side cuts.

### Before specific commits

| Commit | Check first |
| --- | --- |
| 2 | The migration fills abbreviations by name. `StartingSideCuts` and the `AddTournamentSideCuts` migration use `Women`, `Super Senior` and `Senior`; check they still do. Production rows were not checked. |
| 4 | `Tournaments.GamesPerSquad` and `Tournaments.CutRatio` exist in the management software (schema script or entity in `/Users/kippermand/Projects/bowlneba/nebamgmt-v3/Data/NEBA.Data/`). |
| 12 | The scripts need the product owner's saved LINQPad connection. Write them; do not run them. |

No decision is still owed.

### Commit to section map

| Commit | Sections |
| --- | --- |
| 1 | None |
| 2 | Database layer; Domain layer: `Tournament`, `TournamentErrors`, `SideCut`; Tests |
| 3 | Domain layer: `TournamentType`, `SquadCuts/`; Tests |
| 4 | Legacy sync: `LegacySquadSettings`, `NewTournament`, the first block of `SyncSquadScores`; Tests |
| 5 | Legacy sync: the empty-answer block of `SyncSquadScores`; Tests |
| 6 | API layer; Tests |
| 7 | Phase 2 Edits: mock server, `playwright.config.ts` |
| 8 | Phase 2 Edits: `LaneAssignments`; Phase 2 Tests |
| 9 | View models; Mapping; Phase 2 Tests |
| 10 | `LanesAndScores` (both files), `SquadScoresSection`, `SquadStandings`, CSS, Edits (`TournamentDetail`, settings), Phase 2 Tests, Mockups |
| 11 | Phase 2 Tests (Playwright); Phase 2 Not checked |
| 12 | Scripts and release |
| 13 | Docs (under Scripts and release); the help file under Phase 2 Edits |
| 14 | None |

### Mockups

`docs/plans/mockups/squad-scores/tournament-page.html` (with `shared.css` and `shared.js`). One layout, chosen
2026-12-27. Commits 9 to 11 use it. Its names, scores and counts are made up.

### Progress

- [x] 1. Plan squad scores and cut lines
- [x] 2. Store squad cut settings and side cut abbreviations
- [x] 3. Add the squad cut calculator
- [x] 4. Read squad cut settings from the management software
- [x] 5. Keep the website's scores when the software has none
- [x] 6. List a tournament's squad scores
- [x] 7. Mock squad scores for browser tests
- [x] 8. Let the lane list hide its heading
- [x] 9. Add the squad score view models and mapping
- [x] 10. Show squad scores on the tournament page
- [x] 11. Test squad scores in the browser
- [x] 12. Add the squad cut scripts and go-live steps
- [x] 13. Document squad cuts
- [x] 14. Run dotnet format

## Decisions locked in during scoping

Dated 2026-12-27. #311 holds the business rules. Where this list and older text differ, this list wins.

### Scope

- Types that show squad scores: Singles, Non-Champions, Senior, Women, Senior / Women. No Tournament of Champions:
  *supersedes* D-48 and D-57 in `docs/design/tournament-portal/README.md` and the earlier text of #311.
- Squad cuts only. At large and side cuts are another ticket.
- No charts. Revisit with tournament detail metrics.
- No place numbers, no lane numbers.
- Staff view and printing are #368, not this plan.

### The list

- Columns: name (with the side cut badge after it), +/- (total less 200 for each game bowled), each game, total.
- Order: games bowled (most first), then total, then high game, then next high game, and so on.
- Highlights: the squad's high score in each game (all ties, finishers or not); a 300 in its own color; the three games of
  a full block (1–3, 4–6) totalling 800 or more.
- One side cut letter per bowler: the side cut the bowler is **in**, by `SideCutPlacement.Place` (priority), age on the
  squad's date. It does not mark who made a side cut. *Supersedes* #311's "no side cuts" for eligibility only.
- A tournament with no side cuts of its own (most past ones) uses its type's starting set. Default taken.
- Unknown gender or birth date shows no letter. Default taken.
- A summary above each squad: entries, spots, and how many advance when a tie adds more.
- A heavy line under the last bowler who takes a spot, ties included. Fewer finishers than spots: all advance.
- A paid bowler with no scores counts as an entry and is listed in the did-not-finish group at the bottom, ordered by
  name. So a paid no-show shows and an unpaid reservation does not: accepted.

### The cut

- Entries: every paid registration in the squad, plus any bowler with a score and no registration.
- Spots: entries ÷ ratio, rounded down, at least 1.
- Each squad is cut on its own (#368). A bowler who advanced from an earlier squad still takes a spot here, shows as
  advancing on both lists, and is marked on the later one. The line does not move down: squad leaders are seeded first,
  so who would get the extra spot cannot be settled the same way every time. That spot goes to the at large pool, which
  is not built. *Supersedes* the Software's rule, which the code samples below still show.
- Everyone at or above the cut score advances.
- A bowler with fewer games than the squad bowls did not finish and cannot advance. This includes a half-imported
  squad: the next import corrects it.
- A paid bowler with no scores counts as an entry. The management software does not count them, so a past line can
  differ from the software's for that reason.

### Data

- `games_per_squad` and `squad_cut_ratio` sit on the tournament, both nullable. No details table. An old Masters would be
  one squad of eight games.
- The website reads both from the management software when a tournament is linked **and** at each score import. No
  management software change.
- A one-time LINQPad script fills tournaments already linked.
- No games per squad: use the most games any bowler in the squad has. No ratio: scores, no cut line.
- Types no longer offered show no squad scores.
- Side cuts gain an abbreviation: SR, SS, W. Required, and unique across side cuts.

### Targets

- **Accuracy:** a script compares every past tournament's squad cuts with the management software's rules. Each
  difference must come from a non-finisher or a bowler missing from the website, or it is a bug. Paid bowlers with no
  scores count as entries in both cuts.
- **Speed:** one request returns all of a tournament's squads, no paging, loaded apart from the rest of the page.
- **Caching:** none. Each copy of the API has its own memory cache, so a cached copy could show old scores after an
  import (same reason as `ListLaneAssignmentsQuery`).
- **Concurrency:** nothing extra. The page only reads; an import replaces a squad's scores in one transaction.
- **Privacy:** names, scores and side cut letter only. Never payment status, age or birth date.
- **Failure:** if scores fail to load, the rest of the tournament page still shows.
- **Retention:** no new rule.

### Access and flag

- Public and anonymous. No new permission.
- One feature flag for each tournament type, on in production for the types in Scope, hides that type's squad scores section. Lane assignments are
  not affected. A flag cannot turn on a type that shows no squad scores (see Scope).
- The section appears once any squad has scores.
- Scores do not update on an open page. They change on the next load (#311).

### Later, not built here

- Live score entry: the Google Sheet does not move standings on to game 3 until everyone has a game 3 score. Settle the
  website's version when score entry is planned.
- A did-not-finish mark on a registration (like the software's team forfeit): takes the bowler out of that wait, still
  counts as an entry, cannot advance. A script may fill it for past squads.

### UI flow

1. On an eligible tournament's page, flag on: a squad scores section.
2. The bowler picks a squad. It opens on the latest squad with scores; the choice stays in the page address.
3. Summary line, then the list, heavy cut line, already-advanced marks, then non-finishers.
4. A squad with no scores says so. Until the tournament finishes, a note says only squad cuts are shown.
5. Before a tournament the page shows lane assignments; after it, squad scores; during it, both. **Mockups must show the
   mid-tournament state and it must not feel crowded.** (Public lane assignments already stop showing once a tournament
   is no longer Scheduled.)

## Phase 1: API

Functional breakdown confirmed 2026-12-27. No management software change: it was reviewed, and the website reads what it
needs from the software's database.

### Database layer

#### `Database/Configurations/TournamentConfiguration.cs` (edit)

```csharp
builder.Property(tournament => tournament.GamesPerSquad)
    .HasColumnName("games_per_squad");

builder.Property(tournament => tournament.SquadCutRatio)
    .HasColumnName("squad_cut_ratio")
    .HasPrecision(3, 1);
```

Add to the existing `ToTable` call:

```csharp
table.HasCheckConstraint("ck_tournaments_games_per_squad", "games_per_squad IS NULL OR games_per_squad >= 1");
table.HasCheckConstraint("ck_tournaments_squad_cut_ratio", "squad_cut_ratio IS NULL OR squad_cut_ratio >= 1");
```

#### `Database/Configurations/SideCutConfiguration.cs` (edit)

```csharp
builder.Property(sideCut => sideCut.Abbreviation)
    .HasColumnName("abbreviation")
    .HasMaxLength(3)
    .IsRequired();

builder.HasIndex(sideCut => sideCut.Abbreviation)
    .IsUnique();
```

#### Migration `AddSquadCutSettings` (`.claude/skills/add-ef-migration`)

Two nullable columns and two check constraints on the tournament. `abbreviation` is added as optional, filled with the
statement below, then made required and given a unique index. A side cut not named in the statement stops the migration.

```csharp
migrationBuilder.Sql("""
    UPDATE app.side_cuts
    SET abbreviation = CASE name WHEN 'Women' THEN 'W' WHEN 'Super Senior' THEN 'SS' WHEN 'Senior' THEN 'SR' END
    WHERE name IN ('Women', 'Super Senior', 'Senior');
    """);
```

### Domain layer

#### `Features/Tournaments/Domain/Tournament.cs` (edit)

```csharp
/// <summary>Games each squad bowls; null when unknown.</summary>
public short? GamesPerSquad { get; private set; }

/// <summary>One squad cut spot for this many entries; null when the tournament has none recorded.</summary>
public decimal? SquadCutRatio { get; private set; }

/// <summary>Records what the organization management software says. Allowed on a finished tournament.</summary>
public ErrorOr<Updated> SetSquadSettings(short? gamesPerSquad, decimal? squadCutRatio)
{
    if (gamesPerSquad < 1)
    {
        return TournamentErrors.GamesPerSquadOutOfRange;
    }

    if (squadCutRatio < 1)
    {
        return TournamentErrors.SquadCutRatioOutOfRange;
    }

    (GamesPerSquad, SquadCutRatio) = (gamesPerSquad, squadCutRatio);
    return Result.Updated;
}
```

#### `Features/Tournaments/Domain/TournamentErrors.cs` (edit)

```csharp
public static Error GamesPerSquadOutOfRange
    => Error.Validation("Tournament.GamesPerSquadOutOfRange", "Games per squad must be at least 1.");

public static Error SquadCutRatioOutOfRange
    => Error.Validation("Tournament.SquadCutRatioOutOfRange", "The squad cut ratio must be at least 1.");
```

#### `Features/Tournaments/Domain/TournamentType.cs` (edit)

```csharp
/// <summary>Whether the public tournament page shows squad scores for this type.</summary>
public bool ShowsSquadScores
    => this == Singles || this == NonChampions || this == Senior || this == Women || this == SeniorAndWomen;
```

#### `Features/Tournaments/Domain/SideCut.cs` (edit)

```csharp
/// <summary>The letters shown beside a bowler in this side cut, such as SS.</summary>
public required string Abbreviation { get; init; }
```

#### `Features/Tournaments/Domain/SquadCuts/` (new, one type per file)

Competitors are keyed by `Ulid`, so a team calculator can use the same interface with team ids.

```csharp
internal sealed record GameScore(int GameNumber, int Score);

internal sealed record CompetitorGames(Ulid CompetitorId, IReadOnlyList<GameScore> Games);

/// <summary>One squad's entries. <paramref name="Scored"/> arrives in name order, which breaks full ties.</summary>
internal sealed record SquadField(
    SquadId SquadId,
    IReadOnlyCollection<Ulid> PaidCompetitors,
    IReadOnlyList<CompetitorGames> Scored);

internal sealed record Standing(
    Ulid CompetitorId,
    IReadOnlyList<GameScore> Games,
    bool Advances,
    SquadId? AdvancedInSquadId)
{
    public int Total => Games.Sum(game => game.Score);
}

internal sealed record SquadStandings(
    SquadId SquadId,
    int Entries,
    int? GamesPerSquad,
    int? Spots,
    int? Advancing,
    int? CutScore,
    IReadOnlyList<Standing> Finished,
    IReadOnlyList<Standing> DidNotFinish);

internal interface ISquadCutCalculator
{
    /// <param name="squads">In bowling order: an earlier squad's advancers use no later spot.</param>
    IReadOnlyList<SquadStandings> Calculate(
        IReadOnlyList<SquadField> squads, short? gamesPerSquad, decimal? cutRatio);
}

internal static class SquadCutCalculatorFactory
{
    private static readonly IndividualSquadCutCalculator Individual = new();

    public static ISquadCutCalculator For(TournamentType type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type.TeamSize == 1
            ? Individual
            : throw new NotSupportedException($"No squad cut calculator for {type.Name} yet.");
    }
}

internal sealed class IndividualSquadCutCalculator : ISquadCutCalculator
{
    public IReadOnlyList<SquadStandings> Calculate(
        IReadOnlyList<SquadField> squads, short? gamesPerSquad, decimal? cutRatio)
    {
        ArgumentNullException.ThrowIfNull(squads);

        var advanced = new Dictionary<Ulid, SquadId>();
        return [.. squads.Select(squad => Calculate(squad, gamesPerSquad, cutRatio, advanced))];
    }

    private static SquadStandings Calculate(
        SquadField squad, short? gamesPerSquad, decimal? cutRatio, Dictionary<Ulid, SquadId> advanced)
    {
        var scoredIds = squad.Scored.Select(c => c.CompetitorId).ToHashSet();
        var entries = scoredIds.Union(squad.PaidCompetitors).Count();

        if (scoredIds.Count == 0)
        {
            return new(squad.SquadId, entries, gamesPerSquad, null, null, null, [], []);
        }

        int needed = gamesPerSquad ?? squad.Scored.Max(c => c.Games.Count);

        // Scored bowlers first, then paid bowlers with no scores. Both sorts are stable.
        var field = squad.Scored
            .Concat(squad.PaidCompetitors.Where(id => !scoredIds.Contains(id)).Select(id => new CompetitorGames(id, [])))
            .OrderByDescending(c => c.Games.Count)
            .ThenByDescending(c => c.Games.Sum(g => g.Score))
            .ThenByDescending(c => c.Games.Select(g => g.Score).OrderDescending().ToArray(), HighGamesComparer.Instance)
            .ToList();

        // Nobody has every game: the squad is not fully imported, so nobody is marked and there is no cut.
        if (!field.Exists(c => c.Games.Count >= needed))
        {
            return new(squad.SquadId, entries, needed, null, null, null, [.. field.Select(Unmarked)], []);
        }

        var finished = field.Where(c => c.Games.Count >= needed).ToList();
        IReadOnlyList<Standing> didNotFinish = [.. field.Where(c => c.Games.Count < needed).Select(Unmarked)];

        int? spots = cutRatio is { } ratio ? Math.Max((int)decimal.Floor(entries / ratio), 1) : null;
        var eligible = finished.Where(c => !advanced.ContainsKey(c.CompetitorId)).ToList();

        int? cutScore = spots is { } open && eligible.Count > 0
            ? eligible[Math.Min(open, eligible.Count) - 1].Games.Sum(g => g.Score)
            : null;

        IReadOnlyList<Standing> standings =
        [
            .. finished.Select(c =>
            {
                SquadId? earlier = advanced.TryGetValue(c.CompetitorId, out var found) ? found : null;
                var advances = earlier is null && cutScore is { } cut && c.Games.Sum(g => g.Score) >= cut;
                return new Standing(c.CompetitorId, c.Games, advances, earlier);
            })
        ];

        var advancing = standings.Where(s => s.Advances).Select(s => s.CompetitorId).ToList();
        advancing.ForEach(id => advanced[id] = squad.SquadId);

        return new(squad.SquadId, entries, needed, spots,
            spots is null ? null : advancing.Count, cutScore, standings, didNotFinish);

        static Standing Unmarked(CompetitorGames c) => new(c.CompetitorId, c.Games, false, null);
    }

    // Highest game first, then the next highest, and so on.
    private sealed class HighGamesComparer : IComparer<int[]>
    {
        public static readonly HighGamesComparer Instance = new();

        public int Compare(int[]? x, int[]? y)
            => x.AsSpan().SequenceCompareTo(y.AsSpan());
    }
}
```

With no ratio, `advanced` stays empty and `Spots`, `Advancing` and `CutScore` are null.

### API layer: `Features/Tournaments/ListSquadScores/` (new)

#### Query and DTOs

```csharp
/// <summary>Not cached: each copy of the API has its own memory cache, and an import must show at the next load.</summary>
internal sealed record ListSquadScoresQuery : IQuery<ErrorOr<SquadScoresDto>>
{
    public required TournamentId Id { get; init; }
}

internal sealed record SquadScoresDto
{
    public required IReadOnlyCollection<SquadStandingsDto> Squads { get; init; }
}

internal sealed record SquadStandingsDto
{
    public required SquadId SquadId { get; init; }
    public required DateTimeOffset StartsAt { get; init; }
    public required int? GamesPerSquad { get; init; }
    public required int Entries { get; init; }
    public required int? Spots { get; init; }
    public required int? Advancing { get; init; }
    public required int? CutScore { get; init; }
    public required IReadOnlyCollection<SquadScoreRowDto> Finished { get; init; }
    public required IReadOnlyCollection<SquadScoreRowDto> DidNotFinish { get; init; }
}

internal sealed record SquadScoreRowDto
{
    public required string BowlerName { get; init; }
    public required string? SideCutAbbreviation { get; init; }
    public required string? SideCutName { get; init; }
    /// <summary>Hex, such as #FBF592.</summary>
    public required string? SideCutColor { get; init; }
    /// <summary>Index 0 is game 1; null where there is no score.</summary>
    public required IReadOnlyList<int?> Games { get; init; }
    public required int Total { get; init; }
    public required bool Advances { get; init; }
    /// <summary>The earlier squad this bowler advanced from, if any.</summary>
    public required SquadId? AdvancedInSquadId { get; init; }
}
```

#### `ListSquadScoresQueryHandler.cs`

```csharp
internal sealed class ListSquadScoresQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListSquadScoresQuery, ErrorOr<SquadScoresDto>>
{
    public async Task<ErrorOr<SquadScoresDto>> HandleAsync(
        ListSquadScoresQuery query, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == query.Id)
            .Select(t => new
            {
                t.Status,
                t.TournamentType,
                t.GamesPerSquad,
                t.SquadCutRatio,
                Squads = t.Squads.Select(s => new { s.Id, s.BowlingDateTimeUtc }).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(query.Id);
        }

        if (tournament.Status == TournamentStatus.Cancelled || !tournament.TournamentType.ShowsSquadScores)
        {
            return new SquadScoresDto { Squads = [] };
        }

        var squads = tournament.Squads.OrderBy(s => s.BowlingDateTimeUtc).ToList();
        var squadIds = squads.ConvertAll(s => s.Id);

        var scores = await appDbContext.SquadScores
            .AsNoTracking()
            .Where(s => squadIds.Contains(s.SquadId))
            .Select(s => new
            {
                s.SquadId, s.BowlerId, s.Bowler.Name, s.Bowler.Gender, s.Bowler.DateOfBirth,
                s.GameNumber, s.Score
            })
            .ToListAsync(cancellationToken);

        var paid = await appDbContext.Registrations
            .AsNoTracking()
            .Where(r => squadIds.Contains(r.SquadId) && r.Status == RegistrationStatus.Paid)
            .Select(r => new { r.SquadId, r.BowlerId, r.Bowler.Name, r.Bowler.Gender, r.Bowler.DateOfBirth })
            .ToListAsync(cancellationToken);

        var sideCuts = await LoadSideCutsAsync(query.Id, tournament.TournamentType, cancellationToken);

        var bowlers = scores.Select(s => new Competitor(s.BowlerId.Value, s.Name, s.Gender, s.DateOfBirth))
            .Concat(paid.Select(p => new Competitor(p.BowlerId.Value, p.Name, p.Gender, p.DateOfBirth)))
            .DistinctBy(b => b.Id)
            .ToDictionary(b => b.Id);

        // Name order goes into the calculator, which keeps it for full ties and for bowlers with no scores.
        IComparer<Ulid> byName = Comparer<Ulid>.Create((x, y) =>
        {
            var (left, right) = (bowlers[x].Name, bowlers[y].Name);
            var last = StringComparer.OrdinalIgnoreCase.Compare(left.LastName, right.LastName);
            return last != 0 ? last : StringComparer.OrdinalIgnoreCase.Compare(left.FirstName, right.FirstName);
        });

        var fields = squads.ConvertAll(squad => new SquadField(
            squad.Id,
            [.. paid.Where(p => p.SquadId == squad.Id).Select(p => p.BowlerId.Value).Order(byName)],
            [
                .. scores.Where(s => s.SquadId == squad.Id)
                    .GroupBy(s => s.BowlerId.Value)
                    .OrderBy(g => g.Key, byName)
                    .Select(g => new CompetitorGames(
                        g.Key,
                        [.. g.OrderBy(s => s.GameNumber).Select(s => new GameScore(s.GameNumber, s.Score))]))
            ]));

        var standings = SquadCutCalculatorFactory.For(tournament.TournamentType)
            .Calculate(fields, tournament.GamesPerSquad, tournament.SquadCutRatio);

        return new SquadScoresDto
        {
            Squads = [.. standings.Select((squad, index) => ToDto(squad, squads[index].BowlingDateTimeUtc, bowlers, sideCuts))]
        };
    }

    // A tournament with none of its own (most past ones) uses its type's starting set.
    private async Task<IReadOnlyCollection<TournamentSideCut>> LoadSideCutsAsync(
        TournamentId id, TournamentType type, CancellationToken cancellationToken)
    {
        var own = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == id)
            .SelectMany(t => t.SideCuts)
            .Include(s => s.SideCut.CriteriaGroups).ThenInclude(g => g.Criteria)
            .ToListAsync(cancellationToken);

        if (own.Count > 0)
        {
            return own;
        }

        var defined = await appDbContext.Set<SideCut>()
            .AsNoTracking()
            .Include(s => s.CriteriaGroups).ThenInclude(g => g.Criteria)
            .ToListAsync(cancellationToken);

        return
        [
            .. StartingSideCuts.Resolve(type, defined).Select(setting => TournamentSideCut.Create(
                setting.SideCutId, setting.Priority, setting.Ratio,
                defined.Single(s => s.Id == setting.SideCutId)).Value)
        ];
    }

    private static SquadStandingsDto ToDto(
        SquadStandings squad, DateTimeOffset bowlingUtc,
        Dictionary<Ulid, Competitor> bowlers, IReadOnlyCollection<TournamentSideCut> sideCuts)
    {
        // Ages count on the day the squad bowls.
        var date = EasternTimeZone.DateOf(bowlingUtc);
        var columns = squad.GamesPerSquad ?? 0;

        SquadScoreRowDto Row(Standing standing)
        {
            var bowler = bowlers[standing.CompetitorId];
            var placement = SideCutPlacement.Place(sideCuts, bowler.Gender, bowler.DateOfBirth, date);
            var sideCut = sideCuts.FirstOrDefault(s => s.SideCutId == placement.SideCutId)?.SideCut;
            var width = Math.Max(columns, standing.Games.Count == 0 ? 0 : standing.Games.Max(g => g.GameNumber));
            var games = new int?[width];
            foreach (var game in standing.Games)
            {
                games[game.GameNumber - 1] = game.Score;
            }

            return new SquadScoreRowDto
            {
                BowlerName = bowler.Name.ToDisplayName(),
                SideCutAbbreviation = sideCut?.Abbreviation,
                SideCutName = sideCut?.Name,
                SideCutColor = sideCut is null ? null : ColorTranslator.ToHtml(sideCut.Indicator),
                Games = games,
                Total = standing.Total,
                Advances = standing.Advances,
                AdvancedInSquadId = standing.AdvancedInSquadId
            };
        }

        return new SquadStandingsDto
        {
            SquadId = squad.SquadId,
            StartsAt = TimeZoneInfo.ConvertTime(bowlingUtc, EasternTimeZone.Instance),
            GamesPerSquad = squad.GamesPerSquad,
            Entries = squad.Entries,
            Spots = squad.Spots,
            Advancing = squad.Advancing,
            CutScore = squad.CutScore,
            Finished = [.. squad.Finished.Select(Row)],
            DidNotFinish = [.. squad.DidNotFinish.Select(Row)]
        };
    }

    private sealed record Competitor(Ulid Id, Name Name, Gender? Gender, DateOnly? DateOfBirth);
}
```

#### Endpoint, request, validator

Copy the shape of `ListLaneAssignments`: `ListSquadScoresRequest` (`[BindFrom("id")] string TournamentId`) and
`ListSquadScoresRequestValidator` (same three rules, codes `ListSquadScoresRequest.*`). The endpoint:

```csharp
Get("{id}/squad-scores");
Group<TournamentsEndpointGroup>();

Options(options => options
    .WithVersionSet("Tournaments")
    .MapToApiVersion(new ApiVersion(1, 0))
    .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

AllowAnonymous();

Description(description => description
    .WithName("ListSquadScores")
    .WithTags("Public")
    .Produces<SquadScoresResponse>(StatusCodes.Status200OK)
    .ProducesProblemDetails(StatusCodes.Status400BadRequest)
    .ProducesProblemDetails(StatusCodes.Status404NotFound)
    .ProducesProblemDetails(StatusCodes.Status429TooManyRequests)
    .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
```

`HandleAsync` maps errors as `ListLaneAssignmentsEndpoint` does and maps the DTO to the response field for field.
`ListSquadScoresSummary` follows `ListLaneAssignmentsSummary`, with typed `Response<SquadScoresResponse>(200, …)` and an
example holding one squad with a tie at the cut. Its description says: names, side cuts and scores only; never
payment status, age or birth date.

#### Contracts: `Neba.Api.Contracts/Tournaments/ListSquadScores/`

`SquadScoresResponse`, `SquadStandingsResponse` and `SquadScoreRowResponse`, with the same fields as the DTOs
(squad ids as `string`), each with XML docs and `<example>` values. A property that can be null is not
`required`: the API leaves a null out of its JSON (`ContractNullabilityTests`). In `ITournamentsApi`:

```csharp
/// <summary>Gets each squad's scores and squad cut. Empty for a tournament that shows none.</summary>
/// <param name="tournamentId">The tournament's ID.</param>
/// <param name="cancellationToken">A token to cancel the operation.</param>
[Get("/tournaments/{tournamentId}/squad-scores")]
Task<IApiResponse<SquadScoresResponse>> ListSquadScoresAsync(
    string tournamentId,
    CancellationToken cancellationToken = default);
```

### Legacy sync

#### `Legacy/Tournaments/LegacySquadSettings.cs` (new)

```csharp
internal static class LegacySquadSettings
{
    /// <summary>Copies games per squad and the squad cut ratio; the software stores 0 or less for none.</summary>
    public static async Task ApplyAsync(
        IDbConnection legacyConnection, Tournament tournament, int legacyTournamentId, CancellationToken ct)
    {
#pragma warning disable DAP005
        var row = await legacyConnection.QuerySingleOrDefaultAsync<LegacySquadSettingsRow>(
            new CommandDefinition(
                "SELECT GamesPerSquad, CutRatio FROM Tournaments WHERE Id = @Id",
                new { Id = legacyTournamentId },
                cancellationToken: ct));
#pragma warning restore DAP005

        if (row is not null)
        {
            // Values below 1 become null, so this cannot fail.
            _ = tournament.SetSquadSettings(
                row.GamesPerSquad >= 1 ? (short)row.GamesPerSquad : null,
                row.CutRatio >= 1 ? row.CutRatio : null);
        }
    }
}

internal sealed record LegacySquadSettingsRow(int GamesPerSquad, decimal CutRatio);
```

#### `Legacy/Tournaments/NewTournament.cs` (edit)

Call `LegacySquadSettings.ApplyAsync` before `SaveChangesAsync` in both paths: already linked (with
`alreadyLinkedTournament`) and new link (with `candidates[0]`).

#### `Legacy/Tournaments/SyncSquadScores.cs` (edit)

In `SyncAsync`, after loading `rows`:

```csharp
var tournament = await db.Set<Tournament>().SingleAsync(t => t.Id == tournamentId, ct);
if (tournament.LegacyId is { } legacyTournamentId)
{
    await LegacySquadSettings.ApplyAsync(legacyConnection, tournament, legacyTournamentId, ct);
    await db.SaveChangesAsync(ct);   // before ReplaceSquadScoresAsync clears the change tracker
}

// Completing a tournament deletes its scores in the software, so an empty answer must not erase ours.
if (rows.Count == 0 && await db.SquadScores.AnyAsync(s => s.SquadId == squad.Id, ct))
{
    await cache.RemoveByTagAsync($"neba:tournaments:{tournamentId}", token: ct);
    await manualInterventionNotifier.NotifyAsync(new DiscordAlert(
        DiscordAlertSeverity.Warning,
        "Score sync found no scores",
        "The management software has no scores for this squad, but the website does. The website's scores were kept. "
        + "If they are wrong, correct them by hand.",
        new Dictionary<string, string>
        {
            ["LegacySquadId"] = legacySquadId.ToString(CultureInfo.InvariantCulture)
        }), ct);
    return;
}
```

### Scripts and release

Both scripts use the saved connection and `QuerySoftwareDatabaseAsync` of
`data-migration/v1.6.0- Registration Port.linq`.

#### `data-migration/v1.6.0- Squad Cut Settings.linq`

```csharp
/// <summary>Set to true to write. False is a dry run.</summary>
const bool Commit = false;

async Task Main()
{
	var table = await QuerySoftwareDatabaseAsync("select Id, GamesPerSquad, CutRatio from dbo.Tournaments");
	var software = table.AsEnumerable().ToDictionary(
		r => r.Field<int>("Id"),
		r => (Games: r.Field<int>("GamesPerSquad"), Ratio: r.Field<decimal>("CutRatio")));

	var linked = Tournaments.Where(t => t.LegacyId != null).ToList();

	foreach (var t in linked.Where(t => software.ContainsKey(t.LegacyId!.Value)))
	{
		var (games, ratio) = software[t.LegacyId!.Value];
		t.GamesPerSquad = games >= 1 ? (short)games : null;
		t.SquadCutRatio = ratio >= 1 ? ratio : null;
	}

	linked.Select(t => new { t.Name, t.LegacyId, t.GamesPerSquad, t.SquadCutRatio }).Dump("Linked tournaments");
	linked.Where(t => !software.ContainsKey(t.LegacyId!.Value)).Select(t => t.Name).Dump("Not in the software");

	if (Commit)
	{
		await SaveChangesAsync();
	}
}
```

#### `data-migration/v1.6.0- Squad Cut Check.linq` (read only)

For every linked tournament of a shown type with a ratio and software qualifying stats:

1. Read `Stats` joined to `Stats_QualifyingStats` (`BowlerId`, `SquadId`, `Score`, `Games`, `HighGame`) and each squad's
   bowling date.
2. Per squad, on its own: `spots = max(floor(rows / ratio), 1)`; order by games, score, high game; cut = the score of
   the last of the first `spots`; all at or above it advance.
3. Call `GET /tournaments/{id}/squad-scores` (a `BaseUrl` constant at the top) and match squads through
   `Squads.LegacyId`.
4. Name the software's bowlers as the website does: match `BowlerId` to the website bowler's `LegacyId` and use the
   same display name the handler returns. List any `BowlerId` with no website bowler.
5. Dump each squad whose cut score or advancing names differ, with that squad's did-not-finish, no-score and unmatched
   counts. Count no-score bowlers in the software cut's entries. A difference with no did-not-finish or unmatched bowler
   is a bug.

#### `docs/go-live/v1.6.0.md` (edit)

Under a new "Squad scores (#311)" heading: after the deploy, run the settings script (dry run, then commit), then the
check script and explain each difference. The flags are already on; turn them off if the check finds a bug.

#### Docs

`docs/ubiquitous-language.md`: Squad Cut, Spot, Games per Squad, Squad Cut Ratio, Side Cut abbreviation.
`docs/design/tournament-portal/README.md`: a decision that the Tournament of Champions does not show squad scores,
superseding D-48 and D-57 on that point. Close these open questions with their answers from "Decisions" above: Q-47
(at large and side cuts are a later ticket), Q-53 (use the most games bowled in the squad), Q-54 (treated as did not
finish until the next import) and Q-55 (no). Q-51 stays open.

### Tests

- Factories (`tests/Neba.TestFactory/Tournaments/`): `TournamentFactory` gains `gamesPerSquad` and `squadCutRatio`
  (null by default in `Create`); `SideCutFactory` sets `Abbreviation` (W, SS, SR); new `CompetitorGamesFactory`,
  `SquadFieldFactory`, `SquadScoresDtoFactory`, `SquadStandingsDtoFactory`, `SquadScoreRowDtoFactory` and response
  factories.
- `IndividualSquadCutCalculatorTests` (unit): tie at the cut; tie on total broken by high game for order only; already
  advanced; squad smaller than the ratio; fewer eligible than spots; non-finisher above the cut; paid bowler with no
  scores; four-game squad; no ratio; no games per squad; nobody complete; no scores; two-squad chain.
- `SquadCutCalculatorFactoryTests`: individual type, team type throws. `TournamentTests`: `SetSquadSettings`.
  `TournamentTypeTests`: `ShowsSquadScores`.
- `ListSquadScoresQueryHandlerTests` (integration): not found, Cancelled, team type, ToC, paid versus reserved, side cut
  letter by priority, fallback set, age on squad date.
- Endpoint, validator and summary tests as for lane assignments (Verify, fixed seed).
- `NewTournamentSyncJobTests`, `SyncSquadScoresSyncJobTests`: values copied, 0 stored as null, empty answer keeps ours.
- Migration test: abbreviations filled, constraints reject 0.

### Not checked

- The software's column names (`GamesPerSquad`, `CutRatio`) come from its schema script, not the live database.
- The side cut names in production are assumed to be Women, Super Senior and Senior.
- Nothing here has been compiled.

## Phase 2: UI

Mockup approved 2026-12-27. All new files are in `Neba.Website.Server/Tournaments/Detail/Scores/`.

### Decisions in this draft

- The flags are `FeatureManagement:SquadScores_{type}`, the type's name with only its letters and digits
  (`SquadScores_Singles`, `SquadScores_SeniorWomen`), `true` in `appsettings.json` for the types in Scope and `false` for
  the rest. A type with no flag is off. Changing one in production means changing that value and deploying (a hotfix works). A value set by hand on the
  container app would be lost at the next deploy.
- Added after review: a finished tournament shows a **Results** / **Squad scores** switch, results first. Results start
  with the top ten and "Show all results" adds the rest and the side cuts. A finished squad's list stops five places
  below the cut (ten rows with no cut), with one "Show all" button.
- The squad row wraps and ends with the `squad-scores` help button. With the lane heading hidden, its help button sits
  on the live note's line.
- One component, `LanesAndScores`, loads the scores and decides what shows. `LaneAssignments` stays mounted when hidden.
- The switch and the squad picker are buttons with `aria-pressed`, not ARIA tabs, so they need no arrow-key script.
- The phone rows use `<details>`, not `neba-data-table`: that class keeps columns 1 to 3, which here would be name, +/-
  and game 1. This is a deliberate exception to the table rule in `CLAUDE.md`.

### View models: `SquadScoresViewModel.cs`

One type per file.

```csharp
public sealed record SquadScoresViewModel(IReadOnlyList<SquadSheetViewModel> Squads)
{
    public bool HasScores => Squads.Any(squad => squad.HasScores);
}

public sealed record SquadSheetViewModel
{
    public required string Id { get; init; }
    public required string Label { get; init; }          // "Sat 9 AM"
    public required SquadSummaryViewModel Summary { get; init; }
    public required int? CutScore { get; init; }
    public required int GameCount { get; init; }
    public required IReadOnlyList<ScoreRowViewModel> Finished { get; init; }
    public required IReadOnlyList<ScoreRowViewModel> DidNotFinish { get; init; }

    /// <summary>The cut line goes after this row of <see cref="Finished"/>; -1 for no line.</summary>
    public required int CutAfter { get; init; }

    public bool HasScores => Finished.Count > 0 || DidNotFinish.Count > 0;
}

/// <summary>The parts of the summary line. The page bolds the spots and the advancing count.</summary>
/// <param name="Entries">"93 entries"</param>
/// <param name="Spots">"5 spots"; null with no ratio.</param>
/// <param name="Advancing">"7 advance"; null unless a tie at the cut adds more.</param>
public sealed record SquadSummaryViewModel(string Entries, string? Spots, string? Advancing);

public sealed record ScoreRowViewModel
{
    public required string BowlerName { get; init; }
    public required SideCutBadge? Badge { get; init; }
    public required string OverUnder { get; init; }       // "+250", "−4", "E", or empty with no scores
    public required string OverUnderCss { get; init; }
    public required IReadOnlyList<ScoreCellViewModel> Games { get; init; }
    public required int? Total { get; init; }
    public required string? AdvancedOn { get; init; }     // "Advanced on Sat 9 AM"
}

public sealed record SideCutBadge(string Abbreviation, string Name, string Color);

public sealed record ScoreCellViewModel(int? Score, bool IsSquadHigh, bool IsPerfect, bool InBigBlock);
```

### Mapping: `SquadScoresMappingExtensions.cs`

```csharp
internal static class SquadScoresMappingExtensions
{
    private const int Par = 200;
    private const int BigBlock = 800;
    private const int Perfect = 300;

    extension(SquadScoresResponse response)
    {
        public SquadScoresViewModel ToViewModel()
        {
            var labels = response.Squads.ToDictionary(s => s.SquadId, s => Label(s.StartsAt));
            return new([.. response.Squads.Select(squad => ToSheet(squad, labels))]);
        }
    }

    private static SquadSheetViewModel ToSheet(SquadStandingsResponse squad, Dictionary<string, string> labels)
    {
        var all = squad.Finished.Concat(squad.DidNotFinish).ToList();
        var count = Math.Max(squad.GamesPerSquad ?? 0, all.Count == 0 ? 0 : all.Max(r => r.Games.Count));
        var high = Enumerable.Range(0, count)
            .Select(i => all.Max(r => i < r.Games.Count ? r.Games.ElementAt(i) : null))
            .ToList();
        var finished = squad.Finished.ToList();

        return new()
        {
            Id = squad.SquadId,
            Label = labels[squad.SquadId],
            Summary = Summary(squad),
            CutScore = squad.CutScore,
            GameCount = count,
            Finished = [.. finished.Select(r => ToRow(r, high, labels))],
            DidNotFinish = [.. squad.DidNotFinish.Select(r => ToRow(r, high, labels))],
            CutAfter = squad.CutScore is null ? -1 : finished.FindLastIndex(r => r.Advances)
        };
    }

    private static ScoreRowViewModel ToRow(
        SquadScoreRowResponse row, List<int?> high, Dictionary<string, string> labels)
    {
        var games = Enumerable.Range(0, high.Count)
            .Select(i => i < row.Games.Count ? row.Games.ElementAt(i) : null)
            .ToList();
        var bowled = games.Count(g => g is not null);
        var difference = row.Total - (Par * bowled);

        // Games 1-3, 4-6 and so on: only a full block counts.
        bool InBigBlock(int index)
        {
            var block = games.Skip(index / 3 * 3).Take(3).ToList();
            return block.Count == 3 && block.TrueForAll(g => g is not null) && block.Sum() >= BigBlock;
        }

        return new()
        {
            BowlerName = row.BowlerName,
            Badge = row is { SideCutAbbreviation: { } abbreviation, SideCutName: { } name, SideCutColor: { } color }
                ? new(abbreviation, name, color)
                : null,
            OverUnder = bowled == 0 ? string.Empty : FormatOverUnder(difference),
            OverUnderCss = difference >= 0 ? "scores__plus" : "scores__minus",
            Games = [.. games.Select((score, i) => new ScoreCellViewModel(
                score,
                score is not null && score == high[i],
                score == Perfect,
                InBigBlock(i)))],
            Total = bowled == 0 ? null : row.Total,
            AdvancedOn = row.AdvancedInSquadId is { } id ? "Advanced on " + labels[id] : null
        };
    }

    private static string FormatOverUnder(int difference)
        => difference switch
        {
            > 0 => "+" + difference.ToString(CultureInfo.InvariantCulture),
            < 0 => "−" + (-difference).ToString(CultureInfo.InvariantCulture),
            _ => "E"
        };

    private static string Label(DateTimeOffset startsAt)
        => startsAt.ToString(startsAt.Minute == 0 ? "ddd h tt" : "ddd h:mm tt", DisplayCulture.English);

    private static SquadSummaryViewModel Summary(SquadStandingsResponse squad)
    {
        var entries = "entry".ToQuantity(squad.Entries, formatProvider: DisplayCulture.English);
        if (squad.Spots is not { } spots)
        {
            return new(entries, null, null);
        }

        var advancing = squad.Advancing is { } count && count > spots && squad.CutScore is not null
            ? count.ToString(DisplayCulture.English) + " advance"
            : null;

        return new(entries, "spot".ToQuantity(spots, formatProvider: DisplayCulture.English), advancing);
    }
}
```

### `LanesAndScores.razor`

```razor
@if (IsScheduled && HasScores)
{
    <div class="scores-switch" role="group" aria-label="Show">
        <button type="button" aria-pressed="@(ShowingScores ? "false" : "true")" @onclick="ShowLanes">Lane assignments</button>
        <button type="button" aria-pressed="@(ShowingScores ? "true" : "false")" @onclick="ShowScores">Squad scores</button>
    </div>
}

@if (IsScheduled)
{
    <div hidden="@(HasScores && ShowingScores)">
        <LaneAssignments TournamentId="@TournamentId" HideHeading="@HasScores" />
    </div>
}

@if (_loading)
{
    <p class="scores-switch__loading" role="status">Loading squad scores…</p>
}
else if (HasScores)
{
    <div hidden="@(IsScheduled && !ShowingScores)">
        <SquadScoresSection Scores="@_scores!" SelectedSquadId="@SquadId" IsUnfinished="@IsScheduled"
                            HideHeading="@IsScheduled" OnSquadSelected="SelectSquad" />
    </div>
}
else if (_failed)
{
    <p class="scores-switch__error" role="status">Squad scores could not be loaded.</p>
}
```

### `LanesAndScores.razor.cs`

```csharp
public sealed partial class LanesAndScores : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposed = new();
    private SquadScoresViewModel? _scores;
    private bool _failed;
    private bool _loading;
    private bool? _showScores;

    [Inject] private ApiExecutor ApiExecutor { get; set; } = default!;
    [Inject] private ITournamentsApi TournamentsApi { get; set; } = default!;
    [Inject] private IFeatureManager FeatureManager { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Parameter, EditorRequired] public string TournamentId { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string TournamentType { get; set; } = string.Empty;
    [Parameter, EditorRequired] public bool IsScheduled { get; set; }

    /// <summary>The squad named in the page's address, if any.</summary>
    [Parameter] public string? SquadId { get; set; }

    private bool HasScores => _scores is { HasScores: true };

    // Lane assignments first, unless the address names a squad.
    private bool ShowingScores => _showScores ?? SquadId is not null;

    protected override async Task OnInitializedAsync()
    {
        if (!await FeatureManager.IsEnabledAsync(FlagFor(TournamentType)))
        {
            return;
        }

        _loading = true;
        var result = await ApiExecutor.ExecuteAsync(
            "TournamentsApi",
            "ListSquadScores",
            ct => TournamentsApi.ListSquadScoresAsync(TournamentId, ct),
            _disposed.Token);

        _loading = false;
        _failed = result.IsError;
        if (!result.IsError)
        {
            _scores = result.Value.ToViewModel();
        }
    }

    public void Dispose()
    {
        _disposed.Cancel();
        _disposed.Dispose();
    }

    private void ShowLanes() => _showScores = false;

    private void ShowScores() => _showScores = true;

    private void SelectSquad(string squadId)
    {
        _showScores = true;
        Navigation.NavigateTo(Navigation.GetUriWithQueryParameter("squad", squadId), replace: true);
    }
}
```

### `SquadScoresSection.razor`

Parameters: `Scores`, `SelectedSquadId` (`string?`), `IsUnfinished`, `HideHeading`,
`OnSquadSelected` (`EventCallback<string>`).

```razor
<section class="scores" aria-labelledby="squad-scores-title">
    <h2 id="squad-scores-title" class="@(HideHeading ? "sr-only" : "scores__title")">Squad scores</h2>

    <div class="scores__picker" role="group" aria-label="Squad">
        @foreach (var squad in Scores.Squads)
        {
            <button type="button" @key="squad.Id" aria-pressed="@(squad == Selected ? "true" : "false")"
                    @onclick="() => OnSquadSelected.InvokeAsync(squad.Id)">@squad.Label</button>
        }
    </div>

    @if (!Selected.HasScores)
    {
        <p class="scores__note">No scores yet for this squad.</p>
    }
    else
    {
        <p class="scores__summary">
            @(Selected.Summary.Entries)@if (Selected.Summary.Spots is { } spots)
            {<text>, <strong>@spots</strong></text>}.
            @if (Selected.Summary.Advancing is { } advancing)
            {<text><strong>@advancing</strong> because of a tie at @Selected.CutScore.</text>}
        </p>
        @if (IsUnfinished)
        {
            <p class="scores__note">
                Only squad cuts show here. At large and side cuts are not on the website yet, so a score below the line
                may still advance.
            </p>
        }
        <p class="scores__key"><i class="scores__swatch" aria-hidden="true"></i>High Game</p>
        <SquadStandings Squad="@Selected" />
    }
</section>

@code {
    // The squad in the address, else the latest with scores.
    private SquadSheetViewModel Selected
        => Scores.Squads.FirstOrDefault(s => s.Id == SelectedSquadId)
            ?? Scores.Squads.Last(s => s.HasScores);
}
```

(Parameter declarations omitted; `Scores` and `OnSquadSelected` are `EditorRequired`.)

### `SquadStandings.razor`

Both layouts render; CSS shows one. `display: none` also hides the other from screen readers.

```razor
<div class="scores__table">
    <table>
        <caption class="sr-only">@Squad.Label scores</caption>
        <thead>
            <tr>
                <th scope="col" class="scores__name">Name</th>
                <th scope="col">+/−</th>
                @for (var game = 1; game <= Squad.GameCount; game++)
                {
                    <th scope="col">Game @game</th>
                }
                <th scope="col">Total</th>
            </tr>
        </thead>
        <tbody>
            @for (var i = 0; i < Squad.Finished.Count; i++)
            {
                @TableRow(Squad.Finished[i])
                @if (i == Squad.CutAfter)
                {
                    <tr class="scores__cut"><td colspan="@Columns"><span>Cut @Squad.CutScore</span></td></tr>
                }
            }
            @if (Squad.DidNotFinish.Count > 0)
            {
                <tr class="scores__group"><th scope="colgroup" colspan="@Columns">Did not finish</th></tr>
                @foreach (var row in Squad.DidNotFinish)
                {
                    @TableRow(row, "scores__dnf")
                }
            }
        </tbody>
    </table>
</div>

<ul class="scores__rows">
    @for (var i = 0; i < Squad.Finished.Count; i++)
    {
        @PhoneRow(Squad.Finished[i])
        @if (i == Squad.CutAfter)
        {
            <li class="scores__cut"><span>Cut @Squad.CutScore</span></li>
        }
    }
    @if (Squad.DidNotFinish.Count > 0)
    {
        <li class="scores__group">Did not finish</li>
        @foreach (var row in Squad.DidNotFinish)
        {
            @PhoneRow(row)
        }
    }
</ul>

@code {
    [Parameter, EditorRequired]
    public SquadSheetViewModel Squad { get; set; } = default!;

    private int Columns => Squad.GameCount + 3;

    private RenderFragment TableRow(ScoreRowViewModel row, string? css = null) => @<tr class="@css">
        <th scope="row" class="scores__name">@Name(row)</th>
        <td class="@row.OverUnderCss">@row.OverUnder</td>
        @foreach (var cell in row.Games)
        {
            <td class="@CellCss(cell)">@Score(cell)</td>
        }
        <td class="scores__total">@row.Total</td>
    </tr>;

    private RenderFragment PhoneRow(ScoreRowViewModel row) => @<li>
        @if (row.Total is null)
        {
            <div class="scores__head">@Name(row)</div>
        }
        else
        {
            <details>
                <summary class="scores__head">@Name(row)<span class="@row.OverUnderCss">@row.OverUnder</span></summary>
                <dl class="scores__games" style="@("--games:" + row.Games.Count.ToString(CultureInfo.InvariantCulture))">
                    @for (var g = 0; g < row.Games.Count; g++)
                    {
                        <div>
                            <dt>G@(g + 1)</dt>
                            <dd class="@CellCss(row.Games[g])">
                                @if (row.Games[g].Score is null)
                                {
                                    <span aria-hidden="true">–</span><span class="sr-only">no score</span>
                                }
                                else
                                {
                                    @Score(row.Games[g])
                                }
                            </dd>
                        </div>
                    }
                    <div>
                        <dt>Total</dt>
                        <dd class="scores__total">@row.Total</dd>
                    </div>
                </dl>
            </details>
        }
    </li>;

    private static RenderFragment Name(ScoreRowViewModel row) => @<span class="scores__bowler">
        @row.BowlerName
        @if (row.Badge is { } badge)
        {
            <span class="scores__badge" style="@("background:" + badge.Color)" title="@badge.Name">
                <span aria-hidden="true">@badge.Abbreviation</span><span class="sr-only">@badge.Name</span>
            </span>
        }
        @if (row.AdvancedOn is not null)
        {
            <span class="scores__advanced">@row.AdvancedOn</span>
        }
    </span>;

    // Color and underline are not enough on their own: say the same to a screen reader.
    private static RenderFragment Score(ScoreCellViewModel cell) => @<text>
        @cell.Score
        @if (cell.IsSquadHigh)
        {
            <span class="sr-only">, high game</span>
        }
        @if (cell.InBigBlock)
        {
            <span class="sr-only">, in a block of 800 or more</span>
        }
    </text>;

    private static string CellCss(ScoreCellViewModel cell)
    {
        var css = cell.IsPerfect ? "scores__perfect" : cell.IsSquadHigh ? "scores__high" : string.Empty;
        return cell.InBigBlock ? css + " scores__block" : css;
    }
}
```

### CSS

Port the rules in `docs/plans/mockups/squad-scores/shared.css` into `SquadScoresSection.razor.css`,
`SquadStandings.razor.css` and `LanesAndScores.razor.css`, with the site's tokens:

- `--panel`, `--text`, `--muted`, `--border`, `--soft` become `--neba-bg-panel`, `--neba-text`, `--neba-text-muted`,
  `--neba-border`, `--neba-surface-highest`.
- Define `--scores-high`, `--scores-high-text`, `--scores-block`, `--scores-plus`, `--scores-minus` on `.scores`, with
  the mockup's light values, and again under `.dark .scores`.
- Gold is `--neba-gold` with `--neba-on-gold` text. Badge text is `#1f2937` in both themes.
- Center the +/-, game and total columns; keep names left.
- The phone grid follows the number of games, not the mockup's fixed five:
  `grid-template-columns: repeat(var(--games), 1fr) 1.3fr`.
- Mockup selectors become these classes:

  | Mockup | Component |
  | --- | --- |
  | `.tag`, `.tag--SR` and so on | `.scores__badge` (color set inline) |
  | `.already` | `.scores__advanced` |
  | `tr.dnf td.name` | `.scores__dnf .scores__name` (muted) |
  | `button.top`, `li.open .games` | `summary` with its marker hidden and a chevron; `details[open]` |
  | `.switch button[aria-selected=true]` | `.scores-switch button[aria-pressed=true]` |
  | `.picker button[aria-selected=true]` | `.scores__picker button[aria-pressed=true]` |
  | `.key i.h` | `.scores__swatch` |
  | `.summary`, `.note`, `.key` | `.scores__summary`, `.scores__note`, `.scores__key` |
- Show `.scores__rows` and hide `.scores__table` at `max-width: 767px`. The table scrolls sideways if it must.
- `[hidden]` must win over any `display` set on the two wrappers in `LanesAndScores`.
- Give every button and `summary` a visible `:focus-visible` outline and a 2.75rem minimum height.

### Edits

`TournamentDetail.razor`: replace

```razor
@if (_model.IsScheduled)
{
    <LaneAssignments TournamentId="@_model.Id" />
}
```

with

```razor
<LanesAndScores TournamentId="@_model.Id" IsScheduled="@_model.IsScheduled" SquadId="@Squad" />
```

and add to `@code`:

```csharp
[SupplyParameterFromQuery(Name = "squad")]
public string? Squad { get; set; }
```

`LaneAssignments.razor(.cs)`: add `[Parameter] public bool HideHeading { get; set; }`; when true the `<h2>` gets
`class="sr-only"`. The help button and live status stay.

`Neba.Website.Server/appsettings.json` gets this section, and `appsettings.Development.json` the same with `true`:

```json
"FeatureManagement": {
  "SquadScores_Singles": true,
  "SquadScores_Doubles": false
}
```

`playwright.config.ts`: add `FeatureManagement__SquadScores_Singles=true` to the website's `webServer` command.

`tests/e2e/mock-api/mock-api-server.ts`: add `resolveSquadScoresRoute` for `/tournaments/{id}/squad-scores`, beside
`resolveLaneAssignmentsRoute`, returning no squads unless the test's tournament has some.

`docs/help/squad-scores.md` (new): how a bowler picks a squad and reads the list, the cut line, the highlights and the
did-not-finish group (`.claude/skills/help-documentation`). `find-your-lane.md` covers lanes only; link the two.

### Tests

- `LanesAndScoresTests` (bUnit): flag off calls no API; no squads; squads with no scores; load failure keeps lanes;
  loading line while the call runs; scheduled with scores shows the switch with lanes
  selected; `SquadId` set selects scores; finished shows scores only;
  `LaneAssignments` stays rendered when hidden; picking a squad puts it in the address.
- `SquadScoresSectionTests`: default squad, named squad, unknown squad id, no scores for a squad, note only while
  unfinished.
- `SquadStandingsTests`: cut line position, no line, badge, advanced mark, did not finish (row class), missing game on the phone, game
  count on the phone grid, no-score row does not open.
- `SquadScoresMappingExtensionsTests`: high game ties, 300, block at 799 and 800, incomplete block, +/- signs and even,
  summary with and without a tie and with no ratio, labels.
- `TournamentDetailTests`: register a strict `IFeatureManager` mock (off) in the constructor.
- Factories: `SquadScoresViewModelFactory`, `SquadSheetViewModelFactory`, `SquadSummaryViewModelFactory`, `ScoreRowViewModelFactory`.
- Playwright `SquadScores.spec.ts`: pick a squad and reload, the address keeps it and the scroll position does not jump;
  phone row opens; switch keeps a lane search; dark and light.

### Not checked

- Nothing here has been compiled.
- `NavigateTo` with a new query keeps this component's state: `SquadScores.spec.ts` picks a squad and then finds the
  lane search still there.

### Mockups

`docs/plans/mockups/squad-scores/tournament-page.html`, with switches for tournament state, width and theme. Names and
scores are made up. Chosen 2026-12-27 from three layouts (stacked, a switch, one squad picker).

- Mid-tournament: a switch, **Lane assignments** first, then **Squad scores**. Lane assignments is selected, unless the
  address names a squad. With the switch showing, each section's heading is visually hidden.
- Desktop: games, total and +/- centered; name left.
- Phone: a row shows name, side cut badge and +/-. Opening it shows the games and total, with highlights. A bowler with
  no scores does not open. This follows the site's tap-to-expand rule, with total moved into the opened part.
- Side cut badge after the name, filled with the side cut's own color and dark letters, with the side cut's name for
  screen readers.
- Key above the list: **High Game** only. No key for 300, the 800 block or the side cuts.

## Commit plan

Work in this order. Each commit builds and passes its own tests. Tick each box as it lands.

- [x] **1. Plan squad scores and cut lines**
      `docs/plans/squad-scores.md`, `docs/plans/mockups/squad-scores/`.
      So the work starts from a reviewed design.
- [x] **2. Store squad cut settings and side cut abbreviations**
      `Tournament`, `TournamentErrors`, `SideCut`, both entity configurations, migration `AddSquadCutSettings`,
      `TournamentFactory`, `SideCutFactory`, `data-migration/Website Port.linq` (its side cuts need the value), domain and
      migration tests.
      Schema first: everything after reads these columns.
- [x] **3. Add the squad cut calculator**
      `Features/Tournaments/Domain/SquadCuts/`, `TournamentType.ShowsSquadScores`, their factories and unit tests.
      Every cut rule in one place, proven without a database.
- [x] **4. Read squad cut settings from the management software**
      `LegacySquadSettings`, `NewTournament.cs`, `SyncSquadScores.cs` (settings only), sync job tests.
      New and re-imported tournaments get their numbers.
- [x] **5. Keep the website's scores when the software has none**
      `SyncSquadScores.cs` and its tests.
      Completing a tournament deletes its scores there, so a re-send must not erase ours.
- [x] **6. List a tournament's squad scores**
      `Features/Tournaments/ListSquadScores/`, `Neba.Api.Contracts/Tournaments/ListSquadScores/`, `ITournamentsApi`,
      DTO and response factories, handler, endpoint and validator tests.
      The API lands before any page asks for it.
- [x] **7. Mock squad scores for browser tests**
      `tests/e2e/mock-api/mock-api-server.ts`, `playwright.config.ts`.
      The page's new request has an answer before the page makes it.
- [x] **8. Let the lane list hide its heading**
      `LaneAssignments.razor`, `LaneAssignments.razor.cs`, its tests.
      The switch already names the section.
- [x] **9. Add the squad score view models and mapping**
      `Detail/Scores/` view models and `SquadScoresMappingExtensions`, their factories and tests.
      Highlights, +/- and the cut line position are settled apart from markup.
- [x] **10. Show squad scores on the tournament page**
      `LanesAndScores`, `SquadScoresSection`, `SquadStandings` with their CSS, `TournamentDetail.razor`, both website
      settings files, bUnit tests.
      The feature, off by default.
- [x] **11. Test squad scores in the browser**
      `tests/e2e/SquadScores.spec.ts`.
      Proves the squad in the address, the phone rows and the switch in a real browser.
- [x] **12. Add the squad cut scripts and go-live steps**
      `data-migration/v1.6.0- Squad Cut Settings.linq`, `data-migration/v1.6.0- Squad Cut Check.linq`,
      `docs/go-live/v1.6.0.md`.
      Past tournaments get their numbers and the lines get checked before the flag goes on.
- [x] **13. Document squad cuts**
      `docs/ubiquitous-language.md`, `docs/design/tournament-portal/README.md`, `docs/help/squad-scores.md`.
      Records the terms, the answered design questions and the Tournament of Champions change.
- [x] **14. Run dotnet format**
      Run `dotnet format` at the repo root and commit what it changed, by name. If nothing changed, tick the box without
      committing.
