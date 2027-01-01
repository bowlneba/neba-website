# Earnings

Earnings lists what each bowler won in a tax year, so you can see who needs a 1099 form. It also checks whether the year's data is ready to file, and shows whether each bowler's name and SSN are verified.

## Prerequisites

You need the `Tax.ViewReadiness` permission. Admin, Webmaster and Manager hold it. See [`docs/policies/README.md`](../policies/README.md).

## Steps

1. Open **Management**, then **Tax Reporting**, then **Earnings**. The page opens on the current tax year.

   ![The earnings list for a tax year](images/1099-earnings/list.png)

2. Use **Tax year** to pick another year. The list shows bowlers by total earnings, highest first. A red line marks the filing threshold: bowlers above it are at or over it.
3. Use **Show** to narrow the list, and the page links at the bottom to move through it. Use **TIN status** to show one status. **Find a bowler by name** opens anyone's [tax record](tin-matching.md).
4. Click the arrow beside a bowler's name to see where the money came from, tournament by tournament. Click again to close it. You can leave several open. Click the name to open the bowler's [tax record](tin-matching.md).

   ![A bowler's earnings sources open](images/1099-earnings/sources.png)

5. The **TIN** column shows the status of the name and SSN, or **No SSN**. The page never shows the number or any part of it.
6. The bar above the list says how many bowlers over the threshold are not checked yet. See [check all](tin-matching.md#check-all). The **Differs from the Software** tab lists bowlers whose Software values differ.

## 18 or under

A bowler who is 18 or under on December 31 of the year is tagged **18 or under** beside their name, since some of their money may be scholarship. Check whether their prize money was [scholarship money](#scholarship-smart-money). A bowler with no birth date on file is not tagged.

## Scholarship (SMART) money

Prize money that went to a youth bowler's SMART scholarship is not earnings. Mark it, and it no longer counts toward the year's total or the filing threshold.

1. Click the arrow beside the bowler's name.
2. Tick **Scholarship (SMART)** beside each tournament prize that went to scholarship. Untick one to count it again.
3. Click **Save**. Every tick is saved together and the total updates, which can move the bowler down the list. **Undo changes** puts the boxes back.

   ![A scholarship tick waiting to be saved](images/1099-earnings/scholarship.png)

If you leave the page before saving, it asks first.

When results come from the Software, a prize for a bowler under 18 on the tournament's end date is ticked for you. You can untick it, and a later sync leaves your choice alone. Results that were already on the website are not ticked; mark those yourself.

Side prizes entered on the [Prize List](prize-list.md), such as a high side cut, also show under the tournament and count in the total. Their SMART mark is set on the Prize List page, not here.

Money from a [side prize fund](side-prize-funds.md) shows under **Side prize funds** and counts in the total. Its SMART mark is set on the fund's winners page.

The box shows only for a bowler who was under 18 on January 1 of the tax year, and only to staff with `Tax.File`. If it is missing for a youth bowler, check that their birth date is on file. Series payouts cannot be marked.

A bowler whose money is all scholarship stays on the list with a $0.00 total, so you can undo the mark. If you already prepared or sent a return for them, check it on [File 1099 returns](1099-filing.md).

## Readiness

The button beside **Tax year** says whether the year is ready to file. Click it to see each check.

![The readiness checks](images/1099-earnings/readiness.png)

- **Not ready** means at least one check blocks filing. Fix what it names, then reload.
- A **warning** does not block filing. It tells you something to look at. One warning lists bowlers who need a 1099 and are not verified.
- **Ready** means no check found a problem.

Readiness never hides or changes the earnings list. You can read the list while the year is not ready.

Some results cannot be recorded on the website, for example a row with no matching bowler or a duplicate row. The panel names each, with its row count and amount, so the earnings list may leave that money out until you fix it.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No **Tax Reporting** in the menu | You lack `Tax.ViewReadiness`. Email website@bowlneba.com. |
| "There is no tax year …" | The address names a year before 2000 or after 2100. Click **Go to the current year**. |
| "Could not load readiness." | The checks did not load. Click **Try again**. |
| **Reload figures** | The totals did not load. Click it. |
| **Reload years** | The year picker did not load. Click it. |
| The list shows an error | Click **Try again**. If it stays, email website@bowlneba.com. |

## Related

- [File 1099 returns](1099-filing.md)
- [Prize list](prize-list.md)
- [Side prize funds](side-prize-funds.md)
- [Name and SSN checks (TIN matching)](tin-matching.md)
- [Management Portal](management-portal.md)
- [`docs/policies/README.md`](../policies/README.md): the permissions that open each part.
