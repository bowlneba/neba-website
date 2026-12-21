# 1099 Filing

1099 Filing sends each bowler's 1099 forms for a tax year to the IRS through TaxBandits, gets a copy to the bowler, and shows what happened to each one. You do this once a year, in January, for the year just ended.

A **1099-MISC** is the tax form that reports prize money. A **1099-NEC** reports pay for work; it has [its own section](#1099-nec) and an earlier deadline. Everything else on this page is about the 1099-MISC unless it says otherwise. **TaxBandits** is the service that sends the forms to the IRS. You work on this page; you do not need to type anything into TaxBandits.

## The short version

1. In December, make sure you can sign in and that names, SSNs and addresses are in order.
2. From January 1, **Prepare** the returns. Nothing is sent yet.
3. Check them, then **File** them. This cannot be undone.
4. Watch the results until every return says **Accepted** and every bowler has a copy.

Aim to file by **January 20**. That leaves time to fix a rejected return before the January 31 deadline.

## Deadlines

All dates are in the year after the tax year. For 2026 returns, they are in 2027.

| Date | What happens |
| --- | --- |
| January 1 | You can prepare returns. |
| January 25 | The website orders a mailed copy for each sent return whose bowler has not agreed to get it online. |
| January 31, 10:00 AM EST | Send to TaxBandits by this time, so copies can be mailed. |
| March 31 | IRS filing deadline. |

## Before January

Do these in December. Each one takes longer than you expect if it waits.

1. **Sign in.** Turn on [two-factor sign-in](two-factor-sign-in.md) and check that your codes work.
2. **Check your access.** Under **Management**, **Tax Reporting**, you should see **1099 Filing**.
3. **Check TaxBandits.** Sign in to TaxBandits and check there is enough credit for one return for each bowler, plus mailed copies.
4. **Verify names and SSNs.** Open [Earnings](1099-earnings.md), pick the year and [check the bowlers](tin-matching.md). Results can take hours, and an SSN gets only a few tries.
5. **Verify addresses.** [Verify bowler addresses](verify-bowler-address.md) for bowlers at or over the threshold.
6. **Look at 1099 Filing.** Before January the **Prepare** button is off, but the page already lists who cannot be prepared and why.

## Who can do what

| Permission | Who holds it | What it allows |
| --- | --- | --- |
| `Tax.ViewReadiness` | Admin, Webmaster, Manager | See who needs a return, problems, deadlines and statuses. |
| `Tax.File` | Admin, Webmaster, Manager | Prepare, file, discard, mail a copy and mark a return corrected. |

Prepare, File, discard, **Mail a copy** and **Marked corrected** need a two-factor code from the last 15 minutes. The page asks for one only if your last code is older.

## Find your way around

Open **Management**, then **Tax Reporting**, then **1099 Filing**. From January to April the page opens on the year just ended. Use **Tax year** to pick another.

The top of the page shows the deadlines. Below them are three numbered stages, each with its counts:

1. **Prepare**: bowlers who still need a return.
2. **Check and file**: returns made but not sent.
3. **Follow up**: returns sent.

Click a stage to see it. With the keyboard, Tab to the stages and use the arrow keys. You can leave the page at any time; work already started carries on.

## Stage 1: Prepare

![The Prepare stage with bowlers ready to prepare](images/1099-filing/prepare.png)

Preparing makes a **draft** of each return in TaxBandits. Nothing goes to the IRS or to the bowler.

1. Look at **Cannot be prepared yet** and fix what you can (see the table below). **Tax record** and **Fix address** open in a new tab. Reload the page after a fix.
2. Some rows under **Ready to prepare** ask for a reason, because the address is not verified. Click **Verify it first?** or the bowler's name to verify it, or type why the address is right. The reason is kept with the return.
3. Click **Prepare {n} returns**. Enter your two-factor code if asked.
4. Wait for the progress bar. If some bowlers have errors, they stay in Prepare, marked with what TaxBandits refused. For an address problem, such as a ZIP code that does not match the state, click **Fix address**, correct it, then prepare again.

You do not have to fix every blocked bowler first. Prepare and file the others, then come back for the rest.

| What is wrong | How to fix it |
| --- | --- |
| No SSN on file | Get the SSN from the bowler. It is entered in the Software. |
| SSN is not verified | Open the tax record and [check it](tin-matching.md). |
| SSN is shared with another bowler | Two records hold the same SSN: often one person entered twice. Fix the wrong record. |
| No mailing address | Get the address from the bowler and add it. |
| The street or city is too long | Shorten it on the bowler's address, for example "Street" to "St". |
| A first or last name is over 20 characters | Email website@bowlneba.com. |
| The name has characters TaxBandits does not take | Correct the name on the tax record. |

**Left out** lists bowlers over the threshold who get no return from this page: those who have died or live outside the US. Ask the accountant what to do for them.

If the list of bowlers is missing someone you expected, check their total on [Earnings](1099-earnings.md).

## Stage 2: Check and file

![The Check and file stage with drafts](images/1099-filing/drafts.png)

1. Check each name and amount. The total here should match what you expect to report.
2. If a draft says **Out of date**, its earnings, name, email, address or SSN changed after you prepared it. Click **Discard** on that row, go to Prepare and prepare it again.
3. Click **File {n} returns**.
4. Type the number of returns, then confirm.

![The box that asks you to type the number of returns](images/1099-filing/confirm.png)

**Filing cannot be undone.** Every return in the list is sent. **File** stays off while any draft is out of date.

**Discard** removes a draft from TaxBandits. It has no effect on the bowler, who goes back to Prepare. **Discard all drafts** does the same for every draft.

## Stage 3: Follow up

![The Follow up stage with sent returns](images/1099-filing/follow-up.png)

The website asks TaxBandits for news and updates each row. Come back every day or two until the list is settled.

| Status | What it means | What to do |
| --- | --- | --- |
| Checking with TaxBandits | Sent, with no answer yet. | Wait. Do not send it again. |
| Filed | TaxBandits has it. The IRS has not answered. | Wait. |
| Accepted | The IRS accepted it. | Nothing. |
| Rejected | The IRS refused it. | Fix what the row names, then prepare and file it again. |
| Error | TaxBandits refused it. | Fix what the row names, then prepare and file it again. |

A rejected or errored bowler moves back to **Prepare**, marked, so you can do it again. If something else now blocks them, they stay under Follow up with a link to their tax record.

The Management home page shows how many returns need attention.

### How bowlers get their copy

- **A bowler with an email** gets an email asking them to agree to get the form online.
- **If they have not agreed by January 25**, the website orders a paper copy by mail. You do nothing.
- **A bowler with no email** gets a paper copy.
- **Returns sent on or after January 25** are mailed as well, as soon as TaxBandits allows.
- **Mail a copy** orders a paper copy early, for example when a bowler says the email never arrived. TaxBandits charges for it.

If an order says **Mail asked for; waiting for TaxBandits to confirm**, wait. If it cannot be confirmed within a day, the website sends an alert and the **Mail a copy** button returns.

### If something changes after filing

**Correct in TaxBandits** on a row means the bowler's earnings changed after the return was sent.

1. Check the change is right.
2. Make the correction in TaxBandits. This page does not send corrections.
3. Come back and click **Marked corrected**.

## Bowlers you file later

You can prepare and file in several rounds. A bowler fixed after the first round appears under Prepare; prepare and file them the same way. After January 25 their copy is mailed automatically.

## 1099-NEC

The 1099-NEC reports what NEBA paid people for work. The amounts come from the [Pay](1099-pay.md) page. It is filed with the same stages, buttons and statuses as the 1099-MISC.

### Deadline

**Everything must be sent by the IRS deadline, January 31.** For 2026 returns, January 31, 2027 is a Sunday, so the deadline is **Monday, February 1, 2027**. The page shows the date. Aim to file by January 20. Send to TaxBandits by January 31, 10:00 AM EST, so copies can be mailed.

### Before you prepare

1. Open [Pay](1099-pay.md) for the year, enter every amount and click **Mark pay complete**. Until then the page says pay is not marked complete and **Prepare** and **File** stay off.
2. Check names, SSNs and addresses for the people paid at or over the threshold. The same [problems](#stage-1-prepare) block them.

### Choose the form

Open **1099 Filing**, pick the **Tax year**, then set **Form** to **1099-NEC**. The page opens on 1099-MISC each time, unless you came from a link that names the NEC. Check the heading says **1099-NEC for tax year …** before you prepare or file.

![The 1099-NEC form with people ready to prepare](images/1099-filing/nec.png)

### What differs from the 1099-MISC

- The amount column is **Pay**: the year's total from the Pay page. Prize money is not in it.
- The year's readiness button is not shown. **Pay complete** or **Pay not complete** is shown instead.
- Only people paid at or over the threshold are listed. If nobody is, the page says so and links to Pay.
- A draft says **Pay changed** if the amount changed after you prepared it. Discard it and prepare it again.
- A sent return says **Correct in TaxBandits: pay changed** if the amount changed after sending. Correct it in TaxBandits, then click **Marked corrected**.

A person who also won prizes may get both forms. File each one separately: finishing the 1099-MISC does not file the 1099-NEC.

## Do not do these in TaxBandits

- Do not create a return for a bowler by hand. The website may delete it, or it may file a second one.
- Do not send or delete the website's drafts there. Use this page.

Corrections are the one thing you do in TaxBandits.

## Troubleshooting

| What you see | What to do |
| --- | --- |
| "… is not ready" | Open the readiness button beside **Tax year** and fix what it names. See [Earnings](1099-earnings.md). |
| "Preparing opens January 1." | Wait until the tax year is over. |
| "TaxBandits could not be reached." | Wait a few minutes, check the list, then try again. When filing, some returns may already have been sent: file only the drafts that are left. |
| "TaxBandits credit ran out." | Add credit in TaxBandits, then try again. When filing, some returns may already have been sent: file only the drafts that are left. |
| "TaxBandits did not confirm every return." | Wait. The website checks what happened. Do not send again. |
| "A draft changed after you pressed File" | Discard that draft and prepare it again. |
| "The number of drafts has changed." | Someone else changed the list. Read it again, then file. |
| "Another filing action is in progress." | Wait, then try again. |
| "Too many tries." | Wait as long as the message says. |
| "The payer details are not configured." | Email website@bowlneba.com. |
| "It may or may not have gone through." | Read the list before you try again. |
| "The filing page did not load" | Click **Try again**. If it stays, email website@bowlneba.com. |

If the page cannot be made to work and a deadline is close, email website@bowlneba.com at once. The returns can still be filed outside the website, but check first what has already been sent, so no bowler gets two.

## Related

- [Pay](1099-pay.md)
- [Earnings](1099-earnings.md)
- [Name and SSN checks](tin-matching.md)
- [Verify a bowler's address](verify-bowler-address.md)
- [Two-factor sign-in](two-factor-sign-in.md)
- [`docs/policies/README.md`](../policies/README.md)
