# Survivor Round override

**Status:** draft, on hold. Build only if the reason for the real case (below) calls for it.
**Target:** 1.4.2

## Why

In the Paul Forry Memorial Cup, the second Survivor Round took 32 bowlers by score. Sean Richard bowled the
round, placed 33rd on the squad among its bowlers, and was taken **in addition to** the 32, so 33 advanced.
They went on to cash in the Placement Round. We do not yet know why.

The website cannot record this. Stage Overrides exist only for Qualifying Stages
(`docs/ubiquitous-language.md`: "There is no override on a Survivor Stage").

**Stopgap, done by hand:** the round's `advancing_count` is changed from 32 to 33 and the load is run again
with `data-migration/Series Survivor Port.linq`.

## Before building

Confirm the reason, then check that this design still fits:

- If it is a standing rule (an exemption that applies every season), it may belong in the Series setup
  instead of a manual override.
- If the extra bowler took the place of someone who dropped out, we also need to remove an advancer. This plan
  does not.

## Rules

1. An override advances one bowler who **bowled** the Survivor Round and missed the cut.
2. It adds to the field. The advancing count does not change and nobody is bumped.
3. It advances only the named bowler. Others tied with that score stay out.
4. It needs a reason of up to 500 characters, and records who made it and when.
5. It is allowed while the Stage is Computed. An Official Stage needs a confirmed Recompute first.
6. It lasts through every Recompute until someone removes it.
7. It reads **No longer applies** when the bowler makes the cut by score, has no games on the squad, or is no
   longer in the field entering the round.
8. It counts for that round only. A later Survivor Round cuts the bowler like anyone else.
9. Admin, Webmaster and Manager may add and remove it.
10. The public page shows the bowler as advanced. It never shows the reason.

Out of scope: removing an advancer, advancing a bowler who did not bowl, and any change to the Placement
Round (it already takes whoever is marked as advanced).

## Design

### Permission

Add `Series.OverrideSurvivorRound`, seeded to Webmaster and Manager (Admin gets every permission).

Do not give Manager `Series.ManageAdvancement` instead. That would also open Qualifying and point list
overrides to Managers, which nobody has asked for.

### No migration

- `series_stage_overrides` already holds Stage Overrides for any Stage. Use `OverrideKind.Add`.
- `series_survivor_outcomes` needs no new column. A bowler advanced by override is an advanced outcome with an
  applied override for the same bowler.

### API

The two kinds of override need different permissions, so give Survivor Rounds their own use cases rather than
branching on permission inside the existing endpoint.

| Use case | Route |
|---|---|
| `CreateSurvivorOverride` | `POST /series/{id}/stages/{stageId}/survivor-overrides` (bowler id, reason, version) |
| `RemoveSurvivorOverride` | `DELETE /series/{id}/stages/{stageId}/survivor-overrides/{overrideId}?version=n` |

The existing `RemoveStageOverride` must refuse Survivor Stages, and the new remove must refuse every other kind.
Otherwise one permission could remove the other's overrides.

## Work

### 1. Domain (`Features/Series/Domain`)

- `Series.AdvanceBySurvivorOverride(...)`: Stage exists, version matches, Stage is Survivor, Stage is Computed.
  Then the bowler has a block total on this Stage, did not advance, and has no override on this Stage already.
  A bowler who fails these is `Error.Conflict`, because new scores can change the answer.
- Removal: share the logic in `RemoveOverride`, with the allowed Stage kind passed in.
- `ClearSlot` and `AddOverride` stay Qualifying only.
- `SurvivorComputation.Compute`: take `stage.Overrides`. Work out the cut from scores first, then mark each
  overridden bowler who has games as advanced. Return an `OverrideEffect` for each override.
- `Series.Advancement.cs`: `SameOutput` and `ApplyComputation` must compare and apply override effects for
  Survivor Stages. Today they do so only for Qualifying Stages.
- Update the XML comment on `StageOverride`, which says Qualifying only.

### 2. API, contracts and security

- `Permissions`: add the new permission to the list, and seed it in `SecurityRoleSeeder`.
- Two use cases with endpoint, summary, validator and handler, plus Refit methods in `ISeriesApi`.
- Check that `SeriesAdvancementReader` returns overrides for Survivor Stages in the Stage's `Overrides`.
- No change to `SurvivorOutcomeResponse`.

### 3. Website

- `SeriesDetail.razor.cs`: read the new permission.
- `SeriesMappingExtensions.MapStage`: set the add and remove flags for a Computed Survivor Stage from the new
  permission. Qualifying flags keep using `Series.ManageAdvancement`.
- `SeriesStageOutput.razor`: on a Survivor Round, an **Advance bowler** action on each row that bowled and did
  not advance, a reason dialog, and the **Admin overrides** table. The Actions column keys off the new
  permission.
- Mark an overridden bowler in the signed-in results. Check where the dashed cut line falls when the bowler is
  more than one place below the cut.

### 4. Port script

Without this, the feature does not work for any Series before 2026. Those Survivor Rounds have no squad scores
on the website, so the website cannot recalculate them: adding an override marks the Stage Stale and advances
nobody.

In `data-migration/Series Survivor Port.linq`:

- Read `series_stage_overrides` for each Survivor Stage.
- Apply them in `Calculate`, the same way `SurvivorComputation` does.
- Write each override's `applied` flag, and count a changed flag as a change.

The flow for an old Series is then: add the override on the website, run the script, mark the round Official.

### 5. Tests

- Domain: the cut plus one override gives 33 of 32; a tie with the overridden score stays out; each rejection;
  **No longer applies** in all three cases; the override survives Recompute; the next round and the Placement
  Round see the bowler.
- Endpoints: Admin, Webmaster and Manager allowed, Tournament Director refused; neither remove endpoint
  removes the other's override; Verify snapshots.
- bUnit: actions show by permission and status.
- E2E: add and remove an override, with new routes in `tests/e2e/mock-api/mock-api-server.ts`.

### 6. Docs

- `docs/ubiquitous-language.md`: Survivor Round rule 8, the Stage Override entry, and Rules Gaps item 17.
- `docs/help/series-advancement.md`: how to advance a bowler, and the permission table.
- `docs/policies/README.md`: a row for the new permission.

## Release

- Raise `<Version>` in `Directory.Build.props` to 1.4.2.
- There is no migration. Seeding the permission still has to run on deploy, so confirm how
  `SecurityRoleSeeder` runs before choosing a hotfix.
- Signed-in Managers and Webmasters may need to sign in again to get the new permission.

## Move the real case off the stopgap

After the release:

1. Set the round's `advancing_count` back to 32 in the database (a locked Series cannot change it on the
   website).
2. Add the override for Sean Richard, with the real reason.
3. Run the port script. It should advance the same 33 bowlers. If any round it changes is Official it needs
   `_resetOfficial = true`, which also clears an Official Placement Round's payouts and Finale results. Record
   the payouts first.
4. Mark the rounds Official again and restart the API.
