# MfaPermission:{value}

**Status: ready to use. No endpoint or page requires it yet.**

## What it means

The caller holds the named permission and signed in to this session with a second factor.

## Why it is its own policy

`Permission:{value}` asks only what the user may do. Some actions will also need proof that the person signing in held the authenticator app or a recovery code. Turning two-factor sign-in on is not enough: the session itself must have used it.

## Who satisfies it

A caller who meets both:

- holds the permission claim for `{value}`;
- has an `amr` claim of `mfa`.

A sign-in with an app code or a recovery code gives `pwd`, `otp` and `mfa`. A password-only sign-in gives `pwd`. A refresh keeps what the session had. Turning two-factor sign-in on does not upgrade the current session: the user signs in again. Turning it off gives a `pwd` session. A password change or new recovery codes keep `mfa` only if the caller had it and two-factor sign-in is still on.

A caller who holds the permission without `mfa` gets 403. An access token issued before a turn off or a staff reset keeps its claims until it expires.

## Where it's enforced

Nowhere yet. To require it, use `Permission.MfaPolicyName` in place of `PolicyName`:

- API: `Policies(Permissions.X.MfaPolicyName)`.
- Website: `[Authorize(Policy = ...)]` or `<AuthorizeView Policy="@Permissions.X.MfaPolicyName">`.

`PermissionPolicyProvider` builds the policy; `MfaAuthorizationHandler` checks the claim. Both are registered in `SecurityConfiguration.cs` and `AccountConfiguration.cs`. When a first endpoint or page adopts it, list it here and say how a user without two-factor sign-in turns it on.

## Related

- [ADR-0008](../adr/0008-policy-documentation-structure.md)

