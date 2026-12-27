# Edit a bowling center's lanes

The website keeps each center's lane numbers. The Tournament Portal uses them to draw lane pairs.

## Prerequisites

| Permission | Who holds it | What it allows |
|---|---|---|
| `BowlingCenters.ViewCenters` | Admin, Webmaster, Manager, Tournament Director | See the list of centers and each record. |
| `BowlingCenters.EditLanes` | Admin, Webmaster, Manager, Tournament Director | Change a center's lanes. |

## Change the lanes

1. Open **Bowling Centers** in the Management Portal and choose the center.
2. Under **Lanes**, choose **Edit lanes**.

![A center's lanes with the Edit lanes button](images/edit-bowling-center-lanes/view.png)

3. Change the first lane, last lane or pin fall of a range. **Add range** adds one and **Remove** takes one away.
4. Check the old and new totals at the bottom.
5. Choose **Save**. **Cancel** keeps the lanes as they were.

![The lane form with two ranges](images/edit-bowling-center-lanes/form.png)

## Leave a gap

Enter the lanes on each side of the gap as two ranges. A center with lanes 1-60 that puts an arcade where lanes 23-26
were has two ranges: 1-22 and 27-60. That is 56 lanes in 28 pairs.

![A saved gap: two ranges and the total](images/edit-bowling-center-lanes/gap.png)

## Rules

- A center has at least one range.
- A range starts on an odd lane and ends on a higher, even lane.
- Ranges cannot overlap.
- Two ranges that touch and have the same pin fall must be entered as one.
- Lane numbers run from 1 to 200.

## If the save is refused

- A message names the range. A blank or out-of-range number shows under its row; a broken rule shows above the rows.
  Fix it and save again.
- "Someone else saved this center first" means the page now shows the latest lanes. Make your change again.
- "The save may or may not have gone through": choose **Reload** and check the lanes.

![A missing lane number named under its row](images/edit-bowling-center-lanes/refused.png)

## What else to know

- **Edit lanes** is grayed out while an address check is open. A center can have at most 50 ranges.
- The management software keeps its own lane count and still assigns lanes. Correct it there too.
- A change also changes the empty pairs and lane limits shown for tournaments already bowled at the center. Bowlers'
  lanes do not change.
