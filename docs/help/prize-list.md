# Prize list

Records a tournament's side prizes and prints the list of every prize paid, from the Tournament Portal's **Prize List** page. It makes two files:

- **Public list**: every prize, on the tournament's page under **Files**, where anyone can open it.
- **USBC copy**: for staff only. It adds USBC IDs and leaves out bowling balls.

## Prerequisites

You need `Tournaments.ManagePrizeList`. Admins, webmasters, managers and tournament directors have it. Opening the finished files from this page also needs `Tournaments.ViewArtifacts`. See [`docs/policies/README.md`](../policies/README.md).

The tournament must be completed (or cut short) and its results must have arrived from the management software. If they have not, send them again from the management software with **Sync Tournament Results**.

## Where each figure comes from

| Figure | Comes from | To change it |
| --- | --- | --- |
| Place, money, points | The management software | Change it there, then sync the results |
| High qualifier | Suggested from the scores | On this page |
| High side cut, bowling balls, unused entries, team entry cash | Only the website holds these | On this page |
| SMART mark | This page, or the [Earnings](1099-earnings.md) page for a place prize | Either page |

## Enter the side prizes

1. Go to the tournament's page.
2. Click **Open in Tournament Portal**, then **Prize List**.

![The Prize List page](images/prize-list/prize-list.png)

The first time, the page fills in suggestions from the scores. Nothing is kept until you save. Check each part.

### High qualifier

The top qualifying score is filled in, with $75. The management software already adds $75 to that bowler's money, so the list shows it on its own line and takes it off the place money. If you pay a different amount, change the bowler's money in the management software too. The page warns when the bowler's recorded money is less than the amount.

### High side cut

One prize across all side cuts. The page suggests the best score among side cut bowlers who are out of the money and did not get the first out ball.

1. Check the **Total prize**. It starts at $50.
2. Tick the winner. Tick more than one for a tie: the total is split and each share is rounded up to a whole dollar.
3. Click **Someone else** to pick a bowler who is not in the list.

![The high side cut section](images/prize-list/side-cut.png)

### Bowling balls

Singles events give one to the first bowler out of the money and one by raffle. Draw the raffle yourself and choose the winner here. A tie for first out goes to the higher game. Click **Add a ball** for any other. Click **Remove** to drop a row; a row with no bowler stops the save.

The website has no record of roll call, so check the first out ball if a side cut finalist missed it:

| How the absent bowler made the finals | Who takes their spot | Who gets the first out ball |
| --- | --- | --- |
| Squad cut or at large | The first at large bowler out | The absent bowler |
| Side cut, and that side cut has a next bowler | The next bowler in the side cut | The first at large bowler out |
| Side cut, with no one left in it | The first at large bowler out | The bowler right behind them |

An absent side cut bowler who did not get the ball can still win the high side cut. Check that section too.

### Tournament of Champions entry

Shown on tournaments that earn a title. Each winner gets an entry to the next Tournament of Champions. A winner who already holds one is ticked **Paid as cash instead of an entry**; change the amount if needed.

In singles, add that cash to the winner's first place money in the management software, then send the results again with **Sync Tournament Results**. The list shows the cash on its own line and takes it off the place money, so check the winner's money under **Place prizes** before you make the list. In team events, the website is the only record of the cash.

### Unused entries

Shown only on a Tournament of Champions. Tick a bowler to pay an unused entry as cash. An entry that is not paid out goes into the Champions prize fund.

A paid sign-up uses the entry, even if the bowler never bowls, so they are not listed. If you refund them and delete the sign-up, they are listed here, and the tournament director decides whether to pay the entry or leave it in the prize fund.

### SMART

A tick shows beside each cash prize of a bowler under 18 on the tournament's last day, already ticked. High qualifier money, and singles entry cash, follow the bowler's tick under **Place prizes**. SMART money is not 1099 earnings. See [Earnings](1099-earnings.md#scholarship-smart-money).

![The place prizes, with a SMART tick](images/prize-list/places.png)

## Side prize funds

Winners of a [side prize fund](side-prize-funds.md) print in a section of their own, one for each fund. Enter them on the **Side Prize Funds** page, not here. If you save winners after making the list, make it again.

## Team events

| Event | High qualifier | High side cut | Bowling balls |
| --- | --- | --- | --- |
| Doubles | Pick both partners | None | One for each partner on the first team out. No raffle |
| Trios, Baker | Pick each partner | None | None |

Each partner gets the high qualifier amount. Nothing is suggested.

## Save, then make the list

1. Click **Save**. This keeps what you entered.
2. Click **Make prize list**. This makes both files from what is saved and keeps them with the tournament.

![The two copies after they are made](images/prize-list/copies.png)

**Save** alone changes no file. If anything changes after a list is made, including a sync of results, the page says the copy is out of date. Make the list again. If two people save, the last save wins.

Delete any old 2026 printout that staff uploaded by hand: open **Artifacts**, then **Delete**. See [Tournament Artifacts](tournament-artifacts.md).

## Troubleshooting

| What you see | What it means |
| --- | --- |
| "Prizes can be entered once the tournament is completed and its results have arrived from the management software." | Complete the tournament, then sync its results |
| "Prizes can be entered once this tournament's results arrive from the management software." | Sync the results |
| "This tournament was cancelled, so no prizes can be entered." | Nothing to enter |
| "Enter an amount above 0, up to $9,999.99, with at most 2 decimals." | Fix the amount |
| "... is no longer in this tournament's records. Take them off." | A sync removed the bowler. Remove their prize, then save |
| "... is recorded with less than $75." | The bowler's money in the management software does not include the high qualifier amount. Fix it there, then sync the results |
| "Choose the bowler for this ball, or remove it." | Pick a bowler, or click **Remove** |
| "... already has a ball for this reason." | Change the reason or the bowler |
| **Make prize list** is off, "Save before making the list." | Click **Save** |
| "Someone else is saving or making this list. Try again." | Wait a moment |
| "Not saved. Try again." | Your entries are still on the page. Click **Save** again |
| "The list could not be made. The last copy is kept." | Click **Make prize list** again. If it keeps failing, email website@bowlneba.com |
| "You no longer have access to this prize list. Sign in again, or ask an admin." | Sign in again |

## Related

- [Side prize funds](side-prize-funds.md)
- [Tournament Artifacts](tournament-artifacts.md)
- [Earnings](1099-earnings.md)
- [Finals reports](finals-reports.md)
