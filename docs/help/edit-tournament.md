# Edit a tournament's details

Lets staff update an existing tournament's details — name, type, dates, venue, entry fee, lane pattern categories, and logo.

## Prerequisites

You need the `Tournaments.EditTournament` permission, enforced via the dynamic `Permission:Tournaments.EditTournament` policy — see the `Permission:{value}` row in [`docs/policies/README.md`](../policies/README.md). If you don't have it, no "Edit details" button appears on the tournament's detail page, and `/tournaments/{id}/edit` shows a "you don't have permission" message instead of the form.

## Steps

1. Go to the tournament's detail page (`/tournaments/{id}`).
2. Click **Edit details** near the top of the page.

   ![Tournament detail page with the Edit details button visible](images/edit-tournament/detail-edit-button.png)

3. On the **Edit details** page, the form is pre-filled with the tournament's current values. Update any of:
   - **Basic Info** — **Name**, **Tournament Type**, **Start Date**, and **End Date** (all required — the season is re-derived automatically from the dates, so the dates must fall entirely within one already-configured season), and the **Counts toward season stats and awards** checkbox. The type cannot change once a tournament is completed, truncated or cancelled.
   - **Previous tournament** (in Basic Info, after the dates) — optional; see [`docs/help/create-tournament.md`](create-tournament.md) for how it works. A saved choice outside the three-season list stays selected, shown as "Saved selection", until you change it. Changing the tournament type or start date so the saved choice no longer fits clears it, with a note.
   - **Venue & Entry Fee** — an optional **Bowling Center**, required **Entry Fee** (zero or greater), and **NEBA Added Money** (zero or greater — money NEBA itself adds to the prize fund, shown to bowlers as "Added money" instead of the entry fee whenever it's set), plus an optional **External Registration URL** (must be a full address, e.g. `https://example.com`, if provided).
   - **Lane pattern** — what you see depends on whether a pattern has been chosen:
     - **No pattern yet**: set the **Length Category** and **Ratio Category**, or leave them as "Not specified".
     - **A pattern is chosen**: the categories come from the pattern and cannot be changed here. The page shows the pattern and whether bowlers can see it. Until its reveal time, only holders of `Tournaments.SetLanePattern` see which pattern it is; others see when its details will show.

     To choose, change or remove the pattern, or to set when bowlers see it, use the button that opens the Tournament Portal's [Lane Pattern page](lane-pattern.md). Only holders of `Tournaments.SetLanePattern` get the button.
   - **Logo** — if a logo is already set, it's shown with a **Remove current logo** button. Drag and drop, or click to browse for, a replacement image (up to 5 MB). If the tournament has no logo of its own (nothing was ever set, or you remove the current one), it displays its title sponsor's logo instead, as long as one is assigned to the tournament and has a logo of its own (see [`docs/help/manage-tournament-sponsors.md`](manage-tournament-sponsors.md)); if neither is set, a default logo based on the tournament type is shown.

   ![Edit details page pre-filled with existing tournament data](images/edit-tournament/edit-form.png)

   The **Save Changes** button is disabled while a logo upload is still in progress, so you can't submit with a half-uploaded file.

4. Click **Save Changes** to save, or **Cancel** to discard and return to the tournament's detail page.

   If you've made any changes and try to leave the page before saving — via **Cancel**, clicking away to another page, or closing/refreshing the browser tab — you're asked to confirm first ("Discard unsaved changes?" with **Leave**/**Stay** options, or your browser's own "leave site?" prompt for a tab close/refresh). Choose **Stay** (or cancel the browser prompt) to keep working on the form.

## What happens after you confirm

- **Success**: a "Tournament Updated" toast appears and you're taken back to the tournament's detail page (`/tournaments/{id}`).
- **A change of type can change the [side cuts](side-cuts.md)**: a team type deletes them, and the message says so. Between other types, a tournament that still has the usual side cuts for its old type gets the usual ones for the new type. Youth has none, so changing to Youth removes the usual ones. Side cuts that staff have changed are kept. A linked team tournament changed to another type gets that type's usual ones. One that is not linked and has none stays with none.
- **Failure**: the form stays on screen with an "Unable to Save Tournament" message explaining what went wrong (see Troubleshooting below) — nothing is saved, and you can fix the form and try again without re-entering everything.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No "Edit details" button on the tournament's detail page, or a "you don't have permission" message on `/tournaments/{id}/edit` | You don't hold `Tournaments.EditTournament` — ask an admin to grant it if you believe you should have it. |
| "This tournament could not be found." | The tournament was deleted, or the link/ID is wrong. Return to the Tournaments list and find it again. |
| "No season is configured that contains these tournament dates." | The Start Date/End Date range doesn't fall entirely within any existing season. Adjust the dates, or ask an admin to configure a season covering that range. |
| "The previous tournament ends on {date}; it must end before this tournament starts on {date}.", "The previous tournament is a {type} tournament; it must be a {type} tournament.", or "A tournament cannot be its own previous tournament." | The chosen previous tournament does not fit this one. Pick an earlier tournament of the same format, or clear the field. |
| "The previous tournament was not found." | The chosen tournament was deleted. Clear the field or pick another. |
| "Another tournament already uses this tournament as its previous tournament." | A tournament can be the previous tournament of one other tournament only. The list leaves out tournaments another tournament already follows, but the tournament you are editing keeps its own choice. If someone else chose it a moment ago, pick another or clear the field. |
| "The specified bowling center was not found." | The selected bowling center no longer exists or its certification number is invalid. Choose a different center or leave it unassigned. |
| "Name is required.", "Tournament type is required.", "Start date is required.", "End date is required.", "Entry fee must be zero or greater.", or "NEBA added money must be zero or greater." | A required field was left blank or invalid. Fill it in and try again. |
| A validation message about the external registration URL | The URL isn't a valid, absolute address (e.g. missing `https://`). Correct it and try again. |
| A red error status next to the logo upload (e.g. "File exceeds the maximum allowed size of 5 MB." / "Upload failed.") | The logo failed to upload — the rest of the form is unaffected. Remove it and try again with a smaller or different file. |
| Any other "Unable to Save Tournament" message | The server rejected the request; the message describes the specific problem. The tournament was not updated — correct the issue and submit again. |

## Related

- [`docs/policies/README.md`](../policies/README.md) — the `Permission:{value}` policy this action requires and how it's evaluated.
- [`docs/help/create-tournament.md`](create-tournament.md) — the equivalent doc for adding a new tournament.
- [`docs/help/edit-tournament-logo.md`](edit-tournament-logo.md) — changing only the logo, with a narrower permission.
- [`docs/help/side-cuts.md`](side-cuts.md) — the tournament's side cuts.