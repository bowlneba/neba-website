# Plan: the Tournament Portal's danger zone and "Edit details"

Follows the [frame plan](tournament-portal-frame.md), under #306, on the same branch. The decision is D-85 in the
[design guide](../design/tournament-portal/README.md). No API, contract or database change: the three actions use
endpoints that exist.

## Access

- `CanAccessTournamentPortal` also passes for a holder of `Tournaments.ManageTournamentStatus` or
  `Tournaments.DeleteTournament`, whatever areas are registered.
- The catalog answers this in one place (`CanOpenOverview`). The policy, the layout and the sidebar all use it.
- Such a person's sidebar shows **Overview**, and the areas they may open, if any.
- The sample content on the Overview links to the sample areas, so only a person who may open those sees it.

## Danger zone

A component at the bottom of the Overview, `TournamentDangerZone`.

| Action | Permission | Shown when |
| --- | --- | --- |
| Mark Truncated | `Tournaments.ManageTournamentStatus` | Status is Scheduled |
| Cancel Tournament | `Tournaments.ManageTournamentStatus` | Status is Scheduled |
| Delete Tournament | `Tournaments.DeleteTournament` | Always |

- Each keeps its confirm dialog, toasts and help button.
- Nothing shows when the person may do none of them.
- After truncate or cancel, the Overview loads the tournament again. After delete, it goes to `/tournaments`.
- The buttons, dialogs and handlers leave the public tournament page.

## Edit details

The public page's button and the edit page's heading read **Edit details**. The browser tab keeps "Edit {tournament name}"
once the tournament loads. The help page is retitled to match, and keeps its file name.

## Commits

1. The decision and this plan.
2. The two permissions open the portal.
3. The danger zone, and the three actions leave the public page. One commit, so the action is never in two places.
4. "Edit details".
5. Help pages and screenshots.
