# Fines at a Tournament

Lets staff give a bowler a fine, take payment for it and let a bowler off, on the Tournament Portal's **Fines** page.

## Prerequisites

You need `Fines.View` to open the page. Each action also needs its own permission: `Fines.Give`, `Fines.Edit`, `Fines.Waive`, `Fines.Delete` or `Fines.RecordPayment`. Admins, webmasters, managers and tournament directors hold them all. A button you have no permission for is not there. See [`docs/policies/README.md`](../policies/README.md).

## Steps

Go to the tournament's page, click **Open in Tournament Portal**, then **Fines**.

![The Fines page of a tournament](images/tournament-fines/fines.png)

**Unpaid** lists the fines given here that are still owed, and fines from other tournaments owed by bowlers registered here. **Paid or waived** lists what has been settled.

### Give a fine

1. Click **Give a fine**.
2. Choose the bowler. The box offers bowlers registered here. For anyone else, click **Not registered here? Search all bowlers** and type at least 3 letters.
3. Choose the fine. The amount fills in, and you may change it.
4. Choose a squad and add a note if you wish. Staff who can see fines can read the note.
5. Click **Give fine**.

![The Give a fine dialog](images/tournament-fines/give.png)

### Mark a fine paid

Click **Mark paid**, choose the squad or **Finals** where the bowler paid, check the date and click **Mark paid**. A squad that has not bowled yet cannot be chosen. Fines are paid in full. The money counts as this tournament's income.

![The Mark paid dialog](images/tournament-fines/mark-paid.png)

### Change, waive or delete

These work on any unpaid fine given here, whatever the tournament's status.

- **Change**: the fine, amount, squad or note. To fix a wrong bowler, delete the fine and give it again.
- **Waive**: lets the bowler off. A reason is required, and a waive can't be undone.
- **Delete**: only for a fine entered by mistake.

![The Change fine dialog](images/tournament-fines/change.png)

![The Waive fine dialog](images/tournament-fines/waive.png)

![The Delete this fine question](images/tournament-fines/delete.png)

### Undo a payment

Click **Undo payment** and confirm. The fine is unpaid again and comes off this tournament's income.

![The Undo this payment question](images/tournament-fines/undo.png)

## What each tournament status allows

| Tournament | Give a fine | Mark paid and undo |
| --- | --- | --- |
| Before its first day | No | No |
| Under way | Yes | Yes |
| Truncated | Yes | Yes |
| Completed | Yes | No. Mark later payments in the [Management Portal](manage-fines.md) |
| Cancelled | No | No new payments. An earlier one can be undone |

## Troubleshooting

| What you see | What it means |
| --- | --- |
| A grayed-out button | The reason is written above the list or beside the button. |
| "This may or may not have been saved..." | The connection failed during a save. Click **Reload** and check the list before you try again, so that nobody is fined or paid twice. |
| A message that someone else changed the fine | Click **Reload**, then try again. |
| "Discard unsaved changes?" | You typed in a dialog and did not save. |

A bowler who pays at a tournament they are not registered in has no **Mark paid** there for an old fine. Mark it in the [Management Portal](manage-fines.md).

## Related

- [Fines in the Management Portal](manage-fines.md).
