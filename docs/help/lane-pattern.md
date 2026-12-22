# Set a Tournament's Lane Pattern

Lets a tournament director, webmaster or admin choose the oil pattern a tournament uses and when bowlers may see it, on the Tournament Portal's **Lane Pattern** page.

## Prerequisites

You need the `Tournaments.SetLanePattern` permission, enforced via the dynamic `Permission:Tournaments.SetLanePattern` policy — see the `Permission:{value}` row in [`docs/policies/README.md`](../policies/README.md). Without it, the portal's sidebar has no "Lane Pattern" link. This permission is also the only one that shows a pattern before its reveal time.

## Steps

1. Go to the tournament's detail page (`/tournaments/{id}`) and click **Open in Tournament Portal**.
2. In the sidebar, click **Lane Pattern**.

   ![The Lane Pattern page before a pattern is chosen](images/lane-pattern/no-pattern.png)

3. Under **Pick existing**, type a pattern's name and choose it. A card shows its length, volume, ratios and, when known, a link to the Kegel pattern library.
4. If the pattern is not in the library, click **Add new**, fill in its details and click **Add to library**. This adds it to NEBA's library right away and chooses it, but does not set it on the tournament until you save.

   ![The Add new fields](images/lane-pattern/add-new.png)

5. In **Show to bowlers from**, enter the date and time bowlers may see the pattern, in your own time zone. Leave it blank to show it as soon as you save.

   ![A chosen pattern and the time bowlers may see it](images/lane-pattern/chosen-pattern.png)

6. Click **Save pattern**. The page then says which pattern is set for the tournament.

   ![A saved pattern that is still hidden from bowlers](images/lane-pattern/saved-hidden.png)

The portal's **Overview** shows the same: the lane pattern is under **Still missing** until one is set, then under **Set up** with its name and whether bowlers can see it. Only holders of `Tournaments.SetLanePattern` see that row.

## What bowlers see

- **Before the reveal time**: the pattern's length and ratio categories, and nothing that names the pattern. The page says **Hidden from bowlers** with the time.
- **After it, or with no time**: the whole pattern. The page says **Bowlers can see it**.
- **With no pattern**: the length and ratio categories entered for the season, if any.

You can change the pattern or the time at any time, also after the reveal and after the tournament has started. The Discord announcement of a reveal is posted once only.

## Remove the pattern

Click **Remove pattern** and confirm. The reveal time goes with it, and bowlers see only the length and ratio categories. The pattern stays in the library.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No "Lane Pattern" link | You don't hold `Tournaments.SetLanePattern`. If you were just given it, sign out and in again. |
| "Choose a pattern first." | You clicked **Save pattern** with no pattern chosen. |
| "Click 'Add to library' to add the new pattern first..." | You clicked **Save pattern** while **Add new** held details not yet in the library. Add them, or switch to **Pick existing**. Nothing was saved. |
| "The 'Show to bowlers from' time does not exist on that day..." | The clocks move forward that night and skip the time you entered. Choose another. Nothing was saved. |
| "Kegel ID must be the ID alone..." | You pasted a web address or part of the ID. Paste the ID only, or leave it blank. |
| "Finish the 'Show to bowlers from' date and time, or clear it." | Part of the date or time is missing or not real. Nothing was saved. |
| "Not Saved" | The server refused the change and the tournament is as it was. Refresh the page and try again. |
| "Patterns Not Loaded" | The pattern library could not be read. Refresh the page. |
| "Discard unsaved changes?" | You chose a pattern or a time and did not save it. |

## Related

- [`docs/help/create-tournament.md`](create-tournament.md) — the length and ratio categories entered when a tournament is created.
- [`docs/help/edit-tournament.md`](edit-tournament.md) — changing a tournament's other details.
- [`docs/policies/README.md`](../policies/README.md) — the policy this action requires.
