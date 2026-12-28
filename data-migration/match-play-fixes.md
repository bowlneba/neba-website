# Match play fixes

Working through "Rounds that break the rules" from `v1.6.0- Match Play Port.linq`, one tournament at a time.
The user sends the grid rows and a bracket image.

**This repository is public: ids only here and in `match-play-fixes.sql`. No bowler names, screenshots or pasted grids.**

## How to work a problem

1. Compare the Software database rows (read-only) with the bracket. Check the later rounds for the same mistake.
2. Data wrong: add a guarded block to `match-play-fixes.sql`. Do not change the Software database directly.
   The user runs each block as they get it, so mark it run (with the date) when you add it.
3. Data right but rows entered out of order: add to `EnteredLate` in the script. No SQL.
   If a whole round is out of bracket order but later rounds pair correctly by id, add the tournament to
   `PairedById` instead.
   If a round was entered in some other order (by seed), list its row ids in bracket order in `BracketOrder`.
4. Update the table below.

## Rules learned

- The check pairs rows by id, so one misplaced row flags every match after it.
- A round of 40 with more than 16 rows is groups of three; the top two scores win. With 16 rows it is head to head.
- A tied score is decided by a roll-off. The roll-off is not part of the score (`215-40` on a sheet is a 215 game).
- The check stops a bracket at its first bad round, so fixing one can reveal problems in later rounds.
- A 6-bowler bracket (two play-ins, two bowlers join in round 4) has first round code 6, not 8.
- An eliminator first round with fewer bowlers than its round code (27 in a round of 32) advances enough to fill the
  next round, not half. This was the shortened COVID format: an eliminator first round down to a power of 2, then halves.
- An eliminator with a full first round that cut to the next round's size (40 to 32) should have had byes, but is
  entered as it was run. Add it to `ShortCutFirstRound` in the script.
- Some brackets opened with an eliminator round but are not marked as eliminators in the Software. Add them to
  `EliminatorFirstRound` in the script.
- That eliminator may fill only part of the next round (4 advance to join 4 others in a round of 8).

## Tournaments

