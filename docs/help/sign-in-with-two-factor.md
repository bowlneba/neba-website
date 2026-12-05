# Sign In With a Code

How to log in once two-factor sign-in is on for your account.

## Prerequisites

None beyond your account: the login page needs no permission. You need your password and either your authenticator app or a saved recovery code. See [Set Up Two-Factor Sign-In](two-factor-sign-in.md).

## Steps

1. On the login page, enter your email and password and click **Log in**.
2. On **Enter your code**, type the code your authenticator app shows and click **Verify**.

   ![The code step of the login page](images/sign-in-with-two-factor/code-step.png)

3. You land on the page you were heading to.

Without your phone, click **Use a recovery code instead**, enter one of your saved codes and click **Verify**. That code is spent, and you get an email saying one was used. A sign-in with a recovery code counts the same as one with an app code.

**Cancel** leaves without signing in.

## What to know

- **You have 5 minutes** to enter the code. After that, enter your email and password again.
- **Wrong codes lock the account.** Wrong passwords and wrong codes count together: after 5 wrong tries the account locks for 5 minutes.
- **Too many tries from one network** are blocked for a few minutes, even with the right code.
- **A completed sign-in stops unused links.** A password reset or invite link sent to you earlier no longer works.
- **Resetting your password does not turn two-factor sign-in off.** You still need a code.

## API

`POST /security/login` returns a `twoFactorChallenge` and no tokens when two-factor sign-in is on. Send it to `POST /security/login/two-factor` with `{ "signIn": { "userId": "...", "challenge": "...", "code": "...", "isRecoveryCode": false } }`.

- **200 OK**: signed in. The body holds the tokens.
- **400 Bad Request**: a field is missing or too long.
- **401 Unauthorized**: the challenge has expired or was already used. Start again with the password.
- **409 Conflict**: the account is locked.
- **422 Unprocessable Entity**: the code is wrong or already used.
- **429 Too Many Requests**: too many attempts from one network.
- **500**: an app code could not be checked. A recovery code still works.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| "That code is incorrect or has already been used." | Wait for your app to show the next code, and check that your phone sets its time automatically. |
| "Your sign-in has expired. Enter your email and password again." | More than 5 minutes passed, or the sign-in was already finished elsewhere. |
| "Your account is locked after too many failed attempts. Try again in a few minutes." | Wait 5 minutes. |
| "Too many attempts. Wait a few minutes." | Too many tries from your network. You may need to enter your password again. |
| "We couldn't check app codes right now." | A service the website relies on is down. Try again, or use a recovery code. |
| No phone and no recovery codes | Ask staff to [reset your two-factor sign-in](reset-two-factor.md). |

## Related

- [Set Up Two-Factor Sign-In](two-factor-sign-in.md)
- [Reset a Forgotten Password](forgot-password.md)
