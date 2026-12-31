# Tournament Portal: lineage statement for the center

Issue #316. A portal page that works out what NEBA owes the bowling center for games bowled, prints it as a PDF, and
keeps the official figures. **Lineage** is both the price of one game for one bowler and the total owed (D-60).

## Implementing this plan

This file is the whole task. It is about 2,500 lines: **do not read it all at once**.

**Read first, in order:** this section; "Decisions locked in during scoping" (its "Flow" entry is the confirmed UI
flow); "Commit plan". Then, for each commit, only the sections in the table below.

**When two parts disagree:** decisions, then the notes under a code block, then the code, then #316 and the design
guide. The repo wins over the plan on a name that does not match; fix the plan when you find one.

**State of the drafts:** nothing has been compiled or run. Usings and XML comments are left out. Some bodies are
described, not written: `LineageWriter.UploadAsync`, parts of the endpoints and validators, the tail of
`LineagePage.razor.cs`, the PDF endpoint. Each names the file to copy. The type names they lean on were checked against
the repo on 2026-12-31.

**For each commit**
1. Read its entry and sections.
2. Make the changes yourself.
3. `dotnet build`, then only that area's tests:
   - commits 2 to 8: `dotnet test --filter-class "*Lineage*"` (integration tests need Docker). Commit 5:
     `dotnet test --filter-class "*SecurityRoleSeeder*"`. A project with no matching test exits 8; read each
     project's line.
   - commits 10 and 11: the same filter, plus `--filter-class "*TournamentArea*"`.
   - commit 12: `npm run test:e2e -- PortalLineage`.
4. Fix failures. Update the plan if the code drifted.
5. Stage files by name, commit with the subject and the session's attribution lines, tick the box.

Run the full suite once, at the end.

