# View Users

Lets an admin see every staff account in the system — email, roles, and whether the account is active or still pending its initial invite — and search, filter or page through the list.

## Prerequisites

You need the `System.GetUsers` permission, enforced via the dynamic `Permission:System.GetUsers` policy — see the `Permission:{value}` row in [`docs/policies/README.md`](../policies/README.md). If you don't have it, **Users** is not in the Management Portal's menu, and `/management/users` shows the no-access page.

## Steps

1. Open the [Management Portal](management-portal.md), then click **Users** under **System** in its menu.

   ![The Users page, with Users under System in the portal's menu](images/list-users/portal-menu.png)

2. The **Users** page shows every staff account in a table — **Email**, **Roles**, and **Status** (**Active** once the account has confirmed its email and set a password, or **Invite Pending** until then).

   ![Users table showing email, roles, and status](images/list-users/users-table.png)

3. Type into the search box above the table to find accounts by part of an email address or role name. It searches every account, not only the page you are on.

   ![Users table narrowed by a search](images/list-users/users-filtered.png)

4. To see only people who have not accepted their invitation, choose **Invitations not accepted** in the list beside the search box. [Home](management-portal.md#home) links straight to this view.

5. If there are more than 20 accounts, use **Previous** and **Next** below the table to move through the list.

On a phone, tap a row to show **Edit** and **Reset Password**.

## Related actions

- **Create a user** — click **Create user** at the top of the page (shown with the `System.CreateUser` permission). See [Create a User](create-user.md).
- **Edit permissions** — click the pencil icon on a row (shown with the `System.EditUser` permission). An Admin's page has no permission switches. See [Edit a User's Permissions](edit-user.md).
- **Reset two-factor** — on the same edit page. See [Reset a User's Two-Factor Sign-In](reset-two-factor.md).
- **Reset password** — a separate action available from this same page. See [Reset a User's Password](reset-password.md).

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No **Users** in the portal's menu, or "You don't have access to this page" | You don't hold `System.GetUsers` — ask an admin to grant it if you believe you should have it. |
| "Error Loading Users" alert | The server request failed; the message describes the specific problem. Try refreshing the page. |
| "No users match "..."" in the table | No email address or role contains what you typed. If **Invitations not accepted** is chosen, only those accounts are searched. |
| "Every invitation has been accepted." | Nobody is waiting. Choose **All users** to see everyone. |

## Related

- [Create a User](create-user.md) — invites a new staff account.
- [Edit a User's Permissions](edit-user.md) — adds or removes individual permissions for one user.
- [Reset a User's Password](reset-password.md) — forces a fresh set-password link for an existing user, reachable from this page's table.
- [`docs/policies/README.md`](../policies/README.md) — the `Permission:{value}` policy this action requires and how it's evaluated.
