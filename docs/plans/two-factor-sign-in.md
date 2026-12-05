# Two-Factor Sign-In

Issue #87. People can protect their account with an authenticator app, and later features can require a session that signed in with a code before a sensitive action runs. Staff can reset two-factor for someone who lost their device.

## Decisions locked in during scoping

Dated 2026-12-04.

### Scope

- **This ticket builds the gate and applies it to nothing live.** Filing 1099s, overriding a verification and changing a verified bowler's name do not exist yet. #298, #299 and #301 apply the gate. This *supersedes* the ticket's "Done when: a Manager without it cannot file, and can after turning it on and signing in again": that check moves to #299. Here the gate is proven with tests on a test-only endpoint and component tests on the notice.
- A sign-in with a **recovery code counts as two-factor**. It is a second factor, and each code works once.
- The authenticator key is encrypted under a **new key in `piivault`** (ADR-0011: one key per data boundary), not under `BowlerPii`. Recovery codes and the sign-in challenge are stored only as hashes.
- Out of scope: text-message codes, passkeys (#85), external logins (#86), requiring two-factor for everyone, and "remember this device".

### Non-functional targets

- **Performance.** Few users. Signing in costs one extra request, only with two-factor on. The gate reads the token and never the database. Nothing is cached; two-factor responses are `no-store`.
- **Concurrency.** The sign-in challenge, each accepted time step and each recovery code can be spent once, even when two requests arrive together. The database enforces it, not a read followed by a write.
- **Sign-in security.** Wrong passwords and wrong codes both count toward the existing lockout (5 tries, 5 minutes). The code step also has its own limit per IP address. Step one reveals two-factor status only after a correct password.
- **Secrets.** Keys, codes and challenges never appear in logs, audit records, alerts or emails.
- **Audit and notice.** Turning on, turning off, new recovery codes, using a recovery code and a staff reset are recorded. The owner gets an email for each, including use of a recovery code. A staff reset also posts a Discord alert with user IDs only. Emails for the owner's own changes and recovery-code use go beyond the ticket, which asks for email only on a staff reset.
- **Availability.** If Key Vault is down, an app code cannot be checked: the sign-in is refused and the second step is never skipped. Recovery codes still work. People without two-factor are not affected. A failed email or alert is logged and the change stands.
- **Retention.** A challenge lasts five minutes and is never stored. Turning off or resetting deletes the key and all recovery codes. Accepted codes are remembered, hashed, for five minutes.

### Permissions

| Action | Who | Policy |
| --- | --- | --- |
| Sign in with a code (second step) | Holder of a valid challenge | Anonymous, rate-limited |
| View, turn on, turn off, make new recovery codes (own account only) | Any signed-in user | `Authenticated` (existing); user ID from the token |
| Reset another user's two-factor | Admin and Webmaster (and anyone granted it) | `Permission:System.EditUser` (existing) |
| Sensitive actions (applied by #298, #299, #301) | Holder of the action's permission with a two-factor session | New combined policy; no new permission |

- Nobody can reset their own two-factor through the staff reset.
- Only an Admin may reset an Admin's two-factor; anyone else gets 403. If the only Admin loses both the device and the recovery codes, recovery needs a manual database fix.
- No new role and no new permission.

### Design: built on ASP.NET Core Identity

- **Use what Identity provides and add only what a requirement needs** (product owner). Every addition names the gap it fills; see the table under Phase 1.
- **Sign-in challenge is an Identity data protection token** with a five-minute lifespan and its own provider. Nothing is stored. It is spent by renewing the user's security stamp. Accepted side effect: a successful two-factor sign-in also voids that user's unused reset and invite links and other open challenges. This *supersedes* the retention wording "a challenge is deleted once spent" (nothing is stored, so there is nothing to delete) and meets "stored only as hashes" by not storing it.
- **Replay is rejected by remembering accepted codes.** Identity's own code check stays; we keep keyed hashes of recently accepted codes. This *supersedes* the security note's "reject a repeated time step" and the retention wording "only the last accepted time step is kept". Accepted limit: an older, unused code still inside Identity's time window works.
- **No new tables, columns or migration.**
- The tech lead note "no new provider is needed" is *superseded*: the registered authenticator provider reads a plain-text key, decrypts-by-reading at the password step and cannot reject a used code, so it is subclassed under the same name.
- Defaults taken (correct any): the code step locks the user row so parallel wrong codes are all counted; Identity's time window is kept; a recovery-code sign-in gets the same `amr` as an app code; 10 recovery codes; a pending (unconfirmed) key does not expire; recovery codes are hashed with `IHasher` (HMAC), so redeeming needs no Key Vault call; the authenticator key is stored as ciphertext with no unique hash (nothing to search by), an exception to the `EncryptedValue` rule (approved below).

- **The API accepts the website cookie only under `/background-jobs`** (2026-12-04). Today `ForwardDefaultSelector` forwards every request with no bearer header or `access_token` to the cookie scheme; that cookie slides for seven days and its claims do not change when a session is revoked, so a stale one would pass the two-factor gate and ordinary permission checks.
- API defaults taken (correct any): flat `LoginResponse`; step two at `POST /security/login/two-factor`; locked account is 409; turn off is `DELETE` with a body and 204 when already off; one `code` field with `isRecoveryCode`; no special problem code for a missing two-factor 403; a wrong setup code counts toward lockout; reset of an unknown user is 204; caller and target roles for the Admin rule come from the store; emails are sent inline; a Key Vault failure on an app code is a 500.

- **This ticket also fixes two existing rate limits** (product owner, 2026-12-04), as its first commit. `POST /security/password/forgot` and the bowler search run under the endpoint group's `public` limit, because a plain `RequireRateLimiting` on a grouped FastEndpoints endpoint is applied before the group's and loses. Both move to `RequireOwnRateLimiting`, the comment in `ForgotPasswordEndpoint` is corrected, and tests use a real FastEndpoints host: the existing rate-limit tests use minimal-API groups and cannot catch it. This adds to the ticket's scope. Do not publish the plan ahead of the fix: the repository is public. The fix **ships with this feature, not as a hotfix** (product owner, 2026-12-04), accepting that the plan is public from the first push until the deploy.

- **`AUTHENTICATOR_HASH_KEY` is already set** as a secret in the Production and Staging GitHub environments (product owner, 2026-12-04). This *supersedes* the "add before deploy" action wherever it appears below. Never replace it once recovery codes exist.

- **UI choices** (product owner, 2026-12-04): Admin rows in Users gain an edit link to the read-only Admin view, which carries the reset button; the QR code is drawn server-side by the `Net.Codecrete.QrCodeGenerator` package (MIT, no dependencies; nothing in ASP.NET Core draws one); setup also offers an "Open in authenticator app" link to the `otpauth` URI (*adds to* the confirmed flow); **Sign in again** goes straight to the login page, signed in until the new sign-in succeeds. Defaults taken: "I have saved these" is a checkbox that enables the next button; `userId` and the challenge travel in hidden fields of a second form on the login page; two-factor password and code forms use plain labels, as credential forms (approved below).

- **Mockups confirmed; the "on" view uses option 2** (product owner, 2026-12-04): one row per setting (this session, recovery codes with a dot per code, turn off), with a highlighted **Sign in again** row for a password-only session and a highlighted row when no codes are left. This *supersedes* the single "On" row wording in the Phase 2 state table where they differ.

- **Anyone with an account can turn two-factor on from the public site**, with no staff permission (product owner, 2026-12-04): `/account/two-factor` requires only sign-in. Phones hide the account menu, so the phone navigation menu gains **Two-Factor Sign-In**, **Change Password** and **Logout** for signed-in users (product owner, 2026-12-04). The last two close an existing gap and *add to* the ticket.

- **Both review sign-offs are approved** (product owner, 2026-12-04): (1) the authenticator key is stored as an `AuthenticatorSecrets` envelope in Identity's token table with no unique hash, an exception to the `EncryptedValue` mapping rule, because nothing looks a user up by it; (2) the two-factor password and code forms use plain labels with no "(required)", as credential forms where every field is required.

### Confirmed flow

1. **`/account/two-factor`** (account menu, any signed-in user).
   - Off: explanation, **Turn on**, asks for the password; shows a QR code and the key as text; the user enters the 6-digit code; recovery codes are shown once (copy, download, "I have saved these"); then **Sign in again**.
   - On: recovery codes left, whether this session signed in with a code, **New recovery codes** and **Turn off** (each needs the password and a code or recovery code).
   - Turning on, turning off and making new codes end all other sessions.
2. **`/account/login`**: email and password; with two-factor on, a second step asks for the app code, with **Use a recovery code instead**. The return address carries through. A wrong code can be retried. An expired challenge or locked account returns to step one. After a recovery code, the user lands where they were going and gets an email.
3. **Management Portal, Edit User**: shows whether two-factor is on. **Reset two-factor** asks for confirmation, and shows disabled with the reason on your own account, or on an Admin's account if you are not an Admin.
4. **Gate notice** (shared component, no live consumer yet): two-factor off shows why it is needed and links to turn it on; on, but the session did not use a code, shows **Sign in again**.

- **Turning on asks for the password.** This goes beyond the ticket, which asks for it only to turn off or make new codes: without it, someone at an unlocked signed-in browser could add their own authenticator and lock the owner out.

## Implementing this plan

### Read first

This file is over 11,000 lines. **Do not read it whole.** Read, in order:

1. This section.
2. "Decisions locked in during scoping", including "Confirmed flow".
3. The notes above the code in each phase: for Phase 1 everything from "Identity: built in, and what we add" through "How to read the code"; for Phase 2 everything from "Mockups" through "How to read the Phase 2 code", plus "Small behaviour defaults".
4. "Commit plan" (at the end).
5. Then only the sections the next commit needs (see the map below).

### Precedence

When two parts disagree: decisions, then phase notes and the commit plan, then code blocks, then the ticket and other docs. When a name here does not match the repository, the repository wins: fix the plan when you find one.

### State of the drafts

- Checked on 2026-12-04: all code blocks apply, in document order, to `af05c38b` and to `90941a15`, and reproduce the copy that was built and tested (apart from the local development keys, which are not stored here, and final newlines in new files).
- That copy built with no warnings. The first commit's fix was tested alone. Phase 1 passed the API tests (7388) and website tests; Phase 2 with the phone menu passed the website tests (3548), Jest (630, on macOS) and selected Playwright specs.
- **Splits between commits have not been built.** If a commit does not build, pull the smallest missing piece forward.
- **Many new tests are not written yet.** The code blocks hold changed tests, factories, test hosts, rate-limit tests, mocks and a few new tests. Write the rest from the "Tests" list in each phase as part of the commit they belong to.
- **Screenshot specs and images for commit 29 are not drafted.** Model them on the files in `tests/e2e/docs-screenshots/`.

### Getting a code block out of the file

Each new file or diff sits under a ``#### `path` (new|change)`` heading. Some paths appear more than once (Phase 1, Phase 2, phone menu): apply them in document order. Save this script outside the repository and run it from the repository root:

```python
import re, sys
lines = open('docs/plans/two-factor-sign-in.md', encoding='utf-8').read().split('\n')
want, found = sys.argv[1], []
for i, line in enumerate(lines):
    if line.startswith(f'#### `{want}`'):
        j = i + 1
        while not re.match(r'^`{3,}', lines[j]):
            j += 1
        ticks = len(re.match(r'^`+', lines[j]).group())
        k = j + 1
        while not re.match(r'^`{%d,}\s*$' % ticks, lines[k]):
            k += 1
        found.append((i + 1, lines[j + 1:k]))
if len(sys.argv) < 3:
    for n, (at, body) in enumerate(found):
        print(n, 'line', at, 'diff' if body[0].startswith('diff --git') else 'file', len(body), 'lines')
else:
    body = found[int(sys.argv[2])][1]
    sys.stdout.write('\n'.join(body) + ('\n' if body[0].startswith('diff --git') or not want.endswith('.cs') else ''))
```

`python3 block.py <path>` lists the blocks; `python3 block.py <path> 0` prints one. Apply a diff with `git apply --recount`; when a commit takes only part of a diff, edit those hunks in by hand. Two diffs have no `####` heading: the endpoint changes under "Code: existing rate-limit fix (first commit)" and the `check-hash-key.test.sh` lines under "How to read the code".

### For each commit

1. Read its row in the commit plan, its line in the map and those sections.
2. Make the changes yourself, in this session.
3. Run `dotnet build Neba.Website.slnx` (no warnings) and only the tests for that area. Show failures, not whole logs.
   - API: `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Security"` (rate limits: `Component=Api.RateLimiting`; key work: `Component=Encryption`, `Component=AppHost.PiiVaultAccess`). Integration tests need Docker.
   - Website: `dotnet test --project tests/Neba.Website.Tests`
   - Playwright: `npm run test:e2e -- tests/e2e/<Name>.spec.ts`
   - Jest: in a `node:24-slim` container, `npx jest RecoveryCodesPanel`
   - Screenshots: `npx playwright test -c playwright.docs.config.ts <name>`
4. Fix failures. If the code drifted from the plan, update the plan.
5. Stage files by name, commit with the commit plan's subject and `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`, and tick the box under "Progress" (include the plan in the commit).

### Do not

- Spawn subagents. Agents helped draft this plan; they do not build it.
- Push, open a pull request or dispatch a workflow without asking. Never push the plan without commit 1.
- Reword code, edit `scripts/block-secrets.sh` or otherwise get around the secret check. It matches ordinary lines such as `Password = req.Password,`, so expect it to block some commits: show the product owner the matched lines and ask.
- Apply the two-factor gate to any live endpoint or page (#298, #299, #301 do that).
- Add a table, column, migration, role or permission.
- Add text-message codes, passkeys, external logins, required two-factor for everyone or "remember this device".
- Replace Identity's code check with your own TOTP math.
- Print, change or replace `AUTHENTICATOR_HASH_KEY`, or copy a `BowlerPii` key value.
- Commit `sixlabors.lic`.

### Before specific commits

| Commit | First |
| --- | --- |
| 1 | `git fetch`, `git merge origin/release/v1.5.0`; Docker running |
| 2 | Generate two fresh local keys with the commands under "How to read the code". The deploy secrets already exist |
| 24 | Confirm `Net.Codecrete.QrCodeGenerator` restores and has no known vulnerability |
| Pull request | Notes must say: an API rollback or old replica after people turn two-factor on lets a password alone sign them in; the deploy window behaviour (see "Rollout and plan-versus-code notes"); check the API sees real visitor addresses; check no user already has `two_factor_enabled` set or rows under `[AspNetUserStore]`; the manual checks under Phase 2 "Not checked" |

### Commit to section map

Names are `###` headings. "Phase 1 Tests" and "Phase 2 Tests" are the two `### Tests` lists. "Test code" means "Code: tests and test factories".

| Commit | Sections |
| --- | --- |
| 1 | "Code: existing rate-limit fix (first commit)"; the helper hunk in "Code: changes to existing API code" |
| 2 | "Code: key, configuration, AppHost and CI"; "How to read the code"; Test code (`EncryptionConfigurationTests`) |
| 3 | "Shared pieces"; "Code: contracts and the gate" (`AuthenticationMethods`, claims extensions); "Code: Identity store, token providers and refresh record" (refresh record files); "Code: changes to existing API code" (JWT, claims, login, refresh, change password); Test code |
| 4 | "The gate"; "Code: contracts and the gate"; "Code: changes to existing API code" (`SecurityConfiguration`); "Code: website changes that Phase 1 needs" (`AccountConfiguration`, `SecurityClaimsBuilder`); Test code (`MfaGateApiHost`, `MfaGatedEndpoint`) |
| 5 | "The gate"; `SecurityConfiguration` diff (scheme selector) |
| 6 | "Database layer"; "Code: Identity store, token providers and refresh record"; Test code (fixture, secrets, `SecurityApiHost`, `ClearCache`) |
| 7 | "Emails, logs, metrics, docs"; "Code: emails"; `TwoFactorNotifier` in "Code: shared two-factor helpers" |
| 8 | "Shared pieces"; "Code: shared two-factor helpers"; Test code (`TwoFactorUserSeeder`) |
| 9 | `ChangePasswordCommandHandler` diff in "Code: changes to existing API code" |
| 10 | "Sign-in"; "Code: two-factor use cases" (`SignInWithTwoFactor`); contracts; "Code: changes to existing API code" (login, metrics, rate limit, settings); `Login.razor` in "Code: website changes that Phase 1 needs"; Test code |
| 11 to 14 | "Own account"; that use case in "Code: two-factor use cases"; its contracts; `TwoFactorRemover` for 14; its factories in Test code (`NewSessionFactory` with the first use case that has `NewSession`) |
| 15 | "Staff reset" and "Contracts and errors"; `GetUser` diffs; `UserDetailResponse`; user-detail factories; `resolveUserDetailRoute` in "Code: Phase 2 shared test pieces and existing-test changes" |
| 16 | "Staff reset"; `ResetTwoFactor` in "Code: two-factor use cases"; its contract and factories |
| 17 | "Code: policy docs and ubiquitous language" |
| 18, 19 | "Fixes the UI depends on"; `ApiServicesConfiguration` in "Code: website fixes and session helper" |
| 20, 21 | "Fixes the UI depends on"; "Code: website fixes and session helper" |
| 22 | "`/account/login`: second step"; "Code: login second step"; mock pieces in "Code: Phase 2 shared test pieces and existing-test changes" |
| 23, 24 | "`/account/two-factor`"; "Code: two-factor page, account menu, package and theme"; shared test pieces |
| 25, 26, 27 | "Management Portal, Edit User"; "Code: Management Portal users"; shared test pieces |
| 28 | "Gate notice"; "Code: gate notice" |
| 29 | "Help docs"; "Code: help and policy docs" |
| 30 | "Phone menu"; "Code: phone menu account links" (its help diffs too) |

For tests, also read the matching group in the phase's "Tests" list, and `docs/learnings/testing.md`.

### Mockups

In `docs/plans/mockups/two-factor-sign-in/`. For the "on" view use `two-factor-status-option-2.html`; option 1 was not chosen. Commit 22 uses `login-two-factor.html`; 23 and 24 use `two-factor-setup.html` and the status page; 25 and 26 use `edit-user-reset.html`; 28 uses `gate-notice.html`.

### Progress

- [x] 1. Fix rate limits on forgot password and bowler search
- [x] 2. Add the key for authenticator secrets
- [x] 3. Record how each session signed in
- [x] 4. Add the two-factor permission policy
- [x] 5. Accept the website cookie only for background jobs
- [x] 6. Encrypt authenticator keys and refuse reused codes
- [x] 7. Add two-factor emails
- [x] 8. Add shared two-factor checks
- [x] 9. Reset the failed count after a password change
- [x] 10. Ask two-factor users for a code at sign-in
- [x] 11. Show a user their two-factor status
- [x] 12. Let a user turn two-factor on
- [x] 13. Let a user make new recovery codes
- [x] 14. Let a user turn two-factor off
- [x] 15. Show whether a user has two-factor on
- [x] 16. Let staff reset a user's two-factor
- [x] 17. Document the two-factor policy and terms
- [x] 18. Stop retrying security writes from the website
- [x] 19. Redact security response bodies
- [x] 20. Send login calls without the signed-in token
- [x] 21. Share the session replacement step
- [x] 22. Add the code step to the login page
- [x] 23. Add the recovery codes panel
- [x] 24. Add the Two-Factor Sign-In page
- [x] 25. Show two-factor status on Edit User
- [x] 26. Let staff reset two-factor from Edit User
- [x] 27. Let Admins open an Admin's record
- [x] 28. Add the notice for actions that need two-factor
- [x] 29. Add two-factor help pages
- [x] 30. Add account links to the phone menu

## Phase 1: API

### Identity: built in, and what we add

| Requirement | Identity built-in used | Addition, and the gap it fills |
| --- | --- | --- |
| On/off | `AspNetUsers.two_factor_enabled`, `SetTwoFactorEnabledAsync` (renews the security stamp) | None |
| Pending key during setup | Key set while `TwoFactorEnabled` is false; confirming turns it on | None. Setup must be refused while two-factor is on, or the live key is overwritten |
| Key encrypted | `ResetAuthenticatorKeyAsync`, `GetAuthenticatorKeyAsync`, `AspNetUserTokens` | Override the store's `Set/GetAuthenticatorKeyAsync`: the base saves plain text |
| Recovery codes hashed, single-use | `GenerateNewTwoFactorRecoveryCodesAsync`, `RedeemTwoFactorRecoveryCodeAsync`, `CountRecoveryCodesAsync` | Override `ReplaceCodesAsync` and `RedeemCodeAsync`: the base saves plain text |
| App code check | `VerifyTwoFactorTokenAsync`, `AuthenticatorTokenProvider.ValidateAsync` | Subclass: reject an already accepted code |
| Password step needs no Key Vault | `CheckPasswordSignInAsync` | Same subclass overrides `CanGenerateTwoFactorTokenAsync` to test only that the key row exists |
| Challenge: five minutes, bound, single-use | `DataProtectorTokenProvider`, `GenerateUserTokenAsync`, `VerifyUserTokenAsync`, `UpdateSecurityStampAsync` guarded by `ConcurrencyStamp` | One provider and options class, as `InviteTokenProvider` |
| Lockout counts wrong passwords and codes | `CheckPasswordSignInAsync(lockoutOnFailure: true)`, `AccessFailedAsync`, `IsLockedOutAsync` | Row lock on the code step: parallel failures load one stamp and only one is counted |
| Turn off or reset deletes key and codes | `RemoveAuthenticationTokenAsync` | Small helper: `SetTwoFactorEnabledAsync(false)` leaves key and codes |
| Refresh keeps `amr`, cannot add it | `AspNetUserTokens` refresh record | One property on `StoredRefreshToken` |

`SignInManager`: `CheckPasswordSignInAsync` and `CanSignInAsync` fit. `PasswordSignInAsync` and the `TwoFactor*SignInAsync` methods rely on Identity cookies and are not used. `CheckPasswordSignInAsync` does not reset the failed count for a two-factor user. `ProtectPersonalData` is rejected: it is an EF value converter that does not use `piivault` and would change other columns.

### Database layer

All data lives in `security."AspNetUserTokens"` (key `user_id, login_provider, name`).

| `login_provider` | `name` | `value` |
| --- | --- | --- |
| `[AspNetUserStore]` | `AuthenticatorKey` | `Encrypted<AuthenticatorSecrets>` envelope |
| `[AspNetUserStore]` | `RecoveryCodes` | `;`-joined Base64 HMAC-SHA256 |
| `[NebaTwoFactor]` | `UsedCodes` | keyed hashes of accepted codes with their times |
| `RefreshToken` | `RefreshToken` | refresh JSON with authentication methods |

- `EncryptedTwoFactorUserStore : UserStore<ApplicationUser, ApplicationRole, SecurityDbContext, Ulid>`, with `IEncryptor<AuthenticatorSecrets>` and `IHasher<AuthenticatorSecrets>`. Recovery codes are normalized (uppercase, no spaces or `-`) and hashed as `{userId}:{code}`. Redeem removes the matching hash and writes the rest with `base.ReplaceCodesAsync`; it must not call `base.RedeemCodeAsync`, which would hash the hashes again. The two `[AspNetUserStore]` names are private constants in Identity: repeat them in one place and pin them with a test.
- `SingleUseAuthenticatorTokenProvider : AuthenticatorTokenProvider<ApplicationUser>`: `ValidateAsync` calls the base; on success it hashes the **parsed number** (the base accepts spacing and leading-zero variants of one code), refuses a hash already in `UsedCodes`, drops entries older than five minutes (longer than Identity's window), saves with `SetAuthenticationTokenAsync` and succeeds only if that save succeeded. Uses `TimeProvider` for entry times.
- `SignInChallengeTokenProvider : DataProtectorTokenProvider<ApplicationUser>` with its own options name, purpose and a five-minute lifespan. Identity reads the system clock, so tests shorten the lifespan.
- `StoredRefreshToken` gains `AuthenticationMethods`, per record, default `["pwd"]` (old or null JSON reads as that). Values: `["pwd"]` or `["pwd","otp","mfa"]`. Rotation and the grace-window bridge token copy it from the record, never from the request. `RefreshTokenStore.StoreAsync` takes it as a required parameter. `ChangePasswordCommandHandler` carries the caller's value and grants `mfa` only while `TwoFactorEnabled` is true.
- New key `AuthenticatorSecrets`: marker class, `EncryptionConfiguration`, local keys in `appsettings.Development.json`, a second `piivault` key and a hash-key secret in `AppHost.cs`, and the parameter mapped in `cd.yml`, `staging.yml` and `hotfix.yml`. The hash-key secret is already set in the Production and Staging GitHub environments (startup fails without it); never change it once codes exist. `web` gets no access to `piivault`.
- Transactions: the code step, turn on, turn off, new codes and staff reset each run in one delegate in `CreateExecutionStrategy`: clear the tracker, begin, lock the user row with a no-op `ExecuteUpdate`, **then** load the user. A wrong code calls `AccessFailedAsync` and commits. A right code renews the security stamp, resets the failed count and stores the refresh record. Check every `IdentityResult`; send email after commit. A Key Vault failure rolls back and counts nothing.
- The password step no longer resets the failed count for two-factor users, and change password does not reset it either: whoever knows the password could otherwise clear the count and keep guessing codes. Turn off and new codes reset it after full success.
- Audit: `ApplicationUser` changes are already audited; `IdentityUserToken` stays out of auditing. Password, app code, recovery code (in and out), challenge, shared key and `otpauth` URI are `[PrivateData]`. A recovery-code sign-in must be visible in the API audit record without any private value. A successful two-factor sign-in now writes a redacted `ApplicationUser` audit record.
- `GetUser` reads `TwoFactorEnabled`; it stays out of `UserAccountVersion`.
- No migration. Before release, check that no user already has `two_factor_enabled` set or rows under `[AspNetUserStore]` (not checked: the database server was unavailable; goes in the pull request notes).

### Shared pieces

Contracts (`Neba.Api.Contracts`, shared with the website):
- Create `Security/AuthenticationMethods.cs`: claim type `amr`, the inbound type the bearer scheme maps it to, values `pwd`, `otp`, `mfa`.
- Create `Security/Authorization/MfaRequirement.cs` and `MfaAuthorizationHandler.cs`: succeeds on an `mfa` value under either claim type.
- Edit `Security/Authorization/PermissionPolicyProvider.cs`: `MfaPermission:{value}` resolves to signed in, `PermissionRequirement` and `MfaRequirement`.
- Edit `Security/Permission.cs`: `MfaPolicyName` beside `PolicyName`. No new permission.
- Add `SignedInWithTwoFactor` beside the permission claim extensions, so the handler, the website and #298 read it one way.

`Neba.Api/Security`:
- `JwtTokenService.CreateTokenPair(user, roles, permissions, authenticationMethods)`, required argument; one `amr` claim per value. `CallerClaimsExtensions` reads the caller's methods.
- The bearer scheme (`MapInboundClaims = true`) renames `amr` to `http://schemas.microsoft.com/claims/authnmethodsreferences`, while the website reads the raw payload and keeps `amr` (checked with JwtBearer 10.0.15). Do not turn mapping off: `NameIdentifier` and roles rely on it.
- `Domain/SessionAuthenticationMethods.cs`: the one rule "keep `mfa` only if the caller had it and `TwoFactorEnabled` is true" (change password, new recovery codes).
- `SecurityConfiguration`: register the store, both token providers, `MfaAuthorizationHandler` and the helpers below; forward to the cookie scheme only when the path starts with `/background-jobs` (same constant as the query-token fallback).
- Helpers in `Security/TwoFactor/`, no interfaces:
  - `LockedUserTransaction`: execution strategy, clear tracker, begin, lock row, load user, commit including counted failures. Shared by code step, confirm, turn off, new codes and reset.
  - `SecondFactorVerifier`: normalize, check app or recovery code, count a failure, report lockout. Shared by code step, turn off and new codes.
  - `TwoFactorRemover`: delete key, recovery codes and used codes (Identity's disable keeps them). Shared by turn off and reset.
  - `TwoFactorNotifier`: the five emails, one best-effort send and log.
- `SessionStarter`: roles, permissions, token pair and stored refresh record for the four new use cases that start a session. `IdentityResultExtensions.EnsureSucceeded`, `TwoFactorResultSender` and `TwoFactorRequestRules` carry the shared result check, error-to-status mapping and validator rules.
- A code that is empty once spaces and hyphens are stripped counts as an ordinary wrong code (Identity's redeem throws on an empty string).
- The loser of two parallel spends of one recovery code gets 401, not 422: the winner's new security stamp voids every challenge for that user.
- The step-two limit is applied with `RequireOwnRateLimiting`, so it takes effect over the endpoint group's `public` policy. A real-host 429 test must prove it.

### Sign-in

- **Step one**, `POST /security/login` (route unchanged). Only after a correct password, branch on `TwoFactorEnabled`: on, return `userId` and `twoFactorChallenge` and no tokens; off, tokens with `["pwd"]`. Codes 200, 400, 401 (every failure, including locked); drop the declared 422 it never sends. Add the `no-store` pre-processor.
- `LoginResponse` stays flat: `userId` required; `accessToken`, `refreshToken`, `expiresAt`, `email`, `twoFactorChallenge` optional (not just nullable: the API omits nulls and a missing required member fails to deserialize).
- **Step two**, `POST /security/login/two-factor` (`Security/TwoFactor/SignInWithTwoFactor/`), anonymous. Request `userId`, `challenge`, `code`, `isRecoveryCode`; response `accessToken`, `refreshToken`, `expiresAt`, `userId`, `email`. Order: lock, load, verify challenge, check lockout, verify code; on success renew the stamp, reset the count, store the refresh record with `["pwd","otp","mfa"]`, commit; then email if a recovery code was used.

| Status | Meaning | Website |
| --- | --- | --- |
| 200 | Signed in | Continue to the return address |
| 400 | Missing or over-long field | Field message |
| 401 | Challenge invalid, expired or spent; unknown user; two-factor changed | Back to step one |
| 409 | Locked, including the wrong code that causes the lock | Back to step one with the lockout message |
| 422 | Wrong or used code | Stay and retry |
| 429 | Rate limit | Stay and wait |
| 500 | Key Vault down on an app code (thrown, not caught) | Stay, offer a recovery code |

- A wrong code is never 401: `BearerTokenHandler` retries a 401, which would count two failures. A bad challenge is judged before lockout, so lock state shows only to someone who proved the password.
- Rate limit policy `two-factor-sign-in`, per `RemoteIpAddress`, no queue: `RateLimiting:TwoFactorSignInPermitLimit` (10) and `TwoFactorSignInWindowSeconds` (300), added to `appsettings.json`. Apply it with `RequireOwnRateLimiting` (see the code): a plain `RequireRateLimiting` on a grouped endpoint does not take effect. The website's `ClientIpForwardingHandler` sends the visitor address, so the call must go through `ISecurityApi`.

### Own account (`Security/TwoFactor/`, policy `Authenticated`, user ID from the token, all `no-store`)

| Use case | Verb and route | Request | Success | Other codes | New token pair |
| --- | --- | --- | --- | --- | --- |
| `GetTwoFactorStatus` | GET `/security/me/two-factor` | none | 200 `isEnabled`, `recoveryCodesRemaining` | 401 | No. No Key Vault call |
| `StartTwoFactorSetup` | POST `/security/me/two-factor/authenticator-key` | `password` | 200 `sharedKey`, `authenticatorUri` (issuer `BowlNEBA`) | 400, 401, 409 already on or locked, 422 | No. A new pending key each time |
| `ConfirmTwoFactorSetup` | PUT `/security/me/two-factor` | `code` | 200 `recoveryCodes` and token pair | 400, 401, 409 already on, no pending key or locked, 422 | Yes, `["pwd"]`: other sessions end; no `mfa` until a two-step sign-in |
| `ReplaceRecoveryCodes` | POST `/security/me/two-factor/recovery-codes` | `password`, `code`, `isRecoveryCode` | 200 `recoveryCodes` and token pair | 400, 401, 409 not on or locked, 422 | Yes; keeps the caller's methods, never adds `mfa` |
| `TurnOffTwoFactor` | DELETE `/security/me/two-factor` (body) | `password`, `code`, `isRecoveryCode` | 200 token pair; **204 if already off** | 400, 401, 409 locked, 422 | Yes, `["pwd"]` |

Changed in review: each two-factor request wraps its fields in one input (`signIn`, `setup`, `confirmation` or `proof`).

- Password checks use `CheckPasswordSignInAsync(lockoutOnFailure: true)` inside the locked transaction; the failed count resets only after password and code both pass. A wrong setup code also counts toward lockout.
- 422 errors name the field (`password` or `code`). The API makes no QR image.
- A recovery code used for new codes or turn off sends both the change email and the recovery-code email.
- `ChangePassword` passes the caller's methods, applies the keep-`mfa` rule and leaves the failed count alone for a two-factor user. `RefreshTokenCommandHandler` copies methods from the stored record into the JWT and the new record, never from the request.

### Staff reset (`Security/TwoFactor/ResetTwoFactor/`)

- `DELETE /security/users/{userId}/two-factor`, `Permissions.EditUser.PolicyName`.
- Own account 403. Lock and load; unknown user 204; target is Admin and caller is not, 403 (both roles read from the store, so a demotion applies at once); already off 204 with no email, alert or session change. Otherwise remove key and codes, disable, remove the refresh record, commit; then email the owner, post the alert, log, count.
- Codes 204, 400, 401, 403.
- Alert: `IDiscordNotifier` (API log channel), Warning, target and caller user IDs only. It swallows and logs failures.
- `GetUser` (`UserDetailDto`, `UserDetailResponse`) gains required `twoFactorEnabled`, outside `UserAccountVersion`. `GetCurrentUser` is unchanged: "this session used a code" is the `amr` claim.

### The gate

- An endpoint declares `Policies(Permissions.X.MfaPolicyName)`. It reads claims only: 401 without a token, 403 without either requirement. The website tells the two apart from its own token, so no special problem code.
- `MfaAuthorizationHandler` is registered in the API and in the website's `AccountConfiguration`. `SecurityClaimsBuilder` must copy `amr` into the cookie; older cookies read as no two-factor.
- Stored permission denials need nothing extra: denied permissions are absent from the token.
- Tested on an endpoint class in the test project, hosted by a real-JWT host like `SecurityApiHost`. Nothing test-only ships.
- For #298 and #299 this ticket exposes only `SignedInWithTwoFactor` and the caller-methods reader. Saving proof of two-factor on a filing is their work.
- **Accepted limit:** the gate reads only the token, so an access token with `mfa` still passes for up to 15 minutes after turn off or reset.

### Contracts and errors

- New folders under `Neba.Api.Contracts/Security/`: `SignInWithTwoFactor`, `GetTwoFactorStatus`, `StartTwoFactorSetup`, `ConfirmTwoFactorSetup`, `ReplaceRecoveryCodes`, `TurnOffTwoFactor`, `ResetTwoFactor`. `ISecurityApi` gains one method for each (`TurnOffTwoFactorAsync` is `[Delete]` with `[Body]`).
- `[PrivateData]`: password, code, challenge, `twoFactorChallenge`, `sharedKey`, `authenticatorUri`, `recoveryCodes`, tokens. `[PersonalData]`: email. Unmarked: `userId`, `isRecoveryCode`, `isEnabled`, counts. A recovery-code sign-in shows in the audit record through `isRecoveryCode`.
- Validators check shape only: `userId` ULID, required fields, maximum lengths. Handlers strip spaces and `-`.
- Errors: `TwoFactor.InvalidChallenge` (Unauthorized), `LockedOut`, `AlreadyOn`, `NoPendingKey`, `NotOn` (Conflict), `IncorrectCode`, `IncorrectPassword` (Validation), `UserNotFound` (NotFound, sent as 401), `ResetTwoFactor.OwnAccount` and `ResetTwoFactor.AdminOnly` (Forbidden). Shared ones in `Security/TwoFactor/TwoFactorErrors.cs`.
- Each new endpoint gets a summary; update `LoginSummary`, `ChangePasswordSummary`, `RefreshTokenSummary`, `GetUserSummary`.

### Emails, logs, metrics, docs

- `Security/Emails/`: turned on, turned off, recovery codes replaced, recovery code used (may state codes left), reset by staff. Inline, best effort, after commit with `CancellationToken.None`. No secrets.
- Logs carry user IDs, action and outcome only.
- Metrics in `SecurityMetrics`: `neba.security.two_factor.sign_in.count` (`result`, `method`) and `neba.security.two_factor.change.count` (`action`, `result`).
- `docs/policies/README.md`: extend the `Authenticated` row, add `Permission:System.EditUser` and `MfaPermission:{value}` (with `docs/policies/mfa-permission.md`).
- `docs/ubiquitous-language.md`: add Two-Factor Sign-In, Authenticator Key, Recovery Code, Sign-In Challenge, Authentication Methods, Two-Factor Session, Two-Factor Reset; update Token Pair, Stored Refresh Token (it lists `Hash`; the code has `Slots`) and Application User.

### Rollout and plan-versus-code notes

- Deploy window: old web with new API works for people without two-factor and fails closed for people with it. New web with old API: sign-in works, two-factor routes 404, and Edit User fails to read the new field.
- **An API rollback or old replica after people turn two-factor on lets a password alone sign them in.** Put this in the PR and rollback notes.
- There is one refresh record per user, so "ends other sessions" means replacing it.
- Starting setup, turning on or off and a reset also renew the security stamp, so they void unused reset and invite links too.
- `FeatureBoundaryTests` scans only `Neba.Api.Features`, so use-case independence under `Neba.Api.Security` is kept by hand.
- Check before release: the API sees the real visitor address in a deployed environment (otherwise all visitors share one rate-limit bucket).

### How to read the code

- Each **new file** is shown whole. Write it with no trailing newline (`dotnet format` enforces this for `.cs`).
- Each **changed file** is a unified diff against commit `af05c38b`. Apply it by hand, or save the block to a file and run `git apply --recount`.
- This code was built together on 2026-12-04 in a throwaway copy: full solution with no warnings. `Neba.Api.Tests` ran 7385 tests with one failure from test-host setup (fixed under Tests, then that component rerun); `Neba.Website.Tests` passed 3546. A temporary real-host test covered turn on, both kinds of two-step sign-in, replay refusal, parallel spends and parallel wrong codes. Turn off, new codes and staff reset were exercised only against Identity's default store with stubs.
- Local development keys are not in this file. Generate fresh ones (never copy the `BowlerPii` values):

```sh
# command 1: LocalPrivateKey
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 | openssl pkcs8 -topk8 -nocrypt -outform DER | openssl base64 -A
# command 2: HashKey
openssl rand -base64 32
```

- `.github/scripts/check-hash-key.test.sh` also gains, before its final `[[ "$failures" -eq 0 ]]` line:

```bash
AUTHENTICATOR_HASH_KEY="$(key_of 32)" "$script" AUTHENTICATOR_HASH_KEY > /dev/null 2>&1 \
  || fail "named variable: expected success"
if BOWLER_PII_HASH_KEY="$(key_of 32)" AUTHENTICATOR_HASH_KEY="" "$script" AUTHENTICATOR_HASH_KEY > /dev/null 2>&1; then
  fail "named variable is empty: expected failure"
fi
```

### Code: key, configuration, AppHost and CI

#### `.github/scripts/check-hash-key.sh` (change)

```diff
diff --git a/.github/scripts/check-hash-key.sh b/.github/scripts/check-hash-key.sh
index 17a08161..9b9ac825 100755
--- a/.github/scripts/check-hash-key.sh
+++ b/.github/scripts/check-hash-key.sh
@@ -1,13 +1,15 @@
 #!/usr/bin/env bash
-# Checks that BOWLER_PII_HASH_KEY is Base64 of at least 32 bytes, as the api requires at startup.
+# Checks that the hash key in the named environment variable (default BOWLER_PII_HASH_KEY) is Base64 of at
+# least 32 bytes, as the api requires at startup.
 # A bad key would otherwise fail only when the new api starts, after any migrations have run.
 # Never prints the value.
 set -euo pipefail
 
-python3 -I - <<'PY'
+python3 -I - "${1:-BOWLER_PII_HASH_KEY}" <<'PY'
 import base64, binascii, os, sys
 
-value = "".join(os.environ.get("BOWLER_PII_HASH_KEY", "").split())
+name = sys.argv[1]
+value = "".join(os.environ.get(name, "").split())
 
 try:
     length = len(base64.b64decode(value, validate=True))
@@ -15,8 +17,8 @@ except (binascii.Error, ValueError):
     length = 0
 
 if length < 32:
-    print("::error::BOWLER_PII_HASH_KEY must be Base64 of at least 32 bytes.", file=sys.stderr)
+    print(f"::error::{name} must be Base64 of at least 32 bytes.", file=sys.stderr)
     sys.exit(1)
 
-print("The bowler PII hash key is well formed.")
+print(f"{name} is well formed.")
 PY
```

#### `.github/workflows/cd.yml` (change)

```diff
diff --git a/.github/workflows/cd.yml b/.github/workflows/cd.yml
index eb7a2685..b5794f90 100644
--- a/.github/workflows/cd.yml
+++ b/.github/workflows/cd.yml
@@ -59,6 +59,11 @@ jobs:
           BOWLER_PII_HASH_KEY: ${{ secrets.BOWLER_PII_HASH_KEY }}
         run: .github/scripts/check-hash-key.sh
 
+      - name: Check the authenticator hash key
+        env:
+          AUTHENTICATOR_HASH_KEY: ${{ secrets.AUTHENTICATOR_HASH_KEY }}
+        run: .github/scripts/check-hash-key.sh AUTHENTICATOR_HASH_KEY
+
       - name: Check the legacy SSN passphrase
         env:
           LEGACY_SSN_PASSPHRASE: ${{ secrets.LEGACY_SSN_PASSPHRASE }}
@@ -119,6 +124,7 @@ jobs:
           Parameters__discordManualInterventionWebhookUrl: ${{ secrets.DISCORD_MANUAL_INTERVENTION_WEBHOOK_URL }}
           Parameters__discordNewsWebhookUrl: ${{ secrets.DISCORD_NEWS_WEBHOOK_URL }}
           Parameters__bowlerPiiHashKey: ${{ secrets.BOWLER_PII_HASH_KEY }}
+          Parameters__authenticatorHashKey: ${{ secrets.AUTHENTICATOR_HASH_KEY }}
           Parameters__legacySsnPassphrase: ${{ secrets.LEGACY_SSN_PASSPHRASE }}
           Parameters__legacyWriteUsername: ${{ secrets.LEGACY_DB_WEBSITE_USERNAME }}
           Parameters__legacyWritePassword: ${{ secrets.LEGACY_DB_WEBSITE_PASSWORD }}
```

#### `.github/workflows/hotfix.yml` (change)

```diff
diff --git a/.github/workflows/hotfix.yml b/.github/workflows/hotfix.yml
index c48ae2ee..6daedc6d 100644
--- a/.github/workflows/hotfix.yml
+++ b/.github/workflows/hotfix.yml
@@ -207,6 +207,11 @@ jobs:
           BOWLER_PII_HASH_KEY: ${{ secrets.BOWLER_PII_HASH_KEY }}
         run: .github/scripts/check-hash-key.sh
 
+      - name: Check the authenticator hash key
+        env:
+          AUTHENTICATOR_HASH_KEY: ${{ secrets.AUTHENTICATOR_HASH_KEY }}
+        run: .github/scripts/check-hash-key.sh AUTHENTICATOR_HASH_KEY
+
       - name: Check the legacy SSN passphrase
         env:
           LEGACY_SSN_PASSPHRASE: ${{ secrets.LEGACY_SSN_PASSPHRASE }}
@@ -263,6 +268,7 @@ jobs:
           Parameters__discordManualInterventionWebhookUrl: ${{ secrets.DISCORD_MANUAL_INTERVENTION_WEBHOOK_URL }}
           Parameters__discordNewsWebhookUrl: ${{ secrets.DISCORD_NEWS_WEBHOOK_URL }}
           Parameters__bowlerPiiHashKey: ${{ secrets.BOWLER_PII_HASH_KEY }}
+          Parameters__authenticatorHashKey: ${{ secrets.AUTHENTICATOR_HASH_KEY }}
           Parameters__legacySsnPassphrase: ${{ secrets.LEGACY_SSN_PASSPHRASE }}
           Parameters__legacyWriteUsername: ${{ secrets.LEGACY_DB_WEBSITE_USERNAME }}
           Parameters__legacyWritePassword: ${{ secrets.LEGACY_DB_WEBSITE_PASSWORD }}
```

#### `.github/workflows/staging.yml` (change)

```diff
diff --git a/.github/workflows/staging.yml b/.github/workflows/staging.yml
index 3ff9b464..8866b331 100644
--- a/.github/workflows/staging.yml
+++ b/.github/workflows/staging.yml
@@ -98,6 +98,11 @@ jobs:
           BOWLER_PII_HASH_KEY: ${{ secrets.BOWLER_PII_HASH_KEY }}
         run: .github/scripts/check-hash-key.sh
 
+      - name: Check the authenticator hash key
+        env:
+          AUTHENTICATOR_HASH_KEY: ${{ secrets.AUTHENTICATOR_HASH_KEY }}
+        run: .github/scripts/check-hash-key.sh AUTHENTICATOR_HASH_KEY
+
       - name: Check the legacy SSN passphrase
         env:
           LEGACY_SSN_PASSPHRASE: ${{ secrets.LEGACY_SSN_PASSPHRASE }}
@@ -151,6 +156,7 @@ jobs:
           Parameters__discordManualInterventionWebhookUrl: ${{ secrets.DISCORD_MANUAL_INTERVENTION_WEBHOOK_URL }}
           Parameters__discordNewsWebhookUrl: ${{ secrets.DISCORD_NEWS_WEBHOOK_URL }}
           Parameters__bowlerPiiHashKey: ${{ secrets.BOWLER_PII_HASH_KEY }}
+          Parameters__authenticatorHashKey: ${{ secrets.AUTHENTICATOR_HASH_KEY }}
           Parameters__legacySsnPassphrase: ${{ secrets.LEGACY_SSN_PASSPHRASE }}
           Parameters__legacyWriteUsername: ${{ secrets.LEGACY_DB_WEBSITE_USERNAME }}
           Parameters__legacyWritePassword: ${{ secrets.LEGACY_DB_WEBSITE_PASSWORD }}
```

#### `docs/learnings/aspire-deploy.md` (change)

```diff
diff --git a/docs/learnings/aspire-deploy.md b/docs/learnings/aspire-deploy.md
index 65eac45d..6c5e8d5e 100644
--- a/docs/learnings/aspire-deploy.md
+++ b/docs/learnings/aspire-deploy.md
@@ -27,6 +27,7 @@ Every deploy-time value is an Aspire parameter, set by a `Parameters__<name>` en
 | `webCertificateName`, `apiCertificateName`, `webWwwCertificateName` | `AZURE_*_CERTIFICATE_NAME` | Optional. Empty binds the hostname without a certificate. |
 | Ten secret parameters | GitHub secrets (Production or Staging environment) | See the table in the AppHost; Key Vault secret names are unchanged. |
 | `bowlerPiiHashKey`, `legacySsnPassphrase` | `BOWLER_PII_HASH_KEY`, `LEGACY_SSN_PASSPHRASE` | Written to `piivault`, which only `api` references (ADR-0011). The hash key is 32 random bytes in Base64; staging has its own. Never change it once hashes are stored. The passphrase holds no whitespace; the workflows check both. |
+| `authenticatorHashKey` | `AUTHENTICATOR_HASH_KEY` | Written to `piivault`. 32 random bytes in Base64; staging has its own. Never change it once recovery codes exist. |
 | `legacyWriteUsername`, `legacyWritePassword` | `LEGACY_DB_WEBSITE_USERNAME`, `LEGACY_DB_WEBSITE_PASSWORD` | Written to `piivault`. The login that writes bowler addresses to the Software; it must differ from the user in `LEGACY_DB_CONNECTION_STRING`, or the api fails at startup. Run the grant script on the database first. |
 
 A required parameter rejects an empty value, so a blank secret stops the deploy before it reaches Azure.
```

#### `src/Neba.Api/Encryption/AuthenticatorSecrets.cs` (new)

```csharp
namespace Neba.Api.Encryption;

/// <summary>
/// The key for two-factor sign-in: authenticator keys, and the hashes of recovery codes and used codes.
/// </summary>
internal sealed class AuthenticatorSecrets : IEncryptionKey
{
    public static string Name => "AuthenticatorSecrets";
}
```

#### `src/Neba.Api/Encryption/EncryptionConfiguration.cs` (change)

```diff
diff --git a/src/Neba.Api/Encryption/EncryptionConfiguration.cs b/src/Neba.Api/Encryption/EncryptionConfiguration.cs
index 023265e8..53997c53 100644
--- a/src/Neba.Api/Encryption/EncryptionConfiguration.cs
+++ b/src/Neba.Api/Encryption/EncryptionConfiguration.cs
@@ -18,6 +18,7 @@ internal static class EncryptionConfiguration
                 ServiceDescriptor.Singleton<IValidateOptions<EncryptionKeySettings>, EncryptionKeySettingsValidator>());
 
             builder.AddEncryptionKey<BowlerPii>();
+            builder.AddEncryptionKey<AuthenticatorSecrets>();
 
             return builder;
         }
```

#### `src/Neba.Api/appsettings.Development.json` (change)

Add above the `// Fake.` comment, under the existing "DEVELOPMENT ONLY" block:

```jsonc
  "Encryption:Keys:AuthenticatorSecrets:LocalPrivateKey": "<output of command 1>",
  "Encryption:Keys:AuthenticatorSecrets:HashKey": "<output of command 2>",

```

#### `src/Neba.AppHost/AppHost.cs` (change)

```diff
diff --git a/src/Neba.AppHost/AppHost.cs b/src/Neba.AppHost/AppHost.cs
index af664279..92a2eafd 100644
--- a/src/Neba.AppHost/AppHost.cs
+++ b/src/Neba.AppHost/AppHost.cs
@@ -196,6 +196,7 @@ if (builder.ExecutionContext.IsPublishMode)
     (string SecretName, string ParameterName)[] piiSecrets =
     [
         ("Encryption--Keys--BowlerPii--HashKey", "bowlerPiiHashKey"),
+        ("Encryption--Keys--AuthenticatorSecrets--HashKey", "authenticatorHashKey"),
         ("Legacy--SsnPassphrase", "legacySsnPassphrase"),
         // The login that writes to the Software's database. Only api may read it.
         ("Legacy--WriteUsername", "legacyWriteUsername"),
@@ -207,8 +208,14 @@ if (builder.ExecutionContext.IsPublishMode)
         piiVault.AddSecret($"{parameterName}Secret", secretName, builder.AddParameter(parameterName, secret: true).Resource);
     }
 
-    var bowlerPiiKey = builder.AddBicepTemplate("bowlerpiikey", "bowlerpii-key.bicep")
-        .WithParameter(keyVaultNameParameter, piiVault.Resource.NameOutputReference);
+    // One wrapping key per data boundary (ADR-0011). A key name here is a key in the vault: never change it.
+    IResourceBuilder<AzureBicepResource> AddPiiKey(string resourceName, string keyName)
+        => builder.AddBicepTemplate(resourceName, "pii-key.bicep")
+            .WithParameter(keyVaultNameParameter, piiVault.Resource.NameOutputReference)
+            .WithParameter("keyName", keyName);
+
+    var bowlerPiiKey = AddPiiKey("bowlerpiikey", "bowlerpii-key");
+    var authenticatorKey = AddPiiKey("authenticatorkey", "authenticator-key");
 
     // Only piivault is audited: it guards the keys for sensitive data.
     builder.AddBicepTemplate("piivaultaudit", "piivault-audit.bicep")
@@ -276,7 +283,9 @@ if (builder.ExecutionContext.IsPublishMode)
         .WithReference(piiVault)
         // Crypto Service Encryption User reads, wraps and unwraps; Crypto User could also change keys.
         .WithRoleAssignments(piiVault, KeyVaultBuiltInRole.KeyVaultSecretsUser, KeyVaultBuiltInRole.KeyVaultCryptoServiceEncryptionUser)
-        .WithEnvironment("Encryption__Keys__BowlerPii__KeyVaultKeyUri", bowlerPiiKey.GetOutput("keyUriWithVersion"));
+        .WithEnvironment("Encryption__Keys__BowlerPii__KeyVaultKeyUri", bowlerPiiKey.GetOutput("keyUriWithVersion"))
+        .WithEnvironment(
+            "Encryption__Keys__AuthenticatorSecrets__KeyVaultKeyUri", authenticatorKey.GetOutput("keyUriWithVersion"));
 
     // No Aspire.Hosting.Azure.Maps / Azure.Provisioning.Maps package exists, so the Maps
     // account is provisioned via a handwritten Bicep template. The website uses the subscription
```

#### `src/Neba.AppHost/bowlerpii-key.bicep` becomes `src/Neba.AppHost/pii-key.bicep` (use `git mv`)

```diff
diff --git a/src/Neba.AppHost/bowlerpii-key.bicep b/src/Neba.AppHost/pii-key.bicep
similarity index 72%
rename from src/Neba.AppHost/bowlerpii-key.bicep
rename to src/Neba.AppHost/pii-key.bicep
index 186b1771..ae047421 100644
--- a/src/Neba.AppHost/bowlerpii-key.bicep
+++ b/src/Neba.AppHost/pii-key.bicep
@@ -1,8 +1,8 @@
-@description('Name of the existing Key Vault to create the bowler PII key in.')
+@description('Name of the existing Key Vault to create the key in.')
 param keyVaultName string
 
-@description('Name of the RSA key that wraps the per-value AES keys for bowler PII.')
-param keyName string = 'bowlerpii-key'
+@description('Name of the RSA key that wraps the per-value AES keys of one data boundary.')
+param keyName string
 
 @description('Aspire passes this to every Bicep module, so the deploy fails without it. The key takes its region from the vault.')
 param location string = resourceGroup().location
@@ -15,7 +15,7 @@ resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
 // User on this vault, granted in AppHost.cs). A deploy does not add a version to an existing key;
 // rotation is manual.
 // Keep old versions enabled: each encrypted value names the version that decrypts it.
-resource bowlerPiiKey 'Microsoft.KeyVault/vaults/keys@2023-07-01' = {
+resource piiKey 'Microsoft.KeyVault/vaults/keys@2023-07-01' = {
   parent: keyVault
   name: keyName
   properties: {
@@ -28,6 +28,6 @@ resource bowlerPiiKey 'Microsoft.KeyVault/vaults/keys@2023-07-01' = {
   }
 }
 
-output keyUriWithVersion string = bowlerPiiKey.properties.keyUriWithVersion
+output keyUriWithVersion string = piiKey.properties.keyUriWithVersion
 // Uses the parameter, so analyzers do not report it as unused.
-output deploymentLocation string = location
+output deploymentLocation string = location
\ No newline at end of file
```

### Code: Identity store, token providers and refresh record

#### `src/Neba.Api/Security/Domain/EncryptedTwoFactorUserStore.cs` (new)

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Encryption;

namespace Neba.Api.Security.Domain;

/// <summary>
/// Identity's user store, except that the authenticator key is stored encrypted and recovery codes are stored
/// hashed. Identity's own store keeps both in plain text.
/// </summary>
internal sealed class EncryptedTwoFactorUserStore(
    SecurityDbContext context,
    IEncryptor<AuthenticatorSecrets> encryptor,
    IHasher<AuthenticatorSecrets> hasher,
    IdentityErrorDescriber? describer = null)
    : UserStore<ApplicationUser, ApplicationRole, SecurityDbContext, Ulid>(context, describer)
{
    private const char RecoveryCodeSeparator = ';';

    public override async Task SetAuthenticatorKeyAsync(ApplicationUser user, string key, CancellationToken cancellationToken)
    {
        var encrypted = await encryptor.EncryptAsync(key, cancellationToken);

        await base.SetAuthenticatorKeyAsync(user, encrypted.Value, cancellationToken);
    }

    public override async Task<string?> GetAuthenticatorKeyAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var stored = await base.GetAuthenticatorKeyAsync(user, cancellationToken);

        return stored is null
            ? null
            : await encryptor.DecryptAsync(new Encrypted<AuthenticatorSecrets>(stored), cancellationToken);
    }

    public override Task ReplaceCodesAsync(ApplicationUser user, IEnumerable<string> recoveryCodes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(recoveryCodes);

        var hashes = recoveryCodes.Select(code => HashRecoveryCode(user, code)).ToList();

        return base.ReplaceCodesAsync(user, hashes, cancellationToken);
    }

    // Does not call base.RedeemCodeAsync: it writes the remaining codes through the ReplaceCodesAsync override
    // above, which would hash the hashes again.
    public override async Task<bool> RedeemCodeAsync(ApplicationUser user, string code, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentException.ThrowIfNullOrEmpty(code);

        var stored = await GetTokenAsync(
            user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.RecoveryCodesName, cancellationToken);

        var hashes = (stored ?? string.Empty)
            .Split(RecoveryCodeSeparator, StringSplitOptions.RemoveEmptyEntries)
            .ToList();

        if (!hashes.Remove(HashRecoveryCode(user, code)))
        {
            return false;
        }

        // Not saved here. UserManager saves this edit together with the user, guarded by ConcurrencyStamp.
        await base.ReplaceCodesAsync(user, hashes, cancellationToken);

        return true;
    }

    // The user ID is part of the input, so one user's hash matches nothing for another.
    private string HashRecoveryCode(ApplicationUser user, string code)
    {
        var normalized = string.Concat(code.Where(c => c != '-' && !char.IsWhiteSpace(c))).ToUpperInvariant();

        return hasher.Hash($"{user.Id}:recovery:{normalized}").Value;
    }
}
```

#### `src/Neba.Api/Security/Domain/RefreshTokenStore.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/Domain/RefreshTokenStore.cs b/src/Neba.Api/Security/Domain/RefreshTokenStore.cs
index 253115a4..5dc6d5dc 100644
--- a/src/Neba.Api/Security/Domain/RefreshTokenStore.cs
+++ b/src/Neba.Api/Security/Domain/RefreshTokenStore.cs
@@ -28,12 +28,14 @@ internal static class RefreshTokenStore
         UserManager<ApplicationUser> userManager,
         ApplicationUser user,
         string rawToken,
+        IReadOnlyList<string> authenticationMethods,
         TimeProvider timeProvider)
     {
         var stored = new StoredRefreshToken
         {
             Slots = [new TokenSlot { Hash = ComputeHash(rawToken), GracedUntil = null }],
-            IssuedAt = timeProvider.GetUtcNow()
+            IssuedAt = timeProvider.GetUtcNow(),
+            AuthenticationMethods = authenticationMethods
         };
 
         var result = await userManager.SetAuthenticationTokenAsync(user, Provider, Name, JsonSerializer.Serialize(stored));
```

#### `src/Neba.Api/Security/Domain/SessionAuthenticationMethods.cs` (new)

```csharp
using Neba.Api.Contracts.Security;

namespace Neba.Api.Security.Domain;

/// <summary>Decides the authentication methods of a token pair that continues the caller's session.</summary>
internal static class SessionAuthenticationMethods
{
    /// <summary>
    /// Keeps two-factor only when the caller's session had it and two-factor sign-in is still on. Never adds it.
    /// </summary>
    public static IReadOnlyList<string> Continue(IReadOnlyCollection<string> callerMethods, bool twoFactorEnabled)
        => twoFactorEnabled && callerMethods.Contains(AuthenticationMethods.MultiFactor, StringComparer.Ordinal)
            ? AuthenticationMethods.TwoFactor
            : AuthenticationMethods.PasswordOnly;
}
```

#### `src/Neba.Api/Security/Domain/StoredRefreshToken.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/Domain/StoredRefreshToken.cs b/src/Neba.Api/Security/Domain/StoredRefreshToken.cs
index 1f92814a..25d70212 100644
--- a/src/Neba.Api/Security/Domain/StoredRefreshToken.cs
+++ b/src/Neba.Api/Security/Domain/StoredRefreshToken.cs
@@ -1,3 +1,7 @@
+using System.Diagnostics.CodeAnalysis;
+
+using Methods = Neba.Api.Contracts.Security.AuthenticationMethods;
+
 namespace Neba.Api.Security.Domain;
 
 /// <summary>
@@ -11,6 +15,17 @@ public sealed record StoredRefreshToken
 
     /// <summary>Gets the time of the most recent successful redemption.</summary>
     public required DateTimeOffset IssuedAt { get; init; }
+
+    /// <summary>
+    /// Gets how the session signed in. Set at sign-in and copied on every refresh. A record stored without it,
+    /// or with null, reads as password only.
+    /// </summary>
+    [AllowNull]
+    public IReadOnlyList<string> AuthenticationMethods
+    {
+        get;
+        init => field = value ?? Methods.PasswordOnly;
+    } = Methods.PasswordOnly;
 }
 
 /// <summary>
```

#### `src/Neba.Api/Security/Domain/TwoFactorTokens.cs` (new)

```csharp
namespace Neba.Api.Security.Domain;

/// <summary>
/// The names of the <c>AspNetUserTokens</c> rows that hold two-factor data.
/// </summary>
internal static class TwoFactorTokens
{
    // Identity keeps these three names private in UserStoreBase. A test pins them.
    public const string IdentityLoginProvider = "[AspNetUserStore]";
    public const string AuthenticatorKeyName = "AuthenticatorKey";
    public const string RecoveryCodesName = "RecoveryCodes";

    public const string LoginProvider = "[NebaTwoFactor]";
    public const string UsedCodesName = "UsedCodes";
}
```

#### `src/Neba.Api/Security/SignInChallengeTokenProvider.cs` (new)

```csharp
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

using Neba.Api.Security.Domain;

namespace Neba.Api.Security;

/// <summary>
/// Token provider for the sign-in challenge: proof that a password was right, while the code is still due.
/// Nothing is stored. Renewing the user's security stamp spends it.
/// </summary>
internal sealed class SignInChallengeTokenProvider(
    IDataProtectionProvider dataProtectionProvider,
    IOptions<SignInChallengeTokenProviderOptions> options,
    ILogger<SignInChallengeTokenProvider> logger)
    : DataProtectorTokenProvider<ApplicationUser>(dataProtectionProvider, options, logger)
{
    /// <summary>
    /// The name the provider is registered under.
    /// </summary>
    public const string ProviderName = "SignInChallenge";

    /// <summary>
    /// The purpose to generate and verify a challenge with.
    /// </summary>
    public const string Purpose = "TwoFactorSignIn";
}

/// <summary>
/// Options for <see cref="SignInChallengeTokenProvider"/>. A separate type keeps its lifespan apart from the default provider's.
/// </summary>
#pragma warning disable S2094 // Empty on purpose: a distinct options type is what gives the challenge its own lifespan.
internal sealed class SignInChallengeTokenProviderOptions : DataProtectionTokenProviderOptions;
#pragma warning restore S2094
```

#### `src/Neba.Api/Security/SingleUseAuthenticatorTokenProvider.cs` (new)

```csharp
using System.Globalization;
using System.Text.Json;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Encryption;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security;

/// <summary>
/// Identity's authenticator code check, plus a refusal of any code it has already accepted.
/// </summary>
/// <remarks>
/// <see cref="ValidateAsync"/> saves the user. Callers hold the user row lock and load the user after taking it.
/// </remarks>
internal sealed class SingleUseAuthenticatorTokenProvider(
    IHasher<AuthenticatorSecrets> hasher,
    TimeProvider timeProvider)
    : AuthenticatorTokenProvider<ApplicationUser>
{
    // Longer than the time Identity accepts one code (five steps of 30 seconds).
    private static readonly TimeSpan UsedCodeRetention = TimeSpan.FromMinutes(5);

    // The base reads the key, which would call Key Vault at the password step. The stored row is enough.
    public override async Task<bool> CanGenerateTwoFactorTokenAsync(UserManager<ApplicationUser> manager, ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(manager);

        return await manager.GetAuthenticationTokenAsync(
            user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.AuthenticatorKeyName) is not null;
    }

    public override async Task<bool> ValidateAsync(
        string purpose, string token, UserManager<ApplicationUser> manager, ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(user);

        if (!await base.ValidateAsync(purpose, token, manager, user))
        {
            return false;
        }

        // Parsed as the base parses it: " 012345" and "12345" are one code, so they must give one hash.
        var number = int.Parse(token, NumberStyles.Integer, CultureInfo.CurrentCulture);
        var hash = hasher.Hash(string.Create(CultureInfo.InvariantCulture, $"{user.Id}:totp:{number}")).Value;

        var now = timeProvider.GetUtcNow();
        var recent = (await ReadUsedCodesAsync(manager, user))
            .Where(used => now - used.AcceptedAt < UsedCodeRetention)
            .ToList();

        if (recent.Exists(used => string.Equals(used.Hash, hash, StringComparison.Ordinal)))
        {
            return false;
        }

        recent.Add(new UsedCode(hash, now));

        // Fails when another request saved this user first, so two requests cannot both use the code.
        var saved = await manager.SetAuthenticationTokenAsync(
            user, TwoFactorTokens.LoginProvider, TwoFactorTokens.UsedCodesName, JsonSerializer.Serialize(recent));

        return saved.Succeeded;
    }

    private static async Task<IReadOnlyList<UsedCode>> ReadUsedCodesAsync(
        UserManager<ApplicationUser> manager, ApplicationUser user)
    {
        var json = await manager.GetAuthenticationTokenAsync(
            user, TwoFactorTokens.LoginProvider, TwoFactorTokens.UsedCodesName);

        // A value that cannot be read throws: treating it as empty would let a used code in again.
        return json is null ? [] : JsonSerializer.Deserialize<List<UsedCode>>(json) ?? [];
    }

    private sealed record UsedCode(string Hash, DateTimeOffset AcceptedAt);
}
```

#### `src/Neba.Api/Security/TwoFactorIdentityConfiguration.cs` (new)

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Neba.Api.Security.Domain;

namespace Neba.Api.Security;

/// <summary>
/// Registers what two-factor sign-in changes in Identity. The caller registers the
/// <c>AuthenticatorSecrets</c> encryptor and hasher.
/// </summary>
internal static class TwoFactorIdentityConfiguration
{
    private static readonly TimeSpan SignInChallengeLifespan = TimeSpan.FromMinutes(5);

    extension(IdentityBuilder identity)
    {
        /// <summary>
        /// Call after <c>AddDefaultTokenProviders</c>: the last registration of a provider name wins.
        /// </summary>
        public IdentityBuilder AddTwoFactorSignIn()
        {
            ArgumentNullException.ThrowIfNull(identity);

            identity.Services.TryAddSingleton(TimeProvider.System);

            // A distinct Name gives the challenge its own data-protection purpose.
            identity.Services.Configure<SignInChallengeTokenProviderOptions>(o =>
            {
                o.Name = SignInChallengeTokenProvider.ProviderName;
                o.TokenLifespan = SignInChallengeLifespan;
            });

            return identity
                .AddUserStore<EncryptedTwoFactorUserStore>()
                .AddTokenProvider<SingleUseAuthenticatorTokenProvider>(TokenOptions.DefaultAuthenticatorProvider)
                .AddTokenProvider<SignInChallengeTokenProvider>(SignInChallengeTokenProvider.ProviderName);
        }
    }
}
```

### Code: contracts and the gate

#### `src/Neba.Api.Contracts/Security/AuthenticationMethods.cs` (new)

```csharp
namespace Neba.Api.Contracts.Security;

/// <summary>How a session proved who the user is. Values of the <c>amr</c> claim.</summary>
public static class AuthenticationMethods
{
    /// <summary>The claim type in the access token and the website cookie.</summary>
    public const string ClaimType = "amr";

    /// <summary>The claim type the API's bearer scheme renames <see cref="ClaimType"/> to.</summary>
#pragma warning disable S1075 // A fixed claim type name, not an address.
    public const string MappedClaimType = "http://schemas.microsoft.com/claims/authnmethodsreferences";
#pragma warning restore S1075

    /// <summary>The user gave a password.</summary>
#pragma warning disable S2068 // The registered name of an authentication method, not a credential.
    public const string Password = "pwd";
#pragma warning restore S2068

    /// <summary>The user gave a one-time code: an authenticator app code or a recovery code.</summary>
    public const string OneTimeCode = "otp";

    /// <summary>The user signed in with two factors.</summary>
    public const string MultiFactor = "mfa";

    /// <summary>The methods of a session that signed in with a password only.</summary>
    public static IReadOnlyList<string> PasswordOnly { get; } = [Password];

    /// <summary>The methods of a session that signed in with a password and a code.</summary>
    public static IReadOnlyList<string> TwoFactor { get; } = [Password, OneTimeCode, MultiFactor];
}
```

#### `src/Neba.Api.Contracts/Security/Authorization/MfaAuthorizationHandler.cs` (new)

```csharp
using Microsoft.AspNetCore.Authorization;

namespace Neba.Api.Contracts.Security.Authorization;

/// <summary>
/// Succeeds an <see cref="MfaRequirement"/> when the current user's session signed in with two factors.
/// Reads claims only.
/// </summary>
public sealed class MfaAuthorizationHandler
    : AuthorizationHandler<MfaRequirement>
{
    /// <inheritdoc />
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, MfaRequirement requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);

        if (context.User.SignedInWithTwoFactor)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
```

#### `src/Neba.Api.Contracts/Security/Authorization/MfaRequirement.cs` (new)

```csharp
using Microsoft.AspNetCore.Authorization;

namespace Neba.Api.Contracts.Security.Authorization;

/// <summary>An authorization requirement satisfied when the current session signed in with two factors.</summary>
public sealed class MfaRequirement
    : IAuthorizationRequirement;
```

#### `src/Neba.Api.Contracts/Security/Authorization/PermissionPolicyProvider.cs` (change)

```diff
diff --git a/src/Neba.Api.Contracts/Security/Authorization/PermissionPolicyProvider.cs b/src/Neba.Api.Contracts/Security/Authorization/PermissionPolicyProvider.cs
index 055e87e9..55a48242 100644
--- a/src/Neba.Api.Contracts/Security/Authorization/PermissionPolicyProvider.cs
+++ b/src/Neba.Api.Contracts/Security/Authorization/PermissionPolicyProvider.cs
@@ -5,13 +5,15 @@ namespace Neba.Api.Contracts.Security.Authorization;
 
 /// <summary>
 /// Resolves dynamic <c>"Permission:{value}"</c> policy names to a policy requiring a
-/// <see cref="PermissionRequirement"/>, falling back to <see cref="DefaultAuthorizationPolicyProvider"/>
+/// <see cref="PermissionRequirement"/>, and <c>"MfaPermission:{value}"</c> names to one that also requires an
+/// <see cref="MfaRequirement"/>, falling back to <see cref="DefaultAuthorizationPolicyProvider"/>
 /// for every other policy name.
 /// </summary>
 public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
     : IAuthorizationPolicyProvider
 {
     private const string Prefix = "Permission:";
+    private const string MfaPrefix = "MfaPermission:";
     private readonly DefaultAuthorizationPolicyProvider _fallback = new(options);
 
     /// <inheritdoc />
@@ -19,20 +21,25 @@ public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> opti
     {
         ArgumentNullException.ThrowIfNull(policyName);
 
-        if (!policyName.StartsWith(Prefix, StringComparison.Ordinal))
+        if (policyName.StartsWith(Prefix, StringComparison.Ordinal))
         {
-            return _fallback.GetPolicyAsync(policyName);
+            return Task.FromResult<AuthorizationPolicy?>(RequirePermission(policyName[Prefix.Length..]).Build());
         }
 
-        var permission = policyName[Prefix.Length..];
-        var policy = new AuthorizationPolicyBuilder()
-            .RequireAuthenticatedUser()
-            .AddRequirements(new PermissionRequirement(permission))
-            .Build();
+        if (policyName.StartsWith(MfaPrefix, StringComparison.Ordinal))
+        {
+            return Task.FromResult<AuthorizationPolicy?>(
+                RequirePermission(policyName[MfaPrefix.Length..]).AddRequirements(new MfaRequirement()).Build());
+        }
 
-        return Task.FromResult<AuthorizationPolicy?>(policy);
+        return _fallback.GetPolicyAsync(policyName);
     }
 
+    private static AuthorizationPolicyBuilder RequirePermission(string permission)
+        => new AuthorizationPolicyBuilder()
+            .RequireAuthenticatedUser()
+            .AddRequirements(new PermissionRequirement(permission));
+
     /// <inheritdoc />
     public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
         => _fallback.GetDefaultPolicyAsync();
```

#### `src/Neba.Api.Contracts/Security/ClaimsPrincipalPermissionExtensions.cs` (change)

```diff
diff --git a/src/Neba.Api.Contracts/Security/ClaimsPrincipalPermissionExtensions.cs b/src/Neba.Api.Contracts/Security/ClaimsPrincipalPermissionExtensions.cs
index 3531f7d3..2fd29796 100644
--- a/src/Neba.Api.Contracts/Security/ClaimsPrincipalPermissionExtensions.cs
+++ b/src/Neba.Api.Contracts/Security/ClaimsPrincipalPermissionExtensions.cs
@@ -16,5 +16,18 @@ public static class ClaimsPrincipalPermissionExtensions
         /// <returns>True if the user has any of the specified permissions; otherwise, false.</returns>
         public bool HasAnyPermission(IReadOnlyCollection<Permissions> permissions)
             => permissions.Any(permission => user.HasClaim(Permissions.ClaimType, permission.Value));
+
+        /// <summary>
+        /// The session's authentication methods, from either the token's own claim type or the one the bearer
+        /// scheme renames it to. Empty when the principal carries none.
+        /// </summary>
+        public IReadOnlyList<string> SessionAuthenticationMethodValues()
+            => [.. user.Claims
+                .Where(claim => claim.Type is AuthenticationMethods.ClaimType or AuthenticationMethods.MappedClaimType)
+                .Select(claim => claim.Value)];
+
+        /// <summary>Whether the current session signed in with two factors.</summary>
+        public bool SignedInWithTwoFactor
+            => user.SessionAuthenticationMethodValues().Contains(AuthenticationMethods.MultiFactor, StringComparer.Ordinal);
     }
 }
\ No newline at end of file
```

#### `src/Neba.Api.Contracts/Security/ConfirmTwoFactorSetup/ConfirmTwoFactorSetupRequest.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

/// <summary>Turns two-factor sign-in on with a code from the app.</summary>
public sealed record ConfirmTwoFactorSetupRequest
{
    /// <summary>The code the authenticator app shows.</summary>
    /// <example>123456</example>
    [PrivateData]
    public required string Code { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/ConfirmTwoFactorSetup/ConfirmTwoFactorSetupResponse.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

/// <summary>The recovery codes and the new token pair.</summary>
public sealed record ConfirmTwoFactorSetupResponse
{
    /// <summary>One-time recovery codes. Returned only here.</summary>
    /// <example>["ABCDE-FGHIJ"]</example>
    [PrivateData]
    public required IReadOnlyCollection<string> RecoveryCodes { get; init; }

    /// <summary>The new access token.</summary>
    /// <example>eyJhbGciOiJIUzI1NiJ9...</example>
    [PrivateData]
    public required string AccessToken { get; init; }

    /// <summary>The new refresh token. Every earlier refresh token is revoked.</summary>
    /// <example>abc123...</example>
    [PrivateData]
    public required string RefreshToken { get; init; }

    /// <summary>When the new access token expires.</summary>
    /// <example>2030-01-01T00:00:00+00:00</example>
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>The user's ID (ULID).</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }

    /// <summary>The user's email address.</summary>
    /// <example>director@bowlneba.com</example>
    [PersonalData]
    public required string Email { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/GetTwoFactorStatus/GetTwoFactorStatusResponse.cs` (new)

```csharp
namespace Neba.Api.Contracts.Security.GetTwoFactorStatus;

/// <summary>The signed-in user's two-factor sign-in status.</summary>
public sealed record GetTwoFactorStatusResponse
{
    /// <summary>Whether two-factor sign-in is on.</summary>
    /// <example>true</example>
    public required bool IsEnabled { get; init; }

    /// <summary>How many unused recovery codes are left.</summary>
    /// <example>10</example>
    public required int RecoveryCodesRemaining { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/GetUser/UserDetailResponse.cs` (change)

```diff
diff --git a/src/Neba.Api.Contracts/Security/GetUser/UserDetailResponse.cs b/src/Neba.Api.Contracts/Security/GetUser/UserDetailResponse.cs
index d83cd54c..4a699554 100644
--- a/src/Neba.Api.Contracts/Security/GetUser/UserDetailResponse.cs
+++ b/src/Neba.Api.Contracts/Security/GetUser/UserDetailResponse.cs
@@ -15,6 +15,9 @@ public sealed record UserDetailResponse
     /// <summary>Whether the user has confirmed their email (set their password).</summary>
     public required bool EmailConfirmed { get; init; }
 
+    /// <summary>Whether the user signs in with two factors.</summary>
+    public required bool TwoFactorEnabled { get; init; }
+
     /// <summary>Changes each time the account changes. Send it back with an edit.</summary>
     public required string Version { get; init; }
 
```

#### `src/Neba.Api.Contracts/Security/ISecurityApi.cs` (change)

```diff
diff --git a/src/Neba.Api.Contracts/Security/ISecurityApi.cs b/src/Neba.Api.Contracts/Security/ISecurityApi.cs
index 6d5fb9b4..ab75793c 100644
--- a/src/Neba.Api.Contracts/Security/ISecurityApi.cs
+++ b/src/Neba.Api.Contracts/Security/ISecurityApi.cs
@@ -1,15 +1,21 @@
 using Neba.Api.Contracts.Security.ChangePassword;
+using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;
 using Neba.Api.Contracts.Security.CreateUser;
 using Neba.Api.Contracts.Security.ForgotPassword;
 using Neba.Api.Contracts.Security.GetCurrentUser;
+using Neba.Api.Contracts.Security.GetTwoFactorStatus;
 using Neba.Api.Contracts.Security.GetUser;
 using Neba.Api.Contracts.Security.GetUserCounts;
 using Neba.Api.Contracts.Security.ListRoles;
 using Neba.Api.Contracts.Security.ListUsers;
 using Neba.Api.Contracts.Security.Login;
 using Neba.Api.Contracts.Security.RefreshToken;
+using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;
 using Neba.Api.Contracts.Security.ResetPassword;
 using Neba.Api.Contracts.Security.SetPasswordFromToken;
+using Neba.Api.Contracts.Security.SignInWithTwoFactor;
+using Neba.Api.Contracts.Security.StartTwoFactorSetup;
+using Neba.Api.Contracts.Security.TurnOffTwoFactor;
 using Neba.Api.Contracts.Security.UpdateUser;
 
 using Refit;
@@ -19,10 +25,38 @@ namespace Neba.Api.Contracts.Security;
 /// <summary>Defines the Security API contract for authentication and account management.</summary>
 public interface ISecurityApi
 {
-    /// <summary>Authenticates with email and password, returning a JWT and refresh token.</summary>
+    /// <summary>Checks email and password, returning tokens, or a challenge for a user with two-factor sign-in.</summary>
     [Post("/security/login")]
     Task<IApiResponse<LoginResponse>> LoginAsync([Body] LoginRequest request, CancellationToken cancellationToken = default);
 
+    /// <summary>The second step of a two-factor sign-in. Anonymous.</summary>
+    [Post("/security/login/two-factor")]
+    Task<IApiResponse<SignInWithTwoFactorResponse>> SignInWithTwoFactorAsync([Body] SignInWithTwoFactorRequest request, CancellationToken cancellationToken = default);
+
+    /// <summary>Returns the current user's two-factor sign-in status.</summary>
+    [Get("/security/me/two-factor")]
+    Task<IApiResponse<GetTwoFactorStatusResponse>> GetTwoFactorStatusAsync(CancellationToken cancellationToken = default);
+
+    /// <summary>Creates a pending authenticator key for the current user.</summary>
+    [Post("/security/me/two-factor/authenticator-key")]
+    Task<IApiResponse<StartTwoFactorSetupResponse>> StartTwoFactorSetupAsync([Body] StartTwoFactorSetupRequest request, CancellationToken cancellationToken = default);
+
+    /// <summary>Turns two-factor sign-in on and returns recovery codes and a new token pair.</summary>
+    [Put("/security/me/two-factor")]
+    Task<IApiResponse<ConfirmTwoFactorSetupResponse>> ConfirmTwoFactorSetupAsync([Body] ConfirmTwoFactorSetupRequest request, CancellationToken cancellationToken = default);
+
+    /// <summary>Replaces the current user's recovery codes and returns a new token pair.</summary>
+    [Post("/security/me/two-factor/recovery-codes")]
+    Task<IApiResponse<ReplaceRecoveryCodesResponse>> ReplaceRecoveryCodesAsync([Body] ReplaceRecoveryCodesRequest request, CancellationToken cancellationToken = default);
+
+    /// <summary>Turns two-factor sign-in off. Returns a new token pair, or 204 with no body when already off.</summary>
+    [Delete("/security/me/two-factor")]
+    Task<IApiResponse<TurnOffTwoFactorResponse>> TurnOffTwoFactorAsync([Body] TurnOffTwoFactorRequest request, CancellationToken cancellationToken = default);
+
+    /// <summary>Resets another user's two-factor sign-in. Requires System.EditUser.</summary>
+    [Delete("/security/users/{userId}/two-factor")]
+    Task<IApiResponse> ResetTwoFactorAsync(string userId, CancellationToken cancellationToken = default);
+
     /// <summary>Exchanges a valid refresh token for a new token pair.</summary>
     [Post("/security/refresh")]
     Task<IApiResponse<RefreshTokenResponse>> RefreshTokenAsync([Body] RefreshTokenRequest request, CancellationToken cancellationToken = default);
```

#### `src/Neba.Api.Contracts/Security/Login/LoginResponse.cs` (change)

```diff
diff --git a/src/Neba.Api.Contracts/Security/Login/LoginResponse.cs b/src/Neba.Api.Contracts/Security/Login/LoginResponse.cs
index b44cba44..ecdc3c27 100644
--- a/src/Neba.Api.Contracts/Security/Login/LoginResponse.cs
+++ b/src/Neba.Api.Contracts/Security/Login/LoginResponse.cs
@@ -3,35 +3,30 @@ using Neba.Api.Contracts.Compliance;
 namespace Neba.Api.Contracts.Security.Login;
 
 /// <summary>
-/// Represents a response returned after a successful login attempt, containing authentication tokens and user information.
+/// The result of a correct email and password. Holds either a token pair, or, for a user with two-factor
+/// sign-in, a challenge to send to the second step. Never both.
 /// </summary>
 public sealed record LoginResponse
 {
-    /// <summary>
-    /// Gets the access token issued to the user upon successful authentication.
-    /// </summary>
+    /// <summary>The access token. Null when a code is still needed.</summary>
     [PrivateData]
-    public required string AccessToken { get; init; }
+    public string? AccessToken { get; init; }
 
-    /// <summary>
-    /// Gets the refresh token issued to the user, which can be used to obtain a new access token when the current one expires.
-    /// </summary>
+    /// <summary>The refresh token. Null when a code is still needed.</summary>
     [PrivateData]
-    public required string RefreshToken { get; init; }
+    public string? RefreshToken { get; init; }
 
-    /// <summary>
-    /// Gets the expiration time of the access token, indicating when the token will no longer be valid.
-    /// </summary>
-    public required DateTimeOffset ExpiresAt { get; init; }
+    /// <summary>When the access token expires. Null when a code is still needed.</summary>
+    public DateTimeOffset? ExpiresAt { get; init; }
 
-    /// <summary>
-    /// Gets the unique identifier of the user who has successfully logged in.
-    /// </summary>
+    /// <summary>The user's ID.</summary>
     public required string UserId { get; init; }
 
-    /// <summary>
-    /// Gets the email address of the user who has successfully logged in.
-    /// </summary>
+    /// <summary>The user's email address. Null when a code is still needed.</summary>
     [PersonalData]
-    public required string Email { get; init; }
+    public string? Email { get; init; }
+
+    /// <summary>The challenge for the second step. Null when the user is already signed in.</summary>
+    [PrivateData]
+    public string? TwoFactorChallenge { get; init; }
 }
\ No newline at end of file
```

#### `src/Neba.Api.Contracts/Security/Permission.cs` (change)

```diff
diff --git a/src/Neba.Api.Contracts/Security/Permission.cs b/src/Neba.Api.Contracts/Security/Permission.cs
index 48f7ea36..e4773cb5 100644
--- a/src/Neba.Api.Contracts/Security/Permission.cs
+++ b/src/Neba.Api.Contracts/Security/Permission.cs
@@ -336,4 +336,11 @@ public sealed class Permissions
     /// </summary>
     public string PolicyName
         => $"Permission:{Value}";
+
+    /// <summary>
+    /// The name of the policy that requires this permission and a session that signed in with two factors.
+    /// The format is "MfaPermission:{PermissionValue}".
+    /// </summary>
+    public string MfaPolicyName
+        => $"MfaPermission:{Value}";
 }
\ No newline at end of file
```

#### `src/Neba.Api.Contracts/Security/ReplaceRecoveryCodes/ReplaceRecoveryCodesRequest.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

/// <summary>Replaces the recovery codes.</summary>
public sealed record ReplaceRecoveryCodesRequest
{
    /// <summary>The user's current password.</summary>
    /// <example>correct-horse-1</example>
    [PrivateData]
    public required string Password { get; init; }

    /// <summary>An authenticator app code, or a recovery code.</summary>
    /// <example>123456</example>
    [PrivateData]
    public required string Code { get; init; }

    /// <summary>Whether <see cref="Code"/> is a recovery code.</summary>
    /// <example>false</example>
    public required bool IsRecoveryCode { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/ReplaceRecoveryCodes/ReplaceRecoveryCodesResponse.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

/// <summary>The new recovery codes and token pair.</summary>
public sealed record ReplaceRecoveryCodesResponse
{
    /// <summary>One-time recovery codes. Returned only here.</summary>
    /// <example>["ABCDE-FGHIJ"]</example>
    [PrivateData]
    public required IReadOnlyCollection<string> RecoveryCodes { get; init; }

    /// <summary>The new access token.</summary>
    /// <example>eyJhbGciOiJIUzI1NiJ9...</example>
    [PrivateData]
    public required string AccessToken { get; init; }

    /// <summary>The new refresh token. Every earlier refresh token is revoked.</summary>
    /// <example>abc123...</example>
    [PrivateData]
    public required string RefreshToken { get; init; }

    /// <summary>When the new access token expires.</summary>
    /// <example>2030-01-01T00:00:00+00:00</example>
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>The user's ID (ULID).</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }

    /// <summary>The user's email address.</summary>
    /// <example>director@bowlneba.com</example>
    [PersonalData]
    public required string Email { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/ResetTwoFactor/ResetTwoFactorRequest.cs` (new)

```csharp
namespace Neba.Api.Contracts.Security.ResetTwoFactor;

/// <summary>Resets another user's two-factor sign-in.</summary>
public sealed record ResetTwoFactorRequest
{
    /// <summary>The user's ID (ULID).</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/SignInWithTwoFactor/SignInWithTwoFactorRequest.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.SignInWithTwoFactor;

/// <summary>The second step of signing in.</summary>
public sealed record SignInWithTwoFactorRequest
{
    /// <summary>The user's ID (ULID).</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }

    /// <summary>The challenge returned by the first step.</summary>
    /// <example>CfDJ8...</example>
    [PrivateData]
    public required string Challenge { get; init; }

    /// <summary>An authenticator app code, or a recovery code.</summary>
    /// <example>123456</example>
    [PrivateData]
    public required string Code { get; init; }

    /// <summary>Whether <see cref="Code"/> is a recovery code.</summary>
    /// <example>false</example>
    public required bool IsRecoveryCode { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/SignInWithTwoFactor/SignInWithTwoFactorResponse.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.SignInWithTwoFactor;

/// <summary>The token pair of a two-factor sign-in.</summary>
public sealed record SignInWithTwoFactorResponse
{
    /// <summary>The new access token.</summary>
    /// <example>eyJhbGciOiJIUzI1NiJ9...</example>
    [PrivateData]
    public required string AccessToken { get; init; }

    /// <summary>The new refresh token. Every earlier refresh token is revoked.</summary>
    /// <example>abc123...</example>
    [PrivateData]
    public required string RefreshToken { get; init; }

    /// <summary>When the new access token expires.</summary>
    /// <example>2030-01-01T00:00:00+00:00</example>
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>The user's ID (ULID).</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }

    /// <summary>The user's email address.</summary>
    /// <example>director@bowlneba.com</example>
    [PersonalData]
    public required string Email { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/StartTwoFactorSetup/StartTwoFactorSetupRequest.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.StartTwoFactorSetup;

/// <summary>Starts turning two-factor sign-in on.</summary>
public sealed record StartTwoFactorSetupRequest
{
    /// <summary>The user's current password.</summary>
    /// <example>correct-horse-1</example>
    [PrivateData]
    public required string Password { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/StartTwoFactorSetup/StartTwoFactorSetupResponse.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.StartTwoFactorSetup;

/// <summary>The pending authenticator key.</summary>
public sealed record StartTwoFactorSetupResponse
{
    /// <summary>The key to type into an authenticator app.</summary>
    /// <example>JBSWY3DPEHPK3PXP</example>
    [PrivateData]
    public required string SharedKey { get; init; }

    /// <summary>The <c>otpauth</c> address to show as a QR code.</summary>
    /// <example>otpauth://totp/BowlNEBA:director%40bowlneba.com?secret=JBSWY3DPEHPK3PXP</example>
    [PrivateData]
    public required Uri AuthenticatorUri { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/TurnOffTwoFactor/TurnOffTwoFactorRequest.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.TurnOffTwoFactor;

/// <summary>Turns two-factor sign-in off.</summary>
public sealed record TurnOffTwoFactorRequest
{
    /// <summary>The user's current password.</summary>
    /// <example>correct-horse-1</example>
    [PrivateData]
    public required string Password { get; init; }

    /// <summary>An authenticator app code, or a recovery code.</summary>
    /// <example>123456</example>
    [PrivateData]
    public required string Code { get; init; }

    /// <summary>Whether <see cref="Code"/> is a recovery code.</summary>
    /// <example>false</example>
    public required bool IsRecoveryCode { get; init; }
}
```

#### `src/Neba.Api.Contracts/Security/TurnOffTwoFactor/TurnOffTwoFactorResponse.cs` (new)

```csharp
using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.TurnOffTwoFactor;

/// <summary>The new token pair after turning two-factor sign-in off.</summary>
public sealed record TurnOffTwoFactorResponse
{
    /// <summary>The new access token.</summary>
    /// <example>eyJhbGciOiJIUzI1NiJ9...</example>
    [PrivateData]
    public required string AccessToken { get; init; }

    /// <summary>The new refresh token. Every earlier refresh token is revoked.</summary>
    /// <example>abc123...</example>
    [PrivateData]
    public required string RefreshToken { get; init; }

    /// <summary>When the new access token expires.</summary>
    /// <example>2030-01-01T00:00:00+00:00</example>
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>The user's ID (ULID).</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }

    /// <summary>The user's email address.</summary>
    /// <example>director@bowlneba.com</example>
    [PersonalData]
    public required string Email { get; init; }
}
```

### Code: changes to existing API code

#### `src/Neba.Api/RateLimiting/RateLimitingConfiguration.cs` (change)

```diff
diff --git a/src/Neba.Api/RateLimiting/RateLimitingConfiguration.cs b/src/Neba.Api/RateLimiting/RateLimitingConfiguration.cs
index 815699c3..77c856ee 100644
--- a/src/Neba.Api/RateLimiting/RateLimitingConfiguration.cs
+++ b/src/Neba.Api/RateLimiting/RateLimitingConfiguration.cs
@@ -6,6 +6,7 @@ using System.Threading.RateLimiting;
 
 using Microsoft.AspNetCore.HttpOverrides;
 using Microsoft.AspNetCore.Mvc;
+using Microsoft.AspNetCore.RateLimiting;
 
 namespace Neba.Api.RateLimiting;
 
@@ -14,6 +15,7 @@ internal static class RateLimitingConfiguration
     internal const string PublicPolicy = "public";
     internal const string PasswordRecoveryPolicy = "password-recovery";
     internal const string BowlerSearchPolicy = "bowler-search";
+    internal const string TwoFactorSignInPolicy = "two-factor-sign-in";
 
     extension(IServiceCollection services)
     {
@@ -39,6 +41,10 @@ internal static class RateLimitingConfiguration
             var bowlerSearchPermitLimit = config.GetPositiveInt("BowlerSearchPermitLimit", 60);
             var bowlerSearchWindowSeconds = config.GetPositiveInt("BowlerSearchWindowSeconds", 60);
 
+            // A code is six digits, so the second sign-in step gets its own tight limit on top of account lockout.
+            var twoFactorSignInPermitLimit = config.GetPositiveInt("TwoFactorSignInPermitLimit", 10);
+            var twoFactorSignInWindowSeconds = config.GetPositiveInt("TwoFactorSignInWindowSeconds", 300);
+
             // Trust X-Forwarded-For only from RFC 1918 private networks (Azure load balancers
             // and Container Apps infrastructure). RemoteIpAddress is rewritten by
             // UseForwardedHeaders() before it reaches the rate limiter.
@@ -96,6 +102,19 @@ internal static class RateLimitingConfiguration
                         });
                 });
 
+                options.AddPolicy(TwoFactorSignInPolicy, context =>
+                {
+                    var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
+
+                    return RateLimitPartition.GetFixedWindowLimiter($"two-factor-sign-in:{ip}",
+                        _ => new FixedWindowRateLimiterOptions
+                        {
+                            PermitLimit = twoFactorSignInPermitLimit,
+                            Window = TimeSpan.FromSeconds(twoFactorSignInWindowSeconds),
+                            QueueLimit = 0,
+                        });
+                });
+
                 options.AddPolicy(BowlerSearchPolicy, context =>
                 {
                     var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
@@ -145,6 +164,18 @@ internal static class RateLimitingConfiguration
         }
     }
 
+    extension(IEndpointConventionBuilder builder)
+    {
+        // FastEndpoints applies a group's conventions after the endpoint's own, and the limiter reads the last
+        // policy on the endpoint, so a plain RequireRateLimiting loses to the group's "public" policy.
+        internal IEndpointConventionBuilder RequireOwnRateLimiting(string policyName)
+        {
+            builder.Finally(endpoint => endpoint.Metadata.Add(new EnableRateLimitingAttribute(policyName)));
+
+            return builder;
+        }
+    }
+
     private static int GetPositiveInt(this IConfiguration config, string name, int defaultValue)
     {
         var value = config.GetValue($"RateLimiting:{name}", defaultValue);
```

#### `src/Neba.Api/Security/CallerClaimsExtensions.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/CallerClaimsExtensions.cs b/src/Neba.Api/Security/CallerClaimsExtensions.cs
index e0b69761..6321312c 100644
--- a/src/Neba.Api/Security/CallerClaimsExtensions.cs
+++ b/src/Neba.Api/Security/CallerClaimsExtensions.cs
@@ -20,5 +20,9 @@ internal static class CallerClaimsExtensions
         /// <summary>The permission values on the caller's JWT.</summary>
         public IReadOnlyCollection<string> CallerPermissions()
             => [.. principal.FindAll(Permissions.ClaimType).Select(claim => claim.Value)];
+
+        /// <summary>The authentication methods on the caller's JWT. Empty when it carries none.</summary>
+        public IReadOnlyCollection<string> CallerAuthenticationMethods()
+            => principal.SessionAuthenticationMethodValues();
     }
 }
\ No newline at end of file
```

#### `src/Neba.Api/Security/GetUser/GetUserEndpoint.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/GetUser/GetUserEndpoint.cs b/src/Neba.Api/Security/GetUser/GetUserEndpoint.cs
index de7375cd..43e5cca7 100644
--- a/src/Neba.Api/Security/GetUser/GetUserEndpoint.cs
+++ b/src/Neba.Api/Security/GetUser/GetUserEndpoint.cs
@@ -60,6 +60,7 @@ internal sealed class GetUserEndpoint(IQueryHandler<GetUserQuery, ErrorOr<UserDe
             UserId = dto.UserId.ToString(),
             Email = dto.Email,
             EmailConfirmed = dto.EmailConfirmed,
+            TwoFactorEnabled = dto.TwoFactorEnabled,
             Version = dto.Version,
             Roles = dto.Roles,
             AddedPermissions = dto.AddedPermissions,
```

#### `src/Neba.Api/Security/GetUser/GetUserQueryHandler.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/GetUser/GetUserQueryHandler.cs b/src/Neba.Api/Security/GetUser/GetUserQueryHandler.cs
index 2fca3c64..05244b73 100644
--- a/src/Neba.Api/Security/GetUser/GetUserQueryHandler.cs
+++ b/src/Neba.Api/Security/GetUser/GetUserQueryHandler.cs
@@ -17,7 +17,7 @@ internal sealed class GetUserQueryHandler(SecurityDbContext securityDbContext)
         var user = await securityDbContext.Users
             .AsNoTracking()
             .Where(u => u.Id == query.UserId)
-            .Select(u => new { u.Id, u.Email, u.EmailConfirmed })
+            .Select(u => new { u.Id, u.Email, u.EmailConfirmed, u.TwoFactorEnabled })
             .SingleOrDefaultAsync(cancellationToken);
 
         if (user is null)
@@ -44,6 +44,7 @@ internal sealed class GetUserQueryHandler(SecurityDbContext securityDbContext)
             UserId = user.Id,
             Email = user.Email!,
             EmailConfirmed = user.EmailConfirmed,
+            TwoFactorEnabled = user.TwoFactorEnabled,
             Version = UserAccountVersion.Compute(user.EmailConfirmed, roles, overrides),
             Roles = roles,
             AddedPermissions = [.. overrides.Added.Order(StringComparer.Ordinal)],
```

#### `src/Neba.Api/Security/GetUser/GetUserSummary.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/GetUser/GetUserSummary.cs b/src/Neba.Api/Security/GetUser/GetUserSummary.cs
index 93c49d99..887cb04a 100644
--- a/src/Neba.Api/Security/GetUser/GetUserSummary.cs
+++ b/src/Neba.Api/Security/GetUser/GetUserSummary.cs
@@ -11,7 +11,7 @@ internal sealed class GetUserSummary : Summary<GetUserEndpoint>
     public GetUserSummary()
     {
         Summary = "Gets a user account.";
-        Description = "Returns one user with email confirmation status, assigned roles and the permission overrides (added and removed) set on the account. Requires the System.GetUsers permission.";
+        Description = "Returns one user with email confirmation status, whether two-factor sign-in is on, assigned roles and the permission overrides (added and removed) set on the account. Requires the System.GetUsers permission.";
 
         Response(200, "The user.",
             contentType: MediaTypeNames.Application.Json,
@@ -20,6 +20,7 @@ internal sealed class GetUserSummary : Summary<GetUserEndpoint>
                 UserId = "01JXXXXXXXXXXXXXXXXXXXXXXXXX",
                 Email = "director@bowlneba.com",
                 EmailConfirmed = true,
+                TwoFactorEnabled = false,
                 Version = "8a2c1f4e-5b7d-4c0a-9e31-6f2b8d4a7c19",
                 Roles = ["Tournament Director"],
                 AddedPermissions = ["Sponsors.CreateSponsor"],
```

#### `src/Neba.Api/Security/GetUser/UserDetailDto.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/GetUser/UserDetailDto.cs b/src/Neba.Api/Security/GetUser/UserDetailDto.cs
index e9c5b651..0c367f42 100644
--- a/src/Neba.Api/Security/GetUser/UserDetailDto.cs
+++ b/src/Neba.Api/Security/GetUser/UserDetailDto.cs
@@ -8,6 +8,8 @@ internal sealed record UserDetailDto
 
     public required bool EmailConfirmed { get; init; }
 
+    public required bool TwoFactorEnabled { get; init; }
+
     public required string Version { get; init; }
 
     public required IReadOnlyCollection<string> Roles { get; init; }
```

#### `src/Neba.Api/Security/IJwtTokenService.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/IJwtTokenService.cs b/src/Neba.Api/Security/IJwtTokenService.cs
index 1fc6f95a..d990c66d 100644
--- a/src/Neba.Api/Security/IJwtTokenService.cs
+++ b/src/Neba.Api/Security/IJwtTokenService.cs
@@ -5,5 +5,9 @@ namespace Neba.Api.Security;
 
 internal interface IJwtTokenService
 {
-    TokenPair CreateTokenPair(ApplicationUser user, IReadOnlyCollection<string> roles, IReadOnlyCollection<Permissions> permissions);
+    TokenPair CreateTokenPair(
+        ApplicationUser user,
+        IReadOnlyCollection<string> roles,
+        IReadOnlyCollection<Permissions> permissions,
+        IReadOnlyCollection<string> authenticationMethods);
 }
\ No newline at end of file
```

#### `src/Neba.Api/Security/JwtTokenService.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/JwtTokenService.cs b/src/Neba.Api/Security/JwtTokenService.cs
index e5b10ef5..0be4cc6a 100644
--- a/src/Neba.Api/Security/JwtTokenService.cs
+++ b/src/Neba.Api/Security/JwtTokenService.cs
@@ -14,7 +14,11 @@ namespace Neba.Api.Security;
 internal sealed class JwtTokenService(JwtSettings settings, TimeProvider timeProvider)
     : IJwtTokenService
 {
-    public TokenPair CreateTokenPair(ApplicationUser user, IReadOnlyCollection<string> roles, IReadOnlyCollection<Permissions> permissions)
+    public TokenPair CreateTokenPair(
+        ApplicationUser user,
+        IReadOnlyCollection<string> roles,
+        IReadOnlyCollection<Permissions> permissions,
+        IReadOnlyCollection<string> authenticationMethods)
     {
         var now = timeProvider.GetUtcNow();
         var expiresAt = now.AddMinutes(settings.AccessTokenExpiryMinutes);
@@ -36,6 +40,11 @@ internal sealed class JwtTokenService(JwtSettings settings, TimeProvider timePro
             claims.Add(new Claim(Permissions.ClaimType, permission.Value));
         }
 
+        foreach (var method in authenticationMethods)
+        {
+            claims.Add(new Claim(AuthenticationMethods.ClaimType, method));
+        }
+
         if (user.UsbcId is not null)
         {
             claims.Add(new Claim("usbc_id", user.UsbcId));
```

#### `src/Neba.Api/Security/Login/LoginCommandHandler.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/Login/LoginCommandHandler.cs b/src/Neba.Api/Security/Login/LoginCommandHandler.cs
index 8af9033c..74c439da 100644
--- a/src/Neba.Api/Security/Login/LoginCommandHandler.cs
+++ b/src/Neba.Api/Security/Login/LoginCommandHandler.cs
@@ -2,6 +2,7 @@ using ErrorOr;
 
 using Microsoft.AspNetCore.Identity;
 
+using Neba.Api.Contracts.Security;
 using Neba.Api.Database;
 using Neba.Api.Messaging;
 using Neba.Api.Security.Domain;
@@ -33,18 +34,27 @@ internal sealed class LoginCommandHandler(
             return LoginErrors.InvalidCredentials;
         }
 
+        // Asked only after the password, so nothing reveals who uses two-factor sign-in.
+        if (await userManager.GetTwoFactorEnabledAsync(user))
+        {
+            var challenge = await userManager.GenerateUserTokenAsync(
+                user, SignInChallengeTokenProvider.ProviderName, SignInChallengeTokenProvider.Purpose);
+
+            return new LoginDto { UserId = user.Id, TwoFactorChallenge = challenge };
+        }
+
         var roles = await userManager.GetRolesAsync(user);
         var permissions = await PermissionResolver.ResolveAsync(securityDbContext, user, roles, cancellationToken);
-        var tokenPair = jwtTokenService.CreateTokenPair(user, roles.AsReadOnly(), permissions);
+        var tokenPair = jwtTokenService.CreateTokenPair(
+            user, roles.AsReadOnly(), permissions, AuthenticationMethods.PasswordOnly);
 
-        await RefreshTokenStore.StoreAsync(userManager, user, tokenPair.RefreshToken, timeProvider);
+        await RefreshTokenStore.StoreAsync(
+            userManager, user, tokenPair.RefreshToken, AuthenticationMethods.PasswordOnly, timeProvider);
 
         return new LoginDto
         {
-            AccessToken = tokenPair.AccessToken,
-            RefreshToken = tokenPair.RefreshToken,
-            ExpiresAt = tokenPair.ExpiresAt,
             UserId = user.Id,
+            Tokens = tokenPair,
             Email = user.Email!
         };
     }
```

#### `src/Neba.Api/Security/Login/LoginDto.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/Login/LoginDto.cs b/src/Neba.Api/Security/Login/LoginDto.cs
index 6894893f..fd0e0288 100644
--- a/src/Neba.Api/Security/Login/LoginDto.cs
+++ b/src/Neba.Api/Security/Login/LoginDto.cs
@@ -1,14 +1,15 @@
+using Neba.Api.Security.Domain;
+
 namespace Neba.Api.Security.Login;
 
+/// <summary>Holds either a token pair and email, or a two-factor challenge.</summary>
 internal sealed record LoginDto
 {
-    public required string AccessToken { get; init; }
-
-    public required string RefreshToken { get; init; }
+    public required Ulid UserId { get; init; }
 
-    public required DateTimeOffset ExpiresAt { get; init; }
+    public TokenPair? Tokens { get; init; }
 
-    public required Ulid UserId { get; init; }
+    public string? Email { get; init; }
 
-    public required string Email { get; init; }
+    public string? TwoFactorChallenge { get; init; }
 }
\ No newline at end of file
```

#### `src/Neba.Api/Security/Login/LoginEndpoint.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/Login/LoginEndpoint.cs b/src/Neba.Api/Security/Login/LoginEndpoint.cs
index 384d82da..32e3cf7f 100644
--- a/src/Neba.Api/Security/Login/LoginEndpoint.cs
+++ b/src/Neba.Api/Security/Login/LoginEndpoint.cs
@@ -22,14 +22,14 @@ internal sealed class LoginEndpoint(Messaging.ICommandHandler<LoginCommand, Logi
             .MapToApiVersion(new ApiVersion(1, 0)));
 
         AllowAnonymous();
+        PreProcessor<NoStorePreProcessor<LoginRequest>>();
 
         Description(description => description
             .WithName("Login")
             .WithTags("Public")
             .Produces<LoginResponse>(StatusCodes.Status200OK)
             .ProducesProblemDetails(StatusCodes.Status400BadRequest)
-            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
-            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
+            .ProducesProblemDetails(StatusCodes.Status401Unauthorized));
     }
 
     public override async Task HandleAsync(LoginRequest req, CancellationToken ct)
@@ -44,11 +44,12 @@ internal sealed class LoginEndpoint(Messaging.ICommandHandler<LoginCommand, Logi
             // Stryker disable once Statement
             await Send.OkAsync(new LoginResponse
             {
-                AccessToken = dto.AccessToken,
-                RefreshToken = dto.RefreshToken,
-                ExpiresAt = dto.ExpiresAt,
+                AccessToken = dto.Tokens?.AccessToken,
+                RefreshToken = dto.Tokens?.RefreshToken,
+                ExpiresAt = dto.Tokens?.ExpiresAt,
                 UserId = dto.UserId.ToString(),
                 Email = dto.Email,
+                TwoFactorChallenge = dto.TwoFactorChallenge,
             }, ct);
 
             // Stryker disable once Statement
```

#### `src/Neba.Api/Security/Login/LoginSummary.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/Login/LoginSummary.cs b/src/Neba.Api/Security/Login/LoginSummary.cs
index 555b2fd1..76eb9223 100644
--- a/src/Neba.Api/Security/Login/LoginSummary.cs
+++ b/src/Neba.Api/Security/Login/LoginSummary.cs
@@ -11,10 +11,10 @@ internal sealed class LoginSummary : Summary<LoginEndpoint>
     public LoginSummary()
     {
         Summary = "Authenticates a user and returns tokens.";
-        Description = "Validates email and password. Returns a signed JWT access token (15 min) and an opaque refresh token (7 days). Always returns 401 for both wrong password and unknown email to avoid user enumeration.";
+        Description = "Validates email and password. Returns a signed JWT access token (15 min) and an opaque refresh token (7 days). For a user with two-factor sign-in it returns the user ID and a challenge instead, to send to POST /security/login/two-factor within five minutes. Always returns 401 for wrong password, unknown email and a locked account to avoid user enumeration.";
 
 #pragma warning disable S1075
-        Response(200, "Login successful.",
+        Response(200, "Signed in, or a two-factor challenge (userId and twoFactorChallenge only).",
             contentType: MediaTypeNames.Application.Json,
             example: new LoginResponse
             {
@@ -28,7 +28,7 @@ internal sealed class LoginSummary : Summary<LoginEndpoint>
             });
 #pragma warning restore S1075
 
+        Response(400, "Validation failed (missing email, missing password, or invalid email format).");
         Response(401, "Invalid email or password.");
-        Response(422, "Validation failed (missing email, missing password, or invalid email format).");
     }
 }
\ No newline at end of file
```

#### `src/Neba.Api/Security/Password/ChangePassword/ChangePasswordCommand.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordCommand.cs b/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordCommand.cs
index 85e41adf..b373b7d3 100644
--- a/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordCommand.cs
+++ b/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordCommand.cs
@@ -10,4 +10,6 @@ internal sealed record ChangePasswordCommand
     public required string CurrentPassword { get; init; }
 
     public required string NewPassword { get; init; }
+
+    public required IReadOnlyCollection<string> CallerAuthenticationMethods { get; init; }
 }
\ No newline at end of file
```

#### `src/Neba.Api/Security/Password/ChangePassword/ChangePasswordCommandHandler.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordCommandHandler.cs b/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordCommandHandler.cs
index 792ee0e0..73201546 100644
--- a/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordCommandHandler.cs
+++ b/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordCommandHandler.cs
@@ -15,7 +15,8 @@ internal sealed class ChangePasswordCommandHandler(
     SecurityDbContext securityDbContext,
     IJwtTokenService jwtTokenService,
     TimeProvider timeProvider,
-    PasswordChangedNotifier notifier)
+    PasswordChangedNotifier notifier,
+    ILogger<ChangePasswordCommandHandler> logger)
     : ICommandHandler<ChangePasswordCommand, ChangePasswordDto>
 {
     public async Task<ErrorOr<ChangePasswordDto>> HandleAsync(ChangePasswordCommand command, CancellationToken cancellationToken)
@@ -62,13 +63,23 @@ internal sealed class ChangePasswordCommandHandler(
             ];
         }
 
+        // The password check does not reset the failed count for a two-factor user. The password has already
+        // changed, so a lost save is logged and the request carries on.
+        var reset = await userManager.ResetAccessFailedCountAsync(user);
+
+        if (!reset.Succeeded)
+        {
+            logger.LogFailedCountResetFailed(user.Id, string.Join(", ", reset.Errors.Select(error => error.Code)));
+        }
+
         // The refresh-token store keeps one record per user. Replacing it signs out every other device
         // (once its access token, at most 15 minutes, runs out) and gives this one a working pair.
         var roles = await userManager.GetRolesAsync(user);
         var permissions = await PermissionResolver.ResolveAsync(securityDbContext, user, roles, cancellationToken);
-        var tokenPair = jwtTokenService.CreateTokenPair(user, roles.AsReadOnly(), permissions);
+        var methods = SessionAuthenticationMethods.Continue(command.CallerAuthenticationMethods, user.TwoFactorEnabled);
+        var tokenPair = jwtTokenService.CreateTokenPair(user, roles.AsReadOnly(), permissions, methods);
 
-        await RefreshTokenStore.StoreAsync(userManager, user, tokenPair.RefreshToken, timeProvider);
+        await RefreshTokenStore.StoreAsync(userManager, user, tokenPair.RefreshToken, methods, timeProvider);
 
         // The old refresh token is already revoked, so a cancelled request must not fail here and lose the new pair.
         await notifier.NotifyAsync(user, CancellationToken.None);
@@ -84,4 +95,13 @@ internal sealed class ChangePasswordCommandHandler(
             Email = user.Email!
         };
     }
+}
+
+internal static partial class ChangePasswordCommandHandlerLogMessages
+{
+    [LoggerMessage(
+        Level = LogLevel.Warning,
+        Message = "Password changed for user {UserId}, but the failed sign-in count could not be reset: {ErrorCodes}")]
+    public static partial void LogFailedCountResetFailed(
+        this ILogger<ChangePasswordCommandHandler> logger, Ulid userId, string errorCodes);
 }
\ No newline at end of file
```

#### `src/Neba.Api/Security/Password/ChangePassword/ChangePasswordEndpoint.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordEndpoint.cs b/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordEndpoint.cs
index b07e49fc..6067ac41 100644
--- a/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordEndpoint.cs
+++ b/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordEndpoint.cs
@@ -49,7 +49,8 @@ internal sealed class ChangePasswordEndpoint(Messaging.ICommandHandler<ChangePas
         {
             UserId = userId,
             CurrentPassword = req.CurrentPassword,
-            NewPassword = req.NewPassword
+            NewPassword = req.NewPassword,
+            CallerAuthenticationMethods = User.CallerAuthenticationMethods()
         };
 
         var result = await _commandHandler.HandleAsync(command, ct);
```

#### `src/Neba.Api/Security/Password/ChangePassword/ChangePasswordSummary.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordSummary.cs b/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordSummary.cs
index dcd67162..2a2f7858 100644
--- a/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordSummary.cs
+++ b/src/Neba.Api/Security/Password/ChangePassword/ChangePasswordSummary.cs
@@ -10,7 +10,8 @@ internal sealed class ChangePasswordSummary : Summary<ChangePasswordEndpoint>
     {
         Summary = "Changes the signed-in user's own password.";
         Description = "Checks the current password (wrong guesses count toward the same lockout as login), sets the new one, "
-                      + "revokes every other session's refresh token, and returns a fresh token pair for this session. "
+                      + "revokes every other session's refresh token, and returns a fresh token pair for this session that keeps its "
+                      + "two-factor sign-in, if it had one. "
                       + "Emails the account a notice.";
 
         Response<ChangePasswordResponse>(200, "Password changed. Replace the stored tokens with the ones returned.");
```

#### `src/Neba.Api/Security/RefreshToken/RefreshTokenCommandHandler.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/RefreshToken/RefreshTokenCommandHandler.cs b/src/Neba.Api/Security/RefreshToken/RefreshTokenCommandHandler.cs
index 8dc2300b..f4077e36 100644
--- a/src/Neba.Api/Security/RefreshToken/RefreshTokenCommandHandler.cs
+++ b/src/Neba.Api/Security/RefreshToken/RefreshTokenCommandHandler.cs
@@ -107,7 +107,8 @@ internal sealed class RefreshTokenCommandHandler(
             // indefinitely within the grace window to mint unlimited independently long-lived
             // sessions with no reuse/theft signal.
             logger.RefreshTokenGracedSlotReplayed(userId);
-            var bridgeTokenPair = jwtTokenService.CreateTokenPair(user, roleContext.Roles, roleContext.Permissions);
+            var bridgeTokenPair = jwtTokenService.CreateTokenPair(
+                user, roleContext.Roles, roleContext.Permissions, stored.AuthenticationMethods);
             return ToDto(bridgeTokenPair, user);
         }
 
@@ -122,9 +123,11 @@ internal sealed class RefreshTokenCommandHandler(
         string storedJson,
         RoleContext roleContext)
     {
-        var tokenPair = jwtTokenService.CreateTokenPair(user, roleContext.Roles!, roleContext.Permissions!);
+        // Methods come from the stored record, never the request: a refresh keeps them and cannot add one.
+        var tokenPair = jwtTokenService.CreateTokenPair(
+            user, roleContext.Roles!, roleContext.Permissions!, stored.AuthenticationMethods);
         var newSlots = BuildNextSlots(stored.Slots, matchedSlot, tokenPair.RefreshToken, now);
-        var newValue = new StoredRefreshToken { Slots = newSlots, IssuedAt = now };
+        var newValue = stored with { Slots = newSlots, IssuedAt = now };
 
         var persisted = await RefreshTokenStore.TryStoreAsync(securityDbContext, user, storedJson, newValue);
         return persisted ? (ErrorOr<RefreshTokenDto>?)ToDto(tokenPair, user) : null;
```

#### `src/Neba.Api/Security/RefreshToken/RefreshTokenSummary.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/RefreshToken/RefreshTokenSummary.cs b/src/Neba.Api/Security/RefreshToken/RefreshTokenSummary.cs
index fffc1005..a847ce2a 100644
--- a/src/Neba.Api/Security/RefreshToken/RefreshTokenSummary.cs
+++ b/src/Neba.Api/Security/RefreshToken/RefreshTokenSummary.cs
@@ -11,7 +11,7 @@ internal sealed class RefreshTokenSummary : Summary<RefreshTokenEndpoint>
     public RefreshTokenSummary()
     {
         Summary = "Exchanges a refresh token for a new token pair.";
-        Description = "Validates the refresh token (7-day window, hashed at rest) and issues a new access token and refresh token, overwriting the stored token so the previous one no longer validates. Always returns 401 for invalid, expired, or superseded tokens.";
+        Description = "Validates the refresh token (7-day window, hashed at rest) and issues a new access token and refresh token, overwriting the stored token so the previous one no longer validates. The new pair keeps the sign-in methods of the session. Always returns 401 for invalid, expired, or superseded tokens.";
 
 #pragma warning disable S1075
         Response(200, "Token refresh successful.",
```

#### `src/Neba.Api/Security/SecurityConfiguration.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/SecurityConfiguration.cs b/src/Neba.Api/Security/SecurityConfiguration.cs
index 70e655a3..bb501847 100644
--- a/src/Neba.Api/Security/SecurityConfiguration.cs
+++ b/src/Neba.Api/Security/SecurityConfiguration.cs
@@ -14,6 +14,7 @@ using Neba.Api.Database.Interceptors;
 using Neba.Api.Security.Domain;
 using Neba.Api.Security.Infrastructure;
 using Neba.Api.Security.Infrastructure.Authorization;
+using Neba.Api.Security.TwoFactor;
 
 using Npgsql;
 
@@ -96,6 +97,15 @@ internal static class SecurityConfiguration
             : websiteSettings;
     }
 
+    // Cookie auth exists only for the dashboard. The website's cookie slides for seven days and its claims do not
+    // change when a session is revoked, so no other path may read it.
+    private static string SelectAuthenticationScheme(HttpContext context)
+        => context.Request.Path.StartsWithSegments(BackgroundJobsDashboardPath, StringComparison.Ordinal)
+            && !context.Request.Headers.ContainsKey("Authorization")
+            && !context.Request.Query.ContainsKey(AccessTokenQueryParameterName)
+                ? CookieAuthenticationDefaults.AuthenticationScheme
+                : JwtBearerDefaults.AuthenticationScheme;
+
     // The Hangfire dashboard (/background-jobs) is a plain browser-navigated page,
     // not an API call the website's Refit clients attach a bearer token to, so it
     // has no other way to authenticate a linked-to visit. Scoped narrowly to that
@@ -136,7 +146,8 @@ internal static class SecurityConfiguration
                 .AddEntityFrameworkStores<SecurityDbContext>()
                 .AddDefaultTokenProviders()
                 .AddTokenProvider<InviteTokenProvider>(InviteTokenProvider.ProviderName)
-                .AddTokenProvider<ResetTokenProvider>(ResetTokenProvider.ProviderName);
+                .AddTokenProvider<ResetTokenProvider>(ResetTokenProvider.ProviderName)
+                .AddTwoFactorSignIn();
 
             // The default provider backs links emailed before the Reset and Invite providers existed, so it keeps
             // the one-day lifespan those links were sent with. Each provider has its own options type, so the
@@ -160,6 +171,11 @@ internal static class SecurityConfiguration
             builder.Services.AddSingleton(jwtSettings);
             builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
             builder.Services.AddScoped<IPermissionDenialReader, PermissionDenialReader>();
+            builder.Services.AddScoped<LockedUserTransaction>();
+            builder.Services.AddScoped<SecondFactorVerifier>();
+            builder.Services.AddScoped<SessionStarter>();
+            builder.Services.AddScoped<TwoFactorRemover>();
+            builder.Services.AddScoped<TwoFactorNotifier>();
 
             var websiteSettings = ReadWebsiteSettings(builder.Configuration);
 
@@ -172,14 +188,9 @@ internal static class SecurityConfiguration
                     options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                 })
                 .AddPolicyScheme(CombinedAuthenticationScheme, "JWT or Cookie", options =>
-                    // Every normal API call carries either an Authorization header or the
-                    // query-string fallback above; a plain browser navigation to the dashboard
-                    // with neither present falls back to the website's auth cookie, if any.
-                    options.ForwardDefaultSelector = context =>
-                        context.Request.Headers.ContainsKey("Authorization")
-                            || context.Request.Query.ContainsKey(AccessTokenQueryParameterName)
-                                ? JwtBearerDefaults.AuthenticationScheme
-                                : CookieAuthenticationDefaults.AuthenticationScheme)
+                    // A dashboard visit with neither a bearer header nor the query-string token falls back to the
+                    // website's auth cookie. Every other request is judged by its bearer token alone.
+                    options.ForwardDefaultSelector = SelectAuthenticationScheme)
                 .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
                     // Same scheme name, cookie name, and Data Protection application name
                     // (StorageConfiguration.DataProtectionApplicationName) as Neba.Website.Server's
@@ -211,7 +222,8 @@ internal static class SecurityConfiguration
 
             builder.Services
                 .AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>()
-                .AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
+                .AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>()
+                .AddSingleton<IAuthorizationHandler, MfaAuthorizationHandler>();
 
             return builder;
         }
```

#### `src/Neba.Api/Security/SecurityMetrics.cs` (change)

```diff
diff --git a/src/Neba.Api/Security/SecurityMetrics.cs b/src/Neba.Api/Security/SecurityMetrics.cs
index e34718bf..223cda51 100644
--- a/src/Neba.Api/Security/SecurityMetrics.cs
+++ b/src/Neba.Api/Security/SecurityMetrics.cs
@@ -1,15 +1,29 @@
 using System.Diagnostics;
 using System.Diagnostics.Metrics;
 
+using ErrorOr;
+
+using Neba.Api.Security.TwoFactor;
+
 namespace Neba.Api.Security;
 
 internal static class SecurityMetrics
 {
     private const string ResultTagName = "result";
+    private const string MethodTagName = "method";
+    private const string ActionTagName = "action";
 
     internal const string MeterName = "Neba.Security";
     internal const string ResetRequestCountName = "neba.security.password_reset.request.count";
     internal const string PasswordChangeCountName = "neba.security.password_change.count";
+    internal const string TwoFactorSignInCountName = "neba.security.two_factor.sign_in.count";
+    internal const string TwoFactorChangeCountName = "neba.security.two_factor.change.count";
+
+    internal const string SuccessResult = "success";
+    internal const string TurnedOnAction = "turned_on";
+    internal const string TurnedOffAction = "turned_off";
+    internal const string CodesReplacedAction = "codes_replaced";
+    internal const string ResetAction = "reset";
 
     private static readonly Meter Meter = new(MeterName);
 
@@ -23,6 +37,41 @@ internal static class SecurityMetrics
             PasswordChangeCountName,
             description: "Counts change-password attempts by outcome.");
 
+    private static readonly Counter<long> TwoFactorSignInCount
+        = Meter.CreateCounter<long>(
+            TwoFactorSignInCountName,
+            description: "Counts second sign-in steps by outcome and method (app, recovery_code).");
+
+    private static readonly Counter<long> TwoFactorChangeCount
+        = Meter.CreateCounter<long>(
+            TwoFactorChangeCountName,
+            description: "Counts changes to two-factor sign-in by action and outcome.");
+
+    public static void RecordTwoFactorSignIn(string result, bool isRecoveryCode)
+        => TwoFactorSignInCount.Add(1, new TagList
+        {
+            { ResultTagName, result },
+            { MethodTagName, isRecoveryCode ? "recovery_code" : "app" }
+        });
+
+    public static void RecordTwoFactorChange(string action, string result)
+        => TwoFactorChangeCount.Add(1, new TagList { { ActionTagName, action }, { ResultTagName, result } });
+
+    /// <summary>The metric tag for a two-factor error.</summary>
+    public static string ResultOf(Error error)
+        => error.Code switch
+        {
+            var code when code == TwoFactorErrors.InvalidChallenge.Code => "invalid_challenge",
+            var code when code == TwoFactorErrors.LockedOut.Code => "locked_out",
+            var code when code == TwoFactorErrors.IncorrectCode.Code => "wrong_code",
+            var code when code == TwoFactorErrors.IncorrectPassword.Code => "incorrect_password",
+            var code when code == TwoFactorErrors.AlreadyOn.Code => "already_on",
+            var code when code == TwoFactorErrors.NoPendingKey.Code => "no_pending_key",
+            var code when code == TwoFactorErrors.NotOn.Code => "not_on",
+            var code when code == TwoFactorErrors.UserNotFound.Code => "user_not_found",
+            _ => "error"
+        };
+
     public static void RecordResetRequest(string result)
         => ResetRequestCount.Add(1, new TagList { { ResultTagName, result } });
 
```

#### `src/Neba.Api/appsettings.json` (change)

```diff
diff --git a/src/Neba.Api/appsettings.json b/src/Neba.Api/appsettings.json
index 795c4c93..1fa7ab44 100644
--- a/src/Neba.Api/appsettings.json
+++ b/src/Neba.Api/appsettings.json
@@ -76,7 +76,9 @@
     "AuthenticatedPermitLimit": 1000,
     "AuthenticatedWindowSeconds": 60,
     "PasswordRecoveryPermitLimit": 5,
-    "PasswordRecoveryWindowSeconds": 900
+    "PasswordRecoveryWindowSeconds": 900,
+    "TwoFactorSignInPermitLimit": 10,
+    "TwoFactorSignInWindowSeconds": 300
   },
   
   "Legacy": {
```

### Code: shared two-factor helpers

#### `src/Neba.Api/Security/TwoFactor/IdentityResultExtensions.cs` (new)

```csharp
using Microsoft.AspNetCore.Identity;

namespace Neba.Api.Security.TwoFactor;

internal static class IdentityResultExtensions
{
    extension(IdentityResult result)
    {
        /// <summary>
        /// Identity reports a lost save instead of throwing. Throwing here rolls the transaction back.
        /// </summary>
        public void EnsureSucceeded(string action)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not {action}: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
            }
        }
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/LockedUserTransaction.cs` (new)

```csharp
using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor;

/// <summary>
/// Runs work on one user while holding that user's row lock, so two requests for the same user take turns.
/// </summary>
internal sealed class LockedUserTransaction(SecurityDbContext securityDbContext)
{
    /// <summary>
    /// Locks the user's row, then loads the user and runs <paramref name="work"/>. Every returned result commits,
    /// errors included, so a counted failure is kept. An exception rolls everything back.
    /// </summary>
    /// <param name="userId">The user to lock.</param>
    /// <param name="whenMissing">Returned when no such user exists.</param>
    /// <param name="work">The work. It may run again if the connection drops.</param>
    /// <param name="cancellationToken">Cancels the transaction.</param>
    public Task<ErrorOr<TResult>> ExecuteAsync<TResult>(
        Ulid userId,
        ErrorOr<TResult> whenMissing,
        Func<ApplicationUser, CancellationToken, Task<ErrorOr<TResult>>> work,
        CancellationToken cancellationToken)
    {
        // The connection retries on failure, so a transaction has to run inside the execution strategy.
        var strategy = securityDbContext.Database.CreateExecutionStrategy();

        return strategy.ExecuteAsync(ct => RunAsync(userId, whenMissing, work, ct), cancellationToken);
    }

    private async Task<ErrorOr<TResult>> RunAsync<TResult>(
        Ulid userId,
        ErrorOr<TResult> whenMissing,
        Func<ApplicationUser, CancellationToken, Task<ErrorOr<TResult>>> work,
        CancellationToken cancellationToken)
    {
        securityDbContext.ChangeTracker.Clear();

        await using var transaction = await securityDbContext.Database.BeginTransactionAsync(cancellationToken);

        // An update that changes nothing locks the row until commit. The user is loaded only afterwards, so a
        // request that waited here reads what the one before it wrote.
        var locked = await securityDbContext.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.ConcurrencyStamp, u => u.ConcurrencyStamp), cancellationToken);

        if (locked == 0)
        {
            return whenMissing;
        }

        var user = await securityDbContext.Users.SingleAsync(u => u.Id == userId, cancellationToken);
        var result = await work(user, cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return result;
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/SecondFactorVerifier.cs` (new)

```csharp
using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor;

/// <summary>
/// Checks a password, an authenticator app code or a recovery code. Every wrong one counts toward lockout.
/// </summary>
internal sealed class SecondFactorVerifier(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager)
{
    public async Task<ErrorOr<Success>> VerifyPasswordAsync(ApplicationUser user, string password)
    {
        var check = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);

        if (check.IsLockedOut)
        {
            return TwoFactorErrors.LockedOut;
        }

        return check.Succeeded ? Result.Success : TwoFactorErrors.IncorrectPassword;
    }

    public async Task<ErrorOr<Success>> VerifyCodeAsync(ApplicationUser user, string code, bool isRecoveryCode)
    {
        if (await userManager.IsLockedOutAsync(user))
        {
            return TwoFactorErrors.LockedOut;
        }

        // People type codes with the spaces and hyphens they were shown.
        var normalized = code.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);

        // Nothing left (a code of only hyphens) is a wrong code like any other: Identity throws on an empty one.
        var accepted = normalized.Length > 0 && await IsAcceptedAsync(user, normalized, isRecoveryCode);

        if (accepted)
        {
            return Result.Success;
        }

        (await userManager.AccessFailedAsync(user)).EnsureSucceeded("count a failed code");

        return await userManager.IsLockedOutAsync(user)
            ? TwoFactorErrors.LockedOut
            : TwoFactorErrors.IncorrectCode;
    }

    private async Task<bool> IsAcceptedAsync(ApplicationUser user, string code, bool isRecoveryCode)
        => isRecoveryCode
            ? (await userManager.RedeemTwoFactorRecoveryCodeAsync(user, code)).Succeeded
            : await userManager.VerifyTwoFactorTokenAsync(
                user, userManager.Options.Tokens.AuthenticatorTokenProvider, code);
}
```

#### `src/Neba.Api/Security/TwoFactor/SessionStarter.cs` (new)

```csharp
using Microsoft.AspNetCore.Identity;

using Neba.Api.Database;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure.Authorization;

namespace Neba.Api.Security.TwoFactor;

/// <summary>Issues a token pair and makes its refresh token the user's only one.</summary>
internal sealed class SessionStarter(
    UserManager<ApplicationUser> userManager,
    SecurityDbContext securityDbContext,
    IJwtTokenService jwtTokenService,
    TimeProvider timeProvider)
{
    public async Task<TokenPair> StartAsync(
        ApplicationUser user,
        IReadOnlyList<string> authenticationMethods,
        CancellationToken cancellationToken)
    {
        var roles = await userManager.GetRolesAsync(user);
        var permissions = await PermissionResolver.ResolveAsync(securityDbContext, user, roles, cancellationToken);
        var tokenPair = jwtTokenService.CreateTokenPair(user, roles.AsReadOnly(), permissions, authenticationMethods);

        await RefreshTokenStore.StoreAsync(userManager, user, tokenPair.RefreshToken, authenticationMethods, timeProvider);

        return tokenPair;
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/TwoFactorErrors.cs` (new)

```csharp
using ErrorOr;

namespace Neba.Api.Security.TwoFactor;

internal static class TwoFactorErrors
{
    public static Error InvalidChallenge
        => Error.Unauthorized("TwoFactor.InvalidChallenge", "Your sign-in has expired. Enter your email and password again.");

    // Conflict, not Validation: the same payload succeeds once the lockout ends.
    public static Error LockedOut
        => Error.Conflict("TwoFactor.LockedOut", "Too many incorrect attempts. Try again in a few minutes.");

    public static Error AlreadyOn
        => Error.Conflict("TwoFactor.AlreadyOn", "Two-factor sign-in is already on.");

    public static Error NoPendingKey
        => Error.Conflict("TwoFactor.NoPendingKey", "Start turning two-factor sign-in on before entering a code.");

    public static Error NotOn
        => Error.Conflict("TwoFactor.NotOn", "Two-factor sign-in is not on.");

    public static Error IncorrectCode
        => Error.Validation("TwoFactor.IncorrectCode", "That code is incorrect or has already been used.");

    public static Error IncorrectPassword
        => Error.Validation("TwoFactor.IncorrectPassword", "Password is incorrect.");

    public static Error UserNotFound
        => Error.NotFound("TwoFactor.UserNotFound", "No user was found.");
}
```

#### `src/Neba.Api/Security/TwoFactor/TwoFactorNotifier.cs` (new)

```csharp
using System.Diagnostics.CodeAnalysis;

using Neba.Api.Email;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Emails;

namespace Neba.Api.Security.TwoFactor;

/// <summary>
/// Emails the owner about a change to two-factor sign-in. Best effort, and never cancelled: each call follows a
/// committed change.
/// </summary>
internal sealed class TwoFactorNotifier(
    IEmailSender emailSender,
    WebsiteSettings websiteSettings,
    ILogger<TwoFactorNotifier> logger)
{
    public Task NotifyTurnedOnAsync(ApplicationUser user)
        => SendAsync(user, "Two-factor sign-in is on for your BowlNEBA account",
            new TwoFactorTurnedOnEmail(websiteSettings.BaseUrl).ToHtmlBody());

    public Task NotifyTurnedOffAsync(ApplicationUser user)
        => SendAsync(user, "Two-factor sign-in is off for your BowlNEBA account",
            new TwoFactorTurnedOffEmail(websiteSettings.BaseUrl).ToHtmlBody());

    public Task NotifyRecoveryCodesReplacedAsync(ApplicationUser user)
        => SendAsync(user, "You have new BowlNEBA recovery codes",
            new RecoveryCodesReplacedEmail(websiteSettings.BaseUrl).ToHtmlBody());

    public Task NotifyRecoveryCodeUsedAsync(ApplicationUser user, int? codesLeft)
        => SendAsync(user, "A BowlNEBA recovery code was used",
            new RecoveryCodeUsedEmail(websiteSettings.BaseUrl, codesLeft).ToHtmlBody());

    public Task NotifyResetAsync(ApplicationUser user)
        => SendAsync(user, "Two-factor sign-in was reset on your BowlNEBA account",
            new TwoFactorResetEmail(websiteSettings.BaseUrl).ToHtmlBody());

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "The change is already committed, so a failed notice is logged and the request succeeds.")]
    private async Task SendAsync(ApplicationUser user, string subject, string htmlBody)
    {
        try
        {
            await emailSender.SendAsync(
                new EmailMessage { To = user.Email!, Subject = subject, HtmlBody = htmlBody }, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogTwoFactorNoticeFailed(exception, user.Id, subject);
        }
    }
}

internal static partial class TwoFactorNotifierLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to send the notice '{Subject}' to user {UserId}. The change itself succeeded.")]
    public static partial void LogTwoFactorNoticeFailed(
        this ILogger<TwoFactorNotifier> logger, Exception exception, Ulid userId, string subject);
}
```

#### `src/Neba.Api/Security/TwoFactor/TwoFactorRemover.cs` (new)

```csharp
using Microsoft.AspNetCore.Identity;

using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor;

/// <summary>Turns two-factor sign-in off and deletes everything stored for it.</summary>
internal sealed class TwoFactorRemover(UserManager<ApplicationUser> userManager)
{
    public async Task RemoveAsync(ApplicationUser user)
    {
        // Renews the security stamp, but leaves the key and the codes behind.
        (await userManager.SetTwoFactorEnabledAsync(user, enabled: false)).EnsureSucceeded("turn two-factor off");

        await RemoveTokenAsync(user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.AuthenticatorKeyName);
        await RemoveTokenAsync(user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.RecoveryCodesName);
        await RemoveTokenAsync(user, TwoFactorTokens.LoginProvider, TwoFactorTokens.UsedCodesName);
    }

    private async Task RemoveTokenAsync(ApplicationUser user, string loginProvider, string name)
        => (await userManager.RemoveAuthenticationTokenAsync(user, loginProvider, name))
            .EnsureSucceeded($"remove the {name} token");
}
```

#### `src/Neba.Api/Security/TwoFactor/TwoFactorRequestRules.cs` (new)

```csharp
using FluentValidation;

namespace Neba.Api.Security.TwoFactor;

/// <summary>Shape rules shared by the two-factor request validators.</summary>
internal static class TwoFactorRequestRules
{
    // Room for an app code or a recovery code typed with spaces.
    internal const int CodeMaxLength = 32;
    internal const int PasswordMaxLength = 1024;

    extension<T>(IRuleBuilder<T, string> rule)
    {
        public IRuleBuilderOptions<T, string> MustBeCode(string errorCodePrefix)
            => rule
                .NotEmpty()
                .WithErrorCode($"{errorCodePrefix}.CodeRequired")
                .WithMessage("Code is required.")
                .MaximumLength(CodeMaxLength)
                .WithErrorCode($"{errorCodePrefix}.CodeTooLong")
                .WithMessage($"Code must be {CodeMaxLength} characters or fewer.");

        public IRuleBuilderOptions<T, string> MustBePassword(string errorCodePrefix)
            => rule
                .NotEmpty()
                .WithErrorCode($"{errorCodePrefix}.PasswordRequired")
                .WithMessage("Password is required.")
                .MaximumLength(PasswordMaxLength)
                .WithErrorCode($"{errorCodePrefix}.PasswordTooLong")
                .WithMessage($"Password must be {PasswordMaxLength} characters or fewer.");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/TwoFactorResultSender.cs` (new)

```csharp
using ErrorOr;

using FluentValidation.Results;

namespace Neba.Api.Security.TwoFactor;

/// <summary>
/// Maps a failed two-factor command onto HTTP: 401 for a bad challenge or missing user, 409 for state, and 422
/// naming the field that was wrong.
/// </summary>
internal static class TwoFactorResultSender
{
    public static async Task SendAsync(
        Error error,
        Action<ValidationFailure> addError,
        Func<int, CancellationToken, Task> sendErrorsAsync,
        Func<CancellationToken, Task> sendUnauthorizedAsync,
        CancellationToken ct)
    {
        if (error.Type is ErrorType.Unauthorized or ErrorType.NotFound)
        {
            await sendUnauthorizedAsync(ct);
            return;
        }

        if (error.Type == ErrorType.Conflict)
        {
            addError(new ValidationFailure("generalErrors", error.Description) { ErrorCode = error.Code });
            await sendErrorsAsync(StatusCodes.Status409Conflict, ct);
            return;
        }

        var field = error.Code == TwoFactorErrors.IncorrectPassword.Code ? "password" : "code";
        addError(new ValidationFailure(field, error.Description) { ErrorCode = error.Code });
        await sendErrorsAsync(StatusCodes.Status422UnprocessableEntity, ct);
    }
}
```

### Code: two-factor use cases

#### `src/Neba.Api/Security/TwoFactor/ConfirmTwoFactorSetup/ConfirmTwoFactorSetupCommand.cs` (new)

```csharp
using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed record ConfirmTwoFactorSetupCommand
    : ICommand<ConfirmTwoFactorSetupDto>
{
    public required Ulid UserId { get; init; }

    public required string Code { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/ConfirmTwoFactorSetup/ConfirmTwoFactorSetupCommandHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Contracts.Security;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed class ConfirmTwoFactorSetupCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    SessionStarter sessionStarter,
    TwoFactorNotifier notifier,
    ILogger<ConfirmTwoFactorSetupCommandHandler> logger)
    : ICommandHandler<ConfirmTwoFactorSetupCommand, ConfirmTwoFactorSetupDto>
{
    private const int RecoveryCodeCount = 10;

    public async Task<ErrorOr<ConfirmTwoFactorSetupDto>> HandleAsync(
        ConfirmTwoFactorSetupCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<TurnedOn>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, ct) => TurnOnAsync(user, command.Code, ct),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOnAction, SecurityMetrics.ResultOf(result.FirstError));
            return result.Errors;
        }

        var turnedOn = result.Value;

        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOnAction, SecurityMetrics.SuccessResult);
        logger.LogTwoFactorTurnedOn(command.UserId);

        await notifier.NotifyTurnedOnAsync(turnedOn.User);

        return new ConfirmTwoFactorSetupDto
        {
            RecoveryCodes = turnedOn.RecoveryCodes,
            Tokens = turnedOn.Tokens,
            UserId = turnedOn.User.Id,
            Email = turnedOn.User.Email!
        };
    }

    private async Task<ErrorOr<TurnedOn>> TurnOnAsync(ApplicationUser user, string code, CancellationToken cancellationToken)
    {
        if (user.TwoFactorEnabled)
        {
            return TwoFactorErrors.AlreadyOn;
        }

        // Asks only whether the row exists, so it needs no decryption.
        var storedKey = await userManager.GetAuthenticationTokenAsync(
            user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.AuthenticatorKeyName);

        if (storedKey is null)
        {
            return TwoFactorErrors.NoPendingKey;
        }

        var verification = await verifier.VerifyCodeAsync(user, code, isRecoveryCode: false);

        if (verification.IsError)
        {
            return verification.Errors;
        }

        (await userManager.SetTwoFactorEnabledAsync(user, enabled: true)).EnsureSucceeded("turn two-factor on");

        var recoveryCodes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount)
            ?? throw new InvalidOperationException("The recovery codes could not be saved.");

        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded("reset the failed count");

        // Password only: this session has not signed in with a code. Replacing the refresh record ends the others.
        var tokens = await sessionStarter.StartAsync(user, AuthenticationMethods.PasswordOnly, cancellationToken);

        return new TurnedOn(user, [.. recoveryCodes], tokens);
    }

    private sealed record TurnedOn(ApplicationUser User, IReadOnlyCollection<string> RecoveryCodes, TokenPair Tokens);
}

internal static partial class ConfirmTwoFactorSetupCommandHandlerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Two-factor sign-in turned on by user {UserId}")]
    public static partial void LogTwoFactorTurnedOn(this ILogger<ConfirmTwoFactorSetupCommandHandler> logger, Ulid userId);
}
```

#### `src/Neba.Api/Security/TwoFactor/ConfirmTwoFactorSetup/ConfirmTwoFactorSetupDto.cs` (new)

```csharp
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed record ConfirmTwoFactorSetupDto
{
    public required IReadOnlyCollection<string> RecoveryCodes { get; init; }

    public required TokenPair Tokens { get; init; }

    public required Ulid UserId { get; init; }

    public required string Email { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/ConfirmTwoFactorSetup/ConfirmTwoFactorSetupEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed class ConfirmTwoFactorSetupEndpoint(Messaging.ICommandHandler<ConfirmTwoFactorSetupCommand, ConfirmTwoFactorSetupDto> commandHandler)
    : Endpoint<ConfirmTwoFactorSetupRequest, ConfirmTwoFactorSetupResponse>
{
    public override void Configure()
    {
        Put("me/two-factor");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<ConfirmTwoFactorSetupRequest>>();

        Description(description => description
            .WithName("ConfirmTwoFactorSetup")
            .WithTags("Authenticated")
            .Produces<ConfirmTwoFactorSetupResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(ConfirmTwoFactorSetupRequest req, CancellationToken ct)
    {
        // The user comes from the token, never the body, so a caller can only change their own account.
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var command = new ConfirmTwoFactorSetupCommand
        {
            UserId = userId,
            Code = req.Code
        };

        var result = await commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            await TwoFactorResultSender.SendAsync(
                result.FirstError, failure => AddError(failure), Send.ErrorsAsync, Send.UnauthorizedAsync, ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new ConfirmTwoFactorSetupResponse
        {
            RecoveryCodes = dto.RecoveryCodes,
            AccessToken = dto.Tokens.AccessToken,
            RefreshToken = dto.Tokens.RefreshToken,
            ExpiresAt = dto.Tokens.ExpiresAt,
            UserId = dto.UserId.ToString(),
            Email = dto.Email
        }, ct);
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/ConfirmTwoFactorSetup/ConfirmTwoFactorSetupRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed class ConfirmTwoFactorSetupRequestValidator : Validator<ConfirmTwoFactorSetupRequest>
{
    public ConfirmTwoFactorSetupRequestValidator()
    {
        RuleFor(r => r.Code).MustBeCode("ConfirmTwoFactorSetupRequest");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/ConfirmTwoFactorSetup/ConfirmTwoFactorSetupSummary.cs` (new)

```csharp
using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed class ConfirmTwoFactorSetupSummary : Summary<ConfirmTwoFactorSetupEndpoint>
{
    public ConfirmTwoFactorSetupSummary()
    {
        Summary = "Turns two-factor sign-in on.";
        Description = "Checks a code from the pending key, turns two-factor sign-in on, ends other sessions and returns recovery codes once with a new token pair. The new pair is not a two-factor session: sign in again for that. Emails the account.";

        Response(200, "Two-factor sign-in is on. Replace the stored tokens.",
            contentType: MediaTypeNames.Application.Json,
            example: new ConfirmTwoFactorSetupResponse
            {
                RecoveryCodes = ["ABCDE-FGHIJ", "KLMNP-QRSTV"],
#pragma warning disable S6418
                AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
                RefreshToken = "abc123...",
#pragma warning restore S6418
                ExpiresAt = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
                UserId = "01JXXXXXXXXXXXXXXXXXXXXXXXXX",
                Email = "director@bowlneba.com"
            });

        Response(400, "Validation failed (missing or over-long code).");
        Response(401, "No valid bearer token provided.");
        Response(409, "Already on, no pending key, or the account is temporarily locked.");
        Response(422, "The code is incorrect or already used.");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/GetTwoFactorStatus/GetTwoFactorStatusEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.GetTwoFactorStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

internal sealed class GetTwoFactorStatusEndpoint(
    IQueryHandler<GetTwoFactorStatusQuery, ErrorOr<TwoFactorStatusDto>> queryHandler)
    : EndpointWithoutRequest<GetTwoFactorStatusResponse>
{
    public override void Configure()
    {
        Get("me/two-factor");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("GetTwoFactorStatus")
            .WithTags("Authenticated")
            .Produces<GetTwoFactorStatusResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var result = await queryHandler.HandleAsync(new GetTwoFactorStatusQuery { UserId = userId }, ct);

        // The only error is a token whose user no longer exists.
        if (result.IsError)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(new GetTwoFactorStatusResponse
        {
            IsEnabled = result.Value.IsEnabled,
            RecoveryCodesRemaining = result.Value.RecoveryCodesRemaining
        }, ct);
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/GetTwoFactorStatus/GetTwoFactorStatusQuery.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

internal sealed record GetTwoFactorStatusQuery
    : IQuery<ErrorOr<TwoFactorStatusDto>>
{
    public required Ulid UserId { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/GetTwoFactorStatus/GetTwoFactorStatusQueryHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

internal sealed class GetTwoFactorStatusQueryHandler(UserManager<ApplicationUser> userManager)
    : IQueryHandler<GetTwoFactorStatusQuery, ErrorOr<TwoFactorStatusDto>>
{
    public async Task<ErrorOr<TwoFactorStatusDto>> HandleAsync(
        GetTwoFactorStatusQuery query, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(query.UserId.ToString());

        if (user is null)
        {
            return TwoFactorErrors.UserNotFound;
        }

        return new TwoFactorStatusDto
        {
            IsEnabled = user.TwoFactorEnabled,
            RecoveryCodesRemaining = user.TwoFactorEnabled ? await userManager.CountRecoveryCodesAsync(user) : 0
        };
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/GetTwoFactorStatus/GetTwoFactorStatusSummary.cs` (new)

```csharp
using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.GetTwoFactorStatus;

namespace Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

internal sealed class GetTwoFactorStatusSummary : Summary<GetTwoFactorStatusEndpoint>
{
    public GetTwoFactorStatusSummary()
    {
        Summary = "Returns the current user's two-factor sign-in status.";
        Description = "Reports whether two-factor sign-in is on and how many recovery codes are left.";

        Response(200, "The status.",
            contentType: MediaTypeNames.Application.Json,
            example: new GetTwoFactorStatusResponse
            {
                IsEnabled = true,
                RecoveryCodesRemaining = 10
            });

        Response(401, "No valid bearer token provided.");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/GetTwoFactorStatus/TwoFactorStatusDto.cs` (new)

```csharp
namespace Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

internal sealed record TwoFactorStatusDto
{
    public required bool IsEnabled { get; init; }

    public required int RecoveryCodesRemaining { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/ReplaceRecoveryCodes/ReplaceRecoveryCodesCommand.cs` (new)

```csharp
using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed record ReplaceRecoveryCodesCommand
    : ICommand<ReplaceRecoveryCodesDto>
{
    public required Ulid UserId { get; init; }

    public required string Password { get; init; }

    public required string Code { get; init; }

    public required bool IsRecoveryCode { get; init; }

    public required IReadOnlyCollection<string> CallerAuthenticationMethods { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/ReplaceRecoveryCodes/ReplaceRecoveryCodesCommandHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed class ReplaceRecoveryCodesCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    SessionStarter sessionStarter,
    TwoFactorNotifier notifier,
    ILogger<ReplaceRecoveryCodesCommandHandler> logger)
    : ICommandHandler<ReplaceRecoveryCodesCommand, ReplaceRecoveryCodesDto>
{
    private const int RecoveryCodeCount = 10;

    public async Task<ErrorOr<ReplaceRecoveryCodesDto>> HandleAsync(
        ReplaceRecoveryCodesCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<Replaced>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, ct) => ReplaceAsync(user, command, ct),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.CodesReplacedAction, SecurityMetrics.ResultOf(result.FirstError));
            return result.Errors;
        }

        var replaced = result.Value;

        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.CodesReplacedAction, SecurityMetrics.SuccessResult);
        logger.LogRecoveryCodesReplaced(command.UserId, command.IsRecoveryCode);

        await notifier.NotifyRecoveryCodesReplacedAsync(replaced.User);

        if (command.IsRecoveryCode)
        {
            await notifier.NotifyRecoveryCodeUsedAsync(replaced.User, replaced.RecoveryCodes.Count);
        }

        return new ReplaceRecoveryCodesDto
        {
            RecoveryCodes = replaced.RecoveryCodes,
            Tokens = replaced.Tokens,
            UserId = replaced.User.Id,
            Email = replaced.User.Email!
        };
    }

    private async Task<ErrorOr<Replaced>> ReplaceAsync(
        ApplicationUser user, ReplaceRecoveryCodesCommand command, CancellationToken cancellationToken)
    {
        if (!user.TwoFactorEnabled)
        {
            return TwoFactorErrors.NotOn;
        }

        var password = await verifier.VerifyPasswordAsync(user, command.Password);

        if (password.IsError)
        {
            return password.Errors;
        }

        var code = await verifier.VerifyCodeAsync(user, command.Code, command.IsRecoveryCode);

        if (code.IsError)
        {
            return code.Errors;
        }

        var recoveryCodes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount)
            ?? throw new InvalidOperationException("The recovery codes could not be saved.");

        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded("reset the failed count");

        var methods = SessionAuthenticationMethods.Continue(command.CallerAuthenticationMethods, user.TwoFactorEnabled);
        var tokens = await sessionStarter.StartAsync(user, methods, cancellationToken);

        return new Replaced(user, [.. recoveryCodes], tokens);
    }

    private sealed record Replaced(ApplicationUser User, IReadOnlyCollection<string> RecoveryCodes, TokenPair Tokens);
}

internal static partial class ReplaceRecoveryCodesCommandHandlerLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Recovery codes replaced by user {UserId}. Recovery code used to confirm: {IsRecoveryCode}")]
    public static partial void LogRecoveryCodesReplaced(
        this ILogger<ReplaceRecoveryCodesCommandHandler> logger, Ulid userId, bool isRecoveryCode);
}
```

#### `src/Neba.Api/Security/TwoFactor/ReplaceRecoveryCodes/ReplaceRecoveryCodesDto.cs` (new)

```csharp
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed record ReplaceRecoveryCodesDto
{
    public required IReadOnlyCollection<string> RecoveryCodes { get; init; }

    public required TokenPair Tokens { get; init; }

    public required Ulid UserId { get; init; }

    public required string Email { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/ReplaceRecoveryCodes/ReplaceRecoveryCodesEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed class ReplaceRecoveryCodesEndpoint(Messaging.ICommandHandler<ReplaceRecoveryCodesCommand, ReplaceRecoveryCodesDto> commandHandler)
    : Endpoint<ReplaceRecoveryCodesRequest, ReplaceRecoveryCodesResponse>
{
    public override void Configure()
    {
        Post("me/two-factor/recovery-codes");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<ReplaceRecoveryCodesRequest>>();

        Description(description => description
            .WithName("ReplaceRecoveryCodes")
            .WithTags("Authenticated")
            .Produces<ReplaceRecoveryCodesResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(ReplaceRecoveryCodesRequest req, CancellationToken ct)
    {
        // The user comes from the token, never the body, so a caller can only change their own account.
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var command = new ReplaceRecoveryCodesCommand
        {
            UserId = userId,
            Password = req.Password,
            Code = req.Code,
            IsRecoveryCode = req.IsRecoveryCode,
            CallerAuthenticationMethods = User.CallerAuthenticationMethods()
        };

        var result = await commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            await TwoFactorResultSender.SendAsync(
                result.FirstError, failure => AddError(failure), Send.ErrorsAsync, Send.UnauthorizedAsync, ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new ReplaceRecoveryCodesResponse
        {
            RecoveryCodes = dto.RecoveryCodes,
            AccessToken = dto.Tokens.AccessToken,
            RefreshToken = dto.Tokens.RefreshToken,
            ExpiresAt = dto.Tokens.ExpiresAt,
            UserId = dto.UserId.ToString(),
            Email = dto.Email
        }, ct);
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/ReplaceRecoveryCodes/ReplaceRecoveryCodesRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed class ReplaceRecoveryCodesRequestValidator : Validator<ReplaceRecoveryCodesRequest>
{
    public ReplaceRecoveryCodesRequestValidator()
    {
        RuleFor(r => r.Password).MustBePassword("ReplaceRecoveryCodesRequest");

        RuleFor(r => r.Code).MustBeCode("ReplaceRecoveryCodesRequest");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/ReplaceRecoveryCodes/ReplaceRecoveryCodesSummary.cs` (new)

```csharp
using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed class ReplaceRecoveryCodesSummary : Summary<ReplaceRecoveryCodesEndpoint>
{
    public ReplaceRecoveryCodesSummary()
    {
        Summary = "Replaces the recovery codes.";
        Description = "Checks the password and a code or recovery code, replaces every recovery code, ends other sessions and returns a new token pair that keeps the session sign-in methods. Emails the account.";

        Response(200, "New codes. Replace the stored tokens.",
            contentType: MediaTypeNames.Application.Json,
            example: new ReplaceRecoveryCodesResponse
            {
                RecoveryCodes = ["ABCDE-FGHIJ", "KLMNP-QRSTV"],
#pragma warning disable S6418
                AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
                RefreshToken = "abc123...",
#pragma warning restore S6418
                ExpiresAt = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
                UserId = "01JXXXXXXXXXXXXXXXXXXXXXXXXX",
                Email = "director@bowlneba.com"
            });

        Response(400, "Validation failed (missing or over-long field).");
        Response(401, "No valid bearer token provided.");
        Response(409, "Two-factor sign-in is not on, or the account is temporarily locked.");
        Response(422, "The password or the code is incorrect.");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/ResetTwoFactor/ResetTwoFactorCommand.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed record ResetTwoFactorCommand
    : ICommand<Deleted>
{
    public required Ulid UserId { get; init; }

    public required Ulid CallerUserId { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/ResetTwoFactor/ResetTwoFactorCommandHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed class ResetTwoFactorCommandHandler(
    UserManager<ApplicationUser> userManager,
    SecurityDbContext securityDbContext,
    LockedUserTransaction transaction,
    TwoFactorRemover remover,
    TwoFactorNotifier notifier,
    IDiscordNotifier discordNotifier,
    ILogger<ResetTwoFactorCommandHandler> logger)
    : ICommandHandler<ResetTwoFactorCommand, Deleted>
{
    private const string AlreadyOffResult = "already_off";

    private static readonly string NormalizedAdminRole = Roles.Admin.ToUpperInvariant();

    public async Task<ErrorOr<Deleted>> HandleAsync(ResetTwoFactorCommand command, CancellationToken cancellationToken)
    {
        if (command.UserId == command.CallerUserId)
        {
            return Refuse(ResetTwoFactorErrors.OwnAccount, "own_account");
        }

        // A missing user is already reset, as with any delete.
        var result = await transaction.ExecuteAsync<Outcome>(
            command.UserId,
            new Outcome(ResetUser: null),
            (user, ct) => ResetAsync(user, command.CallerUserId, ct),
            cancellationToken);

        if (result.IsError)
        {
            return Refuse(result.FirstError, "admin_only");
        }

        if (result.Value.ResetUser is not { } reset)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.ResetAction, AlreadyOffResult);
            return Result.Deleted;
        }

        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.ResetAction, SecurityMetrics.SuccessResult);
        logger.LogTwoFactorReset(command.UserId, command.CallerUserId);

        await notifier.NotifyResetAsync(reset);

        // The change is committed, so a cancelled request must not skip the alert.
        await discordNotifier.NotifyAsync(
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Two-factor sign-in reset",
                "Staff reset a user's two-factor sign-in.",
                new Dictionary<string, string>
                {
                    ["UserId"] = command.UserId.ToString(),
                    ["ResetByUserId"] = command.CallerUserId.ToString()
                }),
            CancellationToken.None);

        return Result.Deleted;
    }

    private static Error Refuse(Error error, string result)
    {
        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.ResetAction, result);
        return error;
    }

    private async Task<ErrorOr<Outcome>> ResetAsync(
        ApplicationUser user, Ulid callerUserId, CancellationToken cancellationToken)
    {
        // Both roles come from the store, so a demotion applies at once.
        if (await IsAdminAsync(user.Id, cancellationToken) && !await IsAdminAsync(callerUserId, cancellationToken))
        {
            return ResetTwoFactorErrors.AdminOnly;
        }

        if (!user.TwoFactorEnabled)
        {
            return new Outcome(ResetUser: null);
        }

        await remover.RemoveAsync(user);
        await RefreshTokenStore.RemoveAsync(userManager, user);

        return new Outcome(user);
    }

    private Task<bool> IsAdminAsync(Ulid userId, CancellationToken cancellationToken)
        => securityDbContext.UserRoles.AnyAsync(
            userRole => userRole.UserId == userId
                && securityDbContext.Roles.Any(role => role.Id == userRole.RoleId
                    && role.NormalizedName == NormalizedAdminRole),
            cancellationToken);

    private sealed record Outcome(ApplicationUser? ResetUser);
}

internal static partial class ResetTwoFactorCommandHandlerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Two-factor sign-in of user {UserId} reset by {CallerUserId}")]
    public static partial void LogTwoFactorReset(
        this ILogger<ResetTwoFactorCommandHandler> logger, Ulid userId, Ulid callerUserId);
}
```

#### `src/Neba.Api/Security/TwoFactor/ResetTwoFactor/ResetTwoFactorEndpoint.cs` (new)

```csharp
using System.Globalization;

using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.ResetTwoFactor;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed class ResetTwoFactorEndpoint(Messaging.ICommandHandler<ResetTwoFactorCommand, Deleted> commandHandler)
    : Endpoint<ResetTwoFactorRequest>
{
    public override void Configure()
    {
        Delete("users/{userId}/two-factor");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditUser.PolicyName);
        PreProcessor<NoStorePreProcessor<ResetTwoFactorRequest>>();

        Description(description => description
            .WithName("ResetTwoFactor")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(ResetTwoFactorRequest req, CancellationToken ct)
    {
        if (User.CallerUserId is not { } callerUserId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var command = new ResetTwoFactorCommand
        {
            UserId = Ulid.Parse(req.UserId, CultureInfo.InvariantCulture),
            CallerUserId = callerUserId
        };

        var result = await commandHandler.HandleAsync(command, ct);

        // Every error this command returns is a refusal.
        if (result.IsError)
        {
            await Send.ForbiddenAsync(ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/ResetTwoFactor/ResetTwoFactorErrors.cs` (new)

```csharp
using ErrorOr;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal static class ResetTwoFactorErrors
{
    public static Error OwnAccount
        => Error.Forbidden("ResetTwoFactor.OwnAccount", "You can't reset your own two-factor sign-in.");

    public static Error AdminOnly
        => Error.Forbidden("ResetTwoFactor.AdminOnly", "Only an Admin can reset an Admin's two-factor sign-in.");
}
```

#### `src/Neba.Api/Security/TwoFactor/ResetTwoFactor/ResetTwoFactorRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Security.ResetTwoFactor;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed class ResetTwoFactorRequestValidator : Validator<ResetTwoFactorRequest>
{
    public ResetTwoFactorRequestValidator()
    {
        RuleFor(r => r.UserId)
            .Must(id => Ulid.TryParse(id, out _))
            .WithErrorCode("ResetTwoFactorRequest.UserIdInvalid")
            .WithMessage("UserId must be a valid ULID.");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/ResetTwoFactor/ResetTwoFactorSummary.cs` (new)

```csharp
using FastEndpoints;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed class ResetTwoFactorSummary : Summary<ResetTwoFactorEndpoint>
{
    public ResetTwoFactorSummary()
    {
        Summary = "Resets another user's two-factor sign-in.";
        Description = "For someone who lost their device. Deletes the authenticator key and recovery codes, ends the sessions of that user, emails them and posts a staff alert. Never your own account; only an Admin may reset an Admin. Requires the System.EditUser permission.";

        Response(204, "Reset, or there was nothing to reset.");
        Response(400, "The user ID is not a valid ULID.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing permission, your own account, or an Admin target when you are not an Admin.");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/SignInWithTwoFactor/SignInWithTwoFactorCommand.cs` (new)

```csharp
using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed record SignInWithTwoFactorCommand
    : ICommand<SignInWithTwoFactorDto>
{
    public required Ulid UserId { get; init; }

    public required string Challenge { get; init; }

    public required string Code { get; init; }

    public required bool IsRecoveryCode { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/SignInWithTwoFactor/SignInWithTwoFactorCommandHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Contracts.Security;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed class SignInWithTwoFactorCommandHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    SessionStarter sessionStarter,
    TwoFactorNotifier notifier,
    ILogger<SignInWithTwoFactorCommandHandler> logger)
    : ICommandHandler<SignInWithTwoFactorCommand, SignInWithTwoFactorDto>
{
    public async Task<ErrorOr<SignInWithTwoFactorDto>> HandleAsync(
        SignInWithTwoFactorCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<SignedIn>(
            command.UserId,
            TwoFactorErrors.InvalidChallenge,
            (user, ct) => SignInAsync(user, command, ct),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorSignIn(SecurityMetrics.ResultOf(result.FirstError), command.IsRecoveryCode);
            logger.LogTwoFactorSignInRefused(command.UserId, result.FirstError.Code, command.IsRecoveryCode);
            return result.Errors;
        }

        var signedIn = result.Value;

        SecurityMetrics.RecordTwoFactorSignIn(SecurityMetrics.SuccessResult, command.IsRecoveryCode);
        logger.LogTwoFactorSignInSucceeded(command.UserId, command.IsRecoveryCode);

        if (command.IsRecoveryCode)
        {
            await notifier.NotifyRecoveryCodeUsedAsync(signedIn.User, signedIn.RecoveryCodesLeft);
        }

        return new SignInWithTwoFactorDto
        {
            Tokens = signedIn.Tokens,
            UserId = signedIn.User.Id,
            Email = signedIn.User.Email!
        };
    }

    private async Task<ErrorOr<SignedIn>> SignInAsync(
        ApplicationUser user, SignInWithTwoFactorCommand command, CancellationToken cancellationToken)
    {
        // The challenge is judged before lockout, so lock state shows only to someone who proved the password.
        var challengeValid = await userManager.VerifyUserTokenAsync(
            user, SignInChallengeTokenProvider.ProviderName, SignInChallengeTokenProvider.Purpose, command.Challenge);

        if (!challengeValid || !user.TwoFactorEnabled || !await signInManager.CanSignInAsync(user))
        {
            return TwoFactorErrors.InvalidChallenge;
        }

        var verification = await verifier.VerifyCodeAsync(user, command.Code, command.IsRecoveryCode);

        if (verification.IsError)
        {
            return verification.Errors;
        }

        // A new stamp spends this challenge.
        (await userManager.UpdateSecurityStampAsync(user)).EnsureSucceeded("spend the sign-in challenge");
        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded("reset the failed count");

        var tokens = await sessionStarter.StartAsync(user, AuthenticationMethods.TwoFactor, cancellationToken);
        var codesLeft = command.IsRecoveryCode ? await userManager.CountRecoveryCodesAsync(user) : 0;

        return new SignedIn(user, tokens, codesLeft);
    }

    private sealed record SignedIn(ApplicationUser User, TokenPair Tokens, int RecoveryCodesLeft);
}

internal static partial class SignInWithTwoFactorCommandHandlerLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "User {UserId} signed in with two factors. Recovery code: {IsRecoveryCode}")]
    public static partial void LogTwoFactorSignInSucceeded(
        this ILogger<SignInWithTwoFactorCommandHandler> logger, Ulid userId, bool isRecoveryCode);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Two-factor sign-in refused for user {UserId}: {ErrorCode}. Recovery code: {IsRecoveryCode}")]
    public static partial void LogTwoFactorSignInRefused(
        this ILogger<SignInWithTwoFactorCommandHandler> logger, Ulid userId, string errorCode, bool isRecoveryCode);
}
```

#### `src/Neba.Api/Security/TwoFactor/SignInWithTwoFactor/SignInWithTwoFactorDto.cs` (new)

```csharp
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed record SignInWithTwoFactorDto
{
    public required TokenPair Tokens { get; init; }

    public required Ulid UserId { get; init; }

    public required string Email { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/SignInWithTwoFactor/SignInWithTwoFactorEndpoint.cs` (new)

```csharp
using System.Globalization;

using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.SignInWithTwoFactor;
using Neba.Api.RateLimiting;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed class SignInWithTwoFactorEndpoint(
    Messaging.ICommandHandler<SignInWithTwoFactorCommand, SignInWithTwoFactorDto> commandHandler)
    : Endpoint<SignInWithTwoFactorRequest, SignInWithTwoFactorResponse>
{
    public override void Configure()
    {
        Post("login/two-factor");
        Group<SecurityEndpointGroup>();

        // The group applies the "public" limit; this endpoint's stricter policy replaces it.
        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TwoFactorSignInPolicy));

        AllowAnonymous();
        PreProcessor<NoStorePreProcessor<SignInWithTwoFactorRequest>>();

        Description(description => description
            .WithName("SignInWithTwoFactor")
            .WithTags("Public")
            .Produces<SignInWithTwoFactorResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests));
    }

    public override async Task HandleAsync(SignInWithTwoFactorRequest req, CancellationToken ct)
    {
        var command = new SignInWithTwoFactorCommand
        {
            UserId = Ulid.Parse(req.UserId, CultureInfo.InvariantCulture),
            Challenge = req.Challenge,
            Code = req.Code,
            IsRecoveryCode = req.IsRecoveryCode
        };

        var result = await commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            await TwoFactorResultSender.SendAsync(
                result.FirstError, failure => AddError(failure), Send.ErrorsAsync, Send.UnauthorizedAsync, ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new SignInWithTwoFactorResponse
        {
            AccessToken = dto.Tokens.AccessToken,
            RefreshToken = dto.Tokens.RefreshToken,
            ExpiresAt = dto.Tokens.ExpiresAt,
            UserId = dto.UserId.ToString(),
            Email = dto.Email
        }, ct);
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/SignInWithTwoFactor/SignInWithTwoFactorRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Security.SignInWithTwoFactor;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed class SignInWithTwoFactorRequestValidator : Validator<SignInWithTwoFactorRequest>
{
    // A data protection token for this purpose is a few hundred characters.
    private const int ChallengeMaxLength = 2048;

    public SignInWithTwoFactorRequestValidator()
    {
        RuleFor(r => r.UserId)
            .Must(id => Ulid.TryParse(id, out _))
            .WithErrorCode("SignInWithTwoFactorRequest.UserIdInvalid")
            .WithMessage("UserId must be a valid ULID.");

        RuleFor(r => r.Challenge)
            .NotEmpty()
            .WithErrorCode("SignInWithTwoFactorRequest.ChallengeRequired")
            .WithMessage("Challenge is required.")
            .MaximumLength(ChallengeMaxLength)
            .WithErrorCode("SignInWithTwoFactorRequest.ChallengeTooLong")
            .WithMessage($"Challenge must be {ChallengeMaxLength} characters or fewer.");

        RuleFor(r => r.Code).MustBeCode("SignInWithTwoFactorRequest");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/SignInWithTwoFactor/SignInWithTwoFactorSummary.cs` (new)

```csharp
using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.SignInWithTwoFactor;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed class SignInWithTwoFactorSummary : Summary<SignInWithTwoFactorEndpoint>
{
    public SignInWithTwoFactorSummary()
    {
        Summary = "Completes a two-factor sign-in.";
        Description = "Takes the challenge from the login step and an authenticator app code or a recovery code. Wrong codes count toward the same lockout as wrong passwords. A recovery code works once and emails the account.";

        Response(200, "Signed in.",
            contentType: MediaTypeNames.Application.Json,
            example: new SignInWithTwoFactorResponse
            {
#pragma warning disable S6418
                AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
                RefreshToken = "abc123...",
#pragma warning restore S6418
                ExpiresAt = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
                UserId = "01JXXXXXXXXXXXXXXXXXXXXXXXXX",
                Email = "director@bowlneba.com"
            });

        Response(400, "Validation failed (missing or over-long field, or malformed user ID).");
        Response(401, "The challenge is invalid, expired or already used. Start again with email and password.");
        Response(409, "Too many incorrect attempts; the account is temporarily locked.");
        Response(422, "The code is incorrect or already used.");
        Response(429, "Too many requests from this address.");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/StartTwoFactorSetup/StartTwoFactorSetupCommand.cs` (new)

```csharp
using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed record StartTwoFactorSetupCommand
    : ICommand<TwoFactorSetupDto>
{
    public required Ulid UserId { get; init; }

    public required string Password { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/StartTwoFactorSetup/StartTwoFactorSetupCommandHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed class StartTwoFactorSetupCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier)
    : ICommandHandler<StartTwoFactorSetupCommand, TwoFactorSetupDto>
{
    private const string Issuer = "BowlNEBA";

    public Task<ErrorOr<TwoFactorSetupDto>> HandleAsync(
        StartTwoFactorSetupCommand command, CancellationToken cancellationToken)
        => transaction.ExecuteAsync<TwoFactorSetupDto>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, _) => CreatePendingKeyAsync(user, command.Password),
            cancellationToken);

    private async Task<ErrorOr<TwoFactorSetupDto>> CreatePendingKeyAsync(ApplicationUser user, string password)
    {
        // A new key would overwrite the one the user signs in with.
        if (user.TwoFactorEnabled)
        {
            return TwoFactorErrors.AlreadyOn;
        }

        var check = await verifier.VerifyPasswordAsync(user, password);

        if (check.IsError)
        {
            return check.Errors;
        }

        (await userManager.ResetAuthenticatorKeyAsync(user)).EnsureSucceeded("create an authenticator key");

        var key = await userManager.GetAuthenticatorKeyAsync(user)
            ?? throw new InvalidOperationException("The new authenticator key could not be read.");

        return new TwoFactorSetupDto { SharedKey = key, AuthenticatorUri = BuildUri(user.Email!, key) };
    }

    // The format authenticator apps read. Identity has no builder for it.
    private static Uri BuildUri(string email, string key)
        => new($"otpauth://totp/{Issuer}:{Uri.EscapeDataString(email)}?secret={key}&issuer={Issuer}&digits=6");
}
```

#### `src/Neba.Api/Security/TwoFactor/StartTwoFactorSetup/StartTwoFactorSetupEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.StartTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed class StartTwoFactorSetupEndpoint(Messaging.ICommandHandler<StartTwoFactorSetupCommand, TwoFactorSetupDto> commandHandler)
    : Endpoint<StartTwoFactorSetupRequest, StartTwoFactorSetupResponse>
{
    public override void Configure()
    {
        Post("me/two-factor/authenticator-key");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<StartTwoFactorSetupRequest>>();

        Description(description => description
            .WithName("StartTwoFactorSetup")
            .WithTags("Authenticated")
            .Produces<StartTwoFactorSetupResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(StartTwoFactorSetupRequest req, CancellationToken ct)
    {
        // The user comes from the token, never the body, so a caller can only change their own account.
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var command = new StartTwoFactorSetupCommand
        {
            UserId = userId,
            Password = req.Password
        };

        var result = await commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            await TwoFactorResultSender.SendAsync(
                result.FirstError, failure => AddError(failure), Send.ErrorsAsync, Send.UnauthorizedAsync, ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new StartTwoFactorSetupResponse
        {
            SharedKey = dto.SharedKey,
            AuthenticatorUri = dto.AuthenticatorUri
        }, ct);
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/StartTwoFactorSetup/StartTwoFactorSetupRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using Neba.Api.Contracts.Security.StartTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed class StartTwoFactorSetupRequestValidator : Validator<StartTwoFactorSetupRequest>
{
    public StartTwoFactorSetupRequestValidator()
    {
        RuleFor(r => r.Password).MustBePassword("StartTwoFactorSetupRequest");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/StartTwoFactorSetup/StartTwoFactorSetupSummary.cs` (new)

```csharp
using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.StartTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed class StartTwoFactorSetupSummary : Summary<StartTwoFactorSetupEndpoint>
{
    public StartTwoFactorSetupSummary()
    {
        Summary = "Starts turning two-factor sign-in on.";
        Description = "Checks the password and creates a new pending authenticator key, replacing any earlier pending one. Two-factor sign-in stays off until a code from the key is confirmed.";

        Response(200, "The pending key.",
            contentType: MediaTypeNames.Application.Json,
            example: new StartTwoFactorSetupResponse
            {
#pragma warning disable S6418
                SharedKey = "JBSWY3DPEHPK3PXP",
#pragma warning restore S6418
#pragma warning disable S1075
                AuthenticatorUri = new Uri("otpauth://totp/BowlNEBA:director%40bowlneba.com?secret=JBSWY3DPEHPK3PXP&issuer=BowlNEBA&digits=6")
#pragma warning restore S1075
            });

        Response(400, "Validation failed (missing or over-long password).");
        Response(401, "No valid bearer token provided.");
        Response(409, "Two-factor sign-in is already on, or the account is temporarily locked.");
        Response(422, "The password is incorrect.");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/StartTwoFactorSetup/TwoFactorSetupDto.cs` (new)

```csharp
namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed record TwoFactorSetupDto
{
    public required string SharedKey { get; init; }

    public required Uri AuthenticatorUri { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/TurnOffTwoFactor/TurnOffTwoFactorCommand.cs` (new)

```csharp
using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed record TurnOffTwoFactorCommand
    : ICommand<TurnOffTwoFactorDto>
{
    public required Ulid UserId { get; init; }

    public required string Password { get; init; }

    public required string Code { get; init; }

    public required bool IsRecoveryCode { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/TurnOffTwoFactor/TurnOffTwoFactorCommandHandler.cs` (new)

```csharp
using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Contracts.Security;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed class TurnOffTwoFactorCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    TwoFactorRemover remover,
    SessionStarter sessionStarter,
    TwoFactorNotifier notifier,
    ILogger<TurnOffTwoFactorCommandHandler> logger)
    : ICommandHandler<TurnOffTwoFactorCommand, TurnOffTwoFactorDto>
{
    private const string AlreadyOffResult = "already_off";

    public async Task<ErrorOr<TurnOffTwoFactorDto>> HandleAsync(
        TurnOffTwoFactorCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<TurnedOff>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, ct) => TurnOffAsync(user, command, ct),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOffAction, SecurityMetrics.ResultOf(result.FirstError));
            return result.Errors;
        }

        var (user, tokens) = result.Value;

        if (tokens is null)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOffAction, AlreadyOffResult);
            return new TurnOffTwoFactorDto { Session = null };
        }

        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOffAction, SecurityMetrics.SuccessResult);
        logger.LogTwoFactorTurnedOff(command.UserId, command.IsRecoveryCode);

        await notifier.NotifyTurnedOffAsync(user);

        if (command.IsRecoveryCode)
        {
            // No count: turning off deleted the rest.
            await notifier.NotifyRecoveryCodeUsedAsync(user, codesLeft: null);
        }

        return new TurnOffTwoFactorDto
        {
            Session = new NewSession { Tokens = tokens, UserId = user.Id, Email = user.Email! }
        };
    }

    private async Task<ErrorOr<TurnedOff>> TurnOffAsync(
        ApplicationUser user, TurnOffTwoFactorCommand command, CancellationToken cancellationToken)
    {
        // Nothing to change, so nothing is checked.
        if (!user.TwoFactorEnabled)
        {
            return new TurnedOff(user, Tokens: null);
        }

        var password = await verifier.VerifyPasswordAsync(user, command.Password);

        if (password.IsError)
        {
            return password.Errors;
        }

        var code = await verifier.VerifyCodeAsync(user, command.Code, command.IsRecoveryCode);

        if (code.IsError)
        {
            return code.Errors;
        }

        await remover.RemoveAsync(user);
        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded("reset the failed count");

        var tokens = await sessionStarter.StartAsync(user, AuthenticationMethods.PasswordOnly, cancellationToken);

        return new TurnedOff(user, tokens);
    }

    private sealed record TurnedOff(ApplicationUser User, TokenPair? Tokens);
}

internal static partial class TurnOffTwoFactorCommandHandlerLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Two-factor sign-in turned off by user {UserId}. Recovery code used to confirm: {IsRecoveryCode}")]
    public static partial void LogTwoFactorTurnedOff(
        this ILogger<TurnOffTwoFactorCommandHandler> logger, Ulid userId, bool isRecoveryCode);
}
```

#### `src/Neba.Api/Security/TwoFactor/TurnOffTwoFactor/TurnOffTwoFactorDto.cs` (new)

```csharp
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed record TurnOffTwoFactorDto
{
    /// <summary>The new session, or null when two-factor was already off and nothing changed.</summary>
    public required NewSession? Session { get; init; }
}

internal sealed record NewSession
{
    public required TokenPair Tokens { get; init; }

    public required Ulid UserId { get; init; }

    public required string Email { get; init; }
}
```

#### `src/Neba.Api/Security/TwoFactor/TurnOffTwoFactor/TurnOffTwoFactorEndpoint.cs` (new)

```csharp
using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.TurnOffTwoFactor;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed class TurnOffTwoFactorEndpoint(Messaging.ICommandHandler<TurnOffTwoFactorCommand, TurnOffTwoFactorDto> commandHandler)
    : Endpoint<TurnOffTwoFactorRequest, TurnOffTwoFactorResponse>
{
    public override void Configure()
    {
        Delete("me/two-factor");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<TurnOffTwoFactorRequest>>();

        Description(description => description
            .WithName("TurnOffTwoFactor")
            .WithTags("Authenticated")
            .Produces<TurnOffTwoFactorResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(TurnOffTwoFactorRequest req, CancellationToken ct)
    {
        // The user comes from the token, never the body, so a caller can only change their own account.
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var command = new TurnOffTwoFactorCommand
        {
            UserId = userId,
            Password = req.Password,
            Code = req.Code,
            IsRecoveryCode = req.IsRecoveryCode
        };

        var result = await commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            await TwoFactorResultSender.SendAsync(
                result.FirstError, failure => AddError(failure), Send.ErrorsAsync, Send.UnauthorizedAsync, ct);
            // Stryker disable once Statement
            return;
        }

        if (result.Value.Session is not { } session)
        {
            await Send.NoContentAsync(ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(new TurnOffTwoFactorResponse
        {
            AccessToken = session.Tokens.AccessToken,
            RefreshToken = session.Tokens.RefreshToken,
            ExpiresAt = session.Tokens.ExpiresAt,
            UserId = session.UserId.ToString(),
            Email = session.Email
        }, ct);
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/TurnOffTwoFactor/TurnOffTwoFactorRequestValidator.cs` (new)

```csharp
using FastEndpoints;

using Neba.Api.Contracts.Security.TurnOffTwoFactor;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed class TurnOffTwoFactorRequestValidator : Validator<TurnOffTwoFactorRequest>
{
    public TurnOffTwoFactorRequestValidator()
    {
        RuleFor(r => r.Password).MustBePassword("TurnOffTwoFactorRequest");

        RuleFor(r => r.Code).MustBeCode("TurnOffTwoFactorRequest");
    }
}
```

#### `src/Neba.Api/Security/TwoFactor/TurnOffTwoFactor/TurnOffTwoFactorSummary.cs` (new)

```csharp
using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.TurnOffTwoFactor;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed class TurnOffTwoFactorSummary : Summary<TurnOffTwoFactorEndpoint>
{
    public TurnOffTwoFactorSummary()
    {
        Summary = "Turns two-factor sign-in off.";
        Description = "Checks the password and a code or recovery code, deletes the authenticator key and recovery codes, ends other sessions and returns a new token pair. Emails the account.";

        Response(200, "Turned off. Replace the stored tokens.",
            contentType: MediaTypeNames.Application.Json,
            example: new TurnOffTwoFactorResponse
            {
#pragma warning disable S6418
                AccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
                RefreshToken = "abc123...",
#pragma warning restore S6418
                ExpiresAt = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
                UserId = "01JXXXXXXXXXXXXXXXXXXXXXXXXX",
                Email = "director@bowlneba.com"
            });

        Response(204, "Two-factor sign-in was already off. Nothing changed.");
        Response(400, "Validation failed (missing or over-long field).");
        Response(401, "No valid bearer token provided.");
        Response(409, "The account is temporarily locked.");
        Response(422, "The password or the code is incorrect.");
    }
}
```

### Code: emails

#### `src/Neba.Api/Security/Emails/RecoveryCodeUsedEmail.cs` (new)

```csharp
using System.Net;

using Neba.Api.Email;

namespace Neba.Api.Security.Emails;

internal sealed class RecoveryCodeUsedEmail(string websiteBaseUrl, int? codesLeft)
{
    public string ToHtmlBody()
    {
        var link = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/forgot-password");
        var settingsLink = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/two-factor");
        var remaining = codesLeft is { } count ? $"Recovery codes left: {count}. " : string.Empty;
        return EmailLayout.Wrap($"""
            <h1 style="margin:0 0 20px;font-size:22px;color:#1a3a6e;font-weight:700;">A recovery code was used</h1>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              One of the recovery codes for your BowlNEBA account was just used. {remaining}<a href="{settingsLink}" style="color:#1a3a6e;">Review two-factor sign-in</a>.
            </p>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              If this was not you, <a href="{link}" style="color:#1a3a6e;">reset your password</a> right away and contact BowlNEBA support (website@bowlneba.com).
            </p>
            """, websiteBaseUrl);
    }
}
```

#### `src/Neba.Api/Security/Emails/RecoveryCodesReplacedEmail.cs` (new)

```csharp
using System.Net;

using Neba.Api.Email;

namespace Neba.Api.Security.Emails;

internal sealed class RecoveryCodesReplacedEmail(string websiteBaseUrl)
{
    public string ToHtmlBody()
    {
        var link = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/forgot-password");
        return EmailLayout.Wrap($"""
            <h1 style="margin:0 0 20px;font-size:22px;color:#1a3a6e;font-weight:700;">You have new recovery codes</h1>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              New recovery codes were created for your BowlNEBA account. The old ones no longer work.
            </p>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              If this was not you, <a href="{link}" style="color:#1a3a6e;">reset your password</a> right away and contact BowlNEBA support (website@bowlneba.com).
            </p>
            """, websiteBaseUrl);
    }
}
```

#### `src/Neba.Api/Security/Emails/TwoFactorResetEmail.cs` (new)

```csharp
using System.Net;

using Neba.Api.Email;

namespace Neba.Api.Security.Emails;

internal sealed class TwoFactorResetEmail(string websiteBaseUrl)
{
    public string ToHtmlBody()
    {
        var link = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/forgot-password");
        return EmailLayout.Wrap($"""
            <h1 style="margin:0 0 20px;font-size:22px;color:#1a3a6e;font-weight:700;">Two-factor sign-in was reset</h1>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              BowlNEBA staff reset two-factor sign-in on your account and signed you out. Sign in with your password, then turn it on again.
            </p>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              If you did not ask for this, <a href="{link}" style="color:#1a3a6e;">reset your password</a> and contact BowlNEBA support (website@bowlneba.com).
            </p>
            """, websiteBaseUrl);
    }
}
```

#### `src/Neba.Api/Security/Emails/TwoFactorTurnedOffEmail.cs` (new)

```csharp
using System.Net;

using Neba.Api.Email;

namespace Neba.Api.Security.Emails;

internal sealed class TwoFactorTurnedOffEmail(string websiteBaseUrl)
{
    public string ToHtmlBody()
    {
        var link = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/forgot-password");
        var settingsLink = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/two-factor");
        return EmailLayout.Wrap($"""
            <h1 style="margin:0 0 20px;font-size:22px;color:#1a3a6e;font-weight:700;">Two-factor sign-in is off</h1>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              Your BowlNEBA account no longer asks for a code when you sign in. <a href="{settingsLink}" style="color:#1a3a6e;">Review two-factor sign-in</a>.
            </p>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              If this was not you, <a href="{link}" style="color:#1a3a6e;">reset your password</a> right away and contact BowlNEBA support (website@bowlneba.com).
            </p>
            """, websiteBaseUrl);
    }
}
```

#### `src/Neba.Api/Security/Emails/TwoFactorTurnedOnEmail.cs` (new)

```csharp
using System.Net;

using Neba.Api.Email;

namespace Neba.Api.Security.Emails;

internal sealed class TwoFactorTurnedOnEmail(string websiteBaseUrl)
{
    public string ToHtmlBody()
    {
        var link = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/forgot-password");
        return EmailLayout.Wrap($"""
            <h1 style="margin:0 0 20px;font-size:22px;color:#1a3a6e;font-weight:700;">Two-factor sign-in is on</h1>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              Your BowlNEBA account now asks for a code from your authenticator app when you sign in.
            </p>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              If this was not you, <a href="{link}" style="color:#1a3a6e;">reset your password</a> right away and contact BowlNEBA support (website@bowlneba.com).
            </p>
            """, websiteBaseUrl);
    }
}
```

### Code: website changes that Phase 1 needs

#### `src/Neba.Website.Server/Account/AccountConfiguration.cs` (change)

```diff
diff --git a/src/Neba.Website.Server/Account/AccountConfiguration.cs b/src/Neba.Website.Server/Account/AccountConfiguration.cs
index e4b757dd..0ff08403 100644
--- a/src/Neba.Website.Server/Account/AccountConfiguration.cs
+++ b/src/Neba.Website.Server/Account/AccountConfiguration.cs
@@ -56,7 +56,8 @@ internal static class AccountConfiguration
 
             services
                 .AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>()
-                .AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
+                .AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>()
+                .AddSingleton<IAuthorizationHandler, MfaAuthorizationHandler>();
 
             services.AddCascadingAuthenticationState();
 
```

#### `src/Neba.Website.Server/Account/Login/Login.razor` (change)

```diff
diff --git a/src/Neba.Website.Server/Account/Login/Login.razor b/src/Neba.Website.Server/Account/Login/Login.razor
index b880e38a..1ce11099 100644
--- a/src/Neba.Website.Server/Account/Login/Login.razor
+++ b/src/Neba.Website.Server/Account/Login/Login.razor
@@ -129,8 +129,17 @@
         }
 
         var login = response.Content;
-        var principal = SecurityClaimsBuilder.BuildPrincipal(login.AccessToken, login.UserId, login.Email);
-        var properties = SecurityClaimsBuilder.BuildAuthenticationProperties(login.AccessToken, login.RefreshToken);
+
+        // No tokens means a code is still needed. This page cannot take one yet, so nobody is signed in.
+        if (login is not { AccessToken: { } accessToken, RefreshToken: { } refreshToken, Email: { } email })
+        {
+            _error = "This account uses two-factor sign-in, which this page does not support yet.";
+            _isSubmitting = false;
+            return;
+        }
+
+        var principal = SecurityClaimsBuilder.BuildPrincipal(accessToken, login.UserId, email);
+        var properties = SecurityClaimsBuilder.BuildAuthenticationProperties(accessToken, refreshToken);
 
         await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
 
```

#### `src/Neba.Website.Server/Account/SecurityClaimsBuilder.cs` (change)

```diff
diff --git a/src/Neba.Website.Server/Account/SecurityClaimsBuilder.cs b/src/Neba.Website.Server/Account/SecurityClaimsBuilder.cs
index a4496464..549ea89c 100644
--- a/src/Neba.Website.Server/Account/SecurityClaimsBuilder.cs
+++ b/src/Neba.Website.Server/Account/SecurityClaimsBuilder.cs
@@ -49,10 +49,11 @@ internal static class SecurityClaimsBuilder
 
         foreach (var jwtClaim in ParseJwtPayload(accessToken))
         {
-            // Pick up role claims and any custom claims (e.g. usbc_id) from the JWT
+            // Pick up role claims and any custom claims (e.g. usbc_id, amr) from the JWT
             if (jwtClaim.Type == ClaimTypes.Role
                 || jwtClaim.Type == "usbc_id"
-                || jwtClaim.Type == Permissions.ClaimType)
+                || jwtClaim.Type == Permissions.ClaimType
+                || jwtClaim.Type == AuthenticationMethods.ClaimType)
             {
                 claims.Add(jwtClaim);
             }
```

### Code: policy docs and ubiquitous language

#### `docs/policies/README.md` (change)

```diff
diff --git a/docs/policies/README.md b/docs/policies/README.md
index 0289152f..9ade0940 100644
--- a/docs/policies/README.md
+++ b/docs/policies/README.md
@@ -12,8 +12,10 @@ Source of truth is code — this table describes it for reviewers and help-doc a
 
 | Policy | Kind | Satisfied by | Enforced at | Details |
 | --- | --- | --- | --- | --- |
-| `Authenticated` | Static | Any signed-in user (no specific permission/role) | `LogoutEndpoint`, `GetCurrentUserEndpoint`, `ChangePasswordEndpoint` (`POST /security/password/change`; acts only on the caller's own account, taken from the token) | [change-password.md](../help/change-password.md) |
+| `Authenticated` | Static | Any signed-in user (no specific permission/role) | `LogoutEndpoint`, `GetCurrentUserEndpoint`, `ChangePasswordEndpoint` (`POST /security/password/change`); the own-account two-factor endpoints: `GetTwoFactorStatusEndpoint` (`GET /security/me/two-factor`), `StartTwoFactorSetupEndpoint` (`POST /security/me/two-factor/authenticator-key`), `ConfirmTwoFactorSetupEndpoint` (`PUT /security/me/two-factor`), `ReplaceRecoveryCodesEndpoint` (`POST /security/me/two-factor/recovery-codes`), `TurnOffTwoFactorEndpoint` (`DELETE /security/me/two-factor`). Each acts only on the caller's own account, taken from the token | [change-password.md](../help/change-password.md) |
 | `Permission:{value}` | Dynamic (one per `Permissions` value, resolved by `PermissionPolicyProvider`) | Caller holds the single named permission claim (e.g. `Permission:Read`, `Permission:News.DeleteArticle`, `Permission:System.EditUser`) | Any endpoint calling `.Policies(Permissions.X.PolicyName)` | — |
+| `Permission:System.EditUser` | Dynamic (single permission) | Caller holds `System.EditUser`; Admin (through `Permissions.List`) and Webmaster (seeded). Resetting an Admin also takes the Admin role | `ResetTwoFactorEndpoint` (`DELETE /security/users/{userId}/two-factor`): refuses the caller's own account, and refuses a non-Admin who targets an Admin (both 403) | — |
+| `MfaPermission:{value}` | Dynamic (one per `Permissions` value, resolved by `PermissionPolicyProvider`) | Caller holds the permission **and** the session signed in with a second factor (`amr` contains `mfa`) | Registered for both the API and the website. No endpoint or page uses it yet | [mfa-permission.md](mfa-permission.md) |
 | `CanManageArticles` | Static, OR-of-many | Any permission in `Permissions.ArticleManagementPermissions` (`News.CreateArticle` or `News.DeleteArticle`) | Registered via `AddNebaPolicies()` (API and Website); drives status-badge visibility only in `ArticleCard.razor`, `NewsDetail.razor`, `NewsList.razor` — every actual page/action (Create Article, Delete) gates on the specific `Permission:News.CreateArticle` / `Permission:News.DeleteArticle` policy matching its own endpoint, not this one | [can-manage-articles.md](can-manage-articles.md) |
 | `CanManageSponsors` | Static, OR-of-many | Any permission in `Permissions.SponsorManagementPermissions` (`Sponsors.CreateSponsor` or `Sponsors.EditSponsor`) | Registered via `AddNebaPolicies()` (API and Website); drives Active/Inactive badge and Inactive Sponsors section visibility only in `Sponsors.razor` and `SponsorDetail.razor` — the Create/Edit Sponsor pages and actions gate on the specific `Permission:Sponsors.CreateSponsor` / `Permission:Sponsors.EditSponsor` policy matching their own endpoint, not this one | [can-manage-sponsors.md](can-manage-sponsors.md) |
 | `CanManageTournaments` | Static, OR-of-many | Any permission in `Permissions.TournamentManagementPermissions` (`Tournaments.CreateTournament`, `Tournaments.ManageTournamentSponsors`, `Tournaments.EditTournament`, `Tournaments.DeleteTournament`, `Tournaments.ManageTournamentStatus`) | Registered via `AddNebaPolicies()` (API and Website); consumed via `User.HasAnyPermission(PermissionCatalog.TournamentManagementPermissions)` in `GetTournamentEndpoint.cs` and `ListTournamentsInSeasonEndpoint.cs` — every individual tournament action still gates on its own specific `Permission:{value}` policy (e.g. `Permission:Tournaments.CreateTournament`) in addition to this OR-set. | — |
```

#### `docs/policies/mfa-permission.md` (new)

```markdown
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
```

#### `docs/ubiquitous-language.md` (change)

```diff
diff --git a/docs/ubiquitous-language.md b/docs/ubiquitous-language.md
index 16b5bd0a..1992cb2c 100644
--- a/docs/ubiquitous-language.md
+++ b/docs/ubiquitous-language.md
@@ -2727,7 +2727,7 @@ Not the Vincent Hall Memorial Series (formerly the Paul Forry Memorial Cup). Cup
 
 ### Application User
 
-**Definition**: An ASP.NET Identity account used to authenticate against the NEBA API — admin/staff login, not a public Bowler profile. Separate bounded context from `Bowlers`; the optional `UsbcId` is a typed link to a bowler's USBC number, not a foreign key to the `Bowler` aggregate.
+**Definition**: An ASP.NET Identity account used to authenticate against the NEBA API — admin/staff login, not a public Bowler profile. Separate bounded context from `Bowlers`; the optional `UsbcId` is a typed link to a bowler's USBC number, not a foreign key to the `Bowler` aggregate. An Application User may turn on Two-Factor Sign-In.
 
 **In Code**:
 
@@ -2770,21 +2770,101 @@ Not the Vincent Hall Memorial Series (formerly the Paul Forry Memorial Cup). Cup
 
 - Namespace: `Neba.Api.Security.Domain`
 - Type: `TokenPair` (record: `AccessToken`, `RefreshToken`, `ExpiresAt`)
+- The access token carries the session's Authentication Methods
 
 ---
 
 ### Stored Refresh Token
 
-**Definition**: The server-side record of an issued refresh token, kept via ASP.NET Identity's authentication token store. Holds a SHA-256 hash of the raw token (never the raw value) plus the issue time, so validity can be checked without retaining the secret itself. One stored token per user — issuing a new one overwrites the previous, which is how rotation is enforced (see `RefreshTokenStore`).
+**Definition**: The server-side record of a user's refresh tokens, kept via ASP.NET Identity's authentication token store. Holds SHA-256 hashes of the raw tokens (never the raw values), the issue time and the session's Authentication Methods. One record per user: a new sign-in overwrites it, and a refresh rotates the token within it (see `RefreshTokenStore`).
 
 **In Code**:
 
 - Namespace: `Neba.Api.Security.Domain`
-- Type: `StoredRefreshToken` (record: `Hash`, `IssuedAt`)
+- Type: `StoredRefreshToken` (record: `Slots`, `IssuedAt`, `AuthenticationMethods`)
 - Helper: `RefreshTokenStore` (centralizes the Identity token-provider/name pair and store/retrieve/remove operations)
 
 ---
 
+### Two-Factor Sign-In
+
+**Definition**: An optional second step at sign-in. After the password, the user enters a code from an authenticator app, or a Recovery Code. Each user turns it on and off for their own account.
+
+**In Code**:
+
+- Namespace: `Neba.Api.Security.TwoFactor`
+- Flag: `ApplicationUser.TwoFactorEnabled`
+
+---
+
+### Authenticator Key
+
+**Definition**: The secret shared between a user's account and their authenticator app, from which both work out the six-digit code. Stored encrypted. It is pending until the user confirms it with a code.
+
+**In Code**:
+
+- Namespace: `Neba.Api.Security.Domain`
+- Token names: `TwoFactorTokens`
+
+---
+
+### Recovery Code
+
+**Definition**: A single-use code that stands in for the authenticator app. Ten are issued when Two-Factor Sign-In is turned on, shown once and stored only as hashes. Issuing new ones makes the old ones useless.
+
+**In Code**:
+
+- Namespace: `Neba.Api.Security.TwoFactor`
+- Check: `SecondFactorVerifier`
+
+---
+
+### Sign-In Challenge
+
+**Definition**: Proof that the password step succeeded, handed to the caller in place of a Token Pair. Lasts five minutes, works once and is never stored.
+
+**In Code**:
+
+- Namespace: `Neba.Api.Security`
+- Type: `SignInChallengeTokenProvider`
+
+---
+
+### Authentication Methods
+
+**Definition**: How the current session signed in: `pwd` (password), `otp` (one-time code) and `mfa` (more than one factor). Carried in the access token as `amr` claims and kept with the Stored Refresh Token.
+
+**In Code**:
+
+- Namespace: `Neba.Api.Contracts.Security`
+- Type: `AuthenticationMethods`
+- Rule: `SessionAuthenticationMethods` (`Neba.Api.Security.Domain`)
+
+---
+
+### Two-Factor Session
+
+**Definition**: A session whose Authentication Methods include `mfa`. A recovery-code sign-in counts. Turning Two-Factor Sign-In on does not make the current session one.
+
+**In Code**:
+
+- Namespace: `Neba.Api.Contracts.Security`
+- Check: `ClaimsPrincipal.SignedInWithTwoFactor`
+- Policy: `MfaPermission:{value}`
+
+---
+
+### Two-Factor Reset
+
+**Definition**: A staff action that removes another user's Authenticator Key and Recovery Codes, turns Two-Factor Sign-In off and ends their refresh token. Only an Admin may reset an Admin. No one resets their own account this way.
+
+**In Code**:
+
+- Namespace: `Neba.Api.Security.TwoFactor.ResetTwoFactor`
+- Type: `ResetTwoFactorCommand`
+
+---
+
 ## Maintaining This Document
 
 This is a **living document**. As the project evolves:
```

### Tests

Paths are relative to `tests/`. I = integration, U = unit. Component `Security` unless the existing file uses another. Groups are commit-sized.

**Things that break first**
1. `Neba.Api.Tests/Encryption/EncryptionConfigurationTests.cs`: `ProductionSettings()` holds only `BowlerPii`, so success cases fail once `AuthenticatorSecrets` is validated at startup.
2. Optional tokens on `LoginResponse` break the build (warnings are errors) in `Neba.Website.Server/Account/Login/Login.razor`, so the two-step sign-in commit needs a small website change that fails closed. `SecurityApiHost.LoginPermissionsAsync` needs a null check.
3. `SecurityApiHost` runs as Production, where a local private key is rejected: register `IEncryptor<AuthenticatorSecrets>` (`Encryptor` over `LocalKeyWrapper` with a generated RSA key) and `IHasher<AuthenticatorSecrets>` by hand, not through `AddEncryption()`.
4. Locked-transaction handler tests must pass the scoped `SecurityDbContext` the user store uses, not `fixture.CreateDbContext()`.
5. The fixture context has no retry strategy; the host's does. Each locked-transaction use case needs at least one host test.
6. The fixture has no request. For a user with two-factor on, `CheckPasswordSignInAsync` looks for a remembered device, so a test must set `SignInManager.Context` to a `DefaultHttpContext` whose `RequestServices` is the scope's provider.

**Shared test infrastructure**
- `Neba.TestFactory`: `StoredRefreshTokenFactory` (authentication methods, default `["pwd"]`); `TestAccessTokenFactory` (optional methods); `ApplicationUserFactory` (`twoFactorEnabled = false`); `SecurityDbContextFixture` (register the store and both providers, ideally through the production registration method); new `TestAuthenticatorSecrets` (encryptor and hasher, plus a variant whose key wrapper throws), `AuthenticatorCodeFactory` (codes from a shared key against the real clock), `UserManagerWithoutKeyVaultFactory` (a manager whose store cannot reach Key Vault) and `TwoFactorUserSeeder` (turns two-factor on through `UserManager`).
- `Neba.Api.Tests/Security/SecurityApiHost.cs`: test encryptor and hasher; per commit, add endpoints and validators to `HostedTypes`, register handlers, take `IEmailSender` and `IDiscordNotifier` doubles, add rate limiting. Rerun its callers (`UserReadAuthorizationTests`, `UpdateUserEndpointIntegrationTests`, `UserPermissionOverrideAuditIntegrationTests`).
- New `Neba.Api.Tests/Security/TwoFactor/MfaGateApiHost.cs` with the test-only gated endpoint: real JWT through `AddSecurity()`, FastEndpoints scoped to that one type, a dead connection string (proves the gate reads no database).

**Key and configuration**
- I `EncryptionConfigurationTests`: new key in `ProductionSettings()`; startup fails on a missing or bad URI or hash key; both keys resolve; dev settings round-trip; the two hash keys differ.
- U `InfrastructureConfigurationTests`: new encryptor and hasher registered. I `AppHost/PiiVaultAccessTests`: new hash-key secret in `piivault` only.
- Workflow mappings are checked by review.

**Authentication methods through tokens**
- U `JwtTokenServiceTests` (one `amr` claim per value), `CallerClaimsExtensionsTests` (both claim types, never null), new `Domain/SessionAuthenticationMethodsTests` (never adds `mfa`).
- I `RefreshTokenStoreTests` (round trip; missing or null reads `["pwd"]`), `LoginCommandHandlerIntegrationTests` (`["pwd"]`), `RefreshTokenCommandHandlerIntegrationTests` (rotation and grace bridge keep `mfa`; old record is `pwd`), `ChangePasswordCommandHandlerIntegrationTests` (keep, drop, never add).
- U `ChangePasswordEndpointTests`: strict match includes methods. Signature fixes in `UpdateUserCommandHandlerTests` and `SetPasswordFromTokenCommandHandlerIntegrationTests`.

**The gate and the cookie**
- U `PermissionsTests`, `PermissionPolicyProviderTests`, new `MfaAuthorizationHandlerTests` (short or mapped claim type; `pwd` or `otp` alone fail), `ClaimsPrincipalPermissionExtensionsTests`, `SecurityConfigurationTests` (handler registered).
- I new `TwoFactor/MfaGateAuthorizationTests`: 401, 403 without `mfa`, 403 without permission, 200 with both.
- I same host: a request with only the website cookie is refused on an API route and still reaches `/background-jobs`.
- U `Neba.Website.Tests`: `AccountConfigurationTests` (handler registered), `SecurityClaimsBuilderTests` (copies `amr` as string or array).

**Identity store and token providers** (I, under `Security/TwoFactor/`)
- `EncryptedTwoFactorUserStoreTests`: key stored as envelope and reads back; 10 codes stored as hashes; redeem once and the rest still work; lower case, spaces and `-` accepted; per-user hashes; parallel redemption succeeds once; pin the two Identity token names.
- `SingleUseAuthenticatorTokenProviderTests`: valid once; replay refused including spaced and leading-zero forms; wrong code stores nothing; old entries dropped (`FakeTimeProvider`); no raw code stored; parallel use once; `CanGenerate...` works with a throwing wrapper, validate throws.
- `SignInChallengeTokenProviderTests`: right user only; refused after stamp renewal or lifespan; reset and invite tokens refused, and the reverse.
- `AuthenticationTokenAuditTests` (collection `AuditConfigurationSequential`): saving key or codes writes no audit event. U `SecurityConfigurationTests`: registrations and five minutes.

**Existing rate limits** (first commit)
- I new under `RateLimiting/`: `RateLimitedEndpointHost`, `ForgotPasswordEndpointRateLimitTests`, `SearchBowlersEndpointRateLimitTests`: real FastEndpoints host, production endpoints and groups, real `AddRateLimiting`, strict mocked handlers.

**Two-step sign-in**
- I `LoginCommandHandlerIntegrationTests`: on returns challenge, no tokens or record; wrong password gives no challenge; works with Key Vault down; keeps the failed count.
- U `LoginEndpointTests` (new snapshot, no-store), `LoginSummaryTests` (200, 400, 401 replaces 422), and validator, summary and endpoint tests for step two.
- Single use of a recovery code is proven by sequential reuse: in a parallel spend at sign-in the loser gets 401, because the new security stamp voids every challenge for that user.
- I step-two handler: app and recovery code give `["pwd","otp","mfa"]`; every bad-challenge case is 401, even when locked; wrong code counted, fifth is 409; two parallel wrong codes both count; one challenge signs in once; Key Vault down counts nothing and recovery still works; email failure leaves the sign-in.
- I `LockedUserTransactionTests`, `SecondFactorVerifierTests` (what the handler tests do not pin); host test of login, step two, refresh keeping `mfa`, `no-store`, 400 shape.
- `RateLimiting/TwoFactorSignInEndpointRateLimitTests` on a real FastEndpoints host; I change-password resets the failed count; U recovery-code email, `TwoFactorNotifierTests`, `SecurityMetricsTests`.
- U new `Auditing/TwoFactorContractRedactionTests` (extended in later commits; `isRecoveryCode` survives scrubbing, `code` does not); `Neba.Website.Tests` `LoginTests`: a challenge signs nobody in.

**Status and turning on**
- U endpoint, summary, validator tests per use case.
- I status (no Key Vault); start (issuer, new key each time, 409 leaves the live key, wrong password counted); confirm (10 codes, `["pwd"]` pair, old refresh token dead, wrong code counted, confirm code cannot be replayed, parallel confirm once, Key Vault down rolls back).
- I new `TwoFactorSelfServiceEndpointIntegrationTests` (401, `no-store`, setup to two-step sign-in). U turned-on email, metrics, `FakeLogger` assertions.

**New codes and turning off**
- U set as above. I replace (old codes dead, methods kept, both emails after a recovery code, count resets only after both pass, parallel once); turn off (three rows gone, `["pwd"]`, 204 when already off with no effect, Key Vault down with a recovery code works); `TwoFactorRemoverTests`; host proves `DELETE` with a body binds. U two emails.

**Staff reset and `GetUser`**
- U endpoint, summary, validator. I handler (one email, one IDs-only alert, own account 403, Admin rules, role read from store, unknown and already-off 204 without effects, email failure leaves the reset). I authorization host test, including a demoted caller whose token still says Admin.
- I `GetUserQueryHandlerTests` (value; same `Version`), U `GetUserEndpointTests`, `TwoFactorResetEmail` tests; factories gain `twoFactorEnabled = false`.
- `tests/e2e/mock-api/mock-api-server.ts`: `resolveUserDetailRoute` returns `twoFactorEnabled`, in the same commit.

**Factories** for every new request, response and DTO; update `LoginDtoFactory` and `LoginResponseFactory` (with a separate `CreateChallenge()`).

**Verify and architecture:** new snapshots for the challenge, step two, status, start, confirm, replace and turn off. Existing Login, RefreshToken and GetCurrentUser snapshots and `AuditClassificationInventoryTests` should not change (no model change).

**Traps** (`docs/learnings/testing.md`): `UsePropertyNamingPolicy = false` in new hosts; stop, never dispose; Audit.NET config is static; metrics are static (`ShouldContain`); codes and challenges use the real clock, so generate just before use.

### Code: existing rate-limit fix (first commit)

The helper `RequireOwnRateLimiting` and `using Microsoft.AspNetCore.RateLimiting;` come from the `RateLimitingConfiguration.cs` diff under "Code: changes to existing API code". This commit takes only those two pieces; the two-factor policy and its settings in that diff belong to the two-step sign-in commit. Checked on 2026-12-04: this commit alone builds and its tests pass (22 of 22); with the endpoint change reverted the two new tests fail.

```diff
diff --git a/src/Neba.Api/Features/Bowlers/SearchBowlers/SearchBowlersEndpoint.cs b/src/Neba.Api/Features/Bowlers/SearchBowlers/SearchBowlersEndpoint.cs
index f075cd1..0df2381 100644
--- a/src/Neba.Api/Features/Bowlers/SearchBowlers/SearchBowlersEndpoint.cs
+++ b/src/Neba.Api/Features/Bowlers/SearchBowlers/SearchBowlersEndpoint.cs
@@ -22,7 +22,7 @@ internal sealed class SearchBowlersEndpoint(
         Options(options => options
             .WithVersionSet("Bowlers")
             .MapToApiVersion(new ApiVersion(1, 0))
-            .RequireRateLimiting(RateLimitingConfiguration.BowlerSearchPolicy));
+            .RequireOwnRateLimiting(RateLimitingConfiguration.BowlerSearchPolicy));
 
         AllowAnonymous();
 
diff --git a/src/Neba.Api/Security/Password/ForgotPassword/ForgotPasswordEndpoint.cs b/src/Neba.Api/Security/Password/ForgotPassword/ForgotPasswordEndpoint.cs
index 8582a07..193ad2b 100644
--- a/src/Neba.Api/Security/Password/ForgotPassword/ForgotPasswordEndpoint.cs
+++ b/src/Neba.Api/Security/Password/ForgotPassword/ForgotPasswordEndpoint.cs
@@ -18,12 +18,12 @@ internal sealed class ForgotPasswordEndpoint(Messaging.ICommandHandler<ForgotPas
         Post("password/forgot");
         Group<SecurityEndpointGroup>();
 
-        // The group applies the "public" limit; the endpoint's own, stricter policy is the one that
-        // takes effect (covered by an endpoint test).
+        // The group applies the "public" limit, and a group's conventions follow the endpoint's own, so the
+        // stricter policy needs RequireOwnRateLimiting to win (ForgotPasswordEndpointRateLimitTests).
         Options(options => options
             .WithVersionSet("Security")
             .MapToApiVersion(new ApiVersion(1, 0))
-            .RequireRateLimiting(RateLimitingConfiguration.PasswordRecoveryPolicy));
+            .RequireOwnRateLimiting(RateLimitingConfiguration.PasswordRecoveryPolicy));
 
         AllowAnonymous();
 
```

#### `tests/Neba.Api.Tests/RateLimiting/ForgotPasswordEndpointRateLimitTests.cs` (new)

```csharp
using System.Net;
using System.Net.Http.Json;

using ErrorOr;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Security.Password.ForgotPassword;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.RateLimiting;

[IntegrationTest]
[Component("Api.RateLimiting")]
public sealed class ForgotPasswordEndpointRateLimitTests : IAsyncLifetime
{
    private readonly Mock<NebaMessaging.ICommandHandler<ForgotPasswordCommand>> _handler = new(MockBehavior.Strict);
    private RateLimitedEndpointHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<ForgotPasswordCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _host = await RateLimitedEndpointHost.StartAsync(
            "PasswordRecovery",
            services => services.AddSingleton(_handler.Object),
            typeof(ForgotPasswordEndpoint),
            typeof(ForgotPasswordRequestValidator));
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    [Fact(DisplayName = "POST /security/password/forgot should return 429 once its own limit is used up")]
    public async Task ForgotPassword_ShouldReturn429_WhenItsOwnLimitIsExceeded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var uri = new Uri("/security/password/forgot", UriKind.Relative);
        var request = ForgotPasswordRequestFactory.Create();
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt <= RateLimitedEndpointHost.PermitLimit; attempt++)
        {
            using var response = await _host.Client.PostAsJsonAsync(uri, request, ct);
            statuses.Add(response.StatusCode);
        }

        // Assert
        statuses.ShouldBe([HttpStatusCode.NoContent, HttpStatusCode.NoContent, HttpStatusCode.TooManyRequests]);
        _handler.Verify(
            h => h.HandleAsync(It.IsAny<ForgotPasswordCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(RateLimitedEndpointHost.PermitLimit));
    }
}
```

#### `tests/Neba.Api.Tests/RateLimiting/RateLimitedEndpointHost.cs` (new)

```csharp
using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Neba.Api.RateLimiting;
using Neba.Api.Versioning;

namespace Neba.Api.Tests.RateLimiting;

/// <summary>
/// A real FastEndpoints host serving one production endpoint, with its production groups and the production
/// <c>AddRateLimiting()</c>. Which of the group's and the endpoint's policies wins is decided by how
/// FastEndpoints orders conventions, which a minimal-API <c>MapGroup</c> does not reproduce.
/// </summary>
internal sealed class RateLimitedEndpointHost
{
    /// <summary>The configured limit of the policy under test. The public limit is far higher.</summary>
    public const int PermitLimit = 2;

    private const string PublicPermitLimit = "100";
    private const string WindowSeconds = "600";

    private RateLimitedEndpointHost(WebApplication app, HttpClient client)
    {
        App = app;
        Client = client;
    }

    public WebApplication App { get; }

    public HttpClient Client { get; }

    /// <summary>Starts the host on a free local port.</summary>
    /// <param name="policySettingPrefix">The settings prefix of the policy under test, such as <c>BowlerSearch</c>.</param>
    /// <param name="configureServices">Registers the endpoint's handler.</param>
    /// <param name="endpointTypes">The endpoint and its validator.</param>
    public static async Task<RateLimitedEndpointHost> StartAsync(
        string policySettingPrefix,
        Action<IServiceCollection> configureServices,
        params Type[] endpointTypes)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AllowedHosts"] = "*",
            ["RateLimiting:PermitLimit"] = PublicPermitLimit,
            ["RateLimiting:WindowSeconds"] = WindowSeconds,
            [$"RateLimiting:{policySettingPrefix}PermitLimit"] = $"{PermitLimit}",
            [$"RateLimiting:{policySettingPrefix}WindowSeconds"] = WindowSeconds,
        });

        configureServices(builder.Services);

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(RateLimitingConfiguration).Assembly];
                options.Filter = type => endpointTypes.Contains(type);
            })
            .AddVersioning();

        builder.Services.AddRateLimiting(builder.Configuration);

        var app = builder.Build();
        app.UseRateLimiter();

        // See DeleteArticleEndpointAuthorizationTests for why UsePropertyNamingPolicy is disabled here.
        app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        await app.StartAsync();

        var address = app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .First();

        return new RateLimitedEndpointHost(app, new HttpClient { BaseAddress = new Uri(address) });
    }

    /// <summary>Stops the host. Deliberately not disposed - see DeleteArticleEndpointAuthorizationTests.</summary>
    public Task StopAsync()
    {
        Client.Dispose();
        return App.StopAsync();
    }
}
```

#### `tests/Neba.Api.Tests/RateLimiting/SearchBowlersEndpointRateLimitTests.cs` (new)

```csharp
using System.Net;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Features.Bowlers.SearchBowlers;
using Neba.TestFactory.Attributes;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.RateLimiting;

[IntegrationTest]
[Component("Api.RateLimiting")]
public sealed class SearchBowlersEndpointRateLimitTests : IAsyncLifetime
{
    private readonly Mock<NebaMessaging.IQueryHandler<SearchBowlersQuery, IReadOnlyCollection<BowlerSearchSummary>>> _handler
        = new(MockBehavior.Strict);

    private RateLimitedEndpointHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<SearchBowlersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        _host = await RateLimitedEndpointHost.StartAsync(
            "BowlerSearch",
            services => services.AddSingleton(_handler.Object),
            typeof(SearchBowlersEndpoint),
            typeof(SearchBowlersRequestValidator));
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    [Fact(DisplayName = "GET /bowlers should return 429 once the bowler search limit is used up")]
    public async Task SearchBowlers_ShouldReturn429_WhenItsOwnLimitIsExceeded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var uri = new Uri("/bowlers?name=smith", UriKind.Relative);
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt <= RateLimitedEndpointHost.PermitLimit; attempt++)
        {
            using var response = await _host.Client.GetAsync(uri, ct);
            statuses.Add(response.StatusCode);
        }

        // Assert
        statuses.ShouldBe([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests]);
        _handler.Verify(
            h => h.HandleAsync(It.IsAny<SearchBowlersQuery>(), It.IsAny<CancellationToken>()),
            Times.Exactly(RateLimitedEndpointHost.PermitLimit));
    }
}
```

### Code: tests and test factories

Shared infrastructure, factories, the minimum changes existing tests need, and the two-factor rate-limit test. Built and run on 2026-12-04 on top of the production code: `Neba.Api.Tests` 7388 passed, `Neba.Website.Tests` 3546 passed. These blocks span several commits (`SecurityApiHost` and some factories refer to types from more than one), so split them by hunk. The other test bodies in "Tests" above are still to be written.

- `SecurityApiHost`'s default email mock is strict, but `TwoFactorNotifier` swallows send failures: a test that cares about emails passes its own mock and verifies the calls.

#### `tests/Neba.Api.Tests/Encryption/EncryptionConfigurationTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Encryption/EncryptionConfigurationTests.cs b/tests/Neba.Api.Tests/Encryption/EncryptionConfigurationTests.cs
index 0146779..8ae8d01 100644
--- a/tests/Neba.Api.Tests/Encryption/EncryptionConfigurationTests.cs
+++ b/tests/Neba.Api.Tests/Encryption/EncryptionConfigurationTests.cs
@@ -19,6 +19,7 @@ namespace Neba.Api.Tests.Encryption;
 public sealed class EncryptionConfigurationTests
 {
     private const string Section = "Encryption:Keys:BowlerPii";
+    private const string AuthenticatorSection = "Encryption:Keys:AuthenticatorSecrets";
     private const string KeyUri = "https://vault.example/keys/bowlerpii-key/0123456789abcdef0123456789abcdef";
 
     private static readonly string HashKey = Convert.ToBase64String(new byte[32]);
@@ -51,11 +52,20 @@ public sealed class EncryptionConfigurationTests
         return exception?.ShouldBeOfType<OptionsValidationException>();
     }
 
-    private static Dictionary<string, string?> ProductionSettings() => new()
+    private static Dictionary<string, string?> ProductionSettings() => WithAuthenticatorKey(new()
     {
         [$"{Section}:KeyVaultKeyUri"] = KeyUri,
         [$"{Section}:HashKey"] = HashKey
-    };
+    });
+
+    // A good second key, so a test that spoils the BowlerPii settings fails for that reason alone.
+    private static Dictionary<string, string?> WithAuthenticatorKey(Dictionary<string, string?> settings)
+    {
+        settings[$"{AuthenticatorSection}:KeyVaultKeyUri"] = KeyUri;
+        settings[$"{AuthenticatorSection}:HashKey"] = HashKey;
+
+        return settings;
+    }
 
     [Theory(DisplayName = "Startup should succeed outside Development with a Key Vault URI and hash key")]
     [InlineData("Production", TestDisplayName = "Production")]
@@ -130,7 +140,7 @@ public sealed class EncryptionConfigurationTests
     public async Task Start_ShouldFail_WhenDevelopmentHasNoKey()
     {
         // Arrange
-        var settings = new Dictionary<string, string?> { [$"{Section}:HashKey"] = HashKey };
+        var settings = WithAuthenticatorKey(new() { [$"{Section}:HashKey"] = HashKey });
 
         // Act
         var failure = await StartAsync("Development", settings);
@@ -159,11 +169,11 @@ public sealed class EncryptionConfigurationTests
     public async Task Start_ShouldFail_WhenDevelopmentLocalKeyIsMalformed(string privateKey)
     {
         // Arrange
-        var settings = new Dictionary<string, string?>
+        var settings = WithAuthenticatorKey(new()
         {
             [$"{Section}:HashKey"] = HashKey,
             [$"{Section}:LocalPrivateKey"] = privateKey
-        };
+        });
 
         // Act
         var failure = await StartAsync("Development", settings);
```

#### `tests/Neba.Api.Tests/Features/Cache/ClearCache/ClearCacheEndpointDevelopmentAuthorizationTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Features/Cache/ClearCache/ClearCacheEndpointDevelopmentAuthorizationTests.cs b/tests/Neba.Api.Tests/Features/Cache/ClearCache/ClearCacheEndpointDevelopmentAuthorizationTests.cs
index f5fc61d..545338b 100644
--- a/tests/Neba.Api.Tests/Features/Cache/ClearCache/ClearCacheEndpointDevelopmentAuthorizationTests.cs
+++ b/tests/Neba.Api.Tests/Features/Cache/ClearCache/ClearCacheEndpointDevelopmentAuthorizationTests.cs
@@ -13,6 +13,8 @@ using Microsoft.Extensions.Configuration;
 using Microsoft.Extensions.DependencyInjection;
 using Microsoft.Extensions.Hosting;
 
+using Neba.Api.Email;
+using Neba.Api.Encryption;
 using Neba.Api.Features.Cache.ClearCache;
 using Neba.Api.Security;
 using Neba.Api.Versioning;
@@ -79,6 +81,10 @@ public sealed class ClearCacheEndpointDevelopmentAuthorizationTests(SecurityDbCo
             .AddVersioning();
 
         builder.Services.AddFusionCache();
+
+        // Development validates every registration at build time, so what AddSecurity() depends on must be there.
+        builder.AddEncryption();
+        builder.Services.AddSingleton(new Mock<IEmailSender>(MockBehavior.Strict).Object);
         builder.AddSecurity();
 
         _app = builder.Build();
```

#### `tests/Neba.Api.Tests/RateLimiting/TwoFactorSignInEndpointRateLimitTests.cs` (new)

```csharp
using System.Net;
using System.Net.Http.Json;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.RateLimiting;

[IntegrationTest]
[Component("Api.RateLimiting")]
public sealed class TwoFactorSignInEndpointRateLimitTests : IAsyncLifetime
{
    private readonly Mock<NebaMessaging.ICommandHandler<SignInWithTwoFactorCommand, SignInWithTwoFactorDto>> _handler
        = new(MockBehavior.Strict);

    private RateLimitedEndpointHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<SignInWithTwoFactorCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SignInWithTwoFactorDtoFactory.Create());

        _host = await RateLimitedEndpointHost.StartAsync(
            "TwoFactorSignIn",
            services => services.AddSingleton(_handler.Object),
            typeof(SignInWithTwoFactorEndpoint),
            typeof(SignInWithTwoFactorRequestValidator));
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    [Fact(DisplayName = "POST /security/login/two-factor should return 429 once its own limit is used up")]
    public async Task SignInWithTwoFactor_ShouldReturn429_WhenItsOwnLimitIsExceeded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var uri = new Uri("/security/login/two-factor", UriKind.Relative);
        var request = SignInWithTwoFactorRequestFactory.Create();
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt <= RateLimitedEndpointHost.PermitLimit; attempt++)
        {
            using var response = await _host.Client.PostAsJsonAsync(uri, request, ct);
            statuses.Add(response.StatusCode);
        }

        // Assert
        statuses.ShouldBe([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests]);
        _handler.Verify(
            h => h.HandleAsync(It.IsAny<SignInWithTwoFactorCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(RateLimitedEndpointHost.PermitLimit));
    }
}
```

#### `tests/Neba.Api.Tests/Security/Domain/RefreshTokenStoreTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Security/Domain/RefreshTokenStoreTests.cs b/tests/Neba.Api.Tests/Security/Domain/RefreshTokenStoreTests.cs
index a93e314..48cf637 100644
--- a/tests/Neba.Api.Tests/Security/Domain/RefreshTokenStoreTests.cs
+++ b/tests/Neba.Api.Tests/Security/Domain/RefreshTokenStoreTests.cs
@@ -4,6 +4,7 @@ using Microsoft.AspNetCore.Identity;
 using Microsoft.Extensions.DependencyInjection;
 using Microsoft.Extensions.Time.Testing;
 
+using Neba.Api.Contracts.Security;
 using Neba.Api.Database;
 using Neba.Api.Security.Domain;
 using Neba.TestFactory.Attributes;
@@ -34,7 +35,7 @@ public sealed class RefreshTokenStoreTests(SecurityDbContextFixture fixture)
         var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
 
         // Act
-        await RefreshTokenStore.StoreAsync(userManager, user, "raw-refresh-token", timeProvider);
+        await RefreshTokenStore.StoreAsync(userManager, user, "raw-refresh-token", AuthenticationMethods.PasswordOnly, timeProvider);
 
         // Assert
         var storedJson = await RefreshTokenStore.GetStoredJsonAsync(userManager, user);
@@ -55,10 +56,10 @@ public sealed class RefreshTokenStoreTests(SecurityDbContextFixture fixture)
         var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
         var user = await SeedUserAsync(userManager);
         var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
-        await RefreshTokenStore.StoreAsync(userManager, user, "first-token", timeProvider);
+        await RefreshTokenStore.StoreAsync(userManager, user, "first-token", AuthenticationMethods.PasswordOnly, timeProvider);
 
         // Act
-        await RefreshTokenStore.StoreAsync(userManager, user, "second-token", timeProvider);
+        await RefreshTokenStore.StoreAsync(userManager, user, "second-token", AuthenticationMethods.PasswordOnly, timeProvider);
 
         // Assert
         var storedJson = await RefreshTokenStore.GetStoredJsonAsync(userManager, user);
@@ -75,7 +76,7 @@ public sealed class RefreshTokenStoreTests(SecurityDbContextFixture fixture)
         using var scope = fixture.CreateScope();
         var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
         var user = await SeedUserAsync(userManager);
-        await RefreshTokenStore.StoreAsync(userManager, user, "raw-refresh-token", new FakeTimeProvider(DateTimeOffset.UtcNow));
+        await RefreshTokenStore.StoreAsync(userManager, user, "raw-refresh-token", AuthenticationMethods.PasswordOnly, new FakeTimeProvider(DateTimeOffset.UtcNow));
 
         // Act
         await RefreshTokenStore.RemoveAsync(userManager, user);
@@ -94,7 +95,7 @@ public sealed class RefreshTokenStoreTests(SecurityDbContextFixture fixture)
         var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
         var user = await SeedUserAsync(userManager);
         var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
-        await RefreshTokenStore.StoreAsync(userManager, user, "original-token", timeProvider);
+        await RefreshTokenStore.StoreAsync(userManager, user, "original-token", AuthenticationMethods.PasswordOnly, timeProvider);
         var expectedJson = await RefreshTokenStore.GetStoredJsonAsync(userManager, user);
         expectedJson.ShouldNotBeNullOrEmpty();
         var newValue = new StoredRefreshToken
@@ -123,12 +124,12 @@ public sealed class RefreshTokenStoreTests(SecurityDbContextFixture fixture)
         var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
         var user = await SeedUserAsync(userManager);
         var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
-        await RefreshTokenStore.StoreAsync(userManager, user, "original-token", timeProvider);
+        await RefreshTokenStore.StoreAsync(userManager, user, "original-token", AuthenticationMethods.PasswordOnly, timeProvider);
         var staleExpectedJson = await RefreshTokenStore.GetStoredJsonAsync(userManager, user);
         staleExpectedJson.ShouldNotBeNullOrEmpty();
 
         // Someone else already rotated the token in between - the caller's "expected" snapshot is stale.
-        await RefreshTokenStore.StoreAsync(userManager, user, "someone-else-already-rotated-to-this-token", timeProvider);
+        await RefreshTokenStore.StoreAsync(userManager, user, "someone-else-already-rotated-to-this-token", AuthenticationMethods.PasswordOnly, timeProvider);
         var winningJson = await RefreshTokenStore.GetStoredJsonAsync(userManager, user);
         var loserValue = new StoredRefreshToken
         {
```

#### `tests/Neba.Api.Tests/Security/JwtTokenServiceTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Security/JwtTokenServiceTests.cs b/tests/Neba.Api.Tests/Security/JwtTokenServiceTests.cs
index 213e47c..9987566 100644
--- a/tests/Neba.Api.Tests/Security/JwtTokenServiceTests.cs
+++ b/tests/Neba.Api.Tests/Security/JwtTokenServiceTests.cs
@@ -64,7 +64,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create();
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
 
         // Assert
         result.AccessToken.ShouldNotBeEmpty();
@@ -77,7 +77,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create();
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
 
         // Assert
         result.RefreshToken.ShouldNotBeEmpty();
@@ -91,7 +91,7 @@ public sealed class JwtTokenServiceTests
         var now = _fakeTimeProvider.GetUtcNow();
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
 
         // Assert
         result.ExpiresAt.ShouldBe(now.AddMinutes(ValidSettings.AccessTokenExpiryMinutes));
@@ -105,7 +105,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create(id: userId);
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
         var token = ReadToken(result.AccessToken);
 
         // Assert
@@ -120,7 +120,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create(email: email);
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
         var token = ReadToken(result.AccessToken);
 
         // Assert
@@ -135,7 +135,7 @@ public sealed class JwtTokenServiceTests
         var expectedIat = _fakeTimeProvider.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
         var token = ReadToken(result.AccessToken);
 
         // Assert
@@ -150,7 +150,7 @@ public sealed class JwtTokenServiceTests
         string[] roles = [Roles.Admin, Roles.Member];
 
         // Act
-        var result = _sut.CreateTokenPair(user, roles, []);
+        var result = _sut.CreateTokenPair(user, roles, [], AuthenticationMethods.PasswordOnly);
         var token = ReadToken(result.AccessToken);
         var roleClaims = token.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToList();
 
@@ -166,7 +166,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create();
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
         var token = ReadToken(result.AccessToken);
 
         // Assert
@@ -181,7 +181,7 @@ public sealed class JwtTokenServiceTests
         Permissions[] permissions = [Permissions.CreateArticle, Permissions.EditArticle];
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], permissions);
+        var result = _sut.CreateTokenPair(user, [], permissions, AuthenticationMethods.PasswordOnly);
         var token = ReadToken(result.AccessToken);
         var permissionClaims = token.Claims.Where(c => c.Type == "permission").Select(c => c.Value).ToList();
 
@@ -197,7 +197,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create();
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
         var token = ReadToken(result.AccessToken);
 
         // Assert
@@ -212,7 +212,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create(usbcId: usbcId);
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
         var token = ReadToken(result.AccessToken);
 
         // Assert
@@ -226,7 +226,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create(usbcId: null);
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
         var token = ReadToken(result.AccessToken);
 
         // Assert
@@ -240,7 +240,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create();
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
         var token = ReadToken(result.AccessToken);
 
         // Assert
@@ -254,7 +254,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create();
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
 
         // Assert — ReadToken validates signature; an exception means the test fails
         Should.NotThrow(() => ReadToken(result.AccessToken));
@@ -267,7 +267,7 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create();
 
         // Act
-        var result = _sut.CreateTokenPair(user, [], []);
+        var result = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
 
         // Assert
         var bytes = Should.NotThrow(() => Convert.FromBase64String(result.RefreshToken));
@@ -281,8 +281,8 @@ public sealed class JwtTokenServiceTests
         var user = ApplicationUserFactory.Create();
 
         // Act
-        var first = _sut.CreateTokenPair(user, [], []);
-        var second = _sut.CreateTokenPair(user, [], []);
+        var first = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
+        var second = _sut.CreateTokenPair(user, [], [], AuthenticationMethods.PasswordOnly);
 
         // Assert
         first.RefreshToken.ShouldNotBe(second.RefreshToken);
```

#### `tests/Neba.Api.Tests/Security/Login/LoginCommandHandlerIntegrationTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Security/Login/LoginCommandHandlerIntegrationTests.cs b/tests/Neba.Api.Tests/Security/Login/LoginCommandHandlerIntegrationTests.cs
index 288bd64..9cd25dd 100644
--- a/tests/Neba.Api.Tests/Security/Login/LoginCommandHandlerIntegrationTests.cs
+++ b/tests/Neba.Api.Tests/Security/Login/LoginCommandHandlerIntegrationTests.cs
@@ -74,9 +74,9 @@ public sealed class LoginCommandHandlerIntegrationTests(SecurityDbContextFixture
 
         // Assert
         result.IsError.ShouldBeFalse();
-        result.Value.AccessToken.ShouldNotBeNullOrEmpty();
-        result.Value.RefreshToken.ShouldNotBeNullOrEmpty();
-        result.Value.ExpiresAt.ShouldBeGreaterThan(DateTimeOffset.UtcNow);
+        result.Value.Tokens.ShouldNotBeNull().AccessToken.ShouldNotBeNullOrEmpty();
+        result.Value.Tokens.ShouldNotBeNull().RefreshToken.ShouldNotBeNullOrEmpty();
+        result.Value.Tokens.ShouldNotBeNull().ExpiresAt.ShouldBeGreaterThan(DateTimeOffset.UtcNow);
     }
 
     [Fact(DisplayName = "HandleAsync issues a token with role permissions plus added minus removed overrides")]
@@ -113,7 +113,7 @@ public sealed class LoginCommandHandlerIntegrationTests(SecurityDbContextFixture
 
         // Assert
         result.IsError.ShouldBeFalse();
-        var token = new JwtSecurityTokenHandler().ReadJwtToken(result.Value.AccessToken);
+        var token = new JwtSecurityTokenHandler().ReadJwtToken(result.Value.Tokens.ShouldNotBeNull().AccessToken);
         var permissions = token.Claims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value).ToList();
         permissions.Count.ShouldBe(2);
         permissions.ShouldContain(Permissions.EditArticle.Value);
@@ -173,7 +173,7 @@ public sealed class LoginCommandHandlerIntegrationTests(SecurityDbContextFixture
         var stored = JsonSerializer.Deserialize<StoredRefreshToken>(storedJson);
         stored.ShouldNotBeNull();
 
-        var expectedHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(result.Value.RefreshToken)));
+        var expectedHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(result.Value.Tokens.ShouldNotBeNull().RefreshToken)));
         var slot = stored.Slots.ShouldHaveSingleItem();
         slot.Hash.ShouldBe(expectedHash);
         slot.GracedUntil.ShouldBeNull();
```

#### `tests/Neba.Api.Tests/Security/Login/LoginSummaryTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Security/Login/LoginSummaryTests.cs b/tests/Neba.Api.Tests/Security/Login/LoginSummaryTests.cs
index f35875d..73bdb48 100644
--- a/tests/Neba.Api.Tests/Security/Login/LoginSummaryTests.cs
+++ b/tests/Neba.Api.Tests/Security/Login/LoginSummaryTests.cs
@@ -27,7 +27,7 @@ public sealed class LoginSummaryTests
         summary.Description.ShouldNotBeNullOrWhiteSpace();
     }
 
-    [Fact(DisplayName = "Constructor should register 200, 401, and 422 responses")]
+    [Fact(DisplayName = "Constructor should register 200, 400, and 401 responses")]
     public void Constructor_ShouldRegisterExpectedResponses()
     {
         // Arrange & Act
@@ -35,7 +35,8 @@ public sealed class LoginSummaryTests
 
         // Assert
         summary.Responses.ShouldContainKey(200);
+        summary.Responses.ShouldContainKey(400);
         summary.Responses.ShouldContainKey(401);
-        summary.Responses.ShouldContainKey(422);
+        summary.Responses.ShouldNotContainKey(422);
     }
 }
\ No newline at end of file
```

#### `tests/Neba.Api.Tests/Security/Logout/LogoutCommandHandlerIntegrationTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Security/Logout/LogoutCommandHandlerIntegrationTests.cs b/tests/Neba.Api.Tests/Security/Logout/LogoutCommandHandlerIntegrationTests.cs
index 31d476b..f63f526 100644
--- a/tests/Neba.Api.Tests/Security/Logout/LogoutCommandHandlerIntegrationTests.cs
+++ b/tests/Neba.Api.Tests/Security/Logout/LogoutCommandHandlerIntegrationTests.cs
@@ -64,7 +64,7 @@ public sealed class LogoutCommandHandlerIntegrationTests(SecurityDbContextFixtur
                     Password = LoginRequestFactory.ValidPassword
                 },
                 CancellationToken.None);
-        return (user, loginResult.Value.RefreshToken);
+        return (user, loginResult.Value.Tokens.ShouldNotBeNull().RefreshToken);
     }
 
     [Fact(DisplayName = "HandleAsync returns Success and removes the stored refresh token when the user exists")]
```

#### `tests/Neba.Api.Tests/Security/Password/ChangePassword/ChangePasswordCommandHandlerIntegrationTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Security/Password/ChangePassword/ChangePasswordCommandHandlerIntegrationTests.cs b/tests/Neba.Api.Tests/Security/Password/ChangePassword/ChangePasswordCommandHandlerIntegrationTests.cs
index 7ae9aa2..7a4f6aa 100644
--- a/tests/Neba.Api.Tests/Security/Password/ChangePassword/ChangePasswordCommandHandlerIntegrationTests.cs
+++ b/tests/Neba.Api.Tests/Security/Password/ChangePassword/ChangePasswordCommandHandlerIntegrationTests.cs
@@ -2,6 +2,7 @@ using Microsoft.AspNetCore.Identity;
 using Microsoft.Extensions.DependencyInjection;
 using Microsoft.Extensions.Logging.Abstractions;
 
+using Neba.Api.Contracts.Security;
 using Neba.Api.Email;
 using Neba.Api.Security;
 using Neba.Api.Security.Domain;
@@ -54,7 +55,8 @@ public sealed class ChangePasswordCommandHandlerIntegrationTests(SecurityDbConte
             new PasswordChangedNotifier(
                 emailSender ?? _emailSender.Object,
                 new WebsiteSettings { BaseUrl = "https://bowlneba.com" },
-                NullLogger<PasswordChangedNotifier>.Instance));
+                NullLogger<PasswordChangedNotifier>.Instance),
+            NullLogger<ChangePasswordCommandHandler>.Instance);
 
     private static async Task<ApplicationUser> SeedUserAsync(UserManager<ApplicationUser> userManager)
     {
@@ -65,7 +67,13 @@ public sealed class ChangePasswordCommandHandlerIntegrationTests(SecurityDbConte
     }
 
     private static ChangePasswordCommand CreateCommand(Ulid userId, string currentPassword = LoginRequestFactory.ValidPassword)
-        => new() { UserId = userId, CurrentPassword = currentPassword, NewPassword = NewPassword };
+        => new()
+        {
+            UserId = userId,
+            CurrentPassword = currentPassword,
+            NewPassword = NewPassword,
+            CallerAuthenticationMethods = AuthenticationMethods.PasswordOnly
+        };
 
     [Fact(DisplayName = "HandleAsync returns UserNotFound when no user matches the ID")]
     public async Task HandleAsync_ShouldReturnUserNotFound_WhenUserDoesNotExist()
@@ -120,7 +128,7 @@ public sealed class ChangePasswordCommandHandlerIntegrationTests(SecurityDbConte
         using var scope = fixture.CreateScope();
         var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
         var user = await SeedUserAsync(userManager);
-        await RefreshTokenStore.StoreAsync(userManager, user, "old-refresh-token", TimeProvider.System);
+        await RefreshTokenStore.StoreAsync(userManager, user, "old-refresh-token", AuthenticationMethods.PasswordOnly, TimeProvider.System);
 
         // Act
         var result = await CreateHandler(scope).HandleAsync(CreateCommand(user.Id), ct);
@@ -140,7 +148,7 @@ public sealed class ChangePasswordCommandHandlerIntegrationTests(SecurityDbConte
         using var scope = fixture.CreateScope();
         var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
         var user = await SeedUserAsync(userManager);
-        await RefreshTokenStore.StoreAsync(userManager, user, "old-refresh-token", TimeProvider.System);
+        await RefreshTokenStore.StoreAsync(userManager, user, "old-refresh-token", AuthenticationMethods.PasswordOnly, TimeProvider.System);
 
         // Act
         var result = await CreateHandler(scope).HandleAsync(CreateCommand(user.Id, "WrongPassword1"), ct);
@@ -192,6 +200,7 @@ public sealed class ChangePasswordCommandHandlerIntegrationTests(SecurityDbConte
         var user = await SeedUserAsync(userManager);
         var command = new ChangePasswordCommand
         {
+            CallerAuthenticationMethods = AuthenticationMethods.PasswordOnly,
             UserId = user.Id,
             CurrentPassword = LoginRequestFactory.ValidPassword,
             NewPassword = LoginRequestFactory.ValidPassword
@@ -216,6 +225,7 @@ public sealed class ChangePasswordCommandHandlerIntegrationTests(SecurityDbConte
         var user = await SeedUserAsync(userManager);
         var command = new ChangePasswordCommand
         {
+            CallerAuthenticationMethods = AuthenticationMethods.PasswordOnly,
             UserId = user.Id,
             CurrentPassword = LoginRequestFactory.ValidPassword,
             NewPassword = "weak"
```

#### `tests/Neba.Api.Tests/Security/Password/SetPasswordFromToken/SetPasswordFromTokenCommandHandlerIntegrationTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Security/Password/SetPasswordFromToken/SetPasswordFromTokenCommandHandlerIntegrationTests.cs b/tests/Neba.Api.Tests/Security/Password/SetPasswordFromToken/SetPasswordFromTokenCommandHandlerIntegrationTests.cs
index 2e50abb..9485dfc 100644
--- a/tests/Neba.Api.Tests/Security/Password/SetPasswordFromToken/SetPasswordFromTokenCommandHandlerIntegrationTests.cs
+++ b/tests/Neba.Api.Tests/Security/Password/SetPasswordFromToken/SetPasswordFromTokenCommandHandlerIntegrationTests.cs
@@ -255,7 +255,7 @@ public sealed class SetPasswordFromTokenCommandHandlerIntegrationTests(SecurityD
         using var scope = fixture.CreateScope();
         var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
         var user = await SeedUserAsync(userManager);
-        await RefreshTokenStore.StoreAsync(userManager, user, "raw-refresh-token", TimeProvider.System);
+        await RefreshTokenStore.StoreAsync(userManager, user, "raw-refresh-token", AuthenticationMethods.PasswordOnly, TimeProvider.System);
         var token = await userManager.GeneratePasswordResetTokenAsync(user);
         var command = new SetPasswordFromTokenCommand { UserId = user.Id, Token = token, NewPassword = NewPassword };
 
@@ -275,7 +275,7 @@ public sealed class SetPasswordFromTokenCommandHandlerIntegrationTests(SecurityD
         using var scope = fixture.CreateScope();
         var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
         var user = await SeedUserAsync(userManager);
-        await RefreshTokenStore.StoreAsync(userManager, user, "raw-refresh-token", TimeProvider.System);
+        await RefreshTokenStore.StoreAsync(userManager, user, "raw-refresh-token", AuthenticationMethods.PasswordOnly, TimeProvider.System);
         var command = new SetPasswordFromTokenCommand { UserId = user.Id, Token = "not-a-real-token", NewPassword = NewPassword };
 
         // Act
```

#### `tests/Neba.Api.Tests/Security/RefreshToken/RefreshTokenCommandHandlerIntegrationTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Security/RefreshToken/RefreshTokenCommandHandlerIntegrationTests.cs b/tests/Neba.Api.Tests/Security/RefreshToken/RefreshTokenCommandHandlerIntegrationTests.cs
index 6039d8b..266f565 100644
--- a/tests/Neba.Api.Tests/Security/RefreshToken/RefreshTokenCommandHandlerIntegrationTests.cs
+++ b/tests/Neba.Api.Tests/Security/RefreshToken/RefreshTokenCommandHandlerIntegrationTests.cs
@@ -87,7 +87,7 @@ public sealed class RefreshTokenCommandHandlerIntegrationTests(SecurityDbContext
                     Password = LoginRequestFactory.ValidPassword
                 },
                 CancellationToken.None);
-        return (user, loginResult.Value.RefreshToken);
+        return (user, loginResult.Value.Tokens.ShouldNotBeNull().RefreshToken);
     }
 
     [Fact(DisplayName = "HandleAsync returns InvalidRefreshToken when the user does not exist")]
```

#### `tests/Neba.Api.Tests/Security/SecurityApiHost.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Security/SecurityApiHost.cs b/tests/Neba.Api.Tests/Security/SecurityApiHost.cs
index e9e0b5f..00e6eaa 100644
--- a/tests/Neba.Api.Tests/Security/SecurityApiHost.cs
+++ b/tests/Neba.Api.Tests/Security/SecurityApiHost.cs
@@ -18,15 +18,29 @@ using Microsoft.Extensions.Hosting;
 using Neba.Api.Contracts.Security;
 using Neba.Api.Contracts.Security.Login;
 using Neba.Api.Database;
+using Neba.Api.Discord;
+using Neba.Api.Email;
+using Neba.Api.RateLimiting;
 using Neba.Api.Security;
 using Neba.Api.Security.Domain;
 using Neba.Api.Security.GetUser;
 using Neba.Api.Security.GetUserCounts;
 using Neba.Api.Security.ListUsers;
 using Neba.Api.Security.Login;
+using Neba.Api.Security.Password;
+using Neba.Api.Security.Password.ChangePassword;
+using Neba.Api.Security.RefreshToken;
+using Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;
+using Neba.Api.Security.TwoFactor.GetTwoFactorStatus;
+using Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;
+using Neba.Api.Security.TwoFactor.ResetTwoFactor;
+using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;
+using Neba.Api.Security.TwoFactor.StartTwoFactorSetup;
+using Neba.Api.Security.TwoFactor.TurnOffTwoFactor;
 using Neba.Api.Security.UpdateUser;
 using Neba.Api.Versioning;
 using Neba.TestFactory.Infrastructure;
+using Neba.TestFactory.Security;
 
 using Npgsql;
 
@@ -36,8 +50,8 @@ namespace Neba.Api.Tests.Security;
 
 /// <summary>
 /// A real host (JWT auth, permission policies, Identity on the Testcontainers Postgres, seeded roles)
-/// serving the security endpoints that permission overrides touch: <c>PUT /security/users/{id}</c> and
-/// <c>POST /security/login</c>. Handlers are the production ones, not mocks.
+/// serving the security endpoints that permission overrides and two-factor sign-in touch. Handlers are the
+/// production ones, not mocks.
 /// </summary>
 internal sealed class SecurityApiHost
 {
@@ -51,7 +65,24 @@ internal sealed class SecurityApiHost
         typeof(ListUsersEndpoint),
         typeof(ListUsersRequestValidator),
         typeof(LoginEndpoint),
-        typeof(LoginRequestValidator)
+        typeof(LoginRequestValidator),
+        typeof(RefreshTokenEndpoint),
+        typeof(RefreshTokenRequestValidator),
+        typeof(ChangePasswordEndpoint),
+        typeof(ChangePasswordRequestValidator),
+        typeof(SignInWithTwoFactorEndpoint),
+        typeof(SignInWithTwoFactorRequestValidator),
+        typeof(GetTwoFactorStatusEndpoint),
+        typeof(StartTwoFactorSetupEndpoint),
+        typeof(StartTwoFactorSetupRequestValidator),
+        typeof(ConfirmTwoFactorSetupEndpoint),
+        typeof(ConfirmTwoFactorSetupRequestValidator),
+        typeof(ReplaceRecoveryCodesEndpoint),
+        typeof(ReplaceRecoveryCodesRequestValidator),
+        typeof(TurnOffTwoFactorEndpoint),
+        typeof(TurnOffTwoFactorRequestValidator),
+        typeof(ResetTwoFactorEndpoint),
+        typeof(ResetTwoFactorRequestValidator)
     ];
 
     private SecurityApiHost(WebApplication app, HttpClient client)
@@ -64,8 +95,17 @@ internal sealed class SecurityApiHost
 
     public HttpClient Client { get; }
 
+    /// <summary>Starts the host on a free local port.</summary>
+    /// <param name="connectionString">The fixture's database.</param>
+    /// <param name="configureServices">
+    /// Runs last, so it can replace the email sender and Discord notifier (strict mocks with nothing set up) or
+    /// the authenticator encryptor.
+    /// </param>
+    /// <param name="settings">Configuration added over the defaults, such as rate limits.</param>
     public static async Task<SecurityApiHost> StartAsync(
-        string connectionString, Action<IServiceCollection>? configureServices = null)
+        string connectionString,
+        Action<IServiceCollection>? configureServices = null,
+        IReadOnlyDictionary<string, string?>? settings = null)
     {
         var builder = WebApplication.CreateBuilder(new WebApplicationOptions
         {
@@ -81,6 +121,11 @@ internal sealed class SecurityApiHost
             ["WebsiteSettings:BaseUrl"] = "https://bowlneba.com",
         });
 
+        if (settings is not null)
+        {
+            builder.Configuration.AddInMemoryCollection(settings);
+        }
+
         builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(connectionString).Build());
         builder.Services.AddSingleton(TimeProvider.System);
         builder.Services.AddScoped<NebaMessaging.ICommandHandler<UpdateUserCommand, Updated>, UpdateUserCommandHandler>();
@@ -90,6 +135,23 @@ internal sealed class SecurityApiHost
         builder.Services.AddScoped<NebaMessaging.IQueryHandler<GetUserCountsQuery, UserCountsDto>, GetUserCountsQueryHandler>();
         builder.Services.AddScoped<NebaMessaging.IQueryHandler<ListUsersQuery, NebaMessaging.PagedResult<UserSummaryDto>>, ListUsersQueryHandler>();
 
+        builder.Services.AddScoped<NebaMessaging.ICommandHandler<RefreshTokenCommand, RefreshTokenDto>, RefreshTokenCommandHandler>();
+        builder.Services.AddScoped<NebaMessaging.ICommandHandler<ChangePasswordCommand, ChangePasswordDto>, ChangePasswordCommandHandler>();
+        builder.Services.AddScoped<PasswordChangedNotifier>();
+
+        builder.Services.AddScoped<NebaMessaging.ICommandHandler<SignInWithTwoFactorCommand, SignInWithTwoFactorDto>, SignInWithTwoFactorCommandHandler>();
+        builder.Services.AddScoped<NebaMessaging.IQueryHandler<GetTwoFactorStatusQuery, ErrorOr<TwoFactorStatusDto>>, GetTwoFactorStatusQueryHandler>();
+        builder.Services.AddScoped<NebaMessaging.ICommandHandler<StartTwoFactorSetupCommand, TwoFactorSetupDto>, StartTwoFactorSetupCommandHandler>();
+        builder.Services.AddScoped<NebaMessaging.ICommandHandler<ConfirmTwoFactorSetupCommand, ConfirmTwoFactorSetupDto>, ConfirmTwoFactorSetupCommandHandler>();
+        builder.Services.AddScoped<NebaMessaging.ICommandHandler<ReplaceRecoveryCodesCommand, ReplaceRecoveryCodesDto>, ReplaceRecoveryCodesCommandHandler>();
+        builder.Services.AddScoped<NebaMessaging.ICommandHandler<TurnOffTwoFactorCommand, TurnOffTwoFactorDto>, TurnOffTwoFactorCommandHandler>();
+        builder.Services.AddScoped<NebaMessaging.ICommandHandler<ResetTwoFactorCommand, Deleted>, ResetTwoFactorCommandHandler>();
+
+        // Not AddEncryption(): this host runs as Production, where a local private key is refused.
+        builder.Services.AddTestAuthenticatorSecrets();
+        builder.Services.AddSingleton(new Mock<IEmailSender>(MockBehavior.Strict).Object);
+        builder.Services.AddSingleton(new Mock<IDiscordNotifier>(MockBehavior.Strict).Object);
+
         configureServices?.Invoke(builder.Services);
 
         builder.Services
@@ -102,9 +164,11 @@ internal sealed class SecurityApiHost
 
         builder.Services.AddFusionCache();
         builder.AddSecurity();
+        builder.Services.AddRateLimiting(builder.Configuration);
 
         var app = builder.Build();
         await app.UseSecurityInfrastructureAsync();
+        app.UseRateLimiter();
 
         // See DeleteArticleEndpointAuthorizationTests for why UsePropertyNamingPolicy is disabled here.
         app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);
@@ -161,7 +225,9 @@ internal sealed class SecurityApiHost
 
         var body = await response.Content.ReadFromJsonAsync<LoginResponse>(ct)
             ?? throw new InvalidOperationException("Login returned an empty body.");
-        var token = new JwtSecurityTokenHandler().ReadJwtToken(body.AccessToken);
+        var accessToken = body.AccessToken
+            ?? throw new InvalidOperationException("Login asked for a second step and returned no access token.");
+        var token = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
 
         return [.. token.Claims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value)];
     }
```

#### `tests/Neba.Api.Tests/Security/TwoFactor/MfaGateApiHost.cs` (new)

```csharp
using System.Security.Claims;

using FastEndpoints;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Neba.Api.Security;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Security.TwoFactor;

/// <summary>
/// A real host (the production <c>AddSecurity()</c> authentication and policies) serving
/// <see cref="MfaGatedEndpoint"/> and a stand-in for the dashboard path. Its connection string leads nowhere,
/// so a request that read the database would fail.
/// </summary>
internal sealed class MfaGateApiHost
{
    public const string DashboardPath = "/background-jobs";

    private const string DeadConnectionString = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1";

    private MfaGateApiHost(WebApplication app, HttpClient client)
    {
        App = app;
        Client = client;
    }

    public WebApplication App { get; }

    public HttpClient Client { get; }

    public static async Task<MfaGateApiHost> StartAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = TestAccessTokenFactory.Settings.Issuer,
            ["JwtSettings:Audience"] = TestAccessTokenFactory.Settings.Audience,
            ["JwtSettings:SigningKey"] = TestAccessTokenFactory.Settings.SigningKey,
            ["WebsiteSettings:BaseUrl"] = "https://bowlneba.com",
            ["AllowedHosts"] = "*",
        });

        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(DeadConnectionString).Build());

        builder.Services.AddFastEndpoints(options =>
        {
            options.Assemblies = [typeof(MfaGatedEndpoint).Assembly];
            options.Filter = type => type == typeof(MfaGatedEndpoint);
        });

        builder.AddSecurity();

        // Cookies made here are read here, and no key ring is written to disk.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();

        var app = builder.Build();

        // Not UseSecurityInfrastructureAsync(): it seeds roles, which needs the database.
        app.UseAuthentication();
        app.UseAuthorization();

        // See DeleteArticleEndpointAuthorizationTests for why UsePropertyNamingPolicy is disabled here.
        app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        app.MapGet(DashboardPath, () => Results.NoContent()).RequireAuthorization();

        await app.StartAsync();

        var address = app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .First();

#pragma warning disable CA2000 // The client owns the handler and disposes it.
        var client = new HttpClient(new HttpClientHandler { UseCookies = false, CheckCertificateRevocationList = true }) { BaseAddress = new Uri(address) };
#pragma warning restore CA2000

        return new MfaGateApiHost(app, client);
    }

    /// <summary>A <c>Cookie</c> header value holding a website sign-in this host accepts.</summary>
    public string CreateWebsiteCookie(params IEnumerable<Claim> claims)
    {
        var options = App.Services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        var ticket = new AuthenticationTicket(principal, CookieAuthenticationDefaults.AuthenticationScheme);

        return $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}";
    }

    /// <summary>Stops the host. Deliberately not disposed - see DeleteArticleEndpointAuthorizationTests.</summary>
    public Task StopAsync()
    {
        Client.Dispose();
        return App.StopAsync();
    }
}
```

#### `tests/Neba.Api.Tests/Security/TwoFactor/MfaGatedEndpoint.cs` (new)

```csharp
using FastEndpoints;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Tests.Security.TwoFactor;

/// <summary>
/// An endpoint behind the two-factor gate. No production endpoint uses it yet, and nothing test-only ships.
/// </summary>
internal sealed class MfaGatedEndpoint : EndpointWithoutRequest
{
    public const string Route = "/test/mfa-gated";

    public static readonly PermissionCatalog Permission = PermissionCatalog.EditUser;

    public override void Configure()
    {
        Get(Route);
        Policies(Permission.MfaPolicyName);
    }

    public override Task HandleAsync(CancellationToken ct) => Send.NoContentAsync(ct);
}
```

#### `tests/Neba.Api.Tests/Security/UpdateUser/UpdateUserCommandHandlerTests.cs` (change)

```diff
diff --git a/tests/Neba.Api.Tests/Security/UpdateUser/UpdateUserCommandHandlerTests.cs b/tests/Neba.Api.Tests/Security/UpdateUser/UpdateUserCommandHandlerTests.cs
index 1e2ed7d..59126a8 100644
--- a/tests/Neba.Api.Tests/Security/UpdateUser/UpdateUserCommandHandlerTests.cs
+++ b/tests/Neba.Api.Tests/Security/UpdateUser/UpdateUserCommandHandlerTests.cs
@@ -377,7 +377,7 @@ public sealed class UpdateUserCommandHandlerTests(SecurityDbContextFixture fixtu
         using var scope = fixture.CreateScope();
         var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
         var target = (await userManager.FindByIdAsync(user.Id.ToString()))!;
-        await RefreshTokenStore.StoreAsync(userManager, target, "refresh-token", TimeProvider.System);
+        await RefreshTokenStore.StoreAsync(userManager, target, "refresh-token", AuthenticationMethods.PasswordOnly, TimeProvider.System);
         await userManager.AccessFailedAsync(target);
 
         // Act
@@ -419,7 +419,7 @@ public sealed class UpdateUserCommandHandlerTests(SecurityDbContextFixture fixtu
             .IsError.ShouldBeFalse();
 
         // Act
-        await RefreshTokenStore.StoreAsync(userManager, signingIn, "refresh-token", TimeProvider.System);
+        await RefreshTokenStore.StoreAsync(userManager, signingIn, "refresh-token", AuthenticationMethods.PasswordOnly, TimeProvider.System);
 
         // Assert
         (await RefreshTokenStore.GetStoredJsonAsync(userManager, signingIn)).ShouldNotBeNull();
@@ -440,7 +440,7 @@ public sealed class UpdateUserCommandHandlerTests(SecurityDbContextFixture fixtu
 
         // Act
         var exception = await Record.ExceptionAsync(
-            () => RefreshTokenStore.StoreAsync(userManager, stale, "refresh-token", TimeProvider.System));
+            () => RefreshTokenStore.StoreAsync(userManager, stale, "refresh-token", AuthenticationMethods.PasswordOnly, TimeProvider.System));
 
         // Assert
         exception.ShouldBeOfType<InvalidOperationException>();
```

#### `tests/Neba.TestFactory/Infrastructure/SecurityDbContextFixture.cs` (change)

```diff
diff --git a/tests/Neba.TestFactory/Infrastructure/SecurityDbContextFixture.cs b/tests/Neba.TestFactory/Infrastructure/SecurityDbContextFixture.cs
index 894dc9a..83a8e15 100644
--- a/tests/Neba.TestFactory/Infrastructure/SecurityDbContextFixture.cs
+++ b/tests/Neba.TestFactory/Infrastructure/SecurityDbContextFixture.cs
@@ -6,6 +6,7 @@ using Microsoft.Extensions.DependencyInjection;
 using Neba.Api.Database;
 using Neba.Api.Security;
 using Neba.Api.Security.Domain;
+using Neba.TestFactory.Security;
 
 using Respawn;
 using Respawn.Graph;
@@ -26,6 +27,7 @@ public sealed class SecurityDbContextFixture : IAsyncLifetime
 
         var services = new ServiceCollection();
         services.AddLogging();
+        services.AddTestAuthenticatorSecrets();
         services.AddDbContext<SecurityDbContext>(options =>
             options
                 .UseNpgsql(_postgres.ConnectionString, npgsql => npgsql
@@ -45,7 +47,8 @@ public sealed class SecurityDbContextFixture : IAsyncLifetime
             .AddEntityFrameworkStores<SecurityDbContext>()
             .AddDefaultTokenProviders()
             .AddTokenProvider<InviteTokenProvider>(InviteTokenProvider.ProviderName)
-            .AddTokenProvider<ResetTokenProvider>(ResetTokenProvider.ProviderName);
+            .AddTokenProvider<ResetTokenProvider>(ResetTokenProvider.ProviderName)
+            .AddTwoFactorSignIn();
 
         services.Configure<InviteTokenProviderOptions>(o => o.Name = InviteTokenProvider.ProviderName);
         services.Configure<ResetTokenProviderOptions>(o => o.Name = ResetTokenProvider.ProviderName);
```

#### `tests/Neba.TestFactory/Infrastructure/TestAccessTokenFactory.cs` (change)

```diff
diff --git a/tests/Neba.TestFactory/Infrastructure/TestAccessTokenFactory.cs b/tests/Neba.TestFactory/Infrastructure/TestAccessTokenFactory.cs
index b515cce..9995544 100644
--- a/tests/Neba.TestFactory/Infrastructure/TestAccessTokenFactory.cs
+++ b/tests/Neba.TestFactory/Infrastructure/TestAccessTokenFactory.cs
@@ -31,7 +31,8 @@ public static class TestAccessTokenFactory
         IReadOnlyCollection<string>? roles = null,
         IReadOnlyCollection<Permissions>? permissions = null,
         Ulid? userId = null,
-        bool omitUserId = false)
+        bool omitUserId = false,
+        IReadOnlyCollection<string>? authenticationMethods = null)
     {
         List<Claim> claims = omitUserId ? [] : [new Claim(JwtRegisteredClaimNames.Sub, (userId ?? Ulid.NewUlid()).ToString())];
 
@@ -45,6 +46,12 @@ public static class TestAccessTokenFactory
             claims.Add(new Claim(Permissions.ClaimType, permission.Value));
         }
 
+        // None by default: the gate reads a token without them as not two-factor.
+        foreach (var method in authenticationMethods ?? [])
+        {
+            claims.Add(new Claim(AuthenticationMethods.ClaimType, method));
+        }
+
         var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Settings.SigningKey));
         var token = new JwtSecurityToken(
             issuer: Settings.Issuer,
```

#### `tests/Neba.TestFactory/Security/ApplicationUserFactory.cs` (change)

```diff
diff --git a/tests/Neba.TestFactory/Security/ApplicationUserFactory.cs b/tests/Neba.TestFactory/Security/ApplicationUserFactory.cs
index db3fdd6..d9c8507 100644
--- a/tests/Neba.TestFactory/Security/ApplicationUserFactory.cs
+++ b/tests/Neba.TestFactory/Security/ApplicationUserFactory.cs
@@ -12,14 +12,16 @@ public static class ApplicationUserFactory
         string? userName = null,
         string? email = null,
         string? usbcId = null,
-        bool emailConfirmed = false)
+        bool emailConfirmed = false,
+        bool twoFactorEnabled = false)
         => new()
         {
             Id = id ?? Ulid.NewUlid(),
             UserName = userName ?? ValidUserName,
             Email = email ?? ValidEmail,
             UsbcId = usbcId,
-            EmailConfirmed = emailConfirmed
+            EmailConfirmed = emailConfirmed,
+            TwoFactorEnabled = twoFactorEnabled
         };
 
     internal static IReadOnlyCollection<ApplicationUser> Bogus(int count, Faker faker)
```

#### `tests/Neba.TestFactory/Security/AuthenticatorCodeFactory.cs` (new)

```csharp
using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;

namespace Neba.TestFactory.Security;

/// <summary>
/// Plays the authenticator app: the six-digit code for a shared key (RFC 6238, SHA-1, 30 second steps).
/// Identity reads the system clock, so make a code just before using it.
/// </summary>
public static class AuthenticatorCodeFactory
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const int StepSeconds = 30;

    // Wider than the steps Identity accepts, so a "wrong" code stays wrong while the clock moves.
    private const int AvoidedSteps = 4;

    public static string Create(string sharedKey, DateTimeOffset? at = null)
        => Compute(Decode(sharedKey), StepOf(at ?? DateTimeOffset.UtcNow));

    /// <summary>A well-formed code that the key does not accept now.</summary>
    public static string CreateWrong(string sharedKey)
    {
        var key = Decode(sharedKey);
        var step = StepOf(DateTimeOffset.UtcNow);
        var valid = Enumerable.Range(-AvoidedSteps, (AvoidedSteps * 2) + 1)
            .Select(offset => Compute(key, step + offset))
            .ToHashSet(StringComparer.Ordinal);

        return Enumerable.Range(0, valid.Count + 1)
            .Select(number => number.ToString("D6", CultureInfo.InvariantCulture))
            .First(code => !valid.Contains(code));
    }

    private static long StepOf(DateTimeOffset at) => at.ToUnixTimeSeconds() / StepSeconds;

    private static string Compute(byte[] key, long step)
    {
        Span<byte> counter = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);

#pragma warning disable CA5350 // RFC 6238 and authenticator apps use HMAC-SHA1.
        var hash = HMACSHA1.HashData(key, counter);
#pragma warning restore CA5350

        var offset = hash[^1] & 0x0F;
        var number = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset, sizeof(int))) & 0x7FFFFFFF;

        return (number % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    private static byte[] Decode(string sharedKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sharedKey);

        var bytes = new List<byte>();
        var buffer = 0;
        var bits = 0;

        foreach (var character in sharedKey.Where(c => c is not (' ' or '=')))
        {
            var value = Base32Alphabet.IndexOf(char.ToUpperInvariant(character), StringComparison.Ordinal);

            if (value < 0)
            {
                throw new FormatException("The shared key is not Base32.");
            }

            buffer = ((buffer << 5) | value) & 0xFFFF;
            bits += 5;

            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)(buffer >> bits));
            }
        }

        return [.. bytes];
    }
}
```

#### `tests/Neba.TestFactory/Security/ConfirmTwoFactorSetupDtoFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class ConfirmTwoFactorSetupDtoFactory
{
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    internal static ConfirmTwoFactorSetupDto Create(
        IReadOnlyCollection<string>? recoveryCodes = null,
        TokenPair? tokens = null,
        Ulid? userId = null,
        string? email = null)
        => new()
        {
            RecoveryCodes = recoveryCodes ?? ["ABCDE-FGHJK", "MNPQR-TVWXY"],
            Tokens = tokens ?? TokenPairFactory.Create(),
            UserId = userId ?? Ulid.NewUlid(),
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<ConfirmTwoFactorSetupDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ConfirmTwoFactorSetupDto
        {
            RecoveryCodes = [.. faker.Make(10, () => faker.Random.Replace("?????-?????"))],
            Tokens = TokenPairFactory.Bogus(1, faker).Single(),
            UserId = Ulid.Bogus(faker),
            Email = faker.Internet.Email(),
        })];
    }

    internal static IReadOnlyCollection<ConfirmTwoFactorSetupDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/ConfirmTwoFactorSetupRequestFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class ConfirmTwoFactorSetupRequestFactory
{
    public const string ValidCode = "123456";

    public static ConfirmTwoFactorSetupRequest Create(
        string? code = null)
        => new()
        {
            Code = code ?? ValidCode,
        };

    internal static IReadOnlyCollection<ConfirmTwoFactorSetupRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ConfirmTwoFactorSetupRequest
        {
            Code = faker.Random.ReplaceNumbers("######"),
        })];
    }

    public static IReadOnlyCollection<ConfirmTwoFactorSetupRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/ConfirmTwoFactorSetupResponseFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class ConfirmTwoFactorSetupResponseFactory
{
    public const string ValidAccessToken = LoginResponseFactory.ValidAccessToken;
    public const string ValidRefreshToken = LoginResponseFactory.ValidRefreshToken;
    public static readonly DateTimeOffset ValidExpiresAt = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public const string ValidUserId = LoginResponseFactory.ValidUserId;
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    public static ConfirmTwoFactorSetupResponse Create(
        IReadOnlyCollection<string>? recoveryCodes = null,
        string? accessToken = null,
        string? refreshToken = null,
        DateTimeOffset? expiresAt = null,
        string? userId = null,
        string? email = null)
        => new()
        {
            RecoveryCodes = recoveryCodes ?? ["ABCDE-FGHJK", "MNPQR-TVWXY"],
            AccessToken = accessToken ?? ValidAccessToken,
            RefreshToken = refreshToken ?? ValidRefreshToken,
            ExpiresAt = expiresAt ?? ValidExpiresAt,
            UserId = userId ?? ValidUserId,
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<ConfirmTwoFactorSetupResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ConfirmTwoFactorSetupResponse
        {
            RecoveryCodes = [.. faker.Make(10, () => faker.Random.Replace("?????-?????"))],
            AccessToken = faker.Random.AlphaNumeric(256),
            RefreshToken = faker.Random.AlphaNumeric(64),
            ExpiresAt = faker.Date.FutureOffset(),
            UserId = Ulid.BogusString(faker),
            Email = faker.Internet.Email(),
        })];
    }

    public static IReadOnlyCollection<ConfirmTwoFactorSetupResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/GetTwoFactorStatusResponseFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.GetTwoFactorStatus;

namespace Neba.TestFactory.Security;

public static class GetTwoFactorStatusResponseFactory
{
    public const bool ValidIsEnabled = true;
    public const int ValidRecoveryCodesRemaining = 10;

    public static GetTwoFactorStatusResponse Create(
        bool? isEnabled = null,
        int? recoveryCodesRemaining = null)
        => new()
        {
            IsEnabled = isEnabled ?? ValidIsEnabled,
            RecoveryCodesRemaining = recoveryCodesRemaining ?? ValidRecoveryCodesRemaining,
        };

    /// <summary>The status of a user with two-factor sign-in off.</summary>
    public static GetTwoFactorStatusResponse CreateOff()
        => Create(isEnabled: false, recoveryCodesRemaining: 0);

    internal static IReadOnlyCollection<GetTwoFactorStatusResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            // No codes are counted while two-factor sign-in is off.
            var isEnabled = faker.Random.Bool();

            return new GetTwoFactorStatusResponse
            {
                IsEnabled = isEnabled,
                RecoveryCodesRemaining = isEnabled ? faker.Random.Int(0, 10) : 0,
            };
        })];
    }

    public static IReadOnlyCollection<GetTwoFactorStatusResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/LoginDtoFactory.cs` (change)

```diff
diff --git a/tests/Neba.TestFactory/Security/LoginDtoFactory.cs b/tests/Neba.TestFactory/Security/LoginDtoFactory.cs
index 8924815..002f2e3 100644
--- a/tests/Neba.TestFactory/Security/LoginDtoFactory.cs
+++ b/tests/Neba.TestFactory/Security/LoginDtoFactory.cs
@@ -10,6 +10,7 @@ public static class LoginDtoFactory
     public const string ValidRefreshToken = "test-refresh-token-value";
     public static readonly DateTimeOffset ValidExpiresAt = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
     public const string ValidEmail = "test@bowlneba.com";
+    public const string ValidTwoFactorChallenge = LoginResponseFactory.ValidTwoFactorChallenge;
 
     internal static LoginDto Create(
         string? accessToken = null,
@@ -19,21 +20,30 @@ public static class LoginDtoFactory
         string? email = null)
         => new()
         {
-            AccessToken = accessToken ?? ValidAccessToken,
-            RefreshToken = refreshToken ?? ValidRefreshToken,
-            ExpiresAt = expiresAt ?? ValidExpiresAt,
+            Tokens = TokenPairFactory.Create(
+                accessToken ?? ValidAccessToken,
+                refreshToken ?? ValidRefreshToken,
+                expiresAt ?? ValidExpiresAt),
             UserId = userId ?? Ulid.NewUlid(),
             Email = email ?? ValidEmail,
         };
 
+    /// <summary>The password step's result for a user with two-factor sign-in: no tokens, no email.</summary>
+    internal static LoginDto CreateChallenge(
+        Ulid? userId = null,
+        string? twoFactorChallenge = null)
+        => new()
+        {
+            UserId = userId ?? Ulid.NewUlid(),
+            TwoFactorChallenge = twoFactorChallenge ?? ValidTwoFactorChallenge,
+        };
+
     internal static IReadOnlyCollection<LoginDto> Bogus(int count, Faker faker)
     {
         ArgumentNullException.ThrowIfNull(faker);
         return [.. Enumerable.Range(0, count).Select(_ => new LoginDto
         {
-            AccessToken = faker.Random.AlphaNumeric(256),
-            RefreshToken = faker.Random.AlphaNumeric(64),
-            ExpiresAt = faker.Date.FutureOffset(),
+            Tokens = TokenPairFactory.Bogus(1, faker).Single(),
             UserId = Ulid.Bogus(faker),
             Email = faker.Internet.Email(),
         })];
```

#### `tests/Neba.TestFactory/Security/LoginResponseFactory.cs` (change)

```diff
diff --git a/tests/Neba.TestFactory/Security/LoginResponseFactory.cs b/tests/Neba.TestFactory/Security/LoginResponseFactory.cs
index 5c835e4..fe11334 100644
--- a/tests/Neba.TestFactory/Security/LoginResponseFactory.cs
+++ b/tests/Neba.TestFactory/Security/LoginResponseFactory.cs
@@ -11,6 +11,7 @@ public static class LoginResponseFactory
     public static readonly DateTimeOffset ValidExpiresAt = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
     public const string ValidUserId = "01000000000000000000000001";
     public const string ValidEmail = "test@bowlneba.com";
+    public const string ValidTwoFactorChallenge = "test-two-factor-challenge";
 
     public static LoginResponse Create(
         string? accessToken = null,
@@ -27,6 +28,16 @@ public static class LoginResponseFactory
             Email = email ?? ValidEmail,
         };
 
+    /// <summary>The password step's response for a user with two-factor sign-in: no tokens, no email.</summary>
+    public static LoginResponse CreateChallenge(
+        string? userId = null,
+        string? twoFactorChallenge = null)
+        => new()
+        {
+            UserId = userId ?? ValidUserId,
+            TwoFactorChallenge = twoFactorChallenge ?? ValidTwoFactorChallenge,
+        };
+
     internal static IReadOnlyCollection<LoginResponse> Bogus(int count, Faker faker)
     {
         ArgumentNullException.ThrowIfNull(faker);
```

#### `tests/Neba.TestFactory/Security/NewSessionFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

namespace Neba.TestFactory.Security;

public static class NewSessionFactory
{
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    internal static NewSession Create(
        TokenPair? tokens = null,
        Ulid? userId = null,
        string? email = null)
        => new()
        {
            Tokens = tokens ?? TokenPairFactory.Create(),
            UserId = userId ?? Ulid.NewUlid(),
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<NewSession> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new NewSession
        {
            Tokens = TokenPairFactory.Bogus(1, faker).Single(),
            UserId = Ulid.Bogus(faker),
            Email = faker.Internet.Email(),
        })];
    }

    internal static IReadOnlyCollection<NewSession> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/ReplaceRecoveryCodesDtoFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

namespace Neba.TestFactory.Security;

public static class ReplaceRecoveryCodesDtoFactory
{
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    internal static ReplaceRecoveryCodesDto Create(
        IReadOnlyCollection<string>? recoveryCodes = null,
        TokenPair? tokens = null,
        Ulid? userId = null,
        string? email = null)
        => new()
        {
            RecoveryCodes = recoveryCodes ?? ["ABCDE-FGHJK", "MNPQR-TVWXY"],
            Tokens = tokens ?? TokenPairFactory.Create(),
            UserId = userId ?? Ulid.NewUlid(),
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<ReplaceRecoveryCodesDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ReplaceRecoveryCodesDto
        {
            RecoveryCodes = [.. faker.Make(10, () => faker.Random.Replace("?????-?????"))],
            Tokens = TokenPairFactory.Bogus(1, faker).Single(),
            UserId = Ulid.Bogus(faker),
            Email = faker.Internet.Email(),
        })];
    }

    internal static IReadOnlyCollection<ReplaceRecoveryCodesDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/ReplaceRecoveryCodesRequestFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

namespace Neba.TestFactory.Security;

public static class ReplaceRecoveryCodesRequestFactory
{
    public const string ValidPassword = LoginRequestFactory.ValidPassword;
    public const string ValidCode = "123456";
    public const bool ValidIsRecoveryCode = false;

    public static ReplaceRecoveryCodesRequest Create(
        string? password = null,
        string? code = null,
        bool? isRecoveryCode = null)
        => new()
        {
            Password = password ?? ValidPassword,
            Code = code ?? ValidCode,
            IsRecoveryCode = isRecoveryCode ?? ValidIsRecoveryCode,
        };

    internal static IReadOnlyCollection<ReplaceRecoveryCodesRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ReplaceRecoveryCodesRequest
        {
            Password = faker.Internet.Password(12, false, "\\w", "A1a"),
            Code = faker.Random.ReplaceNumbers("######"),
            IsRecoveryCode = faker.Random.Bool(),
        })];
    }

    public static IReadOnlyCollection<ReplaceRecoveryCodesRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/ReplaceRecoveryCodesResponseFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

namespace Neba.TestFactory.Security;

public static class ReplaceRecoveryCodesResponseFactory
{
    public const string ValidAccessToken = LoginResponseFactory.ValidAccessToken;
    public const string ValidRefreshToken = LoginResponseFactory.ValidRefreshToken;
    public static readonly DateTimeOffset ValidExpiresAt = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public const string ValidUserId = LoginResponseFactory.ValidUserId;
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    public static ReplaceRecoveryCodesResponse Create(
        IReadOnlyCollection<string>? recoveryCodes = null,
        string? accessToken = null,
        string? refreshToken = null,
        DateTimeOffset? expiresAt = null,
        string? userId = null,
        string? email = null)
        => new()
        {
            RecoveryCodes = recoveryCodes ?? ["ABCDE-FGHJK", "MNPQR-TVWXY"],
            AccessToken = accessToken ?? ValidAccessToken,
            RefreshToken = refreshToken ?? ValidRefreshToken,
            ExpiresAt = expiresAt ?? ValidExpiresAt,
            UserId = userId ?? ValidUserId,
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<ReplaceRecoveryCodesResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ReplaceRecoveryCodesResponse
        {
            RecoveryCodes = [.. faker.Make(10, () => faker.Random.Replace("?????-?????"))],
            AccessToken = faker.Random.AlphaNumeric(256),
            RefreshToken = faker.Random.AlphaNumeric(64),
            ExpiresAt = faker.Date.FutureOffset(),
            UserId = Ulid.BogusString(faker),
            Email = faker.Internet.Email(),
        })];
    }

    public static IReadOnlyCollection<ReplaceRecoveryCodesResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/ResetTwoFactorRequestFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.ResetTwoFactor;

namespace Neba.TestFactory.Security;

public static class ResetTwoFactorRequestFactory
{
    public const string ValidUserId = LoginResponseFactory.ValidUserId;

    public static ResetTwoFactorRequest Create(
        string? userId = null)
        => new()
        {
            UserId = userId ?? ValidUserId,
        };

    internal static IReadOnlyCollection<ResetTwoFactorRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ResetTwoFactorRequest
        {
            UserId = Ulid.BogusString(faker),
        })];
    }

    public static IReadOnlyCollection<ResetTwoFactorRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/SignInWithTwoFactorDtoFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

namespace Neba.TestFactory.Security;

public static class SignInWithTwoFactorDtoFactory
{
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    internal static SignInWithTwoFactorDto Create(
        TokenPair? tokens = null,
        Ulid? userId = null,
        string? email = null)
        => new()
        {
            Tokens = tokens ?? TokenPairFactory.Create(),
            UserId = userId ?? Ulid.NewUlid(),
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<SignInWithTwoFactorDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new SignInWithTwoFactorDto
        {
            Tokens = TokenPairFactory.Bogus(1, faker).Single(),
            UserId = Ulid.Bogus(faker),
            Email = faker.Internet.Email(),
        })];
    }

    internal static IReadOnlyCollection<SignInWithTwoFactorDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/SignInWithTwoFactorRequestFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.SignInWithTwoFactor;

namespace Neba.TestFactory.Security;

public static class SignInWithTwoFactorRequestFactory
{
    public const string ValidUserId = LoginResponseFactory.ValidUserId;
    public const string ValidChallenge = LoginResponseFactory.ValidTwoFactorChallenge;
    public const string ValidCode = "123456";
    public const bool ValidIsRecoveryCode = false;

    public static SignInWithTwoFactorRequest Create(
        string? userId = null,
        string? challenge = null,
        string? code = null,
        bool? isRecoveryCode = null)
        => new()
        {
            UserId = userId ?? ValidUserId,
            Challenge = challenge ?? ValidChallenge,
            Code = code ?? ValidCode,
            IsRecoveryCode = isRecoveryCode ?? ValidIsRecoveryCode,
        };

    internal static IReadOnlyCollection<SignInWithTwoFactorRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new SignInWithTwoFactorRequest
        {
            UserId = Ulid.BogusString(faker),
            Challenge = faker.Random.AlphaNumeric(128),
            Code = faker.Random.ReplaceNumbers("######"),
            IsRecoveryCode = faker.Random.Bool(),
        })];
    }

    public static IReadOnlyCollection<SignInWithTwoFactorRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/SignInWithTwoFactorResponseFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.SignInWithTwoFactor;

namespace Neba.TestFactory.Security;

public static class SignInWithTwoFactorResponseFactory
{
    public const string ValidAccessToken = LoginResponseFactory.ValidAccessToken;
    public const string ValidRefreshToken = LoginResponseFactory.ValidRefreshToken;
    public static readonly DateTimeOffset ValidExpiresAt = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public const string ValidUserId = LoginResponseFactory.ValidUserId;
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    public static SignInWithTwoFactorResponse Create(
        string? accessToken = null,
        string? refreshToken = null,
        DateTimeOffset? expiresAt = null,
        string? userId = null,
        string? email = null)
        => new()
        {
            AccessToken = accessToken ?? ValidAccessToken,
            RefreshToken = refreshToken ?? ValidRefreshToken,
            ExpiresAt = expiresAt ?? ValidExpiresAt,
            UserId = userId ?? ValidUserId,
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<SignInWithTwoFactorResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new SignInWithTwoFactorResponse
        {
            AccessToken = faker.Random.AlphaNumeric(256),
            RefreshToken = faker.Random.AlphaNumeric(64),
            ExpiresAt = faker.Date.FutureOffset(),
            UserId = Ulid.BogusString(faker),
            Email = faker.Internet.Email(),
        })];
    }

    public static IReadOnlyCollection<SignInWithTwoFactorResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/StartTwoFactorSetupRequestFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.StartTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class StartTwoFactorSetupRequestFactory
{
    public const string ValidPassword = LoginRequestFactory.ValidPassword;

    public static StartTwoFactorSetupRequest Create(
        string? password = null)
        => new()
        {
            Password = password ?? ValidPassword,
        };

    internal static IReadOnlyCollection<StartTwoFactorSetupRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new StartTwoFactorSetupRequest
        {
            Password = faker.Internet.Password(12, false, "\\w", "A1a"),
        })];
    }

    public static IReadOnlyCollection<StartTwoFactorSetupRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/StartTwoFactorSetupResponseFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.StartTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class StartTwoFactorSetupResponseFactory
{
    public const string ValidSharedKey = "JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP";
    public static readonly Uri ValidAuthenticatorUri = new("otpauth://totp/BowlNEBA:test%40bowlneba.com?secret=JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP&issuer=BowlNEBA&digits=6");

    public static StartTwoFactorSetupResponse Create(
        string? sharedKey = null,
        Uri? authenticatorUri = null)
        => new()
        {
            SharedKey = sharedKey ?? ValidSharedKey,
            AuthenticatorUri = authenticatorUri ?? ValidAuthenticatorUri,
        };

    internal static IReadOnlyCollection<StartTwoFactorSetupResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new StartTwoFactorSetupResponse
        {
            SharedKey = faker.Random.String2(32, "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"),
            AuthenticatorUri = new Uri($"otpauth://totp/BowlNEBA:{Uri.EscapeDataString(faker.Internet.Email())}?secret={faker.Random.String2(32, "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567")}&issuer=BowlNEBA&digits=6"),
        })];
    }

    public static IReadOnlyCollection<StartTwoFactorSetupResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/StoredRefreshTokenFactory.cs` (change)

```diff
diff --git a/tests/Neba.TestFactory/Security/StoredRefreshTokenFactory.cs b/tests/Neba.TestFactory/Security/StoredRefreshTokenFactory.cs
index b115aa0..2155f80 100644
--- a/tests/Neba.TestFactory/Security/StoredRefreshTokenFactory.cs
+++ b/tests/Neba.TestFactory/Security/StoredRefreshTokenFactory.cs
@@ -1,5 +1,6 @@
 using Bogus;
 
+using Neba.Api.Contracts.Security;
 using Neba.Api.Security.Domain;
 
 namespace Neba.TestFactory.Security;
@@ -8,15 +9,18 @@ public static class StoredRefreshTokenFactory
 {
     public const string ValidHash = "hashed-refresh-token-value";
     public static readonly DateTimeOffset ValidIssuedAt = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
+    public static readonly IReadOnlyList<string> ValidAuthenticationMethods = AuthenticationMethods.PasswordOnly;
 
     public static StoredRefreshToken Create(
         string? hash = null,
         DateTimeOffset? issuedAt = null,
-        IReadOnlyList<TokenSlot>? extraSlots = null)
+        IReadOnlyList<TokenSlot>? extraSlots = null,
+        IReadOnlyList<string>? authenticationMethods = null)
         => new()
         {
             Slots = [.. new[] { new TokenSlot { Hash = hash ?? ValidHash, GracedUntil = null } }, .. extraSlots ?? []],
             IssuedAt = issuedAt ?? ValidIssuedAt,
+            AuthenticationMethods = authenticationMethods ?? ValidAuthenticationMethods,
         };
 
     internal static IReadOnlyCollection<StoredRefreshToken> Bogus(int count, Faker faker)
@@ -26,6 +30,7 @@ public static class StoredRefreshTokenFactory
         {
             Slots = [new TokenSlot { Hash = faker.Random.Hash(), GracedUntil = null }],
             IssuedAt = faker.Date.PastOffset(2),
+            AuthenticationMethods = faker.Random.Bool() ? AuthenticationMethods.PasswordOnly : AuthenticationMethods.TwoFactor,
         })];
     }
 
```

#### `tests/Neba.TestFactory/Security/TestAuthenticatorSecrets.cs` (new)

```csharp
using System.Security.Cryptography;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Encryption;

namespace Neba.TestFactory.Security;

/// <summary>
/// The <see cref="AuthenticatorSecrets"/> encryptor and hasher for tests. The keys are fixed for the test
/// process, so a value sealed or hashed through one container reads back through another on the same database.
/// </summary>
internal static class TestAuthenticatorSecrets
{
    private static readonly string PrivateKey = CreatePrivateKey();
    private static readonly byte[] HashKey = [.. Enumerable.Repeat((byte)7, 32)];

    public static IEncryptor<AuthenticatorSecrets> CreateEncryptor()
        => CreateEncryptor(new LocalKeyWrapper(PrivateKey));

    /// <summary>An encryptor that fails every wrap and unwrap, as when Key Vault cannot be reached.</summary>
    public static IEncryptor<AuthenticatorSecrets> CreateUnavailableEncryptor()
        => CreateEncryptor(new UnavailableKeyWrapper());

    public static IHasher<AuthenticatorSecrets> CreateHasher()
        => new Hasher<AuthenticatorSecrets>(HashKey);

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers both. Call again with <paramref name="encryptor"/> to replace the encryptor: the last
        /// registration wins.
        /// </summary>
        public IServiceCollection AddTestAuthenticatorSecrets(IEncryptor<AuthenticatorSecrets>? encryptor = null)
            => services
                .AddSingleton(encryptor ?? CreateEncryptor())
                .AddSingleton(CreateHasher());
    }

    private static Encryptor<AuthenticatorSecrets> CreateEncryptor(IKeyWrapper keyWrapper)
        => new(keyWrapper, NullLogger<Encryptor<AuthenticatorSecrets>>.Instance);

    private static string CreatePrivateKey()
    {
        using var rsa = RSA.Create(2048);

        return Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
    }

    private sealed class UnavailableKeyWrapper : IKeyWrapper
    {
        private const string Message = "Key Vault is unavailable (test).";

        public Task<WrappedKey> WrapAsync(byte[] key, CancellationToken ct)
            => Task.FromException<WrappedKey>(new InvalidOperationException(Message));

        public Task<byte[]> UnwrapAsync(string keyVersion, byte[] wrappedKey, CancellationToken ct)
            => Task.FromException<byte[]>(new InvalidOperationException(Message));
    }
}
```

#### `tests/Neba.TestFactory/Security/TurnOffTwoFactorDtoFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

namespace Neba.TestFactory.Security;

public static class TurnOffTwoFactorDtoFactory
{
    internal static TurnOffTwoFactorDto Create(
        NewSession? session = null)
        => new()
        {
            Session = session ?? NewSessionFactory.Create(),
        };

    /// <summary>The result when two-factor sign-in was already off: no new session.</summary>
    internal static TurnOffTwoFactorDto CreateAlreadyOff()
        => new() { Session = null };

    internal static IReadOnlyCollection<TurnOffTwoFactorDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new TurnOffTwoFactorDto
        {
            Session = NewSessionFactory.Bogus(1, faker).Single(),
        })];
    }

    internal static IReadOnlyCollection<TurnOffTwoFactorDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/TurnOffTwoFactorRequestFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.TurnOffTwoFactor;

namespace Neba.TestFactory.Security;

public static class TurnOffTwoFactorRequestFactory
{
    public const string ValidPassword = LoginRequestFactory.ValidPassword;
    public const string ValidCode = "123456";
    public const bool ValidIsRecoveryCode = false;

    public static TurnOffTwoFactorRequest Create(
        string? password = null,
        string? code = null,
        bool? isRecoveryCode = null)
        => new()
        {
            Password = password ?? ValidPassword,
            Code = code ?? ValidCode,
            IsRecoveryCode = isRecoveryCode ?? ValidIsRecoveryCode,
        };

    internal static IReadOnlyCollection<TurnOffTwoFactorRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new TurnOffTwoFactorRequest
        {
            Password = faker.Internet.Password(12, false, "\\w", "A1a"),
            Code = faker.Random.ReplaceNumbers("######"),
            IsRecoveryCode = faker.Random.Bool(),
        })];
    }

    public static IReadOnlyCollection<TurnOffTwoFactorRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/TurnOffTwoFactorResponseFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security.TurnOffTwoFactor;

namespace Neba.TestFactory.Security;

public static class TurnOffTwoFactorResponseFactory
{
    public const string ValidAccessToken = LoginResponseFactory.ValidAccessToken;
    public const string ValidRefreshToken = LoginResponseFactory.ValidRefreshToken;
    public static readonly DateTimeOffset ValidExpiresAt = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public const string ValidUserId = LoginResponseFactory.ValidUserId;
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    public static TurnOffTwoFactorResponse Create(
        string? accessToken = null,
        string? refreshToken = null,
        DateTimeOffset? expiresAt = null,
        string? userId = null,
        string? email = null)
        => new()
        {
            AccessToken = accessToken ?? ValidAccessToken,
            RefreshToken = refreshToken ?? ValidRefreshToken,
            ExpiresAt = expiresAt ?? ValidExpiresAt,
            UserId = userId ?? ValidUserId,
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<TurnOffTwoFactorResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new TurnOffTwoFactorResponse
        {
            AccessToken = faker.Random.AlphaNumeric(256),
            RefreshToken = faker.Random.AlphaNumeric(64),
            ExpiresAt = faker.Date.FutureOffset(),
            UserId = Ulid.BogusString(faker),
            Email = faker.Internet.Email(),
        })];
    }

    public static IReadOnlyCollection<TurnOffTwoFactorResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/TwoFactorSetupDtoFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class TwoFactorSetupDtoFactory
{
    public const string ValidSharedKey = "JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP";
    public static readonly Uri ValidAuthenticatorUri = new("otpauth://totp/BowlNEBA:test%40bowlneba.com?secret=JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP&issuer=BowlNEBA&digits=6");

    internal static TwoFactorSetupDto Create(
        string? sharedKey = null,
        Uri? authenticatorUri = null)
        => new()
        {
            SharedKey = sharedKey ?? ValidSharedKey,
            AuthenticatorUri = authenticatorUri ?? ValidAuthenticatorUri,
        };

    internal static IReadOnlyCollection<TwoFactorSetupDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new TwoFactorSetupDto
        {
            SharedKey = faker.Random.String2(32, "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"),
            AuthenticatorUri = new Uri($"otpauth://totp/BowlNEBA:{Uri.EscapeDataString(faker.Internet.Email())}?secret={faker.Random.String2(32, "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567")}&issuer=BowlNEBA&digits=6"),
        })];
    }

    internal static IReadOnlyCollection<TwoFactorSetupDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/TwoFactorStatusDtoFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

namespace Neba.TestFactory.Security;

public static class TwoFactorStatusDtoFactory
{
    public const bool ValidIsEnabled = true;
    public const int ValidRecoveryCodesRemaining = 10;

    internal static TwoFactorStatusDto Create(
        bool? isEnabled = null,
        int? recoveryCodesRemaining = null)
        => new()
        {
            IsEnabled = isEnabled ?? ValidIsEnabled,
            RecoveryCodesRemaining = recoveryCodesRemaining ?? ValidRecoveryCodesRemaining,
        };

    /// <summary>The status of a user with two-factor sign-in off.</summary>
    internal static TwoFactorStatusDto CreateOff()
        => Create(isEnabled: false, recoveryCodesRemaining: 0);

    internal static IReadOnlyCollection<TwoFactorStatusDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            // No codes are counted while two-factor sign-in is off.
            var isEnabled = faker.Random.Bool();

            return new TwoFactorStatusDto
            {
                IsEnabled = isEnabled,
                RecoveryCodesRemaining = isEnabled ? faker.Random.Int(0, 10) : 0,
            };
        })];
    }

    internal static IReadOnlyCollection<TwoFactorStatusDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### `tests/Neba.TestFactory/Security/TwoFactorUserSeeder.cs` (new)

```csharp
using Microsoft.AspNetCore.Identity;

using Neba.Api.Security.Domain;

namespace Neba.TestFactory.Security;

/// <summary>What the user would hold after turning two-factor sign-in on.</summary>
public sealed record TwoFactorEnrollment(string SharedKey, IReadOnlyList<string> RecoveryCodes);

/// <summary>
/// Turns two-factor sign-in on through <see cref="UserManager{TUser}"/>, without the setup endpoints.
/// The container behind the manager must register the two-factor store and secrets.
/// </summary>
public static class TwoFactorUserSeeder
{
    public const int RecoveryCodeCount = 10;

    /// <summary>Creates a confirmed user with two-factor sign-in on.</summary>
    public static async Task<(ApplicationUser User, TwoFactorEnrollment Enrollment)> SeedAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser? user = null,
        string? password = null)
    {
        ArgumentNullException.ThrowIfNull(userManager);

        var seeded = user ?? ApplicationUserFactory.Create(emailConfirmed: true);
        EnsureSucceeded(await userManager.CreateAsync(seeded, password ?? LoginRequestFactory.ValidPassword));

        return (seeded, await EnableAsync(userManager, seeded));
    }

    /// <summary>Turns two-factor sign-in on for a stored user. Renews the security stamp.</summary>
    public static async Task<TwoFactorEnrollment> EnableAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(userManager);
        ArgumentNullException.ThrowIfNull(user);

        EnsureSucceeded(await userManager.ResetAuthenticatorKeyAsync(user));

        var sharedKey = await userManager.GetAuthenticatorKeyAsync(user)
            ?? throw new InvalidOperationException("The new authenticator key could not be read.");

        EnsureSucceeded(await userManager.SetTwoFactorEnabledAsync(user, enabled: true));

        var codes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount)
            ?? throw new InvalidOperationException("Recovery codes could not be created.");

        return new TwoFactorEnrollment(sharedKey, [.. codes]);
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Seeding a two-factor user failed: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }
    }
}
```

#### `tests/Neba.TestFactory/Security/UserDetailDtoFactory.cs` (change)

```diff
diff --git a/tests/Neba.TestFactory/Security/UserDetailDtoFactory.cs b/tests/Neba.TestFactory/Security/UserDetailDtoFactory.cs
index 1f67136..78c947f 100644
--- a/tests/Neba.TestFactory/Security/UserDetailDtoFactory.cs
+++ b/tests/Neba.TestFactory/Security/UserDetailDtoFactory.cs
@@ -8,6 +8,7 @@ public static class UserDetailDtoFactory
 {
     public const string ValidEmail = "director@bowlneba.com";
     public const string ValidRole = "Tournament Director";
+    public const bool ValidTwoFactorEnabled = false;
     public const string ValidVersion = "8a2c1f4e-5b7d-4c0a-9e31-6f2b8d4a7c19";
 
     internal static UserDetailDto Create(
@@ -17,7 +18,8 @@ public static class UserDetailDtoFactory
         IReadOnlyCollection<string>? roles = null,
         IReadOnlyCollection<string>? addedPermissions = null,
         IReadOnlyCollection<string>? removedPermissions = null,
-        string? version = null)
+        string? version = null,
+        bool? twoFactorEnabled = null)
         => new()
         {
             UserId = userId ?? Ulid.NewUlid(),
@@ -26,7 +28,8 @@ public static class UserDetailDtoFactory
             Roles = roles ?? [ValidRole],
             AddedPermissions = addedPermissions ?? ["Sponsors.CreateSponsor"],
             RemovedPermissions = removedPermissions ?? ["Tournaments.DeleteTournament"],
-            Version = version ?? ValidVersion
+            Version = version ?? ValidVersion,
+            TwoFactorEnabled = twoFactorEnabled ?? ValidTwoFactorEnabled
         };
 
     internal static IReadOnlyCollection<UserDetailDto> Bogus(int count, Faker faker)
@@ -40,7 +43,8 @@ public static class UserDetailDtoFactory
             Roles = [faker.Random.Word()],
             AddedPermissions = [],
             RemovedPermissions = [],
-            Version = faker.Random.Guid().ToString()
+            Version = faker.Random.Guid().ToString(),
+            TwoFactorEnabled = faker.Random.Bool()
         })];
     }
 
```

#### `tests/Neba.TestFactory/Security/UserDetailResponseFactory.cs` (change)

```diff
diff --git a/tests/Neba.TestFactory/Security/UserDetailResponseFactory.cs b/tests/Neba.TestFactory/Security/UserDetailResponseFactory.cs
index 5ccf882..571cd1c 100644
--- a/tests/Neba.TestFactory/Security/UserDetailResponseFactory.cs
+++ b/tests/Neba.TestFactory/Security/UserDetailResponseFactory.cs
@@ -6,6 +6,7 @@ namespace Neba.TestFactory.Security;
 
 public static class UserDetailResponseFactory
 {
+    public const bool ValidTwoFactorEnabled = false;
     public const string ValidVersion = "8a2c1f4e-5b7d-4c0a-9e31-6f2b8d4a7c19";
 
     public static UserDetailResponse Create(
@@ -15,7 +16,8 @@ public static class UserDetailResponseFactory
         IReadOnlyCollection<string>? roles = null,
         IReadOnlyCollection<string>? addedPermissions = null,
         IReadOnlyCollection<string>? removedPermissions = null,
-        string? version = null)
+        string? version = null,
+        bool? twoFactorEnabled = null)
         => new()
         {
             UserId = userId ?? UserSummaryResponseFactory.ValidUserId,
@@ -24,7 +26,8 @@ public static class UserDetailResponseFactory
             Roles = roles ?? [UserSummaryResponseFactory.ValidRole],
             AddedPermissions = addedPermissions ?? [],
             RemovedPermissions = removedPermissions ?? [],
-            Version = version ?? ValidVersion
+            Version = version ?? ValidVersion,
+            TwoFactorEnabled = twoFactorEnabled ?? ValidTwoFactorEnabled
         };
 
     internal static IReadOnlyCollection<UserDetailResponse> Bogus(int count, Faker faker)
@@ -38,7 +41,8 @@ public static class UserDetailResponseFactory
             Roles = [faker.Random.Word()],
             AddedPermissions = [],
             RemovedPermissions = [],
-            Version = faker.Random.Guid().ToString()
+            Version = faker.Random.Guid().ToString(),
+            TwoFactorEnabled = faker.Random.Bool()
         })];
     }
 
```

### Not checked

| Item | Where it shows up |
| --- | --- |
| `DELETE` with a body binding in FastEndpoints | The host test in commit 14 |
| Turn off, new codes and staff reset against the encrypted store (so far run only against Identity's default store with stubs) | Handler tests in commits 13, 14 and 16 |
| Identity internals, known only from reading its source | Store and provider tests in commit 6 |
| The visitor IP address and the deploy overlap in a deployed environment | Check before release |
| Existing `two_factor_enabled` data | Check before release |
| Sign-in in Playwright | Commit 22 |

## Phase 2: UI

All paths are under `src/Neba.Website.Server/` unless they start with another folder. No new API endpoint.

### Mockups

Static pages under `docs/plans/mockups/two-factor-sign-in/`, using the site theme (`mockup.css` holds layout only). The bar at the top switches states and dark mode. Sample data is made up, and the QR code is a drawing, not a real code.

- `two-factor-setup.html`: off, password, QR code and key, recovery codes, new codes, turn off.
- `two-factor-status-option-1.html`: the "on" view as one card of facts with two buttons (not chosen).
- `two-factor-status-option-2.html`: the "on" view as one row per setting, with a dot per recovery code (**chosen**).
- `login-two-factor.html`: both sign-in steps and each error.
- `edit-user-reset.html`: two-factor status, reset, confirmation and the blocked reasons.
- `gate-notice.html`: the gate notice beside an example action.

### Fixes the UI depends on

- **Retries** (`Services/ApiServicesConfiguration.cs`): `ISecurityApi` uses the default handler, which retries POST and DELETE on 5xx, 408, 429 and timeouts: a resend can count a failure twice, hit a spent challenge or lose one-time recovery codes. Register it with `DisableUnsafeRetries` (covers DELETE; GETs still retry) and raise its timeouts (attempt 30s, total 35s, breaker sampling 60s), because confirm, new codes and turn off call Key Vault and send email inline. This also stops retries on create user and the password calls. Extend the exception redactor to clear non-problem bodies for `/security/...`.
- **Double-counted passwords** (`Services/BearerTokenHandler.cs`): a signed-in user's login call carries their token, and a 401 makes the handler refresh and resend. Skip both on `/security/login` and `/security/login/two-factor`.
- **204 from turn off:** the generic `ApiExecutor.ExecuteAsync<T>` treats it as a failure. Call the non-generic overload and capture the body inside the call; no body means already off. Prove it through a real Refit client.

### `/account/two-factor`

- Create `Account/TwoFactor/TwoFactorSettings.razor` (status, state, dirty flag, API calls), `TwoFactorSetup.razor` (password, QR code, key, app link, code), `RecoveryCodesPanel.razor` and `.razor.js` (codes shown once, copy, download as `bowlneba-recovery-codes.txt`, saved checkbox; used by confirm and new codes), `TwoFactorProofForm.razor` (password plus app or recovery code; used by new codes and turn off).
- Create `Account/Session/SessionReplacement.cs`: take the refresh lock, set the cache, persist the cookie. `ChangePassword.razor` has this inline and moves to it; this feature would otherwise make four copies.
- Edit `Layout/AccountMenu.razor` ("Two-Factor Sign-In", `data-enhance-nav="false"`), `Directory.Packages.props`, the `.csproj` (QR package).
- Page: `<PageTitle>Two-Factor Sign-In - BowlNEBA</PageTitle>`, `InteractiveServerRenderMode(prerender: false)` (keeps secrets out of HTML), `[Authorize]`, `DirtyFormGuard`.

| State | Behaviour |
| --- | --- |
| Loading / load failed | Skeleton with `aria-busy` / error with Try again |
| Off | Explanation, **Turn on**, then password (starts setup) |
| Setup | QR code, key in groups of four with copy, **Open in authenticator app**, code field, Cancel |
| Codes after confirm | Codes, copy, download, saved checkbox; then **Sign in again**, with "The code you just used is spent. Wait for your app to show the next one." |
| On (mockup option 2) | One row each: this session (`SignedInWithTwoFactor` on the cascading principal; highlighted **Sign in again** when password only), recovery codes with a dot per code (highlighted when none) and **New codes**, **Turn off** |
| On, new codes | Proof form warning that old codes stop working; codes panel; **Done** reloads status |
| On, turn off | Proof form with "Use a recovery code instead", danger button; then Off with a success alert |

- **Sign in again** links to `/account/login?ReturnUrl=%2Faccount%2Ftwo-factor` with `data-enhance-nav="false"`.
- Responses: 400 and 422 show beside the field named `password` or `code` and clear the code; 401 is handled by `ApiExecutor` (signs out); 409 shows the detail and reloads status (no pending key returns to the password step); 429, 500 and transport errors stay with a generic message; an unknown outcome reloads status, and if confirm had succeeded says "Two-factor is on but your codes were not received. Sign in again, then make new recovery codes."
- Turn off 204 reloads status and leaves tokens alone.
- A new token pair (confirm, new codes, turn off) goes to cache then cookie through `SessionReplacement`. Show recovery codes whether or not the cookie write worked; if it failed, add a "Log in again" link after they are saved.
- Guard: dirty while a password or code is typed, while a key is pending, and while codes are unsaved ("Leave without saving your codes? They won't be shown again.").
- Secrets stay in component state only as long as the step needs: no browser storage, persistent component state or URLs. No new log parameters beyond status and exception.
- Inputs: password `current-password`; app code `autocomplete="one-time-code" inputmode="numeric" maxlength="32"`; recovery code `autocomplete="off" autocapitalize="characters" spellcheck="false"`. Focus moves to each step's heading; field errors use `aria-describedby`; copy and download report in a live region.
- Copy and download use a native click listener in the module (a clipboard call after a SignalR round trip can lose the user gesture).
- QR code: inline SVG path from `QrCode.EncodeText(uri, QrCode.Ecc.Medium)`, black on a white rectangle with a 4-module border, `role="img"` with a label; the key is the text alternative.
- Phone: one narrow card, QR scales, key wraps, codes in two columns or one, full-width buttons.

### `/account/login`: second step

- Edit `Account/Login/Login.razor` (replaces Phase 1's fail-closed message); create `Account/Login/TwoFactorFormModel.cs`. Still no render mode.
- Two forms with their own `FormName` and `SupplyParameterFromForm`, neither setting `action`, so `?ReturnUrl=` is kept. `userId` and the challenge are hidden fields: the challenge is already an encrypted, user-bound, five-minute token.
- Step two: code field; **Verify** first so Enter uses it; **Use a recovery code instead** / **Use your app instead** as a second submit with `formnovalidate` that makes no API call; **Cancel** as a link. Validate by hand in `OnSubmit`.
- Call `ISecurityApi.SignInWithTwoFactorAsync` directly (not `ApiExecutor`, which signs out on 401), so the visitor IP is forwarded. On 200 build the principal and properties through `SecurityClaimsBuilder` (copies `amr`) and sign in.

| Status | Behaviour |
| --- | --- |
| 200 | Sign in, go to the safe return URL |
| 400 | Field message |
| 401 | Step one: "Your sign-in has expired. Enter your email and password again." |
| 409 | Step one with the lockout message |
| 422 | Stay: "That code is incorrect or has already been used." |
| 429 | Stay: "Too many attempts. Wait a few minutes." and that the password may be needed again |
| 500 on an app code | Stay: "We couldn't check app codes right now. Try again, or use a recovery code." |
| Anything else | Stay, generic retry |

### Management Portal, Edit User

- `Management/Users/EditUser.razor`: add **Two-factor sign-in: On / Off**; **Reset two-factor** as a danger `BlockableButton` outside the permission-override block.
- Blocked, with the reason beside it: own account ("You can't reset your own two-factor sign-in. Use Two-Factor Sign-In in the account menu."); target is Admin and caller is not ("Only an Admin can reset an Admin's two-factor sign-in."); off ("Two-factor sign-in is off.").
- Otherwise `ConfirmActionModal` (removes authenticator and recovery codes, ends other sessions, emails them). On 204: toast, set `TwoFactorEnabled` false in place (a reload would drop unsaved overrides); the page's dirty flag is untouched. Failure has its own title, "Unable to Reset Two-Factor", and suggests reloading the user.
- `Management/Users/UserList.razor`: Admin rows get the edit link (also changes `UserListTests` and `Users.spec.ts`).

### Phone menu

- `Layout/NavMenu.razor`: inside an `AuthorizeView` with no policy, three `nav-phone-only` links: Two-Factor Sign-In, Change Password, Logout. Covered by `NavMenuTests` (signed in and not) and `tests/e2e/TwoFactorPhoneMenu.spec.ts`. The two help pages say how to find the links on a phone.

### Gate notice

- Create `Components/TwoFactorRequiredNotice.razor`, two required parameters (`Activity`, such as "Filing", and `Verb`, such as "file"), no live consumer. Session has `mfa`: renders nothing, no call. Otherwise reads status: off explains why and links to `/account/two-factor`; on offers **Sign in again** with the current path as return URL; loading skeleton; failure shows neutral text with both links. No child wrapping or callback until #298 needs it.
- It reads the cookie principal, so it can stay silent for up to 15 minutes after a reset elsewhere (accepted limit).

### Help docs

- Create `docs/help/two-factor-sign-in.md` (turn on, next-code note, saving codes, new codes, turn off, lost device, stale app entries after restarting setup, other sessions end, unused reset or invite links stop working), `sign-in-with-two-factor.md`, `reset-two-factor.md`.
- Update `edit-user.md`, `list-users.md`, `change-password.md`, `reset-password.md`, `forgot-password.md` (a password reset does not turn two-factor off). Screenshot specs under `tests/e2e/docs-screenshots/`, with fake keys and codes.

### How to read the Phase 2 code

- Same rules as Phase 1, but each diff is against `af05c38b` **with all Phase 1 code applied**.
- Built on 2026-12-04 in a throwaway copy on top of the Phase 1 code: `Neba.Website.slnx` with 0 warnings, `Neba.Website.Tests` 3546 of 3546, Jest 630 of 630 (run on macOS, not the `node:24-slim` container), and the `Users`, `AccountMenu`, `EditUser`, `ChangePassword` and `UnsavedChangesGuard` Playwright specs on all three projects. Temporary browser checks against the mock covered the two-step login and its errors, turn on, new codes, turn off, copy and download.
- Checked: the real Refit client treats a 204 from turn off and reset as success with no content; `ISecurityApi` sends POST, PUT and DELETE once while GET still retries; the login page responds `no-store`; two `SupplyParameterFromForm` forms work in Chrome, Pixel 5 and WebKit.
- Package APIs were checked against NuGet XML docs.

### Code: website fixes and session helper

#### `src/Neba.Website.Server/Account/ChangePassword/ChangePassword.razor` (change)

```diff
diff --git a/src/Neba.Website.Server/Account/ChangePassword/ChangePassword.razor b/src/Neba.Website.Server/Account/ChangePassword/ChangePassword.razor
index a054c7fb..7c2877c0 100644
--- a/src/Neba.Website.Server/Account/ChangePassword/ChangePassword.razor
+++ b/src/Neba.Website.Server/Account/ChangePassword/ChangePassword.razor
@@ -12,8 +12,7 @@
 
 @inject ApiExecutor ApiExecutor
 @inject ISecurityApi SecurityApi
-@inject SessionTokenCache TokenCache
-@inject ISessionCookieSync SessionCookieSync
+@inject SessionReplacement SessionReplacement
 
 <PageTitle>Change Password - BowlNEBA</PageTitle>
 
@@ -148,20 +147,8 @@
         var response = result.Value;
         var tokens = new SessionTokens(response.UserId, response.Email, response.AccessToken, response.RefreshToken);
 
-        // The API revoked the old refresh token, so this circuit must switch to the new pair now.
-        // Same order as BearerTokenHandler after a silent refresh: cache first, then the cookie, both
-        // under the refresh lock so a refresh in this circuit cannot run between them.
-        bool persisted;
-        await TokenCache.RefreshLock.WaitAsync();
-        try
-        {
-            TokenCache.Set(tokens);
-            persisted = await SessionCookieSync.PersistAsync(tokens, CancellationToken.None);
-        }
-        finally
-        {
-            TokenCache.RefreshLock.Release();
-        }
+        // The API revoked the old refresh token, so this circuit and its cookie must switch to the new pair now.
+        var persisted = await SessionReplacement.ReplaceAsync(tokens);
 
         _currentPassword = string.Empty;
         _newPassword = string.Empty;
```

#### `src/Neba.Website.Server/Account/Session/SessionReplacement.cs` (new)

```csharp
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Account.Session;

/// <summary>
/// Switches a circuit and its browser cookie to a token pair an API call returned, after that call revoked the
/// old refresh token.
/// </summary>
internal sealed class SessionReplacement(SessionTokenCache cache, ISessionCookieSync cookieSync)
{
    /// <summary>Uses <paramref name="tokens"/> from now on. Returns false when the cookie couldn't be rewritten.</summary>
    public async Task<bool> ReplaceAsync(SessionTokens tokens)
    {
        // Same order as BearerTokenHandler after a silent refresh: cache first, then the cookie, both under the
        // refresh lock so a refresh in this circuit cannot run between them. Not cancellable: the old pair is
        // already dead.
        await cache.RefreshLock.WaitAsync(CancellationToken.None);

        try
        {
            cache.Set(tokens);
            return await cookieSync.PersistAsync(tokens, CancellationToken.None);
        }
        finally
        {
            cache.RefreshLock.Release();
        }
    }
}
```

#### `src/Neba.Website.Server/Services/ApiServicesConfiguration.cs` (change)

```diff
diff --git a/src/Neba.Website.Server/Services/ApiServicesConfiguration.cs b/src/Neba.Website.Server/Services/ApiServicesConfiguration.cs
index 6c55fa5d..1887caae 100644
--- a/src/Neba.Website.Server/Services/ApiServicesConfiguration.cs
+++ b/src/Neba.Website.Server/Services/ApiServicesConfiguration.cs
@@ -43,7 +43,7 @@ internal static class ApiServicesConfiguration
         // ApiException/ApiExceptionBase carry the live request (Authorization header) and response
         // (Set-Cookie header, body) — logging/OTel export can serialize these via reflection, so scrub
         // them before the exception propagates to ApiExecutor's logging/telemetry path. Bodies from address
-        // paths go too, so no address reaches a log or trace.
+        // and security paths go too, so no address, token or recovery code reaches a log or trace.
         MaxExceptionContentLength = 2048,
         ExceptionRedactor = exception =>
         {
@@ -53,7 +53,7 @@ internal static class ApiServicesConfiguration
             {
                 apiException.Headers.Remove("Set-Cookie");
 
-                if (CarriesAddresses(apiException.RequestMessage.RequestUri) && !IsClientProblem(apiException))
+                if (CarriesPrivateData(apiException.RequestMessage.RequestUri) && !IsClientProblem(apiException))
                 {
                     ClearBody(apiException);
                 }
@@ -61,8 +61,9 @@ internal static class ApiServicesConfiguration
         }
     };
 
-    // Responses from these paths can hold addresses. The public /bowling-centers list is not one of them.
-    private static bool CarriesAddresses(Uri? uri)
+    // Responses from these paths can hold addresses, tokens or recovery codes. The public /bowling-centers list is
+    // not one of them.
+    private static bool CarriesPrivateData(Uri? uri)
     {
         if (uri is null)
         {
@@ -71,7 +72,8 @@ internal static class ApiServicesConfiguration
 
         var path = uri.AbsolutePath;
 
-        return path.Equals("/bowlers", StringComparison.OrdinalIgnoreCase)
+        return path.StartsWith("/security/", StringComparison.OrdinalIgnoreCase)
+            || path.Equals("/bowlers", StringComparison.OrdinalIgnoreCase)
             || path.StartsWith("/bowlers/", StringComparison.OrdinalIgnoreCase)
             || path.StartsWith("/address-lookups", StringComparison.OrdinalIgnoreCase)
             || path.StartsWith("/bowling-centers/records", StringComparison.OrdinalIgnoreCase)
@@ -79,7 +81,7 @@ internal static class ApiServicesConfiguration
                 && path.EndsWith("/address", StringComparison.OrdinalIgnoreCase));
     }
 
-    // ApiExecutor reads these for the reason of a 422 or 409, and the API's messages never repeat an address.
+    // ApiExecutor reads these for the reason of a 422 or 409, and the API's messages never repeat the private value.
     private static bool IsClientProblem(ApiException exception)
         => (int)exception.StatusCode is >= 400 and < 500
             && string.Equals(
@@ -124,6 +126,7 @@ internal static class ApiServicesConfiguration
             services.AddScoped<CircuitHandler, CircuitServicesActivityHandler>();
             services.AddSingleton<SessionTokenProtector>();
             services.AddScoped<ISessionCookieSync, SessionCookieSync>();
+            services.AddScoped<SessionReplacement>();
             services.TryAddSingleton(TimeProvider.System);
             services.AddTransient<BearerTokenHandler>();
             services.AddTransient<ClientIpForwardingHandler>();
@@ -159,7 +162,17 @@ internal static class ApiServicesConfiguration
                 DisableUnsafeRetries(options);
             });
             services.RegisterApiEndpoint<ISeriesApi>();
-            services.RegisterApiEndpoint<ISecurityApi>();
+            services.RegisterApiEndpoint<ISecurityApi>(resilience: options =>
+            {
+                // Turning two-factor sign-in on or off and making new codes call Key Vault and send email before they
+                // answer. Giving up too early would lose recovery codes that are shown only once.
+                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(30);
+                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(35);
+                // Circuit breaker sampling duration must be at least double the attempt timeout.
+                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60);
+                // A resend can count a wrong code twice, spend a challenge, or lose those codes.
+                DisableUnsafeRetries(options);
+            });
             services.RegisterApiEndpoint<ICacheApi>();
 
             return services;
```

#### `src/Neba.Website.Server/Services/BearerTokenHandler.cs` (change)

```diff
diff --git a/src/Neba.Website.Server/Services/BearerTokenHandler.cs b/src/Neba.Website.Server/Services/BearerTokenHandler.cs
index f61043b0..a0a22010 100644
--- a/src/Neba.Website.Server/Services/BearerTokenHandler.cs
+++ b/src/Neba.Website.Server/Services/BearerTokenHandler.cs
@@ -48,6 +48,13 @@ internal sealed class BearerTokenHandler(
     {
         ArgumentNullException.ThrowIfNull(request);
 
+        // A sign-in call proves who someone is by itself. Sent with a signed-in person's token, its 401 (a wrong
+        // password) would refresh that session and send the call again, counting the failure twice.
+        if (IsSignIn(request))
+        {
+            return await base.SendAsync(request, cancellationToken);
+        }
+
         var session = ResolveSession();
         string? token = null;
 
@@ -102,6 +109,11 @@ internal sealed class BearerTokenHandler(
         return response;
     }
 
+    private static bool IsSignIn(HttpRequestMessage request)
+        => request.RequestUri?.AbsolutePath is { } path
+            && (path.Equals("/security/login", StringComparison.OrdinalIgnoreCase)
+                || path.Equals("/security/login/two-factor", StringComparison.OrdinalIgnoreCase));
+
     private ITokenSession? ResolveSession()
     {
         var httpContext = httpContextAccessor.HttpContext;
```

### Code: login second step

#### `src/Neba.Website.Server/Account/Login/Login.razor` (change)

```diff
diff --git a/src/Neba.Website.Server/Account/Login/Login.razor b/src/Neba.Website.Server/Account/Login/Login.razor
index 1ce11099..45603c83 100644
--- a/src/Neba.Website.Server/Account/Login/Login.razor
+++ b/src/Neba.Website.Server/Account/Login/Login.razor
@@ -4,6 +4,7 @@
 @using Microsoft.AspNetCore.Authentication.Cookies
 @using Neba.Api.Contracts.Security
 @using Neba.Api.Contracts.Security.Login
+@using Neba.Api.Contracts.Security.SignInWithTwoFactor
 @using Refit
 
 @inject ISecurityApi SecurityApi
@@ -15,52 +16,100 @@
 
 <div class="flex items-center justify-center min-h-[60vh] px-4">
     <div class="w-full max-w-sm">
-        <div class="neba-card">
-            <div class="text-center mb-6">
-                <img src="/images/neba-logo.png" alt="NEBA" class="h-12 mx-auto mb-3" style="display:block;margin:0 auto;" />
-                <h1 class="text-xl font-bold text-[var(--neba-gray-900)] font-display">User Login</h1>
-            </div>
+        @if (PasswordSet == true && !IsCodeStep)
+        {
+            <NebaAlert Severity="NotifySeverity.Success" Message="Your password has been set — you can now log in." Dismissible="false" />
+        }
 
-            @if (PasswordSet == true)
+        @if (_alert is { } alert)
+        {
+            <NebaAlert Severity="@alert.Severity" Message="@alert.Message" Dismissible="false" />
+        }
+
+        <div class="neba-card">
+            @if (IsCodeStep)
             {
-                <div class="mb-4">
-                    <NebaAlert Severity="NotifySeverity.Success" Message="Your password has been set — you can now log in." Dismissible="false" />
+                <div class="text-center mb-6">
+                    <h1 class="text-xl font-bold text-[var(--neba-text)] font-display">Enter your code</h1>
+                    <p class="text-sm text-[var(--neba-text-muted)] mt-2">
+                        @(_codeForm.IsRecoveryCode ? "Enter one of your saved codes." : "Enter the code your authenticator app shows.")
+                    </p>
                 </div>
-            }
 
-            @if (_error is not null)
+                <EditForm Model="_codeForm" FormName="TwoFactorForm" OnSubmit="HandleCodeAsync" method="post" novalidate>
+                    <input type="hidden" name="_codeForm.UserId" value="@_codeForm.UserId" />
+                    <input type="hidden" name="_codeForm.Challenge" value="@_codeForm.Challenge" />
+                    <input type="hidden" name="_codeForm.IsRecoveryCode" value="@(_codeForm.IsRecoveryCode ? "true" : "false")" />
+                    <div class="neba-space-y-4">
+                        <div>
+                            <label for="code" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">
+                                @(_codeForm.IsRecoveryCode ? "Recovery code" : "Code from your app")
+                            </label>
+                            @if (_codeForm.IsRecoveryCode)
+                            {
+                                <InputText id="code" @bind-Value="_codeForm.Code" class="neba-input neba-input-code w-full" maxlength="32"
+                                           autocomplete="off" autocapitalize="characters" spellcheck="false" autofocus="autofocus"
+                                           aria-invalid="@(_codeError is null ? null : "true")"
+                                           aria-describedby="@(_codeError is null ? null : "code-error")" />
+                            }
+                            else
+                            {
+                                <InputText id="code" @bind-Value="_codeForm.Code" class="neba-input neba-input-code w-full" maxlength="32"
+                                           inputmode="numeric" autocomplete="one-time-code" autofocus="autofocus"
+                                           aria-invalid="@(_codeError is null ? null : "true")"
+                                           aria-describedby="@(_codeError is null ? null : "code-error")" />
+                            }
+                            @if (_codeError is not null)
+                            {
+                                <p id="code-error" role="alert" class="block text-sm text-red-600 mt-1">@_codeError</p>
+                            }
+                        </div>
+                        @* Verify comes first, so Enter presses it. *@
+                        <button type="submit" class="neba-btn neba-btn-primary w-full justify-center">Verify</button>
+                        <button type="submit" name="_codeForm.SwitchTo" value="@(_codeForm.IsRecoveryCode ? AppCode : RecoveryCode)" formnovalidate
+                                class="neba-btn neba-btn-secondary w-full justify-center login-switch">
+                            @(_codeForm.IsRecoveryCode ? "Use your app instead" : "Use a recovery code instead")
+                        </button>
+                        <div class="text-center">
+                            <a href="@ReturnUrlValidator.GetCancelUrl(ReturnUrl)" class="neba-text-link login-cancel" data-enhance-nav="false">Cancel</a>
+                        </div>
+                    </div>
+                </EditForm>
+            }
+            else
             {
-                <div class="mb-4">
-                    <NebaAlert Severity="NotifySeverity.Error" Message="@_error" Dismissible="false" />
+                <div class="text-center mb-6">
+                    <img src="/images/neba-logo.png" alt="NEBA" class="h-12 mx-auto mb-3" style="display:block;margin:0 auto;" />
+                    <h1 class="text-xl font-bold text-[var(--neba-gray-900)] font-display">User Login</h1>
                 </div>
-            }
 
-            <EditForm Model="_model" FormName="LoginForm" OnValidSubmit="HandleLoginAsync" method="post" novalidate>
-                <DataAnnotationsValidator />
-                <div class="neba-space-y-4">
-                    <div>
-                        <label for="email" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Email</label>
-                        <InputText id="email" @bind-Value="_model.Email" type="email" autocomplete="email"
-                                   class="neba-input w-full" placeholder="user@bowlneba.com" aria-describedby="email-error" />
-                        <NebaValidationMessage For="@(() => _model.Email)" Id="email-error" Class="block text-sm text-red-600 mt-1" />
-                    </div>
-                    <div>
-                        <label for="password" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Password</label>
-                        <InputText id="password" @bind-Value="_model.Password" type="password" autocomplete="current-password"
-                                   class="neba-input w-full" aria-describedby="password-error" />
-                        <NebaValidationMessage For="@(() => _model.Password)" Id="password-error" Class="block text-sm text-red-600 mt-1" />
-                        <div class="flex justify-end mt-1.5">
-                            <a href="/account/forgot-password" class="text-sm text-[var(--neba-blue-700)] hover:underline" data-enhance-nav="false">Forgot password?</a>
+                <EditForm Model="_model" FormName="LoginForm" OnValidSubmit="HandleLoginAsync" method="post" novalidate>
+                    <DataAnnotationsValidator />
+                    <div class="neba-space-y-4">
+                        <div>
+                            <label for="email" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Email</label>
+                            <InputText id="email" @bind-Value="_model.Email" type="email" autocomplete="email"
+                                       class="neba-input w-full" placeholder="user@bowlneba.com" aria-describedby="email-error" />
+                            <NebaValidationMessage For="@(() => _model.Email)" Id="email-error" Class="block text-sm text-red-600 mt-1" />
                         </div>
+                        <div>
+                            <label for="password" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Password</label>
+                            <InputText id="password" @bind-Value="_model.Password" type="password" autocomplete="current-password"
+                                       class="neba-input w-full" aria-describedby="password-error" />
+                            <NebaValidationMessage For="@(() => _model.Password)" Id="password-error" Class="block text-sm text-red-600 mt-1" />
+                            <div class="flex justify-end mt-1.5">
+                                <a href="/account/forgot-password" class="text-sm text-[var(--neba-blue-700)] hover:underline" data-enhance-nav="false">Forgot password?</a>
+                            </div>
+                        </div>
+                        <button type="submit" class="neba-btn neba-btn-primary w-full justify-center" disabled="@_isSubmitting">
+                            @(_isSubmitting ? "Logging in…" : "Log in")
+                        </button>
+                        <a href="@ReturnUrlValidator.GetCancelUrl(ReturnUrl)" class="neba-btn neba-btn-secondary w-full justify-center" data-enhance-nav="false">
+                            Cancel
+                        </a>
                     </div>
-                    <button type="submit" class="neba-btn neba-btn-primary w-full justify-center" disabled="@_isSubmitting">
-                        @(_isSubmitting ? "Logging in…" : "Log in")
-                    </button>
-                    <a href="@ReturnUrlValidator.GetCancelUrl(ReturnUrl)" class="neba-btn neba-btn-secondary w-full justify-center" data-enhance-nav="false">
-                        Cancel
-                    </a>
-                </div>
-            </EditForm>
+                </EditForm>
+            }
         </div>
     </div>
 </div>
@@ -78,18 +127,38 @@
     [SupplyParameterFromQuery(Name = "passwordSet")]
     private bool? PasswordSet { get; set; }
 
-    [SupplyParameterFromForm(Name = "_model")]
+    [SupplyParameterFromForm(Name = "_model", FormName = "LoginForm")]
     private LoginFormModel? Form { get; set; }
 
+    [SupplyParameterFromForm(Name = "_codeForm", FormName = "TwoFactorForm")]
+    private TwoFactorFormModel? CodeForm { get; set; }
+
+    private const string AppCode = "app";
+    private const string RecoveryCode = "recovery";
+    private const string ExpiredMessage = "Your sign-in has expired. Enter your email and password again.";
+    private const string LockedMessage = "Your account is locked after too many failed attempts. Try again in a few minutes.";
+    private const string WrongCodeMessage = "That code is incorrect or has already been used.";
+    private const string TooManyAttemptsMessage = "Too many attempts. Wait a few minutes. You may need to enter your password again.";
+    private const string AppCodesDownMessage = "We couldn't check app codes right now. Try again, or use a recovery code.";
+    private const string RetryMessage = "Something went wrong. Please try again.";
+    private const string UnreachableMessage = "Unable to reach the server. Please try again.";
+
     private LoginFormModel _model = new();
 
-    private string? _error;
+    private TwoFactorFormModel _codeForm = new();
+
+    private (NotifySeverity Severity, string Message)? _alert;
+
+    private string? _codeError;
 
     private bool _isSubmitting;
 
+    private bool IsCodeStep => !string.IsNullOrEmpty(_codeForm.Challenge);
+
     protected override void OnParametersSet()
     {
         _model = Form ?? _model;
+        _codeForm = CodeForm ?? _codeForm;
 
 #if DEBUG
         if (Form is null && PrefillAdmin == true)
@@ -103,6 +172,7 @@
     private async Task HandleLoginAsync()
     {
         _isSubmitting = true;
+        _alert = null;
 
         IApiResponse<LoginResponse> response;
         try
@@ -116,29 +186,127 @@
         catch (Exception ex)
         {
             Logger.LogError(ex, "Login request to the security API failed.");
-            _error = "Unable to reach the server. Please try again.";
-            _isSubmitting = false;
+            Refuse(UnreachableMessage);
             return;
         }
 
         if (!response.IsSuccessStatusCode || response.Content is null)
         {
-            _error = "Invalid email or password.";
-            _isSubmitting = false;
+            Refuse("Invalid email or password.");
             return;
         }
 
         var login = response.Content;
 
-        // No tokens means a code is still needed. This page cannot take one yet, so nobody is signed in.
-        if (login is not { AccessToken: { } accessToken, RefreshToken: { } refreshToken, Email: { } email })
+        if (login.TwoFactorChallenge is { } challenge)
         {
-            _error = "This account uses two-factor sign-in, which this page does not support yet.";
+            _codeForm = new TwoFactorFormModel { UserId = login.UserId, Challenge = challenge };
             _isSubmitting = false;
             return;
         }
 
-        var principal = SecurityClaimsBuilder.BuildPrincipal(accessToken, login.UserId, email);
+        if (login is not { AccessToken: { } accessToken, RefreshToken: { } refreshToken, Email: { } email })
+        {
+            Refuse(RetryMessage);
+            return;
+        }
+
+        await SignInAsync(login.UserId, email, accessToken, refreshToken);
+    }
+
+    private async Task HandleCodeAsync()
+    {
+        _alert = null;
+        _codeError = null;
+
+        // Without a circuit, switching between app and recovery code is a post of its own. It calls nothing.
+        if (_codeForm.SwitchTo is { } switchTo)
+        {
+            _codeForm.IsRecoveryCode = switchTo == RecoveryCode;
+            _codeForm.SwitchTo = null;
+            _codeForm.Code = string.Empty;
+            return;
+        }
+
+        if (string.IsNullOrWhiteSpace(_codeForm.Code))
+        {
+            _codeError = _codeForm.IsRecoveryCode ? "Enter one of your saved codes." : "Enter the code your app shows now.";
+            return;
+        }
+
+        // Not through ApiExecutor, which signs out on a 401: here a 401 means the first step must be done again.
+        IApiResponse<SignInWithTwoFactorResponse> response;
+        try
+        {
+            response = await SecurityApi.SignInWithTwoFactorAsync(new SignInWithTwoFactorRequest
+            {
+                UserId = _codeForm.UserId ?? string.Empty,
+                Challenge = _codeForm.Challenge ?? string.Empty,
+                Code = _codeForm.Code,
+                IsRecoveryCode = _codeForm.IsRecoveryCode,
+            });
+        }
+        catch (Exception ex)
+        {
+            Logger.LogError(ex, "Two-factor sign-in request to the security API failed.");
+            RetryCode(UnreachableMessage);
+            return;
+        }
+
+        if (response.IsSuccessStatusCode && response.Content is { } session)
+        {
+            await SignInAsync(session.UserId, session.Email, session.AccessToken, session.RefreshToken);
+            return;
+        }
+
+        switch ((int?)response.StatusCode)
+        {
+            case StatusCodes.Status400BadRequest:
+                _codeError = "Check the code and try again.";
+                _codeForm.Code = string.Empty;
+                break;
+            case StatusCodes.Status401Unauthorized:
+                StartAgain(NotifySeverity.Warning, ExpiredMessage);
+                break;
+            case StatusCodes.Status409Conflict:
+                StartAgain(NotifySeverity.Error, LockedMessage);
+                break;
+            case StatusCodes.Status422UnprocessableEntity:
+                RetryCode(WrongCodeMessage);
+                break;
+            case StatusCodes.Status429TooManyRequests:
+                RetryCode(TooManyAttemptsMessage, NotifySeverity.Warning);
+                break;
+            case StatusCodes.Status500InternalServerError when !_codeForm.IsRecoveryCode:
+                RetryCode(AppCodesDownMessage);
+                break;
+            default:
+                RetryCode(RetryMessage);
+                break;
+        }
+    }
+
+    private void Refuse(string message)
+    {
+        _alert = (NotifySeverity.Error, message);
+        _isSubmitting = false;
+    }
+
+    private void RetryCode(string message, NotifySeverity severity = NotifySeverity.Error)
+    {
+        _alert = (severity, message);
+        _codeForm.Code = string.Empty;
+    }
+
+    private void StartAgain(NotifySeverity severity, string message)
+    {
+        _alert = (severity, message);
+        _codeForm = new TwoFactorFormModel();
+    }
+
+    private async Task SignInAsync(string userId, string email, string accessToken, string refreshToken)
+    {
+        var principal = SecurityClaimsBuilder.BuildPrincipal(accessToken, userId, email);
         var properties = SecurityClaimsBuilder.BuildAuthenticationProperties(accessToken, refreshToken);
 
         await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
```

#### `src/Neba.Website.Server/Account/Login/TwoFactorFormModel.cs` (new)

```csharp
namespace Neba.Website.Server.Account.Login;

// The second step of signing in. Properties use `set` because the model is bound via [SupplyParameterFromForm].
// A class and not a record: a record's ToString would print the challenge and the code.
internal sealed class TwoFactorFormModel
{
    public string? UserId { get; set; }

    // Hidden fields carry this and UserId between the steps. It is already an encrypted, five-minute token bound to
    // the user, and the API checks both.
    public string? Challenge { get; set; }

    public string? Code { get; set; }

    public bool IsRecoveryCode { get; set; }

    // Set only when the button that switches between app and recovery code posted the form.
    public string? SwitchTo { get; set; }
}
```

### Code: two-factor page, account menu, package and theme

#### `Directory.Packages.props` (change)

```diff
diff --git a/Directory.Packages.props b/Directory.Packages.props
index d5aed6ea..15e676c1 100644
--- a/Directory.Packages.props
+++ b/Directory.Packages.props
@@ -98,6 +98,7 @@
     <PackageVersion Include="Microsoft.Testing.Extensions.TrxReport" Version="2.5.3" />
     <PackageVersion Include="Microsoft.VisualStudio.Threading.Analyzers" Version="18.12.1" />
     <PackageVersion Include="Moq" Version="4.21.0" />
+    <PackageVersion Include="Net.Codecrete.QrCodeGenerator" Version="3.2.1" />
     <PackageVersion Include="Newtonsoft.Json" Version="13.0.4" />
     <PackageVersion Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.21.0" />
     <PackageVersion Include="OpenTelemetry.Extensions.Hosting" Version="1.21.0" />
```

#### `src/Neba.Website.Server/Account/TwoFactor/RecoveryCodesPanel.razor` (new)

```razor
@implements IAsyncDisposable
@inject IJSRuntime JsRuntime
@inject ILogger<RecoveryCodesPanel> Logger

<div class="neba-space-y-4">
    <div class="recovery-slip" @ref="_slip">
        <h1 @ref="_heading" tabindex="-1" class="text-xl font-bold font-display">Save your recovery codes</h1>
        <p class="text-sm text-[var(--neba-text-muted)] mt-2">Each code signs you in once if you lose your phone. We can't show them again.</p>
        <ol class="recovery-codes" aria-label="Recovery codes">
            @foreach (var recoveryCode in Codes)
            {
                <li data-code>@recoveryCode</li>
            }
        </ol>
        <div class="recovery-actions">
            <button type="button" class="neba-btn neba-btn-secondary recovery-copy" data-copy="Codes copied.">Copy codes</button>
            <button type="button" class="neba-btn neba-btn-secondary recovery-download" data-download="bowlneba-recovery-codes.txt">Download</button>
            <span class="text-sm text-[var(--neba-text-muted)]" role="status" data-status></span>
        </div>
    </div>

    <div class="neba-card neba-space-y-4">
        <label class="flex items-start gap-2 text-sm">
            <input type="checkbox" class="recovery-saved mt-1" checked="@Saved" @onchange="@(e => SavedChanged.InvokeAsync(e.Value is true))" />
            <span>I have saved these codes</span>
        </label>
        @ChildContent
    </div>
</div>

@code {
    private const string ModulePath = "./Account/TwoFactor/RecoveryCodesPanel.razor.js";

    private ElementReference _slip;
    private ElementReference _heading;
    private IJSObjectReference? _module;
    private IJSObjectReference? _wiring;

    [Parameter, EditorRequired]
    public IReadOnlyCollection<string> Codes { get; set; } = [];

    /// <summary>Whether the person says they have kept the codes.</summary>
    [Parameter, EditorRequired]
    public bool Saved { get; set; }

    [Parameter]
    public EventCallback<bool> SavedChanged { get; set; }

    /// <summary>What comes after the checkbox: the next step.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        await _heading.FocusAsync();

        try
        {
            // The listener lives in the browser: a clipboard call made after a round trip can lose the click's right to it.
            _module = await JsRuntime.InvokeAsync<IJSObjectReference>("import", ModulePath);
            _wiring = await _module.InvokeAsync<IJSObjectReference>("initialize", _slip);
        }
        catch (JSDisconnectedException ex)
        {
            Logger.LogDebug(ex, "Recovery code buttons not wired: the circuit disconnected.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_wiring is not null)
            {
                await _wiring.InvokeVoidAsync("dispose");
                await _wiring.DisposeAsync();
            }

            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException ex)
        {
            Logger.LogDebug(ex, "Recovery code module disposal skipped: the circuit disconnected.");
        }
    }
}
```

#### `src/Neba.Website.Server/Account/TwoFactor/RecoveryCodesPanel.razor.css` (new)

```css
/* The codes as a slip to tear off and keep. */
.recovery-slip {
    padding: 1.25rem 1.5rem;
    background: var(--neba-bg-panel);
    border: 1px solid var(--neba-border);
    border-top: 2px dashed var(--neba-blue-600);
    border-radius: 0 0 var(--neba-radius-lg) var(--neba-radius-lg);
}

.recovery-codes {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(8.5rem, 1fr));
    gap: 0.35rem 1rem;
    margin: 1rem 0;
    padding: 0;
    list-style: none;
}

.recovery-codes li {
    padding: 0.3rem 0;
    border-bottom: 1px solid var(--neba-border);
    font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
    font-size: 1.05rem;
    text-align: center;
}

.recovery-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0.6rem;
    align-items: center;
}
```

#### `src/Neba.Website.Server/Account/TwoFactor/RecoveryCodesPanel.razor.js` (new)

```javascript
// Copy and download for secrets shown on the two-factor page: recovery codes, and the setup key. The listener runs in
// the browser so the click itself makes the clipboard call. Nothing here logs or keeps what it reads.

// A browser can read the file after click() returns, so the address is released a little later.
export const REVOKE_DELAY_MILLISECONDS = 1000;

const COPY_FAILED = "Couldn't copy. Select the text instead.";

function readSecrets(root) {
    return [...root.querySelectorAll('[data-code]')]
        .map((element) => element.dataset.code || element.textContent.trim())
        .join('\n');
}

function say(root, message) {
    const status = root.querySelector('[data-status]');

    if (status) {
        status.textContent = message;
    }
}

async function copy(root, message) {
    try {
        await navigator.clipboard.writeText(readSecrets(root));
        say(root, message);
    } catch {
        say(root, COPY_FAILED);
    }
}

function download(root, fileName) {
    const url = URL.createObjectURL(new Blob([readSecrets(root) + '\n'], { type: 'text/plain' }));
    const link = document.createElement('a');

    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();

    setTimeout(() => URL.revokeObjectURL(url), REVOKE_DELAY_MILLISECONDS);
    say(root, 'Download started.');
}

/**
 * Wires the [data-copy] and [data-download] buttons inside root. What they take is every [data-code] element inside
 * it: the attribute's value, or the element's text when the attribute is empty. [data-status] reports the result.
 */
export function initialize(root) {
    const onClick = (event) => {
        const button = event.target.closest('[data-copy],[data-download]');

        if (!button) {
            return;
        }

        if (button.hasAttribute('data-copy')) {
            copy(root, button.getAttribute('data-copy'));
        } else {
            download(root, button.getAttribute('data-download'));
        }
    };

    root?.addEventListener('click', onClick);

    return {
        dispose() {
            root?.removeEventListener('click', onClick);
        },
    };
}
```

#### `src/Neba.Website.Server/Account/TwoFactor/TwoFactorProofForm.razor` (new)

```razor
<div class="neba-card">
    <form class="neba-space-y-4" @onsubmit="OnSubmit" novalidate>
        <div class="text-center">
            <h1 @ref="_heading" tabindex="-1" class="text-xl font-bold font-display">@Title</h1>
            <p class="text-sm text-[var(--neba-text-muted)] mt-2">@Subtitle</p>
        </div>
        <div>
            <label for="two-factor-password" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Password</label>
            <input id="two-factor-password" type="password" class="neba-input w-full" autocomplete="current-password"
                   value="@Password" @oninput="@(e => PasswordChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty))"
                   aria-invalid="@(PasswordError is null ? null : "true")"
                   aria-describedby="@(PasswordError is null ? null : "two-factor-password-error")" />
            @if (PasswordError is not null)
            {
                <p id="two-factor-password-error" role="alert" class="block text-sm text-red-600 mt-1">@PasswordError</p>
            }
        </div>
        <div>
            <label for="two-factor-code" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">@(IsRecoveryCode ? "Recovery code" : "Code from your app")</label>
            @if (IsRecoveryCode)
            {
                <input @key="@("recovery")" id="two-factor-code" class="neba-input neba-input-code w-full" autocomplete="off" autocapitalize="characters" spellcheck="false" maxlength="32"
                       value="@Code" @oninput="@(e => CodeChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty))"
                       aria-invalid="@(CodeError is null ? null : "true")"
                       aria-describedby="@(CodeError is null ? null : "two-factor-code-error")" />
            }
            else
            {
                <input @key="@("app")" id="two-factor-code" class="neba-input neba-input-code w-full" inputmode="numeric" autocomplete="one-time-code" maxlength="32"
                       value="@Code" @oninput="@(e => CodeChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty))"
                       aria-invalid="@(CodeError is null ? null : "true")"
                       aria-describedby="@(CodeError is null ? null : "two-factor-code-error")" />
            }
            @if (CodeError is not null)
            {
                <p id="two-factor-code-error" role="alert" class="block text-sm text-red-600 mt-1">@CodeError</p>
            }
            <button type="button" class="neba-text-link mt-2 two-factor-switch" @onclick="SwitchAsync">
                @(IsRecoveryCode ? "Use your app instead" : "Use a recovery code instead")
            </button>
        </div>
        <button type="submit" class="neba-btn @SubmitClass w-full justify-center two-factor-submit" disabled="@IsBusy">@SubmitLabel</button>
        <button type="button" class="neba-btn neba-btn-secondary w-full justify-center two-factor-cancel" disabled="@IsBusy" @onclick="OnCancel">Cancel</button>
    </form>
</div>

@code {
    private ElementReference _heading;

    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string Subtitle { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string SubmitLabel { get; set; } = string.Empty;

    [Parameter]
    public string SubmitClass { get; set; } = "neba-btn-primary";

    [Parameter, EditorRequired]
    public string Password { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> PasswordChanged { get; set; }

    [Parameter, EditorRequired]
    public string Code { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> CodeChanged { get; set; }

    [Parameter, EditorRequired]
    public bool IsRecoveryCode { get; set; }

    [Parameter]
    public EventCallback<bool> IsRecoveryCodeChanged { get; set; }

    [Parameter]
    public string? PasswordError { get; set; }

    [Parameter]
    public string? CodeError { get; set; }

    [Parameter]
    public bool IsBusy { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnSubmit { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnCancel { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await _heading.FocusAsync();
        }
    }

    // What was typed for one kind of code is never right for the other.
    private async Task SwitchAsync()
    {
        await CodeChanged.InvokeAsync(string.Empty);
        await IsRecoveryCodeChanged.InvokeAsync(!IsRecoveryCode);
    }
}
```

#### `src/Neba.Website.Server/Account/TwoFactor/TwoFactorSettings.razor` (new)

```razor
@page "/account/two-factor"

@using System.Net
@using System.Security.Claims
@using ErrorOr
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.Security
@using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup
@using Neba.Api.Contracts.Security.GetTwoFactorStatus
@using Neba.Api.Contracts.Security.ReplaceRecoveryCodes
@using Neba.Api.Contracts.Security.StartTwoFactorSetup
@using Neba.Api.Contracts.Security.TurnOffTwoFactor
@using Neba.Website.Server.Account.Session
@using Neba.Website.Server.Services
@attribute [Authorize]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

@inject ApiExecutor ApiExecutor
@inject ISecurityApi SecurityApi
@inject SessionReplacement SessionReplacement

<PageTitle>Two-Factor Sign-In - BowlNEBA</PageTitle>

<DirtyFormGuard IsDirty="@IsDirty" Message="@GuardMessage" />

<div class="two-factor-page @(IsWide ? "two-factor-page-wide" : null)">

    @if (_alert is { } alert)
    {
        <NebaAlert Severity="@alert.Severity" Message="@alert.Message" Dismissible="false" />
    }

    @if (_showLogInAgain && !ShowsCodes)
    {
        <p class="text-center mb-4"><a href="/account/logout" class="neba-text-link two-factor-log-in-again" data-enhance-nav="false">Log in again</a></p>
    }

    <DelayedSkeleton IsLoading="@(_step == Step.Loading)" Label="Loading two-factor sign-in">
        <Skeleton>
            <div class="neba-space-y-4">
                <NebaSkeletonLoader Type="SkeletonType.Custom" Width="60%" Height="2rem" />
                <NebaSkeletonLoader Type="SkeletonType.Text" Rows="4" />
            </div>
        </Skeleton>
        <ChildContent>
            @switch (_step)
            {
                case Step.LoadFailed:
                    <div class="neba-space-y-4">
                        <NebaAlert Severity="NotifySeverity.Error" Title="Unable to Load Two-Factor Sign-In" Message="@_loadError" Dismissible="false" />
                        <button type="button" class="neba-btn neba-btn-secondary two-factor-retry" @onclick="LoadAsync">Try again</button>
                    </div>
                    break;

                case Step.Off:
                    <div class="neba-card neba-space-y-4">
                        <div class="text-center">
                            <h1 @ref="_heading" tabindex="-1" class="text-xl font-bold font-display">Two-factor sign-in</h1>
                            <p class="text-sm text-[var(--neba-text-muted)] mt-2">Off for @_email</p>
                        </div>
                        <p>Add a code from an authenticator app to your password. If someone learns your password, they still can't sign in.</p>
                        <p class="text-sm text-[var(--neba-text-muted)]">Some staff actions, such as filing 1099s, need it.</p>
                        <button type="button" class="neba-btn neba-btn-primary w-full justify-center two-factor-turn-on" @onclick="@(() => MoveTo(Step.Password))">Turn on</button>
                    </div>
                    break;

                case Step.Password:
                case Step.Setup:
                    <TwoFactorSetup Setup="@_setup"
                                    @bind-Password="_password"
                                    @bind-Code="_code"
                                    PasswordError="@_passwordError"
                                    CodeError="@_codeError"
                                    IsBusy="@_isBusy"
                                    OnContinue="StartSetupAsync"
                                    OnConfirm="ConfirmSetupAsync"
                                    OnCancel="@(() => MoveTo(Step.Off))" />
                    break;

                case Step.CodesAfterTurnOn:
                    <RecoveryCodesPanel Codes="@_recoveryCodes" @bind-Saved="_codesSaved">
                        <p class="text-sm text-[var(--neba-text-muted)]">To use protected actions now, sign in again. The code you just used is spent, so wait for your app to show the next one.</p>
                        @if (_codesSaved)
                        {
                            @if (_showLogInAgain)
                            {
                                <p><a href="/account/logout" class="neba-text-link two-factor-log-in-again" data-enhance-nav="false">Log in again</a></p>
                            }

                            <a href="@SignInAgainHref" class="neba-btn neba-btn-primary w-full justify-center two-factor-sign-in-again" data-enhance-nav="false">Sign in again</a>
                        }
                        else
                        {
                            <button type="button" class="neba-btn neba-btn-primary w-full justify-center two-factor-sign-in-again" disabled>Sign in again</button>
                        }
                    </RecoveryCodesPanel>
                    break;

                case Step.CodesAfterReplace:
                    <RecoveryCodesPanel Codes="@_recoveryCodes" @bind-Saved="_codesSaved">
                        @if (_codesSaved && _showLogInAgain)
                        {
                            <p><a href="/account/logout" class="neba-text-link two-factor-log-in-again" data-enhance-nav="false">Log in again</a></p>
                        }
                        <button type="button" class="neba-btn neba-btn-primary w-full justify-center two-factor-done" disabled="@(!_codesSaved)" @onclick="LoadAsync">Done</button>
                    </RecoveryCodesPanel>
                    break;

                case Step.On:
                    <div class="neba-space-y-4">
                        <div>
                            <h1 @ref="_heading" tabindex="-1" class="text-xl font-bold font-display">Two-factor sign-in</h1>
                            <p class="text-sm text-[var(--neba-text-muted)] mt-2">On for @_email</p>
                        </div>

                        @if (_signedInWithCode)
                        {
                            <div class="neba-card two-factor-item two-factor-item-session">
                                <div>
                                    <h2 class="two-factor-item-title">This session signed in with a code</h2>
                                    <p class="two-factor-item-note">Protected actions are available.</p>
                                </div>
                            </div>
                        }
                        else
                        {
                            <div class="neba-card two-factor-item two-factor-item-hot two-factor-item-session">
                                <div>
                                    <h2 class="two-factor-item-title">Sign in again to finish</h2>
                                    <p class="two-factor-item-note">This session used only a password, so protected actions are unavailable.</p>
                                </div>
                                <a href="@SignInAgainHref" class="neba-btn neba-btn-primary two-factor-sign-in-again" data-enhance-nav="false">Sign in again</a>
                            </div>
                        }

                        @if (_codesRemaining > 0)
                        {
                            <div class="neba-card two-factor-item two-factor-item-codes">
                                <div>
                                    <h2 class="two-factor-item-title">Recovery codes</h2>
                                    <div class="two-factor-pips" role="img" aria-label="@CodesLeftText">
                                        @for (var i = 0; i < Math.Max(RecoveryCodeCount, _codesRemaining); i++)
                                        {
                                            <i class="@(i < _codesRemaining ? "two-factor-pip" : "two-factor-pip two-factor-pip-used")"></i>
                                        }
                                    </div>
                                    <p class="two-factor-item-note">@CodesLeftText</p>
                                </div>
                                <button type="button" class="neba-btn neba-btn-secondary two-factor-new-codes" @onclick="@(() => MoveTo(Step.NewCodes))">New codes</button>
                            </div>
                        }
                        else
                        {
                            <div class="neba-card two-factor-item two-factor-item-hot two-factor-item-codes">
                                <div>
                                    <h2 class="two-factor-item-title">No recovery codes left</h2>
                                    <p class="two-factor-item-note">Make new ones now. Without them, losing your phone means asking staff for a reset.</p>
                                </div>
                                <button type="button" class="neba-btn neba-btn-primary two-factor-new-codes" @onclick="@(() => MoveTo(Step.NewCodes))">New codes</button>
                            </div>
                        }

                        <div class="neba-card two-factor-item">
                            <div>
                                <h2 class="two-factor-item-title">Turn off two-factor sign-in</h2>
                                <p class="two-factor-item-note">Needs your password and a code.</p>
                            </div>
                            <button type="button" class="neba-btn neba-btn-danger two-factor-turn-off" @onclick="@(() => MoveTo(Step.TurnOff))">Turn off</button>
                        </div>
                    </div>
                    break;

                case Step.NewCodes:
                    <TwoFactorProofForm @key="Step.NewCodes"
                                        Title="Make new recovery codes"
                                        Subtitle="Your old codes stop working."
                                        SubmitLabel="Make new codes"
                                        @bind-Password="_password"
                                        @bind-Code="_code"
                                        @bind-IsRecoveryCode="_isRecoveryCode"
                                        PasswordError="@_passwordError"
                                        CodeError="@_codeError"
                                        IsBusy="@_isBusy"
                                        OnSubmit="ReplaceCodesAsync"
                                        OnCancel="@(() => MoveTo(Step.On))" />
                    break;

                case Step.TurnOff:
                    <TwoFactorProofForm @key="Step.TurnOff"
                                        Title="Turn off two-factor sign-in"
                                        Subtitle="Your password alone will sign you in."
                                        SubmitLabel="Turn off two-factor sign-in"
                                        SubmitClass="neba-btn-danger"
                                        @bind-Password="_password"
                                        @bind-Code="_code"
                                        @bind-IsRecoveryCode="_isRecoveryCode"
                                        PasswordError="@_passwordError"
                                        CodeError="@_codeError"
                                        IsBusy="@_isBusy"
                                        OnSubmit="TurnOffAsync"
                                        OnCancel="@(() => MoveTo(Step.On))" />
                    break;
            }
        </ChildContent>
    </DelayedSkeleton>
</div>

@code {
    private enum Step { Loading, LoadFailed, Off, Password, Setup, CodesAfterTurnOn, On, NewCodes, CodesAfterReplace, TurnOff }

    private const int RecoveryCodeCount = 10;
    private const string SignInAgainHref = "/account/login?ReturnUrl=%2Faccount%2Ftwo-factor";
    private const string GenericMessage = "Something went wrong. Please try again.";
    private const string TurnedOnMessage = "Two-factor sign-in is on. Your other sessions have been signed out.";
    private const string TurnedOffMessage = "Two-factor sign-in is off. Your other sessions have been signed out.";
    private const string CodesLostAfterTurnOnMessage = "Two-factor is on but your codes were not received. Sign in again, then make new recovery codes.";
    private const string NewCodesUnknownMessage = "Your new codes may not have been received. Make new recovery codes again.";
    private const string TurnOffUnknownMessage = "Two-factor sign-in is off, but your session may not have been updated.";
    private const string SessionNotSavedMessage = "We couldn't refresh your session. You'll be asked to log in again.";

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    private Step _step = Step.Loading;
    private ElementReference _heading;
    private bool _focusHeading;
    private string? _email;
    private bool _signedInWithCode;
    private int _codesRemaining;
    private string? _loadError;
    private (NotifySeverity Severity, string Message)? _alert;
    private bool _showLogInAgain;
    private bool _isBusy;

    // Secrets. Held only while their step is on screen: see Reset.
    private string _password = string.Empty;
    private string _code = string.Empty;
    private bool _isRecoveryCode;
    private string? _passwordError;
    private string? _codeError;
    private StartTwoFactorSetupResponse? _setup;
    private IReadOnlyCollection<string> _recoveryCodes = [];
    private bool _codesSaved;

    private bool ShowsCodes => _step is Step.CodesAfterTurnOn or Step.CodesAfterReplace;

    private bool IsWide => ShowsCodes || _step == Step.On;

    private bool IsDirty => _step switch
    {
        Step.Password => _password.Length > 0,
        Step.Setup => true,
        Step.CodesAfterTurnOn or Step.CodesAfterReplace => !_codesSaved,
        Step.NewCodes or Step.TurnOff => _password.Length > 0 || _code.Length > 0,
        _ => false
    };

    private string GuardMessage => ShowsCodes
        ? "Leave without saving your codes? They won't be shown again."
        : "You have unsaved changes. If you leave this page now, they will be lost.";

    private string CodesLeftText => _codesRemaining + " of " + Math.Max(RecoveryCodeCount, _codesRemaining) + " left";

    protected override async Task OnInitializedAsync()
    {
        var user = (await AuthenticationState).User;
        _email = user.FindFirstValue(ClaimTypes.Email);
        _signedInWithCode = user.SignedInWithTwoFactor;

        await LoadAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Only the headings drawn here. The child components focus their own.
        if (_focusHeading && _step is Step.Off or Step.On)
        {
            _focusHeading = false;
            await _heading.FocusAsync();
        }
    }

    private async Task LoadAsync()
    {
        // The first load leaves focus where the router put it. A reload after Done moves it to the new heading.
        var isReload = _step != Step.Loading && _step != Step.LoadFailed;
        Reset(Step.Loading);

        var (result, _) = await ReadStatusAsync();

        if (result.IsError)
        {
            _loadError = result.FirstError.Type is ErrorType.Validation or ErrorType.Conflict
                ? result.FirstError.Description
                : GenericMessage;
            _step = Step.LoadFailed;
            return;
        }

        Show(result.Value);
        _focusHeading = isReload;
    }

    // Leaves the current step, dropping every secret it held and what was said about it.
    private void Reset(Step step)
    {
        _password = string.Empty;
        _code = string.Empty;
        _isRecoveryCode = false;
        _passwordError = null;
        _codeError = null;
        _setup = null;
        _recoveryCodes = [];
        _codesSaved = false;
        _alert = null;
        _step = step;
    }

    private void MoveTo(Step step)
    {
        Reset(step);
        _focusHeading = true;
    }

    private void Show(GetTwoFactorStatusResponse status)
    {
        _codesRemaining = status.RecoveryCodesRemaining;
        // A reload after Done keeps the warning that the cookie was not written.
        var warn = _showLogInAgain;
        Reset(status.IsEnabled ? Step.On : Step.Off);

        if (warn)
        {
            _alert = (NotifySeverity.Warning, SessionNotSavedMessage);
        }
    }

    private async Task StartSetupAsync()
    {
        _passwordError = null;
        _alert = null;

        if (_password.Length == 0)
        {
            _passwordError = "Enter your password.";
            return;
        }

        var request = new StartTwoFactorSetupRequest { Password = _password };
        var (result, status) = await CallAsync<StartTwoFactorSetupResponse>(
            "StartTwoFactorSetup", ct => SecurityApi.StartTwoFactorSetupAsync(request, ct));

        if (!result.IsError)
        {
            Reset(Step.Setup);
            _setup = result.Value;
            return;
        }

        if (result.FirstError.Type == ErrorType.Conflict || IsOutcomeUnknown(result.FirstError, status))
        {
            await ReconcileAsync(expectedEnabled: false, StateMessage(result.FirstError));
            return;
        }

        ShowRefusal(result.FirstError);
    }

    private async Task ConfirmSetupAsync()
    {
        _codeError = null;
        _alert = null;

        if (string.IsNullOrWhiteSpace(_code))
        {
            _codeError = "Enter the code your app shows now.";
            return;
        }

        var request = new ConfirmTwoFactorSetupRequest { Code = _code };
        var (result, status) = await CallAsync<ConfirmTwoFactorSetupResponse>(
            "ConfirmTwoFactorSetup", ct => SecurityApi.ConfirmTwoFactorSetupAsync(request, ct));

        if (!result.IsError)
        {
            var response = result.Value;
            await UseNewTokensAsync(response.UserId, response.Email, response.AccessToken, response.RefreshToken);
            ShowNewCodes(Step.CodesAfterTurnOn, response.RecoveryCodes);
            _alert = (NotifySeverity.Success, TurnedOnMessage);
            return;
        }

        if (result.FirstError.Type == ErrorType.Conflict)
        {
            // Still off: the pending key is gone or the account is locked. Either way, start from the password.
            if (await ReconcileAsync(expectedEnabled: false, result.FirstError.Description))
            {
                MoveTo(Step.Password);
                _alert = (NotifySeverity.Error, result.FirstError.Description);
            }

            return;
        }

        if (IsOutcomeUnknown(result.FirstError, status))
        {
            await ReconcileAsync(expectedEnabled: false, GenericMessage, CodesLostAfterTurnOnMessage);
            return;
        }

        ShowRefusal(result.FirstError);
    }

    private async Task ReplaceCodesAsync()
    {
        if (!HasProof())
        {
            return;
        }

        var request = new ReplaceRecoveryCodesRequest { Password = _password, Code = _code, IsRecoveryCode = _isRecoveryCode };
        var (result, status) = await CallAsync<ReplaceRecoveryCodesResponse>(
            "ReplaceRecoveryCodes", ct => SecurityApi.ReplaceRecoveryCodesAsync(request, ct));

        if (!result.IsError)
        {
            var response = result.Value;
            await UseNewTokensAsync(response.UserId, response.Email, response.AccessToken, response.RefreshToken);
            ShowNewCodes(Step.CodesAfterReplace, response.RecoveryCodes);
            return;
        }

        if (result.FirstError.Type == ErrorType.Conflict)
        {
            await ReconcileAsync(expectedEnabled: true, result.FirstError.Description);
            return;
        }

        if (IsOutcomeUnknown(result.FirstError, status))
        {
            var (latest, _) = await ReadStatusAsync();

            if (!latest.IsError)
            {
                Show(latest.Value);
                _focusHeading = true;
            }

            _alert = (NotifySeverity.Warning, NewCodesUnknownMessage);
            return;
        }

        ShowRefusal(result.FirstError);
    }

    private async Task TurnOffAsync()
    {
        if (!HasProof())
        {
            return;
        }

        var request = new TurnOffTwoFactorRequest { Password = _password, Code = _code, IsRecoveryCode = _isRecoveryCode };
        TurnOffTwoFactorResponse? session = null;
        HttpStatusCode? status = null;

        _isBusy = true;
        // The overload without a body: a 204 (already off) has none, which the other one treats as a failure.
        var result = await ApiExecutor.ExecuteAsync("Security", "TurnOffTwoFactor", async ct =>
        {
            var response = await SecurityApi.TurnOffTwoFactorAsync(request, ct);
            session = response.Content;
            status = response.StatusCode;
            return (Refit.IApiResponse)response;
        });
        _isBusy = false;

        if (!result.IsError && session is not null)
        {
            await UseNewTokensAsync(session.UserId, session.Email, session.AccessToken, session.RefreshToken);
            MoveTo(Step.Off);
            _alert = _showLogInAgain
                ? (NotifySeverity.Warning, "Two-factor sign-in is off. " + SessionNotSavedMessage)
                : (NotifySeverity.Success, TurnedOffMessage);
            return;
        }

        if (!result.IsError && status == HttpStatusCode.NoContent)
        {
            // Already off, and nothing changed, so the tokens in use are still good.
            await LoadAsync();
            return;
        }

        // A success without a readable body leaves the outcome unknown.
        if (result.IsError && result.FirstError.Type == ErrorType.Conflict)
        {
            await ReconcileAsync(expectedEnabled: true, result.FirstError.Description);
            return;
        }

        if (!result.IsError || IsOutcomeUnknown(result.FirstError, status))
        {
            if (!await ReconcileAsync(expectedEnabled: true, GenericMessage, TurnOffUnknownMessage))
            {
                _showLogInAgain = true;
            }

            return;
        }

        ShowRefusal(result.FirstError);
    }

    private bool HasProof()
    {
        _alert = null;
        _passwordError = _password.Length == 0 ? "Enter your password." : null;
        var codePrompt = _isRecoveryCode ? "Enter one of your saved codes." : "Enter the code your app shows now.";
        _codeError = string.IsNullOrWhiteSpace(_code) ? codePrompt : null;

        return _passwordError is null && _codeError is null;
    }

    private async Task<(ErrorOr<T> Result, HttpStatusCode? Status)> CallAsync<T>(
        string operation, Func<CancellationToken, Task<Refit.IApiResponse<T>>> call)
    {
        HttpStatusCode? status = null;

        _isBusy = true;
        var result = await ApiExecutor.ExecuteAsync("Security", operation, async ct =>
        {
            var response = await call(ct);
            status = response.StatusCode;
            return response;
        });
        _isBusy = false;

        return (result, status);
    }

    private Task<(ErrorOr<GetTwoFactorStatusResponse> Result, HttpStatusCode? Status)> ReadStatusAsync()
        => CallAsync<GetTwoFactorStatusResponse>("GetTwoFactorStatus", ct => SecurityApi.GetTwoFactorStatusAsync(ct));

    // No answer, a server error or an unreadable success: the change may or may not have happened. A 401 has
    // already started signing the person out.
    private static bool IsOutcomeUnknown(Error error, HttpStatusCode? status)
        => error.Type == ErrorType.Failure
            && (status is null || (int)status >= 500 || (int)status is >= 200 and < 300 || (int)status == 0);

    private static string StateMessage(Error error)
        => error.Type == ErrorType.Conflict ? error.Description : GenericMessage;

    /// <summary>
    /// Reads the status after a refusal over the account's state, or an unknown outcome. Moves to the matching view when
    /// it is not what the step expected. Returns true when the state is unchanged and the step stays.
    /// </summary>
    private async Task<bool> ReconcileAsync(bool expectedEnabled, string unchangedMessage, string? changedMessage = null)
    {
        var (status, _) = await ReadStatusAsync();

        if (!status.IsError && status.Value.IsEnabled != expectedEnabled)
        {
            Show(status.Value);
            _focusHeading = true;
            _alert = (NotifySeverity.Warning, changedMessage ?? unchangedMessage);
            return false;
        }

        _code = string.Empty;
        _alert = (NotifySeverity.Error, unchangedMessage);
        return true;
    }

    // A 400 or 422 names the field that was wrong. Anything else is said above the form.
    private void ShowRefusal(Error error)
    {
        if (error.Type == ErrorType.Unauthorized)
        {
            return;
        }

        _code = string.Empty;

        if (error.Type != ErrorType.Validation)
        {
            _alert = (NotifySeverity.Error, GenericMessage);
            return;
        }

        var fields = error.GetFieldErrors();
        _passwordError = fields.FirstOrDefault(field => string.Equals(field.Name, "password", StringComparison.OrdinalIgnoreCase))?.Reason;
        _codeError = fields.FirstOrDefault(field => string.Equals(field.Name, "code", StringComparison.OrdinalIgnoreCase))?.Reason;

        if (_passwordError is null && _codeError is null)
        {
            _alert = (NotifySeverity.Error, error.Description);
        }
    }

    private async Task UseNewTokensAsync(string userId, string email, string accessToken, string refreshToken)
        => _showLogInAgain = !await SessionReplacement.ReplaceAsync(new SessionTokens(userId, email, accessToken, refreshToken));

    private void ShowNewCodes(Step step, IReadOnlyCollection<string> codes)
    {
        Reset(step);
        _recoveryCodes = codes;
    }
}
```

#### `src/Neba.Website.Server/Account/TwoFactor/TwoFactorSettings.razor.css` (new)

```css
.two-factor-page {
    max-width: 24rem;
    margin: 2.5rem auto 4rem;
    padding: 0 1rem;
    box-sizing: content-box;
}

.two-factor-page-wide {
    max-width: 34rem;
}

/* One row per setting: what it is on the left, what to do about it on the right. */
.two-factor-item {
    display: flex;
    flex-wrap: wrap;
    gap: 1rem;
    align-items: center;
    justify-content: space-between;
}

.two-factor-item > div {
    flex: 1 1 16rem;
}

.two-factor-item-hot {
    border-left: 4px solid var(--neba-warning);
}

.two-factor-item-title {
    margin: 0;
    font-family: var(--neba-font-display);
    font-size: 1.05rem;
    font-weight: 700;
}

.two-factor-item-note {
    margin: 0.25rem 0 0;
    font-size: 0.9rem;
    color: var(--neba-text-muted);
}

/* A dot per recovery code: filled while it can still be used. */
.two-factor-pips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.3rem;
    margin-top: 0.5rem;
}

.two-factor-pip {
    width: 0.9rem;
    height: 0.9rem;
    border-radius: 50%;
    background: var(--neba-blue-600);
}

.two-factor-pip-used {
    background: transparent;
    border: 1px solid var(--neba-border);
}

@media (max-width: 30rem) {
    .two-factor-item .neba-btn {
        width: 100%;
    }
}
```

#### `src/Neba.Website.Server/Account/TwoFactor/TwoFactorSetup.razor` (new)

```razor
@using Neba.Api.Contracts.Security.StartTwoFactorSetup
@using Net.Codecrete.QrCodeGenerator
@implements IAsyncDisposable
@inject IJSRuntime JsRuntime
@inject ILogger<TwoFactorSetup> Logger

<div class="neba-card">
    @if (Setup is null)
    {
        <form class="neba-space-y-4" @onsubmit="OnContinue" novalidate>
            <div class="text-center">
                <h1 @ref="_heading" tabindex="-1" class="text-xl font-bold font-display">Turn on two-factor sign-in</h1>
                <p class="text-sm text-[var(--neba-text-muted)] mt-2">First, confirm it's you.</p>
            </div>
            <div>
                <label for="two-factor-password" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Password</label>
                <input id="two-factor-password" type="password" class="neba-input w-full" autocomplete="current-password"
                       value="@Password" @oninput="@(e => PasswordChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty))"
                       aria-invalid="@(PasswordError is null ? null : "true")"
                       aria-describedby="@(PasswordError is null ? null : "two-factor-password-error")" />
                @if (PasswordError is not null)
                {
                    <p id="two-factor-password-error" role="alert" class="block text-sm text-red-600 mt-1">@PasswordError</p>
                }
            </div>
            <button type="submit" class="neba-btn neba-btn-primary w-full justify-center" disabled="@IsBusy">Continue</button>
            <button type="button" class="neba-btn neba-btn-secondary w-full justify-center two-factor-cancel" disabled="@IsBusy" @onclick="OnCancel">Cancel</button>
        </form>
    }
    else
    {
        <form class="neba-space-y-4" @onsubmit="OnConfirm" novalidate>
            <div class="text-center">
                <h1 @ref="_heading" tabindex="-1" class="text-xl font-bold font-display">Add BowlNEBA to your app</h1>
                <p class="text-sm text-[var(--neba-text-muted)] mt-2">Scan this with an authenticator app.</p>
            </div>

            @* Black on white in both themes: scanners need it. *@
            <svg class="two-factor-qr" viewBox="@_qrViewBox" role="img" aria-label="QR code for your authenticator app" shape-rendering="crispEdges">
                <rect width="100%" height="100%" fill="#fff" />
                <path d="@_qrPath" fill="#000" />
            </svg>

            <div class="neba-space-y-4" @ref="_keyArea">
                <p class="text-sm text-[var(--neba-text-muted)] text-center">Can't scan it? Enter this key instead.</p>
                <div class="two-factor-key" data-code="@Setup.SharedKey">@GroupedKey</div>
                <div class="two-factor-key-actions">
                    <button type="button" class="neba-text-link two-factor-copy-key" data-copy="Key copied.">Copy key</button>
                    <a class="neba-text-link two-factor-open-app" href="@Setup.AuthenticatorUri.OriginalString">Open in authenticator app</a>
                </div>
                <p class="text-sm text-[var(--neba-text-muted)] text-center" role="status" data-status></p>
            </div>

            <div>
                <label for="two-factor-code" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Code from your app</label>
                <input id="two-factor-code" class="neba-input neba-input-code w-full" inputmode="numeric" autocomplete="one-time-code" maxlength="32"
                       value="@Code" @oninput="@(e => CodeChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty))"
                       aria-invalid="@(CodeError is null ? null : "true")"
                       aria-describedby="@(CodeError is null ? null : "two-factor-code-error")" />
                @if (CodeError is not null)
                {
                    <p id="two-factor-code-error" role="alert" class="block text-sm text-red-600 mt-1">@CodeError</p>
                }
            </div>
            <button type="submit" class="neba-btn neba-btn-primary w-full justify-center" disabled="@IsBusy">Turn on</button>
            <button type="button" class="neba-btn neba-btn-secondary w-full justify-center two-factor-cancel" disabled="@IsBusy" @onclick="OnCancel">Cancel</button>
        </form>
    }
</div>

@code {
    private const string ModulePath = "./Account/TwoFactor/RecoveryCodesPanel.razor.js";
    private const int QuietZone = 4;

    private ElementReference _heading;
    private ElementReference _keyArea;
    private StartTwoFactorSetupResponse? _drawn;
    private string _qrPath = string.Empty;
    private string _qrViewBox = "0 0 0 0";
    private bool _isNewStep = true;
    private bool _needsWiring;
    private IJSObjectReference? _module;
    private IJSObjectReference? _wiring;

    /// <summary>The pending key, or null while the password is still to be given.</summary>
    [Parameter]
    public StartTwoFactorSetupResponse? Setup { get; set; }

    [Parameter, EditorRequired]
    public string Password { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> PasswordChanged { get; set; }

    [Parameter, EditorRequired]
    public string Code { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> CodeChanged { get; set; }

    [Parameter]
    public string? PasswordError { get; set; }

    [Parameter]
    public string? CodeError { get; set; }

    [Parameter]
    public bool IsBusy { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnContinue { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnConfirm { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnCancel { get; set; }

    private string GroupedKey
        => string.Join(' ', (Setup?.SharedKey ?? string.Empty).ToUpperInvariant().Chunk(4).Select(group => new string(group)));

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(Setup, _drawn))
        {
            return;
        }

        _drawn = Setup;
        _isNewStep = true;
        _needsWiring = Setup is not null;

        if (Setup is null)
        {
            _qrPath = string.Empty;
            return;
        }

        var qr = QrCode.EncodeText(Setup.AuthenticatorUri.OriginalString, QrCode.Ecc.Medium);
        var side = qr.Size + (2 * QuietZone);
        _qrViewBox = "0 0 " + side + " " + side;
        _qrPath = qr.ToGraphicsPath(QuietZone);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_isNewStep)
        {
            _isNewStep = false;
            await _heading.FocusAsync();
        }

        if (!_needsWiring)
        {
            return;
        }

        _needsWiring = false;

        try
        {
            _module ??= await JsRuntime.InvokeAsync<IJSObjectReference>("import", ModulePath);
            _wiring = await _module.InvokeAsync<IJSObjectReference>("initialize", _keyArea);
        }
        catch (JSDisconnectedException ex)
        {
            Logger.LogDebug(ex, "Key copy not wired: the circuit disconnected.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_wiring is not null)
            {
                await _wiring.InvokeVoidAsync("dispose");
                await _wiring.DisposeAsync();
            }

            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException ex)
        {
            Logger.LogDebug(ex, "Key copy module disposal skipped: the circuit disconnected.");
        }
    }
}
```

#### `src/Neba.Website.Server/Account/TwoFactor/TwoFactorSetup.razor.css` (new)

```css
.two-factor-qr {
    display: block;
    width: min(13rem, 70vw);
    height: auto;
    margin: 0 auto;
    border-radius: var(--neba-radius);
}

.two-factor-key {
    padding: 0.6rem;
    border: 1px solid var(--neba-border);
    border-radius: var(--neba-radius);
    font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
    text-align: center;
    word-spacing: 0.35rem;
    overflow-wrap: anywhere;
}

.two-factor-key-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0.6rem 1rem;
    justify-content: center;
}
```

#### `src/Neba.Website.Server/Layout/AccountMenu.razor` (change)

```diff
diff --git a/src/Neba.Website.Server/Layout/AccountMenu.razor b/src/Neba.Website.Server/Layout/AccountMenu.razor
index 35f98eba..6a1242d8 100644
--- a/src/Neba.Website.Server/Layout/AccountMenu.razor
+++ b/src/Neba.Website.Server/Layout/AccountMenu.razor
@@ -33,6 +33,7 @@
                 }
                 <div class="account-divider"></div>
                 <a class="account-dropdown-link" href="/account/change-password" data-enhance-nav="false">Change Password</a>
+                <a class="account-dropdown-link" href="/account/two-factor" data-enhance-nav="false">Two-Factor Sign-In</a>
                 <div class="account-divider"></div>
                 <a class="account-dropdown-link" href="/account/logout" data-enhance-nav="false">Logout</a>
 
```

#### `src/Neba.Website.Server/Neba.Website.Server.csproj` (change)

```diff
diff --git a/src/Neba.Website.Server/Neba.Website.Server.csproj b/src/Neba.Website.Server/Neba.Website.Server.csproj
index 6222c9b0..9f749baf 100644
--- a/src/Neba.Website.Server/Neba.Website.Server.csproj
+++ b/src/Neba.Website.Server/Neba.Website.Server.csproj
@@ -27,6 +27,7 @@
     <PackageReference Include="Markdig" />
     <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly.Server" />
     <PackageReference Include="Microsoft.FeatureManagement.AspNetCore" />
+    <PackageReference Include="Net.Codecrete.QrCodeGenerator" />
     <PackageReference Include="Newtonsoft.Json" />
     <PackageReference Include="Refit.HttpClientFactory" />
     <PackageReference Include="Refit.Reflection" />
```

#### `src/Neba.Website.Server/wwwroot/neba_theme.css` (change)

```diff
diff --git a/src/Neba.Website.Server/wwwroot/neba_theme.css b/src/Neba.Website.Server/wwwroot/neba_theme.css
index b730ea5c..1bbd5e41 100644
--- a/src/Neba.Website.Server/wwwroot/neba_theme.css
+++ b/src/Neba.Website.Server/wwwroot/neba_theme.css
@@ -504,6 +504,35 @@ html, body {
   background-color: rgba(255, 255, 255, 0.05);
 }
 
+/* One-time and recovery codes: wide, even digits */
+.neba-input.neba-input-code {
+  font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
+  font-size: 1.4rem;
+  letter-spacing: 0.2em;
+  text-align: center;
+}
+
+/* A button or link drawn as text */
+.neba-text-link {
+  padding: 0;
+  border: 0;
+  background: none;
+  color: var(--neba-blue-700);
+  font: inherit;
+  font-size: 0.875rem;
+  text-decoration: underline;
+  cursor: pointer;
+}
+
+.dark .neba-text-link {
+  color: var(--neba-blue-300);
+}
+
+.neba-text-link:focus-visible {
+  outline: 2px solid var(--neba-blue-500);
+  outline-offset: 2px;
+}
+
 /* Segmented date input (NebaDateInput) */
 .neba-date-input {
   display: inline-flex;
```

### Code: Management Portal users

#### `src/Neba.Website.Server/Management/Users/EditUser.razor` (change)

```diff
diff --git a/src/Neba.Website.Server/Management/Users/EditUser.razor b/src/Neba.Website.Server/Management/Users/EditUser.razor
index 85debb24..c34f51c3 100644
--- a/src/Neba.Website.Server/Management/Users/EditUser.razor
+++ b/src/Neba.Website.Server/Management/Users/EditUser.razor
@@ -65,14 +65,35 @@
 
                 <DirtyFormGuard IsDirty="@_isDirty" />
 
+                @if (_resetErrorMessage is not null)
+                {
+                    <NebaAlert Severity="NotifySeverity.Error" Title="Unable to Reset Two-Factor" Message="@_resetErrorMessage" Dismissible="true"
+                               OnDismiss="@(() => _resetErrorMessage = null)" />
+                }
+
                 <div class="neba-card">
                     <dl class="edit-user-meta">
                         <dt>Email</dt><dd>@_user.Email</dd>
                         <dt>Roles</dt><dd>@string.Join(", ", _user.Roles)</dd>
                         <dt>Status</dt><dd>@(_user.EmailConfirmed ? "Active" : "Invite pending")</dd>
+                        <dt>Two-factor sign-in</dt><dd class="edit-user-two-factor-state">@(_user.TwoFactorEnabled ? "On" : "Off")</dd>
                     </dl>
+                    <div class="edit-user-two-factor">
+                        <BlockableButton BlockedReason="@ResetBlockedReason" ButtonClass="neba-btn-danger" OnClick="@OpenResetConfirm" IsBusy="@_isResetting">
+                            Reset two-factor
+                        </BlockableButton>
+                    </div>
                 </div>
 
+                <ConfirmActionModal IsOpen="@_isResetConfirmOpen"
+                                    Title="Reset two-factor sign-in?"
+                                    Message="@ResetConfirmMessage"
+                                    ConfirmLabel="Reset two-factor"
+                                    BusyLabel="Resetting..."
+                                    IsBusy="@_isResetting"
+                                    OnConfirm="ResetTwoFactorAsync"
+                                    OnCancel="@(() => _isResetConfirmOpen = false)" />
+
                 @if (IsAdminUser)
                 {
                     <NebaAlert Severity="NotifySeverity.Info" Title="Admin account"
@@ -129,6 +150,10 @@
     private PermissionOverrideSet _original = new();
     private IReadOnlyCollection<string> _callerPermissions = [];
     private bool _isOwnAccount;
+    private bool _isCallerAdmin;
+    private bool _isResetConfirmOpen;
+    private bool _isResetting;
+    private string? _resetErrorMessage;
     private bool _isLoading = true;
     private bool _notFound;
     private bool _isOutOfDate;
@@ -137,6 +162,28 @@
     private string? _loadErrorMessage;
     private string? _errorMessage;
 
+    // Why this caller may not reset this account's two-factor sign-in. The API refuses the first two as well.
+    private string? ResetBlockedReason
+    {
+        get
+        {
+            if (_isOwnAccount)
+            {
+                return "You can't reset your own two-factor sign-in. Use Two-Factor Sign-In in the account menu.";
+            }
+
+            if (IsAdminUser && !_isCallerAdmin)
+            {
+                return "Only an Admin can reset an Admin's two-factor sign-in.";
+            }
+
+            return _user?.TwoFactorEnabled == true ? null : "Two-factor sign-in is off.";
+        }
+    }
+
+    private string ResetConfirmMessage
+        => "This removes " + _user?.Email + "'s authenticator and recovery codes, signs out their other sessions and emails them.";
+
     private bool IsAdminUser
         => _user is not null
             && _user.Roles.Contains(PermissionOverrideRules.AdminRoleName, StringComparer.Ordinal);
@@ -160,6 +207,7 @@
         }
 
         _callerPermissions = [.. principal.FindAll(Permissions.ClaimType).Select(claim => claim.Value)];
+        _isCallerAdmin = principal.IsInRole(PermissionOverrideRules.AdminRoleName);
         _isOwnAccount = string.Equals(
             principal.FindFirstValue(ClaimTypes.NameIdentifier), UserId, StringComparison.OrdinalIgnoreCase);
 
@@ -175,6 +223,8 @@
         _loadErrorMessage = null;
         _errorMessage = null;
         _isOutOfDate = false;
+        _resetErrorMessage = null;
+        _isResetConfirmOpen = false;
 
         var userTask = ApiExecutor.ExecuteAsync(
             "Security", "GetUser", ct => SecurityApi.GetUserAsync(UserId, ct));
@@ -264,6 +314,46 @@
         NavigationManager.NavigateTo(UsersModule.Route);
     }
 
+    private void OpenResetConfirm() => _isResetConfirmOpen = true;
+
+    private async Task ResetTwoFactorAsync()
+    {
+        if (_user is null || _isResetting)
+        {
+            return;
+        }
+
+        var userId = UserId;
+        var email = _user.Email;
+        _isResetting = true;
+        _resetErrorMessage = null;
+
+        var result = await ApiExecutor.ExecuteAsync(
+            "Security", "ResetTwoFactor", ct => SecurityApi.ResetTwoFactorAsync(userId, ct));
+
+        _isResetting = false;
+        _isResetConfirmOpen = false;
+
+        if (result.IsError)
+        {
+            // Only a refusal that came with a reason is repeated. The API's 403 carries none.
+            var reason = result.FirstError.Type is ErrorType.Validation or ErrorType.Conflict
+                ? result.FirstError.Description
+                : "Two-factor sign-in was not reset.";
+            _resetErrorMessage = reason + " Reload this user and try again.";
+            return;
+        }
+
+        ToastService.Show("Two-Factor Reset", "Two-factor sign-in was reset. " + email + " was sent an email.", NotifySeverity.Success);
+
+        // Changed in place: a reload would drop override changes that have not been saved. The account's version
+        // does not cover two-factor sign-in, so a later save still goes through.
+        if (_user?.UserId == userId)
+        {
+            _user = _user with { TwoFactorEnabled = false };
+        }
+    }
+
     // Takes the account as it is now, and drops the changes made to the old one.
     private Task ReloadAsync() => LoadAsync();
 
```

#### `src/Neba.Website.Server/Management/Users/EditUser.razor.css` (change)

```diff
diff --git a/src/Neba.Website.Server/Management/Users/EditUser.razor.css b/src/Neba.Website.Server/Management/Users/EditUser.razor.css
index 6a31903c..e45207ba 100644
--- a/src/Neba.Website.Server/Management/Users/EditUser.razor.css
+++ b/src/Neba.Website.Server/Management/Users/EditUser.razor.css
@@ -13,3 +13,9 @@
     font-size: 0.88rem;
     color: var(--neba-text-muted);
 }
+
+.edit-user-two-factor {
+    margin-top: 1rem;
+    padding-top: 1rem;
+    border-top: 1px solid var(--neba-border);
+}
```

#### `src/Neba.Website.Server/Management/Users/UserList.razor` (change)

```diff
diff --git a/src/Neba.Website.Server/Management/Users/UserList.razor b/src/Neba.Website.Server/Management/Users/UserList.razor
index 9de863a4..9bdb989b 100644
--- a/src/Neba.Website.Server/Management/Users/UserList.razor
+++ b/src/Neba.Website.Server/Management/Users/UserList.razor
@@ -5,7 +5,6 @@
 @using Neba.Api.Contracts.Security
 @using Neba.Api.Contracts.Security.ListUsers
 @using Neba.Api.Contracts.Security.ResetPassword
-@using Neba.Website.Server.Account.PermissionOverrides
 @using Neba.Website.Server.Management.Users
 @using Neba.Website.Server.Services
 @attribute [Authorize(Policy = UsersModule.Policy)]
@@ -77,20 +76,17 @@
                                             <td>@string.Join(", ", user.Roles)</td>
                                             <td>@(user.EmailConfirmed ? "Active" : "Invite Pending")</td>
                                             <td class="text-right">
-                                                @if (!user.IsAdmin)
-                                                {
-                                                    <AuthorizeView Policy="@Permissions.EditUser.PolicyName" Context="editContext">
-                                                        <Authorized>
-                                                            <a href="@UsersModule.EditHref(user.UserId)" class="neba-btn neba-btn-secondary users-edit-link"
-                                                               aria-label="@("Edit " + user.Email)" title="Edit permissions">
-                                                                <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2"
-                                                                     stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
-                                                                    <path d="M12 20h9" /><path d="M16.5 3.5a2.1 2.1 0 013 3L7 19l-4 1 1-4 12.5-12.5z" />
-                                                                </svg>
-                                                            </a>
-                                                        </Authorized>
-                                                    </AuthorizeView>
-                                                }
+                                                <AuthorizeView Policy="@Permissions.EditUser.PolicyName" Context="editContext">
+                                                    <Authorized>
+                                                        <a href="@UsersModule.EditHref(user.UserId)" class="neba-btn neba-btn-secondary users-edit-link"
+                                                           aria-label="@("Edit " + user.Email)" title="Edit permissions">
+                                                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2"
+                                                                 stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
+                                                                <path d="M12 20h9" /><path d="M16.5 3.5a2.1 2.1 0 013 3L7 19l-4 1 1-4 12.5-12.5z" />
+                                                            </svg>
+                                                        </a>
+                                                    </Authorized>
+                                                </AuthorizeView>
                                                 <AuthorizeView Policy="@Permissions.ResetUserPassword.PolicyName" Context="resetContext">
                                                     <Authorized>
                                                         <button type="button" class="neba-btn neba-btn-secondary users-reset"
@@ -350,8 +346,5 @@
         ToastService.Show("Password Reset Sent", "A password-set link was emailed to \"" + user.Email + "\".", NotifySeverity.Success);
     }
 
-    private sealed record UserSummaryViewModel(string UserId, string Email, bool EmailConfirmed, IReadOnlyCollection<string> Roles)
-    {
-        public bool IsAdmin => Roles.Contains(PermissionOverrideRules.AdminRoleName, StringComparer.Ordinal);
-    }
+    private sealed record UserSummaryViewModel(string UserId, string Email, bool EmailConfirmed, IReadOnlyCollection<string> Roles);
 }
```

### Code: gate notice

#### `src/Neba.Website.Server/Components/TwoFactorRequiredNotice.razor` (new)

```razor
@* Says why an action that needs a two-factor session is unavailable, and what to do about it. The API is the gate;
   this reads the website's cookie, which can lag a reset made elsewhere by up to 15 minutes. *@
@using Neba.Api.Contracts.Security
@using Neba.Website.Server.Services
@inject ApiExecutor ApiExecutor
@inject ISecurityApi SecurityApi
@inject NavigationManager NavigationManager

@if (_view != NoticeView.Hidden)
{
    <DelayedSkeleton IsLoading="@(_view == NoticeView.Loading)" Label="Checking two-factor sign-in">
        <Skeleton>
            <NebaSkeletonLoader Type="SkeletonType.Text" Rows="2" />
        </Skeleton>
        <ChildContent>
            <div class="two-factor-notice">
                @switch (_view)
                {
                    case NoticeView.Off:
                        <div>
                            <strong>@Activity needs two-factor sign-in</strong>
                            <p>Turn it on, then sign in again with a code.</p>
                        </div>
                        <a class="neba-btn neba-btn-primary" href="@SettingsHref" data-enhance-nav="false">Set up two-factor</a>
                        break;

                    case NoticeView.SignInAgain:
                        <div>
                            <strong>Sign in again to @Verb</strong>
                            <p>Two-factor is on, but this session signed in without a code.</p>
                        </div>
                        <a class="neba-btn neba-btn-primary" href="@SignInHref" data-enhance-nav="false">Sign in again</a>
                        break;

                    case NoticeView.Unknown:
                        <div>
                            <strong>@Activity needs a two-factor session</strong>
                            <p>We couldn't check your setting.</p>
                        </div>
                        <div class="two-factor-notice-links">
                            <a class="neba-text-link" href="@SettingsHref" data-enhance-nav="false">Two-factor settings</a>
                            <a class="neba-text-link" href="@SignInHref" data-enhance-nav="false">Sign in again</a>
                        </div>
                        break;
                }
            </div>
        </ChildContent>
    </DelayedSkeleton>
}

@code {
    private enum NoticeView { Hidden, Loading, Off, SignInAgain, Unknown }

    private const string SettingsHref = "/account/two-factor";

    private NoticeView _view = NoticeView.Hidden;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The action as the subject of a sentence, such as "Filing".</summary>
    [Parameter, EditorRequired]
    public string Activity { get; set; } = string.Empty;

    /// <summary>The action after "to", such as "file".</summary>
    [Parameter, EditorRequired]
    public string Verb { get; set; } = string.Empty;

    private string SignInHref
        => "/account/login?ReturnUrl=" + Uri.EscapeDataString("/" + NavigationManager.ToBaseRelativePath(NavigationManager.Uri));

    protected override async Task OnInitializedAsync()
    {
        if ((await AuthenticationState).User.SignedInWithTwoFactor)
        {
            return;
        }

        _view = NoticeView.Loading;

        // Claims cannot say whether two-factor sign-in is on, only whether this session used it.
        var status = await ApiExecutor.ExecuteAsync(
            "Security", "GetTwoFactorStatus", ct => SecurityApi.GetTwoFactorStatusAsync(ct));

        if (status.IsError)
        {
            _view = NoticeView.Unknown;
            return;
        }

        _view = status.Value.IsEnabled ? NoticeView.SignInAgain : NoticeView.Off;
    }
}
```

#### `src/Neba.Website.Server/Components/TwoFactorRequiredNotice.razor.css` (new)

```css
.two-factor-notice {
    display: flex;
    flex-wrap: wrap;
    gap: 1rem;
    align-items: center;
    justify-content: space-between;
    padding: 0.7rem 0.9rem;
    border-left: 4px solid var(--neba-blue-600);
    border-radius: var(--neba-radius);
    background: rgba(85, 99, 221, 0.1);
    font-size: 0.9rem;
}

.two-factor-notice p {
    margin: 0;
}

.two-factor-notice-links {
    display: flex;
    flex-wrap: wrap;
    gap: 1rem;
}
```

### Code: help and policy docs

#### `docs/help/change-password.md` (change)

```diff
diff --git a/docs/help/change-password.md b/docs/help/change-password.md
index e3fd4bdc..af25e2bc 100644
--- a/docs/help/change-password.md
+++ b/docs/help/change-password.md
@@ -37,6 +37,7 @@ If you've typed anything and try to leave the page before submitting, you're ask
 
 ## What to know
 
+- **Two-factor sign-in stays as it was.** Changing your password does not turn it on or off.
 - **Wrong guesses lock the account.** The current password is checked the same way as at login: after 5 wrong tries the account locks for 5 minutes, and even the right password is refused until the lock ends.
 - **Wrong current password** shows "Current password is incorrect." and nothing changes.
 
@@ -66,5 +67,6 @@ If you've typed anything and try to leave the page before submitting, you're ask
 ## Related
 
 - [Reset a Forgotten Password](forgot-password.md): when you can't log in.
+- [Set Up Two-Factor Sign-In](two-factor-sign-in.md): add a code to your password.
 - [Reset a User's Password](reset-password.md): the admin action for someone else's account.
 - [`docs/policies/README.md`](../policies/README.md): the `Authenticated` policy this action requires.
```

#### `docs/help/edit-user.md` (change)

```diff
diff --git a/docs/help/edit-user.md b/docs/help/edit-user.md
index e1299772..d6f11b90 100644
--- a/docs/help/edit-user.md
+++ b/docs/help/edit-user.md
@@ -10,11 +10,11 @@ You can only give someone a permission you hold yourself. Permissions you don't
 
 ## Steps
 
-1. Open the **Users** page ([Management Portal](management-portal.md) → **System** → **Users**; see [View Users](list-users.md)) and click the pencil icon on the user's row. Admin accounts have no edit icon.
+1. Open the **Users** page ([Management Portal](management-portal.md) → **System** → **Users**; see [View Users](list-users.md)) and click the pencil icon on the user's row.
 
    ![Users table with the edit icon on each row](images/edit-user/users-list.png)
 
-2. The **Edit User** page shows the user's email, roles, and status, then a table of every permission:
+2. The **Edit User** page shows the user's email, roles, status, and whether **Two-factor sign-in** is **On** or **Off** (see [Reset a User's Two-Factor Sign-In](reset-two-factor.md)), then a table of every permission:
    - **Granted by role** — the user's roles that allow the permission.
    - **Override** — the three-way switch: **Added** (left, green check), **Default** (middle, gray dash), **Removed** (right, red cross).
    - **Result** — whether the user can do this after your change, **Allowed** or **Not allowed**.
@@ -38,6 +38,7 @@ If someone else changed the account after you opened it, the save is refused. Cl
 
 - **Admin accounts** have every permission, so overrides don't apply. The page shows a short note and no switches.
 - **Your own account** is read-only. Ask another admin to change your permissions.
+- **Reset two-factor** works on this page even for an Admin, if you are an Admin. See [Reset a User's Two-Factor Sign-In](reset-two-factor.md).
 - Roles, email, and other details can't be changed from this page.
 
 ## Troubleshooting
@@ -55,5 +56,6 @@ If someone else changed the account after you opened it, the save is refused. Cl
 ## Related
 
 - [View Users](list-users.md) — where the edit icon lives.
+- [Reset a User's Two-Factor Sign-In](reset-two-factor.md) — for someone who lost their device.
 - [Create a User](create-user.md) — set overrides when you first invite someone.
 - [`docs/policies/README.md`](../policies/README.md) — the `Permission:{value}` policy this action requires and how it's evaluated.
```

#### `docs/help/forgot-password.md` (change)

```diff
diff --git a/docs/help/forgot-password.md b/docs/help/forgot-password.md
index c51afc71..89271ee5 100644
--- a/docs/help/forgot-password.md
+++ b/docs/help/forgot-password.md
@@ -36,6 +36,7 @@ You land on the login page with a "Your password has been set" message. Log in w
 - **You can ask for one new link every 2 minutes** for each account. Asking again sooner sends nothing, and the page still shows the same message.
 - **Too many requests from one network** are blocked for a while. If the page says it couldn't send your request, wait a few minutes and try again.
 - **No email?** Check your spam folder, check that you typed the address you registered with, and wait a few minutes. If you never had an account, no email is sent.
+- **Two-factor sign-in stays on.** A new password does not turn it off, so logging in still asks for a code. See [Sign In With a Code](sign-in-with-two-factor.md).
 - **Using the link signs you out everywhere.** Every device that was logged in to the account has to log in again.
 - **You get a notice.** After the new password is set, BowlNEBA emails the account a "Your password was changed" notice. If you didn't do it, reset the password again right away and contact website@bowlneba.com.
 
```

#### `docs/help/list-users.md` (change)

```diff
diff --git a/docs/help/list-users.md b/docs/help/list-users.md
index 5ef4e598..3d9a3c6e 100644
--- a/docs/help/list-users.md
+++ b/docs/help/list-users.md
@@ -29,7 +29,8 @@ On a phone, tap a row to show **Edit** and **Reset Password**.
 ## Related actions
 
 - **Create a user** — click **Create user** at the top of the page (shown with the `System.CreateUser` permission). See [Create a User](create-user.md).
-- **Edit permissions** — click the pencil icon on a row (shown with the `System.EditUser` permission; Admin accounts have none). See [Edit a User's Permissions](edit-user.md).
+- **Edit permissions** — click the pencil icon on a row (shown with the `System.EditUser` permission). An Admin's page has no permission switches. See [Edit a User's Permissions](edit-user.md).
+- **Reset two-factor** — on the same edit page. See [Reset a User's Two-Factor Sign-In](reset-two-factor.md).
 - **Reset password** — a separate action available from this same page. See [Reset a User's Password](reset-password.md).
 
 ## Troubleshooting
```

#### `docs/help/reset-password.md` (change)

```diff
diff --git a/docs/help/reset-password.md b/docs/help/reset-password.md
index 3f054857..70f34edb 100644
--- a/docs/help/reset-password.md
+++ b/docs/help/reset-password.md
@@ -22,6 +22,8 @@ You need two permissions: `System.GetUsers`, which opens the [Users](list-users.
 
 This is the same set-password mechanism used for [inviting a new user](create-user.md#setting-the-password-invite-flow): the link opens `/account/set-password` with the user's id and token embedded in the URL, requires no login to use, and is one-time — using it (or letting it expire) invalidates it for further use. The user's existing password stays valid until they actually complete the link — sending the reset alone does not lock them out.
 
+A password reset does not turn two-factor sign-in off. If the user has lost their device, also [reset their two-factor sign-in](reset-two-factor.md).
+
 ## API
 
 `POST /security/password/reset` with a `{ "userId": "<ulid>" }` body — this is what the button above calls. Direct API access (e.g. via Swagger or a REST client) works the same way if you need to script it.
```

#### `docs/help/reset-two-factor.md` (new)

```markdown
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
3. Click **Reset two-factor**.
4. Read the confirmation and click **Reset two-factor**.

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
```

#### `docs/help/sign-in-with-two-factor.md` (new)

```markdown
# Sign In With a Code

How to log in once two-factor sign-in is on for your account.

## Prerequisites

None beyond your account: the login page needs no permission. You need your password and either your authenticator app or a saved recovery code. See [Set Up Two-Factor Sign-In](two-factor-sign-in.md).

## Steps

1. On the login page, enter your email and password and click **Log in**.
2. On **Enter your code**, type the code your authenticator app shows and click **Verify**.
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

`POST /security/login` returns a `twoFactorChallenge` and no tokens when two-factor sign-in is on. Send it to `POST /security/login/two-factor` with `{ "userId": "...", "challenge": "...", "code": "...", "isRecoveryCode": false }`.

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
```

#### `docs/help/two-factor-sign-in.md` (new)

```markdown
# Set Up Two-Factor Sign-In

Adds a code from an authenticator app to your password. Someone who learns your password still can't sign in. You can also make new recovery codes or turn two-factor sign-in off.

## Prerequisites

You need to be logged in. Every account can do this and no permission is needed. It is enforced through the `Authenticated` policy, see [`docs/policies/README.md`](../policies/README.md). You can only change your own account. You also need an authenticator app on your phone or computer.

## Turn it on

1. Click the account icon in the top-right corner, then click **Two-Factor Sign-In**.
2. Click **Turn on**.
3. Enter your **Password** and click **Continue**.
4. Scan the QR code with your authenticator app. If you can't scan it, click **Copy key** and enter the key in the app. On the phone that holds the app, click **Open in authenticator app**.
5. Enter the 6-digit **Code from your app** and click **Turn on**.
6. Save your recovery codes. Click **Copy codes** or **Download**, and keep them somewhere other than your phone. **They are shown only once.**
7. Tick **I have saved these codes**, then click **Sign in again**.

Turning two-factor sign-in on does not make your current session a two-factor session. Sign in again to use actions that need one. The code you used to turn it on is spent, so wait for your app to show the next one.

If you click **Cancel**, or leave before entering a code, nothing is turned on. Your app may keep an entry from that attempt. Starting again can give a new key, so delete any old BowlNEBA entry that gives codes the page refuses.

## Make new recovery codes

Each recovery code signs you in once. The page shows how many you have left.

1. Open **Two-Factor Sign-In** and click **New codes**.
2. Enter your password and a code from your app. To use a recovery code instead, click **Use a recovery code instead**.
3. Click **Make new codes**, save the new codes, tick **I have saved these codes**, and click **Done**.

Your old codes stop working.

## Turn it off

1. Open **Two-Factor Sign-In** and click **Turn off**.
2. Enter your password and a code from your app or a recovery code.
3. Click **Turn off two-factor sign-in**.

Your authenticator key and recovery codes are deleted. Delete the BowlNEBA entry in your app: if you turn two-factor sign-in on again, you scan a new code.

## What happens after a change

Turning on, turning off and making new codes each:

- sign out your other sessions. Each one asks for a login once its current session runs out, within about 15 minutes.
- stop any password reset or invite link you have not used. Ask for a new one if you need it.
- email you a notice. If you didn't make the change, reset your password and contact website@bowlneba.com.

## If you lose your phone

Sign in with a recovery code (see [Sign In With a Code](sign-in-with-two-factor.md)). Then turn two-factor sign-in off with another recovery code and turn it on again with your new phone. If you have no recovery codes left, ask staff to [reset your two-factor sign-in](reset-two-factor.md).

## API

All need a login (a bearer token) and act only on the account in the token.

- `GET /security/me/two-factor`: whether it is on, and how many recovery codes are left.
- `POST /security/me/two-factor/authenticator-key` with `{ "password": "..." }`: the key to put in the app.
- `PUT /security/me/two-factor` with `{ "code": "..." }`: turns it on. Returns the recovery codes and a new token pair.
- `POST /security/me/two-factor/recovery-codes` with `{ "password": "...", "code": "...", "isRecoveryCode": false }`: new codes and a new token pair.
- `DELETE /security/me/two-factor` with the same body: turns it off. **200** with a new token pair, or **204** when it was already off.

**409 Conflict** means the account is locked or in the wrong state. **422 Unprocessable Entity** means the password or code is wrong.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| "Password is incorrect." | The password was mistyped. After 5 wrong tries the account locks for 5 minutes. |
| "That code is incorrect or has already been used." | Each code works once. Wait for the next one, and check that your phone sets its time automatically. Wrong codes also count toward the lock. |
| "Too many incorrect attempts. Try again in a few minutes." | The account is locked. Wait 5 minutes. |
| "Two-factor is on but your codes were not received." | The answer was lost on the way. Sign in again, then make new recovery codes. |
| "Your new codes may not have been received." | Make new recovery codes again. |
| "We couldn't refresh your session." | The change was made. Click **Log in again**. |

## Related

- [Sign In With a Code](sign-in-with-two-factor.md)
- [Reset a User's Two-Factor Sign-In](reset-two-factor.md): the staff action for someone who lost their device.
- [Change Your Password](change-password.md)
```

#### `docs/policies/README.md` (change)

```diff
diff --git a/docs/policies/README.md b/docs/policies/README.md
index 9ade0940..d9fb49af 100644
--- a/docs/policies/README.md
+++ b/docs/policies/README.md
@@ -12,9 +12,9 @@ Source of truth is code — this table describes it for reviewers and help-doc a
 
 | Policy | Kind | Satisfied by | Enforced at | Details |
 | --- | --- | --- | --- | --- |
-| `Authenticated` | Static | Any signed-in user (no specific permission/role) | `LogoutEndpoint`, `GetCurrentUserEndpoint`, `ChangePasswordEndpoint` (`POST /security/password/change`); the own-account two-factor endpoints: `GetTwoFactorStatusEndpoint` (`GET /security/me/two-factor`), `StartTwoFactorSetupEndpoint` (`POST /security/me/two-factor/authenticator-key`), `ConfirmTwoFactorSetupEndpoint` (`PUT /security/me/two-factor`), `ReplaceRecoveryCodesEndpoint` (`POST /security/me/two-factor/recovery-codes`), `TurnOffTwoFactorEndpoint` (`DELETE /security/me/two-factor`). Each acts only on the caller's own account, taken from the token | [change-password.md](../help/change-password.md) |
+| `Authenticated` | Static | Any signed-in user (no specific permission/role) | `LogoutEndpoint`, `GetCurrentUserEndpoint`, `ChangePasswordEndpoint` (`POST /security/password/change`); the own-account two-factor endpoints: `GetTwoFactorStatusEndpoint` (`GET /security/me/two-factor`), `StartTwoFactorSetupEndpoint` (`POST /security/me/two-factor/authenticator-key`), `ConfirmTwoFactorSetupEndpoint` (`PUT /security/me/two-factor`), `ReplaceRecoveryCodesEndpoint` (`POST /security/me/two-factor/recovery-codes`), `TurnOffTwoFactorEndpoint` (`DELETE /security/me/two-factor`). Each acts only on the caller's own account, taken from the token | [change-password.md](../help/change-password.md), [two-factor-sign-in.md](../help/two-factor-sign-in.md) |
 | `Permission:{value}` | Dynamic (one per `Permissions` value, resolved by `PermissionPolicyProvider`) | Caller holds the single named permission claim (e.g. `Permission:Read`, `Permission:News.DeleteArticle`, `Permission:System.EditUser`) | Any endpoint calling `.Policies(Permissions.X.PolicyName)` | — |
-| `Permission:System.EditUser` | Dynamic (single permission) | Caller holds `System.EditUser`; Admin (through `Permissions.List`) and Webmaster (seeded). Resetting an Admin also takes the Admin role | `ResetTwoFactorEndpoint` (`DELETE /security/users/{userId}/two-factor`): refuses the caller's own account, and refuses a non-Admin who targets an Admin (both 403) | — |
+| `Permission:System.EditUser` | Dynamic (single permission) | Caller holds `System.EditUser`; Admin (through `Permissions.List`) and Webmaster (seeded). Resetting an Admin also takes the Admin role | `ResetTwoFactorEndpoint` (`DELETE /security/users/{userId}/two-factor`): refuses the caller's own account, and refuses a non-Admin who targets an Admin (both 403) | [reset-two-factor.md](../help/reset-two-factor.md) |
 | `MfaPermission:{value}` | Dynamic (one per `Permissions` value, resolved by `PermissionPolicyProvider`) | Caller holds the permission **and** the session signed in with a second factor (`amr` contains `mfa`) | Registered for both the API and the website. No endpoint or page uses it yet | [mfa-permission.md](mfa-permission.md) |
 | `CanManageArticles` | Static, OR-of-many | Any permission in `Permissions.ArticleManagementPermissions` (`News.CreateArticle` or `News.DeleteArticle`) | Registered via `AddNebaPolicies()` (API and Website); drives status-badge visibility only in `ArticleCard.razor`, `NewsDetail.razor`, `NewsList.razor` — every actual page/action (Create Article, Delete) gates on the specific `Permission:News.CreateArticle` / `Permission:News.DeleteArticle` policy matching its own endpoint, not this one | [can-manage-articles.md](can-manage-articles.md) |
 | `CanManageSponsors` | Static, OR-of-many | Any permission in `Permissions.SponsorManagementPermissions` (`Sponsors.CreateSponsor` or `Sponsors.EditSponsor`) | Registered via `AddNebaPolicies()` (API and Website); drives Active/Inactive badge and Inactive Sponsors section visibility only in `Sponsors.razor` and `SponsorDetail.razor` — the Create/Edit Sponsor pages and actions gate on the specific `Permission:Sponsors.CreateSponsor` / `Permission:Sponsors.EditSponsor` policy matching their own endpoint, not this one | [can-manage-sponsors.md](can-manage-sponsors.md) |
```

### Code: phone menu account links

On phones the top banner, and the account menu with it, is hidden. Signed-in users get three phone-only links in the navigation menu. These diffs apply after all other Phase 2 code. Checked on 2026-12-04: build with no warnings, `Neba.Website.Tests` 3548 of 3548, and the new spec with the `AccountMenu`, `Navigation` and `ManagementPortal` specs (105 passed).

#### `docs/help/change-password.md` (change)

````diff
diff --git a/docs/help/change-password.md b/docs/help/change-password.md
index af25e2bc..88808539 100644
--- a/docs/help/change-password.md
+++ b/docs/help/change-password.md
@@ -8,7 +8,7 @@ You need to be logged in. Every account can do this and no permission is needed.
 
 ## Steps
 
-1. Click the account icon in the top-right corner to open the account menu, then click **Change Password**.
+1. Click the account icon in the top-right corner to open the account menu, then click **Change Password**. On a phone, open the menu button at the top and tap **Change Password**.
 
    ![Account menu open with the Change Password link visible](images/change-password/account-menu.png)
 
````

#### `docs/help/two-factor-sign-in.md` (change)

````diff
diff --git a/docs/help/two-factor-sign-in.md b/docs/help/two-factor-sign-in.md
index aa3171bd..f1fa23be 100644
--- a/docs/help/two-factor-sign-in.md
+++ b/docs/help/two-factor-sign-in.md
@@ -2,6 +2,8 @@
 
 Adds a code from an authenticator app to your password. Someone who learns your password still can't sign in. You can also make new recovery codes or turn two-factor sign-in off.
 
+Anyone with an account can turn this on. Open **Two-Factor Sign-In** from the account menu in the top-right corner, or on a phone from the menu button at the top.
+
 ## Prerequisites
 
 You need to be logged in. Every account can do this and no permission is needed. It is enforced through the `Authenticated` policy, see [`docs/policies/README.md`](../policies/README.md). You can only change your own account. You also need an authenticator app on your phone or computer.
````

#### `src/Neba.Website.Server/Layout/NavMenu.razor` (change)

````diff
diff --git a/src/Neba.Website.Server/Layout/NavMenu.razor b/src/Neba.Website.Server/Layout/NavMenu.razor
index 408b15fd..eab04dcd 100644
--- a/src/Neba.Website.Server/Layout/NavMenu.razor
+++ b/src/Neba.Website.Server/Layout/NavMenu.razor
@@ -87,7 +87,20 @@
                                     Centers
                                 </NavLink>
                             </li>
-                            @* The phone layout hides the banner, and the account menu with it, so this is the way in there. *@
+                            @* The phone layout hides the banner, and the account menu with it, so these links are the way in there. *@
+                            <AuthorizeView>
+                                <Authorized>
+                                    <li class="neba-nav-item nav-phone-only">
+                                        <a class="neba-nav-link" href="/account/two-factor" data-enhance-nav="false">Two-Factor Sign-In</a>
+                                    </li>
+                                    <li class="neba-nav-item nav-phone-only">
+                                        <a class="neba-nav-link" href="/account/change-password" data-enhance-nav="false">Change Password</a>
+                                    </li>
+                                    <li class="neba-nav-item nav-phone-only">
+                                        <a class="neba-nav-link" href="/account/logout" data-enhance-nav="false">Logout</a>
+                                    </li>
+                                </Authorized>
+                            </AuthorizeView>
                             <AuthorizeView Policy="@ManagementPortal.AccessPolicy">
                                 <Authorized>
                                     <li class="neba-nav-item nav-phone-only">
````

#### `tests/Neba.Website.Tests/Layout/NavMenuTests.cs` (change)

````diff
diff --git a/tests/Neba.Website.Tests/Layout/NavMenuTests.cs b/tests/Neba.Website.Tests/Layout/NavMenuTests.cs
index 81d30b4b..a9a6f864 100644
--- a/tests/Neba.Website.Tests/Layout/NavMenuTests.cs
+++ b/tests/Neba.Website.Tests/Layout/NavMenuTests.cs
@@ -313,4 +313,32 @@ public sealed class NavMenuTests : IDisposable
         // Assert
         cut.FindAll(".nav-phone-only a[href='/management'][data-enhance-nav=false]").Count.ShouldBe(expected);
     }
+
+    [Fact(DisplayName = "Should offer the account links on a phone when the user is signed in")]
+    public void Render_ShouldOfferAccountLinks_WhenUserIsSignedIn()
+    {
+        // Arrange
+        _authContext.SetAuthorized("member@bowlneba.com");
+
+        // Act
+        var cut = _ctx.Render<NavMenu>();
+
+        // Assert
+        cut.FindAll(".nav-phone-only a")
+            .Select(link => link.GetAttribute("href"))
+            .ShouldBe(["/account/two-factor", "/account/change-password", "/account/logout"]);
+    }
+
+    [Fact(DisplayName = "Should offer no account links when the user is not signed in")]
+    public void Render_ShouldOfferNoAccountLinks_WhenUserIsNotSignedIn()
+    {
+        // Arrange
+        _authContext.SetNotAuthorized();
+
+        // Act
+        var cut = _ctx.Render<NavMenu>();
+
+        // Assert
+        cut.FindAll(".nav-phone-only a").ShouldBeEmpty();
+    }
 }
\ No newline at end of file
````

#### `tests/e2e/TwoFactorPhoneMenu.spec.ts` (new)

```typescript
import { test, expect } from '@playwright/test';
import { gotoInteractive } from './blazor';

test.describe('Phone menu account links', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('a signed-in user with no staff permissions reaches Two-Factor Sign-In from the phone menu', async ({ page }) => {
    await page.request.post('/__test/login?permissions=&userId=01JX0000000000000000000001');
    await gotoInteractive(page, '/');

    await page.getByRole('button', { name: 'Toggle navigation menu' }).click();
    await page.getByRole('link', { name: 'Two-Factor Sign-In' }).click();

    await expect(page).toHaveURL(/\/account\/two-factor$/);
  });
});
```

### Tests

Paths are relative to `tests/` unless they start with `src/`. W = `Neba.Website.Tests`. .NET tests are `[UnitTest]` with strict mocks. Groups are commit-sized.

**Shared pieces** (added in the first commit that uses each)
- `e2e/mock-api/mock-api-server.ts`: `mockJwt({ sub?, amr?, roles?, exp? })` with today's defaults; `POST /security/login` and `/security/login/two-factor` (outcome picked by email and code, not `/__mock/fail`; `userId` equals the token `sub`, or the cookie write is refused); two-factor state keyed by `sub` for the five `/security/me/two-factor` routes plus a reset hook; the reset route with a reset hook; every required field; fake keys and codes; a per-user step-two call count.
- New `e2e/fixtures/two-factor-sign-in.ts`: per-project user (`E2E_PROJECT_NAMES`) and a real-login helper. `__test/login` sets no tokens or `amr`, so two-factor specs sign in through the login page; `TestAuthEndpoints` is unchanged.
- New W `Account/TwoFactor/TwoFactorPageHost.cs`: strict `ISecurityApi` and `ISessionCookieSync`, real `SessionTokenCache`, `SessionReplacement`, `ApiExecutor`, `ToastService`, principal with or without `amr`, module JS interop. Factories come from the Phase 1 test code.

**1. `ISecurityApi` retries** — new W `Services/ApiServicesSecurityClientTests` (real client pipeline): POST, PUT and DELETE are sent once on 500, 408 and 429; status GET still retries; timeouts 30s, 35s, 60s; turn off 204 through the real Refit client succeeds with no body, 200 captures tokens.
**2. Redaction** — `ApiServicesConfigurationTests`: `/security/...` non-problem bodies cleared; problem details kept.
**3. `BearerTokenHandler`** — both login paths: no bearer, 401 returned as is, no refresh (also near expiry); `/security/me/two-factor` unchanged.
**4. `SessionReplacement`** — new W `Account/Session/SessionReplacementTests` (cache then cookie, failed persist keeps the new cache, waits for the refresh lock). `ChangePasswordTests` must register it; `e2e/ChangePassword.spec.ts` unchanged.
**5. Login second step**
- W `Account/Login/LoginTests`: challenge shows step two without signing in; hidden fields; no `action`; no render mode; empty code makes no call; 200 sends the right request, keeps `amr`, safe return URL only; each status row; input attributes; Cancel is a link; response is `no-store`. Replaces any fail-closed test.
- New `e2e/LoginTwoFactor.spec.ts`: sign-in lands on the return URL and survives reload; Enter verifies; mode switch makes no call; recovery code works; wrong code then retry; expired challenge returns to step one; Cancel; phone layout. 500 stays in bUnit.

**6a. Status and menu** — new `TwoFactorSettingsTests` (skeleton, load error and retry, off, on, zero codes, with and without `mfa`, `[Authorize]`, `prerender: false`, title); `AccountMenuTests` (link; `Render_ShouldShowNoStaffTools_WhenUserHoldsEveryPolicy` lists hrefs and breaks); new `e2e/TwoFactor.spec.ts` (menu, anonymous redirect); `e2e/AccountMenu.spec.ts`.
**6b. Setup** — new `TwoFactorSetupTests` (password, QR with label, grouped key, app link, heading focus, status rows, dirty and Cancel clearing secrets); e2e QR, key copy, focus, phone.
**6c. Confirm and codes** — bUnit: saved checkbox gates the next step, tokens to cache and cookie, failed persist still shows codes, status rows, unknown outcome, guard, nothing secret logged. Jest `src/Neba.Website.Server/Account/TwoFactor/RecoveryCodesPanel.razor.tests.js` (copy, download file name and URL revoke, live region, refused clipboard, dispose). e2e: full turn on, copy and download, guard on link and Back, reload shows a written cookie, phone.
**6d. New codes** — new `TwoFactorProofFormTests`; warning, toggle, empty fields, panel and Done, status rows, unknown outcome; one e2e pass.
**6e. Turn off** — request fields, success, 204 leaves cache and cookie, failed persist, status rows, dirty; e2e off, reload, still signed in, no `amr`.
**7. Edit User status** — `EditUserTests` theory; `e2e/EditUser.spec.ts` and mock.
**8. Edit User reset** — `EditUserTests` (three blocked reasons, Admin on Admin enabled, outside the override block, modal and Cancel, 204 without reload and with overrides kept, failure title); `EditUser.spec.ts` under `useMockLock('users')`, mock state reset in `afterEach`.
**9. Admin edit link** — flip `UserListTests.Render_ShouldHideEditLink_ForAdminRow` and the matching `e2e/Users.spec.ts` test; e2e Admin view shows the button, blocked for a non-Admin.
**10. Gate notice** — new W `Components/TwoFactorRequiredNoticeTests` (bUnit only: no consumer).
**11. Help screenshots** — new specs under `e2e/docs-screenshots/` for the three new docs; refresh `edit-user` and `list-users`; run with `playwright.docs.config.ts`.

Per commit: `dotnet test --project tests/Neba.Website.Tests` for the touched components; Jest in a `node:24-slim` container (local `node_modules` is a Linux install); `npm run test:e2e` from commit 4 on.

### Small behaviour defaults
- A confirm 409 while two-factor is still off returns to the password step. "Unknown outcome" means no status, a 5xx, or a 2xx that cannot be read.
- Where mockup and plan copy differed, the code uses the mockup's next-code note and locked message; a turn-off 422 shows beside the field. Edit User success is a toast. Login step two drops the logo, and the email is not kept on a return to step one.
- Browser Back on the unsaved-codes view leaves the document, so the browser's own leave prompt holds it, not the app's modal: the e2e test expects that dialog. A link click shows the modal.
- The login response's `no-store` comes from ASP.NET Core antiforgery; a test asserts it, no code is added.
- Turn off with a failed cookie write shows the same warning and "Log in again" link as confirm.
- New codes with an unknown outcome: "Your new codes may not have been received. Make new recovery codes again."
- bUnit cannot tell which of two submit buttons posted, so the mode switch and Enter are browser tests.
- `TwoFactorPhoneMenu.spec.ts` and the account menu test sign in through the login page: after `__test/login`, which sets no tokens, the two-factor page's first call signs the user out.
- A 401 sends the person to sign-out by navigation, so while a field on the two-factor page is filled the unsaved-changes prompt shows first, as on other guarded pages.

### Code: Phase 2 shared test pieces and existing-test changes

The Jest test, `TwoFactorPageHost`, the mock API (two-factor routes in their own file, `mock-two-factor.ts`) and the minimum changes existing tests need. Mock users are `two-factor-on-{project}@bowlneba.com` and `two-factor-off-{project}@bowlneba.com` with `MOCK_TWO_FACTOR_PASSWORD`; code `123456` is good, `000401` expired, `000409` locked, `000429` throttled; hooks `POST /__mock/two-factor/reset?userId=` and `GET /__mock/two-factor/sign-in-code-calls?userId=`; staff 499 and 498 have two-factor on, 500 off, and specs that reset 499 or 498 need `useMockLock`.

**Still to write:** the bUnit and .NET tests in "Tests" above (including Edit User reset, which has no test and was not clicked in a browser); `e2e/fixtures/two-factor-sign-in.ts`, `LoginTwoFactor.spec.ts`, `TwoFactor.spec.ts`, the `AccountMenu` and Edit User reset specs; the docs screenshot specs (two-factor setup, login code step, Edit User reset; refresh `edit-user` and `list-users`), then add the image links to the help pages.

#### `src/Neba.Website.Server/Account/TwoFactor/RecoveryCodesPanel.razor.tests.js` (new)

```javascript
import { describe, test, expect, jest, beforeEach, afterEach } from '@jest/globals';
import { initialize, REVOKE_DELAY_MILLISECONDS } from './RecoveryCodesPanel.razor.js';

const CODES = ['AAAAA-11111', 'BBBBB-22222'];

function makeRoot() {
    const root = document.createElement('div');
    root.innerHTML = `
        <ol>${CODES.map((code) => `<li data-code> ${code} </li>`).join('')}</ol>
        <button type="button" id="copy" data-copy="Codes copied.">Copy codes</button>
        <button type="button" id="download" data-download="bowlneba-recovery-codes.txt">Download</button>
        <button type="button" id="other">Other</button>
        <span role="status" data-status></span>`;
    document.body.appendChild(root);
    return root;
}

// The clipboard answers through a promise, so the message arrives a few turns after the click.
async function click(root, id) {
    root.querySelector(`#${id}`).click();
    await Promise.resolve();
    await Promise.resolve();
}

const status = (root) => root.querySelector('[data-status]').textContent;

function readBlob(blob) {
    return new Promise((resolve) => {
        const reader = new FileReader();
        reader.onload = () => resolve(reader.result);
        reader.readAsText(blob);
    });
}

describe('RecoveryCodesPanel', () => {
    let writeText;

    beforeEach(() => {
        writeText = jest.fn(() => Promise.resolve());
        Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });
        URL.createObjectURL = jest.fn(() => 'blob:codes');
        URL.revokeObjectURL = jest.fn();
    });

    afterEach(() => {
        jest.useRealTimers();
        jest.restoreAllMocks();
        document.body.innerHTML = '';
    });

    test('copies every code on its own line and says so', async () => {
        const root = makeRoot();
        initialize(root);

        await click(root, 'copy');

        expect(writeText).toHaveBeenCalledWith(CODES.join('\n'));
        expect(status(root)).toBe('Codes copied.');
    });

    test('copies the attribute value when an element carries one', async () => {
        const root = document.createElement('div');
        root.innerHTML = '<div data-code="ABCDEFGH">ABCD EFGH</div><button id="copy" data-copy="Key copied.">Copy key</button><p data-status></p>';
        document.body.appendChild(root);
        initialize(root);

        await click(root, 'copy');

        expect(writeText).toHaveBeenCalledWith('ABCDEFGH');
        expect(status(root)).toBe('Key copied.');
    });

    test('says to select the text when the clipboard refuses', async () => {
        writeText.mockImplementation(() => Promise.reject(new Error('denied')));
        const root = makeRoot();
        initialize(root);

        await click(root, 'copy');

        expect(status(root)).toBe("Couldn't copy. Select the text instead.");
    });

    test('downloads the codes as a named text file and releases the address afterwards', async () => {
        jest.useFakeTimers();
        let downloaded;
        jest.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function () {
            downloaded = { name: this.download, href: this.href };
        });
        const root = makeRoot();
        initialize(root);

        root.querySelector('#download').dispatchEvent(new MouseEvent('click', { bubbles: true }));

        expect(downloaded).toEqual({ name: 'bowlneba-recovery-codes.txt', href: 'blob:codes' });
        expect(status(root)).toBe('Download started.');
        expect(document.querySelectorAll('a')).toHaveLength(0);
        expect(URL.revokeObjectURL).not.toHaveBeenCalled();
        jest.advanceTimersByTime(REVOKE_DELAY_MILLISECONDS);
        expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:codes');

        jest.useRealTimers();
        await expect(readBlob(URL.createObjectURL.mock.calls[0][0])).resolves.toBe(`${CODES.join('\n')}\n`);
    });

    test('ignores other clicks', async () => {
        const root = makeRoot();
        initialize(root);

        await click(root, 'other');

        expect(writeText).not.toHaveBeenCalled();
        expect(status(root)).toBe('');
    });

    test('stops listening after dispose', async () => {
        const root = makeRoot();
        const wiring = initialize(root);

        wiring.dispose();
        await click(root, 'copy');

        expect(writeText).not.toHaveBeenCalled();
    });

    test('does nothing without a root', () => {
        expect(() => initialize(null).dispose()).not.toThrow();
    });
});
```

#### `tests/Neba.Website.Tests/Account/ChangePassword/ChangePasswordTests.cs` (change)

```diff
diff --git a/tests/Neba.Website.Tests/Account/ChangePassword/ChangePasswordTests.cs b/tests/Neba.Website.Tests/Account/ChangePassword/ChangePasswordTests.cs
index 32638f23..b052bd39 100644
--- a/tests/Neba.Website.Tests/Account/ChangePassword/ChangePasswordTests.cs
+++ b/tests/Neba.Website.Tests/Account/ChangePassword/ChangePasswordTests.cs
@@ -52,6 +52,7 @@ public sealed class ChangePasswordTests : IDisposable
         _ctx.Services.AddSingleton(_mockApi.Object);
         _ctx.Services.AddSingleton(_mockCookieSync.Object);
         _ctx.Services.AddSingleton(_tokenCache);
+        _ctx.Services.AddScoped<SessionReplacement>();
         _ctx.Services.AddSingleton(sp => new ApiExecutor(mockStopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
     }
 
```

#### `tests/Neba.Website.Tests/Account/TwoFactor/TwoFactorPageHost.cs` (new)

```csharp
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.Account.TwoFactor;

/// <summary>
/// The bUnit host for two-factor sign-in: strict Security API and cookie sync, the real token cache and session
/// replacement, and a signed-in user whose session did or did not use a code.
/// </summary>
internal sealed class TwoFactorPageHost : IDisposable
{
    public const string Email = "dana@bowlneba.com";

    private const string ModulePath = "./Account/TwoFactor/RecoveryCodesPanel.razor.js";

    public TwoFactorPageHost(bool signedInWithCode = false)
    {
        Ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        Module = Ctx.JSInterop.SetupModule(ModulePath);
        Wiring = Module.SetupModule(invocation => invocation.Identifier == "initialize");

        List<Claim> claims = [new(ClaimTypes.Email, Email)];

        if (signedInWithCode)
        {
            claims.Add(new Claim(AuthenticationMethods.ClaimType, AuthenticationMethods.MultiFactor));
        }

        Auth = Ctx.AddAuthorization();
        Auth.SetAuthorized("dana").SetClaims([.. claims]);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(CookieSync.Object);
        Ctx.Services.AddSingleton(TokenCache);
        Ctx.Services.AddScoped<SessionReplacement>();
        Ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        Ctx.Services.AddSingleton<ToastService>();
    }

    public BunitContext Ctx { get; } = new();

    public BunitAuthorizationContext Auth { get; }

    public Mock<ISecurityApi> Api { get; } = new(MockBehavior.Strict);

    public Mock<ISessionCookieSync> CookieSync { get; } = new(MockBehavior.Strict);

    public SessionTokenCache TokenCache { get; } = new();

    /// <summary>The copy and download module.</summary>
    public BunitJSModuleInterop Module { get; }

    /// <summary>What the module's initialize returns.</summary>
    public BunitJSModuleInterop Wiring { get; }

    public ApiResponses Responses { get; } = new();

    public void Dispose()
    {
        Ctx.Dispose();
        Responses.Dispose();
    }
}
```

#### `tests/Neba.Website.Tests/Layout/AccountMenuTests.cs` (change)

```diff
diff --git a/tests/Neba.Website.Tests/Layout/AccountMenuTests.cs b/tests/Neba.Website.Tests/Layout/AccountMenuTests.cs
index 553f9fab..7a99e360 100644
--- a/tests/Neba.Website.Tests/Layout/AccountMenuTests.cs
+++ b/tests/Neba.Website.Tests/Layout/AccountMenuTests.cs
@@ -146,7 +146,7 @@ public sealed class AccountMenuTests : IDisposable
 
         // Assert
         cut.FindAll("a.account-dropdown-link").Select(link => link.GetAttribute("href"))
-            .ShouldBe(["/management", "/account/change-password", "/account/logout"]);
+            .ShouldBe(["/management", "/account/change-password", "/account/two-factor", "/account/logout"]);
         cut.FindAll("button.account-dropdown-link").ShouldNotContain(button => button.TextContent == "Clear Cache");
     }
 
```

#### `tests/Neba.Website.Tests/Management/Users/UserListTests.cs` (change)

```diff
diff --git a/tests/Neba.Website.Tests/Management/Users/UserListTests.cs b/tests/Neba.Website.Tests/Management/Users/UserListTests.cs
index 71767e81..5dcf75c4 100644
--- a/tests/Neba.Website.Tests/Management/Users/UserListTests.cs
+++ b/tests/Neba.Website.Tests/Management/Users/UserListTests.cs
@@ -544,18 +544,19 @@ public sealed class UserListTests : IDisposable
         cut.FindAll("a.users-edit-link").ShouldBeEmpty();
     }
 
-    [Fact(DisplayName = "Should hide the edit link on an Admin row")]
-    public void Render_ShouldHideEditLink_ForAdminRow()
+    [Fact(DisplayName = "Should show the edit link on an Admin row")]
+    public void Render_ShouldShowEditLink_ForAdminRow()
     {
         // Arrange
         _authContext.SetPolicies(Permissions.GetUsers.PolicyName, Permissions.EditUser.PolicyName);
-        SetupSuccessResponse([UserSummaryResponseFactory.Create(roles: ["Admin"])], totalItems: 1);
+        var user = UserSummaryResponseFactory.Create(roles: ["Admin"]);
+        SetupSuccessResponse([user], totalItems: 1);
 
         // Act
         var cut = _ctx.Render<UserListPage>();
 
         // Assert
-        cut.FindAll("a.users-edit-link").ShouldBeEmpty();
+        cut.Find("a.users-edit-link").GetAttribute("href").ShouldBe("/management/users/" + user.UserId + "/edit");
     }
 
     // ── Create ───────────────────────────────────────────────────────────────
```

#### `tests/e2e/Users.spec.ts` (change)

```diff
diff --git a/tests/e2e/Users.spec.ts b/tests/e2e/Users.spec.ts
index 9ea67c3a..82faaec8 100644
--- a/tests/e2e/Users.spec.ts
+++ b/tests/e2e/Users.spec.ts
@@ -182,7 +182,7 @@ test.describe('Users page (authenticated)', () => {
 test.describe('Users page (EditUser)', () => {
   test.use({ viewport: { width: 1200, height: 800 } });
 
-  test('shows an edit link per non-Admin user and none on an Admin row', async ({ page }) => {
+  test('shows an edit link on every row, an Admin row included', async ({ page }) => {
     await page.request.post('/__test/login?permissions=System.GetUsers,System.EditUser');
 
     await page.goto('/management/users');
@@ -190,7 +190,7 @@ test.describe('Users page (EditUser)', () => {
 
     await expect(page.getByRole('link', { name: 'Edit webmaster@bowlneba.com' })).toBeVisible();
     await expect(page.getByRole('link', { name: 'Edit invited.staff@bowlneba.com' })).toBeVisible();
-    await expect(page.getByRole('link', { name: 'Edit admin@bowlneba.com' })).toHaveCount(0);
+    await expect(page.getByRole('link', { name: 'Edit admin@bowlneba.com' })).toBeVisible();
   });
 
   test('hides the edit links without the EditUser permission', async ({ page }) => {
```

#### `tests/e2e/mock-api/mock-api-server.ts` (change)

```diff
diff --git a/tests/e2e/mock-api/mock-api-server.ts b/tests/e2e/mock-api/mock-api-server.ts
index 7d30460a..a64c6f3d 100644
--- a/tests/e2e/mock-api/mock-api-server.ts
+++ b/tests/e2e/mock-api/mock-api-server.ts
@@ -10,9 +10,11 @@ import { createServer, IncomingMessage, ServerResponse } from 'node:http';
 
 import { handleAddressRequest, resolveAddressGetRoute } from './mock-addresses';
 import { E2E_PROJECT_NAMES } from './mock-projects';
+import { handleTwoFactorRequest, mockStaffTwoFactorEnabled } from './mock-two-factor';
 
 export { E2E_PROJECT_NAMES };
 export * from './mock-addresses';
+export * from './mock-two-factor';
 
 const MOCK_TOURNAMENT_RULES_HTML = `
 <h1>NEBA Tournament Rules</h1>
@@ -60,9 +62,16 @@ function readRequestBody(req: IncomingMessage): Promise<string> {
 }
 
 // An unsigned JWT with a far-future "exp", so the website's token-expiry check treats it as fresh.
-function mockJwt(): string {
+function mockJwt({
+  sub = '01JX0000000000000000000001',
+  amr,
+  roles,
+  exp = 4102444800,
+}: { sub?: string; amr?: string[]; roles?: string[]; exp?: number } = {}): string {
   const encode = (value: object) => Buffer.from(JSON.stringify(value)).toString('base64url');
-  return `${encode({ alg: 'none', typ: 'JWT' })}.${encode({ sub: '01JX0000000000000000000001', exp: 4102444800 })}.mock`;
+  // JSON.stringify leaves out the claims that are not given. The role claim has the long name the API writes.
+  const claims = { sub, exp, amr, 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role': roles };
+  return `${encode({ alg: 'none', typ: 'JWT' })}.${encode(claims)}.mock`;
 }
 
 function sendJsonResponse(res: ServerResponse, data: unknown, statusCode = 200): void {
@@ -3011,7 +3020,15 @@ function resolveUserDetailRoute(pathname: string): object | null {
   const userId = pathname.slice('/security/users/'.length);
   const user = MOCK_USERS.items.find((candidate) => candidate.userId === userId);
 
-  return user ? { ...user, addedPermissions: [], removedPermissions: [], version: 'mock-user-version' } : null;
+  return user
+    ? {
+        ...user,
+        addedPermissions: [],
+        removedPermissions: [],
+        twoFactorEnabled: mockStaffTwoFactorEnabled(userId),
+        version: 'mock-user-version',
+      }
+    : null;
 }
 
 // Mirrors ListUsersQueryHandler's search and emailConfirmed filter, and GetUserCountsQueryHandler.
@@ -3160,6 +3177,15 @@ async function handleRequest(req: IncomingMessage, res: ServerResponse): Promise
   });
   if (handled) return;
 
+  const handledTwoFactor = await handleTwoFactorRequest(req, res, requestUrl, {
+    readBody: readRequestBody,
+    sendJson: sendJsonResponse,
+    sendOverride: sendMockOverrideErrorIfSet,
+    record: (key, body) => lastRequestBodies.set(key, body),
+    jwt: mockJwt,
+  });
+  if (handledTwoFactor) return;
+
   if (req.method === 'POST' && pathname === '/news') {
     if (sendMockOverrideErrorIfSet(res, pathname)) return;
 
```

#### `tests/e2e/mock-api/mock-two-factor.ts` (new)

```typescript
import type { IncomingMessage, ServerResponse } from 'node:http';

import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

// Two-factor sign-in (#87). State is kept per user, keyed by the token's "sub", and every project has its own users.
// A login's outcome is picked by the email, password and code sent, never by /__mock/fail: that is keyed by path alone,
// and every project signs in through the same path. Every key, code and token here is made up.

export type MockTwoFactorKind = 'on' | 'off';

export const MOCK_TWO_FACTOR_PASSWORD = 'Passw0rd!Mock';
export const MOCK_TWO_FACTOR_APP_CODE = '123456';
export const MOCK_TWO_FACTOR_LOCKED_CODE = '000409';
export const MOCK_TWO_FACTOR_EXPIRED_CODE = '000401';
export const MOCK_TWO_FACTOR_THROTTLED_CODE = '000429';
export const MOCK_TWO_FACTOR_SHARED_KEY = 'JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP';
export const MOCK_TWO_FACTOR_RECOVERY_CODES = [
  'MOCK1-AAAAA', 'MOCK2-BBBBB', 'MOCK3-CCCCC', 'MOCK4-DDDDD', 'MOCK5-EEEEE',
  'MOCK6-FFFFF', 'MOCK7-GGGGG', 'MOCK8-HHHHH', 'MOCK9-JJJJJ', 'MOCKX-KKKKK',
];

export function mockTwoFactorEmail(kind: MockTwoFactorKind, projectName: string): string {
  return `two-factor-${kind}-${projectName}@bowlneba.com`;
}

export function mockTwoFactorUserId(kind: MockTwoFactorKind, projectName: string): string {
  return `01JX00000000000000000007${e2eProjectIndex(projectName)}${kind === 'on' ? 1 : 0}`;
}

interface TwoFactorUser {
  userId: string;
  email: string;
  enabled: boolean;
  pendingKey: boolean;
  recoveryCodesRemaining: number;
  signInCodeCalls: number;
}

const users = new Map<string, TwoFactorUser>();

// An empty userId restores every user.
function resetUsers(userId: string | null): void {
  for (const projectName of E2E_PROJECT_NAMES) {
    for (const kind of ['on', 'off'] as const) {
      const id = mockTwoFactorUserId(kind, projectName);
      if (userId && userId !== id) continue;

      users.set(id, {
        userId: id,
        email: mockTwoFactorEmail(kind, projectName),
        enabled: kind === 'on',
        pendingKey: false,
        recoveryCodesRemaining: kind === 'on' ? 10 : 0,
        signInCodeCalls: 0,
      });
    }
  }
}

resetUsers(null);

// Staff users in MOCK_USERS whose two-factor sign-in is on, until a reset.
const STAFF_WITH_TWO_FACTOR = ['01JX0000000000000000000499', '01JX0000000000000000000498'];
const resetStaff = new Set<string>();

export function mockStaffTwoFactorEnabled(userId: string): boolean {
  return STAFF_WITH_TWO_FACTOR.includes(userId) && !resetStaff.has(userId);
}

const PASSWORD_ONLY = ['pwd'];
const WITH_CODE = ['pwd', 'otp', 'mfa'];

// The website keeps its cookie's tokens unless a new pair expires later, so each pair must outlive the one before.
let issued = 0;

export interface MockTwoFactorDeps {
  readBody: (req: IncomingMessage) => Promise<string>;
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  sendOverride: (res: ServerResponse, pathname: string) => boolean;
  record: (key: string, body: string) => void;
  jwt: (claims: { sub?: string; amr?: string[]; exp?: number }) => string;
}

interface Exchange {
  req: IncomingMessage;
  res: ServerResponse;
  deps: MockTwoFactorDeps;
}

interface Proof {
  password?: string;
  code?: string;
  isRecoveryCode?: boolean;
}

function session(exchange: Exchange, user: TwoFactorUser, amr: string[]) {
  issued += 1;

  return {
    accessToken: exchange.deps.jwt({ sub: user.userId, amr, exp: 4102444800 + issued }),
    refreshToken: `mock-refresh-token-${user.userId}-${issued}`,
    expiresAt: '2099-01-01T00:00:00+00:00',
    userId: user.userId,
    email: user.email,
  };
}

function sendProblem(exchange: Exchange, status: number, name: string, reason: string): void {
  exchange.res.writeHead(status, { 'Content-Type': 'application/problem+json' });
  exchange.res.end(JSON.stringify({ status, errors: [{ name, reason }] }));
}

function sendEmpty(res: ServerResponse, status: number): void {
  res.writeHead(status);
  res.end();
}

function readClaims(req: IncomingMessage): { sub?: string; amr?: string[] } {
  const payload = req.headers.authorization?.split('.')[1];
  return payload ? JSON.parse(Buffer.from(payload, 'base64url').toString()) : {};
}

function bare(code: string): string {
  return code.replace(/[\s-]/g, '');
}

function isValidCode(proof: Proof): boolean {
  // Like the API, spaces and hyphens don't count.
  const code = bare(proof.code ?? '');

  return proof.isRecoveryCode
    ? MOCK_TWO_FACTOR_RECOVERY_CODES.some((candidate) => bare(candidate) === code.toUpperCase())
    : code === MOCK_TWO_FACTOR_APP_CODE;
}

const WRONG_CODE = 'That code is incorrect or has already been used.';

function refusedPassword(exchange: Exchange, password: string | undefined): boolean {
  if (password === MOCK_TWO_FACTOR_PASSWORD) return false;

  sendProblem(exchange, 422, 'password', 'Password is incorrect.');
  return true;
}

function refusedProof(exchange: Exchange, proof: Proof): boolean {
  if (refusedPassword(exchange, proof.password)) return true;
  if (isValidCode(proof)) return false;

  sendProblem(exchange, 422, 'code', WRONG_CODE);
  return true;
}

async function handleLogin(exchange: Exchange): Promise<void> {
  const body = JSON.parse(await exchange.deps.readBody(exchange.req)) as { email: string; password: string };
  const user = [...users.values()].find((candidate) => candidate.email === body.email);

  if (!user || body.password !== MOCK_TWO_FACTOR_PASSWORD) {
    sendEmpty(exchange.res, 401);
    return;
  }

  exchange.deps.sendJson(
    exchange.res,
    user.enabled
      ? { userId: user.userId, twoFactorChallenge: `mock-challenge-${user.userId}` }
      : session(exchange, user, PASSWORD_ONLY),
  );
}

async function handleCodeSignIn(exchange: Exchange): Promise<void> {
  const body = JSON.parse(await exchange.deps.readBody(exchange.req)) as Proof & { userId: string; challenge: string };
  const user = users.get(body.userId);
  if (user) user.signInCodeCalls += 1;

  if (!user?.enabled || body.challenge !== `mock-challenge-${body.userId}` || body.code === MOCK_TWO_FACTOR_EXPIRED_CODE) {
    sendEmpty(exchange.res, 401);
  } else if (body.code === MOCK_TWO_FACTOR_LOCKED_CODE) {
    sendProblem(exchange, 409, 'generalErrors', 'Too many incorrect attempts. Try again in a few minutes.');
  } else if (body.code === MOCK_TWO_FACTOR_THROTTLED_CODE) {
    sendEmpty(exchange.res, 429);
  } else if (!isValidCode(body)) {
    sendProblem(exchange, 422, 'code', WRONG_CODE);
  } else {
    if (body.isRecoveryCode) user.recoveryCodesRemaining = Math.max(0, user.recoveryCodesRemaining - 1);
    exchange.deps.sendJson(exchange.res, session(exchange, user, WITH_CODE));
  }
}

async function handleStartSetup(exchange: Exchange, user: TwoFactorUser): Promise<void> {
  const { password } = JSON.parse(await exchange.deps.readBody(exchange.req)) as Proof;
  if (refusedPassword(exchange, password)) return;

  if (user.enabled) {
    sendProblem(exchange, 409, 'generalErrors', 'Two-factor sign-in is already on.');
    return;
  }

  user.pendingKey = true;
  exchange.deps.sendJson(exchange.res, {
    sharedKey: MOCK_TWO_FACTOR_SHARED_KEY,
    authenticatorUri: `otpauth://totp/BowlNEBA:${encodeURIComponent(user.email)}?secret=${MOCK_TWO_FACTOR_SHARED_KEY}&issuer=BowlNEBA&digits=6`,
  });
}

async function handleConfirm(exchange: Exchange, user: TwoFactorUser): Promise<void> {
  const { code } = JSON.parse(await exchange.deps.readBody(exchange.req)) as Proof;

  if (user.enabled) {
    sendProblem(exchange, 409, 'generalErrors', 'Two-factor sign-in is already on.');
  } else if (!user.pendingKey) {
    sendProblem(exchange, 409, 'generalErrors', 'Start turning two-factor sign-in on before entering a code.');
  } else if (!isValidCode({ code })) {
    sendProblem(exchange, 422, 'code', WRONG_CODE);
  } else {
    Object.assign(user, { enabled: true, pendingKey: false, recoveryCodesRemaining: MOCK_TWO_FACTOR_RECOVERY_CODES.length });
    exchange.deps.sendJson(exchange.res, { recoveryCodes: MOCK_TWO_FACTOR_RECOVERY_CODES, ...session(exchange, user, PASSWORD_ONLY) });
  }
}

async function handleReplaceCodes(exchange: Exchange, user: TwoFactorUser): Promise<void> {
  const proof = JSON.parse(await exchange.deps.readBody(exchange.req)) as Proof;

  if (!user.enabled) {
    sendProblem(exchange, 409, 'generalErrors', 'Two-factor sign-in is not on.');
    return;
  }

  if (refusedProof(exchange, proof)) return;

  user.recoveryCodesRemaining = MOCK_TWO_FACTOR_RECOVERY_CODES.length;
  exchange.deps.sendJson(exchange.res, {
    recoveryCodes: MOCK_TWO_FACTOR_RECOVERY_CODES,
    ...session(exchange, user, readClaims(exchange.req).amr ?? PASSWORD_ONLY),
  });
}

async function handleTurnOff(exchange: Exchange, user: TwoFactorUser): Promise<void> {
  const proof = JSON.parse(await exchange.deps.readBody(exchange.req)) as Proof;

  // Already off: nothing changes and no tokens come back.
  if (!user.enabled) {
    sendEmpty(exchange.res, 204);
    return;
  }

  if (refusedProof(exchange, proof)) return;

  Object.assign(user, { enabled: false, pendingKey: false, recoveryCodesRemaining: 0 });
  exchange.deps.sendJson(exchange.res, session(exchange, user, PASSWORD_ONLY));
}

const OWN_ROUTES: Record<string, (exchange: Exchange, user: TwoFactorUser) => Promise<void> | void> = {
  'GET /security/me/two-factor': (exchange, user) =>
    exchange.deps.sendJson(exchange.res, { isEnabled: user.enabled, recoveryCodesRemaining: user.recoveryCodesRemaining }),
  'POST /security/me/two-factor/authenticator-key': handleStartSetup,
  'PUT /security/me/two-factor': handleConfirm,
  'POST /security/me/two-factor/recovery-codes': handleReplaceCodes,
  'DELETE /security/me/two-factor': handleTurnOff,
};

const STAFF_RESET_PATH = /^\/security\/users\/([^/]+)\/two-factor$/;

function handleHook(exchange: Exchange, route: string, userId: string | null): boolean {
  if (route === 'POST /__mock/two-factor/reset') {
    resetUsers(userId);
    if (userId) resetStaff.delete(userId);
    else resetStaff.clear();
    sendEmpty(exchange.res, 204);
    return true;
  }

  if (route === 'GET /__mock/two-factor/sign-in-code-calls') {
    exchange.deps.sendJson(exchange.res, { count: users.get(userId ?? '')?.signInCodeCalls ?? 0 });
    return true;
  }

  return false;
}

export async function handleTwoFactorRequest(
  req: IncomingMessage,
  res: ServerResponse,
  requestUrl: URL,
  deps: MockTwoFactorDeps,
): Promise<boolean> {
  const exchange = { req, res, deps };
  const pathname = requestUrl.pathname;
  const route = `${req.method} ${pathname}`;

  if (handleHook(exchange, route, requestUrl.searchParams.get('userId'))) return true;

  if (route === 'POST /security/login') {
    await handleLogin(exchange);
    return true;
  }

  if (route === 'POST /security/login/two-factor') {
    await handleCodeSignIn(exchange);
    return true;
  }

  const staffReset = STAFF_RESET_PATH.exec(pathname);

  if (req.method === 'DELETE' && staffReset) {
    if (deps.sendOverride(res, pathname)) return true;

    deps.record(route, '');
    resetStaff.add(staffReset[1]);
    sendEmpty(res, 204);
    return true;
  }

  const handler = OWN_ROUTES[route];
  if (!handler) return false;

  const user = users.get(readClaims(req).sub ?? '');

  if (user) await handler(exchange, user);
  else sendEmpty(res, 401);

  return true;
}
```

### Not checked
The Edit User reset in a browser; the gate notice in a browser; dark mode beyond forcing the `.dark` class (secondary buttons looked low-contrast in one WebKit screenshot: check); scanning the QR code with a real authenticator and opening the `otpauth` link on a real phone; screen readers; anything against the real API; the full e2e suite; vulnerability status of the QR package.

Where these show up: Edit User reset in a browser (commit 26); gate notice (bUnit only in commit 28, no page uses it yet); full e2e suite (after commit 30); QR package vulnerability status (commit 24, `dotnet list package --vulnerable`). Dark mode, a real authenticator scan, the `otpauth` link on a real phone, screen readers and a run against the real API need a person: list them in the pull request.

## Commit plan

Rules for every commit:

- Subject as written below. The message ends with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- Commit when `dotnet build Neba.Website.slnx` has no warnings and the commit's tests pass. Each commit holds its code and its tests, including the new tests listed under each phase's "Tests".
- Some code blocks and test blocks span several commits. Take only the hunks, members, factories, mock routes and `SecurityApiHost` lines the commit needs. A shared factory or test helper lands in the first commit that uses it.
- Only commit 1, all Phase 1 code together and all code together have been built and tested. The split points in between have not: if a commit does not build, move the smallest missing piece into it from a later commit.
- Never commit `sixlabors.lic`.

The plan and mockups get their own commit ahead of commit 1. Before commit 1: bring the branch up to `origin/release/v1.5.0` (`git fetch`, then `git merge origin/release/v1.5.0`). It is one commit past `af05c38b`; every code block in this plan still applies to it (checked 2026-12-04, release head `90941a15`). The pull request targets `release/v1.5.0`; `<Version>` is already `1.5.0`.

Short names: **API** = `src/Neba.Api`, **Contracts** = `src/Neba.Api.Contracts/Security`, **Web** = `src/Neba.Website.Server`, **TF** = `Security/TwoFactor`.

### Phase 1: API

| # | Subject | Files | Why | Tests to pass |
| --- | --- | --- | --- | --- |
| 1 | Fix rate limits on forgot password and bowler search | `RequireOwnRateLimiting` and its `using` from `RateLimitingConfiguration.cs`; `ForgotPasswordEndpoint.cs`; `SearchBowlersEndpoint.cs`; `RateLimitedEndpointHost.cs` and two rate-limit test files | Both routes run under the looser `public` limit today. The two-factor limit needs the same helper | `RateLimiting/` |
| 2 | Add the key for authenticator secrets | `AuthenticatorSecrets.cs`, `EncryptionConfiguration.cs`, `appsettings.Development.json` (fresh local keys), `AppHost.cs`, `bowlerpii-key.bicep` to `pii-key.bicep`, `cd.yml`, `staging.yml`, `hotfix.yml`, `check-hash-key.sh` and `.test.sh`, `aspire-deploy.md`; `EncryptionConfigurationTests`, `InfrastructureConfigurationTests`, `PiiVaultAccessTests` | Authenticator keys and recovery codes need their own key and hash key in every environment | `bash .github/scripts/check-hash-key.test.sh`; encryption, infrastructure and AppHost tests |
| 3 | Record how each session signed in | `AuthenticationMethods.cs`, `ClaimsPrincipalPermissionExtensions.cs`, `SessionAuthenticationMethods.cs`, `StoredRefreshToken.cs`, `RefreshTokenStore.cs`, `IJwtTokenService.cs`, `JwtTokenService.cs`, `CallerClaimsExtensions.cs`; methods hunks in the login, refresh and change-password files; `StoredRefreshTokenFactory`, `TestAccessTokenFactory` | Tokens and refresh records must carry `amr` before anything can require it | `Component=Security` |
| 4 | Add the two-factor permission policy | `MfaRequirement.cs`, `MfaAuthorizationHandler.cs`, `PermissionPolicyProvider.cs`, `Permission.cs`; handler registration in API `SecurityConfiguration.cs`; Web `AccountConfiguration.cs`, `SecurityClaimsBuilder.cs`; `MfaGateApiHost`, `MfaGatedEndpoint` and gate tests | The gate #298, #299 and #301 will apply | `Component=Security`; website account tests |
| 5 | Accept the website cookie only for background jobs | `SelectAuthenticationScheme` hunks in `SecurityConfiguration.cs`; cookie tests on `MfaGateApiHost` | A cookie outlives a revoked session, so it must not pass the gate | `Component=Security` |
| 6 | Encrypt authenticator keys and refuse reused codes | `EncryptedTwoFactorUserStore.cs`, `TwoFactorTokens.cs`, `SingleUseAuthenticatorTokenProvider.cs`, `SignInChallengeTokenProvider.cs`, `TwoFactorIdentityConfiguration.cs`, `.AddTwoFactorSignIn()` in `SecurityConfiguration.cs`; `SecurityDbContextFixture`, `TestAuthenticatorSecrets`, `AuthenticatorCodeFactory`, secrets lines in `SecurityApiHost`, `ClearCacheEndpointDevelopmentAuthorizationTests`; store and provider tests | Identity's own store keeps these in plain text and accepts a code twice | All `Neba.Api.Tests` |
| 7 | Add two-factor emails | Five files in `Security/Emails/`, `TwoFactorNotifier.cs` and its registration; email and notifier tests | Every later change sends one | `Component=Security` |
| 8 | Add shared two-factor checks | TF `IdentityResultExtensions.cs`, `LockedUserTransaction.cs`, `SecondFactorVerifier.cs`, `SessionStarter.cs`, `TwoFactorErrors.cs`, `TwoFactorRequestRules.cs`, `TwoFactorResultSender.cs`, their registrations; `TwoFactorUserSeeder`; transaction and verifier tests | One place counts failures and locks the user | `Component=Security` |
| 9 | Reset the failed count after a password change | Failed-count hunk and log message in `ChangePasswordCommandHandler.cs`; its tests | Identity stops resetting it on a password check once two-factor is on | `Component=Security` |
| 10 | Ask two-factor users for a code at sign-in | TF `SignInWithTwoFactor/`; its contracts, `LoginResponse.cs`, `ISecurityApi.cs` method; challenge hunks in the login files; `SecurityMetrics.cs`; two-factor rate limit and `appsettings.json`; Web `Login.razor` (fail-closed version) and `LoginTests`; redaction, rate-limit and host tests | The second sign-in step. The website changes with it because the tokens become optional | All `Neba.Api.Tests` and `Neba.Website.Tests` |
| 11 | Show a user their two-factor status | TF `GetTwoFactorStatus/`, contract, `ISecurityApi.cs` method; tests | First read of the new page | `Component=Security` |
| 12 | Let a user turn two-factor on | TF `StartTwoFactorSetup/`, `ConfirmTwoFactorSetup/`, contracts, `ISecurityApi.cs` methods; tests | Open to every signed-in user | `Component=Security` |
| 13 | Let a user make new recovery codes | TF `ReplaceRecoveryCodes/`, contracts, method; tests | Codes run out or get lost | `Component=Security` |
| 14 | Let a user turn two-factor off | TF `TurnOffTwoFactor/`, `TwoFactorRemover.cs` and registration, contracts, method; tests | Own-account removal | `Component=Security` |
| 15 | Show whether a user has two-factor on | The four `GetUser` files, `UserDetailResponse.cs`, user-detail factories, `resolveUserDetailRoute` in `mock-api-server.ts`; tests | Staff need to see it before a reset. The mock must change in the same commit | `Component=Security`; `Neba.Website.Tests`; `tests/e2e/EditUser.spec.ts` |
| 16 | Let staff reset a user's two-factor | TF `ResetTwoFactor/`, request contract, method; authorization and handler tests | Recovery when a phone and codes are both gone | `Component=Security` |
| 17 | Document the two-factor policy and terms | `docs/policies/README.md` (Phase 1 hunk), `docs/policies/mfa-permission.md`, `docs/ubiquitous-language.md` | Policy docs and terms match the code | Review only |

After commit 17: full unit and integration run.

### Phase 2: UI

From commit 21 on, also run the touched Playwright specs. Run Jest in a `node:24-slim` container.

| # | Subject | Files | Why | Tests to pass |
| --- | --- | --- | --- | --- |
| 18 | Stop retrying security writes from the website | Retry and timeout hunks in Web `ApiServicesConfiguration.cs`; `ApiServicesSecurityClientTests` | A resend can spend a code or count a failure twice | `Neba.Website.Tests` |
| 19 | Redact security response bodies | Redactor hunk in `ApiServicesConfiguration.cs`; `ApiServicesConfigurationTests` | Bodies now carry keys and recovery codes | `Neba.Website.Tests` |
| 20 | Send login calls without the signed-in token | `BearerTokenHandler.cs`; tests | A 401 would resend and count a password twice | `Neba.Website.Tests` |
| 21 | Share the session replacement step | `SessionReplacement.cs` and registration, `ChangePassword.razor`, `ChangePasswordTests`, `SessionReplacementTests` | The new page replaces tokens the same way | `Neba.Website.Tests`; `ChangePassword.spec.ts` |
| 22 | Add the code step to the login page | `Login.razor`, `TwoFactorFormModel.cs`, `LoginTests`; `neba_theme.css` (the login step uses its classes); login routes (`mock-two-factor.ts`) and `mockJwt` in the mock; `fixtures/two-factor-sign-in.ts`, `LoginTwoFactor.spec.ts` | Replaces the fail-closed message from commit 10 | `Neba.Website.Tests`; `LoginTwoFactor.spec.ts` |
| 23 | Add the recovery codes panel | `RecoveryCodesPanel.razor`, `.css`, `.js`, `.tests.js`; bUnit tests | Used by both turning on and new codes | `Neba.Website.Tests`; Jest |
| 24 | Add the Two-Factor Sign-In page | `TwoFactorSettings.razor` and `.css`, `TwoFactorSetup.razor` and `.css`, `TwoFactorProofForm.razor`, `AccountMenu.razor`, `Directory.Packages.props`, `.csproj`; `TwoFactorPageHost`, page, setup, proof-form and menu tests; own two-factor routes in `mock-two-factor.ts`; `TwoFactor.spec.ts`, `AccountMenu.spec.ts` | One page with four tasks. One commit because the page file holds all four | `Neba.Website.Tests`; both specs |
| 25 | Show two-factor status on Edit User | Status hunk in `EditUser.razor`; staff status in `mock-two-factor.ts`; tests and spec | Read before reset | `EditUserTests`; `EditUser.spec.ts` |
| 26 | Let staff reset two-factor from Edit User | Reset hunks in `EditUser.razor`, and `.css`; reset route and hook in the mock; tests and spec | Screen for commit 16 | `EditUserTests`; `EditUser.spec.ts` |
| 27 | Let Admins open an Admin's record | `UserList.razor`, `UserListTests`, `Users.spec.ts` | Without the link no Admin can reach another Admin's reset | `UserListTests`; `Users.spec.ts` |
| 28 | Add the notice for actions that need two-factor | `TwoFactorRequiredNotice.razor` and `.css`; bUnit tests | #298, #299 and #301 will show it | `Neba.Website.Tests` |
| 29 | Add two-factor help pages | Help diffs and new pages, `docs/policies/README.md` (Phase 2 hunk), screenshot specs and images | Every user-facing change needs help text | `playwright.docs.config.ts` specs |
| 30 | Add account links to the phone menu | `NavMenu.razor`, `NavMenuTests`, `TwoFactorPhoneMenu.spec.ts`, the two phone help lines | Phones hide the account menu | `Neba.Website.Tests`; `TwoFactorPhoneMenu.spec.ts` |

After commit 30: `dotnet test --filter-trait "Category=Unit"`, `dotnet test --filter-trait "Category=Integration"`, Jest and `npm run test:e2e`.
