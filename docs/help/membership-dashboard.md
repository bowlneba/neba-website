# Membership

Membership shows how many members NEBA has in a year, how that compares with the year before, where members live, who has not renewed and how many are new. You cannot change anything on it.

## Prerequisites

You need the `Memberships.View` permission. Admin, Webmaster and Manager hold it. See [`docs/policies/README.md`](../policies/README.md).

## How a membership year works

A membership year is the calendar year a yearly membership ends in. A yearly membership bought on or after 1 November runs through the end of the next year, so it counts for the next year. Temporary memberships (such as Guest or Non-Member) are never counted.

![The Membership page](images/membership-dashboard/dashboard.png)

## Steps

1. Open **Management**, then **Bowlers**, then **Membership**. The page opens on the current year.
2. Use **Membership year** to pick another year. Next year appears from 1 November.
3. Read the **total** and the words beside it. The total counts members by today (by 31 December for a past year). It is compared with the year before **on the same date**, not with that year's final count.
4. Read the graph. The solid line is the year you picked and the dashed line is the year before, from November through December. Open **Show as table** for the numbers. **Not yet** is a month that has not started. **No data** means there are no memberships to count.
5. Read **Where members live**: the six New England states, **Other** (any other address) and **Unknown** (no address). The rows add up to the total.

## Not renewed yet

These are the members of the year before who hold no yearly membership for the year you picked, and who bowled 3 or more tournaments in the year before. Every tournament counts, not only the ones that count for statistics. Bowlers who have died are left out.

The page shows the five with the most tournaments. Click **All N not renewed** for the full list, 25 to a page.

![The full not renewed list](images/membership-dashboard/not-renewed.png)

## First season

The bowlers who hold a **New Member** membership for the year, and how many of them have bowled 2 or more tournaments in it.

## How fresh the tournament counts are

Both panels use tournament statistics from the Software, so they are as fresh as its last statistics update. A year with no statistics says so.

## Membership type checkboxes

Untick a type to leave it out of the total, the graph and the states. The checkboxes do not change **Not renewed yet** or **First season**. A bowler with two types in a year counts once, from the earliest start among the types you left ticked. The year and the ticked types are in the page's address, so you can bookmark a view.

Bowlers who have died still count.
