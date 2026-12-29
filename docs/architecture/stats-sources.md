# Where season stats come from

Season stats and the Series Placement Round read the website's records wherever the website holds them, and read the management software (the Software) only for what it alone holds. Every data move from the Software checks this page: for each figure the move unblocks, add a website reader and flag, compare, and switch in the same change, or record here why not (#387).

Each source that can move has its own flag, `StatsFromWebsite_{name}`, under `FeatureManagement` in the API's `appsettings.json`. All are off until compared.

## Figures

| Figure | Flag off | Flag on | Flag |
| --- | --- | --- | --- |
| Membership, rookie | Website | | |
| Place, prize money, points | Website | | |
| Age, gender | Software `Bowlers` | Website `Bowler` | `_Bowlers` |
| Season's tournaments, dates, type, stats eligible | Software `Tournaments` | Website `Tournament` | `_Tournaments` |
| Qualifying pins, games, high game, high block, entries, field average | Software qualifying totals | Website squad scores | `_Qualifying` |
| Match play, finals: singles | Software match play | Website matches | `_MatchPlay` |
| Match play, finals: team, round robin | Software | Software (the website does not record them) | |
| Placement Round: how far each bowler got | Software | Website matches | `_PlacementPlay` |
| Side cut | Software results | Not read (side cuts dropped from 2026) | `_NoSideCuts` |
| Cup earnings | Software | Software (not yet shown to equal Series payouts) | |
| Credits | Software | Software (the website holds no credits) | |

The Placement Round takes qualifying blocks from website squad scores, when present, with its flag on or off.

## Rules once a source is on

- With `_Tournaments` off, the Software's list is the list: a listed tournament the website does not hold keeps its Software rows, and one not listed counts nowhere.
- With `_Tournaments` on, the website's list is the list. Nothing stops a run for a tournament only the Software holds, and its rows from sources still off can still count. The comparison shows the change.
- A tournament with any round robin row keeps all its Software match play rows.
- Baker tournaments keep their Software qualifying rows: five bowlers share each game.
- With `_Qualifying` or `_MatchPlay` on, a run stops, alerts staff and saves nothing when the website has fewer qualifying or singles match play games than the Software for a bowler and tournament, or lacks them altogether. A forfeit (a Software score of 1) is no game.
- With `_Qualifying` on, a run also stops when a bowler has a result and no squad score (Baker tournaments excepted).
- With `_PlacementPlay` on, the Placement Round is unavailable when the website is short of what the Software shows.
- Nothing stops a run for missing bowler or tournament data: a blank date of birth or gender on the website can silently drop age or Women points.
- A wrong hand edit in the Software therefore blocks the season until someone fixes it.
- Seasons before 2026 are never worked out again.
- New match play for a finished tournament works the season out again with `_MatchPlay` on, and new squad scores with `_Qualifying` on. Any other rerun is by hand.

## Software tables still read

| Table | Read for | Goes when |
| --- | --- | --- |
| `Tournaments`, `Tournaments_SinglesTournament` | season's tournaments, Placement Round | `_Tournaments` and `_PlacementPlay` removed |
| `Stats`, `Stats_QualifyingStats` | qualifying, placement blocks | `_Qualifying` and `_PlacementPlay` removed, and website records Baker scores |
| `Stats_MatchPlayStats` | match play, Placement Round | `_MatchPlay` and `_PlacementPlay` removed, and website records team and round robin |
| `Stats_ResultsStats` | side cut | `_NoSideCuts` removed |
| `Bowlers` | age, gender | `_Bowlers` removed |
| `Credits`, `Credits_BowlerCredit` | credits | website holds credits |
| `CupResults`, `Cups` | Cup earnings | shown to equal Series payouts |

`StatsSoftwareReadTests` fails when stats code reads a table that is not listed here, or a listed table is no longer read. It looks at every file in `Legacy/Tournaments/Stats/` and at `LegacyPlacementPlaySource.cs`. A stats reader placed anywhere else must be added to the test.

## Verifying a switch

`data-migration/Compare Season Stats.linq`, run against production, calls `POST /legacy/tournaments/stats/compare` with the legacy API key. The route writes nothing. It reports two sets of differences:

| Set | Compares | Proves |
| --- | --- | --- |
| Stored | saved stats against the live flags | the calculator matches what was saved |
| Switch | the live flags against the live flags plus the script's `Switch` | what switching those sources would change |

Some messages name bowlers. This repository and its issues are public: write bowler IDs only, never names, ages or birth dates.

`PlacementPlay` shows its changes only under "Placement Round", never under "What the switch would change". `NoSideCuts` may be switched only while "Side cut rows in the Software" is 0. "Cup earnings against Series payouts" and the list of bowlers the website does not have are for information.

For one source:

1. Run with `Switch` set to that source.
2. Explain every difference and every entry under "Would stop": fix the data or the code, or record it in #387. Run again.
3. When every source is explained, run once with all of them, since they interact (field average, age on a tournament's date).
4. In one commit, set the flag in `appsettings.json` and `Truth` on the script's `StatFigure` (`Truth.Website`; side cuts `Truth.NotRead`). Deploy.
5. Work the season out again: set `RegenerateTournamentId` in the script to the Software ID of any finished tournament in it, note the time, and run. This only queues the job. Set it back to 0 and run with an empty `Switch` until `StoredAsOf` (UTC) is later than that time. A "Season stats not regenerated" alert means it failed; an "Unmapped bowlers" warning is expected if the website lacks some. Both sets must then be empty, with no stops. The Placement Round list may hold only differences already recorded in #387, since it always reads the Software against the website.

To go back, turn the flag off, deploy and work the season out again. The Software still holds its rows.

The comparison proves only the data present when it runs. Afterwards, the stops catch data that is missing, not data that is wrong.
