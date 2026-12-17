# Name and SSN checks (TIN matching)

A bowler's tax record shows whether the IRS agrees that the name and SSN belong together. TaxBandits sends the check.

## Prerequisites

| Permission | Who holds it | What it allows |
| --- | --- | --- |
| `Tax.ViewReadiness` | Admin, Webmaster, Manager | See statuses and records. |
| `Tax.VerifyTin` | Admin, Webmaster, Manager | Check, mark as verified, change a name, return a bowler to the Software. |

Marking as verified needs a two-factor code from the last 15 minutes. So do changing the legal name of a verified bowler and returning a verified bowler to the Software. Turn on [two-factor sign-in](two-factor-sign-in.md) first.

| `Bowlers.ViewAddresses` | Admin, Webmaster, Manager, Tournament Director | See an unverified address on a record. |
| `Bowlers.VerifyAddresses` | Admin, Webmaster, Manager, Tournament Director | Verify it there. |

No screen shows any part of an SSN.

## Open a record

1. Open **Earnings**.
2. Click a bowler's name. For someone not on the list, use **Find a bowler by name**.

![A tax record with a failed check](images/tin-matching/record.png)

## Verify the address

A record shows an **Address** box when the bowler's address is not verified.

1. Check the fields and click **Look up**.
2. Pick the right match, or **Keep what I typed**.
3. Click **Save**.

It works as on [Addresses](verify-bowler-address.md).

## Statuses

| Status | What it means | What you can do |
| --- | --- | --- |
| No SSN | None is on file. | Add it in the Software. |
| Unverified | Not checked yet. | Check with the IRS, change name. |
| Pending | Waiting for an answer. | Wait. |
| Failed | The name and SSN did not match. | Check again, mark as verified, change name, fetch from the Software. |
| Verified | The IRS matched them. | Change name, use the Software's record. |
| Manually verified | Staff checked them. | Change name, use the Software's record. |

A bowler whose name comes from the website, and who is not Pending, can also go back to the Software's record.

## Check one bowler

1. Open the bowler's record.
2. Click **Check with the IRS** or **Check again**.

Each check uses one try. Results can take hours.

## Check all

1. Open **Earnings** and pick the year.
2. Above the earnings list, click **Check {n} bowlers**.
3. Confirm.

![The box that confirms how many bowlers will be sent](images/tin-matching/check-all.png)

Only **Unverified** bowlers at or over the year's threshold with an SSN are sent. Bowlers who are waiting, verified, failed or out of tries are skipped: check a failed bowler from their record. If TaxBandits runs out of credit, the run stops and an alert goes to Discord. Only one run goes at a time: a second one, for another year, starts after the first ends. A bowler whose SSN cannot be read is skipped.

## Tries

An SSN gets three tries. A check that matches does not use one. After the third failed check, wait four days for one more. Fixing the name gives no new tries; a new SSN does.

## When a check fails

Common causes:

- The name differs from the Social Security card (nickname, maiden or married name, hyphen or second last name).
- The SSN was typed wrong in the Software.
- The name changed recently and Social Security does not have it yet.

Fix the cause and check again.

## Mark as verified

Use this when you have checked the name and SSN yourself, for example against a signed W-9.

1. Open the bowler's record.
2. Click **Mark as verified**.
3. Give a reason.

![The reason box](images/tin-matching/mark-as-verified.png)

4. Click **Mark as verified**.
5. If asked, type the code from your authenticator app.

![The two-factor code box](images/tin-matching/two-factor-code.png)

Nothing is sent. The Software can no longer overwrite the name and SSN.

## Change a name

Use this before a check when the Software holds a short name. For example, "Joe Smith" becomes first name Joseph, middle name M, last name Smith, suffix III and nickname Joe.

1. Open the bowler's record.
2. Click **Change name**.
3. Type the name on the Social Security card, the name the bowler goes by under **Nickname**, and a reason.
4. Click **Change name**. For a verified bowler, a new legal name asks for the code from your authenticator app.

A new legal name is kept at once: the Software no longer changes it, and it needs a new check. SSN fixes made in the Software still come over until the bowler is verified.

A nickname is not part of the legal name. Changing only the nickname keeps the status, and you can change it after verification. A nickname typed in quotes in the Software replaces the website's.

## Go back to the Software

- **Use the Software's record** replaces the website's name and SSN with the Software's. The bowler goes back to Unverified.
- **Fetch from Software again** brings over a fix you made in the Software.

Used tries still count.

## Differences from the Software

Once the website owns a name and SSN, a different value in the Software is not copied.

1. Open **Earnings**.
2. Click the **Differs from the Software** tab. It lists those bowlers and fields, for all years.
3. Fix the value in the Software, or return the bowler to it.

![Two bowlers whose values differ from the Software](images/tin-matching/differences.png)

## Messages

When a second check of a **Failed** bowler does not happen, for any reason below, the bowler stays **Failed**.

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

- [Earnings](1099-earnings.md)
- [`docs/policies/README.md`](../policies/README.md)
