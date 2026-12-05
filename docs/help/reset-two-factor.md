# Reset a User's Two-Factor Sign-In

Turns two-factor sign-in off for someone who has lost their authenticator app and recovery codes. They can then sign in with their password and set it up again.

Be sure the request comes from the account's owner before you reset it.

## Prerequisites

You need `System.GetUsers`, which opens the [Users](list-users.md) page, and `System.EditUser`. Both are enforced through the dynamic `Permission:{value}` policy, see [`docs/policies/README.md`](../policies/README.md). Admins and Webmasters hold them.

- Only an Admin may reset an Admin.
- Nobody may reset their own account here. Use [Set Up Two-Factor Sign-In](two-factor-sign-in.md#turn-it-off).

## Steps

1. Open the [Management Portal](management-portal.md), click **Users** under **System**, and click the pencil icon on the user's row.
2. Check that **Two-factor sign-in** reads **On**.

   ![Edit User page with two-factor on and the Reset two-factor button](images/reset-two-factor/edit-user.png)

3. Click **Reset two-factor**.
4. Read the confirmation and click **Reset two-factor**.

   ![Confirmation before resetting two-factor](images/reset-two-factor/confirm.png)

The button is greyed out, with the reason, on your own account, on an Admin's account if you are not an Admin, and when two-factor sign-in is already off.

## What happens after you confirm

- The user's authenticator key and recovery codes are deleted.
- Their sessions are signed out, within about 15 minutes.
- Password reset and invite links they have not used stop working.
- They get an email, and a staff alert records who reset whom.
- Unsaved permission changes on the page are kept.

If the only Admin loses both the device and the recovery codes, no one can reset them here. Contact website@bowlneba.com.

## API

`DELETE /security/users/{userId}/two-factor`.

- **204 No Content**: reset, or nothing to reset.
- **403 Forbidden**: your own account, or an Admin's account when you are not an Admin.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| "You can't reset your own two-factor sign-in" beside the button | Turn it off from your own **Two-Factor Sign-In** page. |
| "Unable to Reset Two-Factor" | Reload the user and try again. |

## Related

- [Edit a User's Permissions](edit-user.md)
- [View Users](list-users.md)
