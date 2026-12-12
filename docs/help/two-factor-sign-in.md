# Set Up Two-Factor Sign-In

Adds a code from an authenticator app to your password. Someone who learns your password still can't sign in. You can also make new recovery codes or turn two-factor sign-in off.

Anyone with an account can turn this on. Open **My Account** from the account menu in the top-right corner, or on a phone from the menu button at the top.

## Prerequisites

You need to be logged in. Every account can do this and no permission is needed. It is enforced through the `Authenticated` policy, see [`docs/policies/README.md`](../policies/README.md). You can only change your own account. You also need an authenticator app on your phone or computer.

## Turn it on

1. Click the account icon in the top-right corner, then click **My Account**.

   ![Account menu with My Account](images/two-factor-sign-in/account-menu.png)

2. Click **Set up two-factor**. If you open the **Two-Factor Sign-In** page another way, click **Turn on**.

   ![Two-factor sign-in off, with the Turn on button](images/two-factor-sign-in/off.png)

3. Enter your **Password** and click **Continue**.

   ![Password step with Continue](images/two-factor-sign-in/password.png)

4. Scan the QR code with your authenticator app. If you can't scan it, click **Copy key** and enter the key in the app. On the phone that holds the app, click **Open in authenticator app**.

   ![QR code, setup key and code field](images/two-factor-sign-in/setup.png)

5. Enter the 6-digit **Code from your app** and click **Turn on**.
6. Save your recovery codes. Click **Copy codes** or **Download**, and keep them somewhere other than your phone. **They are shown only once.**

   ![Recovery codes with Copy codes and Download](images/two-factor-sign-in/recovery-codes.png)

7. Tick **I have saved these codes**, then click **Sign in again**.

Turning two-factor sign-in on does not make your current session a two-factor session. The first action that needs a code asks you for one (see [When an action asks for a code](#when-an-action-asks-for-a-code)), or you can sign in again. The code you used to turn it on is spent, so wait for your app to show the next one.

If you click **Cancel**, or leave before entering a code, nothing is turned on, but any unused password reset or invite link no longer works. Your app may keep an entry from that attempt. Starting again can give a new key, so delete any old BowlNEBA entry that gives codes the page refuses.

## Make new recovery codes

Each recovery code signs you in once. The page shows how many you have left.

![Two-factor sign-in on, with recovery codes left and Turn off](images/two-factor-sign-in/status.png)

1. Open **My Account**, click **Recovery codes**, then click **New codes**.
2. Enter your password and a code from your app. To use a recovery code instead, click **Use a recovery code instead**.

   ![Form for making new recovery codes](images/two-factor-sign-in/new-codes.png)

3. Click **Make new codes**, save the new codes, tick **I have saved these codes**, and click **Done**.

Your old codes stop working.

## Turn it off

1. Open **My Account** and click **Turn off two-factor**.
2. Enter your password and a code from your app or a recovery code.

   ![Form for turning two-factor sign-in off](images/two-factor-sign-in/turn-off.png)

3. Click **Turn off two-factor sign-in**.

Your authenticator key and recovery codes are deleted. Delete the BowlNEBA entry in your app: if you turn two-factor sign-in on again, you scan a new code.

## When an action asks for a code

Some actions need a code you entered in the last 15 minutes, even if you signed in with a code. When you start one and your last code is older, or you have none, a box opens over the page and asks for one. You do not sign in again and you stay on the page.

1. Enter the **Code from your app**. To use a recovery code, click **Use a recovery code instead**.
2. Click **Confirm code**. The action then runs on its own.

If you click **Cancel**, the box closes and the action does not run.

- An app code works once. If you just turned two-factor on, wait for your app to show the next code.
- A recovery code works once, and we email you when you use one.
- If the code is wrong, the box stays open and says so. Wrong codes count toward the same lock as wrong passwords.
- If you have not turned two-factor sign-in on, the box says so and links to **Set up two-factor**. There is no code field.
- If the box says "We couldn't confirm your code", the action was refused again after your code. Enter another code or click **Cancel**.

Only people who hold the permission for the action are asked for a code. Anyone else gets the usual "not allowed" answer.

## What happens after a change

Turning on, turning off and making new codes each:

- sign out your other sessions. Each one asks for a login once its current session runs out, within about 15 minutes.
- email you a notice. If you didn't make the change, reset your password and contact website@bowlneba.com.

Starting setup, turning on and turning off also stop any password reset or invite link you have not used. Ask for a new one if you need it. Making new codes does not stop them.

## If you lose your phone

Sign in with a recovery code (see [Sign In With a Code](sign-in-with-two-factor.md)). Then turn two-factor sign-in off with another recovery code and turn it on again with your new phone. If you have no recovery codes left, ask staff to [reset your two-factor sign-in](reset-two-factor.md).

## API

All need a login (a bearer token) and act only on the account in the token.

- `GET /security/me/two-factor`: whether it is on, and how many recovery codes are left.
- `POST /security/me/two-factor/authenticator-key` with `{ "setup": { "password": "..." } }`: the key to put in the app.
- `PUT /security/me/two-factor` with `{ "confirmation": { "code": "..." } }`: turns it on. Returns the recovery codes and a new token pair.
- `POST /security/me/two-factor/recovery-codes` with `{ "proof": { "password": "...", "code": "...", "isRecoveryCode": false } }`: new codes and a new token pair.
- `DELETE /security/me/two-factor` with the same body: turns it off. **200** with a new token pair, or **204** when it was already off.
- `POST /security/me/two-factor/verifications` with `{ "verification": { "code": "...", "isRecoveryCode": false } }`: proves you hold your second factor now. **200** with a new token pair whose `two_factor_at` claim is the time of the code. A **429** means too many tries in a few minutes.

A gated endpoint answers **403** with `"code": "Security.RecentTwoFactorCodeRequired"` in the body when a fresh code would fix the refusal. A 403 without that code means you lack the permission.

**409 Conflict** means the account is locked or in the wrong state. **422 Unprocessable Entity** means the password or code is wrong.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| "Password is incorrect." | The password was mistyped. After 5 wrong tries the account locks for 5 minutes. |
| "That code is incorrect or has already been used." | Each code works once. Wait for the next one, and check that your phone sets its time automatically. Wrong codes also count toward the lock. |
| "Too many incorrect attempts. Try again in a few minutes." | The account is locked. Wait 5 minutes. |
| "Too many tries. Try again in 1 minute." | You entered too many codes in a short time. Wait for the time shown, then try again. |
| "Two-factor is on but your codes were not received." | The answer was lost on the way. Sign in again, then make new recovery codes. |
| "Your new codes may not have been received." | Make new recovery codes again. |
| "We couldn't refresh your session." | The change was made. Click **Log in again**. |

## Related

- [Sign In With a Code](sign-in-with-two-factor.md)
- [Reset a User's Two-Factor Sign-In](reset-two-factor.md): the staff action for someone who lost their device.
- [Change Your Password](change-password.md)
