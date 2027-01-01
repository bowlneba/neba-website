# Side prize funds

A side prize fund is money that only some bowlers can win, such as a Youth Prize Fund. You set it up and choose its winners in the Tournament Portal, on the **Side Prize Funds** page. Sponsors, NEBA or both can put money in.

A fund is not Added Money. It does not change the main prize fund.

## Prerequisites

You need `Tournaments.ManageSideFunds`. Admins, webmasters, managers and tournament directors have it. See [`docs/policies/README.md`](../policies/README.md).

Only singles tournaments can have side prize funds.

## Add a fund

1. Go to the tournament's page.
2. Click **Open in Tournament Portal**, then **Side Prize Funds**.
3. Click **Add fund**.

![The form for a new fund](images/side-prize-funds/fund.png)

4. Give the fund a name. Each fund in a tournament needs its own.
5. Set who can win: a youngest age, an oldest age, a gender, or any of these together. At least one is needed. Ages run from 1 to 120. **Who can win** shows the result as you type. An oldest age counts on the tournament's first day, and a youngest age on its last.
6. Enter the money. Click **Add sponsor** for each sponsor, and enter NEBA's own share on the **NEBA** line.
7. Enter what each place pays. The places must add up to the money. You can leave the places blank and save the fund with just its money, then add the places later. Once any place has an amount, they must all add up.
8. Click **Save fund**.

![The list of funds](images/side-prize-funds/list.png)

The fund shows on the tournament's page as soon as you save it, with its total, what each place pays and who put the money in. While the tournament is upcoming, its card in the schedule names it too. So does each sponsor's page.

Click a fund's name to change it or to remove it. Removing a fund also removes its winners, and their fund money leaves their season winnings and earnings.

A tournament with saved winners cannot be deleted. Remove the winners or the fund first.

## Choose the winners

Once the tournament is completed and its results have arrived from the management software:

1. Open **Side Prize Funds** and click **Choose winners** beside the fund.
2. The page suggests winners from the final standing, among bowlers who can win the fund. Check each one.
3. Change a place or an amount where needed. Bowlers who tie get the same place, and you enter each one's share. Click **Remove** to drop a winner, or use **Add a winner**.
4. Click **Save winners**. Nothing is kept until you do.

![The suggested winners](images/side-prize-funds/winners.png)

**Tournament finish** is where the bowler placed overall, not their place in the fund. The page shows how much of the fund you are paying. Paying less leaves the rest unpaid.

Bowlers with no birth date or gender on record are listed under **Cannot tell**. Add it to the bowler's record to include them.

A **SMART** tick means the money went to the bowler's scholarship, so it is not 1099 earnings. It is already ticked for a bowler under 18 on the tournament's last day. See [Earnings](1099-earnings.md#scholarship-smart-money).

## Where the money shows

- On the tournament's page, with the winners.
- On the [Prize List](prize-list.md), in a section of its own. Make the list again after you save winners.
- In each winner's season winnings.
- On [Earnings](1099-earnings.md), under **Side prize funds**.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No **Side Prize Funds** in the portal | You lack `Tournaments.ManageSideFunds`. Sign in again, or email website@bowlneba.com |
| "Team tournaments have no side prize funds." | Only singles tournaments can have them |
| "Set an age or gender rule." | Enter a youngest age, an oldest age or a gender |
| "The places must add up to the money before you can save." | Change the money or the places until they match |
| "This tournament already has a fund with that name." | Give the fund another name |
| "Winners can be chosen once the tournament is completed and its results have arrived." | Complete the tournament, then sync its results |
| "No longer qualifies. Remove before saving." | The bowler's record or result changed. Click **Remove** |
| "Someone else is saving this tournament's funds. Try again." | Wait a moment |

## Related

- [Prize list](prize-list.md)
- [Earnings](1099-earnings.md)
- [`docs/policies/README.md`](../policies/README.md)
