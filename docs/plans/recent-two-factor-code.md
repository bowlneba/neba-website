# Recent two-factor code for sensitive actions

Issue #328. An action behind the two-factor gate needs a code entered in the last 15 minutes. When the code is older or missing, the page asks for one without a new sign-in, then runs the action and keeps the person where they were.

## Implementing this plan

**Read first, in this order:** this section; "Decisions locked in during scoping" (including "Defaults taken" and the confirmed UI flow); "## Commit plan"; then only the Phase 1 and Phase 2 sections the current commit needs (the map below). Do not read the whole file. It is about 1,300 lines and most of it is code for commits you are not on.

**Precedence when two parts disagree:** decisions first, then the notes under each phase ("Not checked"), then the code drafts, then the source ticket (#328 and its "Tech lead notes" comment) and the docs. The repo wins over the plan on any name that does not match: fix the plan when you find one.

**State of the drafts.** The code was written against the repo as read on 2026-12-11 and never compiled. Names were checked by reading the files they live in; the riskiest ones are listed under "Not checked" in each phase. Nothing is blocked on an outside decision. Commit 8 changes the API's gate registration, so the existing `MfaGateAuthorizationTests` need a fresh time on their two-factor tokens in that same commit. Commits 12 to 16 need commit 10's Contracts (`VerifyTwoFactorCodeRequest`, `ISecurityApi.VerifyTwoFactorCodeAsync`).

**For each commit, in order:**

1. Read its entry in "## Commit plan" and the sections the map names.
2. Make the changes yourself in this session. Spawn no subagents.
3. Build and run only that commit's tests. From the repo root: `dotnet build`, then `dotnet test --filter-trait "Component=<trait>"` for each trait the commit's tests carry (`Api.Contracts` for commit 2; `Security` for commits 3 to 10; `Website.Services` for 12; `Website.Account.TwoFactorCodeField`, `Website.Account.TwoFactor.TwoFactorProofForm` and the existing two-factor traits for 13; `Website.Account.TwoFactorRequiredNotice` for 14; `Website.Account.RecentCodeGate` for 15). Read the trait of an existing test file before you copy it (the `[Component(...)]` line). A project with zero matching tests exits with code 8: look at each project's summary line, not only the overall exit code. For commits 13 and 16 also run the two-factor e2e specs: `npm run test:e2e -- TwoFactor.spec.ts LoginTwoFactor.spec.ts`.
4. Show failures, not whole logs. Fix them. If the code drifted from the plan, update the plan's section and the commit entry in the same commit.
5. Stage the commit's files by name (never `git add -A`). Commit with the entry's subject, a short body that says why, and the trailer `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
6. Tick the box in "Progress" below (in the next commit if it would otherwise need its own).

**Before you start.** CLAUDE.md applies in full: strict mocks, `[UnitTest]` or `[IntegrationTest]` and `[Component]` traits, `DisplayName` on every Fact and Theory, `// Arrange`, `// Act`, `// Assert`, Shouldly only, factories from `Neba.TestFactory`, `FakeLogger<T>` or `NullLogger<T>.Instance` and never a mocked `ILogger`. Read `.github/instructions/pull-request-review.instructions.md` and `docs/learnings/testing.md` once.

**Do not:**

- Spawn subagents. They drafted this plan; they do not build it.
- Add a second authorization policy, a new permission, a new role, or a setting for the 15 minutes. The window is an API constant.
- Decide whether a code is recent anywhere in the website, from claims or otherwise. The API decides. Do not use `MfaPolicyName` on a website page to judge recency.
- Log, store or echo the code (not in logs, metrics, exceptions, markup or component state after the call).
- Renew the security stamp in the new endpoint.
- Wire any real endpoint or page to the gate, add a Playwright spec, or add a test-only endpoint to `src/` (the test-only gated endpoint stays in the test project). Device memory (#327) and per-action time limits are out of scope.
- Create a migration. The time lives in the existing refresh-token JSON.
- Change `TwoFactorProofForm`'s look or behavior in commit 13.

**Before specific commits:**

- Commit 4: grep for every `CreateTokenPair(` and `StoreAsync(` caller, including tests, before building. The parameter is required, so a missed caller fails the build. Good.
- Commit 9: if the integration test shows the coded 403 never comes out (FastEndpoints may bypass `IAuthorizationMiddlewareResultHandler`), stop. Revise Phase 1's "The gate" section with the user, because the fallback (a hook on the gated endpoints) changes the plan.
- Commit 10: the 429 integration test also proves `ClaimTypes.NameIdentifier` resolves on the API's JWT principal. If it does not, partition by the `sub` claim through `CallerClaimsExtensions.CallerUserId`.
- Commit 13: grep `tests/e2e` for `two-factor-code`, `two-factor-code-error` and `two-factor-switch` first, and keep every selector working.
- Commit 15: check `NebaModal` focus handling by running the gate test; if focus lands on the X button, focus the code field after a short deferred call.
- Commit 16: read how `handleReplaceCodes` reads its body and match the request key (`verification`).
- No data check, secret or license is needed. The Release build license note in CLAUDE.md does not apply.

**Commit to section map.** Section names are headings in this file; "P1" is "## Phase 1: API", "P2" is "## Phase 2: UI".

| Commit | Sections it needs |
|---|---|
| 1 | The plan file and the mockup (nothing to write; stage them) |
| 2 | P1 "Contracts" (the two constants and `ClaimsPrincipalPermissionExtensions`) |
| 3 | P1 "Domain", "Test factories" (`StoredRefreshTokenFactory`), "Tests" (Domain bullets) |
| 4 | P1 "Token service" (including the call-site table), "Test factories" (`TestAccessTokenFactory`), "Tests" (`JwtTokenServiceTests`) |
| 5 | P1 "Token service" (refresh rows), "Tests" (`RefreshToken/*`) |
| 6 | P1 "Token service" (`SessionStarter`), "Tests" (sign-in) |
| 7 | P1 "Token service" (caller claim, password change, recovery codes), "Tests" (carry-over bullets) |
| 8 | P1 "The gate" (handler and registration), "Tests" (gate handler, `MfaGateApiHost`, `MfaGateAuthorizationTests`) |
| 9 | P1 "The gate" (result handler), "Tests" (result handler, body assertions) |
| 10 | P1 "Contracts" (`VerifyTwoFactorCode/*`, `ISecurityApi`), "Use case: `Security/TwoFactor/VerifyTwoFactorCode/`", "Rate limit", "Test factories", "Tests" |
| 11 | P1 "Docs" |
| 12 | P2 "API client", "Tests" (`ApiExecutorTests`, extensions) |
| 13 | P2 "Components" (`TwoFactorCodeField`, `TwoFactorProofForm`), "Tests" (field tests) |
| 14 | P2 "Components" (`TwoFactorRequiredNotice`), "Tests" (notice) |
| 15 | P2 "Components" (`RecentCodeGate` and its `.razor.cs` and `.razor.css`), "Tests" (gate tests), "Mockups" |
| 16 | P2 "E2E mock" |
| 17 | P2 "Docs" and the Commit plan entry 17 |

**Mockups.** `docs/plans/mockups/recent-two-factor-code/recent-code-prompt.html` (it loads `docs/plans/mockups/two-factor-sign-in/mockup.css` and the site theme; open it in a browser, and use the review bar to switch states). It is the single chosen mockup. Commit 15 builds the markup and copy from it (headings, labels, help text, error and alert text, button names). Commit 1 stages it.

**Progress** (tick as each commit lands; a fresh session resumes at the first unchecked box):

- [x] 1. Add the plan for recent two-factor codes
- [x] 2. Add the claim and problem-code names for a recent code
- [x] 3. Store the time of the last code in the refresh-token record
- [x] 4. Write the time of the last code into the access token
- [x] 5. Copy the time of the last code on refresh
- [x] 6. Record the time at two-factor sign-in
- [x] 7. Keep the time on password change and new recovery codes
- [x] 8. Require a code from the last 15 minutes at the two-factor gate
- [x] 9. Answer a stale code with its own problem code
- [x] 10. Add an endpoint that takes a two-factor code and starts a recent session
- [x] 11. Document the 15-minute rule in the two-factor policy doc
- [x] 12. Read the recent-code refusal and the 429 in the API client
- [x] 13. Share the two-factor code field between the proof form and a prompt
- [x] 14. Stop the two-factor notice reading claims
- [ ] 15. Ask for a two-factor code over the page that needs one
- [ ] 16. Add the code verification route to the e2e mock API
- [ ] 17. Document the recent-code prompt for staff and for the next page

## Decisions locked in during scoping

Dated 2026-12-11 unless noted. The ticket (#328) and its "Tech lead notes" comment are the source text.

### Scope

- **Mechanism only.** This ticket builds the changed gate, the new code endpoint, the problem code, and the shared prompt. No real endpoint adopts the gate here. The four actions the ticket names (filing 1099s, overriding a verification, changing a verified bowler's name, returning a bowler to the software) have no endpoints yet and belong to later tickets such as #299. The ticket's "done when" is proven by a test-only endpoint (the existing `tests/Neba.Api.Tests/Security/TwoFactor/MfaGatedEndpoint.cs` pattern; nothing test-only ships).
- Out of scope (from the ticket): remembering a device (#327), different time limits for different actions.

### Permissions and roles

- **No new permission, no new role, no new policy.** The existing `MfaPermission:{value}` policy changes in place: permission, `amr` of `mfa`, and a last-code time no older than 15 minutes. Each later action keeps its own permission (granted to Admin and Webmaster in its own ticket).
- **The new code endpoint** needs only a signed-in user (`SecurityConfiguration.AuthenticatedPolicy`, as change password does). A user with two-factor off gets `409 TwoFactor.NotOn`.
- **Refusal order.** A caller without the action's permission gets the plain 403 with no special problem code and is never asked for a code. Only a caller who holds the permission and has an old or missing code gets the new problem code. This *supersedes* the #87 default of no special code on that 403.
- `docs/policies/mfa-permission.md` is updated (15 minutes, the problem code, the prompt, who is asked). No new row in `docs/policies/README.md`.

### Time of the last code

- Stored in the refresh-token record (`StoredRefreshToken`) beside `AuthenticationMethods`, and written into the access token as a new claim. The limit (15 minutes) lives only in the API. The website never reads it.
- Set only by a correct code: at two-factor sign-in, and by the new code endpoint.
- A refresh copies it and cannot move it forward (a graced bridge token copies it too).
- **Password change and new recovery codes keep the old time unchanged** (user's choice, over clearing it). They never invent one. A session with no time is not recent.
- Turning two-factor off, or a staff reset, gives a password-only session with no time.
- A record stored without the field reads as "no time". No migration or backfill.
- The gate reads the token only, never the database.

### NFR targets (confirmed)

- **Performance.** The code endpoint is rare (at most about one call per 15 minutes per person). It has a per-user rate limit, shaped like the existing `TwoFactorSignInPolicy`. The gate adds no database read. No cache.
- **Concurrency.** Two code entries for one user take turns through `LockedUserTransaction`. An app code works once (`SingleUseAuthenticatorTokenProvider`). The new session replaces the stored record, so the new code wins over a refresh with the old token. A refresh bridge token for the old record copies the old time and never moves it forward.
- **Security.** Never log the code. Send `no-store` (`NoStorePreProcessor`). Log user ID and whether it was a recovery code. Wrong codes count toward lockout (`SecondFactorVerifier`). A recovery code is recorded and emailed, as at sign-in. The time is not personal data, so no `DataTaxonomy` change. The new endpoint does not renew the security stamp (no challenge to spend).
- **Availability.** The gate fails closed: a missing, unreadable or future time is not recent. If the database is down, the code endpoint fails and the action stays refused. No graceful degrade.
- **Retention.** One field in the existing refresh-token record. It goes when the record goes.

### Defaults taken (correct any of these)

- Claim name `two_factor_at` (Unix seconds); route `POST me/two-factor/verifications`; problem code `Security.RecentTwoFactorCodeRequired` in a `code` field of a 403 ProblemDetails body; the window is an API constant, not a setting; a time exactly 15 minutes old passes and a future time fails.
- The API gate is a new API-only handler that replaces the shared `MfaAuthorizationHandler` in `SecurityConfiguration`. The website keeps the shared amr-only handler and must not judge recency (its cookie claims do not change after a swap).
- The code prompt is a `NebaModal` in a new `RecentCodeGate` component; the code field is extracted from `TwoFactorProofForm` into `TwoFactorCodeField`; `NebaModal` keeps its header X (and so Escape).
- A 429 gets its own message in `ApiExecutor` for every caller (the call sites used to show the generic "unexpected error").
- **No Playwright spec in this ticket** (no real page adopts the gate and a test-only page would ship). bUnit proves the flow; the first adopting ticket (such as #299) adds the Playwright spec. The e2e mock server still gets the new route.
- No new `[PersonalData]` or `[PrivateData]` taxonomy class beyond marking the new request's `Code` and the new response's tokens and email like the existing ones.
- The release version bump and the PR title prefix belong to the PR step, not to these commits.

### UI flow (confirmed)

1. The person starts a gated action. The page runs it through a shared wrapper component.
2. The API refuses it with the new problem code. A plain 403 never opens the prompt.
3. The wrapper opens the prompt in place and reads the two-factor status (existing `GetTwoFactorStatus`):
   - Two-factor off: `TwoFactorRequiredNotice` with the set-up link. No code field.
   - Two-factor on: a code form. App code field, a "Use a recovery code" toggle, Confirm and Cancel.
4. Correct code: the API returns a new token pair. The wrapper swaps the session with `SessionReplacement`, closes the prompt, and runs the action again. The person stays on the page. Wrong code: inline error, prompt stays open. Locked out (409) and rate limited (429): inline messages.
5. If the action is refused again after a correct code, the prompt stays open with an error. The person may enter another code or cancel; the gate never loops by itself. (Changed at the Phase 2 code stage, 2026-12-11: this *supersedes* an earlier "asks at most once per action".)
6. Cancel closes the prompt. The action does not run.
7. The circuit's `AuthenticationState` does not change after the swap. Neither the wrapper nor the page decides from claims whether the code is recent. The API decides.
8. The prompt replaces **Sign in again** in `TwoFactorRequiredNotice`. The set-up link for someone without two-factor stays.
9. Help text: an accepted app code cannot be used twice, so right after turning two-factor on the person may have to wait for the next code.

## Phase 1: API

Defaults taken (correct any of these): claim `two_factor_at` in Unix seconds, added to the access token only when a time exists; route `POST me/two-factor/verifications`; problem code `Security.RecentTwoFactorCodeRequired` in a `code` field of a 403 ProblemDetails body; the 15-minute window is an API constant (no setting); a time exactly 15 minutes old passes, older fails, a future time fails.

The code below was written against the repo as read on 2026-12-11. Names to re-check by grep when coding: `SecurityMetrics` constants, the `TokenPairFactory` and `StoredRefreshTokenFactory` signatures, `TestAccessTokenFactory.Create`.

### Contracts (`src/Neba.Api.Contracts/Security`)

`AuthenticationMethods.cs` - add two constants:

```csharp
    /// <summary>The claim type holding when the session last accepted a code, in Unix seconds.</summary>
    public const string CodeAcceptedAtClaimType = "two_factor_at";

    /// <summary>
    /// The problem code of a 403 that a fresh two-factor code would fix. The caller holds the permission and the
    /// session has no code, or one that is too old.
    /// </summary>
    public const string RecentCodeRequiredProblemCode = "Security.RecentTwoFactorCodeRequired";
```

`ClaimsPrincipalPermissionExtensions.cs` - add inside `extension(ClaimsPrincipal user)`:

```csharp
        /// <summary>
        /// When the session last accepted a two-factor code, from the <c>two_factor_at</c> claim. Null when the
        /// claim is missing or unreadable. The API's gate decides whether it is recent; nothing else should.
        /// </summary>
        public DateTimeOffset? TwoFactorCodeAcceptedAt
            => long.TryParse(
                   user.FindFirst(AuthenticationMethods.CodeAcceptedAtClaimType)?.Value,
                   NumberStyles.None,
                   CultureInfo.InvariantCulture,
                   out var seconds)
               && seconds is >= 0 and <= MaxUnixSeconds
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : null;
```

with `private const long MaxUnixSeconds = 253_402_300_799;` on the class (last second of year 9999) and `using System.Globalization;`.

`VerifyTwoFactorCode/VerifyTwoFactorCodeRequest.cs`, `VerifyTwoFactorCodeInput.cs`, `VerifyTwoFactorCodeResponse.cs`:

```csharp
namespace Neba.Api.Contracts.Security.VerifyTwoFactorCode;

/// <summary>Proves the caller holds their second factor now.</summary>
public sealed record VerifyTwoFactorCodeRequest
{
    /// <summary>The code.</summary>
    public required VerifyTwoFactorCodeInput Verification { get; init; }
}

/// <summary>The code that proves who is asking.</summary>
public sealed record VerifyTwoFactorCodeInput
{
    /// <summary>An authenticator app code, or a recovery code.</summary>
    /// <example>123456</example>
    [PrivateData]
    public required string Code { get; init; }

    /// <summary>Whether <see cref="Code"/> is a recovery code.</summary>
    /// <example>false</example>
    public required bool IsRecoveryCode { get; init; }
}

/// <summary>The new token pair a correct code earns. Every earlier refresh token is revoked.</summary>
public sealed record VerifyTwoFactorCodeResponse
{
    /// <summary>The new access token.</summary>
    [PrivateData] public required string AccessToken { get; init; }

    /// <summary>The new refresh token.</summary>
    [PrivateData] public required string RefreshToken { get; init; }

    /// <summary>When the new access token expires.</summary>
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>The user's ID.</summary>
    public required string UserId { get; init; }

    /// <summary>The user's email address.</summary>
    [PersonalData] public required string Email { get; init; }
}
```

(Each record goes in its own file, each with the `using Neba.Api.Contracts.Compliance;` the others use.)

`ISecurityApi.cs`:

```csharp
    /// <summary>Takes a two-factor code and returns a new token pair that counts as a recent code.</summary>
    [Post("/security/me/two-factor/verifications")]
    Task<IApiResponse<VerifyTwoFactorCodeResponse>> VerifyTwoFactorCodeAsync([Body] VerifyTwoFactorCodeRequest request, CancellationToken cancellationToken = default);
```

### Domain (`src/Neba.Api/Security/Domain`)

`StoredRefreshToken.cs` - add beside `AuthenticationMethods`:

```csharp
    /// <summary>
    /// Gets when the session last accepted a two-factor code. Set by a correct code, copied on every refresh, never
    /// moved forward by anything else. A record stored without it reads as null, which is not recent.
    /// </summary>
    public DateTimeOffset? TwoFactorCodeAcceptedAt { get; init; }
```

`RefreshTokenStore.StoreAsync` - add the parameter and write it:

```csharp
    public static async Task StoreAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user,
        string rawToken,
        IReadOnlyList<string> authenticationMethods,
        DateTimeOffset? twoFactorCodeAcceptedAt,
        TimeProvider timeProvider)
    {
        var stored = new StoredRefreshToken
        {
            Slots = [new TokenSlot { Hash = ComputeHash(rawToken), GracedUntil = null }],
            IssuedAt = timeProvider.GetUtcNow(),
            AuthenticationMethods = authenticationMethods,
            TwoFactorCodeAcceptedAt = twoFactorCodeAcceptedAt
        };
        // ... unchanged
    }
```

`SessionAuthenticationMethods.cs` - add beside `Continue`:

```csharp
    /// <summary>
    /// Keeps the caller's time of the last code only when the caller's session had two-factor and two-factor sign-in
    /// is still on. Never creates one: only a correct code does.
    /// </summary>
    public static DateTimeOffset? ContinueCodeTime(
        IReadOnlyCollection<string> callerMethods, DateTimeOffset? callerCodeAcceptedAt, bool twoFactorEnabled)
        => twoFactorEnabled && callerMethods.Contains(AuthenticationMethods.MultiFactor, StringComparer.Ordinal)
            ? callerCodeAcceptedAt
            : null;
```

### Token service (`src/Neba.Api/Security`)

`IJwtTokenService` / `JwtTokenService.CreateTokenPair` - one new required parameter, after `authenticationMethods`: `DateTimeOffset? twoFactorCodeAcceptedAt`. Required so no call site can forget it. In the body, after the `amr` loop:

```csharp
        if (twoFactorCodeAcceptedAt is { } acceptedAt)
        {
            claims.Add(new Claim(
                AuthenticationMethods.CodeAcceptedAtClaimType,
                acceptedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer64));
        }
```

Call sites (all seven take the new argument):

| File | Passes |
|---|---|
| `Login/LoginCommandHandler.cs` (`CreateTokenPair` and `StoreAsync`) | `null` |
| `TwoFactor/SessionStarter.cs` | its own parameter (below) |
| `RefreshToken/RefreshTokenCommandHandler.cs`, bridge token | `stored.TwoFactorCodeAcceptedAt` |
| `RefreshToken/RefreshTokenCommandHandler.cs`, `TryRotateAsync` | `stored.TwoFactorCodeAcceptedAt`; `newValue = stored with { ... }` already keeps the field |
| `Password/ChangePassword/ChangePasswordCommandHandler.cs` (`CreateTokenPair` and `StoreAsync`) | `SessionAuthenticationMethods.ContinueCodeTime(command.CallerAuthenticationMethods, command.CallerCodeAcceptedAt, user.TwoFactorEnabled)` |
| `TwoFactor/ReplaceRecoveryCodes/ReplaceRecoveryCodesCommandHandler.cs` (through `SessionStarter`) | same expression |

`ChangePasswordCommand` and `ReplaceRecoveryCodesCommand` each get `public DateTimeOffset? CallerCodeAcceptedAt { get; init; }`; their endpoints set it from `User.CallerCodeAcceptedAt()`. In `CallerClaimsExtensions.cs`:

```csharp
        /// <summary>When the caller's session last accepted a two-factor code, or null.</summary>
        public DateTimeOffset? CallerCodeAcceptedAt()
            => principal.TwoFactorCodeAcceptedAt;
```

`TwoFactor/SessionStarter.cs` - two entry points:

```csharp
    /// <summary>Starts a session that has no code on record, or carries the caller's earlier time.</summary>
    public Task<TokenPair> StartAsync(
        ApplicationUser user,
        IReadOnlyList<string> authenticationMethods,
        DateTimeOffset? twoFactorCodeAcceptedAt,
        CancellationToken cancellationToken)
        => StartCoreAsync(user, authenticationMethods, twoFactorCodeAcceptedAt, cancellationToken);

    /// <summary>Starts a two-factor session whose code was accepted now.</summary>
    public Task<TokenPair> StartWithCodeAsync(ApplicationUser user, CancellationToken cancellationToken)
        => StartCoreAsync(user, AuthenticationMethods.TwoFactor, timeProvider.GetUtcNow(), cancellationToken);
```

`StartCoreAsync` is the old body, passing the time to `CreateTokenPair` and `RefreshTokenStore.StoreAsync`. Callers: `SignInWithTwoFactorCommandHandler` uses `StartWithCodeAsync`; `TurnOffTwoFactorCommandHandler` and `ConfirmTwoFactorSetupCommandHandler` pass `null`; `ReplaceRecoveryCodesCommandHandler` passes the `ContinueCodeTime` value.

### Use case: `Security/TwoFactor/VerifyTwoFactorCode/`

`VerifyTwoFactorCodeCommand.cs`:

```csharp
internal sealed record VerifyTwoFactorCodeCommand : ICommand<VerifyTwoFactorCodeDto>
{
    public required Ulid UserId { get; init; }
    public required string Code { get; init; }
    public required bool IsRecoveryCode { get; init; }
}
```

`VerifyTwoFactorCodeDto.cs`: `Tokens` (`TokenPair`), `UserId` (`Ulid`), `Email` (`string`), as `SignInWithTwoFactorDto`.

`VerifyTwoFactorCodeCommandHandler.cs`:

```csharp
internal sealed class VerifyTwoFactorCodeCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    SessionStarter sessionStarter,
    TwoFactorNotifier notifier,
    ILogger<VerifyTwoFactorCodeCommandHandler> logger)
    : ICommandHandler<VerifyTwoFactorCodeCommand, VerifyTwoFactorCodeDto>
{
    public async Task<ErrorOr<VerifyTwoFactorCodeDto>> HandleAsync(
        VerifyTwoFactorCodeCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<Verified>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, ct) => VerifyAsync(user, command, ct),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.CodeVerifiedAction, SecurityMetrics.ResultOf(result.FirstError));
            logger.LogCodeRefused(command.UserId, result.FirstError.Code, command.IsRecoveryCode);
            return result.Errors;
        }

        var verified = result.Value;

        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.CodeVerifiedAction, SecurityMetrics.SuccessResult);
        logger.LogCodeAccepted(command.UserId, command.IsRecoveryCode);

        if (command.IsRecoveryCode)
        {
            await notifier.NotifyRecoveryCodeUsedAsync(verified.User, verified.RecoveryCodesLeft);
        }

        return new VerifyTwoFactorCodeDto
        {
            Tokens = verified.Tokens,
            UserId = verified.User.Id,
            Email = verified.User.Email!
        };
    }

    private async Task<ErrorOr<Verified>> VerifyAsync(
        ApplicationUser user, VerifyTwoFactorCodeCommand command, CancellationToken cancellationToken)
    {
        if (!user.TwoFactorEnabled)
        {
            return TwoFactorErrors.NotOn;
        }

        var verification = await verifier.VerifyCodeAsync(user, command.Code, command.IsRecoveryCode);

        if (verification.IsError)
        {
            return verification.Errors;
        }

        // No new security stamp: there is no challenge to spend, and the caller's other sessions stay valid
        // until the new refresh record replaces theirs, as after a password change.
        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded("reset the failed count");

        var tokens = await sessionStarter.StartWithCodeAsync(user, cancellationToken);
        var codesLeft = command.IsRecoveryCode ? await userManager.CountRecoveryCodesAsync(user) : 0;

        return new Verified(user, tokens, codesLeft);
    }

    private sealed record Verified(ApplicationUser User, TokenPair Tokens, int RecoveryCodesLeft);
}
```

with a `VerifyTwoFactorCodeCommandHandlerLogMessages` class holding `LogCodeAccepted(Ulid userId, bool isRecoveryCode)` (Information) and `LogCodeRefused(Ulid userId, string errorCode, bool isRecoveryCode)` (Information). Neither takes the code.

`SecurityMetrics.cs`: add `internal const string CodeVerifiedAction = "code_verified";`.

`VerifyTwoFactorCodeRequestValidator.cs`:

```csharp
internal sealed class VerifyTwoFactorCodeRequestValidator : Validator<VerifyTwoFactorCodeRequest>
{
    public VerifyTwoFactorCodeRequestValidator()
    {
        RuleFor(r => r.Verification)
            .NotNull()
            .WithErrorCode("VerifyTwoFactorCodeRequest.VerificationRequired")
            .WithMessage("Verification is required.");

        When(r => r.Verification is not null, () =>
            RuleFor(r => r.Verification.Code).MustBeCode("VerifyTwoFactorCodeRequest"));
    }
}
```

`VerifyTwoFactorCodeEndpoint.cs`:

```csharp
internal sealed class VerifyTwoFactorCodeEndpoint(
    Messaging.ICommandHandler<VerifyTwoFactorCodeCommand, VerifyTwoFactorCodeDto> commandHandler)
    : Endpoint<VerifyTwoFactorCodeRequest, VerifyTwoFactorCodeResponse>
{
    public override void Configure()
    {
        // 200, not 201: the reply holds a token pair and there is no address to fetch it from again.
        Post("me/two-factor/verifications");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.RecentTwoFactorCodePolicy));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<VerifyTwoFactorCodeRequest>>();

        Description(description => description
            .WithName("VerifyTwoFactorCode")
            .WithTags("Authenticated")
            .Produces<VerifyTwoFactorCodeResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests));
    }

    public override async Task HandleAsync(VerifyTwoFactorCodeRequest req, CancellationToken ct)
    {
        // The user comes from the token, never the body, so a caller can only verify their own code.
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var result = await commandHandler.HandleAsync(new VerifyTwoFactorCodeCommand
        {
            UserId = userId,
            Code = req.Verification.Code,
            IsRecoveryCode = req.Verification.IsRecoveryCode
        }, ct);

        if (result.IsError)
        {
            await TwoFactorResultSender.SendAsync(
                result.FirstError, failure => AddError(failure), Send.ErrorsAsync, Send.UnauthorizedAsync, ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new VerifyTwoFactorCodeResponse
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

`VerifyTwoFactorCodeSummary.cs`: summary "Takes a two-factor code and starts a session that counts as a recent code.", description naming the 15 minutes, that wrong codes count toward lockout, that a recovery code works once and emails the account; `Response<VerifyTwoFactorCodeResponse>(200, ...)` (typed, per the OpenAPI learning), 400, 401, 409 ("Two-factor sign-in is off, or too many incorrect attempts"), 422, and 429 as `Response<ProblemDetails>`.

### Rate limit (`RateLimiting/RateLimitingConfiguration.cs`)

```csharp
    internal const string RecentTwoFactorCodePolicy = "recent-two-factor-code";
```

settings next to the sign-in ones:

```csharp
            var recentTwoFactorCodePermitLimit = config.GetPositiveInt("RecentTwoFactorCodePermitLimit", 10);
            var recentTwoFactorCodeWindowSeconds = config.GetPositiveInt("RecentTwoFactorCodeWindowSeconds", 300);
```

policy, partitioned by user (the caller is signed in, so one office address does not share a bucket), falling back to address:

```csharp
                options.AddPolicy(RecentTwoFactorCodePolicy, context =>
                {
                    var userId = context.User.Identity?.IsAuthenticated == true
                        ? context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                        : null;
                    var key = userId is not null
                        ? $"recent-two-factor-code:user:{userId}"
                        : $"recent-two-factor-code:{context.Connection.RemoteIpAddress?.ToString() ?? UnknownIp}";

                    return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = recentTwoFactorCodePermitLimit,
                        Window = TimeSpan.FromSeconds(recentTwoFactorCodeWindowSeconds),
                        QueueLimit = 0,
                    });
                });
```

The bowler search policy shows `ClaimTypes.NameIdentifier` resolves from the JWT in this host; the integration test below proves it for this policy.

### The gate (`src/Neba.Api/Security/Infrastructure/Authorization`)

`RecentTwoFactorCodeAuthorizationHandler.cs`:

```csharp
/// <summary>
/// Succeeds an <see cref="MfaRequirement"/> when the session signed in with two factors and accepted a code in the
/// last 15 minutes. Reads claims only. The website keeps the shared handler, which checks only the method.
/// </summary>
internal sealed class RecentTwoFactorCodeAuthorizationHandler(TimeProvider timeProvider)
    : AuthorizationHandler<MfaRequirement>
{
    /// <summary>How old a code may be. The one place the limit lives.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, MfaRequirement requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);

        if (context.User.SignedInWithTwoFactor && context.User.TwoFactorCodeAcceptedAt is { } acceptedAt)
        {
            var age = timeProvider.GetUtcNow() - acceptedAt;

            // A time in the future is not recent: fail closed.
            if (age >= TimeSpan.Zero && age <= Window)
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}
```

`RecentTwoFactorCodeAuthorizationResultHandler.cs`:

```csharp
/// <summary>
/// Answers a refusal that a fresh code would fix with a 403 carrying its own problem code, so the website can
/// tell it from a missing permission. Everything else goes to the default handler.
/// </summary>
internal sealed class RecentTwoFactorCodeAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public Task HandleAsync(
        RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(authorizeResult);

        // Only the requirement that a code would satisfy failed, so the caller holds the permission. A caller
        // without it has a failed permission requirement too and gets the plain 403.
        if (authorizeResult.Forbidden
            && authorizeResult.AuthorizationFailure is { FailedRequirements: var failed }
            && failed.Any()
            && failed.All(requirement => requirement is MfaRequirement))
        {
            context.Response.Headers.CacheControl = "no-store";

            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: ErrorHandlingConfiguration.TitleFor(StatusCodes.Status403Forbidden),
                detail: "This action needs a recent two-factor code.",
                extensions: new Dictionary<string, object?> { ["code"] = AuthenticationMethods.RecentCodeRequiredProblemCode })
                .ExecuteAsync(context);
        }

        return _default.HandleAsync(next, context, policy, authorizeResult);
    }
}
```

`SecurityConfiguration.cs` - swap the handler registration:

```csharp
            builder.Services
                .AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>()
                .AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>()
                .AddSingleton<IAuthorizationHandler, RecentTwoFactorCodeAuthorizationHandler>()
                .AddSingleton<IAuthorizationMiddlewareResultHandler, RecentTwoFactorCodeAuthorizationResultHandler>();
```

(`MfaAuthorizationHandler` is no longer registered in the API; the website still registers it in `AccountConfiguration.cs`.) The scoped `SessionStarter` already takes `TimeProvider`; `AddSecurity()` must find `TimeProvider` registered (`InfrastructureConfiguration` registers it in production; `MfaGateApiHost` adds it).

### Docs

`docs/policies/mfa-permission.md` (its own docs commit): status becomes "in use by the mechanism; no real endpoint yet"; add "a code accepted in the last 15 minutes"; list `two_factor_at` and the problem code; say a refresh keeps the time, a password change or new recovery codes keep it unchanged, and turning two-factor off or a staff reset clears it; say who is asked for a code (holds the permission) and who is not (does not); say how a user without two-factor turns it on (`/account/two-factor`).

### Test factories (`tests/Neba.TestFactory`)

- `StoredRefreshTokenFactory.Create(..., DateTimeOffset? twoFactorCodeAcceptedAt = null)`; `Bogus` sets it when the methods are `TwoFactor`. `Create()` with no arguments stays valid.
- `Infrastructure/TestAccessTokenFactory.Create(..., DateTimeOffset? twoFactorCodeAcceptedAt = null)`: adds the `two_factor_at` claim in Unix seconds.
- `Security/VerifyTwoFactorCodeDtoFactory.cs` (modelled on `SignInWithTwoFactorDtoFactory`): `Create(TokenPair? tokens = null, Ulid? userId = null, string? email = null)`, `Bogus(int count, int? seed = null)`.
- `Security/VerifyTwoFactorCodeRequestFactory.cs`: `Create(string? code = null, bool? isRecoveryCode = null)`.
- Existing factory callers of `TokenPairFactory` and `StoredRefreshTokenFactory` need no change (new parameters are optional).

### Tests (`tests/Neba.Api.Tests/Security`)

All carry `[UnitTest]` or `[IntegrationTest]`, `[Component("Security")]`, `DisplayName`, AAA comments, strict mocks, `FakeTimeProvider` for time.

- `Infrastructure/Authorization/RecentTwoFactorCodeAuthorizationHandlerTests.cs` (`[Theory]` on minutes): 14 and 15 minutes succeed; 16 fails; no claim fails; `mfa` missing fails; future time fails; unreadable claim fails.
- `Infrastructure/Authorization/RecentTwoFactorCodeAuthorizationResultHandlerTests.cs`: only `MfaRequirement` failed gives 403 with `code` equal to the problem code and `Cache-Control: no-store`; permission failed (with or without `MfaRequirement`) gives the plain 403 with no body code; unauthenticated gives 401.
- `Domain/SessionAuthenticationMethodsTests.cs`: `ContinueCodeTime` keeps the time with `mfa` and two-factor on, drops it with two-factor off, drops it without `mfa`, never creates one from null.
- `Domain/StoredRefreshTokenTests.cs`: JSON without the field reads as null; round trip keeps the time.
- `JwtTokenServiceTests.cs`: writes `two_factor_at` in Unix seconds when given a time, omits it when null. Update the existing 4-argument calls.
- `RefreshToken/*`: rotation and the bridge token copy the stored time; a null stays null; the issued time never moves it.
- `Password/ChangePassword/*` and `TwoFactor/ReplaceRecoveryCodes/*`: a caller with `mfa`, two-factor on, and a time keeps the time; a password-only caller gets none; a caller with `mfa` and no time gets none.
- `TwoFactor/VerifyTwoFactorCode/VerifyTwoFactorCodeCommandHandlerTests.cs`: correct app code returns a pair whose record holds "now" and whose claim matches; correct recovery code also emails (`NotifyRecoveryCodeUsedAsync` once); wrong code returns `IncorrectCode` and counts toward lockout; lockout returns `LockedOut`; two-factor off returns `NotOn`; user missing returns `UserNotFound`; the security stamp is unchanged; the failed count resets on success.
- `TwoFactor/VerifyTwoFactorCode/VerifyTwoFactorCodeRequestValidatorTests.cs`: missing verification, empty code, over-long code.
- `TwoFactor/VerifyTwoFactorCode/VerifyTwoFactorCodeEndpointIntegrationTests.cs` (on `SecurityApiHost`, Testcontainers): 200 returns tokens whose access token carries `two_factor_at` within a few seconds of now; 401 without a token; 409 when two-factor is off; 422 on a wrong code; 429 after `RecentTwoFactorCodePermitLimit` tries; a Verify snapshot with a fixed seed; the response carries `Cache-Control: no-store`.
- `TwoFactor/MfaGateApiHost.cs`: `StartAsync(TimeProvider? timeProvider = null)` removes the registered `TimeProvider` and adds the given one (default `TimeProvider.System`).
- `TwoFactor/MfaGateAuthorizationTests.cs` (the ticket's "done when"): with a `FakeTimeProvider` set to the real now, a token minted at `now - 14 min` returns 204 and one minted at `now - 16 min` returns 403 whose body `code` is the problem code; a token with the permission but no time returns 403 with the code; a token without the permission and with a stale time returns 403 with no code; a refreshed-style token (same claim, new `iat`) keeps its age. The existing "let through" test passes a fresh time. The existing 403 tests change only where their token needs a time.

### Deferred to Phase 2 or out of scope

- The `ApiExecutor` change that reads the `code` field, the wrapper, and the prompt (Phase 2).
- Any real gated endpoint (later tickets). Remembering a device (#327).

### Not checked

- That FastEndpoints `Policies()` calls the registered `IAuthorizationMiddlewareResultHandler`. It maps to endpoint authorization metadata, so it should. The `MfaGateAuthorizationTests` body assertions prove it. If it does not, the fallback is a `PostProcessor` or `ProducesProblem` hook on the gated endpoints, which would change the plan.
- Whether `ClaimTypes.NameIdentifier` is present on the API's JWT principal (inbound mapping maps `sub` to it unless `MapInboundClaims` is off). The 429 integration test proves it.

## Phase 2: UI

No new routable page: nothing here needs `<PageTitle>`, a render mode, a FAB or a `/management` header Create button. No data-entry page is added, so `DirtyFormGuard` does not apply (the prompt is a short modal; the page that hosts it keeps its own guard). The first real gated page arrives with a later ticket (such as #299) and adopts the gate by adding `RecentCodeGate` and wrapping its call.

Defaults taken (correct any of these):

- The component is `RecentCodeGate` in `src/Neba.Website.Server/Account/TwoFactor/`. A page holds it with `@ref` and calls `RunAsync`.
- The code field is extracted from `TwoFactorProofForm` into `TwoFactorCodeField`, so the prompt and the proof form share one input (same ids and classes).
- The prompt is a `NebaModal`. It keeps the modal's header X (which also gives the Escape key); the mockup showed Cancel only.
- **The prompt stays open until success or Cancel; it does not loop by itself.** After a correct code the gate swaps the session and runs the action once more. If that run is refused again, the prompt stays open with "We couldn't confirm your code. Try again." and the person may enter another code or cancel. Each correct code runs the action once. This supersedes the earlier "asks at most once per action" wording.
- A 429 gets its own message through `ApiExecutor` (a small change for every caller, which today get the generic "unexpected error").
- No Playwright spec in this ticket: no real page uses the gate yet, and a test-only page would ship. bUnit proves the flow with a stub action, the real token cache and the real `SessionReplacement`. The first adopting ticket adds the Playwright spec. The e2e mock server still gets a handler for the new route.

Names checked against the repo on 2026-12-11: `ApiExecutor.HandleErrorResponse`, `ApiFieldErrorExtensions` (the `extension(Error error)` pattern), `SessionReplacement.ReplaceAsync`, `SessionTokens`, `NebaModal` parameters (`IsOpen`, `OnClose`, `Title`, `ShowCloseButton`, `CloseOnBackdropClick`, `CompactSize`, `FooterContent`), `DelayedSkeleton`, `NebaAlert`, `FormLabel`, `TwoFactorRequiredNotice`.

### API client (`src/Neba.Website.Server/Services`)

`ApiExecutor.cs` - in `HandleErrorResponse`, after the `Unauthorized` branch and before the generic 4xx text:

```csharp
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return Error.Failure(
                $"{apiName}.{operationName}.TooManyRequests",
                "Too many tries. Wait a few minutes and try again.");
        }

        // A 403 a fresh two-factor code would fix. Every other 403 falls through to the generic handling below.
        if (response.StatusCode == HttpStatusCode.Forbidden
            && response.HasResponseError(out var forbidden)
            && ReadProblemCode(forbidden.Content) == AuthenticationMethods.RecentCodeRequiredProblemCode)
        {
            return Error.Forbidden(
                AuthenticationMethods.RecentCodeRequiredProblemCode,
                TryExtractErrorDetail(forbidden.Content).Detail ?? "This action needs a recent two-factor code.");
        }
```

and a helper next to `TryExtractErrorDetail`, plus the new payload property:

```csharp
    private string? ReadProblemCode(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ProblemDetailsPayload>(content, JsonSerializerOptions.Web)?.Code;
        }
        catch (JsonException ex)
        {
            logger.LogErrorDetailUnparseable(ex);
            return null;
        }
    }

    // in ProblemDetailsPayload:
    public string? Code { get; init; }
```

(`using Neba.Api.Contracts.Security;` at the top. The `ProblemDetailsPayload.Errors` default stays.)

`RecentCodeErrorExtensions.cs` (new):

```csharp
using ErrorOr;

using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Services;

internal static class RecentCodeErrorExtensions
{
    extension(Error error)
    {
        /// <summary>Whether a fresh two-factor code would fix this refusal.</summary>
        public bool IsRecentCodeRequired
            => error.Type == ErrorType.Forbidden && error.Code == AuthenticationMethods.RecentCodeRequiredProblemCode;

        /// <summary>Whether the API refused because the caller sent too many requests.</summary>
        public bool IsTooManyRequests
            => error.Type == ErrorType.Failure && error.Code.EndsWith(".TooManyRequests", StringComparison.Ordinal);
    }
}
```

### Components (`src/Neba.Website.Server/Account/TwoFactor`)

`TwoFactorCodeField.razor` (new, extracted from `TwoFactorProofForm`; same ids `two-factor-code` and `two-factor-code-error`, same classes, same `.two-factor-switch`):

```razor
<div>
    <FormLabel TValue="string" TargetId="two-factor-code" Required="true">@(IsRecoveryCode ? "Recovery code" : "Code from your app")</FormLabel>
    @if (IsRecoveryCode)
    {
        <input @key="@("recovery")" @ref="_input" id="two-factor-code" class="neba-input neba-input-code w-full" autocomplete="off" autocapitalize="characters" spellcheck="false" maxlength="32"
               value="@Code" disabled="@IsBusy" @oninput="@(e => CodeChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty))"
               aria-invalid="@(CodeError is null ? null : "true")"
               aria-describedby="@DescribedBy" />
    }
    else
    {
        <input @key="@("app")" @ref="_input" id="two-factor-code" class="neba-input neba-input-code w-full" inputmode="numeric" autocomplete="one-time-code" maxlength="32"
               value="@Code" disabled="@IsBusy" @oninput="@(e => CodeChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty))"
               aria-invalid="@(CodeError is null ? null : "true")"
               aria-describedby="@DescribedBy" />
    }
    @if (CodeError is not null)
    {
        <p id="two-factor-code-error" role="alert" class="block text-sm text-red-600 mt-1">@CodeError</p>
    }
    @ChildContent
    <button type="button" class="neba-text-link mt-2 two-factor-switch" disabled="@IsBusy" @onclick="SwitchAsync">
        @(IsRecoveryCode ? "Use your app instead" : "Use a recovery code instead")
    </button>
</div>

@code {
    private ElementReference _input;
    private bool _focusAfterRender;

    [Parameter, EditorRequired] public string Code { get; set; } = string.Empty;
    [Parameter] public EventCallback<string> CodeChanged { get; set; }
    [Parameter, EditorRequired] public bool IsRecoveryCode { get; set; }
    [Parameter] public EventCallback<bool> IsRecoveryCodeChanged { get; set; }
    [Parameter] public string? CodeError { get; set; }
    [Parameter] public bool IsBusy { get; set; }

    /// <summary>Whether switching the kind of code moves focus to the new input. Off by default: the proof form never did.</summary>
    [Parameter] public bool FocusAfterSwitch { get; set; }

    /// <summary>Help text shown under the field, such as why an app code may not work yet.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>The id of that help text, so the input names it.</summary>
    [Parameter] public string? HelpId { get; set; }

    private string? DescribedBy
        => (CodeError, HelpId) switch
        {
            (null, null) => null,
            (null, var help) => help,
            (_, null) => "two-factor-code-error",
            (_, var help) => "two-factor-code-error " + help
        };

    /// <summary>Moves focus to the code input.</summary>
    public ValueTask FocusAsync() => _input.FocusAsync();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusAfterRender)
        {
            _focusAfterRender = false;
            await _input.FocusAsync();
        }
    }

    // What was typed for one kind of code is never right for the other.
    private async Task SwitchAsync()
    {
        _focusAfterRender = FocusAfterSwitch;
        await CodeChanged.InvokeAsync(string.Empty);
        await IsRecoveryCodeChanged.InvokeAsync(!IsRecoveryCode);
    }
}
```

`TwoFactorProofForm.razor` (edit): the `<div>` holding the code label, both inputs, the error and the switch button is replaced by:

```razor
        <TwoFactorCodeField Code="@Code" CodeChanged="CodeChanged"
                            IsRecoveryCode="@IsRecoveryCode" IsRecoveryCodeChanged="IsRecoveryCodeChanged"
                            CodeError="@CodeError" />
```

and `SwitchAsync` is deleted from its `@code`. (The proof form never disables its inputs while busy today, so `IsBusy` is not passed: behavior unchanged.)

`RecentCodeGate.razor` (new):

```razor
@using ErrorOr
@using Neba.Api.Contracts.Security
@using Neba.Api.Contracts.Security.GetTwoFactorStatus
@using Neba.Api.Contracts.Security.VerifyTwoFactorCode
@using Neba.Website.Server.Account.Session
@using Neba.Website.Server.Services
@implements IDisposable
@inject ApiExecutor ApiExecutor
@inject ISecurityApi SecurityApi
@inject SessionReplacement SessionReplacement
@inject ILogger<RecentCodeGate> Logger

@* Asks for a two-factor code over the page that needs one, then runs the refused action again. The API is the
   gate and decides what is recent; this reads no claims. A page holds it with @ref and wraps a call in RunAsync. *@
<NebaModal IsOpen="@_isOpen" OnClose="CancelAsync" Title="@PromptTitle" CloseOnBackdropClick="false" CompactSize="true">
    <DelayedSkeleton IsLoading="@(_view == View.Loading)" Label="Checking two-factor sign-in">
        <Skeleton>
            <NebaSkeletonLoader Type="SkeletonType.Text" Rows="2" />
        </Skeleton>
        <ChildContent>
            @switch (_view)
            {
                case View.Off:
                    <TwoFactorRequiredNotice Activity="@Activity" Verb="@Verb" IsLoading="false" Status="@_status" />
                    <div class="recent-code-actions">
                        <button type="button" class="neba-btn neba-btn-secondary" @onclick="CancelAsync">Cancel</button>
                    </div>
                    break;

                case View.Unknown:
                    <NebaAlert Severity="NotifySeverity.Warning" Message="We couldn't check your setting. Check your connection and try again." Dismissible="false" />
                    <div class="recent-code-actions">
                        <button type="button" class="neba-btn neba-btn-secondary" @onclick="CancelAsync">Cancel</button>
                        <button type="button" class="neba-btn neba-btn-primary" @onclick="LoadStatusAsync">Try again</button>
                    </div>
                    break;

                case View.Code:
                    <form class="neba-space-y-4" @onsubmit="SubmitAsync" novalidate>
                        <p class="text-sm text-[var(--neba-text-muted)]">@Activity needs a recent code from your authenticator app.</p>
                        @if (_alert is not null)
                        {
                            <NebaAlert Severity="NotifySeverity.Error" Message="@_alert" Dismissible="false" />
                        }
                        <TwoFactorCodeField @ref="_field" Code="@_code" CodeChanged="OnCodeChanged"
                                            IsRecoveryCode="@_isRecoveryCode" IsRecoveryCodeChanged="OnKindChanged"
                                            CodeError="@_fieldError" IsBusy="@_isBusy" FocusAfterSwitch="true" HelpId="recent-code-help">
                            <p id="recent-code-help" class="text-sm text-[var(--neba-text-muted)] mt-1">@HelpText</p>
                        </TwoFactorCodeField>
                        <div class="recent-code-actions">
                            <button type="button" class="neba-btn neba-btn-secondary" disabled="@_isBusy" @onclick="CancelAsync">Cancel</button>
                            <button type="submit" class="neba-btn neba-btn-primary" disabled="@_isBusy">Confirm code</button>
                        </div>
                    </form>
                    break;
            }
        </ChildContent>
    </DelayedSkeleton>
</NebaModal>

@code {
    private const string GenericMessage = "Something went wrong. Please try again.";
    private const string RefusedAgainMessage = "We couldn't confirm your code. Try again.";

    private enum View { Closed, Loading, Off, Unknown, Code }

    private View _view = View.Closed;
    private bool _isOpen;
    private bool _isBusy;
    private bool _focusCode;
    private GetTwoFactorStatusResponse? _status;
    private TwoFactorCodeField? _field;
    private string? _alert;
    private string? _fieldError;

    // Secrets. Held only while the prompt is open: see Close.
    private string _code = string.Empty;
    private bool _isRecoveryCode;

    // Set while a refused action waits. _runAgain runs it once more and returns true when it gave any answer other
    // than "needs a code". _giveUp ends the wait with the original refusal.
    private Func<CancellationToken, Task<bool>>? _runAgain;
    private Action? _giveUp;

    /// <summary>The action as the subject of a sentence, such as "Filing".</summary>
    [Parameter, EditorRequired]
    public string Activity { get; set; } = string.Empty;

    /// <summary>The action after "to", such as "file".</summary>
    [Parameter, EditorRequired]
    public string Verb { get; set; } = string.Empty;

    private string PromptTitle => "Enter a code to " + Verb;

    private string HelpText => _isRecoveryCode
        ? "A recovery code works once. We email you when you use one."
        : "An app code works once. If you just turned two-factor on, wait for the next code.";

    /// <summary>
    /// Runs <paramref name="action"/>. When the API refuses it for want of a recent code, asks for one over the
    /// page, then runs it again with the new session and returns that answer. Returns the first refusal untouched
    /// when the person cancels, and any other result untouched.
    /// </summary>
    public async Task<ErrorOr<T>> RunAsync<T>(
        Func<CancellationToken, Task<ErrorOr<T>>> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        var first = await action(cancellationToken);

        if (!first.IsError || !first.FirstError.IsRecentCodeRequired || _isOpen)
        {
            return first;
        }

        var completion = new TaskCompletionSource<ErrorOr<T>>(TaskCreationOptions.RunContinuationsAsynchronously);

        _runAgain = async ct =>
        {
            var again = await action(ct);

            if (again.IsError && again.FirstError.IsRecentCodeRequired)
            {
                return false;
            }

            completion.TrySetResult(again);
            return true;
        };
        _giveUp = () => completion.TrySetResult(first);

        using var registration = cancellationToken.Register(() => _ = InvokeAsync(CancelAsync));

        _isOpen = true;
        await LoadStatusAsync();

        return await completion.Task;
    }

    private async Task LoadStatusAsync()
    {
        _view = View.Loading;
        await InvokeAsync(StateHasChanged);

        var result = await ApiExecutor.ExecuteAsync(
            "Security", "GetTwoFactorStatus", ct => SecurityApi.GetTwoFactorStatusAsync(ct));

        if (!_isOpen)
        {
            return;
        }

        _status = result.IsError ? null : result.Value;
        _view = result switch
        {
            { IsError: true } => View.Unknown,
            { Value.IsEnabled: true } => View.Code,
            _ => View.Off
        };
        _focusCode = _view == View.Code;
        await InvokeAsync(StateHasChanged);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusCode && _field is not null)
        {
            _focusCode = false;
            await _field.FocusAsync();
        }
    }

    private void OnCodeChanged(string code)
    {
        _code = code;
        _fieldError = null;
    }

    private void OnKindChanged(bool isRecoveryCode)
    {
        _isRecoveryCode = isRecoveryCode;
        _fieldError = null;
    }

    private async Task SubmitAsync()
    {
        if (_isBusy)
        {
            return;
        }

        _alert = null;
        _fieldError = null;

        if (string.IsNullOrWhiteSpace(_code))
        {
            _fieldError = _isRecoveryCode ? "Enter a recovery code." : "Enter the code your app shows now.";
            return;
        }

        _isBusy = true;

        var request = new VerifyTwoFactorCodeRequest
        {
            Verification = new VerifyTwoFactorCodeInput { Code = _code, IsRecoveryCode = _isRecoveryCode }
        };
        var result = await ApiExecutor.ExecuteAsync(
            "Security", "VerifyTwoFactorCode", ct => SecurityApi.VerifyTwoFactorCodeAsync(request, ct));

        // Never kept past the call, right or wrong.
        _code = string.Empty;

        if (result.IsError)
        {
            ShowRefusal(result.FirstError);
            _isBusy = false;
            _focusCode = true;
            return;
        }

        var response = result.Value;

        // The API revoked the old refresh token, so this circuit and its cookie switch to the new pair now. An
        // unsaved cookie is not fatal: the circuit works, and the cookie is rewritten on the next refresh.
        var saved = await SessionReplacement.ReplaceAsync(
            new SessionTokens(response.UserId, response.Email, response.AccessToken, response.RefreshToken));

        if (!saved)
        {
            Logger.LogSessionNotSaved();
        }

        // Not cancellable: the old pair is already dead, and the action is the reason the person typed a code.
        var answered = await _runAgain!(CancellationToken.None);

        _isBusy = false;

        if (answered)
        {
            Close();
            return;
        }

        _alert = RefusedAgainMessage;
        _focusCode = true;
    }

    private void ShowRefusal(Error error)
    {
        if (error.Type == ErrorType.Validation)
        {
            _fieldError = error.Description;
        }
        else
        {
            _alert = error.Type == ErrorType.Conflict || error.IsTooManyRequests ? error.Description : GenericMessage;
        }
    }

    private Task CancelAsync()
    {
        if (_isBusy)
        {
            return Task.CompletedTask;
        }

        var giveUp = _giveUp;
        Close();
        giveUp?.Invoke();

        return Task.CompletedTask;
    }

    // Leaves the prompt, dropping every secret and what was said about it.
    private void Close()
    {
        _isOpen = false;
        _view = View.Closed;
        _status = null;
        _code = string.Empty;
        _isRecoveryCode = false;
        _alert = null;
        _fieldError = null;
        _runAgain = null;
        _giveUp = null;
    }

    public void Dispose()
    {
        var giveUp = _giveUp;
        _giveUp = null;
        giveUp?.Invoke();
    }
}
```

`RecentCodeGate.razor.cs` (new, beside the component; holds the log message):

```csharp
namespace Neba.Website.Server.Account.TwoFactor;

internal static partial class RecentCodeGateLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "A recent two-factor code was accepted but the session cookie could not be rewritten. The circuit uses the new session.")]
    public static partial void LogSessionNotSaved(this ILogger<RecentCodeGate> logger);
}
```

`RecentCodeGate.razor.css` (scoped):

```css
.recent-code-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0.6rem;
    justify-content: flex-end;
    margin-top: 1rem;
}
```

`TwoFactorRequiredNotice.razor` (edit): the notice no longer reads claims. Remove `@inject NavigationManager`, the `@using Neba.Api.Contracts.Security`, the `SignInAgain` markup block, the `AuthenticationState` cascading parameter, `_signedInWithCode`, `SignInHref`, `OnInitializedAsync`, and the "Sign in again" link in the `Unknown` block. The view logic becomes:

```csharp
    private enum NoticeView { Hidden, Loading, Off, Unknown }

    // Claims cannot say whether two-factor sign-in is on, so the page passes the status in. When it is on, the
    // gate shows the code form instead and this notice has nothing to say.
    private NoticeView View => this switch
    {
        { IsLoading: true } => NoticeView.Loading,
        { Status: null } => NoticeView.Unknown,
        { Status.IsEnabled: true } => NoticeView.Hidden,
        _ => NoticeView.Off
    };
```

The leading comment of the file changes to say the notice explains why an action needs two-factor sign-in for someone who has it off, and that the API decides what is recent.

### E2E mock (`tests/e2e/mock-api/mock-two-factor.ts`)

Add to `OWN_ROUTES`, reusing `isValidCode`, `session`, `sendProblem` and the existing code constants (the request body is `{ verification: { code, isRecoveryCode } }`; re-check against how `handleReplaceCodes` reads `proof` before coding):

```ts
async function handleVerifyCode(exchange: Exchange, user: TwoFactorUser): Promise<void> {
  const body = JSON.parse(await exchange.deps.readBody(exchange.req)) as { verification?: Proof };
  const proof = body.verification ?? {};

  if (!user.enabled) {
    sendProblem(exchange, 409, 'generalErrors', 'Two-factor sign-in is not on.');
  } else if (proof.code === MOCK_TWO_FACTOR_LOCKED_CODE) {
    sendProblem(exchange, 409, 'generalErrors', 'Too many incorrect attempts. Try again in a few minutes.');
  } else if (proof.code === MOCK_TWO_FACTOR_THROTTLED_CODE) {
    sendEmpty(exchange.res, 429);
  } else if (!isValidCode(proof)) {
    sendProblem(exchange, 422, 'code', WRONG_CODE);
  } else {
    exchange.deps.sendJson(exchange.res, session(exchange, user, WITH_CODE));
  }
}

// in OWN_ROUTES:
  'POST /security/me/two-factor/verifications': handleVerifyCode,
```

### Tests

`tests/Neba.Website.Tests/Account/TwoFactor/RecentCodeGateTests.cs` (`[UnitTest]`, `[Component("Website.Account.RecentCodeGate")]`; host `TwoFactorPageHost` with strict `ISecurityApi`, the real `SessionTokenCache` and `SessionReplacement`, strict `ISessionCookieSync`; a test helper `RecentCodeRefusal` builds the coded `Error.Forbidden` and a helper renders a host component that exposes the gate through `@ref`). Each is a `[Fact(DisplayName = ...)]`:

- `RunAsync_ShouldRunAgainWithNewSession_WhenCodeIsAccepted`: the stub action returns the refusal once and then `"filed"`; the status says on; a correct code is typed and submitted; the cache holds the new tokens; `RunAsync` returns `"filed"`; the action ran twice; the modal is gone; `NavigationManager` did not move.
- `RunAsync_ShouldUseNewTokens_ForLaterCalls`: after success, `SessionTokenCache` returns the new access token for the next call.
- `RunAsync_ShouldSendRecoveryFlag_WhenRecoveryCodeIsUsed`: after the switch link, the request carries `IsRecoveryCode = true`.
- `Prompt_ShouldShowFieldError_WhenCodeIsIncorrect` (422), `Prompt_ShouldShowAlert_WhenLockedOut` (409), `Prompt_ShouldShowAlert_WhenTooManyTries` (429 `Failure` with the `TooManyRequests` code): the prompt stays open, the code is cleared, the action does not run again.
- `Prompt_ShouldStayOpenWithMessage_WhenActionIsRefusedAgain`: a correct code, the action refused again: the "We couldn't confirm your code" alert shows, and a second correct code finishes.
- `RunAsync_ShouldReturnFirstRefusal_WhenCancelled` and `...WhenDisposed`: the action ran once.
- `Prompt_ShouldShowNotice_WhenTwoFactorIsOff`: the set-up link, no code field.
- `Prompt_ShouldOfferRetry_WhenStatusCannotBeRead`: Retry loads the status again.
- `RunAsync_ShouldReturnUntouched_WhenErrorIsAnotherRefusal` and `...WhenResultIsSuccess`: the prompt never opens and `GetTwoFactorStatus` is never called.
- `Prompt_ShouldNotKeepCode_AfterClose`: the markup and component state hold no code after a close.
- A `[Fact]` that an empty field shows "Enter the code your app shows now." and calls nothing.

`TwoFactorRequiredNoticeTests.cs`: delete the "session that used a code should see nothing" and "sign in again" tests; keep Off, Loading and Unknown (the Unknown test no longer expects a sign-in link); add `Render_ShouldShowNothing_WhenTwoFactorIsOn` and `Render_ShouldNotReadClaims_WhenSessionHasMfa` (a host built with `signedInWithCode: true` still renders the Off view).

`TwoFactorProofFormTests.cs`: unchanged and must pass. New `TwoFactorCodeFieldTests.cs` (`[Component("Website.Account.TwoFactorCodeField")]`): label and input kind follow `IsRecoveryCode`; the switch link clears the code and flips the kind, and focuses the input only when `FocusAfterSwitch` is set (the gate in commit 15 sets it; the proof form does not, so its behavior is unchanged); `IsBusy` disables the input and the link; `aria-describedby` names the error and the help id.

`ApiExecutorTests`: a 403 whose body has the problem code returns the coded `Forbidden` (and keeps its detail); a 403 with another or no `code` returns what it returns today; a 429 returns the `TooManyRequests` failure and `IsTooManyRequests` is true. New `RecentCodeErrorExtensionsTests`.

E2E: no spec. The existing `TwoFactor.spec.ts` and `LoginTwoFactor.spec.ts` run unchanged and are the guard for the `TwoFactorCodeField` extraction (they use `#two-factor-code`, `#two-factor-code-error` and `.two-factor-switch`).

### Docs

`docs/help/two-factor-sign-in.md` (docs commit): a section on the prompt: what triggers it, an app code works once, a recovery code is emailed, someone without two-factor sees the set-up link, Cancel leaves the action undone.

### Mockups

- `docs/plans/mockups/recent-two-factor-code/recent-code-prompt.html` (shares `docs/plans/mockups/two-factor-sign-in/mockup.css` and the site theme): one data-capture mockup of the prompt over an example host page. The review bar switches between: app code, recovery code, wrong code, locked out, too many tries, checking, refused again, two-factor off, status unreadable, and after success (the host page stays and shows its own result). Copy never names the time limit, because it lives only in the API. The Confirm button runs the "after success" state and Cancel closes the prompt.

### Not checked yet

- Whether `NebaModal`'s focus handling lets the code input keep focus after the status loads (the gate focuses it after render; if `NebaModal` moves focus to its X button first, the gate focuses with a short deferred call). Proven by the gate bUnit test and one manual run once a page adopts it.
- The exact request body key (`verification`) the mock reads, against how the other mock handlers read `proof`.

## Commit plan

Seventeen commits, in this order. Each one builds and passes its own tests (`dotnet build`, then the tests for the area, with the traits listed under "Implementing this plan"). A commit holds its code and the tests for it. Every message ends with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`. Stage each commit's files by name, never `git add -A`.

The order is for safety as well as for building: the gate (8) and its coded refusal (9) land only after every session path can carry the time (3 to 7), so no session is refused for a time it could not have. The endpoint (10) lands before anything in the UI calls it. The `ApiExecutor` change (12) lands before the gate component (15) that reads it. Shared test infrastructure that a later commit would break (the `MfaGateApiHost` clock and the token factory's time) is added in the commit that first needs it.

1. **Add the plan for recent two-factor codes**
   Files: `docs/plans/recent-two-factor-code.md`, `docs/plans/mockups/recent-two-factor-code/recent-code-prompt.html`.
   Why: the plan and its mockup travel with the work, so a fresh session can read them.

2. **Add the claim and problem-code names for a recent code**
   Files: `src/Neba.Api.Contracts/Security/AuthenticationMethods.cs`, `src/Neba.Api.Contracts/Security/ClaimsPrincipalPermissionExtensions.cs`, tests added to `tests/Neba.Api.Tests/Contracts/Security/ClaimsPrincipalPermissionExtensionsTests.cs` (component `Api.Contracts`) for the `TwoFactorCodeAcceptedAt` reader (valid, missing, unreadable, negative, past year 9999).
   Why: the API and the website share the names; nothing uses them yet.

3. **Store the time of the last code in the refresh-token record**
   Files: `src/Neba.Api/Security/Domain/StoredRefreshToken.cs`, `RefreshTokenStore.cs`, `SessionAuthenticationMethods.cs` (`ContinueCodeTime`), the callers of `RefreshTokenStore.StoreAsync` (`LoginCommandHandler`, `SessionStarter`, `ChangePasswordCommandHandler`, each passing null for now), `tests/Neba.TestFactory/Security/StoredRefreshTokenFactory.cs`, `tests/Neba.Api.Tests/Security/Domain/` tests (old record reads as null, round trip, `ContinueCodeTime` cases).
   Why: the time has a home before anything writes it; an old record still reads as not recent.

4. **Write the time of the last code into the access token**
   Files: `IJwtTokenService.cs`, `JwtTokenService.cs` (required `twoFactorCodeAcceptedAt` parameter, `two_factor_at` claim), every `CreateTokenPair` caller (`LoginCommandHandler`, `SessionStarter` through a new parameter, `RefreshTokenCommandHandler` twice, `ChangePasswordCommandHandler`; each passes null or the stored value as the later commits wire), `TurnOffTwoFactorCommandHandler`, `ConfirmTwoFactorSetupCommandHandler`, `ReplaceRecoveryCodesCommandHandler` and `SignInWithTwoFactorCommandHandler` (all pass null here), `tests/Neba.TestFactory/Infrastructure/TestAccessTokenFactory.cs` (optional time), `JwtTokenServiceTests.cs`, and the existing callers' tests.
   Why: the claim exists and is correct before any path sets it; the parameter is required so no later caller can forget it.

5. **Copy the time of the last code on refresh**
   Files: `src/Neba.Api/Security/RefreshToken/RefreshTokenCommandHandler.cs` (rotation and bridge token pass `stored.TwoFactorCodeAcceptedAt`), `tests/Neba.Api.Tests/Security/RefreshToken/` tests (copied, null stays null, never moves forward).
   Why: a refresh must keep the time and cannot advance it.

6. **Record the time at two-factor sign-in**
   Files: `src/Neba.Api/Security/TwoFactor/SessionStarter.cs` (`StartWithCodeAsync`), `SignInWithTwoFactorCommandHandler.cs`, their tests.
   Why: entering a code at sign-in counts, and nothing else sets the time yet.

7. **Keep the time on password change and new recovery codes**
   Files: `CallerClaimsExtensions.cs` (`CallerCodeAcceptedAt`), `ChangePasswordCommand.cs`, `ChangePasswordEndpoint.cs`, `ChangePasswordCommandHandler.cs`, `ReplaceRecoveryCodesCommand.cs`, `ReplaceRecoveryCodesEndpoint.cs`, `ReplaceRecoveryCodesCommandHandler.cs`, their tests (keeps with `mfa` and two-factor on, none without `mfa`, never created).
   Why: these two paths replace the session and must neither lose the time nor invent one.

8. **Require a code from the last 15 minutes at the two-factor gate**
   Files: `src/Neba.Api/Security/Infrastructure/Authorization/RecentTwoFactorCodeAuthorizationHandler.cs`, `src/Neba.Api/Security/SecurityConfiguration.cs` (swap the handler registration), `tests/Neba.Api.Tests/Security/Infrastructure/Authorization/RecentTwoFactorCodeAuthorizationHandlerTests.cs`, `tests/Neba.Api.Tests/Security/TwoFactor/MfaGateApiHost.cs` (optional `TimeProvider`), `MfaGateAuthorizationTests.cs` (14 minutes passes, 16 refused, no time refused, existing tests get a fresh time).
   Why: the rule changes in one place. This is the "done when" test of 14 and 16 minutes.

9. **Answer a stale code with its own problem code**
   Files: `RecentTwoFactorCodeAuthorizationResultHandler.cs`, `SecurityConfiguration.cs` (registration), `tests/Neba.Api.Tests/Security/Infrastructure/Authorization/RecentTwoFactorCodeAuthorizationResultHandlerTests.cs`, `MfaGateAuthorizationTests.cs` (body `code` and `no-store`; a caller without the permission gets no code).
   Why: the website can tell "a code would fix this" from a missing permission. If the integration test shows FastEndpoints bypasses the handler, stop and revise the plan before going on.

10. **Add an endpoint that takes a two-factor code and starts a recent session**
    Files: Contracts `VerifyTwoFactorCode/*` and `ISecurityApi.cs`; `src/Neba.Api/Security/TwoFactor/VerifyTwoFactorCode/*`, `SecurityMetrics.cs` (`CodeVerifiedAction`), `src/Neba.Api/RateLimiting/RateLimitingConfiguration.cs`; factories `VerifyTwoFactorCodeDtoFactory.cs` and `VerifyTwoFactorCodeRequestFactory.cs`; unit tests for handler and validator; `VerifyTwoFactorCodeEndpointIntegrationTests.cs` (200, 401, 409, 422, 429, claim time, `no-store`, Verify snapshot).
    Why: the one new route, with its rate limit, on top of everything above.

11. **Document the 15-minute rule in the two-factor policy doc**
    Files: `docs/policies/mfa-permission.md`.
    Why: the policy doc must match the gate.

12. **Read the recent-code refusal and the 429 in the API client**
    Files: `src/Neba.Website.Server/Services/ApiExecutor.cs`, `RecentCodeErrorExtensions.cs`, `tests/Neba.Website.Tests/Services/ApiExecutorTests.cs` and `RecentCodeErrorExtensionsTests.cs`.
    Why: the gate needs to tell the coded 403 from other refusals. The 429 message change is called out in the commit body.

13. **Share the two-factor code field between the proof form and a prompt**
    Files: `src/Neba.Website.Server/Account/TwoFactor/TwoFactorCodeField.razor`, `TwoFactorProofForm.razor`, `tests/Neba.Website.Tests/Account/TwoFactor/TwoFactorCodeFieldTests.cs`; `TwoFactorProofFormTests.cs` and the two e2e two-factor specs stay unchanged and must pass.
    Why: a refactor with no behavior change, landed alone so a reviewer can see that.

14. **Stop the two-factor notice reading claims**
    Files: `src/Neba.Website.Server/Account/TwoFactor/TwoFactorRequiredNotice.razor`, `tests/Neba.Website.Tests/Account/TwoFactor/TwoFactorRequiredNoticeTests.cs`.
    Why: a session with `mfa` and a stale code still needs the prompt; only the API knows.

15. **Ask for a two-factor code over the page that needs one**
    Files: `RecentCodeGate.razor`, `RecentCodeGate.razor.cs`, `RecentCodeGate.razor.css`, `tests/Neba.Website.Tests/Account/TwoFactor/RecentCodeGateTests.cs`.
    Why: the shared prompt, proven by bUnit with the real token cache and session replacement.

16. **Add the code verification route to the e2e mock API**
    Files: `tests/e2e/mock-api/mock-two-factor.ts`.
    Why: a later page's Playwright spec finds the route; the existing two-factor specs run unchanged.

17. **Document the recent-code prompt for staff and for the next page**
    Files: `docs/help/two-factor-sign-in.md`, `docs/learnings/blazor-ui.md` (a page wraps a gated call in `RecentCodeGate`, never decides recency from claims, and a website page must not use `MfaPolicyName` to judge recency), and a one-line rule in `CLAUDE.md` under "Blazor and UI" pointing there.
    Why: the help page covers the prompt, and the rule tells the next author how to adopt the gate.

