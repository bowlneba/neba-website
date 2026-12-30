# Any field size for match play

Issue #403. Let match play for any field from 2 to 64, such as 33 or 35, come over from the management software (the Software, `nebamgmt-v3`), and fix the Software's 2027 Senior, Senior / Women and Women fields.

## Implementing this plan

Issue #403, release branch `release/v1.6.0`, working branch `403-matchPlaySize`. This plan covers the website only. "Prompt for the Software" is for a session in `nebamgmt-v3` that the product owner runs: do not do it here.

**Read first**, in order: this section; "Decisions locked in during scoping"; "Commit plan"; then only the sections the current commit needs. The file is about 350 lines: do not read it all, above all not the Software prompt.

**When two parts disagree:** decisions, then the code under "Phase 1: API", then issue #403 and other docs. The repo wins over the plan on a name that does not match: fix the plan when you find one.

**State of the drafts:** nothing was compiled or run. The names and test expectations were checked against the repo by reading it. The placement tests and `SyncMatchPlayTests` use real databases in containers, so Docker must be running.

**Per commit:**

1. Read the commit's entry and its sections.
2. Make the changes in this session, code and tests together.
3. Run `dotnet build`, then only that commit's tests (below). Show failures, not whole logs.
4. Fix failures. Update the plan if the code drifted.
5. Stage files by name, commit with the subject and the attribution lines, and tick the box in "Commit plan". That list is the progress list: a new session starts at the first empty box.

Run the full suite once, at the end.

| Commit | Sections | Tests (`dotnet test --project tests/Neba.Api.Tests`, plus) |
| --- | --- | --- |
| 1 | None | None |
| 2 | Phase 1: Domain, `BracketLayoutTests`, `LegacyMatchPlayBuilderTests` | `--filter-class "*BracketLayoutTests"`, then `--filter-class "*LegacyMatchPlayBuilderTests"` and `--filter-class "*SyncMatchPlay*"` |
| 3 | Phase 1: Series, Legacy, the two placement test sections | `--filter-class "*PlacementPlaySourceTests"` |
| 4 | Phase 1: Docs | None |
| 5 | None | The full suite |

**Do not:**

- Spawn subagents to build this.
- Add a database change, endpoint, contract, permission or website page.
- Change `LegacyMatchPlayBuilder`.
- Change the Software.
- Open a pull request unless asked. The branch holds 3 commits of #320, and #320 rebases onto it.
- Put real bowler names in code, tests or docs. The repo is public.

No mockups: there is no UI.

## Decisions locked in during scoping

All dated 2026-12-30 and made by the product owner unless marked "default".

