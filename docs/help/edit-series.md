# Edit a Series

Lets staff change a Series' name, logo, tournaments and Finale.

## Prerequisites

You need the `Series.EditSeries` permission, enforced through the dynamic `Permission:Series.EditSeries` policy. See the `Permission:{value}` row in [`docs/policies/README.md`](../policies/README.md). The Admin, Webmaster and Manager roles hold it. If you don't have it, no **Edit** button appears on the Series page.

Changing the logo through this form also needs the logo permission to be intact. If an admin has denied `Series.EditSeriesLogo` to your account, the form shows the logo read only, other changes still save, and the server refuses a logo change. A role that simply lacks the permission is not a denial: you can still change the logo here, because the logo is part of the Series.

## Steps

1. Go to the Series' page (`/series/{id}`) and click **Edit**.

   ![Series page with the Edit button at the top right](images/edit-series/detail-edit-button.png)

2. The form opens filled in with the current values. Change what you need. The fields work as they do when you create a Series (see [`create-series.md`](create-series.md)), with one difference: **Season** is shown but cannot be changed.
   ![Edit Series form filled with the Series' current tournaments and Finale](images/edit-series/edit-form.png)

3. Click **Save changes** to save, or **Cancel** to leave the Series as it was.

The whole Series saves at once: the name, the logo, the full list of tournaments and the Finale. If any rule is broken, nothing is saved and each message appears next to the row or field it names.

## Points as of

**Points as of** sets the tournament whose last day the Bowler of the Year point list uses for points and memberships. Leave it on **Last Qualifying tournament** unless the Series cuts its points later.

The list offers tournaments that are in the Series' season, count toward season stats, are not cancelled, end on or after the last Qualifying tournament, and end before the first Survivor tournament starts (with no Survivor Round, before the Placement tournament). The tournament need not be part of the Series. A saved choice stays listed even if it is later cancelled or stops counting toward season stats; pick another one.

You can change it even on a locked Series, until the first Survivor tournament is official (with no Survivor Round, until the Placement tournament is). Saving a new date recalculates the point list at once. The list returns to Computed, or Pending if the new tournament has no results yet, and Computed tournaments after it are recalculated. One that cannot be recalculated keeps its result and is marked Stale. If the list was official, the page asks you to confirm first.

## A locked Series

A Series locks as soon as any of its tournaments has been processed. A locked Series shows a banner at the top of the form and a read-only tournament grid.

While a Series is locked you can still:

- change the **name**;
- change or remove the **logo**;
- change the Finale's **date**, **start time** and **host center**, because a Finale can be rescheduled;
- change **Points as of**, until a later tournament is official.

You cannot add, remove, reorder or change tournaments, turn the Finale on or off, or change its finalist count. A save that tries to returns "This Series is locked because processing has begun."

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No **Edit** button | You don't hold `Series.EditSeries`. Ask an admin to grant it. |
| A "locked" banner and a read-only grid | Processing has begun for this Series. Only the name, logo, the Finale's date, time and center, and **Points as of** can change. |
| "Tournament 4 (Callahan's Bowl-O-Rama): this tournament is already in the 2026 Series." | That tournament belongs to another Series. Remove the row or pick another tournament. |
| "this tournament is no longer in the Series. Reload the Series and try again." | Someone else removed that tournament while you were editing. Reload the page and redo your change. |
| "The points tournament must end before the first Survivor or Placement tournament starts." | Pick an earlier tournament, or the last Qualifying tournament. |
| **Points as of** is disabled | A Survivor or Placement tournament is official, so the date is fixed. |
| The logo is read only | An admin has denied `Series.EditSeriesLogo` to your account. |
| "This Series could not be found." | Someone deleted it. Return to the Series list. |

The last save wins. If two people edit the same Series, the later save replaces the earlier one.

## Related

- [`docs/help/create-series.md`](create-series.md): how each field works.
- [`docs/help/edit-series-logo.md`](edit-series-logo.md): change only the logo, without edit rights to the rest.
- [`docs/help/delete-series.md`](delete-series.md): remove a Series.
- [`docs/policies/README.md`](../policies/README.md): the `Series.EditSeries` policy and the logo denial.
