# Series payouts and the Finale

Set what each Series Position pays, run the Finale, and correct what bowlers were paid. Visitors see the prize fund as soon as it is saved, and the standings, payouts and Series Champion once they are official.

## What it is

- **Prize fund.** An amount for each position. It is what a position is worth, with no bowler. A blank amount is "not set". Zero pays nothing and is a valid amount.
- **Payout.** What a bowler was awarded. Marking a round official saves payouts from the prize fund. A later change to the prize fund never changes a saved payout.
- **Finale.** With a Finale, the top finishers of the Placement Round are paid when the Finale is marked official. Everyone below them is paid when the Placement Round is marked official. Without a Finale, the Placement Round pays every position.

Saved payouts count in the bowler's tournament winnings for the season. The website does not track whether a payout was sent.

## Prerequisites

| Permission | Who holds it | What it allows |
| --- | --- | --- |
| `Series.ManagePayouts` | Admin, Webmaster, Manager | Set the prize fund. Change amounts when marking a round official. Edit saved payouts. |
| `Series.ManageFinale` | Admin, Webmaster, Manager, Tournament Director | Replace a finalist. Enter the finishing order. |
| `Series.MakeStageOfficial` | Admin, Webmaster, Manager, Tournament Director | Mark the Placement Round or the Finale official, which saves payouts. |
| `Series.EditSeries` | Admin, Webmaster, Manager | Recompute, which can clear payouts after a confirmation. |

A Tournament Director sees the prize amounts and cannot change them.

See [`docs/policies/README.md`](../policies/README.md).

## Set the prize fund

1. On the Series page, click **Prize fund**.
2. Type an amount for each position. Leave a position blank if it is not decided. Type `0` for a position that pays nothing.
3. To pay a position that is not listed, click **Add position**.
4. Click **Save prize fund**.

![The Prize Fund page](images/series-payouts/prize-fund.png)

Saved amounts show on the public Series page right away. If a position has no amount but a later one does, the page warns you, for example "No amount for 2nd". You can still save. Visitors see **TBA** for that position.

The **Paid to** column shows who already has a saved payout. If someone else changed the Series while you typed, the page keeps what you typed and offers **Reload prize fund**.

## Mark the Placement Round official

1. On the Series page, click **Mark official** on the Placement Round.
2. Check the list. It shows each bowler this step pays and the amount.
3. To split a tie, change the amounts. For example, if 7th pays $200 and 8th pays $150, enter $175 for both. Positions do not change. A warning shows when the amounts no longer add up to the prize fund. It does not stop you.
4. Click **Mark official**.

![The Mark the Placement round official confirmation](images/series-payouts/mark-placement.png)

Every position the step pays needs a prize amount, even one you plan to change. If one is missing, the confirmation names it and the button stays off. Changing amounts takes `Series.ManagePayouts`.

## Run the Finale

The **Finale** section shows on the Series page once the Placement Round is official.

![The Finale section with the finalists in seed order](images/series-payouts/finale-panel.png)

A Finale in a Series with no Placement tournament cannot be run here. The section says so.

### Replace a finalist

Use this when a finalist cannot bowl.

1. Click **Replace** next to the finalist.
2. The best-placed bowler below the cut is already chosen. Pick another if needed. Bowlers who have died are not listed.
3. Read what moves, then click **Replace finalist**.

![The Replace pop-up](images/series-payouts/replace.png)

The two bowlers swap position. A saved payout stays with its position, so it moves to the other bowler. A finishing order you entered is cleared. Swap the same two back to undo, unless the bowler you replaced has died. You cannot replace a finalist once the Finale is official.

### Enter the finishing order

1. Click **Enter finishing order**.
2. Pick the bowler for each place. Picking a bowler who already has a place moves them.
3. Click **Save order**.

![The finishing order pop-up](images/series-payouts/finishing-order.png)

The order is not public yet.

### Mark the Finale official

1. Click **Mark Finale official**.
2. Check the amounts, and change them if needed.
3. Click **Mark official**.

![The Mark the Finale official confirmation](images/series-payouts/mark-finale.png)

