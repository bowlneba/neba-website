# Set a Tournament's Side Cuts

Lets staff choose which side cuts a tournament has, which is filled first and each one's ratio, on the Tournament Portal's **Side Cuts** page.

## Prerequisites

You need the `Tournaments.SetSideCuts` permission, enforced via the dynamic `Permission:Tournaments.SetSideCuts` policy — see the `Permission:{value}` row in [`docs/policies/README.md`](../policies/README.md). Without it, the portal's sidebar has no "Side Cuts" link. Seeing the side cut counts and colors on [Lane Assignments](lane-assignments.md) does not need it.

Team tournaments have no side cuts, so the sidebar has no link for them.

## Steps

1. Go to the tournament's detail page (`/tournaments/{id}`) and click **Open in Tournament Portal**.
2. In the sidebar, click **Side Cuts**.

   ![The Side Cuts page with three separate side cuts](images/side-cuts/separate.png)

3. Tick each side cut the tournament has. A side cut you tick goes after the others, with a ratio of 1 in 7.
4. Set each one's **Priority**. A bowler goes to the lowest priority number they fit, and only to that one.
5. To combine side cuts into one pool, give them the same priority number. They then share one ratio.

   ![Super Senior and Senior combined into one pool](images/side-cuts/combined.png)

6. Set each **Ratio**: in "1 in 7", one spot for every seven bowlers.
7. Read **Who goes where** to check the result before you save.
8. Click **Save side cuts**.

Changes here do not reach the management software.

## What a tournament starts with

A tournament linked from the management software gets the usual side cuts for its type: Women, then Super Senior, then Senior, each separate, at 1 in 7. Some types get fewer, and team tournaments get none.

A tournament that is only on the website, or was linked to the management software by hand, has none. Set them on this page.

## When side cuts cannot change

Once a tournament is completed, truncated or cancelled, the page shows its side cuts but does not let you change them.

Changing a tournament to a team type on [Edit Tournament](edit-tournament.md) deletes its side cuts.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No "Side Cuts" link | You don't hold `Tournaments.SetSideCuts`, or it is a team tournament. If you were just given the permission, sign out and in again. |
| "... will never have anyone" | Everyone who fits that side cut fits one filled before it. Give it a lower priority number than theirs, combine them, or untick it. You may still save. |
| "Each ratio must be a number from 1 to 100." | A ratio is blank or out of range. Nothing was saved. |
| "Team tournaments have no side cuts." | The tournament is a team event. |
| "Not Saved" | The server refused the change and the tournament is as it was. Refresh the page and try again. |
| "Discard unsaved changes?" | You changed something and did not save it. |

## Related

- [`docs/help/lane-assignments.md`](lane-assignments.md) — each squad's side cut counts and colors.
- [`docs/help/edit-tournament.md`](edit-tournament.md) — changing a tournament's type.
- [`docs/policies/README.md`](../policies/README.md) — the policy this action requires.
