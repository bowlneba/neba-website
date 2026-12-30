# Finals reports

Shows who made the finals, and prints the match play paperwork, from the Tournament Portal's **Reports** page. There are three reports:

| Report | What it holds | Saved as a public file |
| --- | --- | --- |
| Cut Sheet | Who made the finals from each squad, the side cuts and at large | Yes |
| Match Play Bracket | Seeds, scores and winners on one page, with green lines for winners and red for those who went out. An eliminator prints as a list for each round | Yes |
| Finals Recap Sheet | One sheet for each match, with seeds and names filled in. An eliminator has one for each bowler in each round | No |

Reports start with 2026 singles tournaments. Youth, doubles, trios, Masters and Invitational tournaments have none yet. Neither does the Tournament of Champions from 2027, except the bracket and recap sheets once match play has come over.

## Prerequisites

You need `Tournaments.PrintFinalsReports`. Admins, webmasters, managers and tournament directors have it. See [`docs/policies/README.md`](../policies/README.md).

Scores and match play come from the management software. Import them first.

## Print a report

1. Go to the tournament's page.
2. Click **Open in Tournament Portal**, then **Reports**.

![The Reports page of a tournament](images/finals-reports/reports.png)

3. Find the report and click **Print**.

The PDF opens in a new tab. It is made at the moment you click, so it has the newest scores even if the page has been open for a while.

The label next to **Print** says how far to trust it:

| Label | Meaning |
| --- | --- |
| Projected | A squad is still to be scored. Only the cut sheet prints like this. It is for staff, and it will change |
| Before roll call | The seeds come from qualifying. Match play has not come over, so nobody who is absent has been replaced |
| Final | It uses every squad's scores. A bracket or recap sheet also uses the match play that has come over |

A warning under **Print** says what to check before you hand the sheet out. For example, a bowler with no birth date or gender on file is in no side cut.

### Recap sheets

1. Choose the **Round**.
2. Click **Print**.

The line under the list counts the sheets. A sheet is "not yet determined" when an earlier match has not said who bowls it. Clear **Include sheets not yet determined** to print only the ones with names.

![Choosing a round of finals recap sheets](images/finals-reports/recap.png)

## Read the cut sheet

The top line counts entries, bowlers and finalists. Below it are a box for each squad, a box for each side cut, and **At Large**. A side cut box's heading is in that side cut's color; side cuts that share a box use the color of the one listed first. The number at the right of a box's heading is the lowest score that got in.

| On the sheet | Meaning |
| --- | --- |
| Still to bowl, held | The squad's spots are kept until it is scored |
| Squad | A side cut bowler who also made a squad cut |
| At large | A side cut bowler who would have made it at large anyway |
| Re-entry | The bowler has more than one entry. Shown only while a squad is still to bowl |
| A roll-off box | Tied bowlers who must roll for fewer spots. The sheet names no winner |
| Cash spots | Bowlers who cash but are not finalists |
| First five out | The next best scores. Projected sheets only |
| Advanced | Won a place through a roll-off |
| In finals | Bowled match play. They either won the roll-off or took an open spot; the data cannot tell which |
| Replacement | Bowled the finals in place of a finalist |
| Did not bowl finals | Made the cut but did not bowl match play |

A tournament with no finals ratio on file has no at large cut. The tournament's **Overview** in the portal says so. That is not the normal setup.

![The Overview's Still missing list, warning that there is no finals ratio](images/finals-reports/no-finals-ratio.png)

## The public copies

When a tournament is completed, the website saves the cut sheet and the bracket as public files. Anyone can open them from the tournament's page, under **Files**. The bracket is saved once match play has come over. A new import of scores or match play, or completing the tournament again, remakes them. Nothing is saved for a tournament that was cut short, but you can save one by hand.

The **Public copy** column shows when each copy was saved. Click the date to open it.

To save or remake a copy by hand:

1. Print the report first and read it.
2. In the **Public copy** column, click **Save public copy** or **Remake**.
3. Wait for the message that the report was saved.

- **Save public copy** appears on the cut sheet or bracket of a completed or cut-short tournament, when it is Final and has no copy. Anyone can open what you save, so read it first.
- **Remake** makes the copy again from the data as it is now.
- "A new copy is being made" means scores or match play changed after the copy was saved. Reload the page in a minute. If the message stays, choose **Remake**.

Nothing else remakes a copy. Choose **Remake** yourself after these:

- You typed tie breaker scores into the database for a tied match. Remake the bracket.
- You fixed a bowler's birth date or gender, or an entry or payment. Remake the cut sheet.
- Anything changed on a tournament that was cut short. Its copies are never remade by themselves.

The copies also show on the **Artifacts** page. There you can rename one, make it staff only or delete it. A remake keeps the name and who can see it. A deleted copy comes back at the next import of scores or match play. To keep one off the tournament's page, make it **Staff only** instead. See [Tournament Artifacts](tournament-artifacts.md).

## Troubleshooting

| What you see | What it means |
| --- | --- |
| "Every squad must be scored first." | Import the missing squad's scores. The cut sheet still prints as Projected |
| "No one has entered yet." | Nothing is wrong. Import the entries or scores first |
| "This tournament has no squad cut ratio on file." | Nothing prints without it. The website cannot set it yet, so ask a developer |
| "Reports start with 2026 tournaments." | Older tournaments keep the sheets staff uploaded |
| "There is no cut rule for this type of tournament." | The type has no reports yet |
| "The 2027 rule for the Tournament of Champions is not set." | The rule is not decided. The bracket and recap sheets print once match play has come over |
| "This report is being saved. Try again." | Someone else, or the website, is saving it. Wait a moment |
| "No sheet in this round is determined yet." | Tick **Include sheets not yet determined**, or wait for the earlier round |
| "This tournament was cancelled, so it has no reports." | Nothing to print |
| "Reports for team tournaments are not available yet." | Only singles tournaments have reports |
| "The copy could not be saved. Try again." | Click the button again. If it keeps failing, print the report and upload it on the **Artifacts** page |

A Discord alert says when the website could not save a copy by itself, and why. If it says "Match play has not come over." or "Every squad must be scored first.", import what is missing; the import saves the copy. Otherwise open **Reports** and choose **Save public copy** or **Remake**.

## Related

- [Tournament Artifacts](tournament-artifacts.md)
- [Tournament scores](tournament-scores.md)
- [Side cuts](side-cuts.md)