You cannot mark the Finale official while the Placement Round is out of date. Recompute it first.

### Change an official finishing order

1. Click **Change finishing order**.
2. Pick the new order and click **Save order**.
3. A second confirmation lists the finalist payouts it clears. Click **Change order**.

![The confirmation before an official order changes](images/series-payouts/change-order-confirm.png)

The Finale goes back to not official and the Champion leaves the public page. Mark it official again when the order is right.

## Warnings you may see

**A position with no amount.** The Prize Fund page warns when a position between others has no amount. You can still save; the public page shows **TBA** for it.

![The warning for a gap in the prize fund](images/series-payouts/prize-fund-gap.png)

**Someone else changed the Series.** The save is refused and what you typed stays on screen. Note your amounts, click **Reload prize fund**, then enter them again.

![A refused save on the Prize Fund page](images/series-payouts/prize-fund-conflict.png)

**Amounts missing at Mark official.** You cannot mark the round official until every position it pays has an amount. Click **Set it in the prize fund** to add them.

![Mark official with amounts missing](images/series-payouts/mark-missing.png)

## Edit saved payouts

Once payouts exist, the Placement Round card shows the standings and an **Edit payouts** button.

![Final standings in the Placement Round card](images/series-payouts/admin-standings.png)

1. Click **Edit payouts**.
2. Change the amounts.
3. Click **Save payouts**.

![The Edit payouts pop-up](images/series-payouts/edit-payouts.png)

This changes no position, bowler or official mark, and does not change the prize fund.

## Recompute

A Recompute that reaches an official Placement Round clears its saved payouts, finalist replacements, the finishing order and the Finale's official mark. The confirmation lists each one first. The prize fund stays.

![The Recompute confirmation listing what it clears](images/series-payouts/recompute-confirm.png)

## What visitors see

| State | Series page |
| --- | --- |
| Before the Placement Round is official | The prize fund. No standings |
| Placement Round official, with a Finale | Positions and amounts below the cut. Finalists show "In the Finale" with no order or amount. The prize fund shows the Finale positions only |
| Finishing order entered, not official | No change |
| Finale official, or no Finale and the Placement Round official | Full final standings, amounts and the Series Champion. No prize fund |

Once there is a Series Champion, the Series list also shows their name beside the Series, for both current and past Series.

![The Series list with a past Series showing its Champion](images/series-payouts/public-series-list.png)

### The prize fund card

Everyone, staff included, sees a **Prize fund** card with the note "Prize fund is subject to change until results are official."

![The prize fund card on the Series page](images/series-payouts/public-prize-fund.png)

- With a Finale, the amounts split into **Finale** and **Placement**.
- Neighboring positions that pay the same share one line, such as "5th to 6th, $100 each".
- Every position up to the last one with an amount is listed. One with no amount shows **TBA**.
- The total shows only when no listed position is TBA.
- The card is not there until an amount is saved.

![The public Series page with a Champion](images/series-payouts/public-final.png)

## Troubleshooting

| What you see | What to do |
| --- | --- |
| No **Prize fund** button | You do not hold `Series.ManagePayouts`. |
| "No amount is set for ..." | Set an amount for each position listed on the prize fund page. A Tournament Director asks an Admin, Webmaster or Manager. |
| A "Series Changed" message | Someone else changed the Series. The page reloaded. Check it and try again. |
| No **Mark Finale official** button | No finishing order is entered, the Finale is already official, or you do not hold `Series.MakeStageOfficial`. |
| **Mark Finale official** is off | The Placement Round is out of date. Recompute it. |
| No **Replace** link | The Finale is official, or you do not hold `Series.ManageFinale`. |
| "Couldn't replace the finalist: This bowler cannot be chosen." | This bowler can no longer be picked, for example because they have died. Pick another bowler. |
| A payout is wrong | Click **Edit payouts**. |

## Related

- [`series-advancement.md`](series-advancement.md): how bowlers advance and how rounds are marked official.
- [`edit-series.md`](edit-series.md): change a Series' Finale date, time and center.
- [`docs/policies/README.md`](../policies/README.md): who holds each permission.
