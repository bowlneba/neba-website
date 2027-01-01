# CanAccessTournamentPortal

**Status: registered and enforced in the website only.** `TournamentPortalConfiguration.cs` builds it from the area list.

## What it means

Succeeds when the caller is signed in and holds the permission of at least one registered portal area, or one of the
permissions for the overview's own actions. A permission covers every tournament.

## Why it is not in `AddNebaPolicies()`

The API registers everything in `AddNebaPolicies()`. An endpoint guarded by "any area" would let one area's holder into
every other. The API does not know the name, so it cannot be used there; `ManagementPortalPolicyTests` keeps it that way.

## Who satisfies it

Whoever holds one of these. No role is granted the policy itself.

| In the portal | Permission |
| --- | --- |
| Overview's danger zone: truncate and cancel | `Tournaments.ManageTournamentStatus` |
| Overview's danger zone: delete | `Tournaments.DeleteTournament` |
| Lane Assignments | `Registrations.View` |
| Fines | `Fines.View` |
| Lineage | `Tournaments.ManageLineage` |
| Side Prize Funds | `Tournaments.ManageSideFunds` |
| Prize List | `Tournaments.ManagePrizeList` |
| Reports | `Tournaments.PrintFinalsReports` |

## Where it's enforced

- The portal's overview (`/tournaments/{id}/portal`).
- The **Open in Tournament Portal** link on the tournament's page.

It does not open any area. Each area's pages are locked to the area's own permission, and a page that no area owns is
refused.

## Related

- [tournament-portal.md](../architecture/tournament-portal.md): the rules for portal pages and endpoints.
- [ADR-0008](../adr/0008-policy-documentation-structure.md): why this file exists.
