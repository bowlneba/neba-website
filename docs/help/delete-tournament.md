# Delete a Tournament

Lets a webmaster or admin permanently remove a tournament from the site.

## Prerequisites

You need the `Tournaments.DeleteTournament` permission, enforced via the dynamic `Permission:Tournaments.DeleteTournament` policy — see the `Permission:{value}` row in [`docs/policies/README.md`](../policies/README.md). If you don't have it, the portal's danger zone has no delete button.

## Steps

1. Go to the tournament's detail page (`/tournaments/{id}`) and click **Open in Tournament Portal**.
2. On the portal's **Overview**, find the **Danger zone** at the bottom and click **Delete Tournament**.
3. A confirmation dialog titled **"Delete tournament?"** appears, naming the specific tournament and warning that its sponsor links, oil pattern assignments and unpaid registrations are removed too. The files on its **Artifacts** page are deleted with it. Review it — this step exists because deletion is not reversible.
4. Click **Delete** to confirm, or **Cancel** to back out and leave the tournament untouched.

![The danger zone on the Tournament Portal's Overview](images/delete-tournament/danger-zone.png)

![Delete confirmation dialog](images/delete-tournament/confirm-dialog.png)

## What happens after you confirm

- **Success**: a "Tournament Deleted" toast confirms removal, and you're redirected to the tournament schedule (`/tournaments`).
- **Failure**: a "Delete Failed" toast explains the problem, and you stay on the Overview with nothing removed.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No "Delete Tournament" button on the Overview, or no "Open in Tournament Portal" link | You don't hold `Tournaments.DeleteTournament` — ask an admin to grant it if you believe you should have it. |
| "Delete Failed" toast | The delete request was rejected by the server. Most commonly this means the tournament has recorded championship, entry, result, or match play history, has fines given or paid at it, has side prize fund winners, or has paid registrations, and cannot be deleted (a 409 conflict). It can also mean a permission or state problem on the request. The tournament was not removed; try again or contact support if it persists. |

## Related

- [`docs/policies/README.md`](../policies/README.md) — the `Permission:{value}` policy this action requires and how it's evaluated.
- [`docs/help/edit-tournament.md`](edit-tournament.md) — the equivalent doc for changing a tournament's details instead of removing it.
- [`docs/help/truncate-tournament.md`](truncate-tournament.md) and [`docs/help/cancel-tournament.md`](cancel-tournament.md) — flagging a tournament's status without deleting its record, a different and unrelated action.