| Tournament | Finding | Action | State |
|---|---|---|---|
| 1 | Round 56: row 272 entered last | `EnteredLate` | Done in script, not re-run |
| 3 | Round of 40 is groups of three | Check added to script | Not re-run or compared with the bracket |
| 5 | Round 16: row 1741 under the wrong bowler | SQL | SQL run 2026-12-28 |
| 6 | Round 8: row 2913 wrong winner flag | SQL | SQL run 2026-12-28 |
| 12 | Round 16: row 4332 wrong winner flag, row 4335 under the wrong bowler. Round 32 not in bracket order | SQL, `PairedById` | SQL run 2026-12-28, script not re-run. Rounds 48 and 32 not compared with the bracket |
| 21 | Round 32: row 6843 wrong score. Round 16: row 6874 wrong score, row 6876 wrong winner flag | SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 22 | Round 2: row 7152 wrong winner flag. Winner confirmed by the user | SQL | SQL run 2026-12-28, script not re-run. No bracket |
| 23 | Rounds 40 and 32 entered by seed. Round 32: row 7467 wrong score | `BracketOrder`, SQL | SQL run 2026-12-28. Passes the dry run. All rounds compared with the bracket |
| 24 | Round 16 entered by seed. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 25 | Round 16 not in bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 26 | Rounds 40 and 32 not in bracket order. Round 16: row 8264 wrong score | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 28 | Round 32 not in bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 29 | Round 12 not in bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 30 | Round 32 not in bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 31 | Round 32 not in bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 32 | Eliminator: 27 in the round of 32, 16 advanced. No data errors | Check changed in script | Done in script, not re-run. All rounds compared with the sheet |
| 33 | Eliminator: 19 in the round of 32, 16 advanced. No data errors | None (check change for 32 covers it) | Not re-run. All rounds compared with the sheet |
| 34 | Eliminator first round (24, 16 advanced), then a bracket. Round 16 entered out of bracket order. No data errors | `EliminatorFirstRound`, `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 35 | Eliminator first round (31, 16 advanced), then a bracket. Round 16 entered out of bracket order. No data errors | `EliminatorFirstRound`, `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 36 | Eliminator first round (38, 32 advanced), then a bracket. Round 32 entered out of bracket order. Round 32: row 11364 wrong winner flag | `EliminatorFirstRound`, `BracketOrder`, SQL | SQL run 2026-12-28. Passes the dry run. All rounds compared with the bracket |
| 37 | Eliminator first round (37, 32 advanced), then a bracket. Round 32 entered out of bracket order. Round 16: row 11845 wrong winner flag | `EliminatorFirstRound`, `BracketOrder`, SQL | SQL run 2026-12-28. Passes the dry run. All rounds compared with the bracket |
| 38 | Eliminator first round (43, 32 advanced), then a bracket. Round 32 entered out of bracket order. No data errors | `EliminatorFirstRound`, `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 39 | Eliminator first round (33, 16 advanced), then a bracket. Round 16 entered out of bracket order. Round 4: row 12768 score off by one | `EliminatorFirstRound`, `BracketOrder`, SQL | SQL run 2026-12-28. Passes the dry run. All rounds compared with the bracket |
| 42 | Rounds 48 and 32 entered out of bracket order. Round 48: rows 13630 and 13645 wrong score | `BracketOrder`, SQL | SQL run 2026-12-28. Passes the dry run. All rounds compared with the bracket |
| 45 | Round 8 entered by seed. No data errors | `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 46 | Rounds 12 and 8 entered out of bracket order. No data errors | `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 47 | Masters. Round 102: row 14747 wrong winner flag | SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 50 | Round 32 not in bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 51 | Round 16: row 15740 under the wrong bowler. Round 16 not in bracket order | SQL, `BracketOrder` | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 52 | Round 32 not in bracket order. No data errors | `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 54 | Round 12 not in bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 57 | Round 32 entered out of bracket order. No data errors | `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 60 | Round 32 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 62 | Round 8 entered by seed. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 63 | Round 32 entered out of bracket order. No data errors | `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 64 | Round 16 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 65 | Round 32 entered out of bracket order. Round 48: row 19690 wrong score, row 19709 under the wrong bowler. Round 16: row 19754 wrong winner flag | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 68 | Round 32 entered out of bracket order. Round 16: row 20827 wrong score | `BracketOrder`, SQL | SQL run 2026-12-28. Passes the dry run. All rounds compared with the bracket |
| 71 | Play-ins (rows 21856-21859) recorded as round 8, should be round 6. Scores and winners correct | SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 75 | Round 32 entered out of bracket order. Round 32: row 22406 under the wrong bowler, row 22393 wrong score. Final: row 22439 wrong score | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 76 | Play-ins (rows 22719-22722) recorded as round 8, should be round 6. Scores and winners correct | SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 77 | Round 8 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 78 | Round 32 entered out of bracket order. Round 16: rows 22935 and 22944 wrong score | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 79 | Round 32 entered out of bracket order. Round 32: row 23232 under the wrong bowler | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 80 | Round 16 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 83 | Round 32 entered out of bracket order. Round 32: row 24097 wrong score | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 86 | Round 32 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 88 | Eliminator: all 40 bowled, 32 advanced (should have had byes; kept as run). No data errors | `ShortCutFirstRound` | Done in script, not re-run. All rounds compared with the sheet |
| 89 | Round 8 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 90 | Round 32 entered out of bracket order. Round 8: rows 26203 and 26204 winner flags swapped | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 91 | Round 32 entered out of bracket order. Round 32: row 26533 wrong score | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 95 | Eliminator. Round 32: row 27857 wrong score | SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the sheet |
| 96 | Round 64 entered out of bracket order. No data errors | `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 97 | Round 32 entered out of bracket order. Round 8: row 29043 wrong winner flag | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 98 | Round 8 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 101 | Round 32 entered out of bracket order. Round 32: row 29554 wrong score | `BracketOrder`, SQL | SQL run 2026-12-28. Passes the dry run. All rounds compared with the bracket |
| 103 | Round 32 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 104 | Round 16 not in bracket order; later rounds pair by id. No data errors | `PairedById` | Done in script, not re-run. All rounds compared with the bracket |
| 105 | Eliminator first round (9, 4 advanced to join 4 others in round 8), then a bracket. No data errors | `EliminatorFirstRound`, check changed in script | Done in script. Passes the dry run. All rounds compared with the bracket |
| 106 | Round 32 entered out of bracket order. No data errors | `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 107 | Round 32 entered out of bracket order. No data errors | `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 110 | Round 32 entered out of bracket order. Round 32: rows 31970 and 31971 have the roll-off added to the score | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 112 | Play-ins (rows 32439-32442) recorded as round 8, should be round 6. Scores and winners correct | SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 113 | Round 16 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 115 | Round 16 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 119 | Round 32 entered out of bracket order. Round 32: rows 33906 and 33907 wrong score | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 121 | Round 32 entered out of bracket order. Round 32: row 34409 score off by one | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 125 | Round 16 entered out of bracket order. No data errors | `BracketOrder` | Done in script, not re-run. All rounds compared with the bracket |
| 127 | Round 32 entered out of bracket order. Round 32: row 35864 score off by one | `BracketOrder`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 128 | Round 32 entered out of bracket order. No data errors | `BracketOrder` | Done in script. Passes the dry run. All rounds compared with the bracket |
| 129 | Round 16: row 36666 entered last. No data errors | `EnteredLate` | Done in script, not re-run. All rounds compared with the bracket |
| 134 | Round 8: rows 37916 and 37917 scores and winners swapped. Round 16: row 37901 wrong score. Round 4: row 37925 wrong score | SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |
| 167 | Round 32: row 47373 (forfeit) entered last, row 47361 score off by one. Round 16: rows missing for bowlers 2098, 2203 and 4703 | `EnteredLate`, SQL | SQL run 2026-12-28, script not re-run. All rounds compared with the bracket |

## After all fixes

- **Season stats (2019): do not call `POST /legacy/tournaments/stats/update`.** It rebuilds the season from live tournament
  results, which hold 2026 and later only, so 2019 would likely lose cashes, points and winnings.
  Instead, recalculate the match play fields and total games and pinfall for the affected bowlers only, and show
  old against new before saving. Only stat-eligible tournaments count (`Tournaments.YearlyStatEligible`).
- **`historical.match_play_results`:** the port only inserts missing rows. If it has already run with `Commit = true`,
  delete the website rows for the corrected tournaments and run it again.
