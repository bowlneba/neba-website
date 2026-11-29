# CanViewSeriesAdvancement

**Status: registered and enforced.** `Permissions.CanViewSeriesAdvancementPolicyName` and `Permissions.SeriesAdvancementViewPermissions` are defined in `Permission.cs`, and `AddNebaPolicies()` (`PolicyExtensions.cs`) registers the policy for both the API and the Website.

## What it means

Succeeds when the caller holds **any** of `Series.EditSeries`, `Series.MakeStageOfficial` or `Series.ManageFinale`.

## Why it is its own policy

The season rail serves people who act on a Series in different ways. A Tournament Director marks tournaments official and runs the Finale but does not edit the Series, so `Series.EditSeries` alone would hide the rail from them. The dynamic `Permission:{value}` mechanism checks one permission, so an OR needs a static policy.

## Who satisfies it

- `Roles.Admin`, `Roles.Webmaster`, `Roles.Manager`: hold all three.
- `Roles.TournamentDirector`: holds `Series.MakeStageOfficial` and `Series.ManageFinale`.
- Other roles: do not.

`Series.ManagePayouts` alone does not pass it.

## Where it's enforced

- `GetSeriesAdvancementEndpoint` (`GET /series/{id}/advancement`).
- `SeriesDetail.razor.cs`, to decide whether to load the season rail.

Everyone who passes it sees bowler names, override reasons and authors, and prize amounts.

## What the public sees instead

`GET /series/{id}/advancers` is anonymous. It returns only what is settled: bowlers from Official tournaments, the Official point list, saved payout amounts, the Series Champion once decided, and the prize fund not yet paid. It never returns override reasons or authors.

## Related

- [ADR-0008](../adr/0008-policy-documentation-structure.md): why this file exists.
- [series-advancement.md](../help/series-advancement.md) and [series-payouts.md](../help/series-payouts.md).
