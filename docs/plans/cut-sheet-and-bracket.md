# Cut sheet and match play bracket

Issue #320. Work out who makes the finals and how, print it as a cut sheet at any point in a tournament, print the match play bracket, and save both as public files when the tournament is completed.

## Implementing this plan

Issue #320, release branch `release/v1.6.0`, working branch `320-feature-cut-sheet-and-match-play-bracket`.

**Read first**, in order: this section; "Decisions locked in during scoping"; "Commit plan"; then only the sections the current commit needs, from the table below. The file is about 780 lines: do not read all of it at once.

**When two parts disagree:** decisions, then "Cut rules", then Phase 1 and Phase 2, then the mockups, then #320 and `docs/design/tournament-portal/README.md`. The repo wins over the plan on a name that does not match: fix the plan when you find one.

**State of the plan:** there are no code drafts, on purpose. You write the code from the rules, tables, worked examples and mockups. Match the shape of the nearest feature that exists:

| For | Look at |
| --- | --- |
| A pure calculator | `T/Domain/SquadCuts/` |
| A reader, and a PDF endpoint | `T/SquadStandingsReader.cs`, `T/PrintSquadScores/` |
| A saved file and its cleanup | `T/AddTournamentArtifact/`, `T/DeleteTournamentArtifact/` |
| An event with a job | `Features/Stats/RegenerateOnMatchPlayReplaced/` |
| A portal page and its PDF address | `P/Artifacts/`, `P/Scores/ScoresPage.razor`, `P/Scores/ScoreSheetEndpoint.cs` |

Class and file names under "new" are proposals. Names of things that exist were checked against the repo on 2026-12-29. "Not checked" lists the rest.

**Per commit:**

1. Read the commit's entry and its sections.
2. Make the changes in this session, code and tests together. Use the repo's skill when one fits: `new-endpoint` (17, 19, 21), `add-ef-migration` (2, 18), `new-background-job` (22), `new-blazor-page` (28), `help-documentation` (32).
3. Run `dotnet build`, then only that area's tests: `dotnet test --filter-class "*FinalsCutCalculatorTests"` for one class, or `--filter-trait "Component=Tournaments"`, `"Component=Legacy"`, or the website component you changed. For browser tests, `npm run test:e2e -- PortalReports.spec.ts`; for commit 28 also `TournamentPortal.spec.ts`. Show failures, not whole logs.
4. Fix failures. Update the plan if the code drifted from it.
5. Stage files by name, commit with the subject and the attribution lines, and tick the box in "Commit plan". That list is the progress list: a new session starts at the first empty box.

Run the full suite once, at the end.

**Do not:**