- **The Software saves the field size as the play-in's round number.** A field of 33 has play-in rows with round 33, then 32, 16 and so on. The Google Sheet paste already stores the number in the sheet. No single "play-in" code.
- **Staff pick a play-in round by its size** (settles #403's Q1, 2026-12-30, supersedes its suggestion of one "Play-in" choice). The Software's round list names every number from 2 to 64, because a row typed by hand does not tell the Software the field size.
- **A mistyped round between 2 and 64 is accepted** as a field size. The sync's other checks still apply. The temporary Series placement reader over the Software (`LegacyPlacementPlaySource`) has no such checks and ranks bowlers on it.
- **#403 is proven by tests.** Seeing 3 play-in matches and 29 byes on the website needs #320's bracket, so that check belongs to #320.
- **This plan covers the website.** The product owner changes the Software, from "Prompt for the Software" below, which also covers those three fields.
- **No new permission, website page, public route or database change.** The only route involved is the `/legacy` match play sync behind its API key.
- **No new performance or security targets.** The sync keeps the safeguards from #315 (`docs/plans/match-play.md`): a tournament's matches are replaced completely or not at all, running it twice gives the same result, two syncs cannot overlap, and a failed check saves nothing and alerts staff.
- **Senior and Women fields are fixed with Senior / Women** in the Software, from 2027 (2026-12-30, supersedes #403, which names only Senior / Women). All three round entries ÷ 5 down and give side cut spots first to bowlers already in. From 2027 a Women tournament has no minimum of 8 finalists; 2026 keeps it. #320's cut rules already treat the three alike. Youth is not changed.
- **Series placement is in scope** (default). Two lists of the old sizes there would call a 33-bowler final "not supported". #403 names only the sync.
- **Branch.** `403-matchPlaySize` is `release/v1.6.0` plus the first 3 commits of #320. #320 (`320-feature-cut-sheet-and-match-play-bracket`) rebases onto this branch once it is done. A #403 pull request merged first takes those 3 commits with it, including the migration `AddTournamentFinalsSettings`: two columns that stay empty until the rest of #320 is in. Do not release v1.6.0 until the rest of #320 is in.

## Phase 1: API

*(Code draft, approved 2026-12-30. Not compiled or run.)*

No database, endpoint, contract or factory change. `LegacyMatchPlayBuilder` needs no change.

### Domain: `Features/Tournaments/Domain/BracketLayout.cs`

Replace the `FieldSizes` array and `IsSupportedFieldSize`:

```csharp
/// <summary>The shape of a single elimination field.</summary>
internal static class BracketLayout
{
    private const int SmallestField = 2;
    private const int LargestField = 64;

    /// <summary>Also tells a round code that counts the bowlers left from the Masters and round robin codes.</summary>
    public static bool IsSupportedFieldSize(int fieldSize) => fieldSize is >= SmallestField and <= LargestField;

    // The other members stay as they are.
}
```

### Series: `Features/Series/WebsitePlacementPlaySource.cs`

Delete `EliminationRounds` and its comment. `using Neba.Api.Features.Tournaments.Domain;` is already there.

```csharp
// Rounds whose number is the count of bowlers left. Other formats say nothing about how far a bowler got.
if (tournament.Matches.Any(m => m.BracketSide is not null || !BracketLayout.IsSupportedFieldSize(m.Round)))
{
    return PlacementPlay.Unavailable("Its finals format is not supported.");
}
```

### Legacy: `Legacy/Tournaments/LegacyPlacementPlaySource.cs`

Delete `EliminationRounds` and its comment. Move the `#pragma warning restore S1135` that follows it to just after the class declaration's opening brace, so the pair still wraps the TODO and the declaration.

```csharp
// The Software's round code is the number of bowlers left. Masters (double elimination) and Invitational
// (round robin) use other codes, which say nothing about how far a bowler got.
var unsupported = rows.Matches.Select(match => match.Round).Where(round => !BracketLayout.IsSupportedFieldSize(round))
    .Distinct().Order().ToList();
```

### Tests: `Features/Tournaments/Domain/BracketLayoutTests.cs`

Replace `IsSupportedFieldSize_ShouldMatchKnownSizes`:

```csharp
[Theory(DisplayName = "IsSupportedFieldSize accepts any field from 2 to 64")]
[InlineData(-101, false, TestDisplayName = "Masters losers code")]
[InlineData(1, false, TestDisplayName = "1")]
[InlineData(2, true, TestDisplayName = "2")]
[InlineData(3, true, TestDisplayName = "3")]
[InlineData(35, true, TestDisplayName = "35")]
[InlineData(64, true, TestDisplayName = "64")]
[InlineData(65, false, TestDisplayName = "65")]
[InlineData(101, false, TestDisplayName = "Masters winners code")]
public void IsSupportedFieldSize_ShouldAcceptTwoToSixtyFour(int fieldSize, bool expected)
{
    // Arrange & Act
    var supported = BracketLayout.IsSupportedFieldSize(fieldSize);

    // Assert
    supported.ShouldBe(expected);
}
```

Add rows to the existing theories:

```csharp
// Rounds_ShouldFollowPlayInsWithFullRounds
[InlineData(33, new[] { 33, 32, 16, 8, 4, 2 }, TestDisplayName = "Field of 33")]
[InlineData(63, new[] { 63, 32, 16, 8, 4, 2 }, TestDisplayName = "Field of 63")]

// BowlersInRound_ShouldCountOnlyPlayIns_ForOpeningRound
[InlineData(33, 33, 2, TestDisplayName = "Play-ins of 33")]
[InlineData(35, 35, 6, TestDisplayName = "Play-ins of 35")]
[InlineData(63, 63, 62, TestDisplayName = "Play-ins of 63")]

// ByeCount_ShouldMatchSoftwareRules
[InlineData(33, 31, TestDisplayName = "33")]
[InlineData(35, 29, TestDisplayName = "35")]
[InlineData(63, 1, TestDisplayName = "63")]

// OpeningPairs_ShouldSkipByes_ForFieldSize
[InlineData(33, new[] { 32, 33 }, TestDisplayName = "Field of 33")]
[InlineData(35, new[] { 32, 33, 31, 34, 30, 35 }, TestDisplayName = "Field of 35")]
```

### Tests: `Legacy/Tournaments/LegacyMatchPlayBuilderTests.cs`

The existing `Bracket` and `EliminatorRows` helpers already build any size.

```csharp
// Build_ShouldPlaceByesAndPlayInWinners_ForFieldSize
[InlineData(3, TestDisplayName = "3")]
[InlineData(33, TestDisplayName = "33")]
[InlineData(35, TestDisplayName = "35")]
[InlineData(63, TestDisplayName = "63")]

// Build_ShouldHalveEachRound_ForEliminator
[InlineData(35, new[] { 3, 16, 8, 4, 2, 1 }, TestDisplayName = "35, with byes")]
```

`Build_ShouldFail_WhenRoundCodeIsUnknown` uses round 10 as the only round, which is now a field of 10 that waits. Use 65 in both rows. Add:

```csharp
[Fact(DisplayName = "A round that is not part of the field fails")]
public void Build_ShouldFail_WhenARoundDoesNotBelongToTheField()
{
    // Arrange
    var rows = Bracket(33);
    rows.Add(Row(99_999, 999, 10, 150, false));

    // Act
    var result = TryBuild(rows);

    // Assert
    result.FirstError.Code.ShouldBe("MatchPlaySync.UnknownRound");
}
```

### Tests: `Features/Series/WebsitePlacementPlaySourceTests.cs`

```csharp
[Fact(DisplayName = "ReadAsync should read a field with a play-in of any size")]
public async Task ReadAsync_ShouldReturnFinishes_WhenThePlayInRoundIsAnOddSize()
{
    // Arrange - a field of 3: seeds 2 and 3 bowl the play-in.
    var bowlers = await AddBowlersAsync(3);
    var tournament = await AddTournamentAsync(bowlers, [(3, 1, 2), (2, 0, 1)]);

    // Act
    var play = await ReadAsync(tournament);

    // Assert
    play.Problem.ShouldBeNull();
    play.MatchPlay[bowlers[1]].Round.ShouldBe(2);
    play.MatchPlay[bowlers[2]].Round.ShouldBe(3);
}
```

### Tests: `Legacy/Tournaments/LegacyPlacementPlaySourceTests.cs`

```csharp
[Fact(DisplayName = "ReadAsync should read a play-in round of any size")]
public async Task ReadAsync_ShouldReturnEliminations_WhenThePlayInRoundIsAnOddSize()
{
    // Arrange
    await AddLegacyTournamentAsync();
    var tournament = await AddTournamentAsync();
    var playInLoser = await AddBowlerAsync(1, "Playin");
    await AddMatchAsync(1, 35, 180, winner: false);

    // Act
    var play = await ReadAsync(tournament.Id);

    // Assert
    play.Problem.ShouldBeNull();
    play.MatchPlay[playInLoser.Id].ShouldBe(new MatchPlayFinish(35, 180));
}
```

The existing unsupported-round cases (101, -101, 999) stay.

### Docs: `docs/go-live/v1.6.0.md`

Add at the end of "Match play from the management software (#315)", apart from its ordered steps:

```markdown
Any field size (#403) is two more management software changes. Release each on its own.

- [ ] Before the deploy: tell staff not to enter or paste match play for a field size such as 33 until the round list
      change is released.
- [ ] Before the deploy: build and test both from "Prompt for the Software" in `docs/plans/match-play-field-size.md`,
      but do not release the round list change yet. Build the field fix without the unreleased registration (#309) and
      match play (#315) changes, so it can be released alone.
- [ ] Any time before the first 2027 Senior, Senior / Women or Women tournament: release the 2027 field fix for those
      types. It does not depend on the website.
- [ ] With or after the #315 management software release, and before the first 2027 final: release the round list
      change, which lets staff pick and view a round such as 33.
```

## Phase 2: UI

No website UI. #320 prints the bracket, for any size from 2 to 64.

## Prompt for the Software (nebamgmt-v3)

> **Goal.** Two changes. The product owner may have started on the round list: look for uncommitted work and branches first, and keep what is there.
>
> 1. From 2027 a finals field can be any size from 2 to 64, such as 33. Match play for it must be recordable by pasting from the Google Sheet and by hand.
> 2. From 2027, Senior, Senior / Women and Women tournaments must work out the finals field the way Singles does.
>
> Cuts and saved data for 2026 and earlier must behave as today. The longer round list shows for every year. This repository is public: put no login, key, server name or bowler name in code, commits or the PR.
>
> **1. Round list.** The round number saved for a play-in is the field size: a field of 33 has play-in rows with round 33, then 32, 16, 8, 4, 2. The website depends on this. Do not add a separate play-in code. The clipboard paste already takes the number from the sheet.
>
> `Tournaments/NEBA.Tournaments.UI/Stats/RoundKeyFactory.cs` names only the old sizes, and `MatchPlayModel.RoundString` (`MatchPlayStatsForm.cs`) throws on any other number. In the `default` case, name every number from 64 down to 2, keeping today's names:
>
> ```csharp
> default:
>     var rounds = new Dictionary<string, int>();
>
>     for (var round = 64; round >= 2; round--)
>     {
>         var name = round == 4 ? "Semi-Finals" : round == 2 ? "Finals" : $"Round of {round}";
>         rounds.Add(name, round);
>     }
>
>     return rounds;
> ```
>
> Masters and Invitational keep their own lists. The issue suggested one "Play-in" choice on screen; a long list of sizes is the simple answer because a hand-entered row does not know the field size. Ask before building anything else.
>
> Also check, and report what you find: the round control in `MatchPlayStatsControl`, `UpdateMatchPlayStatsForm`, `TournamentSummaryForm` (it looks each round up by number), and any code that lists round numbers or field sizes.
>
> **Sheet order.** The website pairs the first round, and the first full round after play-ins, from the order rows were pasted (Stats id order): the sheet must list those two rounds in bracket order, as it does today for 40 or 48. Confirm the sheet does this for a field of 33 and say if it does not.
>
> **2. Senior, Senior / Women and Women fields.** All three are in `Tournaments/NEBA.Tournaments.BusinessLogic/Singles/Cuts`. `SeniorWithWomen` derives from `Senior`, which always passes `StandardFinalists`, so from 2027 the field is still raised to an old size: 47 entries give 12, and should give 9 before side cuts are added. It also passes an empty list to its side cuts instead of the bowlers already in, so side cut spots go by score alone. They must go first to side cut bowlers who already made it.
>
> Move the choice `Standard.CreateFinalists` makes into the base class `Tournament<TScore>` in `Tournaments/NEBA.Tournaments.BusinessLogic/Cuts/TournamentCut.cs`. Use it from `Standard`, `Senior`, `SeniorWithWomen` and `Women`, and delete the private copy in `StandardSinglesTournamentCuts.cs`. Leave the team copy in `MultiSquadTeamTournamentCuts.cs`.
>
> ```csharp
> // Tournaments/NEBA.Tournaments.BusinessLogic/Cuts/TournamentCut.cs, in Tournament<TScore>
> protected static MatchPlay.IFinalists FinalistsFor(BOM.Tournaments.IRules tournamentRules)
> {
>     if (tournamentRules.AdditiveSideCuts)
>     {
>         return new MatchPlay.FloorFinalists(tournamentRules.MaxFinalists);
>     }
>
>     return new MatchPlay.StandardFinalists();
> }
>
> // SeniorTournamentCuts.cs and SeniorWithWomenTournamentCuts.cs, public constructor
> : this(tournamentScores, tournamentRules, squadCutRatio, finalsCutRatio, FinalistsFor(tournamentRules))
>
> // SeniorTournamentCuts.cs, TournamentSideCuts
> // From 2027, side cut spots go first to side cut bowlers who are already in.
> var alreadyIn = tournamentRules.AdditiveSideCuts ? squadCutScores : new List<IBowler>();
>
> var womensCut = new SideCuts.Womens(false, tournamentRules.WomenCutRatio, tournamentScores, alreadyIn, Enumerable.Empty<ICheckIn>(), comparer);
> var superSeniorCut = new SideCuts.SuperSenior(false, tournamentRules.SuperSeniorCutRatio, tournamentScores, alreadyIn, Enumerable.Empty<ICheckIn>(), comparer, womensCut);
> ```
>
> `WomensTournamentCuts.cs` has the same two faults: `WomensFinalists` raises the field to an old size with a minimum of 8, and both side cuts get an empty list. From 2027 it follows the same rules, with no minimum. 2026 keeps the minimum of 8.
>
> ```csharp
> // WomensTournamentCuts.cs, public constructor
> : this(tournamentScores, tournamentRules, squadCutRatio, finalsCutRatio,
>       tournamentRules.AdditiveSideCuts ? FinalistsFor(tournamentRules) : new MatchPlay.WomensFinalists())
>
> // WomensTournamentCuts.cs, TournamentSideCuts
> // From 2027, side cut spots go first to side cut bowlers who are already in.
> var alreadyIn = tournamentRules.AdditiveSideCuts ? squadCutScores : new List<IBowler>();
>
> var superSeniorCut = new SideCuts.SuperSenior(false, tournamentRules.SuperSeniorCutRatio, tournamentScores, alreadyIn, Enumerable.Empty<ICheckIn>(), comparer, null);
> var seniorCut = new SideCuts.Senior(false, tournamentRules.SeniorCutRatio, tournamentScores, alreadyIn, Enumerable.Empty<ICheckIn>(), comparer, null, superSeniorCut, tournamentRules.SeniorsMutuallyExclusive);
> ```
>
> `Youth` also passes the old finalist rule. Do not change it; mention it in your summary. `Senior` and `Women` also pass no check-ins, so a projection ignores squads still to bowl. Report it, do not change it. With no minimum, a 2027 Women tournament with under 10 entries has 1 finalist and under 5 has none: report what the screens do then (`CalculateNumberOfByes(0)` throws).
>
> **Tests** (NUnit, under `Tests`).
>
> *Cuts* (`Tests/Tournaments/Cuts`; `_2027RulesTests.cs` and `BowlerSquad.cs` show the shapes). All figures use a finals ratio of 5, a squad cut ratio of 6, side cut ratios of 7 and no check-ins. For each of `Senior`, `SeniorWithWomen` and `Women`:
> - 47 entries, 2027 rules: 9 finalists before side cuts.
> - 2027 rules, a side cut with 7 to 13 eligible entries (1 spot) whose best eligible bowler already advanced: that bowler fills the spot and no one is added.
> - 47 entries, 2026 rules: 12 finalists, and side cuts still go by score.
>
> For `Women` also: 20 entries give 4 finalists before side cuts under 2027 rules, and 8 under 2026.
>
> *Round list* (`Tests/Tournaments/Stats`): the default list holds every number from 2 to 64 once, with "Semi-Finals" for 4 and "Finals" for 2. `RoundKeyFactory` is `internal` to `NEBA.Tournaments.UI`, so add `[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("NEBA.Tests")]` to that project's `Properties/AssemblyInfo.cs`, as `NEBA.Tournaments.BusinessLogic` does.
>
> **Release order.** The website deploys first: until it does, it refuses match play for a size such as 33. The Senior and Women fix does not depend on the website. No new website call: the match play sync already runs after every add, edit and delete.

## Commit plan

In this order. Each commit builds, passes its own tests and holds the tests for its code. Each message ends with the attribution line the session gives. Tick a box when its commit is in.

- [x] **1. Add the plan for any match play field size**
  - `docs/plans/match-play-field-size.md`
  - So the work has its source in the branch.
- [x] **2. Accept any match play field from 2 to 64**
  - `BracketLayout.cs`, `BracketLayoutTests.cs`, `LegacyMatchPlayBuilderTests.cs`
  - The sync refused a 33-bowler final.
- [x] **3. Count any play-in round in Series placement**
  - `WebsitePlacementPlaySource.cs`, `LegacyPlacementPlaySource.cs` and their tests
  - Both kept their own list of the old sizes. After commit 2, which defines the check they use.
- [x] **4. Add the field size steps to the v1.6.0 go-live list**
  - `docs/go-live/v1.6.0.md`
  - The Software must not record the new sizes before the website accepts them.
- [x] **5. Run dotnet format**
  - Run `dotnet format` at the repo root and commit the files it changed, by name. If nothing changed, tick the box without a commit.
