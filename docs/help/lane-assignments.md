# See a Squad's Lane Assignments

Shows staff who is on each pair of lanes in a squad, who has not paid, and who has no lane yet, on the Tournament Portal's **Lane Assignments** page. The page is for reading only: lanes are still assigned in the management software.

## Prerequisites

You need the View Registrations permission (`Registrations.View`) — see the `Permission:Registrations.View` row in [`docs/policies/README.md`](../policies/README.md). Admins, webmasters, managers and tournament directors hold it. Without it, the portal's sidebar has no "Lane Assignments" link. If you were just given it, sign out and in again.

Bowlers do not use this page. They have their own, public list: see [Find your lane](find-your-lane.md).

## Steps

1. Go to the tournament's detail page (`/tournaments/{id}`) and click **Open in Tournament Portal**.
2. In the sidebar, under **Competition**, click **Lane Assignments**.
3. The page opens on the squad that matters now: the last squad to start, until an hour before the next one. Before the first squad, it is the first one. To see another, choose it at the top (on a phone, from the **Squad** list). The address holds the squad, so you can reload or share it.

   ![A squad's counts, the bowlers with no lane yet and the lane pairs](images/lane-assignments/board.png)

## Read a lane pair

Each box is a pair of lanes, such as **5-6**. Its bowlers are listed by their letter.

| What you see | What it means |
| --- | --- |
| A filled bar next to the pair | A bowler who has paid. |
| An outlined bar | A bowler who has reserved and not paid. |
| An empty, faded bar | A place with no bowler. The page does not know whether the lanes are in play. |
| "3 of 5" | Three bowlers on a pair that holds five. |
| "3 bowlers" | The most the pair holds is not known. |
| "6 of 5, over the limit" | More bowlers than the pair holds. Fix it in the management software. |
| **Reserved** | Has not paid. |
| **Re-entry** | Paid for this squad and also for an earlier squad of this tournament. |
| **Membership** | Bought a membership with this entry. |
| The Hall of Fame logo | A member of the Hall of Fame. |
| **Moved** | Changed lanes or letter a few seconds ago. |
| A colored row with a side cut's name | The bowler is in that side cut on the day the squad bowls. |
| **Side cut unknown** | The side cut cannot be worked out, because the bowler's birth date or gender is missing. Fix it in the management software. |

The most a pair holds comes from the management software's rule: 10 for teams of five and 6 for trios. For singles and doubles it depends on the bowling center: with 32 lanes or more, 5 for singles and 4 for doubles; with fewer, 6. When the tournament has no bowling center, or the center has no lanes entered, the page lists only the pairs that have bowlers, and singles and doubles boxes say "3 bowlers" in place of "3 of 5".

**No lane yet** lists everyone registered for the squad who has no lane. It shows only when there is someone to list.

## The counts

| Count | What it counts |
| --- | --- |
| **Paid** | Bowlers in this squad who have paid. |
| **Reserved** | Bowlers in this squad who have not paid. |
| **Re-entries** | Bowlers who have paid for this squad and also paid for an earlier squad of this tournament. An earlier reservation that nobody paid does not count. |
| **Memberships** | Entries that came with a membership. |
| **Pairs in use** | Pairs with at least one bowler, out of all the center's pairs ("3 of 5"). A pair outside the center's lanes that has a bowler adds to both numbers. Without the center's lanes, only the first number shows. |
| Each side cut, such as **Women** | Paid bowlers in that side cut. |
| **Combined** | Paid bowlers in side cuts that share one pool, with each side cut's own number under it. |
| **Side cut unknown** | Paid bowlers whose side cut cannot be worked out. It shows only when there is someone to count. |
| **Paid Hall of Famers** | Hall of Famers in this squad who have paid. A Hall of Famer who has only reserved is marked on the list but not counted. |

The side cut counts and colors show only when the tournament has side cuts. They are set on the [Side Cuts page](side-cuts.md), and you do not need that page's permission to see them here. A change there shows the next time you load this page.

## Find a bowler

Type part of a name in **Find a bowler**. Capitals do not matter, and you can type the words in any order: "smi jo" finds John Smith. The search looks at the name shown. A bowler with a nickname shows by it in place of their first name, so search by nickname or last name. The page says how many bowlers match, marks each one, and gives a button for each of the first eight. Click a button to jump to that bowler's pair, or to **No lane yet**, which then gets a thick outline.

![A search that matches two bowlers](images/lane-assignments/search.png)

## Changes show by themselves

While the tournament is scheduled, changes made in the management software show on the page with no reload. The line under the squads says what changed, such as "Updated: lanes 5-6 and 9-10", and **Moved** marks the bowler for a few seconds. A squad that is added or removed, and the end of the tournament, show too.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No "Lane Assignments" link | You don't hold `Registrations.View`. If you were just given it, sign out and in again. |
| "No Access" | Your permission was removed. The list is taken off the screen. Ask an admin. |
| The site signs you out | Your sign-in ended. Sign in again. |
| "Unable to Load" | The server could not be reached. Click **Try again**. |
| "This tournament has no squads yet." | No squad has been entered for the tournament. The page opens the first one when it is entered. |
| "That squad is not in this tournament." | The address is wrong or the squad was removed. Click **Go to the current squad**. |
| "Nobody is registered for this squad yet." | No registrations have reached the website for this squad. |
| "Reconnecting…" | The page lost its connection and is trying again. It says when it last updated. |
| "Live updates are off. Reload the page to see changes." | Reload the page. |
| "This tournament has ended." | The tournament is completed, truncated or cancelled. The list no longer updates by itself. |

## Related

- [Find your lane](find-your-lane.md) — the public list bowlers see.
- [Set a tournament's side cuts](side-cuts.md) — which side cuts the tournament has.
- [`docs/policies/README.md`](../policies/README.md) — the policy this page requires.
