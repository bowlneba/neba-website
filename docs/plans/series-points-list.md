# Series: the point list as its own step

Status: **reviewed**, with the answers under [Decisions](#decisions). Ships in 1.4.0, built on the Series payouts branch. Built: domain, database, API, website and docs. Left: the pre-2026 load.

## Why

Today the Bowler of the Year point list is part of the last Qualifying Stage. That Stage's end date sets both the points date and the membership date, and the Stage cannot be made Official until the list has run.

Some Series cut the points later. In 2022 the last Qualifying tournament was in July, and the points were taken as of a September tournament. The website cannot express that.

## What changes

| | Today | New |
|---|---|---|
| Points date | End date of the last Qualifying tournament | End date of a chosen tournament; blank means the last Qualifying tournament |
| Membership date for the list | Same | Same (the chosen tournament's end date) |
| Status | Shares the last Qualifying Stage's | Its own: Pending, Computed, Official, and Stale |
| Last Qualifying Stage | Waits for the list before it can be Official | Does not wait |
| Survivor Rounds | Wait for the last Qualifying Stage | Wait for the list to be Official |
| Shown | Inside the last Qualifying card | Its own section between Qualifying and Survivor |
| Pre-2026 | Not calculated | Not calculated; loaded by script (see below) |

Unchanged: who is eligible (points above zero, a member on the date, not already in the field, not barred by a Clear slot override), ties at the cutoff all advance, vacancies are the total across all Qualifying Stages, and the points rules (including the Tournament of Champions exclusion).

Every Series with a Qualifying Stage has a point list, including one with the setting blank. There is no on/off setting: with no vacancies, the list is empty.

## The setting

An optional **points as of** tournament on the Series. A chosen tournament must:

- be in the Series' season and be stats-eligible;
- not be Cancelled;
- be the last Qualifying tournament, or end on or after its end date;
- end before the first Survivor tournament starts (with no Survivor Round, before the Placement tournament starts).

It need not be a tournament in the Series, and it may belong to another Series.

### When it can change

The setting is the one part of the tournament setup that stays editable after the Series locks. It can change until the first Survivor Stage is Official (with no Survivor Round, until the Placement Stage is Official).

Saving a new value recalculates at once:

- The list returns to Computed (or Pending, if the new tournament has no results yet). Staff mark it Official again.
- Computed Survivor and Placement Stages are recalculated from the new field. A Stage that cannot be recalculated, such as a pre-2026 Survivor Round with no squad scores, keeps its rows and is marked Stale.
- If the list was Official, the edit asks for confirmation first, because visitors stop seeing it.

## Calculation

The order of a calculation becomes: Qualifying Stages, **point list**, Survivor Stages, Placement Stage.

The list calculates when every Qualifying Stage has calculated, and either:

- there are no vacancies (it calculates at once, as today); or
- the chosen tournament is Completed or Truncated with results, and every stats-eligible tournament in the season ending on or before its date is finished with results.

It is triggered the same way qualifiers are: results recorded, tournament changed, season stats generated, or a Recompute. The first two must also find a Series by its **points as of** tournament, which today they cannot, because they only look at Stages.

If the chosen tournament stops being valid (cancelled, or its dates move), the list does not calculate; an already calculated list is marked Stale. The page says why.

### Marking Official and Recompute

- The list can be made Official once it is Computed, not Stale, and every Qualifying Stage is Official.
- A Survivor or Placement Stage can be made Official only after the list is.
- Recompute from a Qualifying Stage includes the list. The list also has its own **Recompute from here**.
- A Recompute that would reset an Official list asks for confirmation, like an Official Stage.

## Manual picks on the point list

Staff can add a bowler to the list and clear one, as on a Qualifying Stage. Confirmed 2026-11-28. A picked entry reads like any other point-list entry; only the admin list records the pick.

- **Add bowler:** any bowler not already in the field, with a reason and their points. An added bowler counts toward the vacancies, so the calculation fills only what is left.
- **Clear:** removes a bowler from the list and bars them from it. The calculation gives the spot to the next bowler in points.
- Allowed while the list is Computed, with the same permission as Qualifying overrides. Both can be removed.

## Pre-2026 Series

The website does **not** calculate a pre-2026 point list from points. It computes the list with nobody added, so that staff can add each bowler by hand. Added bowlers stay through every later calculation.

The rest of the historical fallback already built stays: qualifiers, the override picker, "already advanced" marks and tournament places.

## Data

The list cannot be a row in `series_stages`: each tournament can be on only one Stage, and the chosen tournament is often the last Qualifying tournament. It lives on `series`:

| Column | Meaning |
|---|---|
| `points_list_tournament_id` | Nullable. The chosen tournament; null means the last Qualifying tournament |
| `points_list_status` | 0 Pending, 1 Computed, 2 Official |
| `points_list_computed_at_utc` | Set when Computed or Official |
| `points_list_official_at_utc` | Set when Official |
| `points_list_is_stale` | As on a Stage |

`backfill_as_of` stays and holds the date the list used. Point-list entries stay in `series_field_entries` with a null source Stage. A check constraint ties the status to the timestamps, as on Stages.

Deleting a tournament that a Series uses for its points date is refused.

### Existing Series

Production already has series advancement, so the migration converts what is there. Where `backfill_as_of` is set, the list takes the status, timestamps and Stale mark of the last Qualifying Stage, and visitors see no change. Otherwise it is Pending.

A schema change means this ships in a release, not a hotfix.

## Screens and API

- **Create and edit Series:** an optional **Points as of** picker listing only valid tournaments, with "Last Qualifying tournament" as the blank choice. On a locked Series it is editable until the cutoff above.
- **Admin Series page:** a point list section with the tournament, date, status, vacancy count, entries, **Mark official** and **Recompute from here**. The progress strip counts it as a step.
- **Public Series page:** a **Bowler of the Year point list** section, shown once Official, giving the points date and each bowler's points. The Qualifying cards show only their own qualifiers.
- **API:** create and edit take the nullable tournament ID. Both advancement reads return the list as its own object, no longer inside the last Qualifying Stage. Mark Official and Recompute get point-list routes (`/series/{seriesId}/points-list/...`), with the same permissions as for Stages.
- **Also to update:** the e2e mock, `docs/help/series-advancement.md`, the ubiquitous language and the policy table.

## The pre-2026 load

1. Set **points as of** on each past Series.
2. Recompute from the first Stage. Qualifying calculates, and so does the point list, empty.
3. Check the qualifiers and mark the Qualifying Stages Official.
4. Take the points list as of the date, add each bowler to the point list, and mark it Official.
5. Load the **Survivor Rounds and the Placement Round** with LINQPad (`data-migration/Series Survivor Port.linq`). They load as Computed; mark each Survivor Round Official on the website.
6. Enter the prize fund, review the Placement Round and mark it Official.

Never Recompute a Survivor Round of a pre-2026 Series: the website has no squad scores for it. Until the website release with the match play ordering ships, do not Recompute its Placement Round either.

## Match play stop-gap

**Temporary.** The website does not record match play, so the Placement Round reads it from the Software's database (`Stats`, `Stats_MatchPlayStats`, `Stats_QualifyingStats`), matching tournaments and bowlers on legacy ids only.

- The rules see only `IPlacementPlaySource`. The legacy implementation is `LegacyPlacementPlaySource`.
- Qualifying blocks come from website squad scores when the tournament has any, else from the Software.
- Unreadable data (no connection, no legacy id, unknown tournament, unsupported round code, or an unlinked field bowler alongside an unmatched match play row) saves nothing. It is never treated as "no match play".
- Masters (double elimination) and Invitational (round robin) round codes are unsupported until a real Series needs them.

**To remove:** once match play records are in the website, implement `IPlacementPlaySource` from the website's tables and delete `LegacyPlacementPlaySource` and its legacy queries.

## Build order

1. Commit the historical fallback already on the branch.
2. Domain: the point list's state, calculation order, Official, Recompute and manual pick rules.
3. Database: columns, constraint, data conversion, tournament delete check.
4. API: definition field, reads, new routes, event lookups.
5. Website, then e2e.
6. Docs, and the new LINQPad prompt.

## Decisions

1. This ships in **1.4.0**, built on the Series payouts branch, which merges to `release/v1.4.0`.
2. The setting is edited in the **Series editor**.
3. With no vacancies, the list calculates without waiting for the chosen tournament, and still needs **Mark official** before the Survivor Rounds.
4. Past point lists are **picked by hand** on the website, not calculated and not loaded by script.
