# MfaPermission:{value}

**Status: the mechanism is in use. No endpoint or page requires it yet.**

## What it means

The caller holds the named permission, signed in to this session with a second factor, and entered a code in the last 15 minutes.

## Why it is its own policy

`Permission:{value}` asks only what the user may do. Some actions also need proof that the person at the keyboard holds the authenticator app or a recovery code now. Turning two-factor sign-in on is not enough: the session must have used it, and recently.

## Who satisfies it

A caller who meets all three:

- holds the permission claim for `{value}`;
- has an `amr` claim of `mfa`;
- has a `two_factor_at` claim (Unix seconds) no more than 15 minutes old. A time exactly 15 minutes old passes. A time in the future, a missing time or an unreadable one fails.

The API decides, with a clock it owns. The 15 minutes is a constant in the API, not a setting. The website does not judge it: the website keeps a handler that checks `amr` only, and its cookie claims do not change after a code.

A code sets the time in two places: a two-factor sign-in, and `POST me/two-factor/verifications` (any signed-in user with two-factor on). A wrong code counts toward the same lockout as a wrong password. A recovery code works once and emails the account.

What happens to the time later:

- A refresh copies it and cannot move it forward.
- A password change or new recovery codes keep the old time, only if the caller had `mfa` and two-factor sign-in is still on. They never make one.
- Turning two-factor sign-in off, or a staff reset, gives a password-only session with no time.
- Turning two-factor sign-in on does not upgrade the current session.

An access token issued before a turn off or a staff reset keeps its claims until it expires.

## Who gets asked for a code

- A caller who holds the permission but has an old or missing code gets **403** with problem code `Security.RecentTwoFactorCodeRequired`. The website opens a prompt over the page, takes a code, swaps the session and runs the action again.
- A caller without the permission gets the plain 403 with no problem code and is never asked for a code.
- A user with two-factor off cannot give a code. The prompt tells them to turn it on at `/account/two-factor`.

## Where it's enforced

Nowhere yet. To require it, use `Permission.MfaPolicyName` in place of `PolicyName`:

- API: `Policies(Permissions.X.MfaPolicyName)`.
- Website: wrap the call in the `RecentCodeGate` component. Do not use the policy name to judge recency on a page.

`PermissionPolicyProvider` builds the policy. In the API, `RecentTwoFactorCodeAuthorizationHandler` checks the claims and `RecentTwoFactorCodeAuthorizationResultHandler` adds the problem code. Both are registered in `SecurityConfiguration.cs`. The website registers `MfaAuthorizationHandler` in `AccountConfiguration.cs`. When a first endpoint or page adopts the policy, list it here.

## Related

- [ADR-0008](../adr/0008-policy-documentation-structure.md)
