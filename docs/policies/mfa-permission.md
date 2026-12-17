# MfaPermission:{value}

**Status: in use by three API endpoints, two of them only for a verified bowler, called from the bowler tax record page (`/management/tax/earnings/tax-record/{BowlerId}`).**

## What it means

The caller holds the named permission, signed in to this session with a second factor, and entered a code in the last 15 minutes.

## Why it is its own policy

`Permission:{value}` asks only what the user may do. Some actions also need proof that the person at the keyboard holds the authenticator app or a recovery code now. Turning two-factor sign-in on is not enough: the session must have used it, and recently.

## Who satisfies it

A caller who meets all three:

- holds the permission claim for `{value}`;
- has an `amr` claim of `mfa`;
- has a `two_factor_at` claim (Unix seconds), and the user's stored session record agrees: it has `mfa` and a code time no more than 15 minutes old. A time exactly 15 minutes old passes. A time more than 30 seconds ahead of the API's clock (skew between instances), a missing time or an unreadable one fails.

The API decides, with a clock it owns, and reads the stored record on each gated request. The stored record is the truth, so a token issued before a turn off, a staff reset or a sign-out stops passing at once. The 15 minutes is a constant in the API, not a setting. The website does not judge it: the website keeps a handler that checks `amr` only, and its cookie claims do not change after a code.

A code sets the time in two places: a two-factor sign-in, and `POST me/two-factor/verifications` (any signed-in user with two-factor on). A wrong code counts toward the same lockout as a wrong password. A recovery code works once and emails the account.

What happens to the time later:

- A refresh copies it and cannot move it forward.
- A password change keeps the old time, only if the caller had `mfa` and two-factor sign-in is still on. It never makes one.
- New recovery codes take a correct code with the password, so they set the time to now.
- Turning two-factor sign-in off, or a staff reset, gives a password-only session with no time.
- Turning two-factor sign-in on does not upgrade the current session.

A code replaces the user's one stored session, so it signs out the user's sessions on other devices, as a new sign-in does. Tabs in the same browser share the cookie and recover on their next refresh.

## Who gets asked for a code

- A caller who holds the permission but has an old or missing code gets **403** with problem code `Security.RecentTwoFactorCodeRequired`. The website opens a prompt over the page, takes a code, swaps the session and runs the action again.
- A caller without the permission gets the plain 403 with no problem code and is never asked for a code.
- A user with two-factor off cannot give a code. The prompt tells them to turn it on at `/account/two-factor`.

## Where it's enforced

| Endpoint | Permission |
|---|---|
| `PUT /tax-profiles/{bowlerId}/manual-verification` | `Tax.VerifyTin` |
| `PUT /tax-profiles/{bowlerId}/legal-name` | `Tax.VerifyTin` |
| `PUT /tax-profiles/{bowlerId}/name-owner` | `Tax.VerifyTin` |
| `POST /tax-years/{year}/forms/{form}/returns` | `Tax.File` |
| `POST /tax-years/{year}/forms/{form}/transmissions` | `Tax.File` |
| `DELETE /tax-years/{year}/forms/{form}/drafts` | `Tax.File` |
| `DELETE /tax-returns/{id}` | `Tax.File` |
| `POST /tax-returns/{id}/mailed-copy` | `Tax.File` |
| `PUT /tax-returns/{id}/correction` | `Tax.File` |

`PUT /tax-profiles/{bowlerId}/legal-name` and `name-owner` ask for a code only when the bowler is **Verified** or **Manually verified**, because that is what a change would undo. A nickname change never asks. The endpoint uses `Permission:Tax.VerifyTin`, and the handler refuses with the same 403 and problem code when a code is needed and missing.

To require it, use `Permission.MfaPolicyName` in place of `PolicyName`:

- API: `Policies(Permissions.X.MfaPolicyName)`.
- Website: wrap the call in the `RecentCodeGate` component. Do not use the policy name to judge recency on a page.

`PermissionPolicyProvider` builds the policy. In the API, `RecentTwoFactorCodeAuthorizationHandler` checks the claims and `RecentTwoFactorCodeAuthorizationResultHandler` adds the problem code. Both are registered in `SecurityConfiguration.cs`. The website registers `MfaAuthorizationHandler` in `AccountConfiguration.cs`. When another endpoint or page adopts the policy, list it here.

## Related

- [ADR-0008](../adr/0008-policy-documentation-structure.md)
