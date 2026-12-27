# Management Portal

The Management Portal holds the staff work that bowlers never see. You see only the parts you have permission to use.

## Prerequisites

You need permission for at least one part of the portal. Without one, there is no **Management** link. See [`CanAccessManagementPortal`](../policies/can-access-management-portal.md).

## Getting there and back

1. Click the account icon at the top right, then click **Management**. On a phone, open the site's menu and tap **Management**.

   ![Account menu open with the Management link visible](images/management-portal/account-menu.png)

2. The portal opens on **Home**. The menu on the left lists the parts you may use. On a phone, tap the menu button at the top left to open it, and the **X** to close it.

   ![Management home with work waiting](images/management-portal/home.png)

   ![The portal's menu open on a phone](images/management-portal/phone-menu.png)

3. Click **Back to BowlNEBA** to return to the public site.

## Home

Home lists the work waiting for you, such as "12 bowler addresses are not verified" "2 invitations have not been accepted", "2 bowlers differ from the Software" or "3 unpaid fines". Click a line to open that work. When there is none, Home says **Nothing is waiting**.

![Home with nothing waiting](images/management-portal/nothing-waiting.png)

## Bowlers

- **Fines**: [see a year of fines, record payments between tournaments and keep the list of fines](manage-fines.md). Staff with the **Fines.View** permission see it.

## Seasons

**Seasons** holds what staff set up for a season.

- **Oil Patterns**: [find, add, change and delete oil patterns](oil-patterns.md), and see which tournaments use each. Staff with the **OilPatterns.View** permission see it.

## System

**System** holds the tools for running the site. Each shows only if you have its permission.

![The portal's menu with the System tools](images/management-portal/system.png)

- **Users**: [view](list-users.md), [create](create-user.md) and [edit](edit-user.md) staff accounts, and [reset passwords](reset-password.md).
- **Background Jobs**: opens the background jobs dashboard in a new tab. You can look at jobs there. Only staff with the **Trigger Background Jobs** permission can run, retry or delete them.
- **Clear Cache**: click it, then confirm with **Clear Cache**. A message says whether it worked. Pages may load slowly until the cache fills again.

  ![The Clear Cache confirmation](images/management-portal/clear-cache.png)

## Tax Reporting

**Tax Reporting** holds the tax year tools. Staff with the **Tax.ViewReadiness** permission see it.

- **Earnings**: see what each bowler [won in a tax year](1099-earnings.md), whether the year is ready to file, and [whether names and SSNs are verified](tin-matching.md).
- **Pay**: [record what NEBA paid people for work](1099-pay.md). Changing it needs the **Tax.EnterPay** permission.
- **1099 Filing**: [prepare, file and follow up 1099-MISC and 1099-NEC returns](1099-filing.md).

## Buttons that are grayed out

A grayed-out button shows why beside it, and works once that is fixed. If you may look at something but not change it, the button is not there at all.

![A grayed-out button with its reason beside it](images/management-portal/blocked-button.png)

## Troubleshooting

![The page shown when you don't have access](images/management-portal/no-access.png)

| What you see | What it means |
| --- | --- |
| No **Management** link | You have no permission for any part of the portal. Email website@bowlneba.com if you need it. |
| "You don't have access to this page" | Your permissions do not cover that page, or it does not exist. If someone just gave you access, sign out and back in. |
| "Could not check …" on Home | That count did not load. Work may still be waiting. Click **Try again**. |

![Home when one count did not load](images/management-portal/could-not-check.png)

## Related

- [Verify bowler addresses](verify-bowler-address.md) and [verify bowling center addresses](verify-bowling-center-address.md).
- [Edit a bowling center's lanes](edit-bowling-center-lanes.md).
- [`docs/policies/README.md`](../policies/README.md): the permissions that open each part.