- Spawn subagents to build this.
- Copy the management software's `ITournamentRules`, or change the management software.
- Change what `IndividualSquadCutCalculator`, `SideCutPlacement` or the squad score sheet does.
- Add a list of allowed field sizes. #403 handles match play for sizes such as 35, and may land before or after this.
- Use Challonge, print seeds on the cut sheet, or call the recap sheet a match slip.
- Print, return or log a forfeit reason, an age or a birth date.
- Build roll call, lanes, score entry or the live bracket (#399, #400, #401).
- Put real bowler names in tests, mock data, screenshots or docs. The repo is public.

**Before specific commits:**

- **1:** check whether `release/v1.6.0` has the tie breaker commits (#398) yet.
- **3:** LINQPad runs the script, by hand, at go-live. Do not run it.
- **5:** write the worked examples as failing tests first. If one cannot pass, stop and say which rule and number disagree: do not change the number.
- **10 to 14:** open the mockup and the printed PDF side by side. Render the PDF to an image and look at it: a passing test does not prove the layout. The mockups are HTML, so expect to adjust sizes in QuestPDF.
- **28 to 30:** compare the page with `reports-option-2.html` in light, dark and at 390 pixels wide.

**What each commit needs:**

| Commit | Sections |
| --- | --- |
| 1 | None |
| 2, 3 | Finals settings from the management software; Tests (Migration) |
| 4, 5 | Cut rules (all of it); The calculation; Tests |
| 6, 7, 9 | Reading the data; What prints (last row of the file table, for 9); Tests |
| 8 | Reading the data; The calculation; Once match play has come over; Tests |
| 10 | What prints (Versions, Cut sheet content); Tests; `cut-sheet.html` |
| 11, 12 | What prints (Versions, Bracket content); Tests; `bracket.html` |
| 13 | What prints (Eliminator content); Tests; `eliminator.html` |
| 14 | What prints (Finals recap sheet content); Once match play has come over; Tests; `finals-recap-sheet.html` |
| 15 | What prints (file table, Versions, Cannot-print reasons); Once match play has come over; Endpoints (Contracts); Tests |
| 16 | Access, in the decisions; Security |
| 17, 19, 21 | Endpoints; Security; Tests |
| 18, 20 | Saving copies; Tests |
| 22, 23, 31 | Saving copies (Who raises the event, Job rules); Tests |
| 24 to 26 | Docs in this phase |
| 27 | The print address; The Reports page (last two rows); Tests |
| 28 to 30 | Phase 2 through its Tests; Security, for 28; `reports-option-2.html` |
| 32 | Docs, under Phase 2 |
| 33 | None |

**Mockups** are in `docs/plans/mockups/cut-sheet-and-bracket/`, listed at the end of Phase 2.

**Still with the product owner:** the 2027 Tournament of Champions rule (#320 Q8). The plan refuses that tournament until it is set, so it blocks nothing here.

## Decisions locked in during scoping

Decided with the product owner on 2026-12-29 unless a line says otherwise.

**How this plan is used.** It holds no code drafts, on purpose. A later session reads it and writes the code (API and UI). It therefore spells out rules, worked examples with expected numbers, files, inputs and outputs, screens and tests.

**High-stakes.** The cut decides who bowls for money. Targets:

| Area | Target | What it leads to here |
| --- | --- | --- |
| Accuracy | Tests reproduce the July 2026 Singles cut sheet, and 35 finalists for the same scores under the 2027 rules. One calculation for every screen and PDF | One pure calculator; the real scores file is a test case |
| Missing data | Warn when a bowler has no birth date or gender on file. With no finals ratio there is no at-large cut, and the Portal Overview says so | Warnings on the result; a "cannot print" reason |
| Speed | Worked out on each request. Largest 2026 singles tournament: 204 entries | No cache, no `ICachedQuery` |
| Two at once | Two jobs for one report cannot overlap; the newest data wins | Keyed lock, and the data is read inside it |
| Privacy | No age or birth date is printed, returned or logged. The projected sheet is for staff | Side cut names only; the permission below |
| Failure | A failed report never blocks completion. It retries, then alerts staff, who can print or save by hand | Separate jobs; the existing Discord job alert |
| Retention | One current copy of each saved report, kept with the tournament | Replace in place; the old file is deleted |

**No finals ratio** (2026-12-30)

- A tournament with no finals ratio still has finals: there is no at-large cut. It is not what NEBA normally wants, but the website allows it. *Supersedes* "With no finals ratio, refuse".
- Staff see this on the Portal Overview, for a tournament the reports apply to: "This tournament has no finals ratio on file, so there will be no at-large cut. That is not the normal setup."
- The squad cut ratio stays required: with none, the reports refuse. The website has no field for either ratio yet. When it gets one, the squad cut ratio is required and the finals ratio optional.

**Access**

- One new permission, "Print Finals Reports", value `Tournaments.PrintFinalsReports`. Admin (through `Permissions.List`), Webmaster, Manager and Tournament Director hold it. It opens the Reports page, prints all its reports and saves copies.
- A saved copy is a public tournament artifact, so anyone can open it. Editing or deleting it uses the artifact permissions that exist (`Tournaments.EditArtifacts`, `Tournaments.DeleteArtifacts`).
- Later reports (#316 to #319) bring their own permissions, and the Reports page then shows each person only what they can open.

**Screen flow**

1. A **Reports** page in the portal lists each report with a Print button that opens the PDF in a new tab.
2. **Cut sheet:** one row. Projected until every squad is fully scored, then final. When it cannot print, the row says why.
3. **Bracket:** before match play comes over, seeds filled in with blank scores and lanes, marked "Before roll call". After that, the real matches.
4. **Finals recap sheet:** one round at a time, chosen on the page, with seed and name filled in and everything else blank. A box keeps or leaves out sheets not yet determined. *Supersedes* the earlier first round only (2026-12-29).
5. **Completing the tournament** saves the final cut sheet and the bracket as public files. Later changes to scores or match play remake them.
6. The page shows when each copy was saved, has a button to remake it, and says when a copy is out of date.

**The rules code**

- Do not copy the management software's `ITournamentRules`, which has a class per season. Use one calculator with two settings: how the field is counted (steps or rounded down) and whether side cuts take at large spots or add spots. The tournament's start date and type choose the settings.
- Only 2026 and later. Earlier tournaments are refused.

**Bracket**

- The website draws it. Challonge is not used (#386, closed).
- One landscape Letter page for any field from 2 to 64: half the bracket comes in from the left, half from the right, with the final in the middle and the champion below it. *Supersedes* the earlier "two pages above 32". A test drew every size from 4 to 64 this way. Names print at 9 points for small fields. In the mockups, which have some long names and bold winners, they print at 6.4 points for 35 finalists and 5.8 for 64.
- An eliminator prints as a list in score order with a cut line, one section per round.

**Not in scope:** roll call, replacements, recording roll-offs and lanes (#399); entering match play (#400); the live bracket (#401); Masters and Invitational (#402); Doubles and Trios (#404); field sizes the management software does not list (#403). There are no sponsor logos beyond the header.

**#403 comes first for 2027.** `BracketLayout.IsSupportedFieldSize` refuses a size such as 35, so match play for it does not reach the website. This plan must not add its own list of sizes: the bracket works for any size from 2 to 64, whichever ticket lands first.

**Defaults taken while drafting** (the product owner can change any)

- A squad with no paid entries and no scores is left out. It holds no spot and does not keep the sheet projected.
- A truncated tournament saves nothing by itself, since it may have had no finals. Staff can still print and save by hand. A cancelled one has no reports.
- Youth has no cut rule from the product owner, so its reports are refused, like Masters, Invitational and teams.
- #320 names Singles, Non-Champions and Senior / Women for the 2027 rules. Senior and Women on their own follow them too.
- The Women's minimum of 8 finalists is dropped for 2026 as well as 2027. The management software still uses it in 2026.
- 2026 tournaments that are already complete keep the workbook printouts staff upload (D-62). Nothing is made for them in bulk.
- The bracket and finals recap sheet need every squad scored: until then the seeds are not known.
- A saved copy never carries warnings. Those show on the Reports page only.
- **Match play holds more of the bowlers tied in a roll-off than there were spots** (the one who lost it took the place of someone absent): the sheet marks each "In finals" and names no winner, since the data cannot tell. #399 records it.
- A bowler whose record cannot say whether they fit a side cut goes in no side cut, as on the Scores page.
- A tournament with no finals format on file prints a bracket, as the match play sync already assumes.

**Settled after the API draft** (2026-12-29)

- **A finalist who qualifies but does not bowl in the finals:** the name stays in its list on the public cut sheet, marked "Did not bowl finals". Whoever took the spot shows under At Large, marked "Replacement". #399 Q7 can change it later.
- **A tied match with no roll-off entered** (#320 Q7): "Roll-off not entered" shows inside the match. Who advanced still shows.
- **A finalist with no seed** (#320 Q5): the seed is left blank. Only eliminators can have this.
- **A tie for the last at large spot, from 2027, when one of those tied would also get in through a side cut:** that bowler does not roll off. They are in through the side cut. If more bowlers are still tied than there are spots, the others roll off.
- **Two Seniors tie for the last at large spot, from 2027, with one Senior spot open:** both are in, one through the side cut and one at large. They do not roll off. The open side cut spots are used first, then at large. The same goes for any side cut.

**Settled from the mockups** (2026-12-29)

- The Reports page is the table (option 2). It may change after the first tournaments.
- A tie prints as score, dash, roll-off: "235-40" and "235-32". *Supersedes* "Roll-off 110 to 100" under the match. It applies to every bracket and to eliminators.
- A Tournament of Champions match prints the total only. *Supersedes* "both games and the total".
- The champion prints below the bracket, bottom middle.
- A match has one lane pair, printed inside the match between the two bowlers.
- An eliminator prints its rounds in two columns.
- The cut score prints in the heading of a squad, side cut and at large, bold and to the right, with no word such as "line".
- The cut sheet never shows seeds. #399 adds a roll call sheet that does.
- What earlier drafts called match slips is the **Finals Recap Sheet**. Use that name on the page, in the code and in the docs.
- Each recap sheet for a match, except the final's, has the line "Winner to Lanes ____ and Loser turns in sheet".
- Eliminators get recap sheets too, without that line, since an eliminator round is not a match.

## Cut rules

These replace anything different in `docs/design/tournament-portal/README.md`, "How the management software works out finals", which describes the management software.

### Settings by season and type

| Tournament | 2026 | From 2027 |
| --- | --- | --- |
| Singles, Non-Champions, Senior, Women, Senior / Women | Steps; side cuts take at large spots | Rounded down; side cuts add spots |
| Tournament of Champions | Same as Singles, at least 16 finalists, no guaranteed Senior spot | Refused: "The 2027 rule for the Tournament of Champions is not set." (#320 Q8) |
| Anything else | Refused | Refused |

The year is that of `Tournament.StartDate`.

### Words

- **Entry:** a paid registration, or a bowler with a score and no registration, in one squad. A bowler in two squads is two entries.
- **Scored squad:** at least one bowler has every game. Same test as `SquadStandings.IsPartlyImported`: when nobody has every game, the squad counts as still to bowl.
- **Finished score:** a score with every game. Only finished scores can advance.
- **Best score:** a bowler's highest finished total in the tournament.
- **Score order:** total, then high game, then the next highest games, then name. It is the order `IndividualSquadCutCalculator` already uses.

### Steps

1. **Field.** E = all entries, scored or not. R = the finals ratio (5).
   - *Steps (2026):* the smallest of 4, 6, 8, 12, 16, 24, 32, 40, 48, 56, 64 that is at least E ÷ R; 64 when none is.
   - *Rounded down (2027):* E ÷ R, rounded down. No upper limit here: step 7 applies the 64.
   - *Tournament of Champions (2026):* never below 16. Apply this here, before at large is worked out.
2. **Squad cut.** `IndividualSquadCutCalculator` as it is: E of the squad ÷ the squad ratio, rounded down, at least 1; everyone tied at the line advances; each squad stands alone. A bowler who advances from two squads is one qualifier.
3. **Held spots.** A squad still to bowl holds its own squad spots (its entries ÷ the squad ratio, rounded down, at least 1).
4. **Who is in which side cut.** Take the tournament's side cuts in priority order; those that share a priority are one pool.
   - Each entry goes to the first pool it fits, by gender and by age on that squad's date (`SideCut.Matches`).
   - Pool spots = its entries ÷ its ratio, rounded down. Entries in squads still to bowl count.
   - A pool with no spot gives its entries to the next pool they fit. A pool with a spot keeps them, and they count nowhere else.
   - The answer can be unknown, when the record lacks a gender or birth date a side cut needs. Stop at the first pool where it is: that entry is in no pool, and the bowler counts in the warning. A pool that keeps an entry ends the search, so later pools are never asked. Example, with Women before Senior: a woman with no birth date is in Women when Women has a spot, with no warning; when Women has no spot, she is in no pool, with a warning.
5. **Side cut spots and at large.** The order depends on the season.
   - *2026:* side cuts first. In each pool, bowlers who made a squad cut fill spots first, in score order; the rest go to the best remaining scores. Then at large spots = field − squad qualifiers − side cut bowlers who missed the squad cut − held spots.
   - *2027:* at large first. At large spots = field − squad qualifiers − held spots. Then in each pool, bowlers already in (squad or at large) fill spots first, and the rest go to the best remaining scores and are **added** to the field.
   - At large spots are never below 1. When the sum gives 0 or less, there is one, and the field becomes squad qualifiers + held spots + 1 (in 2026, + side cut bowlers who missed the squad cut).
   - At large goes to the best scores among bowlers not yet in.
6. **Ties.** There is a roll-off only when it changes who gets in. The sheet lists everyone in it and how many spots they roll for, and names no winner. The field counts the spots, not the bowlers tied.
   - *At the at large line:* look at every bowler on that score who is not in yet. The spots are the at large spots left after higher scores, plus, for each pool, its open spots or its bowlers in the tie, whichever is fewer. Pool spots go first. A pool spot nobody in the tie can use goes to that pool's next best score.
     1. When everyone tied fits, all are in.
     2. Otherwise, a pool whose tied bowlers all fit its open spots takes them, and they leave the tie. The rest roll off for the spots left.
     3. When a pool still in the tie has open spots, the sheet adds how many must go to it: "3 bowlers for 2 spots, at least 1 from Senior".
   - *In 2026,* side cuts go first, so the same rule covers a tie for the last side cut spot when those tied are on the at large line. Above that line, the ones who miss the side cut spot get in at large, so there is no roll-off. The at large spots are the same whoever fills the side cut.
   - *Below the at large line,* a tie for the last side cut spot is a roll-off within that pool.
   - A tie across seeds 64 and 65 is a roll-off too (step 7).
7. **Seeds.**
   - One leader per scored squad (first in score order). A bowler who leads two squads is one leader, and nobody moves up.
   - Leaders first, in order of best score. Everyone else follows in order of best score.
   - Bowlers in a roll-off share the seeds they roll for.
   - Seeds 65 and lower do not make the bracket; they cash. A tie across 64 and 65 is a roll-off.
   - **Finalist** means seed 64 or better, or a held spot. The finalist count on the sheet is never above 64, and those who only cash are not in it.
   - Held spots have no seed, so seeds are worked out only when every squad is scored.
8. **Cashers.**
   - *2026:* spots = (E − 64 × R) ÷ R, rounded down, at least 0, **plus** one for each side cut bowler who missed the squad cut and scored below the line at large would have had with no side cuts (field − squad qualifiers − held spots). They go to the next best scores after the finalists. Everyone tied at the last one cashes. Those who lose a roll-off are the next best scores, so they take cash spots first: until it is settled, the roll-off's box adds "The others cash", and the cash list holds the spots left after them.
   - *2027:* seeds 65 and lower only.
9. **Marks.** A side cut bowler is "Squad" when they made a squad cut, "At large" when they would have made at large without the side cut, and otherwise is in only through the side cut. A bowler with two or more entries is marked as a re-entry.
10. **Outside looking in** (projected only): the first five best scores that are not in and do not cash.

### With no finals ratio

Both seasons then work the same way, and steps 1, 5, 6 and 8 change:

- There is no field size, no minimum field (Tournament of Champions included), no at large spot, no line with no side cuts and no 2026 cash formula.
- Finalists are the squad qualifiers, the held spots and each pool's guaranteed spots. A pool's spots go to bowlers who made a squad cut first, in score order; the rest go to the best remaining scores and are added. No side cut bowler is marked "At large".
- A tie for a pool's last spot is a roll-off within that pool.
- Seeds, the cap of 64 and first five out work as above.
- The cut sheet has no At Large section. Once match play has come over, a finalist who was not calculated is still marked "Replacement", and is added under an At Large heading that holds only replacements.

### Once match play has come over

Match play syncs after each round, and `Tournament.Finalists` holds only the bowlers in the rounds saved so far. With 35 finalists, after the play-in it holds 6. So there are three states:

| State | Test | What the reports use |
| --- | --- | --- |
| None | No matches | The calculated cut |
| Play-in only | Fewer finalists than the highest round in the matches | Play-in matches from match play. The byes are the calculated finalists who are not in the play-in, in seed order, until every bye is filled. The cut sheet compares nothing |
| Come over | As many finalists as the highest round | Only the bowlers and matches in match play |

"Come over" means the last row everywhere in this plan. A field with no play-in goes straight to it. In the play-in state, a finalist who did not show can still hold a bye, since the website does not know until the next round is saved. Staff correct those sheets by hand until #399.

*Example:* 35 finalists, only the round of 35 saved. The cut sheet has no marks from match play. The bracket shows the 3 play-in results, their winners in the round of 32, and seeds 1 to 29 from the cut. The round of 32 has 16 recap sheets, none undetermined.

Once it has come over, the bracket uses its bowlers and stored seeds. **An eliminator's seeds can be blank:** the sync never sets them, and a go-live step fills some in. Print the blank, and order those bowlers by calculated seed, then by name, where a report needs seed order.

The cut sheet keeps the calculated lists and compares. This lives in `FinalsCutOutcome.cs`, not in the PDF code:

- **Bowlers in a roll-off**, by how many of them are in match play:

  | In match play | Marks |
  | --- | --- |
  | As many as there were spots, or fewer | Those in it are marked "Advanced" |
  | More | Those in it are marked "In finals" |

  They stay in the roll-off's box and are never marked "Replacement".
- **Other finalists:** one who is not in match play is marked "Did not bowl finals", where they are listed.
- **A match play finalist who was not calculated,** and was not in a roll-off, is added under At Large, marked "Replacement". One who was on the cash list leaves it.
- A bowler who only cashes is not a finalist, so "Did not bowl finals" never applies.

### Worked examples

Checked on 2026-12-29 with a throwaway script that follows the steps above. Turn each into a test.

**1. July 2026 Singles, 2026 rules.** Scores: `data-migration/qualifying-scores/2026-07-Singles.json` (squad ratio 6, finals ratio 5). The file has no ages. In the test, give one side cut (ratio 7) to the bowlers whose best scores are 1098, 1055, 1041 and 1040 and to enough of the lowest scorers to make 28 entries. Two bowlers have a best of 1040; either will do.

| Figure | Expected |
| --- | --- |
| Entries, bowlers | 161, 118 |
| Field | 40 |
| Squads in file order: entries, spots, line, advancing | 32, 5, 1083, 5; 80, 13, 1102, 13; 49, 8, 1107, 8 |
| Side cut | 28 entries, 4 spots: 1098, 1055, 1041, 1040. The 1098 is marked "At large" |
| At large | 10: 1096, 1093, 1090, 1087, 1079, 1072, 1071, 1070, 1068, 1065 |
| Line with no side cuts | 1058 |
| Cash | 3: 1058, 1058, 1058 |
| First seeds | 1249, 1227, 1127 (the leaders), then 1210, 1209, 1203 |

The entries, field, squad spots and squad lines match the printed sheet from that tournament.

**2. Same scores, 2027 rules.** Field 32; at large 6: 1098, 1096, 1093, 1090, 1087, 1079; side cut adds 1055, 1041, 1040; **35 finalists**; no cashers; 29 byes and 3 play-in matches (seeds 30 to 35).

**3. Same scores, 2027 rules, third squad paid but not bowled.** Entries still 161, field 32. The third squad holds 8. At large 6: 1096, 1093, 1090, 1087, 1079, 1078. Side cut adds 1055, 1041, 1040, 1008. 36 finalists counting the 8 held. First five out: 1072, 1071, 1070, 1068, 1058.

**4. One squad of 24.** 2027: field 4, squad cut takes 4, one at large spot is added, 5 finalists. 2026: field 6, squad cut 4, at large 2.

**5. 47 entries in squads of 24 and 23, 2027, no ties, no side cuts.** Field 9, squad cuts 4 and 3, at large 2.

**6. More than 64.** 343 entries in squads of 86, 86, 86 and 85, 2027, no repeat bowlers, no ties: field 68, 64 finalists (the number on the sheet), 4 cash.

**7. A side cut with no spot.** One squad of 40, 2027. Side cuts in order: Women, then Senior, ratio 7. Six women, two of them 50 or over; five men 50 or over. Women: 6 entries, no spot. Senior: 5 + 2 = 7 entries, 1 spot. With nobody from either in the squad cut or at large, field 8 + 1 = 9.

**8. Seven women instead of six, the rest as in 7** (two of the seven are 50 or over). Women: 1 spot, and all seven stay there. Senior: 5 entries, no spot.

**9. A bowler in two squads.** 25 finalists, 10 spots in each of two squads, no side cuts.

| Case | Expected |
| --- | --- |
| Qualifies in the morning, then leads the afternoon | In both lists, the afternoon one marked. One finalist, seeded with the leaders. 19 from squads, 6 at large |
| Qualifies in both, leads neither, afternoon score higher | In both lists. Seeded on the afternoon score, and the mark names it. 19 and 6 |
| The same, morning score higher | Seeded on the morning score, and the afternoon mark names it. 19 and 6 |
| The 11th bowler in either squad | Not in the squad cut: the line stays at 10th. Can still make at large |
| Two bowlers each qualify in both | 18 from squads, 7 at large |
| A tie at 10th in a squad | Everyone on that score advances, with the repeat qualifier counted as usual |
| A bowler who qualifies once | Not affected |

**10. Leader who scored higher elsewhere.** A bowler is 5th in the morning at +100 and leads the afternoon at +80. Another leads the morning at +120. The first bowler is seed 2, on +100.

**11. At large tie with a side cut bowler, 2027.** One at large spot is left, and two bowlers tie for it at 1050. One of them is the best remaining Senior, and Senior has an open spot. The Senior is in through the side cut, the other takes the at large spot, and there is no roll-off. With a third bowler at 1050, the two others roll off for one spot.

**12. Two Seniors tie above the at large line, 2026.** Field less squad qualifiers is 4, and Senior has 1 spot. Scores not yet in: 1098 and 1098 (Seniors), 1070, 1065, 1060. One Senior takes the side cut spot and the other gets in at large with 1070 and 1065. No roll-off.

**13. Two Seniors tie at the at large line, 2027.** One at large spot and one Senior spot are open. Scores: 1050 and 1050 (Seniors), 1040. Both Seniors are in, with no roll-off. With a third bowler at 1050 who is not a Senior: 3 bowlers for 2 spots, at least 1 from Senior.

**14. The same line for both, 2026.** Field less squad qualifiers is 3, and Senior has 1 spot, so 2 are at large. Scores: 1080, then 1060 and 1060 (Seniors) and 1060. The 1080 is in. The rest: 3 bowlers for 2 spots, at least 1 from Senior.

**15. A squad tie that uses up the field, 2027.** One squad of 24, with 6 bowlers through on a tie. Field 4, at large 1, 7 finalists.

**16. More open side cut spots than tied bowlers, 2027.** One at large spot and two Senior spots are open. Scores: 1050 (a Senior), 1050 and 1050 (not Seniors), 1030 (a Senior). The Senior on 1050 is in through the side cut. The other two roll off for 1 spot. The 1030 takes the second Senior spot.

**17. Tournament of Champions, 2026.** 60 entries: 12 by the steps, raised to the minimum of 16.

**18. No finals ratio.** One squad of 24, squad ratio 6, no ties: 4 finalists and no at large. With a side cut (ratio 7) of 7 of those entries, none in the squad cut: 5 finalists.

The tie rule in step 6 was checked on 2026-12-29 against 70,000 random small fields: with side cut spots used first, every order the tied bowlers could finish in gives the same field size and fills the spots as shown.

## Phase 1: API

*(Functional draft, approved 2026-12-29. No code drafts, on purpose.)*

Paths are under `src/Neba.Api/` unless they say otherwise. `T/` stands for `Features/Tournaments/`.

### Finals settings from the management software

The website stores `SquadCutRatio` and `GamesPerSquad` but not the finals ratio or the finals format, and this ticket needs both.

| File | Change |
| --- | --- |
| `T/Domain/FinalsFormat.cs` (new) | SmartEnum: `Bracket` (1), `Eliminator` (2). The management software uses 0 and 1 |
| `T/Domain/Tournament.cs` | `FinalsRatio` (`decimal?`) and `FinalsFormat` (nullable). Extend `SetSquadSettings` to take them, with the same 1 to 99.9 check on the ratio. Allowed on a finished tournament, as today |
| `T/Domain/TournamentErrors.cs` | `FinalsRatioOutOfRange` |
| `Legacy/Tournaments/LegacySquadSettings.cs` | Also read `Tournaments.FinalsRatio` and `Tournaments_SinglesTournament.FinalsFormat` (left join; a team tournament has no row there). Below 1 or above 99.9 becomes null, as for the squad ratio. `NewTournament` and `SyncSquadScores` already call this, so both stay current |
| `Database/Configurations/TournamentConfiguration.cs` | `finals_ratio` numeric(3,1) null, `finals_format` int null. A null format counts as `Bracket` wherever it is read |
| `data-migration/v1.6.0- Squad Cut Settings.linq` | Fill the two new columns as well. The script has not been run in production, so extend it instead of adding another |

No change to the management software: these are reads, and completion already calls the website. #403 covers what it needs for 2027 fields.

### The calculation

New folder `T/Domain/FinalsCuts/`. Pure: no database, clock or logging. Everything is `internal`.

| File | What it does |
| --- | --- |
| `FinalsCutRules.cs` | Field method, side cut method and minimum field. `For(type, startDate)` returns the settings, or an error that says why there are none |
| `FinalsCutField.cs` | Input: squads in bowling order (id, `SquadStandings`, paid entries), the squad and finals ratios, side cut pools in order, and for each entry the side cuts it fits and whether that is unknown |
| `FinalsCutCalculator.cs` | Steps 1 to 10 above. Uses the squad standings it is given and does not redo squad cuts |
| `FinalsCutOutcome.cs` | Compares the result with the bowlers in match play, and gives each one's mark. See "Once match play has come over" |
| `FinalsCut.cs` | Result: entries, bowlers, field, finalist count, `IsProjected`; per squad (entries, spots, line, qualifiers, or held spots); per pool (names, entries, spots, bowlers and their mark); at large (spots, line, line with no side cuts, bowlers); roll-offs (what for, spots, bowlers); cashers; seeds; first five out; how many bowlers have no birth date or gender |

- Competitors are `Ulid`s, as in `SquadCuts`, so teams can use this later (#404).
- `SideCutPlacement.Place` gives the first side cut a bowler fits, with no roll-down. Do not change it: it labels rows on other pages. Step 4 needs its own code, built on `SideCut.Matches`.
- All division is in `decimal`.

### Reading the data

`SquadStandingsReader` loads scores, paid registrations and side cuts, but answers "no scores" for a Tournament of Champions because of `TournamentType.ShowsSquadScores`. The 2026 one needs a cut sheet.

| File | Change |
| --- | --- |
| `T/QualifyingFieldReader.cs` (new) | The loading half of `SquadStandingsReader`, moved: tournament, squads, scores, paid registrations, side cuts, bowlers, name order. No type check. It always loads side cuts: the old code skips them when there are no scores, and a projected sheet needs them |
| `T/SquadStandingsReader.cs` | Uses it, and keeps its own type and Cancelled checks. What it returns does not change |
| `T/FinalsCutReader.cs` (new) | Reads the field, works out squad standings and the finals cut, and returns the cut with bowler names, squad start times and side cut names. Returns an error with the reason when there is no rule, no squad ratio or no entries |
| `T/FinalsMatchPlayReader.cs` (new) | `Finalists` and `Matches` with competitors and scores, and which of the three match play states it is in, as a print-ready record. **Never selects `ForfeitReason`** |
| `T/ReportHeadingReader.cs` (new) | Tournament name, center, dates and logo. Moved out of `PrintSquadScoresQueryHandler`, with its 7-day logo cache and its rule that a missing logo never stops a report |

A bowler whose record has no birth date counts as unknown only when a side cut of the tournament needs it. `SideCut.Matches` already answers null in just that case.

### What prints

New folder `T/FinalsReports/`.

| File | What it does |
| --- | --- |
| `T/Domain/FinalsReport.cs` | SmartEnum: `CutSheet` (1), `Bracket` (2), `FinalsRecapSheet` (3), each with a display name, an address segment and whether a copy is saved. The recap sheet is not saved |
| `FinalsReportBuilder.cs` | For a tournament and a report: whether it can print, why not, which version it is, warnings, and the PDF. The page, the print endpoints and the save job all go through it |
| `CutSheetDocument.cs` | Portrait |
| `BracketDocument.cs`, `BracketDrawing.cs` | Landscape. The drawing places slots and lines and is tested without a PDF |
| `EliminatorDocument.cs` | Portrait |
| `FinalsRecapSheetDocument.cs` | Portrait, several sheets to a page |
| `Reports/ReportDocument.cs`, `ReportHeading.cs` (edit) | A landscape option, and an optional third heading line for "Projected" or "Before roll call". The squad score sheet must print as it does today |

**Versions**

| Report | State | Version |
| --- | --- | --- |
| Cut sheet | A squad is still to bowl | Projected |
| Cut sheet | Every squad is scored | Final |
| Bracket, recap sheet | A squad is still to bowl | Cannot print: "Every squad must be scored first." |
| Bracket | All scored, no match play or play-in only | Before roll call: calculated seeds, play-in results when there are any; lanes and other scores blank |
| Bracket | Match play has come over | Final. The field size is the highest round in the matches. Rounds not entered yet print as blank lines |
| Bracket, recap sheet | Tournament of Champions from 2027 | Print only once match play has come over |
| Recap sheet | All scored, no match play or play-in only | Before roll call: calculated seeds |
| Recap sheet | Match play has come over | Final: seeds from match play |

Once match play has come over, the bracket and recap sheet need no scores and no ratios: a squad still to score or a missing ratio does not stop them. Only the first three reasons below do.

**Cannot-print reasons**, shown to staff as written. Give the first that applies.

| Reason | Text |
| --- | --- |
| Cancelled | "This tournament was cancelled, so it has no reports." |
| Before 2026 | "Reports start with 2026 tournaments." |
| Type with no cut rule | "There is no cut rule for this type of tournament." |
| Tournament of Champions from 2027 | "The 2027 rule for the Tournament of Champions is not set." |
| No entries | "No one has entered yet." |
| No squad cut ratio | "This tournament has no squad cut ratio on file." |
| A squad still to score (not the cut sheet) | "Every squad must be scored first." |

**Cut sheet content**, in order

1. Header line: entries, bowlers, finalists, entries in each side cut. A projected sheet says "Projected" and gives the time it was made.
2. Each squad: day and time with the cut score at the right of the heading, entries, spots, and its qualifiers with totals. A tie says "9 advance because of a tie". A bowler who advanced earlier gets "Advanced Sat 9 AM", as on the score sheet, plus the score that seeds them: "Advanced Sat 9 AM, seeded on 1455". A squad still to bowl shows paid entries and held spots.
3. Each side cut with an entry: name, with the lowest score that filled a spot at the right of the heading, entries, spots, and who filled them, marked "Squad", "At large" or unmarked. A side cut with no spot says where its bowlers counted ("Counted in Senior"), and that side cut says how many it took in ("Includes 6 from Super Senior"). Side cuts that share a priority print as one, with their names joined: "Senior / Women".
4. At large: the cut score at the right of the heading, spots ("5 spots, 1 by roll-off" when there is one), and bowlers with totals. Bowlers in a roll-off are listed only in its box. Re-entries are marked. On a projected sheet, a bowler entered in a squad still to bowl is marked with that squad.
5. Roll-offs, each with the tied bowlers and "2 bowlers for 1 spot at large", with the side cut's minimum when there is one (step 6), and their marks once match play has come over.
6. Cash spots, when there are any.
7. First five out, projected only.
8. A key line, starting "The score in a heading is the lowest that got in." Then one sentence for each mark on the sheet, and none for a mark that is not:
   - "Squad: also made a squad cut."
   - "At large: also made at large." In 2026: "At large: would have made at large without the side cut."
   - "Re-entry: bowled more than one squad."
   - "Advanced: won the roll-off." Only for the roll-off mark, not "Advanced Sat 9 AM".
   - "In finals: won the roll-off or took an open spot."
   - "Replacement: took the spot of someone who did not bowl the finals, and does not change the heading score."

A squad still to bowl and a side cut with no spot have no score in the heading. Squads print three across, then side cuts, at large, and the rest in three columns.

**Bracket content**

- A slot shows seed, name and score. The winner is bold.
- The lane pair ("Lanes 5-6") sits inside the match, centered between the first bowler's line and the second bowler's name. Blank until #399. It fits at 64 finalists.
- Use one name size for the whole page: the largest that fits, at most 9 points. From the second column on, first and last names go on two lines, and the score shares the last name's line.
- Each column is as wide as its own longest name and score, and the same on both sides. Do not size every column to the longest name on the page: that made names about a sixth smaller.
- The champion prints below the bracket in the bottom middle, on one line, larger than the other names, clear of every bracket line. Before match play: "Champion" and a blank line.
- Tournament of Champions: the total of the two games, not each game.
- Forfeit: "Forfeit" in place of a score, never the reason.
- Tie: "235-40", the score and then the roll-off score, for both bowlers. When any match has one, the footer says "235-40 means a score of 235 and 40 in the roll-off". With no roll-off entered, "Roll-off not entered" sits inside the match under the lanes, or beside them when the match is too tight for two lines.
- With a play-in, the opening column holds only those matches, and byes start one column in. Position comes from `Match.Round` and `Match.MatchNumber`, never from comparing scores.
- Before roll call, each spot in a roll-off is one slot that shows everyone in it. Two spots make two slots with the same text. Two bowlers show as last names, "Blackwater / Pinecroft"; three or more show as "3 bowlers", and the cut sheet names them. "Roll-off" sits under the line. Full names made every name on the page smaller.

**Eliminator content:** one section per round, in two columns, read left to right and then down. A section is not split across pages unless it is longer than a page. Each has the number of bowlers and how many advance, then seed, name and score in score order, with a line under the last who advanced. A tie at the cut line prints as "214-40", with the same footer as the bracket. Round 1 lists who has a bye (`BracketLayout.ByeCount`). Before match play every round prints: seeds and names where known, the rest blank.

**Finals recap sheet content**

- Tournament and round. For each bowler: seed, lane (blank), name, score (blank), two rerack boxes, initials.
- Each sheet carries the logos, since it is cut off and handed out: the tournament logo at the upper left and NEBA at the upper right, or NEBA alone at the upper left when the tournament has no logo, as on the other reports (added 2026-12-30).
- **Bracket:** one sheet for each match, with its match number and both bowlers, four to a page. Under them, "Winner to Lanes ____ and Loser turns in sheet", except on the final's.
- **Tournament of Champions:** Game 1, Game 2 and Total in place of Score.
- **Eliminator:** two bowlers to a sheet, four sheets to a page, without that line or a match number. Take each round's bowlers in seed order, two at a time (5 and 6, then 7 and 8); bowlers not yet determined come last. Every eliminator round has an even number of bowlers. #399 can pair them by lane once lanes exist.
- A dashed line to cut on, and a quarter inch clear at the page edges.
- One round per print. A bracket round is named by the bowlers left: "Round of 35", "Round of 32", down to "Round of 4" and "Final". With 35 finalists, the round of 35 has 3 matches and the round of 32 has 16. Matches are numbered in bracket order. An eliminator's rounds are "Round 1", "Round 2" and so on, then "Final", as on its list.
- **Not yet determined:** a sheet where a bowler is still to come from an earlier round or a roll-off. Printed, the open place says "Winner of round of 35, match 1", "Advances from round 1" or "Roll-off: name / name", with room to write. Left out, only sheets with every bowler known print.
- A bowler is known when seeded straight into the round, or when match play shows them in it.

### Saving copies

| File | Change |
| --- | --- |
| `T/Domain/TournamentArtifact.cs` | `Report` (nullable `FinalsReport`) and `OutdatedAtUtc` (nullable). `CreateFromReport` starts with the report's name, category Results, audience Public, added by "BowlNEBA". `ReplaceFile` changes the file and the added time and keeps any name, category and audience staff set. `MarkOutdated` |
| `Database/Configurations/TournamentArtifactConfiguration.cs` | `report` int null with a check constraint (1, 2); `outdated_at_utc` null; unique index on tournament and report where report is not null |
| `T/FinalsReports/SavedReportWriter.cs` (new) | Under the keyed lock `finals-report:{tournamentId}:{report}`: build the PDF, upload it to a **new** path under `tournaments/artifacts/reports/`, create or replace the artifact, clear the tournament's cache tag, then delete the old file with `DeleteStoredFilesJob`. If the database save fails, delete the new file |
| `T/Domain/FinalsReportsOutdated.cs` (new) | Domain event with the tournament ID |
| `T/SaveFinalsReports/SaveFinalsReportsOnChange.cs` (new) | `IDomainEventJob<FinalsReportsOutdated>`. Marks the saved copies out of date, then queues one `SaveFinalsReportJob` for each report this tournament can have. Queues nothing for a type or year with no cut rule, except the bracket of a Tournament of Champions from 2027 once it has match play |
| `T/SaveFinalsReports/SaveFinalsReportJob.cs`, `...JobHandler.cs` (new) | Saves one report |

The artifact ID does not change when a copy is remade, so a link to it keeps working.

**Who raises the event.** An event has one handler here, and `MatchPlayReplaced` and `FinishedScoresReplaced` already have theirs (stats), so this needs its own event:

- `CompleteTournamentSyncJob`, after its save, when the status is Completed. Also when it was already completed, since staff complete again to fix things.
- `SyncMatchPlaySyncJob`, beside `MatchPlayReplaced`, when the status is Completed.
- `SyncSquadScoresSyncJob`, beside `FinishedScoresReplaced`, when the status is Completed.

**Job rules**

- Read the data inside the lock, and always build the file: do not skip a job because the copy looks current. A first copy that is still being saved has nothing to mark, so a skip could leave old scores public. Clear the mark only if it still has the value read at the start.
- Failing to get the lock throws, so Hangfire retries. After the last retry the existing `DiscordJobFailureFilter` alerts staff.
- **Only a final report is saved.** When the cut sheet is not final or the bracket has no match play, do not retry: send one `IManualInterventionNotifier` alert with the tournament ID and the reason, and leave any saved copy alone. Do not repeat the same alert for a tournament, report and reason within a day: follow `AlertOnceAsync` in `SyncMatchPlay.cs`. Alerts hold no bowler names.
- The two reports do not depend on each other. A cut sheet still saves when the bracket cannot.
- **Roll-off scores raise no event.** Until #400, webmasters type them in with the SQL from the Discord notice (`NotifyTiedMatchJob`), which goes out 15 minutes after match play syncs. A bracket saved before that says "Roll-off not entered" and is not marked out of date. So the notice ends with: "If the tournament is completed, then open Reports in its portal and choose Remake for the bracket." The go-live list and help page say the same.
- A copy that staff deleted comes back at the next change. The help page says so.

### Endpoints

All need `Tournaments.PrintFinalsReports`, use `NoStorePreProcessor` and sit in `TournamentsEndpointGroup`. One use-case folder each, with endpoint, summary, request, validator (26-character ULID) and handler.

| Route | Folder | Returns |
| --- | --- | --- |
| `GET /tournaments/{id}/reports` | `ListFinalsReports` | 200 with a collection, 404 |
| `GET /tournaments/{id}/reports/{report}` | `PrintFinalsReport` | 200 PDF, 404 unknown tournament or report, 409 with the reason when it cannot print |
| `PUT /tournaments/{id}/reports/{report}/saved-copy` | `SaveFinalsReport` | 200 with the saved copy, 404, 409 when the tournament is not completed or truncated, or the report is not final |

- `{report}` is `cut-sheet`, `bracket` or `finals-recap-sheet`. Saving `finals-recap-sheet` is a 404.
- `finals-recap-sheet` takes two query values, which the other reports ignore: `round` (bowlers left in the tournament when the round starts, byes included: 35, 32, ... 2 for a bracket, 12, 8, 4, 2 for an eliminator of 12; the first round when left out) and `includeUndetermined` (true when left out). The validator accepts 2 to 64. 409 "That round is not in these finals." when the field has changed, and 409 "No sheet in this round is determined yet." when leaving sheets out leaves none.
- 409 and not 422: the same request works later, once the scores are in.
- `PUT` saves at once rather than queuing, so staff see the result. It uses the same writer and lock as the job.
- PDF file names: `cut-sheet-2026-07-11.pdf`, `cut-sheet-projected-2026-07-11-1405.pdf`, `bracket-2026-07-11.pdf`, `finals-recap-sheet-round-of-32-2026-07-11.pdf`, and for an eliminator `finals-recap-sheet-round-1-2026-07-11.pdf`. The date is the tournament's start date, except on a projected sheet, which has the Eastern date and time it was made. The heading on every report shows the tournament's dates, as on the score sheet.

**Contracts** (`src/Neba.Api.Contracts/Tournaments/TournamentReports/`)

- `ITournamentReportsApi`: the three calls. It is separate from `ITournamentsApi`, whose client retries and times out sooner than a PDF save may need.
- `TournamentReportResponse`: `Report` (address segment), `Name`, `Description` (one line on what it holds; an eliminator's bracket row says "Each round in score order on one list."), `Version` (`Projected`, `Final`, `BeforeRollCall`, or null when it cannot print), `CannotPrintReason`, `Warnings`, `CanSave`, `SaveNote`, `SavedCopy`, `Rounds` (empty except for a recap sheet that can print).
- `ReportRoundResponse`: `Size` (the `round` value), `Name`, `SheetCount`, `UndeterminedCount`. The API sends the name, since the page does not know which finals are an eliminator.
- `SaveNote` says when a copy will be saved, and is null when it can be saved now or never will be:

  | When | Text |
  | --- | --- |
  | Not completed | "Saved when the tournament is completed." |
  | Completed, a squad still to score | "Saved once every squad is scored." |
  | Completed, bracket and match play has not come over | "Saved once match play comes over." |
  | Truncated, no cut rule, recap sheet, or a copy exists | null |

- `SavedReportResponse`: `ArtifactId`, `SavedAtUtc`, `OutdatedAtUtc`.
- Warnings are sentences with a count: "2 bowlers have no birth date or gender on file, so they are in no side cut."
- `Permission.cs`: `PrintFinalsReports`.

### Security

- `Security/Infrastructure/SecurityRoleSeeder.cs`: Webmaster, Manager and Tournament Director. Staff must sign in again to get it, so the go-live list needs a line.
- `docs/policies/README.md`: a row for the policy. `docs/policies/can-access-tournament-portal.md`: a Reports row with this permission; remove the "Sample areas" row.
- Tests assert that no response, PDF text or log holds a birth date, an age or a forfeit reason.

### Tests

Unit tests are in `tests/Neba.Api.Tests/Features/Tournaments/`, following the project's test rules.

| Area | What to prove |
| --- | --- |
| `FinalsCutRules` | Each type and year in the settings table; before 2026 refused |
| `FinalsCutCalculator` | Every worked example; roll-offs for at large, side cut and seed 64; an at large tie that includes a bowler with a side cut spot, with everyone tied in the side cut; combined pools; an unknown birth date with the pool before it full, and with no spot; an unfinished bowler never advances; an empty squad is ignored; field sizes at each step boundary (20 and 21 entries, 160 and 161, 320 and 321) |
| July 2026 scores | Examples 1 to 3, from the JSON file |
| `QualifyingFieldReader`, `SquadStandingsReader` | Integration. The existing standings tests pass with no edits |
| `FinalsCutReader` | Integration: paid entries and side cuts with no scores at all, Tournament of Champions 2026, no finals ratio (no at large), unpaid registrations not counted, paid with no score counted |
| `BracketDrawing` | Every size from 2 to 64: byes to the top seeds, field − 1 matches, no two slots, lanes or notes overlap, the champion is clear of the bracket, everything inside the page |
| Documents | Render each to PDF with long names: page count (bracket always 1), and text with a Tournament of Champions total, a forfeit, a tie as "235-40" and a missing roll-off. The squad score sheet is unchanged |
| Finals recap sheet | 35 finalists: 3 sheets for the round of 35; 16 for the round of 32, or 13 without the undetermined ones; the round of 16 refused without them. A roll-off slot is undetermined. The final has no "Winner to Lanes" line. Tournament of Champions columns. An eliminator of 12: 4 sheets in round 1; 4 in round 2, or 2 without the undetermined ones; no "Winner to Lanes" line |
| Play-in only | The 35-finalist example, for all three reports, and an eliminator of 12 with only round 1 saved |
| Versions | Match play has come over with a squad unscored and no ratios: the bracket prints. Each row of the versions table, each cannot-print reason and each `SaveNote`; a tournament with no finals format prints a bracket |
| `FinalsCutOutcome` | Play-in only compares nothing; a roll-off with as many, fewer and more in match play than spots; an absent finalist and a replacement; 343 entries: the 4 who only cash get no mark |
| `TournamentArtifact` | Create, replace, keep staff's edits, mark out of date |
| `SavedReportWriter`, jobs | Integration with the storage container: replace deletes the old file; a failed save deletes the new one; two at once leave one copy; not final sends one alert and saves nothing; scores that change while the first copy is being saved end up in the saved copy |
| Sync jobs | Each raises the event only when completed |
| Save handler | Doubles, Trios, Masters, Invitational and Youth queue nothing and send no alert; a second change in a day sends no second alert |
| Endpoints | `HandleAsync` with Verify snapshots; authorization for each route |
| Migration | Applies; the unique index refuses a second copy of one report; many uploads with no report are fine |

New factories in `tests/Neba.TestFactory/Tournaments/`: `FinalsCutFieldFactory`, `FinalsCutFactory`, the readers' records, the responses and the job. `TournamentFactory` and `TournamentArtifactFactory` get the new fields.

### Docs in this phase

- `docs/ubiquitous-language.md`: Finals Ratio, At Large, Side Cut Pool, Roll-off, Play-in, Bye, Cut Sheet, Projected Cut Sheet, Finals Recap Sheet. Update Spot, which today covers only squad cuts, and Seed.
- `docs/design/tournament-portal/README.md`: D-83 no longer holds for the Tournament of Champions from 2027; add decisions for the 2026-12-29 answers; correct the finals section where it says the 2027 change covers Standard and Non-Champions only (teams are covered too).
- `docs/architecture/backend.md`, `docs/plans/auditing.md` and `docs/plans/match-play.md`: remove Challonge as a plan. Keep the link to the 2023 Masters bracket in `match-play.md`: it is the source of a test.
- `docs/adr/0012-questpdf-for-printed-reports.md`: no change. It already allows landscape for the bracket.
- `docs/go-live/v1.6.0.md`: the settings script now fills the finals ratio and format too; staff sign in again to get the permission; complete one test tournament and check both files. The box for roll-off scores gets a last step: choose Remake for the bracket of a tournament that is already completed. Leave the box that says `Tournaments/Portal/Samples/` is gone open: the overview's sample is still there after this ticket.

### Not checked

- No code here was compiled. The database was not queried: which 2026 tournaments have all their scores and registrations on the website is unknown.
- Side cuts in the July 2026 example use stand-in bowlers, because the scores file has no ages.
- `Tournaments_SinglesTournament.FinalsFormat` and `FinalsRatio` were read from the management software's schema script, not the live database.

## Phase 2: UI

*(Functional draft, approved 2026-12-29. No code drafts, on purpose.)*

Paths are under `src/Neba.Website.Server/Tournaments/` unless they say otherwise. `P/` stands for `Portal/`.

### The Reports page

Route `/tournaments/{id}/portal/reports`, title `Reports - BowlNEBA`, interactive server with no prerender, like the Scores page. It has no form, so no `DirtyFormGuard`, and nothing to create, so no button in the header.

| File | What it does |
| --- | --- |
| `P/Reports/ReportsPage.razor`, `.razor.cs`, `.razor.css` (new) | Loads the list and shows one `ReportRow` for each report. Load, cancel and reload work as in `P/Artifacts/TournamentArtifacts.razor.cs`, including Blazor reusing the page for another tournament |
| `P/Reports/ReportRow.razor`, `.razor.css` (new) | One report: name, version, what it holds, reason or warnings, saved copy, buttons |
| `P/Reports/ReportViewModel.cs`, `ReportMappingExtensions.cs` (new) | API response to view model: version label, times, which buttons show. The descriptions, reasons, warnings and save notes come from the API as sentences. All the logic that can be tested without a page |
| `P/Reports/FinalsReportEndpoint.cs` (new) | Passes the PDF from the API to a new tab, at `/tournaments/{id}/portal/reports/{report}/print` |
| `P/TournamentAreas.cs` | `Reports` area: group Wrap-up, path `reports`, icon `description`, `HiddenForTeams`, permission `PrintFinalsReports`; and its policy constant |
| `P/TournamentAreaCatalog.cs` | The real area in place of `SampleAreas.Reports`, in the same position. `SampleAreas.Finals` goes |
| `P/Samples/ReportsSample.razor`, `FinalsSample.razor`, `SampleAreas.cs` | Remove both sample pages and their entries. Keep `SampleAreas.Policy`, which the overview's sample uses |
| `Program.cs` | Map the endpoint beside `MapScoreSheet` |
| `Services/ApiServicesConfiguration.cs` | Register `ITournamentReportsApi`. Allow 60 seconds an attempt; do not resend a save |

### What each row shows

A table with three columns: Report (name and what it holds), Print now, Public copy. On a phone each report stacks, with "Public copy" as a small heading when there is something under it. Rows in this order: Cut Sheet, Match Play Bracket, Finals Recap Sheet.

| State | Shows |
| --- | --- |
| Can print | Version badge ("Projected", "Before roll call" or "Final") and **Print**, a link that opens a new tab and says so to a screen reader |
| Cannot print | The API's reason in place of the badge. No Print link |
| Warnings | Each one under Print, with a warning icon |
| No saved copy, may save | **Save public copy**, and "Anyone can open the saved copy from the tournament's page." |
| Saved copy | "Saved Aug 23, 2026 5:12 PM", linked to the file, and **Remake** |
| Saved copy out of date | "Scores or match play changed Aug 23, 6:02 PM. A new copy is being made. If this message stays, choose Remake." |
| May not save yet | No save button. The API's `SaveNote`, or nothing when it is null |

- Finals Recap Sheet never shows anything about saving.
- Finals Recap Sheet has a **Round** list and, when the chosen round has any, a box "Include sheets not yet determined", ticked to start. Between them: "16 sheets, 3 not yet determined". Print opens that round. With the box cleared and nothing left, "No sheet in this round is determined yet." replaces Print.
- The list starts on the first round. Changing the round ticks the box again. Neither choice is saved.
- While a save runs, its button is disabled and says "Saving". The other rows still work.
- After a save: a toast, then the list loads again. A 409 shows the API's reason in the row. Any other failure shows "The copy could not be saved. Try again."
- Times are Eastern, through `EasternTime`.
- The buttons' accessible names include the report, such as "Remake Cut Sheet".

### Page states

| State | Shows |
| --- | --- |
| Loading | `DelayedSkeleton`, as on Scores |
| Load failed | The error and **Try again** |
| Permission removed since sign-in | The "No Access" warning Scores uses |
| Cancelled tournament | "This tournament was cancelled, so it has no reports." |
| Team tournament opened by address | "Reports for team tournaments are not available yet." |

The page does not update by itself. The PDF is always made from the data at the moment of the click, so an old page still prints the newest numbers.

### The print address

Follow `P/Scores/ScoreSheetEndpoint.cs`: inline PDF with the API's file name, `no-store`, a sign-out redirect on 401, and plain text for every failure, since a bare 403 or 404 under `/portal` becomes the no-access page. A 409 shows the API's reason. An unknown report is a 404 message. For the recap sheet it passes `round` and `includeUndetermined` on.

### Other pages

- **Tournament page:** no change. `Detail/TournamentFiles.razor` already lists public artifacts, so the saved files appear under Results.
- **Artifacts page:** no change. Saved copies show there as "Added ... by BowlNEBA", and staff can rename them, make them staff only or delete them.
- **Finals sample page:** removed here, with its sidebar entry (product owner, 2026-12-29). v1.6.0 cannot ship with a sample page (D-88), and #399 adds the real one. The overview's sample (`P/Samples/OverviewSample.razor`, shown through `SampleAreas.Policy`) is not part of this ticket and stays.

### Printed pages

The PDFs are API work, but their look is settled with mockups before the commit plan: cut sheet (final and projected), bracket (small, large with play-ins, before roll call), eliminator list and finals recap sheet.

### Tests

| Area | What to prove |
| --- | --- |
| `ReportMappingExtensions` (unit) | Each row state above, dates in Eastern time |
| `ReportsPage`, `ReportRow` (bUnit) | Each page and row state; one save in progress leaves the others usable; the round list and the box change the print link, and the box hides when nothing is undetermined; a 409 and another failure; changing tournament cancels the old load |
| `FinalsReportEndpoint` | As `ScoreSheetEndpointTests`: success, 401, 403, 404, 409 with its reason, a failed connection |
| `TournamentAreaCatalogTests`, `SampleAreasTests`, `SamplePageTests` | The real area: its position, permission, and hidden for teams. Both samples are gone, which leaves `SampleAreas.All` empty: remove it and the tests that loop over it. Keep any test of the overview's sample |
| `tests/e2e/TournamentPortal.spec.ts` (edit) | Remove the "Tournament-level sample pages" tests and the `/finals` address. The "opens from the tournament page" test expects the sidebar headings Setup, Competition, Money and Wrap-up, and two of those came from the samples: add the new permission to its sign-in and expect Setup, Money and Wrap-up. Keep `/reports` in the list of addresses someone with no area is refused at |
| `tests/e2e/PortalReports.spec.ts` (new) | Opens from the sidebar; the print link answers with a PDF; remake shows a new time; no link and no page without the permission; phone and desktop widths |
| `tests/e2e/mock-api/mock-reports.ts` (new) | The three routes, with a tournament for each state. The remake test uses its own tournament per browser project, since it changes data |

New factories: `TournamentReportResponseFactory`, `ReportRoundResponseFactory` and `SavedReportResponseFactory` (from Phase 1) and `ReportViewModelFactory`.

### Docs

- `docs/help/finals-reports.md` (new), with screenshots from `tests/e2e/docs-screenshots/finals-reports.spec.ts`: how to print each report, what projected means, how to read the cut sheet, why a report cannot print, what happens when the tournament is completed, when to choose Remake after a roll-off score, and that a deleted copy comes back at the next change.
- `docs/help/tournament-artifacts.md`: files the website makes.
- `docs/policies/README.md`: link the new help page.

### Mockups

In `docs/plans/mockups/cut-sheet-and-bracket/`. Open them in a browser. The bar at the top switches the sample; it is not part of the page. Names are made up. The cut sheet numbers follow the cut rules above; match play scores are random.

| File | Shows |
| --- | --- |
| `reports-option-2.html` | **Chosen.** Reports page as a table: Report, Print now, Public copy |
| `reports-option-1.html` | Not chosen. Reports page as a list. It has no round list |
| `cut-sheet.html` | Cut sheet: projected, final, after match play, and under the 2026 rules |
| `bracket.html` | Bracket: 35 finalists, before roll call, 11, 64 and the Tournament of Champions. A button adds lane pairs, as they will look after #399 |
| `eliminator.html` | Eliminator after match play and before roll call |
| `finals-recap-sheet.html` | Recap sheets for each round of a 35-finalist bracket, the Tournament of Champions and a 12-finalist eliminator, with or without sheets not yet determined |

`paper.css`, `paper.js`, `reports.css`, `reports.js` and `data.js` are shared by these pages.

## Commit plan

In this order. Each commit holds its code and its tests, builds, and passes its own tests. Tick a box when its commit is in. Every message ends with the attribution lines the session gives for commits.

Paths use the short forms from Phase 1 and Phase 2 (`T/`, `P/`). Tests sit in the matching folder of the test project. A new factory goes in with the first commit whose tests need it.

**Before you start:** this branch begins with the 9 commits of the tie breaker score (#398), which `release/v1.6.0` did not have on 2026-12-29. Check whether it does now, and rebase if so.

### API

- [x] **1. Add the plan for the cut sheet and match play bracket**
  - `docs/plans/cut-sheet-and-bracket.md`, `docs/plans/mockups/cut-sheet-and-bracket/`
  - So the work has its source in the branch.
- [x] **2. Store the finals ratio and format on a tournament**
  - `T/Domain/FinalsFormat.cs`, `Tournament.cs`, `TournamentErrors.cs`, `TournamentConfiguration.cs`, the migration and its test, `TournamentFactory`, `TournamentTests`. `LegacySquadSettings.cs` passes null for both until commit 3.
  - The size of the field cannot be worked out without the ratio.
- [x] **3. Read the finals settings from the management software**
  - `LegacySquadSettings.cs`, `NewTournamentTests`, `SyncSquadScoresTests`, `data-migration/v1.6.0- Squad Cut Settings.linq`
  - New tournaments get the values on their own, and the script fills in past ones.
- [x] **4. Add the cut rules for 2026 and 2027**
  - `T/Domain/FinalsCuts/FinalsCutRules.cs`
  - The rules differ by season and type, so one place chooses them, and refuses the rest.
- [x] **5. Work out who makes the finals**
  - `FinalsCutField.cs`, `FinalsCutCalculator.cs`, `FinalsCut.cs`, their factories, every worked example as a test. Link `data-migration/qualifying-scores/2026-07-Singles.json` into `Neba.Api.Tests.csproj` as `None` with `CopyToOutputDirectory`, as it does for other sample files.
  - The cut decides who bowls for money, so it stands alone and a reviewer can check it against the rules.
- [x] **6. Move the qualifying data reads into their own reader**
  - `T/QualifyingFieldReader.cs`, `T/SquadStandingsReader.cs`, `ApplicationConfiguration.cs`
  - The cut sheet needs the same data for tournaments the scores page does not show. The existing standings tests pass with no edits.
- [x] **7. Read a tournament's finals cut**
  - `T/FinalsCutReader.cs`, `ApplicationConfiguration.cs`
  - Joins the calculation to real data, and gives the reason when there is no cut.
- [x] **8. Read match play for printing**
  - `T/FinalsMatchPlayReader.cs`, `T/Domain/FinalsCuts/FinalsMatchPlay.cs` (the record it returns), `FinalsCutOutcome.cs`, `ApplicationConfiguration.cs`
  - Compares the cut with who bowled the finals, and keeps the forfeit reason out of everything that prints.
- [x] **9. Share the report heading and allow landscape reports**
  - `T/ReportHeadingReader.cs`, `PrintSquadScoresQueryHandler`, `Reports/ReportDocument.cs`, `Reports/ReportHeading.cs`, `ApplicationConfiguration.cs`
  - The new reports use the header the squad score sheet has. That sheet prints as before.
- [x] **10. Draw the cut sheet**
  - `T/FinalsReports/CutSheetDocument.cs`, `CutSheetContent.cs` (every word on the sheet, so tests can read it), `ReportText.cs`
- [x] **11. Place a bracket of any size on one page**
  - `T/FinalsReports/BracketDrawing.cs`, `LatoMetrics.cs` (text widths, since QuestPDF cannot be asked)
  - Positions are plain numbers, so every size from 2 to 64 is tested without a PDF.
- [x] **12. Draw the match play bracket**
  - `T/FinalsReports/BracketDocument.cs`, `BracketContent.cs` (every word on it), `BracketTree.cs` and `FinalsEntrant.cs` (which bowler stands where, shared with the recap sheets), `ReportText.cs`
- [x] **13. Draw the eliminator**
  - `T/FinalsReports/EliminatorDocument.cs`, `EliminatorContent.cs`, `EliminatorRounds.cs` (shared with the recap sheets)
- [x] **14. Draw the finals recap sheets**
  - `T/FinalsReports/FinalsRecapSheetDocument.cs`, `FinalsRecapContent.cs` (which sheets each round has)
- [x] **15. Decide which finals reports can print**
  - `T/Domain/FinalsReport.cs`, `T/FinalsReports/FinalsReportBuilder.cs`, `ApplicationConfiguration.cs`, `TournamentErrors.cs`, `QualifyingFieldReader.cs` (reads the finals format)
  - The page, the print address and the save job must agree on the version and the reason.
- [x] **16. Add the Print Finals Reports permission**
  - `Permission.cs`, `SecurityRoleSeeder.cs`, `docs/policies/README.md`, `PermissionsTests`, `SecurityRoleSeederTests`
- [x] **17. Add an endpoint that prints a finals report**
  - `T/PrintFinalsReport/`, `ITournamentReportsApi`. Includes the privacy test on PDF text, read with PdfPig (a new test-only package).
- [x] **18. Record which artifact is a saved report**
  - `T/Domain/TournamentArtifact.cs`, `TournamentArtifactConfiguration.cs`, the migration and its test, `TournamentArtifactFactory`
  - A remade copy must replace the old one, and the database allows only one of each.
- [x] **19. Add an endpoint that lists the finals reports**
  - `T/ListFinalsReports/`, `ITournamentReportsApi`, `TournamentReportResponse`, `ReportRoundResponse`, `SavedReportResponse` and their factories. Includes the privacy test on the response.
  - After commit 18, because the list says when each copy was saved.
- [x] **20. Save a finals report as a public artifact**
  - `T/FinalsReports/SavedReportWriter.cs`, `ApplicationConfiguration.cs`
  - One writer for staff and for the job, so two saves cannot leave two copies.
- [x] **21. Add an endpoint that saves a finals report**
  - `T/SaveFinalsReport/`, `ITournamentReportsApi`
- [x] **22. Save the finals reports in the background**
  - `T/Domain/FinalsReportsOutdated.cs`, `T/SaveFinalsReports/`, `DomainEventSerializationTests`. Includes the privacy test on logs and alerts.
  - The handler goes in before anything raises the event.
- [x] **23. Save the finals reports when a tournament is completed**
  - `Legacy/Tournaments/Complete/CompleteTournamentSyncJob.cs`, `Legacy/Tournaments/SyncMatchPlay.cs`, `Legacy/Tournaments/SyncSquadScores.cs` and their tests. `CompleteTournamentSyncJob` has no `IDomainEventPublisher` today, so its constructor and test setup change.
  - Later changes to scores or match play remake the copies.

### Docs for the API

- [x] **24. Define the finals cut terms**
  - `docs/ubiquitous-language.md`, `docs/design/tournament-portal/README.md`
- [x] **25. Drop Challonge from the plans**
  - `docs/architecture/backend.md`, `docs/plans/auditing.md`, `docs/plans/match-play.md`
- [x] **26. Add the finals reports to the v1.6.0 go-live list**
  - `docs/go-live/v1.6.0.md`

### UI

- [x] **26a. Warn on the Portal Overview when there is no finals ratio**
  - A flag on the tournament detail response (`MissingFinalsRatio`, false when left out, so the e2e mock is unchanged), `OverviewChecklist` and their tests. Shown when the tournament has a cut rule, is not cancelled and has no finals ratio.
  - Staff should know before the day that there will be no at-large cut.
- [ ] **27. Open a finals report from the website**
  - `P/Reports/FinalsReportEndpoint.cs`, `Program.cs`, `Services/ApiServicesConfiguration.cs`, `FinalsReportEndpointTests`, and the policy constant in `P/TournamentAreas.cs`
  - The address exists before a page links to it.
- [ ] **28. Replace the sample Finals and Reports pages with the Reports page**
  - `P/Reports/ReportsPage`, `ReportRow`, `ReportViewModel.cs`, `ReportMappingExtensions.cs`, `P/TournamentAreas.cs`, `P/TournamentAreaCatalog.cs`, `P/Samples/`, their tests, `tests/e2e/mock-api/mock-reports.ts`, `mock-api-server.ts`, `tests/e2e/PortalReports.spec.ts`, `tests/e2e/TournamentPortal.spec.ts`, `docs/policies/can-access-tournament-portal.md`
  - Lists, prints, and shows saved copies. No save button or round list yet: the recap sheet prints its first round.
- [ ] **29. Save and remake a public copy from the Reports page**
  - `ReportsPage`, `ReportRow`, `ReportViewModel.cs`, `ReportMappingExtensions.cs`, `mock-reports.ts`, `PortalReports.spec.ts`
- [ ] **30. Choose the round of finals recap sheets to print**
  - The same files as commit 29
- [ ] **31. Tell webmasters to remake the bracket after a roll-off score**
  - `Legacy/Tournaments/NotifyTiedMatch.cs`, `NotifyTiedMatchTests`
  - The score is typed in by hand, so nothing marks the saved bracket out of date.
- [ ] **32. Add help for the finals reports**
  - `docs/help/finals-reports.md` and its screenshots, `docs/help/tournament-artifacts.md`, `tests/e2e/docs-screenshots/finals-reports.spec.ts`, `docs/policies/README.md`

### Last

- [ ] **33. Run dotnet format**
  - Run it at the repo root and commit the files it changed, by name. If nothing changed, tick the box without a commit.
