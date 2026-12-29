# See and Print a Squad's Scores

Shows staff one squad's scores and squad cut on the Tournament Portal's **Scores** page, and prints them as a score sheet. The page is for reading only: scores are still entered in the management software.

## Prerequisites

You need the View Scores permission (`Scores.View`) — see the `Permission:Scores.View` row in [`docs/policies/README.md`](../policies/README.md). Admins, webmasters, managers and tournament directors hold it. Without it, the portal's sidebar has no "Scores" link. If you were just given it, sign out and in again.

The page shows the same tournament types as the public tournament page: Singles, Non-Champions, Senior, Women and Senior / Women. Team tournaments have no "Scores" link. A cancelled tournament shows no scores.

Bowlers do not use this page. They see scores on the tournament's public page. This page shows them even when the public page hides them. It also lists bowlers who paid and have no scores, which the public page leaves out.

## Steps

1. Go to the tournament's detail page (`/tournaments/{id}`) and click **Open in Tournament Portal**.
2. In the sidebar, under **Competition**, click **Scores**.
3. The page opens on the squad that matters now: the last squad to start, until an hour before the next one. Before the first squad, it is the first one. To see another, choose it at the top (on a phone, from the **Squad** list). The squad stays chosen when you move between **Scores** and **Lane Assignments**.

   ![A squad's counts, scores, cut line and bowlers who did not finish](images/tournament-scores/list.png)

After a new import from the management software, reload the page to see it. The page does not update by itself.

## Read the list

The line above the list gives the entries, the spots, how many advance when a tie adds bowlers, and the cut score.

| What you see | What it means |
| --- | --- |
| **Pos** | The bowler's place in this squad. |
| Letters after a name, such as **SR** | The bowler's side cut on the day the squad bowls. The page does not mark who made a side cut. |
| **+/−** | Pins over or under 200 a game. **E** is even. |
| A green score | The squad's high score for that game. |
| A gold score | A 300. |
| A blue bar under three scores | A block of 800 or more: games 1-3, or games 4-6. |
| The heavy line marked **Cut** | Everyone above it advances. |
| **Advanced on** and a squad | The bowler already advanced from that earlier squad. A bowler above this squad's line still takes a spot here, and the line does not move down. |
| **Did not finish** | Bowlers who have paid or started and do not have every game. They have no place. |

On a phone, each row shows the place, name and +/−. Tap a row to see the games and total.

![One bowler's row opened on a phone to show each game and the total](images/tournament-scores/games.png)

When nobody has every game yet, there is no cut line. Bowlers with more games are listed first, then by pins, so the numbers under **Pos** are not places yet.

## Print the score sheet

Click **Print score sheet**. A PDF opens in a new tab, ready to print on letter paper. It has the tournament's name and logo, the squad, the center and the date, and the same marks as the page, with these differences:

- A block of 800 or more has a dark green fill on its scores, not a blue bar. A 300 in the block stays gold.
- An earlier advancer prints as **Advanced** and the squad, such as "Advanced Sat 9 AM".
- A heavy line with no label marks the cut.

The button shows only when the squad has scores.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No "Scores" link | You don't hold `Scores.View`, or the tournament is a team event. If you were just given the permission, sign out and in again. |
| "No Access" | Your permission was removed. Ask an admin. |
| The site signs you out | Your sign-in ended. Sign in again. |
| "Unable to Load" | The server could not be reached. Click **Try again**. |
| "This tournament has no squads yet." | No squad has been entered for the tournament. |
| "That squad is not in this tournament." | The address is wrong or the squad was removed. Click **Go to the current squad**. |
| "This tournament was cancelled, so it has no scores." | Cancelled tournaments show none. |
| "This type of tournament has no squad scores." | Such as the Tournament of Champions. |
| "No scores yet for this squad." | No scores have been imported for this squad yet. Paid bowlers show under **Did not finish** once the first scores arrive. |
| Bowlers who finished show under **Did not finish** | The import is not complete, and the cut line is not final. Do not announce the cut. Import again in the management software, then reload. |
| "This tournament has no cut ratio, so no cut line shows." | The website cannot set the ratio. If the tournament should have a cut, ask the webmaster. |
| "The score sheet could not be made." | Close the tab and click **Print score sheet** again. |
| "This squad has no scores to print." | The squad's scores are gone or were never imported. Reload the **Scores** page. |
| "You may not print these scores." | Your permission was removed. Ask an admin. |

## Related

- [See a squad's lane assignments](lane-assignments.md) — who is on each pair.
- [`docs/policies/README.md`](../policies/README.md) — the policy this page requires.
