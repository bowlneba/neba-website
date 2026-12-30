# Match play tie breaker score

Issue #398. Record each bowler's roll-off total when a match play match is tied on score, and tell the webmasters on Discord when a tie needs one. Sets up the bracket in #320.

## Implementing this plan

Issue #398, release branch `release/v1.6.0`, working branch `398-feature-record-a-tie-breaker-score-for-tied-match-play-games`.

**Read first**, in order: this section; "Decisions locked in during scoping"; "Commit plan"; then only the Phase 1 sections the current commit needs. The file is about 390 lines. There is no UI and no mockup.

**When two parts disagree:** decisions, then the code drafts, then issue #398. The issue predates the decisions. The repo wins over the plan on a name that does not match; fix the plan when you find one.

**State of the drafts:** nothing was compiled or run. Signatures and table names were checked against the code by reading it. The Hangfire serialization of `TiedMatch` and the stub SQL are proved by tests in commits 6 and 5. Expect analyzer fixes.

**Per commit:**

1. Read the commit's entry and its sections.
2. Make the changes in this session.
3. Run `dotnet build`, then only that area's tests, for example `dotnet test --filter-class "*MatchTieTests"` or `dotnet test --filter-trait "Component=Tournaments"`. Sync and notice tests: `--filter-trait "Component=Legacy"`. Show failures, not whole logs.
4. Fix failures. Update the plan if the code drifted.
5. Stage files by name, commit with the subject and the attribution line, tick the box.

Run the full suite once, at the end.

**Do not:**

- Spawn subagents to build this.
- Store when a notice was sent, add reminders, or alert on dropped scores.
- Add a UI, endpoint, permission or Software change. Showing the roll-off is #320.
- Add the tie breaker score to any total, average or stat.
- Edit the existing `AddMatchPlay` migration.

**Before commit 3:** use the `add-ef-migration` skill.

**Commit to sections:**

| Commit | Sections |
|---|---|
| 1 | The plan file |
| 2 | Domain (`MatchTie.cs`), Tests (`MatchTieTests.cs`) |
| 3 | Domain (`MatchPlayDefinition.cs`, `MatchPlayErrors.cs`, `MatchCompetitor.cs`, first `Tournament.MatchPlay.cs` bullet), Database, Factories, Tests (negative score, audit snapshot) |
| 4 | Domain (second `Tournament.MatchPlay.cs` bullet, `CarryTieBreakerScores`, `FindStoredTie`, `StoredMatches`), Tests (carry and drop; "an entered score survives a second sync") |
| 5 | Notice, Domain (`FindUnscoredTie`), Tests (`FindUnscoredTie`, `NotifyTiedMatchTests.cs`) |
| 6 | Sync, Domain (`FindNewTies`), Tests (`FindNewTies`, rest of `SyncMatchPlayTests.cs`, serialization) |
| 7 | Docs |
| 8 | None |

**Progress:**

- [x] 1. Add the match play tie breaker plan
- [x] 2. Add the match play tie rule
- [x] 3. Store a tie breaker score on a match competitor
- [x] 4. Keep tie breaker scores across a match play sync
- [x] 5. Add the tied match notice job
- [x] 6. Raise a notice for each new tie
- [x] 7. Document the tie breaker score
- [x] 8. Run `dotnet format`

## Decisions locked in during scoping

All dated 2026-12-29. Made by the product owner unless marked "default".