**Do not**
- Spawn subagents to build it.
- Add a feature flag, or a database lock beyond the keyed lock shown.
- Add Humanizer to `Neba.Api`.
- Block tournament completion (#374), pay the center, or bring over team match play.
- Try to make the figures match the workbook or #316's October numbers.
- Change `nebamgmt-v3`.

**Before specific commits**
- Commit 4: follow `.claude/skills/add-ef-migration`; register the ID converter first.
- Commit 13: commit the script with every `Lineage: null`. The product owner holds the amounts and runs it.
- Commit 14: the help screenshots need the app running (`aspire start`).

**Commit to section map**

| Commit | Sections |
| --- | --- |
| 1 | none: add the plan and mockups |
| 2 | Phase 1 Domain (`Lineage/` blocks and their notes); Tests (`LineageCalculatorTests`) |
| 3 | Phase 1 Domain (the other blocks); Tests (`TournamentLineageTests`) |
| 4 | Phase 1 Database |
| 5 | Phase 1 Authorization; Tests (authorization and seeder) |
| 6 | Phase 1 "Reader and report" except `LineageWriter` (register the reader only) |
| 7 | Phase 1 "Use cases" and "Contracts": the get and set parts |
| 8 | Phase 1 `LineageWriter`; "Use cases" and "Contracts": the print and official parts |
| 9 | Phase 1 Contracts; Phase 2 Tests (e2e row) |
| 10 | Phase 2 `LineageView`, page, `LineageStatement`, `LineageSquads`, Styles, Wiring (not `MapLineagePdf`), Tests |
| 11 | Phase 2 page buttons and warning, `LineageOfficial`, `LineagePdfEndpoint`, Wiring (`MapLineagePdf`), Tests |
| 12 | Phase 2 Tests (e2e row) |
| 13 | Phase 1 "Past tournaments" |
| 14 | Phase 2 Docs |
| 15 | Commit plan entry 15 |

**Mockups:** `docs/plans/mockups/tournament-lineage-statement/`. `option-1.html` is chosen; commits 10 and 11 follow
it. Options 2 and 3 were rejected.

**Progress:** tick the boxes in "Commit plan"; resume at the first unticked one.

## Decisions locked in during scoping

Dates are 2026-12-31 unless said otherwise. "Supersedes" marks a departure from #316 or the design guide.

**Games**
- A squad with scores bills the games actually scored, so games not finished drop out by themselves.
- A squad with no scores yet bills paid entries × games per squad. Reservations do not count (D-56).
  **Supersedes** #316, which has no projected figure.
- A squad that is only partly imported (no bowler has every game) is still projected, except in a truncated event,
  where it bills the games scored (product owner, 2026-12-31). Baker has no scores, so it still bills every squad.
- Before the finals are bowled, finals games are projected from the finalist count: 2 × (finalists − 1), or
  4 × (finalists − 1) for the Tournament of Champions (two-game matches). **Supersedes** #316.
- The Masters is double elimination, which that formula does not fit, so its finals games are typed until match play
  settles them.
- Finals games bowled come from match play. Roll-offs and forfeits are not billed.
- Where the website cannot work out finals games (team events, whose match play never comes over; types with no finals
  cut rule and no match play yet; the Masters; a truncated event with no finals game on the website), the Tournament
  Director types the number. **Supersedes** #316's and D-59's
  "nobody types them". Match play that does come over replaces a typed number.
- A truncated tournament bills only the finals games actually bowled.

**What the statement shows** (supersedes #316's shorter list)
- Entries, qualifying games per squad, less games not finished, plus finals games, total games, lineage rate,
  lineage, less trophy donation, total to the center.
- An entry is one paying bowler, as everywhere else (30 entries in a trios is 10 teams).
- Games not finished = entries × games per squad − games scored. Nobody types it.

**Baker**
- A Baker statement shows a Teams line, so the center can check the sum. Teams round up squad by squad.
- A Baker game is one team of five sharing one line. Qualifying games = entries ÷ 5 × games per squad, from entries
  only, never from score rows. **Supersedes** #316's "counts games for each bowler" for Baker alone.
- Doubles and trios count each bowler's games.
- A Baker squad counts as bowled once its start time passes, since there are no Baker scores. Agreed for now.
- **1.7.0** adds Baker scores, which gives Baker tournaments and Baker finals (doubles) a place to be counted. Until
  then a team event's typed finals number is the number of games billed, so one Baker game is one.

**Money**
- The rate is per tournament with no default. The trophy donation shows $50 until changed, and can be cleared.
- Money is `decimal`, exact to the cent.

**Official statement**
- Two ways to print. **Print estimate**: any time, marked "Estimate" while figures are projected, stores nothing.
  **Make official**: any time a rate is set and every figure is known (games per squad, finals games); stores the figures, saves the PDF as a staff-only artifact with no
  "Estimate" mark. Making it official again replaces both.
- Making it official while figures are still projected needs an explicit warning the person accepts.
- Stored figures do not change when scores or match play change. The page says when the live count differs.
- The official statement must be saved before a tournament can be completed. This is noted on #374
  (comment of 2026-12-31) and is not built here.

**Past 2026 tournaments**
- A LINQPad script loads them. The product owner enters the lineage before the donation, and the donation separately; the script works
  out total games as lineage / rate, then the breakdown, from the website's scores and match play.
- A row that does not balance is not written until the product owner confirms the difference (games not finished) or
  corrects a figure. Stored as official figures with no PDF.

**Access**
- One new permission, `Tournaments.ManageLineage` ("Manage Lineage"), for Admin, Webmaster, Manager and Tournament
  Director. No new role. It covers viewing, setting the amounts, printing and making official.

**Targets** (confirmed)
- Exact to the cent. No caching. Last save of the amounts wins. No personal data. An error, never a partial total,
  when data cannot be read. The saved PDF follows the tournament artifact rules.

**Flow** (confirmed)
- One page, `/tournaments/{id}/portal/lineage`, under Money beside Fines: amounts, statement, games by squad, an
  "Estimate" or "Final" label, Print estimate, Make official. Games by squad always show on screen and print only
  when asked.
- **Final** means every squad is bowled and finals games are bowled or typed. Anything else is **Estimate**.

**Defaults taken** (correct any)
- The amount owed never goes below $0, even if the donation is larger than the lineage.
- A cancelled tournament has no statement.
- A Baker squad whose entries do not divide by 5 rounds the team count up.
- Staff can change the saved artifact's audience like any other file; nothing forces it to stay staff only.
- No feature flag.
- In a truncated event where some squads have scores, a squad with none bills nothing. With no scores on any squad,
  every squad stays projected, since the website may simply not have them.
- The official PDF says "Finals games (32 finalists)" and marks no squad, so nothing on it says "projected".

**Open**
- **Total games and donation** for each 2026 tournament (product owner to supply).

## The workbook this replaces

The product owner shared the Tournament Director's lineage tab on 2026-12-31. It works out, for one tournament:
entries × qualifying games, minus games not finished (typed), plus finals games (typed) = total games; × rate =
lineage; minus a $50 trophy donation (yes or no) = total to center.

Its finals table: 32 finalists = 62 games, 40 = 86, 48 = 94, 56 = 110, 64 = 126.

The product owner said on 2026-12-31 that the workbook and #316's October figures are a **guide to what is captured
and what the center is shown**, not numbers to match. (The tab shows 712 games for October 17-18 against #316's 752,
and 86 finals games for 40 finalists against 78 by formula. Neither needs settling.) **Supersedes** #316's "Done when"
figure.

## Phase 1: API

Code draft. Never compiled. Paths are under `src/Neba.Api/` unless they start with `src/`, `tests/`, `docs/` or
`data-migration/`. Usings and XML comments on public members are left out; add them.

### Domain (`Features/Tournaments/Domain/`)

`TournamentLineageId.cs`

```csharp
[StronglyTypedId("ulid-full")]
public readonly partial struct TournamentLineageId;
```

`TournamentLineage.cs`

```csharp
public sealed class TournamentLineage : AggregateRoot
{
    public const decimal DefaultTrophyDonation = 50m;
    public const decimal MaximumRate = 99.99m;
    public const decimal MaximumDonation = 9999.99m;
    public const int MaximumFinalsGames = 999;

    private TournamentLineage() { }

    public TournamentLineageId Id { get; private init; }
    public TournamentId TournamentId { get; private init; }
    public decimal? LineageRate { get; private set; }
    public decimal? TrophyDonation { get; private set; }
    public int? TypedFinalsGames { get; private set; }
    public LineageFigures? Official { get; private set; }

    public static TournamentLineage Create(TournamentId tournamentId)
        => new()
        {
            Id = TournamentLineageId.New(),
            TournamentId = tournamentId,
            TrophyDonation = DefaultTrophyDonation
        };

    internal ErrorOr<Updated> SetAmounts(
        decimal? rate, decimal? donation, int? typedFinalsGames, bool canTypeFinalsGames)
    {
        if (rate is <= 0 or > MaximumRate)
        {
            return TournamentLineageErrors.RateOutOfRange;
        }

        if (donation is < 0 or > MaximumDonation)
        {
            return TournamentLineageErrors.DonationOutOfRange;
        }

        if (typedFinalsGames is < 0 or > MaximumFinalsGames)
        {
            return TournamentLineageErrors.FinalsGamesOutOfRange;
        }

        // The page sends back what is stored, so only a new number is refused. Clearing is always allowed.
        if (typedFinalsGames is not null && typedFinalsGames != TypedFinalsGames && !canTypeFinalsGames)
        {
            return TournamentLineageErrors.FinalsGamesNotTyped;
        }

        (LineageRate, TrophyDonation, TypedFinalsGames) = (rate, donation, typedFinalsGames);
        return Result.Updated;
    }

    // The figures without their file. The writer needs them to print before anything is recorded.
    internal ErrorOr<LineageFigures> PrepareOfficial(LineageGames games, bool acceptsProjected, DateTimeOffset now)
    {
        if (LineageRate is not { } rate)
        {
            return TournamentLineageErrors.NoRate;
        }

        if (games.QualifyingGames is not { } qualifying)
        {
            return TournamentLineageErrors.SquadGamesUnknown;
        }

        if (games.FinalsGames is not { } finals)
        {
            return TournamentLineageErrors.FinalsGamesUnknown;
        }

        return !games.IsFinal && !acceptsProjected
            ? TournamentLineageErrors.ProjectedNotAccepted
            : new LineageFigures
            {
                Entries = games.Entries,
                GamesPerSquad = games.GamesPerSquad,
                GamesNotFinished = games.GamesNotFinished,
                QualifyingGames = qualifying,
                FinalsGames = finals,
                TotalGames = qualifying + finals,
                Rate = rate,
                TrophyDonation = TrophyDonation,
                IncludesProjection = !games.IsFinal,
                MadeAtUtc = now
            };
    }

    internal void RecordOfficial(LineageFigures figures, TournamentArtifactId artifactId)
        => Official = figures with { ArtifactId = artifactId };
}
```

`LineageFigures.cs`

```csharp
public sealed record LineageFigures
{
    public required int Entries { get; init; }
    public int? GamesPerSquad { get; init; }             // Null when the squads differ.
    public required int GamesNotFinished { get; init; }
    public required int QualifyingGames { get; init; }
    public required int FinalsGames { get; init; }
    public required int TotalGames { get; init; }
    public required decimal Rate { get; init; }
    public decimal? TrophyDonation { get; init; }
    public bool IncludesProjection { get; init; }
    public required DateTimeOffset MadeAtUtc { get; init; }
    public TournamentArtifactId? ArtifactId { get; init; }

    public decimal Lineage => AmountFor(TotalGames, Rate);
    public decimal AmountOwed => Owed(Lineage, TrophyDonation);

    public static decimal AmountFor(int games, decimal rate) => games * rate;
    public static decimal Owed(decimal lineage, decimal? donation) => Math.Max(lineage - (donation ?? 0m), 0m);
}
```

`TournamentLineageErrors.cs`

```csharp
internal static class TournamentLineageErrors
{
    public static readonly Error Cancelled = Error.Conflict(
        "TournamentLineage.Cancelled", "A cancelled tournament has no lineage statement.");
    public static readonly Error NoRate = Error.Conflict(
        "TournamentLineage.NoRate", "Set the lineage rate first.");
    public static readonly Error SquadGamesUnknown = Error.Conflict(
        "TournamentLineage.SquadGamesUnknown", "The tournament has no number of games per squad.");
    public static readonly Error FinalsGamesUnknown = Error.Conflict(
        "TournamentLineage.FinalsGamesUnknown", "Enter the finals games first.");
    public static readonly Error ProjectedNotAccepted = Error.Conflict(
        "TournamentLineage.ProjectedNotAccepted", "The figures still include projected games.");
    public static readonly Error FinalsGamesNotTyped = Error.Conflict(
        "TournamentLineage.FinalsGamesNotTyped", "The finals games are worked out for this tournament.");
    public static readonly Error Busy = Error.Conflict(
        "TournamentLineage.Busy", "Someone else is saving this statement. Try again.");
    public static readonly Error RateOutOfRange = Error.Validation(
        "TournamentLineage.RateOutOfRange", "The rate must be above $0 and at most $99.99.");
    public static readonly Error DonationOutOfRange = Error.Validation(
        "TournamentLineage.DonationOutOfRange", "The donation must be from $0 to $9,999.99.");
    public static readonly Error FinalsGamesOutOfRange = Error.Validation(
        "TournamentLineage.FinalsGamesOutOfRange", "Finals games must be from 0 to 999.");
}
```

`Lineage/LineageFacts.cs`

```csharp
namespace Neba.Api.Features.Tournaments.Domain.Lineage;

internal enum LineageSource { Bowled, Projected, Typed, Unknown }

internal sealed record LineageSquadFacts(
    SquadId SquadId,
    DateTimeOffset BowlingDateTimeUtc,
    IReadOnlyCollection<Ulid> PaidBowlers,
    IReadOnlyCollection<CompetitorGames> Scored);

/// <param name="BowledGames">Match play game scores. Forfeits and roll-offs have none.</param>
/// <param name="IsDecided">No match is left to decide who wins.</param>
/// <param name="IsMissingScores">Someone who had to bowl has no score.</param>
/// <param name="FinalistCount">Null when neither match play nor the cut rules say.</param>
internal sealed record LineageFinalsFacts(int BowledGames, bool IsDecided, bool IsMissingScores, int? FinalistCount);

internal sealed record LineageFacts(
    TournamentType TournamentType,
    TournamentStatus Status,
    short? GamesPerSquad,
    IReadOnlyList<LineageSquadFacts> Squads,
    LineageFinalsFacts Finals,
    int? TypedFinalsGames,
    DateTimeOffset Now);
```

`Lineage/LineageGames.cs`

```csharp
internal sealed record LineageSquadGames(
    SquadId SquadId, DateTimeOffset StartsAtUtc, int Entries, int? GamesPerSquad, int GamesNotFinished,
    int? Games, LineageSource Source, int? Teams = null);

internal sealed record LineageGames(
    IReadOnlyList<LineageSquadGames> Squads, int? FinalsGames, LineageSource FinalsSource, bool CanTypeFinalsGames,
    int? FinalistCount)
{
    public int Entries => Squads.Sum(s => s.Entries);

    // One number for the statement; null when the squads differ.
    public int? GamesPerSquad
        => Squads.Select(s => s.GamesPerSquad).Distinct().ToList() is [var only] ? only : null;

    // Baker only.
    public int? Teams => Squads.Any(s => s.Teams is not null) ? Squads.Sum(s => s.Teams ?? 0) : null;

    public int GamesNotFinished => Squads.Sum(s => s.GamesNotFinished);

    public int? QualifyingGames => Squads.Any(s => s.Games is null) ? null : Squads.Sum(s => s.Games!.Value);

    public int? TotalGames => QualifyingGames + FinalsGames;

    public bool IsFinal
        => Squads.Count > 0
            && Squads.All(s => s.Source == LineageSource.Bowled)
            && FinalsSource is LineageSource.Bowled or LineageSource.Typed;
}
```

`Lineage/LineageCalculator.cs`

```csharp
internal static class LineageCalculator
{
    public static LineageGames Calculate(LineageFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var squads = facts.Squads.Select(squad => Squad(facts, squad)).ToList();
        var (games, source, canType) = Finals(facts);

        // Said only when the finals games come from it.
        var finalists = source == LineageSource.Projected ? facts.Finals.FinalistCount : null;

        return new(squads, games, source, canType, finalists);
    }

    private static LineageSquadGames Squad(LineageFacts facts, LineageSquadFacts squad)
    {
        var started = squad.BowlingDateTimeUtc <= facts.Now;
        var entries = squad.PaidBowlers.Union(squad.Scored.Select(c => c.CompetitorId)).Count();
        int? perSquad = (int?)facts.GamesPerSquad
            ?? (squad.Scored.Count > 0 ? squad.Scored.Max(c => c.Games.Count) : (int?)null);

        LineageSquadGames Row(int count, int notFinished, int? games, LineageSource source)
            => new(squad.SquadId, squad.BowlingDateTimeUtc, count, perSquad, notFinished, games, source);

        // Cut short: a squad with no scores did not bowl, so long as the website has scores for another.
        if (facts.Status == TournamentStatus.Truncated && squad.Scored.Count == 0
            && facts.Squads.Any(other => other.Scored.Count > 0))
        {
            return Row(0, 0, 0, LineageSource.Bowled);
        }

        // A Baker game is one team on one line, so it comes from entries and never from score rows.
        if (facts.TournamentType == TournamentType.Baker)
        {
            var teams = (int)Math.Ceiling(squad.PaidBowlers.Count / (decimal)facts.TournamentType.TeamSize);

            return Row(squad.PaidBowlers.Count, 0, teams * perSquad,
                started ? LineageSource.Bowled : LineageSource.Projected) with { Teams = teams };
        }

        // Partly imported (nobody has every game) is still projected.
        if (squad.Scored.Count > 0 && squad.Scored.Any(c => c.Games.Count >= perSquad))
        {
            var bowled = squad.Scored.Sum(c => c.Games.Count);

            return Row(entries, Math.Max((entries * perSquad!.Value) - bowled, 0), bowled, LineageSource.Bowled);
        }

        return entries == 0 && started
            ? Row(0, 0, 0, LineageSource.Bowled)
            : Row(entries, 0, entries * perSquad, LineageSource.Projected);
    }

    private static (int? Games, LineageSource Source, bool CanType) Finals(LineageFacts facts)
    {
        var finals = facts.Finals;

        // Cut short: only what was bowled counts, so nothing is projected. With none on the website (a team event, or
        // match play that never synced) a person types the number, 0 included.
        if (facts.Status == TournamentStatus.Truncated)
        {
            return finals.BowledGames > 0 && facts.TournamentType.TeamSize == 1
                ? (finals.BowledGames, LineageSource.Bowled, false)
                : (facts.TypedFinalsGames, facts.TypedFinalsGames is null ? LineageSource.Unknown : LineageSource.Typed, true);
        }

        if (finals is { IsDecided: true, IsMissingScores: false, BowledGames: > 0 })
        {
            return (finals.BowledGames, LineageSource.Bowled, false);
        }

        var canType = finals.FinalistCount is null
            || facts.Status != TournamentStatus.Scheduled
            || (finals.IsDecided && finals.IsMissingScores);

        if (canType && facts.TypedFinalsGames is { } typed)
        {
            return (typed, LineageSource.Typed, true);
        }

        return finals.FinalistCount is { } count
            ? (Projected(facts.TournamentType, count), LineageSource.Projected, canType)
            : (null, LineageSource.Unknown, true);
    }

    // Single elimination and eliminator alike: two bowlers' games for each one who goes out.
    private static int Projected(TournamentType type, int finalists)
        => Math.Max(finalists - 1, 0) * (type == TournamentType.TournamentOfChampions ? 4 : 2);
}
```

Note: `canType` uses `!= Scheduled` so a completed tournament with no match play can be typed.

Note on the Masters: if the winners bracket winner loses the `Final` match, a second match is played (Losers side,
round 7). The reader does not call it decided until that one has a winner, and gives no finalist count.

### Reader and report (`Features/Tournaments/`)

`LineageLock.cs`

```csharp
internal static class LineageLock
{
    public static string Key(TournamentId id) => $"lineage:{id}";
}
```

`LineageReader.cs`

```csharp
internal sealed record LineageReading(DateOnly StartDate, DateOnly EndDate, LineageGames Games);

internal sealed class LineageReader(AppDbContext appDbContext, FinalsCutReader cutReader, TimeProvider timeProvider)
{
    // The Masters' second final, as LegacyMatchPlayBuilder numbers it.
    private const int SecondFinalRound = 7;

    private readonly QualifyingFieldReader _fieldReader = new(appDbContext);

    public async Task<ErrorOr<LineageReading>> ReadAsync(
        TournamentId id, int? typedFinalsGames, CancellationToken cancellationToken)
    {
        var found = await _fieldReader.ReadTournamentAsync(id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors;
        }

        var tournament = found.Value;
        if (tournament.Status == TournamentStatus.Cancelled)
        {
            return TournamentLineageErrors.Cancelled;
        }

        var endDate = await appDbContext.Tournaments
            .Where(t => t.Id == id)
            .Select(t => t.EndDate)
            .SingleAsync(cancellationToken);

        var field = await _fieldReader.ReadFieldAsync(tournament, cancellationToken);

        var squads = tournament.Squads
            .Select((squad, i) => new LineageSquadFacts(
                squad.Id, squad.BowlingDateTimeUtc, field.Squads[i].PaidCompetitors, field.Squads[i].Scored))
            .ToList();

        var games = LineageCalculator.Calculate(new LineageFacts(
            tournament.TournamentType,
            tournament.Status,
            tournament.GamesPerSquad,
            squads,
            await ReadFinalsAsync(tournament, field, cancellationToken),
            typedFinalsGames,
            timeProvider.GetUtcNow()));

        return new LineageReading(tournament.StartDate, endDate, games);
    }

    private async Task<LineageFinalsFacts> ReadFinalsAsync(
        QualifyingTournament tournament, QualifyingField field, CancellationToken cancellationToken)
    {
        var matches = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == tournament.Id)
            .SelectMany(t => t.Matches)
            .Select(m => new
            {
                m.BracketSide,
                m.Round,
                Competitors = m.Competitors
                    .Select(c => new { c.TournamentFinalistId, c.Won, c.Forfeited, Games = c.Scores.Count })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var finalists = await appDbContext.Tournaments
            .Where(t => t.Id == tournament.Id)
            .SelectMany(t => t.Finalists)
            .CountAsync(cancellationToken);

        var bowled = matches.Sum(m => m.Competitors.Sum(c => c.Games));
        Ulid? Winner(MatchBracketSide? side, int round) => matches
            .Where(m => m.BracketSide == side && m.Round == round)
            .SelectMany(m => m.Competitors)
            .Where(c => c.Won)
            .Select(c => (Ulid?)c.TournamentFinalistId.Value)
            .FirstOrDefault();

        bool decided;
        if (matches.All(m => m.BracketSide is null))
        {
            decided = matches.Any(m => m.Round == 2 && m.Competitors.Any(c => c.Won));
        }
        else
        {
            // Double elimination: the winners bracket winner must lose twice.
            var final = matches
                .Where(m => m.BracketSide == MatchBracketSide.Final)
                .SelectMany(m => m.Competitors)
                .FirstOrDefault(c => c.Won)?.TournamentFinalistId.Value;
            var winnersRound = matches
                .Where(m => m.BracketSide == MatchBracketSide.Winners)
                .Select(m => (int)m.Round)
                .DefaultIfEmpty()
                .Max();

            decided = final is not null
                && (final == Winner(MatchBracketSide.Winners, winnersRound)
                    || Winner(MatchBracketSide.Losers, SecondFinalRound) is not null);
        }

        // A walkover's winner need not bowl.
        var missing = matches.Any(m => m.Competitors.Any(c => !c.Forfeited && c.Games == 0
            && !m.Competitors.All(other => other == c || other.Forfeited)));

        return new(bowled, decided, missing, await FinalistCountAsync(
            tournament, field, matches.Select(m => (m.BracketSide, (int)m.Round)).ToList(), finalists,
            cancellationToken));
    }

    private async Task<int?> FinalistCountAsync(
        QualifyingTournament tournament, QualifyingField field,
        IReadOnlyList<(MatchBracketSide? Side, int Round)> matches, int finalists,
        CancellationToken cancellationToken)
    {
        // Double elimination is not two games for each one out, so it has no projection, before match play or after.
        if (tournament.TournamentType == TournamentType.Masters || matches.Any(m => m.Side is not null))
        {
            return null;
        }

        // The bracket staff actually drew, once every bye has been seen.
        var size = matches.Count == 0 ? 0 : matches.Max(m => m.Round);
        if (BracketLayout.IsSupportedFieldSize(size) && finalists >= size)
        {
            return size;
        }

        // The cut calculator has no team version.
        if (tournament.TournamentType.TeamSize > 1)
        {
            return null;
        }

        var sideCuts = await _fieldReader.ReadSideCutsAsync(tournament, cancellationToken);
        var cut = await cutReader.ReadAsync(tournament, field, sideCuts, cancellationToken);

        return cut.IsError ? null : cut.Value.Cut.FinalistCount;
    }
}
```

`LineageReports/LineageSheet.cs` and `LineageDocument.cs`

```csharp
internal sealed record LineageSheetSquad(
    DateTimeOffset StartsAt, int Entries, int? GamesPerSquad, int GamesNotFinished, int? Games, bool IsProjected);

internal sealed record LineageSheet
{
    public required string TournamentName { get; init; }
    public required string? BowlingCenterName { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
    public required byte[]? Logo { get; init; }
    public required DateTimeOffset PrintedAt { get; init; }
    public required bool IsEstimate { get; init; }
    public required int Entries { get; init; }
    public required int? Teams { get; init; }              // Baker only.
    public required int? GamesPerSquad { get; init; }
    public required int GamesNotFinished { get; init; }
    public required int? QualifyingGames { get; init; }
    public required int? FinalsGames { get; init; }
    public required int? FinalistCount { get; init; }      // Set only when the finals games are projected.
    public required decimal? Rate { get; init; }
    public required decimal? TrophyDonation { get; init; }

    /// <summary>Empty when games by squad are not asked for.</summary>
    public required IReadOnlyList<LineageSheetSquad> Squads { get; init; }
}

internal static class LineageDocument
{
    public static byte[] Generate(LineageSheet sheet) => Build(sheet).GeneratePdf();

    internal static IDocument Build(LineageSheet sheet)
        => ReportDocument.Create(
            new ReportHeading(
                sheet.TournamentName, Subtitle(sheet), sheet.Logo, sheet.PrintedAt,
                Version: sheet.IsEstimate ? "Estimate" : null),
            content => content.Column(column =>
            {
                column.Item().AlignCenter().Width(320).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.ConstantColumn(110);
                    });

                    foreach (var (label, value, bold) in Lines(sheet))
                    {
                        var name = table.Cell().BorderBottom(0.5f).PaddingVertical(3).Text(label);
                        var amount = table.Cell().BorderBottom(0.5f).PaddingVertical(3).AlignRight().Text(value);
                        if (bold)
                        {
                            name.Bold();
                            amount.Bold();
                        }
                    }
                });

                if (sheet.Squads.Count > 0)
                {
                    column.Item().PaddingTop(16).Element(container => SquadTable(container, sheet.Squads));
                }
            }));

    internal static string Subtitle(LineageSheet sheet)
    {
        var culture = ReportDocument.Culture;
        var dates = sheet.StartDate == sheet.EndDate
            ? sheet.EndDate.ToString("MMMM d, yyyy", culture)
            : $"{sheet.StartDate.ToString("MMMM d", culture)} - {sheet.EndDate.ToString("MMMM d, yyyy", culture)}";
        string?[] parts = [sheet.BowlingCenterName, dates, "Lineage Statement"];

        return string.Join(" - ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    // Unknown figures print as a dash, and money waits for a rate.
    internal static IReadOnlyList<(string Label, string Value, bool Bold)> Lines(LineageSheet sheet)
    {
        static string Count(int? value) => value?.ToString("N0", ReportDocument.Culture) ?? "\u2013";
        static string Money(decimal? value) => value?.ToString("C2", ReportDocument.Culture) ?? "\u2013";

        var total = sheet.QualifyingGames + sheet.FinalsGames;
        decimal? lineage = total is { } games && sheet.Rate is { } rate
            ? LineageFigures.AmountFor(games, rate)
            : null;
        decimal? owed = lineage is { } amount ? LineageFigures.Owed(amount, sheet.TrophyDonation) : null;

        List<(string, string, bool)> lines =
        [
            ("Entries", Count(sheet.Entries), false),
            ("Qualifying games per squad", Count(sheet.GamesPerSquad), false),
            ("Less games not finished", Count(sheet.GamesNotFinished), false),
            ("Qualifying games", Count(sheet.QualifyingGames), false),
            // Humanizer is for the UI project only. A projected field is never one bowler.
            (sheet.FinalistCount is { } finalists
                ? $"Finals games ({(sheet.IsEstimate ? "projected, " : "")}{finalists} finalists)"
                : "Finals games", Count(sheet.FinalsGames), false),
            ("Total games", Count(total), true),
            ("Lineage rate", Money(sheet.Rate), false),
            ("Lineage", Money(lineage), false),
            ("Less trophy donation", Money(sheet.TrophyDonation), false),
            ("Total to center", Money(owed), true)
        ];

        if (sheet.Teams is { } teams)
        {
            lines.Insert(1, ("Teams", Count(teams), false));
        }

        return lines;
    }

    private static void SquadTable(IContainer container, IReadOnlyList<LineageSheetSquad> squads)
        => container.Column(column =>
        {
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    for (var i = 0; i < 4; i++)
                    {
                        columns.RelativeColumn();
                    }
                });

                foreach (var title in (string[])["Squad", "Entries", "Games per squad", "Not finished", "Games"])
                {
                    table.Cell().BorderBottom(1).PaddingVertical(2).Text(title).Bold();
                }

                foreach (var squad in squads)
                {
                    string[] cells =
                    [
                        squad.StartsAt.ToString("ddd h:mm tt", ReportDocument.Culture),
                        squad.Entries.ToString("N0", ReportDocument.Culture),
                        squad.GamesPerSquad?.ToString("N0", ReportDocument.Culture) ?? "\u2013",
                        squad.GamesNotFinished.ToString("N0", ReportDocument.Culture),
                        (squad.Games?.ToString("N0", ReportDocument.Culture) ?? "\u2013")
                            + (squad.IsProjected ? " *" : "")
                    ];

                    foreach (var cell in cells)
                    {
                        table.Cell().BorderBottom(0.5f).PaddingVertical(2).Text(cell);
                    }
                }
            });

            if (squads.Any(q => q.IsProjected))
            {
                column.Item().PaddingTop(4).Text("* Projected");
            }
        });
}
```

`LineageReports/LineageSheetBuilder.cs`. The print handler and the writer both use it.

```csharp
internal static class LineageSheetBuilder
{
    public static LineageSheet Build(
        TournamentReportHeading heading, LineageGames games, decimal? rate, decimal? donation,
        bool includeSquads, bool isEstimate, DateTimeOffset printedAt)
        => new()
        {
            TournamentName = heading.TournamentName,
            BowlingCenterName = heading.BowlingCenterName,
            StartDate = heading.StartDate,
            EndDate = heading.EndDate,
            Logo = heading.Logo,
            PrintedAt = printedAt,
            IsEstimate = isEstimate,
            Entries = games.Entries,
            Teams = games.Teams,
            GamesPerSquad = games.GamesPerSquad,
            GamesNotFinished = games.GamesNotFinished,
            QualifyingGames = games.QualifyingGames,
            FinalsGames = games.FinalsGames,
            FinalistCount = games.FinalistCount,
            Rate = rate,
            TrophyDonation = donation,
            Squads = includeSquads
                ?
                [
                    .. games.Squads.Select(q => new LineageSheetSquad(
                        TimeZoneInfo.ConvertTime(q.StartsAtUtc, EasternTimeZone.Instance), q.Entries, q.GamesPerSquad,
                        q.GamesNotFinished, q.Games, isEstimate && q.Source == LineageSource.Projected))
                ]
                : []
        };
}
```

`LineageReports/LineageWriter.cs` (same shape as `PrizeListReports/PrizeListWriter.cs`)

```csharp
internal sealed class LineageWriter(
    AppDbContext appDbContext,
    LineageReader reader,
    ReportHeadingReader headingReader,
    IFileStorageService fileStorageService,
    IKeyedLockProvider keyedLocks,
    IBackgroundJobScheduler backgroundJobScheduler,
    IFusionCache cache,
    TimeProvider timeProvider)
{
    private const string Folder = TournamentArtifactFiles.Folder + "/reports";
    private const string ArtifactName = "Lineage Statement";
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<LineageFigures>> MakeAsync(
        TournamentId id, bool includeSquads, bool acceptsProjected, CancellationToken cancellationToken)
    {
        using var held = await keyedLocks.TryAcquireAsync(LineageLock.Key(id), LockWait, cancellationToken);
        if (held is null)
        {
            return TournamentLineageErrors.Busy;
        }

        var lineage = await appDbContext.TournamentLineages
            .SingleOrDefaultAsync(l => l.TournamentId == id, cancellationToken);

        var read = await reader.ReadAsync(id, lineage?.TypedFinalsGames, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        if (lineage is null)
        {
            return TournamentLineageErrors.NoRate;
        }

        var now = timeProvider.GetUtcNow();
        var prepared = lineage.PrepareOfficial(read.Value.Games, acceptsProjected, now);
        if (prepared.IsError)
        {
            return prepared.Errors;
        }

        // No estimate mark, whatever the figures hold: staff chose to make it official.
        var sheet = LineageSheetBuilder.Build(
            await headingReader.ReadAsync(id, cancellationToken), read.Value.Games, lineage.LineageRate,
            lineage.TrophyDonation, includeSquads, isEstimate: false,
            TimeZoneInfo.ConvertTime(now, EasternTimeZone.Instance));

        var file = await UploadAsync(LineageDocument.Generate(sheet), read.Value.StartDate, cancellationToken);
        StoredFile? replaced = null;

        try
        {
            var artifact = lineage.Official?.ArtifactId is { } artifactId
                ? await appDbContext.TournamentArtifacts
                    .SingleOrDefaultAsync(a => a.Id == artifactId, cancellationToken)
                : null;

            if (artifact is null)
            {
                var created = TournamentArtifact.Create(
                    id,
                    new TournamentArtifactDetails
                    {
                        Name = ArtifactName,
                        Category = ArtifactCategory.Financial,
                        Audience = ArtifactAudience.StaffOnly
                    },
                    file, [], TournamentArtifact.ReportAuthor, now);
                if (created.IsError)
                {
                    await fileStorageService.DeleteAsync(file.Container, file.Path, CancellationToken.None);
                    return created.Errors;
                }

                artifact = created.Value;
                appDbContext.TournamentArtifacts.Add(artifact);
            }
            else
            {
                replaced = artifact.File;
                artifact.ReplaceFile(file, now);
            }

            lineage.RecordOfficial(prepared.Value, artifact.Id);
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await fileStorageService.DeleteAsync(file.Container, file.Path, CancellationToken.None);
            throw;
        }

        await cache.RemoveByTagAsync($"neba:tournaments:{id}", token: CancellationToken.None);

        if (replaced is not null)
        {
            backgroundJobScheduler.Enqueue(new DeleteStoredFilesJob
            {
                Files = [new BlobReference { Container = replaced.Container, Path = replaced.Path }]
            });
        }

        return lineage.Official!;
    }

    // UploadAsync: as PrizeListWriter's, with the path $"{Folder}/{Ulid.NewUlid()}-{startDate:yyyy-MM-dd}-lineage.pdf".
}
```

Register in `ApplicationConfiguration.cs`, beside `PrizeListReader`:

```csharp
services.AddScoped<LineageReader>();
services.AddScoped<LineageWriter>();
```

### Use cases (`Features/Tournaments/`)

Every endpoint: `Group<TournamentsEndpointGroup>()`, version set `Tournaments` 1.0,
`Policies(PermissionCatalog.ManageLineage.PolicyName)`, `PreProcessor<NoStorePreProcessor<TRequest>>()`,
tag `Admin`, and `Produces` / `ProducesProblemDetails` for each status in the table. `GetPrizeList`,
`SavePrizeList` and `PrintFinalsReport` are the shapes to copy.

| Endpoint | Route | `WithName` | Statuses |
| --- | --- | --- | --- |
| `GetLineageEndpoint` | `Get("{tournamentId}/lineage")` | `GetLineage` | 200, 400, 401, 403, 404, 409, 500 |
| `SetLineageAmountsEndpoint` | `Put("{tournamentId}/lineage")` | `SetLineageAmounts` | 204, 400, 401, 403, 404, 409, 422, 500 |
| `MakeLineageOfficialEndpoint` | `Put("{tournamentId}/lineage/official")` | `MakeLineageOfficial` | 204, 400, 401, 403, 404, 409, 500 |
| `PrintLineageEndpoint` | `Get("{tournamentId}/lineage/pdf")` | `PrintLineage` | 200, 400, 401, 403, 404, 409, 500 |

Each has a `Summary` class with an example and a `Response<ProblemDetails>` for every error status. Failed commands
map NotFound to 404, Conflict to 409 and Validation to 422, as `PrizeListResultSender` does; add
`LineageResultSender.cs` with the same body so the name fits.

Commands, queries and handlers:

```csharp
internal sealed record GetLineageQuery : IQuery<ErrorOr<LineageDto>>
{
    public required TournamentId TournamentId { get; init; }
}

internal sealed class GetLineageQueryHandler(AppDbContext appDbContext, LineageReader reader)
    : IQueryHandler<GetLineageQuery, ErrorOr<LineageDto>>
{
    public async Task<ErrorOr<LineageDto>> HandleAsync(GetLineageQuery query, CancellationToken cancellationToken)
    {
        var saved = await appDbContext.TournamentLineages
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.TournamentId == query.TournamentId, cancellationToken);

        var read = await reader.ReadAsync(query.TournamentId, saved?.TypedFinalsGames, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        var games = read.Value.Games;
        var official = saved?.Official;
        var donationNow = saved is null ? TournamentLineage.DefaultTrophyDonation : saved.TrophyDonation;

        // Loaded figures have no file and are never compared. The amount covers a changed rate or donation.
        var differs = official?.ArtifactId is not null
            && (games.TotalGames != official.TotalGames
                || Owed(games.TotalGames, saved!.LineageRate, donationNow) != official.AmountOwed);

        // Staff may have deleted the saved PDF; then there is no file to open.
        if (official?.ArtifactId is { } artifactId
            && !await appDbContext.TournamentArtifacts.AnyAsync(a => a.Id == artifactId, cancellationToken))
        {
            official = official with { ArtifactId = null };
        }

        return new LineageDto
        {
            LineageRate = saved?.LineageRate,
            TrophyDonation = donationNow,
            TypedFinalsGames = saved?.TypedFinalsGames,
            Games = games,
            Official = official,
            OfficialDiffers = differs
        };
    }

    private static decimal? Owed(int? games, decimal? rate, decimal? donation)
        => games is { } total && rate is { } each
            ? LineageFigures.Owed(LineageFigures.AmountFor(total, each), donation)
            : null;
}

internal sealed record LineageDto
{
    public required decimal? LineageRate { get; init; }
    public required decimal? TrophyDonation { get; init; }
    public required int? TypedFinalsGames { get; init; }
    public required LineageGames Games { get; init; }
    public required LineageFigures? Official { get; init; }
    public required bool OfficialDiffers { get; init; }
}

internal sealed record SetLineageAmountsCommand : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }
    public required decimal? LineageRate { get; init; }
    public required decimal? TrophyDonation { get; init; }
    public required int? TypedFinalsGames { get; init; }
}

internal sealed class SetLineageAmountsCommandHandler(
    AppDbContext appDbContext, LineageReader reader, IKeyedLockProvider locks)
    : ICommandHandler<SetLineageAmountsCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        SetLineageAmountsCommand command, CancellationToken cancellationToken)
    {
        using var held = await locks.TryAcquireAsync(
            LineageLock.Key(command.TournamentId), TimeSpan.FromSeconds(30), cancellationToken);
        if (held is null)
        {
            return TournamentLineageErrors.Busy;
        }

        var lineage = await appDbContext.TournamentLineages
            .SingleOrDefaultAsync(l => l.TournamentId == command.TournamentId, cancellationToken);

        // Read without the typed number: this asks whether one may be typed at all.
        var read = await reader.ReadAsync(command.TournamentId, typedFinalsGames: null, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        if (lineage is null)
        {
            lineage = TournamentLineage.Create(command.TournamentId);
            appDbContext.TournamentLineages.Add(lineage);
        }

        var set = lineage.SetAmounts(
            command.LineageRate, command.TrophyDonation, command.TypedFinalsGames,
            read.Value.Games.CanTypeFinalsGames);
        if (set.IsError)
        {
            return set.Errors;
        }

        await appDbContext.SaveChangesAsync(cancellationToken);
        return Result.Updated;
    }
}

internal sealed record MakeLineageOfficialCommand : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }
    public required bool IncludeSquads { get; init; }
    public required bool AcceptsProjected { get; init; }
}
internal sealed class MakeLineageOfficialCommandHandler(LineageWriter writer)
    : ICommandHandler<MakeLineageOfficialCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        MakeLineageOfficialCommand command, CancellationToken cancellationToken)
    {
        var made = await writer.MakeAsync(
            command.TournamentId, command.IncludeSquads, command.AcceptsProjected, cancellationToken);

        return made.IsError ? made.Errors : Result.Updated;
    }
}

internal sealed record PrintLineageQuery : IQuery<ErrorOr<LineageFileDto>>
{
    public required TournamentId TournamentId { get; init; }
    public required bool IncludeSquads { get; init; }
}
internal sealed record LineageFileDto(byte[] Content, string FileName);

internal sealed class PrintLineageQueryHandler(
    AppDbContext appDbContext, LineageReader reader, ReportHeadingReader headingReader, TimeProvider timeProvider)
    : IQueryHandler<PrintLineageQuery, ErrorOr<LineageFileDto>>
{
    public async Task<ErrorOr<LineageFileDto>> HandleAsync(
        PrintLineageQuery query, CancellationToken cancellationToken)
    {
        var saved = await appDbContext.TournamentLineages
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.TournamentId == query.TournamentId, cancellationToken);

        var read = await reader.ReadAsync(query.TournamentId, saved?.TypedFinalsGames, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        // Printing stores nothing.
        var sheet = LineageSheetBuilder.Build(
            await headingReader.ReadAsync(query.TournamentId, cancellationToken), read.Value.Games,
            saved?.LineageRate, saved is null ? TournamentLineage.DefaultTrophyDonation : saved.TrophyDonation,
            query.IncludeSquads, isEstimate: !read.Value.Games.IsFinal,
            TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), EasternTimeZone.Instance));

        return new LineageFileDto(
            LineageDocument.Generate(sheet), $"lineage-{read.Value.StartDate:yyyy-MM-dd}.pdf");
    }
}
```

The endpoints' `Configure` follows the table above, as `GetPrizeListEndpoint` and `SavePrizeListEndpoint` write it.
Their bodies:

```csharp
// GetLineageEndpoint
public override async Task HandleAsync(GetLineageRequest req, CancellationToken ct)
{
    var result = await queryHandler.HandleAsync(
        new GetLineageQuery { TournamentId = new TournamentId(req.TournamentId) }, ct);

    if (result.IsError)
    {
        // Errors and status as PrintFinalsReportEndpoint maps them: 404, 409, else 500.
        return;
    }

    await Send.OkAsync(ToResponse(result.Value), ct);
}

private static LineageResponse ToResponse(LineageDto dto)
{
    var games = dto.Games;
    decimal? lineage = games.TotalGames is { } total && dto.LineageRate is { } rate
        ? LineageFigures.AmountFor(total, rate)
        : null;

    return new()
    {
        LineageRate = dto.LineageRate,
        TrophyDonation = dto.TrophyDonation,
        TypedFinalsGames = dto.TypedFinalsGames,
        Entries = games.Entries,
        Teams = games.Teams,
        GamesPerSquad = games.GamesPerSquad,
        GamesNotFinished = games.GamesNotFinished,
        QualifyingGames = games.QualifyingGames,
        FinalsGames = games.FinalsGames,
        TotalGames = games.TotalGames,
        FinalsSource = games.FinalsSource.ToString(),
        FinalistCount = games.FinalistCount,
        CanTypeFinalsGames = games.CanTypeFinalsGames,
        IsFinal = games.IsFinal,
        Lineage = lineage,
        AmountOwed = lineage is { } amount ? LineageFigures.Owed(amount, dto.TrophyDonation) : null,
        Squads =
        [
            .. games.Squads.Select(q => new LineageSquadResponse
            {
                SquadId = q.SquadId.ToString(),
                StartsAt = TimeZoneInfo.ConvertTime(q.StartsAtUtc, EasternTimeZone.Instance),
                Entries = q.Entries,
                GamesPerSquad = q.GamesPerSquad,
                GamesNotFinished = q.GamesNotFinished,
                Games = q.Games,
                Source = q.Source.ToString()
            })
        ],
        Official = dto.Official is { } o
            ? new()
            {
                Entries = o.Entries,
                GamesPerSquad = o.GamesPerSquad,
                GamesNotFinished = o.GamesNotFinished,
                QualifyingGames = o.QualifyingGames,
                FinalsGames = o.FinalsGames,
                TotalGames = o.TotalGames,
                Rate = o.Rate,
                TrophyDonation = o.TrophyDonation,
                Lineage = o.Lineage,
                AmountOwed = o.AmountOwed,
                IncludesProjection = o.IncludesProjection,
                MadeAtUtc = o.MadeAtUtc,
                ArtifactId = o.ArtifactId?.ToString()
            }
            : null,
        OfficialDiffers = dto.OfficialDiffers
    };
}

// SetLineageAmountsEndpoint and MakeLineageOfficialEndpoint: build the command, then
if (result.IsError)
{
    await LineageResultSender.SendAsync(
        result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
    return;
}

await Send.NoContentAsync(ct);

// Their commands:
new SetLineageAmountsCommand
{
    TournamentId = new TournamentId(req.TournamentId),
    LineageRate = req.Amounts.LineageRate,
    TrophyDonation = req.Amounts.TrophyDonation,
    TypedFinalsGames = req.Amounts.TypedFinalsGames
}
new MakeLineageOfficialCommand
{
    TournamentId = new TournamentId(req.TournamentId),
    IncludeSquads = req.IncludeSquads,
    AcceptsProjected = req.AcceptsProjected
}

// PrintLineageEndpoint: errors as PrintFinalsReportEndpoint maps them, then
await Send.BytesAsync(
    result.Value.Content, fileName: result.Value.FileName, contentType: MediaTypeNames.Application.Pdf,
    cancellation: ct);
// with IncludeSquads = req.IncludeSquads ?? false
```

`GetLineageRequest` binds `tournamentId` as `PrintLineageRequest` does.

Requests that bind from the route or query string (`Get`, `Print`):

```csharp
internal sealed class PrintLineageRequest
{
    [BindFrom("tournamentId")]
    public required string TournamentId { get; set; }

    [BindFrom("includeSquads")]
    public bool? IncludeSquads { get; set; }
}
```

Validators: every one has `RuleFor(r => r.TournamentId).IsUlid("Tournament ID", "<Request>.TournamentId")`.
`SetLineageAmountsRequestValidator` adds:

```csharp
RuleFor(r => r.Amounts).NotNull().WithMessage("The amounts are required.");

When(r => r.Amounts is not null, () =>
{
    RuleFor(r => r.Amounts.LineageRate)
        .GreaterThan(0).LessThanOrEqualTo(TournamentLineage.MaximumRate)
        .PrecisionScale(4, 2, ignoreTrailingZeros: true)
        .When(r => r.Amounts.LineageRate is not null);
    RuleFor(r => r.Amounts.TrophyDonation)
        .InclusiveBetween(0, TournamentLineage.MaximumDonation)
        .PrecisionScale(6, 2, ignoreTrailingZeros: true)
        .When(r => r.Amounts.TrophyDonation is not null);
    RuleFor(r => r.Amounts.TypedFinalsGames)
        .InclusiveBetween(0, TournamentLineage.MaximumFinalsGames)
        .When(r => r.Amounts.TypedFinalsGames is not null);
});
```

### Contracts (`src/Neba.Api.Contracts/Tournaments/Lineage/`)

```csharp
public sealed record LineageResponse
{
    public decimal? LineageRate { get; init; }
    public decimal? TrophyDonation { get; init; }
    public int? TypedFinalsGames { get; init; }
    public required int Entries { get; init; }
    public int? Teams { get; init; }                     // Baker only.
    public int? GamesPerSquad { get; init; }
    public required int GamesNotFinished { get; init; }
    public int? QualifyingGames { get; init; }
    public int? FinalsGames { get; init; }
    public int? TotalGames { get; init; }
    public required string FinalsSource { get; init; }   // Bowled, Projected, Typed, Unknown
    public int? FinalistCount { get; init; }              // Set only when FinalsSource is Projected.
    public required bool CanTypeFinalsGames { get; init; }
    public required bool IsFinal { get; init; }
    public decimal? Lineage { get; init; }
    public decimal? AmountOwed { get; init; }
    public required IReadOnlyCollection<LineageSquadResponse> Squads { get; init; }
    public OfficialLineageResponse? Official { get; init; }
    public required bool OfficialDiffers { get; init; }
}

public sealed record LineageSquadResponse
{
    public required string SquadId { get; init; }
    public required DateTimeOffset StartsAt { get; init; }
    public required int Entries { get; init; }
    public int? GamesPerSquad { get; init; }
    public required int GamesNotFinished { get; init; }
    public int? Games { get; init; }
    public required string Source { get; init; }
}

public sealed record OfficialLineageResponse
{
    public required int Entries { get; init; }
    public int? GamesPerSquad { get; init; }
    public required int GamesNotFinished { get; init; }
    public required int QualifyingGames { get; init; }
    public required int FinalsGames { get; init; }
    public required int TotalGames { get; init; }
    public required decimal Rate { get; init; }
    public decimal? TrophyDonation { get; init; }
    public required decimal Lineage { get; init; }
    public required decimal AmountOwed { get; init; }
    public required bool IncludesProjection { get; init; }
    public required DateTimeOffset MadeAtUtc { get; init; }
    public string? ArtifactId { get; init; }
}

public sealed record LineageAmountsInput
{
    public decimal? LineageRate { get; init; }
    public decimal? TrophyDonation { get; init; }
    public int? TypedFinalsGames { get; init; }
}

public sealed record SetLineageAmountsRequest
{
    public required string TournamentId { get; init; }
    public required LineageAmountsInput Amounts { get; init; }
}

public sealed record MakeLineageOfficialRequest
{
    public required string TournamentId { get; init; }
    public bool IncludeSquads { get; init; }
    public bool AcceptsProjected { get; init; }
}

public interface ILineageApi
{
    [Get("/tournaments/{tournamentId}/lineage")]
    Task<IApiResponse<LineageResponse>> GetLineageAsync(string tournamentId, CancellationToken cancellationToken = default);

    [Put("/tournaments/{tournamentId}/lineage")]
    Task<IApiResponse> SetLineageAmountsAsync(
        string tournamentId, [Body] SetLineageAmountsRequest request, CancellationToken cancellationToken = default);

    [Put("/tournaments/{tournamentId}/lineage/official")]
    Task<IApiResponse> MakeLineageOfficialAsync(
        string tournamentId, [Body] MakeLineageOfficialRequest request, CancellationToken cancellationToken = default);

    [Get("/tournaments/{tournamentId}/lineage/pdf")]
    Task<IApiResponse<HttpContent>> PrintLineageAsync(
        string tournamentId, [Query] bool? includeSquads = null, CancellationToken cancellationToken = default);
}
```

Register `ILineageApi` in `src/Neba.Website.Server/Services/ApiServicesConfiguration.cs`, as `IPrizeListApi` is. This replaces the functional note about
adding to `ITournamentsApi`: each portal area has its own interface.

The response's `StartsAt` is Eastern time. `Lineage` and `AmountOwed` come from `LineageFigures.AmountFor` and
`Owed`, and are null without both a rate and a total.

### Database

`Database/Configurations/TournamentLineageConfiguration.cs`

```csharp
internal sealed class TournamentLineageConfiguration : IEntityTypeConfiguration<TournamentLineage>
{
    public void Configure(EntityTypeBuilder<TournamentLineage> builder)
    {
        builder.ToTable("tournament_lineages", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_tournament_lineages_lineage_rate", "lineage_rate > 0");
            table.HasCheckConstraint("ck_tournament_lineages_trophy_donation", "trophy_donation >= 0");
            table.HasCheckConstraint("ck_tournament_lineages_typed_finals_games", "typed_finals_games >= 0");
        });

        builder.ConfigureShadowId();
        builder.Property(l => l.Id).IsUlid();
        builder.HasAlternateKey(l => l.Id);
        builder.Property(l => l.TournamentId).IsUlid("tournament_id").IsRequired();
        builder.Property(l => l.LineageRate).HasPrecision(4, 2);
        builder.Property(l => l.TrophyDonation).HasPrecision(6, 2);

        builder.HasOne<Tournament>().WithMany()
            .HasForeignKey(l => l.TournamentId)
            .HasPrincipalKey(t => t.Id)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(l => l.TournamentId).IsUnique();

        builder.OwnsOne(l => l.Official, official =>
        {
            official.Property(f => f.Entries).HasColumnName("official_entries");
            official.Property(f => f.GamesPerSquad).HasColumnName("official_games_per_squad");
            official.Property(f => f.GamesNotFinished).HasColumnName("official_games_not_finished");
            official.Property(f => f.QualifyingGames).HasColumnName("official_qualifying_games");
            official.Property(f => f.FinalsGames).HasColumnName("official_finals_games");
            official.Property(f => f.TotalGames).HasColumnName("official_total_games");
            official.Property(f => f.Rate).HasColumnName("official_rate").HasPrecision(4, 2);
            official.Property(f => f.TrophyDonation).HasColumnName("official_trophy_donation").HasPrecision(6, 2);
            official.Property(f => f.IncludesProjection).HasColumnName("official_includes_projection");
            official.Property(f => f.MadeAtUtc).HasColumnName("official_made_at_utc");
            // IsUlid() takes no nullable ID, so map it as Registration.BowlerMembershipId is mapped.
            official.Property(f => f.ArtifactId)
                .HasColumnName("official_artifact_id")
                .HasMaxLength(26)
                .IsFixedLength();
        });
    }
}
```

`AppDbContext.cs` (without the converter the model does not build), in `ConfigureConventions` beside the other IDs:

```csharp
configurationBuilder
    .Properties<TournamentLineageId>()
    .HaveConversion<UlidTypedIdConverter<TournamentLineageId>>();
```

and with the other sets:

```csharp
/// <summary>Each tournament's lineage amounts and official figures.</summary>
internal DbSet<TournamentLineage> TournamentLineages
    => Set<TournamentLineage>();
```

Migration `AddTournamentLineage` (`.claude/skills/add-ef-migration`). Check the column order above survives in the
generated file and reorder by hand if not. No data in it. The table is in `app`, not `financial`: it holds no SSN or
1099 data.

### Authorization

`src/Neba.Api.Contracts/Security/Permission.cs`, beside `ManagePrizeList`:

```csharp
/// <summary>
/// Permission to see and make a tournament's lineage statement. Held by Admin, Webmaster, Manager and Tournament
/// Director.
/// </summary>
public static readonly Permissions ManageLineage = new("Tournaments.ManageLineage", "Manage Lineage");
```

`Security/Infrastructure/SecurityRoleSeeder.cs`: add `Permissions.ManageLineage` after `Permissions.ManagePrizeList`
in Webmaster, Manager and Tournament Director.

### Past tournaments

`data-migration/v1.6.0- Lineage 2026.linq`. The product owner fills in `Lineage` and `Donation` for each row, runs it
with `Commit = false`, adds adjustments for the rows it lists, and repeats until it is clean. Header as in
`v1.6.0- Side Cuts 2026.linq`, plus `<NuGetReference>Ulid</NuGetReference>` and the
`Microsoft.EntityFrameworkCore` namespace. Raw SQL, so it does not depend on the driver's generated names. Never run.

```csharp
// Loads 2026 lineage figures (#316). Safe to run again. Never touches a statement made on the website.
const bool Commit = false;

// Lineage = games x rate, BEFORE the donation comes off. Donation = null when there was none.
// Leave Lineage null to skip a row. Fill the last four only when the script asks.
record Row(int LegacyId, decimal Rate, decimal? Lineage, decimal? Donation = 50m,
    int? Entries = null, int? GamesPerSquad = null, int? FinalsGames = null, int? NotFinished = null);

static readonly Row[] Rows =
[
    new(1050, 3.50m, Lineage: null),   // Grog Monster Sports Trios
    new(1051, 3.50m, Lineage: null),   // East Coast Sports Investors Doubles
    new(1052, 3.00m, Lineage: null),   // Bowl Winkles Pro Shop Open
    new(1053, 4.00m, Lineage: null),   // Lia Cars Singles Open
    new(1054, 4.00m, Lineage: null),   // JoPo Grips Special Cuts
    new(1055, 4.00m, Lineage: null),   // KR Strikeforce Non-Champions
    new(1056, 2.75m, Lineage: null),   // Buddies Pro Shop Open
    new(1057, 3.00m, Lineage: null),   // Major Bowling Singles Open
    new(1058, 4.00m, Lineage: null),   // Turbo Grips Over/Under 50 Doubles
    new(1059, 4.00m, Lineage: null),   // Better Bowling Concepts Singles
    new(1060, 3.00m, Lineage: null),   // Rip Callahan Memorial Singles Open
    new(1061, 3.00m, Lineage: null),   // Ace Mitchell Doubles
    new(1062, 3.00m, Lineage: null),   // Yankee Lanes (Keene) Singles
    new(1063, 3.50m, Lineage: null),   // Tournament Sense Open
    new(1064, 3.50m, Lineage: null),   // Dexter Bowling Singles
    new(1070, 3.75m, Lineage: null),   // Old Mountain Lanes Special Cuts
    new(1065, 3.75m, Lineage: null),   // I AM Bowling Baker Event
    new(1066, 3.00m, Lineage: null),   // Yankee Lanes (Manchester) Singles
    new(1067, 3.00m, Lineage: null),   // Many Stylessssss of Bowling Non-Champions
    new(1068, 3.00m, Lineage: null),   // Storm Bowling Tournament of Champions
    new(1069, 4.00m, Lineage: null),   // Cambridge Credit Counseling Invitational
];

const int Baker = 500;

class Facts
{
    public string DomainId { get; set; }
    public string Name { get; set; }
    public int TournamentType { get; set; }
    public int? GamesPerSquad { get; set; }
    public int Entries { get; set; }          // one for each bowler in each squad
    public int BakerTeams { get; set; }       // five to a team, rounded up squad by squad
    public int ScoredGames { get; set; }
    public int FinalsGames { get; set; }
    public bool MadeOnWebsite { get; set; }
}

void Main()
{
    (Commit ? "COMMIT" : "DRY RUN - nothing will be written").Dump("Mode");

    var ready = new List<(Row Row, Facts Facts, int Entries, int PerSquad, int NotFinished,
        int Qualifying, int Finals, int Total)>();
    var problems = new List<object>();
    var skipped = new List<int>();

    foreach (var row in Rows)
    {
        if (row.Lineage is not { } lineage) { skipped.Add(row.LegacyId); continue; }

        var facts = Read(row.LegacyId);
        void Problem(string text) => problems.Add(new { row.LegacyId, Name = facts?.Name, Problem = text });

        if (facts is null) { Problem("No website tournament has this LegacyId."); continue; }
        if (facts.MadeOnWebsite) { Problem("A statement was made on the website. Left alone."); continue; }

        var exact = lineage / row.Rate;
        if (exact != decimal.Truncate(exact))
        {
            Problem($"lineage / rate = {exact:0.###} games, not a whole number. Check Lineage and Rate.");
            continue;
        }

        var total = (int)exact;
        var entries = row.Entries ?? (facts.Entries > 0 ? facts.Entries : null);
        var perSquad = row.GamesPerSquad ?? facts.GamesPerSquad;
        // Team match play is not on the website, so nothing found there means unknown, not zero.
        var finals = row.FinalsGames ?? (facts.FinalsGames > 0 ? facts.FinalsGames : null);

        if (entries is null || perSquad is null || finals is null)
        {
            Problem($"Enter {(entries is null ? "Entries " : "")}{(perSquad is null ? "GamesPerSquad " : "")}"
                + $"{(finals is null ? "FinalsGames " : "")}(total is {total} games).");
            continue;
        }

        // A typed Entries cannot be split by squad, so it rounds up once.
        var units = facts.TournamentType != Baker ? entries.Value
            : row.Entries is null ? facts.BakerTeams
            : (int)Math.Ceiling(entries.Value / 5m);
        var qualifying = total - finals.Value;
        var notFinished = (units * perSquad.Value) - qualifying;
        var math = $"{units} x {perSquad} - {qualifying} qualifying ({total} total - {finals} finals) = {notFinished}";

        if (notFinished < 0)
        {
            Problem($"More games in the lineage than entries allow: {math}. Fix Entries, GamesPerSquad or FinalsGames.");
            continue;
        }

        if (notFinished != (row.NotFinished ?? 0))
        {
            Problem($"Games not finished: {math}. If that is right set NotFinished: {notFinished}. "
                + $"If not, fix Entries, GamesPerSquad or FinalsGames. Website has {facts.ScoredGames} scored games.");
            continue;
        }

        ready.Add((row, facts, entries.Value, perSquad.Value, notFinished, qualifying, finals.Value, total));
    }

    ready.Select(r => new
    {
        r.Row.LegacyId, r.Facts.Name, r.Entries, r.PerSquad, r.NotFinished, r.Qualifying, r.Finals, r.Total,
        r.Row.Rate, r.Row.Lineage, r.Row.Donation,
        // For information: a difference here means the website's scores disagree with the lineage entered.
        r.Facts.ScoredGames
    }).Dump("Ready to write");
    problems.Dump("Needs attention (not written)");
    skipped.Dump("Skipped: no Lineage amount");

    if (!Commit) { return; }

    using var transaction = Database.BeginTransaction();
    var now = DateTimeOffset.UtcNow;

    foreach (var r in ready)
    {
        Database.ExecuteSql($@"
            insert into app.tournament_lineages (domain_id, tournament_id, lineage_rate, trophy_donation,
                official_entries, official_games_per_squad, official_games_not_finished, official_qualifying_games,
                official_finals_games, official_total_games, official_rate, official_trophy_donation,
                official_includes_projection, official_made_at_utc, typed_finals_games)
            values ({Ulid.NewUlid().ToString()}, {r.Facts.DomainId}, {r.Row.Rate}, {r.Row.Donation},
                {r.Entries}, {r.PerSquad}, {r.NotFinished}, {r.Qualifying},
                {r.Finals}, {r.Total}, {r.Row.Rate}, {r.Row.Donation}, false, {now},
                {(r.Facts.FinalsGames == 0 ? r.Finals : (int?)null)})
            on conflict (tournament_id) do update set
                lineage_rate = excluded.lineage_rate, trophy_donation = excluded.trophy_donation,
                official_entries = excluded.official_entries,
                official_games_per_squad = excluded.official_games_per_squad,
                official_games_not_finished = excluded.official_games_not_finished,
                official_qualifying_games = excluded.official_qualifying_games,
                official_finals_games = excluded.official_finals_games,
                official_total_games = excluded.official_total_games, official_rate = excluded.official_rate,
                official_trophy_donation = excluded.official_trophy_donation,
                official_includes_projection = false, official_made_at_utc = excluded.official_made_at_utc,
                typed_finals_games = excluded.typed_finals_games
            where app.tournament_lineages.official_artifact_id is null");
    }

    transaction.Commit();
    $"{ready.Count} written".Dump();
}

Facts Read(int legacyId) => Database.SqlQuery<Facts>($@"
    select t.domain_id as ""DomainId"", t.name as ""Name"", t.tournament_type as ""TournamentType"",
        t.games_per_squad::int as ""GamesPerSquad"",
        -- Paid or scored, one for each bowler in each squad, as the website counts them.
        (select count(*) from (
            select s.id, c.bowler_id from app.squads s
                join app.squad_scores c on c.squad_id = s.domain_id
                where s.tournament_id = t.id and c.game_number > 0
            union
            select s.id, r.bowler_id from app.squads s
                join app.registrations r on r.squad_id = s.domain_id
                where s.tournament_id = t.id and r.status = 1) as e)::int as ""Entries"",
        (select coalesce(sum(ceil(paid / 5.0)), 0) from (
            select count(*) as paid from app.squads s
                join app.registrations r on r.squad_id = s.domain_id
                where s.tournament_id = t.id and r.status = 1
                group by s.id) as b)::int as ""BakerTeams"",
        (select count(*) from app.squads s join app.squad_scores c on c.squad_id = s.domain_id
            where s.tournament_id = t.id and c.game_number > 0)::int as ""ScoredGames"",
        (select count(*) from app.matches m
            join app.match_competitors mc on mc.match_id = m.id
            join app.match_game_scores g on g.match_competitor_id = mc.id
            where m.tournament_id = t.id)::int as ""FinalsGames"",
        exists (select 1 from app.tournament_lineages l
            where l.tournament_id = t.domain_id and l.official_artifact_id is not null) as ""MadeOnWebsite""
    from app.tournaments t
    where t.legacy_id = {legacyId}").ToList().SingleOrDefault();
```

`docs/go-live/v1.6.0.md` gets a step: run it after the deploy, the Registration Port, the squad score load and the
Match Play Port. Run earlier, it counts too few entries.

| Id | End date | Tournament | Center | Rate |
| --- | --- | --- | --- | --- |
| 1050 | 2026-02-21 | Grog Monster Sports Trios | East Providence Lanes | $3.50 |
| 1051 | 2026-02-22 | East Coast Sports Investors Doubles | East Providence Lanes | $3.50 |
| 1052 | 2026-03-01 | Bowl Winkles Pro Shop Open | Callahan's Bowl O Rama | $3.00 |
| 1053 | 2026-03-22 | Lia Cars Singles Open | Spare Time Northampton | $4.00 |
| 1054 | 2026-04-11 | JoPo Grips Special Cuts | Bowlero Worcester | $4.00 |
| 1055 | 2026-04-12 | KR Strikeforce Non-Champions | Bowlero Worcester | $4.00 |
| 1056 | 2026-04-26 | Buddies Pro Shop Open | Nutmeg Bowl | $2.75 |
| 1057 | 2026-05-31 | Major Bowling Singles Open | Westgate Lanes | $3.00 |
| 1058 | 2026-06-13 | Turbo Grips Over/Under 50 Doubles | Bowlero Cranston | $4.00 |
| 1059 | 2026-06-14 | Better Bowling Concepts Singles | Bowlero Cranston | $4.00 |
| 1060 | 2026-07-12 | Rip Callahan Memorial Singles Open | Callahan's Bowl O Rama | $3.00 |
| 1061 | 2026-08-01 | Ace Mitchell Doubles | Yankee Lanes Keene | $3.00 |
| 1062 | 2026-08-02 | Yankee Lanes (Keene) Singles | Yankee Lanes Keene | $3.00 |
| 1063 | 2026-08-23 | Tournament Sense Open | Lang's Bowlarama | $3.50 |
| 1064 | 2026-09-13 | Dexter Bowling Singles | East Providence Lanes | $3.50 |
| 1070 | 2026-10-03 | Old Mountain Lanes Special Cuts | Old Mountain Lanes | $3.75 |
| 1065 | 2026-10-04 | I AM Bowling Baker Event | Old Mountain Lanes | $3.75 |
| 1066 | 2026-10-18 | Yankee Lanes (Manchester) Singles | Yankee Lanes Manchester | $3.00 |
| 1067 | 2026-11-21 | Many Stylessssss of Bowling Non-Champions | Callahan's Bowl O Rama | $3.00 |
| 1068 | 2026-11-22 | Storm Bowling Tournament of Champions | Callahan's Bowl O Rama | $3.00 |
| 1069 | 2026-12-13 | Cambridge Credit Counseling Invitational | AMF Chicopee Lanes | $4.00 |

### Tests

`tests/Neba.TestFactory/Tournaments/`: `TournamentLineageFactory`, `LineageFiguresFactory`, `LineageFactsFactory`,
`LineageSquadFactsFactory`, `LineageResponseFactory`, following the repo's `Create()` and `Bogus()` pattern.

| Test file | Cases |
| --- | --- |
| `LineageCalculatorTests` | 100 entries × 5 games with 498 scores gives 2 not finished and 498 games; partly imported is projected; scored squad with no games per squad uses the most games; unscored squad with none is unknown; past empty squad is bowled with 0; Baker 30 entries × 6 is 36, 31 entries is 42; bracket and Champions projections; decided match play wins over a typed number; typed for a team event; completed with no match play allows typing; decided with missing scores allows typing; truncated singles and truncated team; truncated with one squad scored bills 0 for the others; truncated with no scores stays projected; truncated with no finals on the website allows typing 0 and projects nothing; no squads is not final |
| `TournamentLineageTests` | each refusal of `SetAmounts` and `PrepareOfficial`; donation cleared; donation above lineage owes $0; stored figures keep their own rate and donation |
| `LineageReaderTests` (integration) | paid and reserved entries; forfeit and roll-off not billed; finalist count from a full bracket and from the cut; none for the Masters; Masters not decided until the second final when the winners bracket winner loses; a walkover winner with no score is not missing; cancelled refused |
| `LineageWriterTests` (integration) | one artifact, replaced the second time, old file queued for delete; deleted artifact remade; projected refused unless accepted; saved file is Financial, StaffOnly, with no "Estimate" mark, "projected" or "*" |
| Command and query handler tests | amounts saved; official differs on games, rate and donation; loaded figures never differ; official figures stay put after scores change; deleted PDF gives no artifact ID; printing stores nothing; squads print only when asked; a failed read returns an error and no figures |
| Endpoint, validator, summary and document tests | Verify snapshots with a fixed seed; `Lines` with and without a rate |
| Authorization and seeder tests | each route refused without the permission; the four roles hold it |

A finals forfeit is a competitor with no game score, so it needs no rule of its own.

### Not checked

- Nothing here has been compiled.
- The LINQPad script has never run, including how its query columns map.
- Whether squad scores reach the website for doubles, trios, the Masters and the Invitational. If they do not, those
  statements stay "Estimate" and every Make official warns. The product owner can say from production data; the code is the same either way.
- Replacing the owned `Official` record on a tracked aggregate: cover it in `LineageWriterTests`.
- Whether the strongly-typed ID converters are registered for `TournamentArtifactId?` on an owned type.

### Left out

Paying the center. Blocking tournament completion (#374). Bringing over team match play.

The Software (`nebamgmt-v3`) needs no change: it has no lineage code, and nothing here writes to its database.

## Phase 2: UI

Code draft. Never compiled. Paths are under `src/Neba.Website.Server/` unless they say otherwise. The markup follows
`option-1.html`.

### `Tournaments/Portal/Lineage/LineageView.cs`

Text and parsing, kept out of markup.

```csharp
internal static class LineageView
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public const string Dash = "\u2013";

    public static string Count(int? value) => value?.ToString("N0", Culture) ?? Dash;

    public static string Money(decimal? value) => value?.ToString("C2", Culture) ?? Dash;

    // What an amount box shows.
    public static string Input(decimal? value) => value?.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty;

    // Empty is allowed and means none. False when the text is not a number.
    public static bool TryAmount(string text, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        // No thousands separators: "50,00" would read as 5000.
        const NumberStyles style = NumberStyles.AllowDecimalPoint
            | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
        var parsed = decimal.TryParse(text, style, CultureInfo.InvariantCulture, out var number);
        value = parsed ? number : null;
        return parsed;
    }

    public static string SquadStart(DateTimeOffset starts) => starts.ToString("ddd h:mm tt", Culture);

    public static string Made(DateTimeOffset madeAtUtc)
        => EasternTime.From(madeAtUtc).ToString("MMM d, yyyy 'at' h:mm tt", Culture);

    // "1 squad without all scores, finals not decided." Messages on the validator rules are the domain errors' wording.
    public static string Why(LineageResponse lineage)
    {
        if (lineage.IsFinal)
        {
            return "Every squad is bowled and the finals games are in.";
        }

        var projected = lineage.Squads.Count(s => s.Source == "Projected");
        var parts = new List<string>(2);

        if (lineage.Squads.Count == 0)
        {
            parts.Add("no squads yet");
        }
        else if (projected > 0)
        {
            parts.Add("squad".ToQuantity(projected) + " not bowled");
        }

        if (lineage.FinalsSource is "Projected" or "Unknown")
        {
            parts.Add("finals not decided");
        }

        var line = string.Join(", ", parts);
        return line.Length == 0 ? "Not every figure is in." : char.ToUpperInvariant(line[0]) + line[1..] + ".";
    }

    // Why Make official is off; null when it is not.
    public static string? Blocked(LineageResponse lineage) => lineage switch
    {
        { LineageRate: null } => "Set and save the lineage rate first.",
        { QualifyingGames: null } => "The tournament has no number of games per squad.",
        { FinalsGames: null } => "Enter and save the finals games first.",
        _ => null
    };
}
```

### `Tournaments/Portal/Lineage/LineagePage.razor`

```razor
@page "/tournaments/{Id}/portal/lineage"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management
@attribute [Authorize(Policy = TournamentAreas.LineagePolicy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Lineage - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Lineage" HelpDocName="lineage" />

<DelayedSkeleton IsLoading="@IsLoading" Label="Loading the lineage statement">
    <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Text" Rows="8" /></div></Skeleton>
    <ChildContent>
        @if (_isRefused)
        {
            <NebaAlert Severity="NotifySeverity.Warning" Title="No Access" Dismissible="false"
                       Message="You no longer have access to the lineage statement. Sign in again, or ask an admin." />
        }
        else if (_isCancelled)
        {
            <p class="mgmt-sheet mgmt-pad">This tournament was cancelled, so it has no lineage statement.</p>
        }
        else if (_loadError is not null)
        {
            <NebaAlert Severity="NotifySeverity.Error" Title="Unable to Load" Message="@_loadError" Dismissible="false" />
            <button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadAsync">Try again</button>
        }
        else if (_lineage is not null)
        {
            <p class="ln-state">
                <span class="ln-badge @(_lineage.IsFinal ? "ln-final" : "ln-estimate")">@(_lineage.IsFinal ? "Final" : "Estimate")</span>
                <span>@LineageView.Why(_lineage)</span>
            </p>

            <div class="ln-split">
                <LineageStatement Lineage="@_lineage" Tournament="@_tournament!" />

                <div class="ln-stack">
                    <section class="mgmt-sheet mgmt-pad" aria-labelledby="ln-amounts">
                        <h2 id="ln-amounts">Amounts</h2>
                        <div class="ln-row">
                            <label>
                                Lineage rate
                                <input class="neba-input" type="text" inputmode="decimal" value="@_rate"
                                       @oninput="@(e => Edit(ref _rate, e))" />
                            </label>
                            <label>
                                Trophy donation
                                <input class="neba-input" type="text" inputmode="decimal" value="@_donation"
                                       @oninput="@(e => Edit(ref _donation, e))" />
                            </label>
                            @if (_lineage.CanTypeFinalsGames)
                            {
                                <label>
                                    Finals games
                                    <input class="neba-input" type="text" inputmode="numeric" value="@_finals"
                                           @oninput="@(e => Edit(ref _finals, e))" />
                                </label>
                            }
                            <button type="button" class="neba-btn neba-btn-secondary"
                                    disabled="@(!_isDirty || IsBusy)" @onclick="SaveAsync">
                                @(_isSaving ? "Saving..." : "Save amounts")
                            </button>
                        </div>
                    </section>

                    <section class="mgmt-sheet mgmt-pad" aria-label="Print and make official">
                        <div class="ln-row ln-center">
                            <label class="ln-check">
                                <input type="checkbox" @bind="_includeSquads" />
                                Include games by squad
                            </label>
                            @if (_isDirty)
                            {
                                <button type="button" class="neba-btn neba-btn-secondary" disabled>@PrintLabel</button>
                            }
                            else
                            {
                                <a class="neba-btn neba-btn-secondary" target="_blank" rel="noopener"
                                   href="@LineagePdfEndpoint.Href(_tournament!.Id, _includeSquads)">@PrintLabel</a>
                            }
                            <button type="button" class="neba-btn neba-btn-primary" aria-describedby="ln-why"
                                    disabled="@(OfficialBlocked is not null)" @onclick="StartOfficialAsync">
                                @(_isMaking ? "Making..." : "Make official")
                            </button>
                        </div>
                        <p class="ln-hint" id="ln-why">@OfficialBlocked</p>
                    </section>

                    @if (_actionError is not null)
                    {
                        <NebaAlert Severity="NotifySeverity.Error" Title="@_actionErrorTitle" Message="@_actionError"
                                   Dismissible="false" />
                    }

                    @if (_lineage.Official is { } official)
                    {
                        <LineageOfficial TournamentId="@_tournament!.Id" Official="@official" Lineage="@_lineage" />
                    }

                    <LineageSquads Squads="@_lineage.Squads" />
                </div>
            </div>

            <ConfirmActionModal IsOpen="@_isWarning" Title="This statement includes projected games"
                                Message="@WarningText" ConfirmLabel="Make official anyway" BusyLabel="Making..."
                                ConfirmButtonClass="neba-btn-primary" IsBusy="@_isMaking"
                                OnConfirm="@(() => MakeAsync(acceptsProjected: true))"
                                OnCancel="@(() => _isWarning = false)" />
        }
    </ChildContent>
</DelayedSkeleton>

<DirtyFormGuard IsDirty="@_isDirty" />
```

### `Tournaments/Portal/Lineage/LineagePage.razor.cs`

```csharp
public sealed partial class LineagePage : ComponentBase, IDisposable
{
    private const string Api = "Lineage";

    private CancellationTokenSource? _work;
    private bool _isDisposed;
    private string? _openId;

    private PortalTournament? _tournament;
    private LineageResponse? _lineage;
    private string _rate = string.Empty;
    private string _donation = string.Empty;
    private string _finals = string.Empty;
    private bool _includeSquads;
    private string? _loadError;
    private string? _actionError;
    private string _actionErrorTitle = string.Empty;
    private bool _isRefused;
    private bool _isCancelled;
    private bool _isDirty;
    private bool _isSaving;
    private bool _isMaking;
    private bool _isWarning;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ILineageApi LineageApi { get; set; } = default!;
    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;

    [Parameter]
    public string Id { get; set; } = string.Empty;

    private bool IsLoading => _lineage is null && _loadError is null && !_isRefused && !_isCancelled;

    private bool IsBusy => _isSaving || _isMaking;

    private string PrintLabel => _lineage is { IsFinal: true } ? "Print" : "Print estimate";

    private string? OfficialBlocked => true switch
    {
        _ when IsBusy => "Working...",
        _ when _isDirty => "Save the amounts before you print or make it official.",
        _ => LineageView.Blocked(_lineage!)
    };

    private string WarningText
        => LineageView.Why(_lineage!) + " The center may be paid this amount. If the games change, you will need "
            + "to make it official again.";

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
        var previous = _work;
        _work = new CancellationTokenSource();
        var token = _work.Token;

        (_tournament, _lineage, _loadError, _actionError) = (null, null, null, null);
        (_isRefused, _isCancelled, _isDirty, _isSaving, _isMaking, _isWarning) =
            (false, false, false, false, false, false);

        if (previous is not null)
        {
            await previous.CancelAsync();
            previous.Dispose();
        }

        var tournament = await TournamentLoader.LoadAsync(Id, token);
        if (token.IsCancellationRequested)
        {
            return;
        }

        if (tournament.IsError)
        {
            _loadError = tournament.FirstError.Description;
            return;
        }

        _tournament = tournament.Value;

        // The API refuses a cancelled tournament, so it is not asked.
        if (_tournament.Status == "Cancelled")
        {
            _isCancelled = true;
            return;
        }

        await ReadAsync(token);
    }

    private async Task ReadAsync(CancellationToken token)
    {
        var id = Id;
        var read = await Executor.ExecuteAsync(Api, "GetLineage", ct => LineageApi.GetLineageAsync(id, ct), token);

        if (_isDisposed || id != Id || token.IsCancellationRequested)
        {
            return;
        }

        if (read.IsError)
        {
            _lineage = null;
            _isRefused = IsRefusal(read.FirstError);
            _loadError = _isRefused ? null : read.FirstError.Description;
            return;
        }

        _lineage = read.Value;
        _rate = LineageView.Input(_lineage.LineageRate);
        _donation = LineageView.Input(_lineage.TrophyDonation);
        _finals = _lineage.TypedFinalsGames?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private void Edit(ref string field, ChangeEventArgs args)
    {
        field = args.Value?.ToString() ?? string.Empty;
        _isDirty = true;
        _actionError = null;
    }

    private async Task SaveAsync()
    {
        int finalsNumber = 0;
        var hasFinals = !string.IsNullOrWhiteSpace(_finals);

        if (!LineageView.TryAmount(_rate, out var rate) || !LineageView.TryAmount(_donation, out var donation)
            || (hasFinals && !int.TryParse(_finals, NumberStyles.None, CultureInfo.InvariantCulture, out finalsNumber)))
        {
            (_actionErrorTitle, _actionError) = ("Not Saved", "Enter numbers only.");
            return;
        }

        var id = Id;
        var request = new SetLineageAmountsRequest
        {
            TournamentId = id,
            Amounts = new()
            {
                LineageRate = rate,
                TrophyDonation = donation,
                // Hidden means the website works it out, so what was typed before is dropped.
                TypedFinalsGames = _lineage!.CanTypeFinalsGames && hasFinals ? finalsNumber : null
            }
        };

        _isSaving = true;
        var saved = await Executor.ExecuteAsync(Api, "SetLineageAmounts",
            ct => LineageApi.SetLineageAmountsAsync(id, request, ct), CancellationToken.None);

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
            _isDirty = false;
            Toasts.Show("Amounts Saved", "The lineage amounts were saved.", NotifySeverity.Success);
            await ReadAsync(_work!.Token);
        }

        _isSaving = false;
    }

    private Task StartOfficialAsync()
    {
        if (_lineage!.IsFinal)
        {
            return MakeAsync(acceptsProjected: false);
        }

        _isWarning = true;
        return Task.CompletedTask;
    }

    private async Task MakeAsync(bool acceptsProjected)
    {
        var id = Id;
        var request = new MakeLineageOfficialRequest
        {
            TournamentId = id,
            IncludeSquads = _includeSquads,
            AcceptsProjected = acceptsProjected
        };

        _actionError = null;
        _isMaking = true;
        var made = await Executor.ExecuteAsync(Api, "MakeLineageOfficial",
            ct => LineageApi.MakeLineageOfficialAsync(id, request, ct), CancellationToken.None);

        if (_isDisposed || id != Id)
        {
            return;
        }

        _isWarning = false;

        if (made.IsError)
        {
            ShowActionError("Not Made Official", made.FirstError, "The statement could not be made. Try again.");

            // The data may have changed since the page was read.
            if (!_isRefused && made.FirstError.Type == ErrorType.Conflict)
            {
                await ReadAsync(_work!.Token);
                _isWarning = !acceptsProjected && _lineage is { IsFinal: false };
            }
        }
        else
        {
            Toasts.Show("Statement Made Official", "The PDF is saved with the tournament's artifacts.",
                NotifySeverity.Success);
            await ReadAsync(_work!.Token);
        }

        _isMaking = false;
    }

    // IsRefusal, ShowActionError and Dispose: as in PrizeListPage.razor.cs.
}
```

### Components (`Tournaments/Portal/Lineage/`)

`LineageStatement.razor`

```razor
<section class="ln-paper" aria-labelledby="ln-statement">
    <h2 id="ln-statement">Lineage statement</h2>
    <p class="ln-paper-sub">@Subtitle</p>

    <table class="ln-lines">
        <tbody>
            <tr><th scope="row">Entries</th><td>@LineageView.Count(Lineage.Entries)</td></tr>
            @if (Lineage.Teams is { } teams)
            {
                <tr><th scope="row">Teams</th><td>@LineageView.Count(teams)</td></tr>
            }
            <tr><th scope="row">Qualifying games per squad</th><td>@LineageView.Count(Lineage.GamesPerSquad)</td></tr>
            <tr><th scope="row">Less games not finished</th><td>@LineageView.Count(Lineage.GamesNotFinished)</td></tr>
            <tr><th scope="row">Qualifying games</th><td>@LineageView.Count(Lineage.QualifyingGames)</td></tr>
            <tr>
                <th scope="row">@FinalsLabel</th>
                <td>@LineageView.Count(Lineage.FinalsGames)</td>
            </tr>
            <tr class="ln-sum"><th scope="row">Total games</th><td>@LineageView.Count(Lineage.TotalGames)</td></tr>
            <tr><th scope="row">Lineage rate</th><td>@LineageView.Money(Lineage.LineageRate)</td></tr>
            <tr><th scope="row">Lineage</th><td>@LineageView.Money(Lineage.Lineage)</td></tr>
            <tr><th scope="row">Less trophy donation</th><td>@LineageView.Money(Lineage.TrophyDonation)</td></tr>
            <tr class="ln-owed"><th scope="row">Total to center</th><td>@LineageView.Money(Lineage.AmountOwed)</td></tr>
        </tbody>
    </table>
</section>

@code {
    [Parameter, EditorRequired] public LineageResponse Lineage { get; set; } = default!;
    [Parameter, EditorRequired] public PortalTournament Tournament { get; set; } = default!;

    private string FinalsLabel => LineageView.FinalsLabel(Lineage.FinalistCount);

    private string Subtitle => string.Join(", ",
        new[] { Tournament.BowlingCenterName, Tournament.FormatDates() }.Where(p => !string.IsNullOrWhiteSpace(p)));
}
```

`LineageView` gets:

```csharp
// "Finals games (projected, 32 finalists)" while the games come from the finalist count.
public static string FinalsLabel(int? finalists)
    => finalists is { } count ? $"Finals games (projected, {"finalist".ToQuantity(count)})" : "Finals games";
```

`LineageSquads.razor`

```razor
<section class="mgmt-sheet mgmt-pad" aria-labelledby="ln-squads">
    <h2 id="ln-squads">Games by squad</h2>
    @if (Squads.Count == 0)
    {
        <p>This tournament has no squads yet.</p>
    }
    else
    {
        <table class="neba-table neba-data-table">
            <thead>
                <tr>
                    <th scope="col">Squad</th><th scope="col">Entries</th><th scope="col">Games</th>
                    <th scope="col">Games each</th><th scope="col">Not finished</th>
                </tr>
            </thead>
            <tbody>
                @foreach (var squad in Squads)
                {
                    <tr @key="squad.SquadId" class="@(squad.Source == "Projected" ? "ln-projected" : null)">
                        <td>@LineageView.SquadStart(squad.StartsAt)@(squad.Source == "Projected" ? " (projected)" : "")</td>
                        <td>@squad.Entries</td>
                        <td>@LineageView.Count(squad.Games)</td>
                        <td>@LineageView.Count(squad.GamesPerSquad)</td>
                        <td>@squad.GamesNotFinished</td>
                    </tr>
                }
            </tbody>
        </table>
    }
</section>

@code {
    [Parameter, EditorRequired] public IReadOnlyCollection<LineageSquadResponse> Squads { get; set; } = [];
}
```

Games is the third column, not the last as in the mockup, so a phone keeps it: `neba-data-table` shows columns 1 to 3
and opens the rest on tap.

`LineageOfficial.razor`

```razor
<section class="mgmt-sheet mgmt-pad ln-official" aria-labelledby="ln-official">
    <h2 id="ln-official">Official statement</h2>
    <p>
        Made @LineageView.Made(Official.MadeAtUtc). @LineageView.Count(Official.TotalGames) games,
        <strong>@LineageView.Money(Official.AmountOwed)</strong> to the center.
        @if (Official.ArtifactId is { } artifactId)
        {
            <a class="neba-link" href="@ArtifactFileEndpoint.Href(TournamentId, artifactId)" target="_blank"
               rel="noopener">Open PDF</a>
        }
    </p>
    @if (Lineage.OfficialDiffers)
    {
        <p class="ln-differs" role="status">
            The figures are now @LineageView.Count(Lineage.TotalGames) games and
            @LineageView.Money(Lineage.AmountOwed). Make it official again to replace the saved copy.
        </p>
    }
</section>

@code {
    [Parameter, EditorRequired] public string TournamentId { get; set; } = string.Empty;
    [Parameter, EditorRequired] public OfficialLineageResponse Official { get; set; } = default!;
    [Parameter, EditorRequired] public LineageResponse Lineage { get; set; } = default!;
}
```

`OfficialDiffers` covers games, rate and donation.

### Styles

Theme variables only, except the sheet, which stays white in dark mode on purpose, as paper. Buttons, inputs and
`mgmt-sheet` keep their site styles.

```css
/* LineagePage.razor.css */
.ln-state { display: flex; gap: .75rem; align-items: center; flex-wrap: wrap; }
.ln-badge { border-radius: 99px; padding: .1rem .7rem; font-size: .85rem; font-weight: 600; }
.ln-estimate { background: var(--neba-gold-light); color: var(--neba-on-gold); }
.ln-final { background: var(--neba-blue-700); color: #fff; }
.ln-split { display: grid; grid-template-columns: minmax(0, 26rem) minmax(0, 1fr); gap: 1.25rem; align-items: start; }
.ln-stack { display: grid; grid-template-columns: minmax(0, 1fr); gap: 1.1rem; align-content: start; }
.ln-row { display: flex; gap: 1rem; align-items: flex-end; flex-wrap: wrap; }
.ln-row label { display: block; font-weight: 600; font-size: .85rem; }
.ln-row input[type="text"] { display: block; width: 8rem; text-align: right; }
.ln-row .ln-check { display: flex; gap: .4rem; align-items: center; }
.ln-center { align-items: center; }
.ln-hint { color: var(--neba-text-muted); font-size: .85rem; margin: .4rem 0 0; }
@media (max-width: 1150px) { .ln-split { grid-template-columns: minmax(0, 1fr); } }

/* LineageStatement.razor.css */
.ln-paper { background: #fff; color: #1f2937; border: 1px solid var(--neba-border); box-shadow: var(--neba-shadow-ambient); padding: 1.6rem 1.75rem; }
.ln-paper-sub { color: #5b6472; margin: 0 0 1rem; font-size: .85rem; }
.ln-lines { width: 100%; border-collapse: collapse; font-variant-numeric: tabular-nums; }
.ln-lines th, .ln-lines td { padding: .4rem .5rem; border-bottom: 1px solid #d4d4d4; font-weight: 400; }
.ln-lines th { text-align: left; }
.ln-lines td { text-align: right; }
.ln-sum th, .ln-sum td { font-weight: 700; border-bottom: 2px solid #1f2937; }
.ln-owed th, .ln-owed td { font: 800 1.3rem var(--neba-font-display); border: 0; padding-top: .7rem; }

/* LineageOfficial.razor.css */
.ln-official { border-left: 4px solid var(--neba-blue-700); }
.ln-differs { background: var(--neba-gold-light); color: var(--neba-on-gold); border-radius: var(--neba-radius); padding: .5rem .75rem; margin: .6rem 0 0; }

/* LineageSquads.razor.css */
.ln-projected td { color: var(--neba-text-muted); font-style: italic; }
```

### `Tournaments/Portal/Lineage/LineagePdfEndpoint.cs`

`ScoreSheetEndpoint` with these differences:

```csharp
private const string Route = TournamentPortal.HomeRoute + "/lineage/print";

public static string Href(string tournamentId, bool includeSquads)
    => $"{TournamentPortal.HomeHref(tournamentId)}/lineage/print?includeSquads={(includeSquads ? "true" : "false")}";

// MapLineagePdf(): MapGet(Route, GetAsync).RequireAuthorization(TournamentAreas.LineagePolicy)
// Calls ILineageApi.PrintLineageAsync(id, includeSquads). Fallback file name "lineage.pdf".
// 404: "This tournament was not found." 403: "You may not print this statement."
// 409: "This tournament has no lineage statement." Other: "The statement could not be made. Close this tab and try again."
```

The address sits under the area's own path, as `reports/{report}/print` does for the finals reports.

### Wiring

```csharp
// TournamentAreas.cs
/// <summary>The value of <c>Permissions.ManageLineage.PolicyName</c>, which an attribute cannot read.</summary>
public const string LineagePolicy = "Permission:Tournaments.ManageLineage";

public static readonly TournamentArea Lineage = new()
{
    Name = "Lineage",
    Group = TournamentAreaGroups.Money,
    Path = "lineage",
    Icon = "request_quote",
    Permission = Permissions.ManageLineage
};
// TournamentAreaCatalog.cs: TournamentAreas.Fines, TournamentAreas.Lineage, TournamentAreas.PrizeList, ...
// Program.cs, after app.MapFinalsReport():  app.MapLineagePdf();
// ApiServicesConfiguration.cs
services.RegisterApiEndpoint<ILineageApi>(resilience: options =>
{
    // Making it official builds and uploads a PDF, and may wait on another save.
    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(60);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(70);
    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(120);
    DisableUnsafeRetries(options);
});
```

### Mockups

In `docs/plans/mockups/tournament-lineage-statement/`. The dashed buttons at the bottom right are for review only
(estimate or final, change entries, the typed finals box, dark).

- `option-1.html` (**chosen 2026-12-31**): the statement as a sheet, with amounts, buttons, official block and squads beside it.
- `option-2.html`: one column: amounts, statement, squads.
- `option-3.html`: squads and finals first, adding up to the total, then what NEBA owes.

The phone view hides two squad columns; the page uses `neba-data-table`, where they open on tap.

### Docs

- [ ] `docs/help/lineage.md` with screenshots; `docs/policies/README.md` row for `Tournaments.ManageLineage`.
- [ ] `docs/ubiquitous-language.md`: Lineage, lineage rate, trophy donation, official lineage statement.
- [ ] Design guide: a decision entry for what supersedes D-60 and #316 (projected games, typed finals games, official
  figures, Baker).
- [ ] `docs/go-live/v1.6.0.md`: the `AddTournamentLineage` migration, the script step, and "sign out and in again to
  get Manage Lineage".

### Tests

| Test | Cases |
| --- | --- |
| `LineagePageTests` (bUnit) | loading, refused, cancelled, load error; final and estimate labels; donation emptied is sent as none; finals box shown only when typing is allowed; unsaved amounts turn off print and official; each blocked reason; warning only when projected, and `AcceptsProjected` sent; 409 reloads and warns; non-numbers refused |
| `LineageViewTests` | `Why`, `Blocked`, `TryAmount` (`50,00` and `-5` refused) |
| `LineageOfficialTests` | PDF link only with a file; notice when games or amount differ; none for loaded figures |
| Area catalog, policy and `LineagePdfEndpoint` tests | as the score sheet's: success, 401, 403, 404, 409, failure |
| `tests/e2e/PortalLineage.spec.ts` | save the rate and see the total; make an estimate official through the warning; refused without the permission. Lineage routes in `tests/e2e/mock-api/mock-api-server.ts` |

A `LineageResponseFactory` (listed under Phase 1) builds the responses, wrapped in `StubApiResponse<T>`.

## Commit plan

Each commit builds and passes its own tests. Stage files by name. File lists follow the Phase 1 and Phase 2 sections.

- [x] **1. Add the lineage statement plan and mockups.** `docs/plans/tournament-lineage-statement.md`,
  `docs/plans/mockups/tournament-lineage-statement/`. So the work has its source in the branch.
- [x] **2. Work out lineage games.** `Domain/Lineage/` (facts, games, calculator), `LineageFactsFactory`,
  `LineageSquadFactsFactory`, `LineageCalculatorTests`. The rules alone, with no database, are the part to review
  closest.
- [x] **3. Add the tournament lineage aggregate.** `TournamentLineage`, its ID, `LineageFigures`,
  `TournamentLineageErrors`, two factories, `TournamentLineageTests`. What may be saved and made official.
- [x] **4. Add the tournament lineage table.** Configuration, `DbSet`, migration, its tests. Schema alone.
- [x] **5. Add the Manage Lineage permission.** Permission, role seeder, seeder tests. The endpoints need it.
- [x] **6. Read and print a lineage statement.** `LineageReader`, the lock, sheet, document, sheet builder, DI,
  reader and document tests. Shared by every use case.
- [x] **7. Add the lineage read and amounts endpoints.** `GetLineage`, `SetLineageAmounts`, `LineageResultSender`,
  contracts and `ILineageApi` (those two methods), `LineageResponseFactory`, tests.
- [x] **8. Add the lineage print and official endpoints.** `LineageWriter`, `PrintLineage`, `MakeLineageOfficial`,
  the other two Refit methods, DI, tests. Saving a file is its own review.
- [x] **9. Mock the lineage routes.** `tests/e2e/mock-api/mock-api-server.ts`. Before the page calls them.
- [x] **10. Show the lineage page.** (Leave `HelpDocName` off the header until commit 14.) Area, catalog, client registration, `LineageView` (reading parts), the page with
  amounts, `LineageStatement`, `LineageSquads`, styles, bUnit and catalog tests.
- [x] **11. Print and make the lineage statement official.** `LineagePdfEndpoint`, `Program.cs`, buttons and warning,
  `LineageOfficial`, their tests.
- [x] **12. Test the lineage page end to end.** `tests/e2e/PortalLineage.spec.ts`.
- [x] **13. Load the 2026 lineage figures.** `data-migration/v1.6.0- Lineage 2026.linq`, `docs/go-live/v1.6.0.md`.
  Committed with `Lineage: null` rows; the product owner fills them in when running it.
- [x] **14. Document the lineage statement.** `docs/help/lineage.md` and screenshots (`help-documentation` skill),
  `docs/policies/README.md`, `docs/ubiquitous-language.md`, the design guide decision, `HelpDocName="lineage"`. After the page, so screenshots
  are real.
- [x] **15. Run dotnet format.** Run `dotnet format` at the repo root and commit what it changed, by name. If nothing
  changed, tick the box without committing.
