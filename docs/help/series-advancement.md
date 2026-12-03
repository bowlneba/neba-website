# Series advancement

Shows who advances through each tournament of a Series. Staff review each result, fix the field when it is wrong, and mark the tournament official. Visitors see the names once a tournament is official.

## What it is

A Series is a chain of tournaments. Each tournament has a job: Qualifying, Survivor or Placement. When a tournament in the Series completes, the website works out who advances. You do not enter results by hand.

- **Qualifying.** The top finishers of the tournament take that tournament's slots. A bowler must be a member on the tournament's end date. If a slot goes to a non-member, or to a bowler who already qualified, the slot is vacant.
- **Bowler of the Year point list.** This step comes after the last Qualifying tournament. The vacant slots of all the Qualifying tournaments go to the next bowlers in Open Bowler of the Year points. See [The point list](#the-point-list).
- **Survivor Round.** The Series cuts the field by the score of one squad. Each bowler gets a block total, and the best totals advance.
- **Placement Round.** Bowlers are ranked by how far they got in the tournament. See [How the Placement Round ranks bowlers](#how-the-placement-round-ranks-bowlers). If the Series has a Finale, the top positions are the finalists.

**Tournaments before 2026.** The website uses their historical results. It does not work out a point list from points when the points date is before 2026: the list computes with nobody on it, and an Admin or Webmaster adds each bowler by hand. A Survivor Round before 2026 has no squad scores, so it does not compute.

A tournament in a Series computes only when it is completed (or truncated), it has results, and the step before it has computed. Until then it stays Pending.

## How the Placement Round ranks bowlers

1. **Match play bowlers** come first: the champion, then the loser of the final, then those who lost in the round of 4, 8, 16, 32 and so on.
2. **Bowlers who lost in the same round** are ordered by their score in that match, highest first. A match with no score ranks last in its round. Finishing place and Bowler of the Year points do not decide this.
3. **Bowlers who did not make match play** come next, by finishing place. Those with no place are ordered by their highest qualifying block, then that block's high game.
4. **Bowlers who did not bowl** come last, by last name, then first name.

Any tie left falls back to finishing place. Positions never tie, so settle tied money in the prize amounts when you mark the round official.

**Match play comes from the Software** for now. The website reads it when the Placement Round computes. A change to match play in the Software does not reach the website by itself: use **Recompute from here** on the Placement Round.

An Official Placement Round does not block other changes: when an event cannot read match play, the website saves the rest and does not check that Placement Round. After results change in its tournament, check it once match play can be read again.

Otherwise, if the website cannot read match play, **nothing is saved**, including changes to earlier tournaments in the same run. A **Recompute** that reaches the Placement Round counts here, Official or not. You see "Match play results for the Placement tournament could not be read" and the reason:

| Reason | What to do |
| --- | --- |
| The Software's database could not be read | Try again later. If it keeps failing, tell the Webmaster. |
| The tournament is not linked to the Software, or was not found there | Tell the Webmaster. |
| Its finals format is not supported | Masters and round-robin finals cannot be ranked yet. Tell the Webmaster. |
| Not linked to the Software: (names) | Tell the Webmaster, who links those bowlers. |

## The point list

The point list has its own status, Mark official and Recompute.

**The points date.** Points and memberships are taken as of the end date of one tournament. That is the last Qualifying tournament unless the Series picks another with **Points as of** (see [`edit-series.md`](edit-series.md#points-as-of)).

**Who gets a spot.** A bowler needs more than zero points, must be a member on the points date, and must not already be in the field. Ties at the cutoff all advance.

**When it computes.** Every Qualifying tournament has computed, and either there are no vacancies, or the points tournament is finished with results and so is every stats-eligible tournament in the season up to its date. The Series' own Survivor and Placement tournaments never count toward the list, even one that starts that same day.

A Qualifying tournament computes only once at least one result has a finishing place. Team results that are not yet grouped have none.

**When the points tournament stops being valid** (cancelled, or its dates move), the list does not compute. A list that already computed is marked **Stale**. The card says why.

Open the list's card to see each bowler and their points.

![The point list card, open](images/series-advancement/points-list.png)

## Prerequisites

You need the `Series.EditSeries`, `Series.MakeStageOfficial` or `Series.ManageFinale` permission to see the season rail. Without one, the Series page shows the public view.

| Permission | Who holds it | What it allows |
| --- | --- | --- |
| `Series.EditSeries` | Admin, Webmaster, Manager | See the rail. Pick squad. Recompute. |
| `Series.MakeStageOfficial` | Admin, Webmaster, Manager, Tournament Director | See the rail. Mark a tournament official. |
| `Series.ManageAdvancement` | Admin, Webmaster | Add bowler, Clear slot, Remove override. |

A Tournament Director sees the rail and the **Mark official** button, and nothing that edits the Series.

See [`docs/policies/README.md`](../policies/README.md).

## The season rail

Go to a Series' page (`/series/{id}`). The **Season progress** section lists every step in season order: the Qualifying tournaments, the point list, the Survivor Rounds and the Placement Round. A bar at the top has one segment per step. A line under it counts the steps done.

![Season progress for a complete Series](images/series-advancement/rail.png)

Each tournament shows a status:

| Status | What it means |
| --- | --- |
| Pending | The step has not computed. |
| Computed | The tournament has a result. It can still change. |
| Official | Staff reviewed the result and marked it official. It changes only when staff run a confirmed Recompute. Visitors see its names. |

A tournament never becomes Official on its own. Someone reviews a Computed tournament, a Placement tournament included, and marks it official (see [Mark a tournament official](#mark-a-tournament-official)). An earlier tournament must be official first. A Survivor or Placement tournament also needs the point list to be official first.

### Indicators

A tournament can also show these labels.

![A Stale tournament and a tournament that needs a squad](images/series-advancement/indicators.png)

| Label | What it means |
| --- | --- |
| Needs squad | A Survivor tournament cannot find its squad. Use **Pick squad**. |
| Stale | An earlier tournament changed after this tournament was official. This tournament's result has not changed. Use **Recompute from here** to refresh it. |
| Tournament cancelled: remove it from the Series | The tournament was cancelled. See [Remove a cancelled tournament](#remove-a-cancelled-tournament). |

On a phone, the rail stacks into one column.

![The season rail on a phone](images/series-advancement/rail-phone.png)

## Read a tournament's result

Click the arrow at the right of a tournament to open its result. A Pending tournament says why it has no result.

### Qualifying

![An open Qualifying tournament](images/series-advancement/qualifying-output.png)

- The top line gives the number of slots and how many are vacant.
- **Field entries** lists each bowler, their place, and where the entry came from: **Qualifier** or **Added by admin**.
- **Admin overrides** lists each override with its reason, the date and whether it still applies. An override reads **No longer applies** when it no longer has an effect on the field.

The field can be larger than the number of slots. Ties at the cut all advance, and an added bowler adds one more.

### Survivor Round

A summary line says how many bowlers advance and how many bowled. The table lists each bowler's block total and whether they advanced. **No full block** means the bowler did not bowl a full block.

### Placement Round

A summary line says how many bowlers are ranked. The table lists each position, its prize amount and whether the bowler bowled. If the Series has a Finale, a **Finalist** column shows who is in. Finalist positions are provisional until the Finale is recorded, and finalists show **In the Finale** in place of an amount. The card opens on its own while the round waits for review, and after the result is decided. Once the round is official, the card shows the standings and what was paid instead.

## Mark a tournament official

Review a tournament's result first, then mark it official. Visitors see who advanced from a tournament only after you do.

1. Open the tournament with the arrow and check the field. If it is wrong, fix it first (see [Change the Qualifying field](#change-the-qualifying-field-admin-and-webmaster)).
2. Click **Mark official** on the tournament.
![A Computed tournament with the Mark official button](images/series-advancement/mark-official-button.png)

3. Read the confirmation and click **Mark official**. A message says "The 2nd tournament is official."

![The Mark official confirmation](images/series-advancement/mark-official-confirm.png)

The button shows only on a tournament that is ready:

- The tournament is Computed and not Stale.
- Every earlier tournament is Official. Mark them in order.
- For a Survivor or Placement tournament, the point list is official.

The point list has its own **Mark official** button. It shows when the list is Computed and not Stale, and every Qualifying tournament is Official.

Marking a tournament official does nothing if it is already official.

Marking the **Placement Round** official also saves payouts. Its confirmation lists them. See [Series payouts and the Finale](series-payouts.md).

If someone finds a mistake after that, an Admin, Webmaster or Manager runs **Recompute from here** on the tournament and confirms. The tournament goes back to Computed and visitors stop seeing its names until it is marked official again.

## What visitors see

A visitor sees the prize fund, once staff have saved amounts ([`series-payouts.md`](series-payouts.md)), and every tournament of the Series on its page, grouped by kind. The public page calls a tournament by its place in the season: **1st tournament**, **2nd tournament**, and so on. Each tournament is a card that opens and closes. An Official tournament starts open, with its results. A tournament that is not yet official has no results and no expander.

- **Qualifying.** Each bowler with their place. A bowler who already advanced from an earlier tournament keeps their place, dimmed, with **Advanced in 1st tournament** (or the matching tournament).
- **Bowler of the Year point list.** Its own section after the Qualifying tournaments, shown once the list is official. It gives the points date and each bowler's points, highest first, then by last name and first name. A hand-picked bowler reads like any other.
- **Survivor Round.** The full standings by block total, in a scrollable box. A column says who advanced, and a dashed line marks the cut.
- **Placement Round.** Every position, in a scrollable box, with the bowler's tournament place and whether they bowled. When the Series has a Finale, a column marks the finalists and a dashed line marks the cut. Until the Finale is official, finalists show **In the Finale**, with no position, tournament place or amount.

Once the Placement Round is official, a **Standings** section with amounts sits above the tournaments, and the tournament cards start closed. When the result is decided it reads **Final standings** and names the Series Champion.

The results have no status labels, no override reasons and no buttons.

## Recompute from a tournament

Use **Recompute from here** to rebuild a tournament and every tournament after it. Use it after you fix a tournament's data, or to catch up a tournament that completed before this feature went live.

1. Click **Recompute from here** on the tournament.
2. If nothing Official is in range, the Recompute runs at once. A message says "Recomputed from the Nth tournament."
3. If the point list or a tournament in range is Official, a confirmation lists them and says they reset to Computed. Click **Recompute** to go on or **Cancel** to stop.

![Confirmation before a Recompute resets Official tournaments](images/series-advancement/recompute-confirm.png)

A Recompute from a Qualifying tournament includes the point list. The point list also has its own **Recompute from here**.

Overrides stay through every Recompute. A Recompute that reaches an official Placement Round also clears its payouts and Finale results; the confirmation lists them. See [Series payouts and the Finale](series-payouts.md#recompute).

## Pick a squad for a Survivor tournament

A Survivor tournament needs one squad. The website matches the squad by the date and start time the Series expects. When no squad matches, the tournament shows **Needs squad** and waits.

1. Click **Pick squad** on the Survivor tournament.
2. Choose a squad. The list shows each squad's time and whether it has scores.
3. Click **Use this squad**. A message says "Squad saved."

![The Pick squad dialog](images/series-advancement/pick-squad.png)

The tournament computes once the squad has scores. You can also pick a squad on an Official Survivor tournament. That can mark the tournament Stale. It does not change the result.

## Change the point list (Admin and Webmaster)

These work while the list is Computed. An Official list rejects them: run a confirmed Recompute first. The website also rejects a change when it cannot recalculate the list, for example when the points tournament is no longer valid or the points for open spots are not ready. Each change needs a reason of up to 500 characters, shows in the list's **Admin overrides** table, and lasts until someone removes it.

![The point list with Add bowler and Clear](images/series-advancement/point-list-controls.png)

### Add a bowler to the point list

1. Open the point list and click **Add bowler**.
2. Type at least three letters of the name and pick the bowler. Bowlers already in the field are not listed. Bowlers who have died are not listed.
3. Type their Bowler of the Year points and a reason.
4. Click **Add bowler**.

![The Add bowler dialog for the point list](images/series-advancement/point-list-add.png)

An added bowler fills a vacancy, so the website adds only enough others to fill what is left. You can add more than there are vacancies. If you change the search after picking a bowler, pick again.

### Clear a bowler from the point list

1. Click **Clear** on the bowler's row.
2. Type a reason.
3. Click **Clear slot**.

![The Clear dialog for the point list](images/series-advancement/point-list-clear.png)

The bowler is barred from the list, and the next bowler in points takes the spot.

### Remove a point list override

1. In the list's **Admin overrides** table, click **Remove override**.
2. Confirm. This undoes the add or the clear.

## Change the Qualifying field (Admin and Webmaster)

Overrides apply to Qualifying tournaments only. They work while the tournament is Computed. An Official tournament rejects them: run a confirmed Recompute first.

Every override needs a reason. The reason can be up to 500 characters, and other admins can read it. An override lasts through every Recompute until someone removes it.

![A Qualifying tournament with an added bowler, a cleared slot and the override controls](images/series-advancement/admin-overrides.png)

### Add a bowler

Use this to put a bowler in the field who did not qualify by place.

1. Open the tournament and click **Add bowler**.
2. Pick a bowler. The list holds bowlers with a result in this tournament, whatever their place or membership. Bowlers already in the field are not listed. Bowlers who have died are not listed.
3. Type a reason.
4. Click **Add bowler**.

![The Add bowler dialog](images/series-advancement/add-bowler.png)

The field can now be larger than the number of slots. An added bowler does not fill a vacant slot.

### Clear a slot

Use this to take a bowler out of a slot. The slot goes vacant and the Bowler of the Year point list refills it. That bowler cannot return through the Bowler of the Year point list.

1. Open the tournament and click **Clear slot** on the bowler's row. Only bowlers who qualified by place have this link.
2. Type a reason and confirm.

### Remove an override

1. Open the tournament and click **Remove override** on the override's row.
2. Confirm in "Remove this override?".

Removing an Add takes the bowler out of the field. Removing a Clear gives the bowler the slot back, and the Bowler of the Year point list no longer refills it.

### What a Manager sees

A Manager sees the same results and the same override list. The **Add bowler**, **Clear slot** and **Remove override** controls do not appear.

![A Manager's view of a Qualifying tournament](images/series-advancement/manager-view.png)

## Remove a cancelled tournament

A Series locks once any tournament leaves Pending. A locked Series normally keeps its tournaments. One exception: you can remove a Pending tournament that was cancelled.

1. On the Series page, find the tournament that says **Tournament cancelled: remove it from the Series**. Follow the link to the Edit Series page, or click **Edit**.
2. On the Edit Series page, click the remove button on that tournament's row. Only that row has one.
3. Click **Save changes**.
4. Back on the Series page, click **Recompute from here** on the tournament before the removed one. The target field shrinks.

![The Edit Series page for a locked Series, with the cancelled tournament removable](images/series-advancement/cancelled-stage-edit.png)

If the page cannot check for cancelled tournaments, it shows a warning and removes nothing. Reload the page to try again.

## What happens when two people change a Series

If someone else changed the Series after you opened the page, your change does not save. You see a "Series Changed" message. The page reloads with the latest data. Check it and try again.

## Who can do what

| Action | Admin | Webmaster | Manager | Tournament Director |
| --- | --- | --- | --- | --- |
| See tournament status and results | Yes | Yes | Yes | Yes |
| Mark a tournament official | Yes | Yes | Yes | Yes |
| Replace a finalist, enter the finishing order | Yes | Yes | Yes | Yes |
| Set the prize fund, change and edit payouts | Yes | Yes | Yes | No |
| Pick squad | Yes | Yes | Yes | No |
| Recompute from a tournament | Yes | Yes | Yes | No |
| Remove a cancelled tournament (Edit Series) | Yes | Yes | Yes | No |
| Add bowler, Clear slot, Remove override (tournaments and point list) | Yes | Yes | No | No |

## If something looks wrong

| What you see | What to do |
| --- | --- |
| A Survivor tournament says **Needs squad** | Click **Pick squad** and choose the squad the round used. |
| "Match play results for the Placement tournament could not be read" | Nothing was saved. See [How the Placement Round ranks bowlers](#how-the-placement-round-ranks-bowlers). |
| A tournament says **Stale** | An earlier tournament changed. Click **Recompute from here** on that tournament. |
| The point list is Pending | A Qualifying tournament has not computed, or the points tournament, or an earlier stats-eligible one, is not finished with results. |
| The point list says why its tournament is not valid | Pick another with **Points as of** on the Edit Series page. |
| A tournament is Pending after it completed | The tournament waits for the tournament before it, for results, or for a squad. Check the tournament before it first. |
| A tournament completed before this feature went live | It was not picked up. Click **Recompute from here** on the first tournament. |
| "Tournament status could not load" | Click **Retry**. |
| "The tournament status could not refresh" | Reload the page. |
| A tournament shows **Tournament cancelled: remove it from the Series** | See [Remove a cancelled tournament](#remove-a-cancelled-tournament). |
| "Couldn't save the change: This bowler cannot be chosen." when you add a bowler to a tournament | This bowler can no longer be picked, for example because they have died. Pick another bowler. |
| "This bowler cannot be chosen." when you add a bowler to the point list | The same: pick another bowler. |
| You cannot add an override to a tournament | The tournament may be Official, or not a Qualifying tournament. Run a confirmed Recompute to reset an Official tournament. |
| No Season progress section | You hold none of `Series.EditSeries`, `Series.MakeStageOfficial` or `Series.ManageFinale`. |
| A tournament has no **Mark official** button | The tournament may be Pending, Stale or Official, an earlier tournament may not be official yet, or a Survivor or Placement tournament may be waiting for the point list to be official. You may also lack `Series.MakeStageOfficial`. |
| Visitors do not see a tournament's names | The tournament is not official yet. Review it and click **Mark official**. |
| You found a mistake in an Official tournament | Run a confirmed **Recompute from here**, fix the field, then mark the tournament official again. |

## Related

- [`series-payouts.md`](series-payouts.md): the prize fund, the Finale and payouts.
- [`edit-series.md`](edit-series.md): change a Series' name, logo, tournaments and Finale.
- [`create-series.md`](create-series.md): set up a Series.
- [`docs/policies/README.md`](../policies/README.md): the `Series.EditSeries` and `Series.ManageAdvancement` policies.
