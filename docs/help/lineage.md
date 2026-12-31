# Lineage statement

Works out what NEBA owes the bowling center for a tournament's games, from the Tournament Portal's **Lineage** page. You can print the statement, or make it official, which keeps a copy with the tournament.

## Prerequisites

You need `Tournaments.ManageLineage`. Admins, webmasters, managers and tournament directors have it. Opening a saved PDF also needs `Tournaments.ViewArtifacts`. See [`docs/policies/README.md`](../policies/README.md).

A cancelled tournament has no lineage statement.

## Open the statement

1. Go to the tournament's page.
2. Click **Open in Tournament Portal**, then **Lineage**.

![The Lineage page](images/lineage/lineage.png)

The badge at the top says **Estimate** while any figure is still projected or unknown, and **Final** once every squad is bowled and the finals games are in. The line beside it says what is missing.

## Where each figure comes from

| Figure | Comes from |
| --- | --- |
| Entries | Each bowler who paid or has scores, once for each squad |
| Qualifying games per squad | The tournament's games per squad |
| Less games not finished | Games a bowler entered for but has no score for, once at least one bowler in the squad has all their games |
| Qualifying games | The scores. A squad counts every entry and shows **(projected)** until at least one bowler has all their games. A Baker squad has no scores to wait for: its games come from the paid entries, and show **(projected)** until it starts |
| Finals games | The match play scores. Before the finals are done, the number of finalists gives the games. The Masters has no projection |
| Lineage rate, trophy donation | You |

**Projected finals.** Count 2 games for each finalist but the winner, so 32 finalists give 62 games. In the Tournament of Champions, count 4.

**Baker.** A game is one team on one lane, so games come from the paid entries: 5 bowlers to a team, rounded up in each squad.

**Cut short.** Finals count only the games bowled. A squad with no scores counts 0, as long as another squad has scores. A squad that stopped before anyone finished all its games still counts every game it entered for, so check that figure. A cut-short Baker tournament counts every squad, bowled or not, so check it too.

## Set the amounts

1. Enter the **Lineage rate**: the price of one game for one bowler.
2. Check the **Trophy donation**. It starts at $50. Empty the box if the center gives none.
3. A **Finals games** box shows when the website cannot work out the finals games, such as for some team events, or when the tournament is over and the finals scores are not all in. Enter the number from the score sheets, and only after the finals are bowled. A typed number counts as in: the statement can turn **Final**, and **Make official** then gives no warning.
4. Click **Save amounts**.

![The amounts, with the print and official buttons](images/lineage/amounts.png)

Enter plain numbers with a period, such as `3.50`. Print and **Make official** are off until you save.

## Print

Click **Print** (**Print estimate** while the statement is an estimate). The PDF opens in a new tab. Tick **Include games by squad** first to list each squad. Printing saves nothing.

## Make it official

The official statement is the record of what the center is paid.

1. Tick **Include games by squad** if you want the squads on the saved copy.
2. Click **Make official**.
3. If the statement is an estimate, a warning says so. Click **Make official anyway** only if the center is to be paid this amount now.

![The warning for an estimate](images/lineage/warning.png)

The saved PDF is never marked **Estimate**, even when some games are projected.

The page then shows **Official statement**, with the date, games, amount and **Open PDF**. The PDF is kept with the tournament's [artifacts](tournament-artifacts.md) for staff only.

![The official statement](images/lineage/official.png)

If games or amounts change later, the page says the figures differ. Make it official again to replace the saved copy. Statements loaded from before this page existed have no PDF and are not compared.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| "Set and save the lineage rate first." | Enter the rate, then **Save amounts** |
| "The tournament has no number of games per squad." | Set the games per squad on the tournament |
| "Enter and save the finals games first." | Type the finals games, then **Save amounts** |
| "Save the amounts before you print or make it official." | Click **Save amounts** |
| "Enter numbers only." | Remove commas, signs and letters |
| "The rate must be above $0 and at most $99.99." | Fix the rate |
| "The donation must be from $0 to $9,999.99." | Fix the donation |
| "Finals games must be from 0 to 999." | Fix the number |
| "The rate (or donation) can have at most 2 decimals." | Use cents at most, such as 3.25 |
| "The figures still include projected games." | The scores changed while the page was open. Read the warning, then decide |
| "The finals games are worked out for this tournament." | Scores arrived, so there is nothing to type. Reload the page |
| "Someone else is saving this statement. Try again." | Wait a moment |
| "Not saved. Try again." | Your entries are still on the page. Click **Save amounts** again |
| "The statement could not be made. Try again." | Click **Make official** again. If it keeps failing, email website@bowlneba.com |
| "You no longer have access to the lineage statement. Sign in again, or ask an admin." | Sign in again |

## Related

- [Tournament Artifacts](tournament-artifacts.md)
- [Tournament scores](tournament-scores.md)
- [Prize list](prize-list.md)