- The bracket shows the roll-off, built in #320. #398 builds no page. The rule is written into #320.
- One notice per tie, with no reminders. The send time is **not** stored: this is a stopgap until match play is scored on the website. A sync schedules a notice only for a tie the stored matches lack. Supersedes the earlier choice to store the time.
- If a later sync makes a tie breaker score stale (the match is no longer tied, or the round was removed and pasted again), the sync goes through and drops it. A match still tied posts a new notice. This differs from forfeit reasons, which block the sync.
- "The same tie" means the same tied bowlers on the same side and round. A score is kept while that holds, even if both game scores are corrected to a new tied total. If the tied group changes, every score is dropped and a new notice posts (default).
- In an eliminator round, a tie at the cut line counts. Scores are asked from everyone on the cut total; other ties are ignored.
- A forfeit is never a tie: it is stored with no game score. Settles #398's open question 1.
- The score is 0 or more with no maximum, and is never added to the match total or to averages.
- No new permission, endpoint, page or Software change. Not treated as critical (no money or personal data).
- The notice posts 15 minutes after a sync, not at once, and only if the tie is still there, so a score typed wrong and fixed does not raise one (default).
- Accepted: a notice is lost if the process dies between the sync's commit and queuing the notice, or if the post fails every Hangfire retry (the failed job stays in the dashboard).
- Accepted: a tie saved, removed and saved again within 15 minutes can post twice.
- Accepted: scores typed in with SQL leave no audit record.
- Accepted: Discord caps the notice body at 4096 characters, about 25 tied bowlers. A larger cut tie would fail to post.
- The score is stored on the match competitor, so one column serves one-game and two-game (Tournament of Champions) matches (default).

## Phase 1: API

*(Code draft, approved 2026-12-29. Never compiled.)*

### Domain (`src/Neba.Api/Features/Tournaments/Domain/`)

New `MatchTie.cs`:

```csharp
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

// A tie that a roll-off settles: a total held by someone who advanced and someone who did not.
// Covers head-to-head, two-game and eliminator matches.
internal static class MatchTie
{
    public static HashSet<BowlerId> Find(IReadOnlyList<MatchCompetitorDefinition> competitors)
        => competitors
            .Where(c => !c.Forfeited && c.Scores.Count > 0)
            .GroupBy(c => c.Scores.Sum(s => s.Score))
            .Where(total => total.Any(c => c.Won) && total.Any(c => !c.Won))
            .SelectMany(total => total.Select(c => c.BowlerId))
            .ToHashSet();
}

// A Hangfire job argument, so it holds only primitives and typed ids.
// An array: Hangfire would write the type name of a collection-expression list into the job and could not read it back.
internal sealed record TiedMatch(int? BracketSide, short Round, BowlerId[] BowlerIds);
```

`MatchPlayDefinition.cs`: add `int? TieBreakerScore = null` as the last parameter of `MatchCompetitorDefinition`.

`MatchPlayErrors.cs`:

```csharp
public static Error TieBreakerScoreInvalid
    => Error.Validation("MatchCompetitor.TieBreakerScore.Invalid", "A tie breaker score must be 0 or more.");
```

`MatchCompetitor.cs`:

```csharp
/// <summary>Pins bowled in the roll-off, all rounds added; null without a roll-off.</summary>
public int? TieBreakerScore { get; init; }
```

`Create` gains `int? tieBreakerScore = null` after `scores`, returns `MatchPlayErrors.TieBreakerScoreInvalid` when it is below 0, and sets the property.

`Tournament.MatchPlay.cs`:

- `CheckMatch` and `AddMatchCompetitor` pass `TieBreakerScore` to `MatchCompetitor.Create`.
- `CheckMatchPlay` returns `CarryTieBreakerScores(matches.Value)` in place of `matches.Value`.
- New members:

```csharp
// Kept while the same bowlers are tied on the same side and round; otherwise dropped.
private IReadOnlyList<MatchDefinition> CarryTieBreakerScores(IReadOnlyList<MatchDefinition> incoming)
{
    var stored = StoredMatches().ToList();

    return
    [
        .. incoming.Select(match =>
        {
            var tied = MatchTie.Find(match.Competitors);
            if (FindStoredTie(stored, match, tied) is not { } old)
            {
                return match;
            }

            var scores = old.Competitors.ToDictionary(c => c.BowlerId, c => c.TieBreakerScore);

            return match with
            {
                Competitors = [.. match.Competitors.Select(c => tied.Contains(c.BowlerId)
                    ? c with { TieBreakerScore = c.TieBreakerScore ?? scores[c.BowlerId] }
                    : c)]
            };
        })
    ];
}

private static MatchDefinition? FindStoredTie(List<MatchDefinition> stored, MatchDefinition match, HashSet<BowlerId> tied)
    => tied.Count == 0
        ? null
        : stored.Find(s => s.BracketSide == match.BracketSide && s.Round == match.Round
            && MatchTie.Find(s.Competitors).SetEquals(tied));

// Call before the stored matches are removed. Ties that lack a score and were not stored already.
internal IReadOnlyList<TiedMatch> FindNewTies(MatchPlayDefinition target)
{
    var stored = StoredMatches().ToList();

    return
    [
        .. from match in target.Matches
           let tied = MatchTie.Find(match.Competitors)
           where match.Competitors.Any(c => tied.Contains(c.BowlerId) && c.TieBreakerScore is null)
               && FindStoredTie(stored, match, tied) is null
           select new TiedMatch(match.BracketSide?.Value, match.Round, [.. tied])
    ];
}

// The stored match, if it still has this tie and still lacks a score.
internal MatchDefinition? FindUnscoredTie(TiedMatch tie)
    => StoredMatches().FirstOrDefault(match =>
    {
        var tied = MatchTie.Find(match.Competitors);

        return match.BracketSide?.Value == tie.BracketSide && match.Round == tie.Round
            && tied.SetEquals(tie.BowlerIds)
            && match.Competitors.Any(c => tied.Contains(c.BowlerId) && c.TieBreakerScore is null);
    });

private IEnumerable<MatchDefinition> StoredMatches()
{
    var bowlerIds = _finalists.ToDictionary(f => f.Id, f => f.BowlerId);

    return _matches.Select(m => new MatchDefinition(
        m.BracketSide, m.Round, m.MatchNumber, m.AdvancingCount,
        [.. m.Competitors.Select(c => new MatchCompetitorDefinition(
            bowlerIds[c.TournamentFinalistId], c.Won, c.Forfeited, c.ForfeitReason,
            [.. c.Scores.Select(s => new MatchGameScoreDefinition(s.GameNumber, s.BowlerId, s.Score))],
            c.TieBreakerScore))]));
}
```

### Database

`MatchCompetitorConfiguration.cs`:

```csharp
table.HasCheckConstraint("ck_match_competitors_tie_breaker_score", "tie_breaker_score IS NULL OR tie_breaker_score >= 0");
// ...
builder.Property(competitor => competitor.TieBreakerScore).HasColumnName("tie_breaker_score");
```

Migration `AddMatchTieBreaker` (generate with the `add-ef-migration` skill): one nullable integer column, `app.match_competitors.tie_breaker_score`, and its check. `matches` does not change. The table is already audited for changes saved through the app.

### Sync (`src/Neba.Api/Legacy/Tournaments/SyncMatchPlay.cs`)

`ReplaceAsync` returns `ErrorOr<TournamentId>`.

- It begins a repeatable read transaction **before** it loads the tournament. Scores are typed in with SQL, so one written after the load then fails the delete and runs the attempt again, instead of being lost.
- It calls `FindNewTies` before the first `RemoveMatchPlayRows`.
- It schedules the notices **before** the commit. After a commit, a retry finds the ties stored and would skip them. A notice for a rolled-back sync posts nothing wrong, since the job checks the stored match.

```csharp
var newTies = tournament.FindNewTies(target);
// ... replace as now

// Waits, so a score typed wrong and fixed raises nothing.
foreach (var tie in newTies)
{
    jobs.Schedule<NotifyTiedMatchJob>(
        job => job.NotifyAsync(legacyTournamentId, tie, CancellationToken.None), RecheckDelay);
}

await transaction.CommitAsync(ct);
```

`SyncMatchPlaySyncJob.LockKey` gives both jobs their lock key.

### Notice

New `src/Neba.Api/Legacy/Tournaments/NotifyTiedMatch.cs`:

