# Name and SSN checks (TIN matching)

A bowler's tax record shows whether the IRS agrees that the name and SSN belong together. TaxBandits sends the check.

## Prerequisites

| Permission | Who holds it | What it allows |
| --- | --- | --- |
| `Tax.ViewReadiness` | Admin, Webmaster, Manager | See statuses and records. |
| `Tax.VerifyTin` | Admin, Webmaster, Manager | Check, mark as verified, change a legal name, return a bowler to the Software. |

Marking as verified, changing a legal name and returning to the Software also need a two-factor code from the last 15 minutes. Turn on [two-factor sign-in](two-factor-sign-in.md) first.

No screen shows any part of an SSN.

## Open a record

Open **1099 Earnings** and click a bowler's name. For someone not on the list, use **Find a bowler by name**.

## Statuses

| Status | What it means | What you can do |
| --- | --- | --- |
| No SSN | None is on file. | Add it in the Software. |
| Unverified | Not checked yet. | Check with the IRS. |
| Pending | Waiting for an answer. | Wait. |
| Failed | The name and SSN did not match. | Check again, mark as verified, fetch from the Software. |
| Verified | The IRS matched them. | Change legal name, use the Software's record. |
| Manually verified | Staff checked them. | Change legal name, use the Software's record. |

A bowler whose name comes from the website, and who is not Pending, can also have the legal name changed or go back to the Software's record.

## Check one bowler

Click **Check with the IRS** or **Check again**. Each check uses one try. Results can take hours. An open record updates by itself.

## Check all

Above the earnings list, click **Check {n} bowlers**, then confirm. Only **Unverified** bowlers at or over the year's threshold with an SSN are sent. Bowlers who are waiting, verified, failed or out of tries are skipped: check a failed bowler from their record. If TaxBandits runs out of credit, the run stops and an alert goes to Discord.

## Tries

An SSN gets three tries. A check that matches does not use one. After the third failed check, wait four days for one more. Fixing the name gives no new tries; a new SSN does.

## When a check fails

Common causes:

- The name differs from the Social Security card (nickname, maiden or married name, hyphen or second last name).
- The SSN was typed wrong in the Software.
- The name changed recently and Social Security does not have it yet.

Fix the cause and check again. If you have checked the name and SSN yourself, for example against a signed W-9, click **Mark as verified** and give a reason. Nothing is sent. The Software can no longer overwrite them.

## Change a legal name

Click **Change legal name**, type the name on the Social Security card and a reason. The new name needs a new check. A nickname is not part of the legal name.

## Go back to the Software

- **Use the Software's record** replaces the website's name and SSN with the Software's. The bowler goes back to Unverified.
- **Fetch from Software again** brings over a fix you made in the Software.

Used tries still count.

## Differences from the Software

Once the website owns a name and SSN, a different value in the Software is not copied. The **Differs from the Software** tab lists those bowlers and fields, for all years. Fix the value in the Software, or return the bowler to it.

## Messages

| What you see | What to do |
| --- | --- |
| Refused for lack of credit | Add credit in TaxBandits, then check again. |
| TaxBandits was limiting requests, could not be reached, or refused the request | Try again shortly. No try was used. |
| TaxBandits cannot take this name | Mark as verified. |
| Canceled, or never received | Check again. No try was used. |
| No answer after 24 hours, or an unknown answer | Email website@bowlneba.com. |
| "The record changed since it was opened" | Read the record, then save again. |
| "It may or may not have gone through" | Reload the page and look before you try again. |

## Related

- [1099 Earnings](1099-earnings.md)
- [`docs/policies/README.md`](../policies/README.md)
