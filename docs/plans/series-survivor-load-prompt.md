# Prompt: load pre-2026 Survivor results

Paste everything below the line into a new session in this repository. Run the script only after steps 1 to 4 of [the pre-2026 load](series-points-list.md#the-pre-2026-load): each past Series has its points date set, its Qualifying tournaments Official and its point list filled and Official.

---

Write a LINQPad query, `data-migration/Series Survivor Port.linq`, that loads the Survivor results of pre-2026 Series into the website database. It loads **only** Survivor results, for every Survivor Round. It does not touch Qualifying entries, the point list, the Placement Round, prizes or payouts.

**Before writing anything, ask me where the results come from** (a file, the legacy Software database, something else) and for a sample. Do not guess the source or its columns.

Follow the other queries in `data-migration/`: the LINQPad EF Core PostgreSQL connection, and a `Commit` flag where `false` (the default) validates and dumps only. Do all writes in one transaction.

## Tables (schema `app`)

- `series`: `id`, `domain_id`, `name`, `season_id`, `version`, `points_list_status`.
- `series_stages`: `id`, `series_id`, `stage_order`, `kind` (1 Qualifying, 2 Survivor, 3 Placement), `status` (0 Pending, 1 Computed, 2 Official), `advancing_count`, `tournament_id`, `squad_date`, `squad_start_time` (Eastern), `squad_id`, `computed_at_utc`, `official_at_utc`, `is_stale`. A check constraint needs both timestamps when `status` is 2.
- `series_survivor_outcomes`: `series_stage_id`, `bowler_id`, `block_total`, `advanced`. The key is (stage, bowler).
- `series_field_entries`: the field from the Qualifying tournaments and the point list.

Check the column types and what `bowler_id`, `tournament_id` and `squad_id` refer to against `src/Neba.Api/Database/Configurations/` before writing.

## What to write

For each Survivor Round, in `stage_order`:

1. One outcome row for **every bowler in the field entering that round**: for the first Survivor Round, every `series_field_entries` bowler of the Series; for a later one, the bowlers who advanced from the round before. A field bowler with no result gets `block_total` null and `advanced` false.
2. `block_total`: the bowler's total on the Series squad. **A bowler who advanced must have one.** The domain refuses an advancing bowler without a total (`SurvivorOutcome.Update`), and the pages show "No full block" for a blank. If the source lacks a total for anyone who advanced, stop and list them.
3. On the stage row: `status` 2, `computed_at_utc` and `official_at_utc` (same UTC time), `is_stale` false, and `squad_id` set to the tournament's squad that matches `squad_date` and `squad_start_time` in Eastern time. If no squad matches, stop and report it: without `squad_id` the admin page shows "Needs squad".

Then add 1 to `series.version`, once per changed Series.

## Checks (all in the dry run)

Refuse the whole run, listing every failure, when:

- a Series' `points_list_status` is not 2, or a Qualifying stage is not Official;
- a source bowler cannot be matched to exactly one website bowler;
- a source bowler is not in the field entering that round;
- a bowler advanced without a block total;
- a Survivor stage has no squad designation or no matching squad;
- a Survivor stage already has outcome rows, unless I set `Replace = true`.

Warn, but do not refuse, when the number advancing differs from `advancing_count` (ties can exceed it), or when someone who did not advance outscored someone who did.

Dump, for each Series and round: the stage, the squad matched, the field size, how many bowled, how many advanced, the cut score, and the rows to be written.

## After it commits

Tell me to restart the API (it caches these reads), then:

- enter the prize fund, run **Recompute from here** on the Placement Round, review it and mark it official;
- never Recompute from a Qualifying tournament or the point list afterwards. These rounds have no squad scores to recalculate from, so that resets them to Computed and marks them Stale.
