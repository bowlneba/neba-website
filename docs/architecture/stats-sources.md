# Where season stats come from

Season stats and the Series Placement Round read the website's records wherever the website holds them, and read the management software (the Software) only for what it alone holds. Every data move from the Software checks this page: for each figure the move unblocks, add a website reader and switch in the same change, or record here why not (#387).

There are no flags. The rows below that still say Software are what is left to move.

## Figures

| Figure | Read from |
| --- | --- |
| Membership, rookie | Website |
| Place, prize money, points | Website |
| Age, gender | Website `Bowler` |
| Season's tournaments, dates, type, stats eligible | Website `Tournament` |
| Qualifying pins, games, high game, high block, entries, field average | Website squad scores. Software for Baker: five bowlers share each game |
| Match play, finals: singles | Website matches |
| Match play, finals: team, round robin | Software (the website does not record them) |
| Placement Round: how far each bowler got, qualifying block | Website, checked against the Software |
| Cup earnings | Software (not yet shown to equal Series payouts) |
| Credits | Software (the website holds no credits) |

Side cuts no longer change points: they were dropped from 2026.

## Rules

- The website's list of tournaments is the list. Nothing stops a run for a tournament only the Software holds.
- A tournament with any round robin row keeps all its Software match play rows.
- Only a Completed or Truncated tournament counts. One that is scheduled, being bowled or cancelled adds nothing, from the website or the Software.
- A run stops, alerts staff and saves nothing when the website has fewer qualifying or singles match play games than the Software for a bowler and tournament, or lacks them altogether. A forfeit (a Software score of 1) is no game. A Software bowler the website does not have counts as short.
- A run also stops when a bowler has a result and no squad score (Baker tournaments excepted).
- The Placement Round is unavailable when the website is short of what the Software shows.
- Nothing stops a run for missing bowler data: a blank date of birth or gender on the website can silently drop age or Women points.
- A wrong hand edit in the Software therefore blocks the season until someone fixes it.
- Seasons before 2026 are never worked out again.
- New match play or squad scores for a finished tournament work the season out again. Any other rerun is by hand.

## Software tables still read

| Table | Read for | Goes when |
| --- | --- | --- |
| `Tournaments` | Placement Round check | the Software check is removed |
| `Stats`, `Stats_QualifyingStats` | Baker qualifying, checks for short website data | website records Baker scores and the checks are removed |
| `Stats_MatchPlayStats` | team and round robin match play, checks | website records team and round robin and the checks are removed |
| `Credits`, `Credits_BowlerCredit` | credits | website holds credits |
| `CupResults`, `Cups` | Cup earnings | shown to equal Series payouts |

`StatsSoftwareReadTests` fails when stats code reads a table that is not listed here, or a listed table is no longer read. It looks at every file in `Legacy/Tournaments/Stats/` and at `LegacyPlacementPlaySource.cs`. A stats reader placed anywhere else must be added to the test.

## Checking the figures

`data-migration/Compare Season Stats.linq`, run against production, calls `POST /legacy/tournaments/stats/compare` with the legacy API key. The route writes nothing. It lists where the saved stats differ from what the season works out to now, what would stop a run, and where the Placement Round differs from the Software.

Some messages name bowlers. This repository and its issues are public: write bowler IDs only, never names, ages or birth dates.

To work a season out again, set `RegenerateTournamentId` in the script to the Software ID of any finished tournament in it, note the time, and run. This only queues the job. Set it back to 0 and run until `StoredAsOf` (UTC) is later than that time. A "Season stats not regenerated" alert means it failed; an "Unmapped bowlers" warning is expected if the website lacks some.

The comparison proves only the data present when it runs. Afterwards, the stops catch data that is missing, not data that is wrong.
