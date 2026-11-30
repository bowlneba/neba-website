# Prompt: load pre-2026 Survivor Rounds

Paste everything below the line into a new session in this repository. Run the script only after steps 1 to 4 of [the pre-2026 load](series-points-list.md#the-pre-2026-load): each past Series has its points date set, its Qualifying tournaments Official and its point list filled and Official.

---

Write a LINQPad query, `data-migration/Series Survivor Port.linq`, that loads **every Survivor Round of one pre-2026 Series** into the website database, as if the website had calculated them. It reads scores from the legacy Software database. It does not touch Qualifying entries, the point list, the Placement Round, prizes, payouts or squad scores.

The only input is the Series id (`series.domain_id`, the id in the website URL), plus two flags: `Commit` (default `false`: check and dump only) and `Replace` (default `false`).

Follow `data-migration/Website Port.linq` for the connections: the LINQPad EF Core PostgreSQL connection for the website and `QuerySoftwareDatabaseAsync` for the legacy database. Do all writes in one transaction.

## Matching the two databases

Match on legacy ids only, never on names:

- squad: `app.squads.legacy_id` = legacy `Stats_QualifyingStats.SquadId`
- bowler: `app.bowlers.legacy_id` = legacy `Stats.BowlerId`

For each Survivor Round, find its website squad: the squad of the stage's `tournament_id` whose `bowling_date_time_utc`, in Eastern time, matches the stage's `squad_date` and `squad_start_time` to the minute. If the stage already has a `squad_id`, use that squad. Then read the legacy records for that squad's `legacy_id`:

```sql
SELECT s.BowlerId, q.Score, q.Games, q.HighGame
FROM Stats s
INNER JOIN Stats_QualifyingStats q ON s.Id = q.Id
WHERE q.SquadId = @squadLegacyId
```

`Score` is the bowler's block total for the squad. Use it exactly as the website uses the sum of a bowler's games today. Add no handicap or bonus pins.

## Calculating each round

Work through the Survivor stages in `stage_order`. Copy the rules in `src/Neba.Api/Features/Series/Domain/SurvivorComputation.cs`, and read that file first:

- The field of the first Survivor Round is every `series_field_entries` bowler of the Series. The field of a later round is the bowlers who advanced from the round before, as calculated in this run.
- Only field bowlers can advance. A record with `Games` of 0 counts as not bowled. A partial block counts.
- The top `advancing_count` totals advance, and every tie at the cut advances. If no more than `advancing_count` bowled, all who bowled advance.
- A field bowler with no record is out. No one takes their spot.

## What to write (schema `app`)

Check column types and what each id refers to against `src/Neba.Api/Database/Configurations/` before writing.

For each Survivor Round:

1. `series_survivor_outcomes`: one row for **every field bowler**, with `series_stage_id`, `bowler_id`, `block_total` (null when they did not bowl) and `advanced`.
2. `series_stages`: `status` 1 (**Computed**, not Official), `computed_at_utc` now (UTC), `official_at_utc` null, `is_stale` false, `squad_id` set to the squad above. Leave `slot_count` alone.

Then add 1 to `series.version`, once.

## Refuse the run, listing every failure, when

- the Series is not found or has no Survivor stage;
- `points_list_status` is not 2, or any Qualifying stage is not Official;
- a Survivor stage has no squad date and time, or matches no squad or more than one;
- the matched squad has no `legacy_id`, or the legacy database has no records for it;
- a bowler in the field has no `legacy_id` (they would be dropped as if they had not bowled);
- the legacy query returns two records for one bowler on one squad;
- a Survivor stage already has outcome rows and `Replace` is false;
- the Placement stage is Official.

## Report, but do not refuse

- legacy records whose bowler is not in the field entering that round, or matches no website bowler (list the legacy bowler id and score; they are ignored);
- a round where the number advancing differs from `advancing_count`.

For each round, dump the stage, the squad and its legacy id, the field size, how many bowled, the cut score, how many advance, and the rows to be written with bowler names, highest total first.

## After it commits

Tell me to:

1. restart the API (it caches these reads);
2. mark each Survivor Round official on the website, in order;
3. never use **Recompute** on a Survivor Round, a Qualifying tournament or the point list of this Series. The website has no game scores for these squads, so a round cannot be calculated again and turns Stale.

A change to a Survivor Round's tournament, squads or results can also turn these rounds Stale, and a Stale Computed round cannot be marked official. Running this query again with `Replace` set to `true` clears that.
