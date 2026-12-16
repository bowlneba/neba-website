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
- [Name and SSN checks (TIN matching)](tin-matching.md)
- [Management Portal](management-portal.md)
- [`docs/policies/README.md`](../policies/README.md): the permissions that open each part.
