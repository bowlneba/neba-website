# Fines in the Management Portal

Shows a year of fines, records payments made between tournaments, and holds the list of fines that staff choose from.

## Prerequisites

You need `Fines.View`. Admins, webmasters, managers and tournament directors hold every fines permission. Marking a payment also needs `Fines.RecordPayment`, and changing the list needs `FineTemplates.Create`, `FineTemplates.Edit` or `FineTemplates.Delete`. See [`docs/policies/README.md`](../policies/README.md).

## The year's fines

In the Management Portal, click **Fines**. The page shows fines given or paid in the year, plus every unpaid fine. Use **All**, **Unpaid**, **Paid** and **Waived** to narrow it, and **Year** to see another year. **Unpaid** shows every year at once. Home's "unpaid fines" line opens it.

![The year's fines](images/manage-fines/fines.png)

Click a tournament's name to open its fines page, where you can [give, change, waive or delete](tournament-fines.md) a fine.

## A payment between tournaments

1. Find the fine and click **Mark paid**. On a phone, tap the row first.
2. Enter the date paid and click **Mark paid**.

![Marking a payment between tournaments](images/manage-fines/mark-paid.png)

This money counts toward no tournament. Mark a payment made at a tournament on that tournament's [fines page](tournament-fines.md). If the bowler was not registered in that tournament, mark it here.

To reverse a payment between tournaments, click **Undo payment**. To undo a payment made at a tournament, open the fines page of the tournament where it was paid (**Paid or waived** names it). You can't undo it once that tournament is complete.

![The Undo this payment question](images/manage-fines/undo.png)

## The list of fines

Click **List of fines**.

![The list of fines](images/manage-fines/list.png)

- **Add a fine**: give a name, a description and a default amount.
- **Edit**: fines already given keep their old name and amount.
- **Retire**: the fine can no longer be given. **Bring back** reverses it; bring a retired fine back to edit it.
- **Delete**: only for a fine that has never been given.

![The Add a fine dialog](images/manage-fines/add.png)

## Troubleshooting

| What you see | What it means |
| --- | --- |
| **Delete** is grayed out | The fine has been given. Retire it instead. |
| "The list already has a fine with this name." | Names must differ, whatever their capitals. Retired fines count too. |
| "This may or may not have been saved..." | Click **Reload** and check before you try again. |

## Related

- [Fines at a tournament](tournament-fines.md).
- [Management Portal](management-portal.md).