```csharp
internal sealed class NotifyTiedMatchJob(
    AppDbContext db, IKeyedLockProvider locks, IManualInterventionNotifier manualInterventionNotifier)
{
    private static readonly TimeSpan LockWait = TimeSpan.FromMinutes(1);

    public async Task NotifyAsync(int legacyTournamentId, TiedMatch tie, CancellationToken ct)
    {
        using var held = await locks.TryAcquireAsync(SyncMatchPlaySyncJob.LockKey(legacyTournamentId), LockWait, ct)
            ?? throw new InvalidOperationException(string.Create(
                CultureInfo.InvariantCulture, $"A match play sync holds tournament {legacyTournamentId}."));

        var tournament = await db.Tournaments
            .AsNoTracking()
            .Include(t => t.Finalists).ThenInclude(f => f.Bowler)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            .SingleOrDefaultAsync(t => t.LegacyId == legacyTournamentId, ct);

        if (tournament?.FindUnscoredTie(tie) is not { } match)
        {
            return;
        }

        await manualInterventionNotifier.NotifyAsync(Alert(tournament, match), ct);
    }

    private static DiscordAlert Alert(Tournament tournament, MatchDefinition match)
    {
        var tied = MatchTie.Find(match.Competitors);
        var rows = match.Competitors
            .Where(c => tied.Contains(c.BowlerId))
            .Select((c, index) => (Competitor: c, Finalist: tournament.Finalists.Single(f => f.BowlerId == c.BowlerId), Number: index + 1))
            .ToList();

        var comments = rows.Select(r => string.Create(CultureInfo.InvariantCulture,
            $"-- {r.Number}: {r.Finalist.Bowler.Name.ToDisplayName().ReplaceLineEndings(" ")}, website {r.Competitor.BowlerId}, Software {r.Finalist.Bowler.LegacyId}, {(r.Competitor.Won ? "advanced" : "did not advance")}"));
        // <SCORE_n> is a syntax error on purpose, so the statement cannot run unfilled.
        var values = rows.Select(r => string.Create(CultureInfo.InvariantCulture, $"('{r.Finalist.Id}', <SCORE_{r.Number}>)"));
        var side = match.BracketSide is null
            ? "m.bracket_side IS NULL"
            : string.Create(CultureInfo.InvariantCulture, $"m.bracket_side = {match.BracketSide.Value}");

        var sql = string.Create(CultureInfo.InvariantCulture, $"""
            UPDATE app.match_competitors AS c SET tie_breaker_score = v.score
            FROM app.matches AS m, (VALUES {string.Join(", ", values)}) AS v(finalist_id, score)
            WHERE c.match_id = m.id AND c.finalist_id = v.finalist_id
              AND m.round = {match.Round} AND m.match_number = {match.MatchNumber} AND {side};
            """);

        return new DiscordAlert(
            DiscordAlertSeverity.Warning,
            "Match play tie: enter the tie breaker scores",
            string.Join('\n',
                "Enter each bowler's tie breaker score: their total over every roll-off round. Get it from the tournament's score sheets or the Tournament Director. If one cannot be found, do not run this.",
                "In LINQPad, open a new query, set Language to SQL and choose the production website connection. Paste the SQL and replace each `<SCORE_n>` with the score of the bowler on comment line n.",
                "Everyone marked \"advanced\" should have a higher score than everyone marked \"did not advance\".",
                string.Create(CultureInfo.InvariantCulture, $"Expect {rows.Count} rows updated. If not, check the connection and run it again, then ask a developer."),
                "```sql",
                string.Join('\n', comments),
                sql,
                "```"),
            new Dictionary<string, string>
            {
                ["Tournament"] = string.Create(CultureInfo.InvariantCulture, $"{tournament.Name}, {tournament.EndDate:MMMM d, yyyy}"),
                ["Round"] = match.BracketSide is null
                    ? string.Create(CultureInfo.InvariantCulture, $"Round of {match.Round}")
                    : string.Create(CultureInfo.InvariantCulture, $"{match.BracketSide.Name} {match.Round}"),
                ["Match"] = match.MatchNumber.ToString(CultureInfo.InvariantCulture),
                ["Tied score"] = rows[0].Competitor.Scores.Sum(s => s.Score).ToString(CultureInfo.InvariantCulture),
            });
    }
}
```

### Factories

`MatchCompetitorFactory.Create` and `MatchPlayDefinitionFactory.Competitor` gain `int? tieBreakerScore = null` and pass it on.

### Tests

`Features/Tournaments/Domain/MatchTieTests.cs`:

- head-to-head tie; two games tied on total with different games
- eliminator tie at the cut returns only the cut total; an equal total among those out returns nothing
- forfeit, no scores, and an unequal match return nothing

Tournament match play tests:

- a score is carried while the same bowlers are tied, including when only one of the two is filled in
- a score is dropped when the match is no longer tied, is gone, or the tied group changes
- a negative score is refused and zero is accepted
- a changed bracket side drops a score and makes the tie new; `FindUnscoredTie` finds nothing on another side or round
- `FindNewTies`: a new tie once; none for a tie already stored; one again when the tied bowlers change
- `FindUnscoredTie`: the match while any tied score is missing; nothing once all are filled, the match is untied or the tied group changed

`SyncMatchPlayTests.cs`:

- a tie schedules one notice; a second sync schedules none
- an entered score survives a second sync, including one typed in while the sync is writing
- a notice is scheduled even when `Publish` throws
- a tournament before 2026 schedules nothing
- the job mock is strict: `LegacyMatchPlaySamples.Masters2023()` holds one tie (213, losers round 6), so its test needs a `Schedule` setup

`NotifyTiedMatchTests.cs`:

- posts for a tie that lacks scores; posts nothing once scored or untied
- the alert carries both bowlers' ids
- the stub SQL, filled in by comment line, scores only the tied bowlers of its match in the test database
- the title and fields; a name with a line break stays inside its comment

`MatchPlayConfigurationTests.cs`: SQL may set a score of zero but not below.

`BackgroundJobs/DomainEventSerializationTests.cs`: a `TiedMatch` returned by `FindNewTies` (not built by hand) round-trips with the file's `HangfireSettings`.

Update the audit inventory snapshot (`AuditClassificationInventoryTests`).

### Docs

`docs/ubiquitous-language.md`, after "Match Game Score":

> ### Tie Breaker Score
>
> **Definition**: The pins a [Match Competitor](#match-competitor) bowled in the roll-off that settled a tied match, all roll-off rounds added. A tie is a total held by both someone who advanced and someone who did not. It is not part of the match score or any average.
>
> **In Code**:
>
> - Property: `MatchCompetitor.TieBreakerScore`
> - Column: `app.match_competitors.tie_breaker_score`

`docs/go-live/v1.6.0.md`, in the match play section, after the commit run:

> - [ ] About 15 minutes after the run, enter the roll-off scores for each "Match play tie" notice on Discord. In LINQPad, connected to the production website database, fill in the placeholders in the notice's SQL and run it. If the row count differs from the notice, stop and check that match's rows before trying again.

### Deferred

- Entering or prompting for scores on the website (when the website runs match play).
- Showing the roll-off (#320).

## Phase 2: UI

No UI in #398. The bracket in #320 shows the roll-off.

## Commit plan

1. **Add the match play tie breaker plan**: `docs/plans/match-play-tie-breaker.md`. The plan travels with the code.
2. **Add the match play tie rule**: `MatchTie.cs` (with `TiedMatch`), `Features/Tournaments/Domain/MatchTieTests.cs`. One rule that the sync, the notice and later the bracket share.
3. **Store a tie breaker score on a match competitor**: `MatchCompetitor.cs`, `MatchPlayDefinition.cs`, `MatchPlayErrors.cs`, `Tournament.MatchPlay.cs` (create path only), `MatchCompetitorConfiguration.cs`, migration `AddMatchTieBreaker`, both factories, domain tests, audit snapshot. Gives the roll-off a home.
4. **Keep tie breaker scores across a match play sync**: `Tournament.MatchPlay.cs` (`CarryTieBreakerScores`, `FindStoredTie`, `StoredMatches`), domain and sync tests. The sync rebuilds matches, so an entered score would be lost.
5. **Add the tied match notice job**: `NotifyTiedMatch.cs`, `Tournament.MatchPlay.cs` (`FindUnscoredTie`), its tests. Nothing calls it yet.
6. **Raise a notice for each new tie**: `Tournament.MatchPlay.cs` (`FindNewTies`), `SyncMatchPlay.cs`, domain and sync tests including the Masters `Schedule` setup, the `TiedMatch` serialization test.
7. **Document the tie breaker score**: `docs/ubiquitous-language.md`, `docs/go-live/v1.6.0.md`. The webmaster has a step at release.
8. **Run `dotnet format`**
