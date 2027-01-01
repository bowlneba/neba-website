# Backend learnings

Moved from CLAUDE.md. Read the relevant section before changing projections, logging and redaction, caching, EF collection navigations, or emails.

### Lightweight Collection Projections — Naming Convention

When a UI need (e.g. a picker/dropdown) only requires a reduced projection of an existing collection (a few scalar fields instead of the full aggregate graph), check whether an existing query already returns a superset of that data before adding a new query/endpoint. Reuse-and-project-down at the consuming layer is preferred over a parallel lightweight endpoint — e.g. a tournament-linking picker in the news create form reuses `ListTournamentsInSeasonQuery`/`ISeasonsApi.ListTournamentsInSeasonAsync` (already consumed via `ITournamentApiService.GetTournamentsForSeasonAsync` → `SeasonTournamentViewModel`) rather than adding a second, near-duplicate "just Id/Name/StartDate" query — the existing one already returns everything a picker needs, and a second query with the same route shape only invites drift between two sources of truth for the same data.

**If a genuinely new lightweight query/endpoint turns out to be justified** (the existing query is too expensive to call just for a picker, or scoped differently), follow this naming split so the "reduced projection" distinction lives in exactly one place:

- **The DTO/response type** is named with `Summary`/`Summaries` (e.g. `TournamentSummaryDto`, `TournamentSummaryResponse`) — this is the one place that signals "deliberately reduced fields."
- **The query, handler, and endpoint class names — and the route — stay named after the resource itself**, with no `Summary`/`Summaries` suffix (e.g. `ListTournamentsInSeasonQuery`, route `{seasonId}/tournaments`) — matching whatever the "full" operation for that resource would be named, not a variant name. Do not let the operation name double up on the same "reduced" signal the DTO name already carries.

This means a new lightweight query for an existing resource **cannot reuse the same class/route names as an existing heavier query for that resource** without a genuine rename of one of them — check for an existing `List{Resource}` query/endpoint first, since a collision here means either reusing the existing one (preferred, see above) or deliberately renaming the existing "full" variant to something more specific (a larger, higher-risk change touching its existing consumers) rather than inventing a suffix on the new one.

### PII Redaction in Logs

- Taxonomy: `Neba.Api.Compliance.DataTaxonomy` (`src/Neba.Api/Compliance/DataTaxonomy.cs`) — three `DataClassification`s: `Public` (not sensitive, no redaction), `Personal` (identifying but low-risk, partially masked), `Private` (sensitive PII, fully redacted). Extend this taxonomy rather than inventing a parallel one when a new category is needed.
- Attributes: `[PublicData]`, `[PersonalData]`, `[PrivateData]` (`Neba.Api.Compliance.*Attribute`, each wraps `DataClassificationAttribute` for its classification) — apply directly to any `[LoggerMessage]` parameter carrying a bowler's name/email/phone/address or similar. This is the whole convention: no manual masking helpers.
  - Use `[PrivateData]` for values that should never appear even partially (SSNs, payment info).
  - Use `[PersonalData]` for values that are useful to partially see for debugging/support (email addresses, names) — masked to first-character-plus-stars via `StarMaskingRedactor`.
  - Use `[PublicData]` only when you want to document that a parameter was deliberately reviewed and found non-sensitive (it's a no-op redaction-wise — `NullRedactor` passes the value through unchanged); omitting any attribute has the same runtime effect.
- Redactors registered per classification in `src/Neba.Api/Compliance/RedactionConfiguration.cs`, `AddRedaction()`: `NullRedactor` → `Public`, `StarMaskingRedactor` → `Personal` (custom, `src/Neba.Api/Compliance/StarMaskingRedactor.cs` — keeps the first character, stars out the rest), `ErasingRedactor` → `Private`. Called from `InfrastructureConfiguration.AddInfrastructure()`.
- **Gotcha — `builder.Services.AddRedaction(...)` alone does nothing.** It only registers `IRedactorProvider`/`IRedactor` in the container. The `[LoggerMessage]` source generator (`Microsoft.Gen.Logging`, from the `Microsoft.Extensions.Telemetry` package) emits code that reads `state.RedactedTagArray`, which is only populated when the logger itself is an `ExtendedLogger` — and that wrapper is only installed by calling **`builder.Logging.EnableRedaction()`** (from `Microsoft.Extensions.Telemetry`'s `LoggingRedactionExtensions`). Both calls are required; `AddRedaction()` in this codebase wires up both.
- Confirmed empirically: redaction applies to **both** the formatted `Message` string and the structured state tags (`FakeLogRecord.StructuredState`) — there's no separate code path to wire for Application Insights or other sinks, since they all consume the same `ILogger` state.
- `ErasingRedactor.Redact(...)` replaces the value with an **empty string**, not a placeholder token like `<redacted>`. E.g. a `[PrivateData]` parameter with value `"x@example.com"` produces an empty structured tag and an empty substitution in the formatted message.
- **`LoggerRedactionOptions.ApplyDiscriminator` (default `true`) folds the tag name into the value before redacting**, to prevent correlating redacted values across differently-named tags. This means a length-preserving redactor like `StarMaskingRedactor` produces more stars than the source value's own length (source + tag name length) — don't assert on an exact expected length; assert on the pattern instead (first char kept, rest starred, `ShouldNotContain` the original value/substrings).
- **Testing gotcha**: `FakeLogger<T>` constructed directly via `new FakeLogger<T>()` bypasses the DI logging pipeline entirely and never redacts anything, even with a classification attribute on the parameter — because it isn't wrapped by `ExtendedLogger`. Tests asserting on redaction must build a small DI container instead: `new ServiceCollection().AddLogging(l => l.AddFakeLogging().EnableRedaction()).AddRedaction(...).BuildServiceProvider()`, then resolve `ILogger<T>` and `IServiceProvider.GetFakeLogCollector()` from it. See `GoogleWorkspaceEmailSenderTests.SendAsync_ShouldMaskRecipientAddress_InFormattedMessageAndStructuredState` for the pattern. Tests that don't assert on log content (e.g. constructed with a plain `new FakeLogger<T>()`) are unaffected and don't need this.
- `RefitSettings.ExceptionRedactor` in `src/Neba.Website.Server/Services/ApiServicesConfiguration.cs` is an unrelated, pre-existing HTTP-header-scrubbing mechanism — do not confuse it with this feature despite the similar name.

### Password recovery: deliberate exceptions and gotchas

- `ForgotPasswordCommandHandlerLogMessages.LogResetRequestedForUnknownEmail` logs the raw email **without** `[PersonalData]`, on purpose: the address is the evidence needed to recognise and block an enumeration probe. The log also carries a hash, the domain, the client IP and a cleaned user agent. Don't "fix" it, and don't copy the pattern to other log messages.
- The invite and reset token providers need **different `Name` values** (`InviteTokenProviderOptions.Name`). `DataProtectorTokenProvider` derives its protector from the name, so with the default name a 1-hour reset token also verifies as a 1-day invite token (`HandleAsync_ShouldReturnInvalidOrExpiredToken_WhenResetTokenUsedWithInvitePurpose` guards this).
- `UserManager.ChangePasswordAsync` does not count wrong passwords toward lockout. `ChangePasswordCommandHandler` checks the current password with `SignInManager.CheckPasswordSignInAsync(lockoutOnFailure: true)` first. Keep that call.
- The API only sees the visitor's IP because `Neba.Website.Server` forwards `X-Forwarded-For` (`ClientIpForwardingHandler`) and the API trusts it from private networks. Check `RemoteIpAddress` in a real environment before relying on per-IP limits.

### FusionCache Deserialization Recovery

- Cached query DTOs should use serialization-safe types; do not store domain `SmartEnum` instances directly in cached DTO properties.
- Map SmartEnum values to primitives in query projections (for example, `Status.Name` as `string`) before caching.
- `CachedQueryHandlerDecorator` catches cache deserialization failures on plain cached queries, logs a warning, executes the inner handler, and rewrites the cache entry.
- Keep the cache key stable unless explicitly directed otherwise; deserialization fallback handles stale entry recovery.

### EF Core Navigation Fixup — `= []` Collection Initializers Cause `Collection was of a fixed size`

When a domain entity initializes a collection navigation property with `= []` (C# 12 collection expression), the CLR resolves `IReadOnlyCollection<T> Prop { get; init; } = []` to `T[]` (a fixed-size array). EF Core 10's `ClrCollectionAccessorFactory` picks up this array type as `TCollection`, and when navigation fixup tries to call `AddStandalone(array, value)`, it hits `SZArrayHelper.Add` which throws `System.NotSupportedException: Collection was of a fixed size`.

This affects **both sides** of a relationship: adding a `TournamentSponsor` with a concrete `SponsorId` set causes EF to fix up `Sponsor.TournamentsSponsored` (also `= []`), even if you never set `Tournament = tournament` on the dependent.

**Symptom**: `NotSupportedException: Collection was of a fixed size` in the EF Core navigation fixup stack during integration test seeding.

**Fix in tests**: After saving the principal entities, call `_dbContext.ChangeTracker.Clear()` before adding dependent entities. With no tracked principals in the change tracker, EF has nothing to fixup against.

```csharp
await _dbContext.SaveChangesAsync(ct);

var tournamentDbId = _dbContext.Entry(tournament)
    .Property<int>(ShadowIdConfiguration.DefaultPropertyName).CurrentValue;

_dbContext.ChangeTracker.Clear(); // prevents fixup against tracked sponsors/tournaments

var ts = _dbContext.Set<TournamentSponsor>().Add(new TournamentSponsor { SponsorId = sponsorId, ... });
ts.Property<int>(TournamentConfiguration.ForeignKeyName).CurrentValue = tournamentDbId;

await _dbContext.SaveChangesAsync(ct);
```

**Note**: `PropertyAccessMode.Field` / `Navigation().HasField("_sponsors")` does NOT help — EF still determines `TCollection` from the property type, not the backing field type.

**Ordering constraint when combining TournamentSponsors + other dependents in the same test**: Any entities added via navigation properties to already-saved aggregates (e.g. `HistoricalTournamentChampion { Tournament = tournament }`) must be added and saved **before** `ChangeTracker.Clear()`. After the clear, detached entities passed as navigation properties are re-tracked as `Added`, causing a unique constraint violation on re-insert. The required save order for a fully-populated tournament test is:

1. Save all principals (season, bowling center, tournament, sponsors, bowlers)
2. Add `HistoricalTournamentChampion` entries (tournament + bowlers still tracked) → `SaveChangesAsync`
3. Read `tournamentDbId` from shadow property
4. `ChangeTracker.Clear()`
5. Add `TournamentSponsor` entries via shadow FK → `SaveChangesAsync`

**Stable Verify snapshots for tournaments**: Use explicit IDs via the source-generated `TournamentId(string)` constructor (the `ulid-full.typedid` template generates `public PLACEHOLDERID(string value)`). All-numeric ULID strings are valid (e.g. `"01000000000000000000000001"`). Apply the same to `SeasonId`, `BowlerId`, `SponsorId` — any ID that will appear in the snapshot output.

**Root-cause fix, preferred over the `ChangeTracker.Clear()` workaround above**: the `ChangeTracker.Clear()` workaround only helps when a test controls exactly when fixup runs against a *write*. It does nothing for the *read* path — any query that materializes the owner entity directly (e.g. `.SingleAsync(...)` returning the full `Sponsor`) triggers the same fixup when EF auto-includes the owned collection, throwing even with zero writes involved, as long as the collection is non-empty. The actual fix is to stop the property from ever holding an array:

- **Auto-property default** (`{ get; init; } = []`) → initialize with `new List<T>()` instead: `public IReadOnlyCollection<PhoneNumber> PhoneNumbers { get; init; } = new List<PhoneNumber>();`
- **Any fallback assigned into that property** (e.g. `PhoneNumbers = phoneNumbers ?? []` in a `Create()` factory or test factory) needs the same treatment: `phoneNumbers ?? new List<PhoneNumber>()`.
- Prefer the **backing-field pattern** already used by `Tournament._sponsors`/`_articles`/`_oilPatterns` and `SideCut._criteriaGroups` for any collection navigation that also needs mutator methods on the aggregate: `private readonly List<T> _field = [];` (here `[]` is fine — it's target-typed to the concrete `List<T>` field, not an interface, so the compiler doesn't synthesize an array) with `public IReadOnlyCollection<T> Prop => _field;`.

Confirmed and fixed for `Sponsor.PhoneNumbers`, `Sponsor.TournamentsSponsored`, and `BowlingCenter.PhoneNumbers` (all three were `{ get; init; } = []` auto-properties), plus the matching `?? []` fallbacks in `Sponsor.Create()`, `SponsorFactory.Create()`, and `BowlingCenterFactory.Create()`. After the fix, direct materialization of the owner entity with a populated collection (no `ChangeTracker.Clear()`, no projection workaround) works normally — see `CreateSponsorCommandHandlerTests.HandleAsync_ShouldPersistPhoneNumbers_WhenProvided`.

**This fix will not survive `dotnet format`/SonarQube unattended** — `dotnet_diagnostic.IDE0305.severity = warning` in `.editorconfig` ("Simplify collection initialization") actively suggests turning `new List<T>()` back into `[]`, and the pre-push Husky hook runs `dotnet format` and auto-commits any changes it makes. **IDE0028** ("Simplify collection initialization" — the non-target-typed sibling rule, also set to `warning` in `.editorconfig`) makes the identical suggestion and must be suppressed alongside IDE0305 at every one of these sites; suppressing only IDE0305 leaves IDE0028 free to flag (and `dotnet format` free to auto-fix) the same line. Every site fixed above therefore needs **both** of the following, not just one:

1. A `[SuppressMessage("Style", "IDE0305:Simplify collection initialization", Justification = "...")]` **and** a matching `[SuppressMessage("Style", "IDE0028:Simplify collection initialization", Justification = "...")]` on the containing property/method, with the justification (or a preceding `//` comment) explaining the fixed-size-array hazard — see `Sponsor.PhoneNumbers`, `Sponsor.TournamentsSponsored`, `Sponsor.Create()`, `BowlingCenter.PhoneNumbers`, `SponsorFactory.Create()`, `BowlingCenterFactory.Create()` for the pattern.
2. A regression test that casts the default collection instance to `ICollection<T>` and asserts `Add` doesn't throw (`Should.NotThrow(() => mutable.Add(...))`) — this is the only check that actually fails if someone (or a tool) reverts the fix, since a plain equality/count assertion can't distinguish a `List<T>` from a `T[]` with the same contents. See `SponsorTests.PhoneNumbers_DefaultInstance_ShouldSupportAdd_ForEfFixup` / `PhoneNumbers_PropertyInitializerDefault_ShouldSupportAdd_ForEfFixup` / `TournamentsSponsored_PropertyInitializerDefault_ShouldSupportAdd_ForEfFixup` and `BowlingCenterTests.PhoneNumbers_PropertyInitializerDefault_ShouldSupportAdd_ForEfFixup`. Verified by manually reverting `BowlingCenter.PhoneNumbers` to `[]` and confirming the test fails with `NotSupportedException`, then restoring it.

**When introducing a new `= []`-defaulted `IReadOnlyCollection<T>`/`IEnumerable<T>`/`IReadOnlyList<T>` navigation property on any EF-mapped entity** (owned collection or `HasMany`), apply both of the above immediately rather than waiting to hit the exception — the backing-field pattern (point 3 above) sidesteps the whole problem and needs neither suppression nor this style of test, so prefer it for any new collection navigation that also needs mutator methods.

### Email Template Pattern

- Each email is an `internal sealed class` in `{Feature}/Emails/{Name}Email.cs` — primary constructor takes email-specific values, exposes `ToHtmlBody()`.
- `EmailLayout.Wrap(innerHtml)` in `Neba.Api.Email` provides the branded chrome: NEBA blue (`#1a3a6e`) header with logo, white content area, and gray footer.
- The NEBA logo is served as a hosted URL (`https://bowlneba.com/images/neba-logo.png`) — **never use base64-embedded images** in email. Gmail Desktop/iOS/Android and many other clients have zero support for base64 images and strip them entirely. The `Email/Resources/neba-logo.png` embedded resource is no longer used.
- **Use inline styles only** — Gmail strips `<style>` blocks, so all styles must be on the elements themselves.
- **Always `WebUtility.HtmlEncode` user-supplied values** (links, codes) before embedding them in `href` attributes and visible text — prevents broken HTML when the value contains `&`, and guards against injection.
- Brand constants: header/button bg `#1a3a6e`, body text `#444`, muted/footer `#999`, page bg `#e8e8e8`.
- **Adding a new email**: create `{Feature}/Emails/{Name}Email.cs`, take constructor params, call `EmailLayout.Wrap(...)` in `ToHtmlBody()`. No infrastructure changes needed.
- **Mock-verification tests** (`IdentityEmailSenderAdapterTests`): always add `.Verifiable()` to the `Setup` and call `_sender.VerifyAll()` in the Assert block — the SonarAnalyzer (S2699) requires at least one explicit assertion per test.

#### Email HTML Compatibility Rules (from caniemail.com audit)

- **Use `<table>` for layout, not `<div>`** — `max-width` and `margin:0 auto` centering on `<div>` elements don't work in Outlook Windows. Use nested `<table role="presentation">` with `width` attribute and `align="center"` on the outer `<td>` instead.
- **Never use `overflow:hidden`** — only 54% email client support. For rounded corners on the outer container, accept that corners will be square in most clients (cosmetic only).
- **Logo image must be `display:block;margin:0 auto`** — `display:inline-block` has only 57% support (Outlook Windows doesn't support it except `display:none`). `display:block` is safe; centering within a `text-align:center` cell works everywhere.
- **`border-radius` is cosmetic only** — 64% support; buttons and boxes lose rounded corners in Outlook Windows and others. Acceptable degradation.
- **`<body>` has only 40% full support** — 34% of clients strip it entirely (Outlook Windows, Apple Mail, Samsung Email); another 26% replace it with a `<div>`. Any styles on `<body>` (background color, font-family) must be duplicated on the outer `<table>` as a fallback. Background color AND font-family both need to be on the outer table, not just the body.
- **`text-align:center`** is safe; avoid flow-relative values (`start`, `end`) which have ~38% less support.

### Structured logging, enrichers, resource metrics

- `[LogProperties]` on a `[LoggerMessage]` parameter logs each public property as a tag named `<param>.<Property>` (for example `location.Container`). Properties are tags only; they do not appear in the formatted message unless the parameter itself is in the template (its `ToString()` is used). `[PersonalData]`/`[PrivateData]` on the properties are redacted when the pipeline has `EnableRedaction()`; `BlobLocationLoggingTests` shows it. Use `[property: PersonalData]` on positional records.
- Convert a message only when one value object clearly replaces a repeated group of parameters (for example `BlobLocation` for container and path). Renaming tags from `Container` to `location.Container` breaks saved App Insights queries.
- Log enrichers need `builder.Logging.EnableEnrichment()` as well as the `Add*LogEnricher` call, and `AddServiceLogEnricher` is obsolete: use `AddApplicationLogEnricher` plus `AddApplicationMetadata`. Both live in `Neba.ServiceDefaults/Telemetry/LogEnrichmentConfiguration.cs`.
- `Microsoft.Extensions.Diagnostics.ResourceMonitoring` supports Linux and Windows only, so registration is skipped on macOS. Its instrument names are internal, so the meter name is a literal in `TelemetryConfiguration`. `IResourceMonitor` is obsolete; use the instruments.
- Not adopted: `Microsoft.AspNetCore.Diagnostics.Middleware` request logging. Audit.WebApi (`Neba.Api/Auditing`) and OpenTelemetry request telemetry already record each request.

## ImageSharp license (Six Labors)

`SixLabors.ImageSharp` is licensed. A **Release** build without a license fails (`No Six Labors license found`); Debug builds only warn, so a missing license can pass locally and fail in CI.

- **Local:** put `sixlabors.lic` in the repo root. It is git-ignored; never commit it. `Directory.Build.props` points `SixLaborsLicenseFile` at it, because the package only searches inside each project folder.
- **CI/CD:** the `SIXLABORS_LICENSE_KEY` repository secret holds the full text of the license file. `ci.yml`, `sonarcloud.yml`, `cd.yml`, and `hotfix.yml` export it as an environment variable, and `Directory.Build.props` maps it to `SixLaborsLicenseKey`. New workflows that build or publish `Neba.Api` need the same. Dependabot runs need the secret under Dependabot secrets too.
- **Use:** `IImageResizer` (`ImageSharpResizer`) decodes, applies EXIF orientation, shrinks to a maximum side (never enlarges), strips EXIF/XMP/IPTC, and re-encodes in the decoded format. It judges the type by the decoded format, not the client's `Content-Type`. Stage its output with the `Stream` overload of `IUploadStagingService.StageUploadAsync`.

### Bowler memberships

- A bowler owns its memberships (`Bowler.AddMembership`). The eligibility rules read the loaded `Bowler.Memberships`, so every handler that adds one must load the bowler with `Include(b => b.Memberships)`. A bowler loaded without them passes every rule.
- `Bowler.AddLegacyMembership` copies a legacy record as stored (no eligibility rules, cost and dates untouched). Skip legacy `System Import` (id 8) before calling; resolve the type with `MembershipType.TryFromLegacyId`.

### Deceased bowlers

`Bowler.IsDeceased` is set once by `Bowler.MarkDeceased()` and never cleared. Marking drops the email, cuts the address down to region and country, and clears `LegacyAddressText`. The sync sets the mark from the Software and never clears it, and applies it even when it rejects the row's name (`ApplyLegacyDeceasedMark`). The website returns no email or deceased mark from any endpoint, and no bowler address except from the address endpoints behind `Bowlers.ViewAddresses` (`BowlerContactExposureTests` lists the allowed type and property pairs). One named exception: the 1099 earnings list's `LeftOutReasons` (`deceased`, `outsideUnitedStates`), served only by endpoints behind `Tax.ViewReadiness`; a test pins that no other endpoint reaches the property. A staff-only read may say that a bowler cannot be chosen, without the reason. One exception (decided 2026-12-17): the Pay page, behind `Tax.ViewReadiness`, tags a payee who cannot be chosen "Deceased"; its response still carries only `CanBeChosen`. Pay writes of one tax year share `TaxPayLock`.

Every new bowler search or picker must decide whether deceased bowlers come back. Filter by name in the query (`.Where(bowler => !bowler.IsDeceased)`). Do not add a global EF query filter: it would drop deceased bowlers from results, titles and the Hall of Fame. Do not add an `includeDeceased` option to a public endpoint: it would let anyone learn who has died. A future admin search that must show them gets its own protected route.

| Where | Deceased? | Change |
| --- | --- | --- |
| `GET /bowlers` (`SearchBowlers`): team eligibility picker and Series point list Add | No | Filtered |
| `ListEligibleBowlers` (public Invitational list) | No | Filtered |
| `ListStageResults` (stage override Add picker) | No | Filtered (`StageResultRowsReader.ReadAsync` only) |
| `CreateStageOverride` and `CreatePointsListOverride` kind Add; `ReplaceFinalist` incoming bowler | No | Refused with 422 `Series.Bowler.NotSelectable` |
| Replace-a-finalist choices (`GET /series/{id}/advancement`, behind `CanViewSeriesAdvancement`) | No | `CanBeChosen` is false; the page leaves them out. The field says nothing about why |
| `CreateStageOverride` kind Clear, point list Clear, `ReplaceFinalist` outgoing bowler | Yes | None: removes a bowler already there |
| `CheckTeamEligibility` | Yes | None: looks up an ID already chosen |
| Series advancement (`ReadForTournamentsAsync`, `ReadHistoricalAsync`) | Yes | None: history |
| Season stats, champions, bowler titles, Hall of Fame, every other `/legacy` and stats job | Yes | None: history, matched by legacy ID |
| Future: add a Hall of Famer on the website | Yes | Own protected route |
| `ListBowlerAddresses`, `GetBowlerAddressCounts` (behind `Bowlers.ViewAddresses`) | No | Filtered in `BowlerAddressPredicates.ClassifyAddresses` |
| Tax record search on Earnings (behind `Tax.ViewReadiness`; calls `SearchBowlers`) | No | None: the deceased are left out of 1099 filing, so staff have no check to run for them |
| `GetBowlerAddress` | No | 404, the same as an unknown bowler |
| `SaveBowlerAddress`, `ResendBowlerAddress` (behind `Bowlers.VerifyAddresses`) | No | 404, the same as an unknown bowler; the domain methods refuse too |
| `SendBowlerAddressToSoftware` job | No | Stops; also refuses a row the Software marks deceased |
| `ListSidePrizeFunds` winner picker (behind `Tournaments.ManageSideFunds`) | Yes | None: history; it lists bowlers with a result in that tournament |
| `ListRegisteredBowlers` (the fine picker, behind `Fines.Give`) | No | Filtered by `!bowler.IsDeceased` in the handler |
| `GiveFine` | No | Refused with 422 `BowlerFine.Bowler.NotSelectable` |
| `ListNonRenewals` (#304) | No | Filtered by `!bowler.IsDeceased` in the handler |
| `GetMemberCounts`, `GetFirstSeasonCounts` (#304) | Yes | None: counts of who held a membership that year, so a bowler who has since died stays in the history |
| 1099 earnings (`YearlyEarningsReader`) | Left out | List them with the reason |

Date of birth stays on a deceased bowler: the Senior, Super Senior and Youth Bowler of the Year races compute age from it for every past season.

### Season stats calculator performance

Unmeasured, sized by reading the code (about 1k members, a few hundred bowlers per season, a few thousand qualifying rows): `BowlerSeasonStatsCalculator.Compute` is fast enough today. We plan to move stats calculation off the Software, so if stats generation slows down or you port it, look here first:

- `ComputeFieldAverage` filters all qualifying rows once per bowler (O(bowlers x rows)); sum per tournament once instead.
- `eligibleTournamentIdsForBowler` is a `List<int>` used in `Contains` inside `Where`; use a `HashSet<int>`.
- `GenerateSeasonStatsJob` loads every membership for the season's bowlers (all years), and rewrites the whole season on each tournament completion.
- Before optimizing, time the Software queries, `Compute` and `SaveChangesAsync` separately; the job has no per-phase timing yet.

## Domain events

Four events exist: `TournamentResultsRecorded`, `TournamentSquadsChanged`, `SquadScoresReplaced` (all in `Features/Tournaments/Domain`) and `SeasonStatsGenerated` (`Features/Stats/Domain`). The Series feature handles all four.

### Publishing

- Enqueue every event through `IDomainEventPublisher`. The save interceptor and the legacy jobs (`SyncTournamentResultsJob`, the score sync, the stats job) use it too. Never call `IBackgroundJobClient` for an event job. `FeatureBoundaryTests` (`OnlyDomainEventPublisher_ShouldEnqueueDomainEventJobs`) fails if any other class does. So an outbox can replace `DomainEventPublisher` and nothing else.
- `DomainEventDispatcherInterceptor` publishes in `SavedChanges` and clears each aggregate's events first. A save that throws never publishes.
- EF calls `SavedChanges` even when a save writes no rows. The explicit `PublishAndClear` in `SyncTournamentResultsJob` is a safety net. It is safe to call twice, because the interceptor already cleared the events.
- If publishing fails partway, an earlier event can be enqueued twice on the retry. That is fine because handlers are idempotent.

### Handlers

- Each event type has exactly one `IDomainEventJob<T>`, because the Hangfire activator resolves one implementation. `EveryDomainEvent_ShouldHaveExactlyOneHandler` enforces it.
- The event lives in the publishing feature's `Domain` namespace. The handler lives in the consuming feature (`Features/Series/AdvanceOnResultsRecorded`, `AdvanceOnSquadsChanged`, `AdvanceOnSquadScoresReplaced`, `AdvanceOnMatchPlayReplaced`, `BackfillOnSeasonStatsGenerated`).
- Handlers must be idempotent. Redelivery recomputes the same result.
- An event carries only typed IDs. No collections, no SmartEnum instances. Hangfire serializes the typed IDs through their `TypeConverter`. `DomainEventSerializationTests` round-trips each event; add one for every new event.

### No outbox (#56)

The transactional outbox is deferred, not rejected. A crash between commit and enqueue loses the event. The affected Stage then shows "Not computed yet" until the next event or an admin Recompute. Handlers are idempotent, so we build no outbox or inbox yet.

Revisit with each new domain event: build the outbox or close #56. Option C (a custom outbox table) fits the publisher seam, because the legacy jobs publish outside any aggregate.

### Series advancement lock

- Every writer of a Series' advancement state takes the keyed lock `SeriesAdvancement.LockKey(seriesId)` through `IKeyedLockProvider`. Admin requests wait `AdminLockWait` (10 s) and jobs wait `JobLockWait` (60 s). On timeout the call returns the `Busy` error.
- `[DisableConcurrentExecution]` locks on the job's type and method, not its arguments, so it cannot lock one Series at a time. The keyed lock is Hangfire's `AcquireDistributedLock`, the same call `EnqueueOnce` uses.
- Load the Series after you take the lock, so a run that queued behind another sees what that run saved.
- `Series.Version` is the stale-write guard (an EF concurrency token). A write that skips the lock, or an edit based on an old page, fails on it. `SeriesConcurrency.SaveOrConflictAsync` turns the `DbUpdateConcurrencyException` into a 409.
- `HangfireKeyedLockProvider` reads the static `JobStorage.Current`, so it has no test yet.

## Team eligibility feature

- `EF.Functions.ILike(match, pattern)` with no escape argument did not honor a backslash-escaped `%`, `_` or `\` against Npgsql (a name with a literal `%` never matched). Pass the escape character: `ILike(match, pattern, "\\")`. The bowler search handler does, and its tests cover each wildcard.
- A class a use case needs from another feature belongs in the using feature's namespace. `FeatureBoundaryTests` reads a feature's root namespace (`Neba.Api.Features.Bowlers`), not only its use-case folders, as use-case code. So `BowlerTitlesReader`, which the tournament eligibility check needs, lives under `Features/Tournaments` instead of `Features/Bowlers`.
- `FeatureBoundaryTests` matches a generic type by its printed name. Two features that each write `IRuleBuilder<T, int>` in a shared request rule fail it with a false cross-feature dependency. Give the new rule's type parameter another name (`MembershipYearRequestRules` uses `TRequest`).
- `Tournament` is public, so a type in its `Create`/`Update` signature (`PreviousTournamentFacts`) must be public too; `PropertyBuilder.IsUlid` needs a non-nullable struct, so a nullable typed ID column (`PreviousTournamentId`) is configured with `HasColumnName`/`HasMaxLength`/`IsFixedLength` directly.
- A bowler search or any per-keystroke query needs its own rate-limit policy (`bowler-search`, 60 a minute per IP for anonymous callers, `RateLimiting:BowlerSearch*`; signed-in callers get their own bucket at the authenticated ceiling); the group's public policy is 100 a minute.

## Writing to the Software's database

The website reads the Software's database. It writes there rarely, and only through a separate write login (secrets `LEGACY_DB_WEBSITE_USERNAME` and `LEGACY_DB_WEBSITE_PASSWORD`). #295, address write-back, is the first use.

- The write login holds column grants only: SELECT on the columns a job reads or compares, UPDATE on the columns it changes. UPDATE alone is not enough, because the `WHERE` needs SELECT. It has no schema-wide grant and no role, and it must never reach the SSN column.
- **A new write needs new grants.** When a ticket adds a table or column to write, list the exact columns in the ticket and give the product owner the `GRANT` script to run. The deploy does not run it. Run it before the code deploys, or the job fails on permissions.
- Run the script on every copy of the database too, such as one staging uses.
- Remove a grant when the code that needed it goes away. Use `REVOKE`. A `DENY` on the schema overrides the column grants.
- Check the result with `sys.database_permissions`, `sys.database_role_members`, and `HAS_PERMS_BY_NAME` under `EXECUTE AS USER`. Test at least one column the login must not touch.

## Address verification

- Coordinates are trusted only from the protected match token (`IAddressMatchProtector`, one hour). Never accept coordinates from a request.
- Addresses never appear in URLs, logs, telemetry or alerts. Audit stores non-GET bodies, so mark address and token properties in those contracts `[PrivateData]` (`[PersonalData]` keeps the first character). Validation messages never repeat a value.
- Every address response uses `NoStorePreProcessor<TRequest>`.
- An unavailable lookup answers 200 with `isAvailable: false`, so nothing retries it.
- A read that embeds a bowling center's address carries the `neba:bowling-centers` cache tag; the center address save evicts only that tag.

## ULID validation

- Since Ulid 2.0, `Ulid.Parse`/`TryParse` reject `I`, `L`, `O`, `U` and values above `7ZZZ...`, and a typed ID's constructor throws on them. Check request IDs with `MustParseAsUlid()` (a length check is not enough, it gives a 500), and use real ULIDs in OpenAPI examples.
- A cached query that reads bowler data (names, memberships) must carry the `neba:bowlers` tag; the bowler and membership jobs evict that tag only.

## Known performance limits (reviewed 2026-11-15, nothing to do at current table sizes)

Found in the v1.2.0 performance review. Each is fine at today's and the near-term projected row counts. Look here first if search or the Hall of Fame page slows down.

- **Bowler search scans the table.** `SearchBowlersQueryHandler` runs two `ILike` matches joined by `OR`: `FirstName + " " + LastName`, and `Nickname + " " + LastName` for bowlers with a nickname. Both start with a leading `%`, so the `(LastName, FirstName)` index cannot serve either. Results stop at 20, the picker waits for 3 characters and debounces 300 ms, and the `bowler-search` rate limit applies. If the `bowlers` table reaches tens of thousands of rows, add a `pg_trgm` GIN index on **each** concatenated expression. An index on only one leaves the other branch of the `OR` scanning the whole table.
- **Hall of Fame points caches evict on every bowler change.** `ListPoints` and each `PointsDetail(bowlerId)` carry the shared `neba:bowlers` tag, so any bowler or membership job evicts all of them. A list miss runs about 6 queries (every title win, award and induction). If sync windows cause repeated cold loads, evict only on name or membership-type changes instead of the shared tag.
- **Membership dashboard (#304).** Unmeasured; fine at about 1k members a year. `MembershipYearReader` filters and groups `bowler_memberships` on `EndDate`, which has no index (only bowler and `StartDate` do); add one in a later migration if the table grows. The member counts, state counts and `ListNonRenewalsQueryHandler` filter, sort and page in SQL, so `EndDate` is the only missing index. Neither reader is cached; add an `ICachedQuery` if load shows up.

## Identity `ConcurrencyStamp` is not a page version

Sign-in, sign-out, a failed password and any token write give a user a new `ConcurrencyStamp`. An edit page that used it as its version refused saves nobody had conflicted with, and writing a new one from an admin save made an overlapping sign-in lose its token write. `UpdateUser` builds the version from what the page shows (`UserAccountVersion`) and queues two saves on a row lock (a no-op `ExecuteUpdate` inside a transaction). `UserManager` returns a failed `IdentityResult` rather than throwing, so check it.

## Per-endpoint rate limits on grouped endpoints

- FastEndpoints applies a group's conventions after the endpoint's own, and the limiter reads the last policy on the endpoint. A plain `RequireRateLimiting` on a grouped endpoint loses to the group's `public` policy. Use `RequireOwnRateLimiting` and prove it with a test on a real FastEndpoints host (`tests/Neba.Api.Tests/RateLimiting/`).

## Value tuples in cached values

- Value tuples keep their data in fields, so without `IncludeFields = true` on the cache's `JsonSerializerOptions` they come back from L2 as `{}`. `CachingConfiguration` sets it; keep it, and prefer a record for a new cached value.

## Failed sign-in count and two-factor users

- Never call `ResetAccessFailedCountAsync` after a password check alone. Identity clears the count itself for a user without two-factor sign-in. For a two-factor user only a correct code may clear it, or whoever knows the password can reset the count and keep guessing codes.

## SSN on file (1099 earnings)

- `BowlerSsn` is read only through `BowlerSsnStore`, with two exceptions. `Features/TaxReporting/TinSsnReader` reads the hash and ciphertext for a TIN check. `Features/TaxReporting/SsnOnFile` selects bowler ids from `bowler_ssns` and nothing else, so a list query never names `ssn_encrypted` or `ssn_hash`. Never return the value, its last four digits, its ciphertext or its hash. Only `BowlerPiiSecrets` takers listed in `SsnSecretAccessTests` may decrypt or hash.
- `BowlerSsnAccessTests` allows `SsnOnFile`, `BowlerSsnQueryIsolationTests` checks the SQL of every TaxReporting reader, and `SsnExposureTests` lists the response properties whose names contain "Ssn" (a count or the yes/no flag). A new response property with that name needs an entry there on purpose.
- Tax reporting never caches (no `ICachedQuery`): names beside amounts and TIN statuses are private financial data, and every response is `no-store`.
- A TIN check is never resent: no retry in `TaxBandits` or in the website's client. A lost reply stays Pending until `RefreshPendingTinChecks` settles it, because a second send can spend a try. That job recurs only while a check waits: the send turns it on and a run with nothing left turns it off. TaxBandits counts tries by SSN, so `BowlerTaxProfile` does too.
- Once the website owns a name and SSN, the Software sync records the differing field names and copies neither (`UpdateBowlerSyncJob`, the SSN import). Staff actions, TIN checks and the SSN import take that bowler's TIN lock before writing. The Software sync jobs don't: row versions catch those races, so a write that may verify tracks or touches the bowler and a sync already in flight fails and retries.

## 1099-NEC pay (#301)

- The pay entry count is paid registrations, one per bowler per squad, for every format. Never divide it by team size.
- A deceased bowler cannot be given a new pay amount (422). Changing or removing one already saved is allowed: it is history. The picker is `GET /bowlers`.
- The audit store redacts private columns, so it cannot show what an amount was. Amount history needs its own table (`tax_pay_amount_changes`).

## .NET 11: `double` to `decimal` conversion keeps full precision

.NET 10 rounded a `double` to 15 significant digits when converting it to `decimal`. .NET 11 keeps the exact binary value, so `(decimal)(2.0 / 3 * 3.3)` is `2.1999999999999997335464740900` rather than `2.2`. A value on a rounding boundary can then store differently: an average finish of 23/20 became `1.1499999999999999...`, which a `numeric(5,1)` column stores as `1.1` instead of `1.2`. Compute in `decimal` from integers, or round explicitly. The same change alters `Bogus` decimal values, which is why seeded snapshots changed with the upgrade.

## .NET 11: typed responses in FastEndpoints summaries

A description-only `Response(429, "...")` registers response metadata with no body type. On .NET 11 it can win over the typed `Produces` declaration and remove the schema from the OpenAPI document. Declare the type: `Response<ProblemDetails>(429, "...", "application/problem+json")`.

## Response compression

The API compresses anonymous `GET` responses only (`Compression/ResponseCompressionConfiguration.cs`). Compressed size over HTTPS can leak content (BREACH), so a request with `Authorization`, `Cookie` or an `access_token` query value (the background jobs dashboard signs in that way), and every non-`GET`, stays plain. Do not widen this to signed-in responses, and do not add an anonymous `GET` that returns a secret. A .NET caller gets compression only if its handler sets `AutomaticDecompression`; the website's API clients do.

## Live updates

The path, endpoints and limits are in `docs/architecture/live-updates.md`.

- `ExecuteUpdate`, `ExecuteDelete` and the synchronous `SaveChanges` send no message: `LiveUpdateInterceptor` reads the change tracker in the async save. Open pages catch up within 60 seconds.
- The message is not a domain event. Do not raise one for it, queue a job for it, or send it through `IDomainEventPublisher`.
- Do not save registrations, squads or tournaments inside your own transaction without reading the interceptor. Inside one, a failed `pg_notify` would make Postgres refuse the commit.
- A rule added to the interceptor runs in every save. A failure there must never fail the save.

## Dates, times and `NebaTime` (#395)

Storage is UTC. NEBA events happen in U.S. Eastern time, so every Eastern date or time comes from `NebaTime` (`Neba.ServiceDefaults/Time`), which uses NodaTime's own zone rules and not the machine's.

- **Tournament dates stay `DateOnly`.** They are dates with no zone. NodaTime only converts between instants and dates or clock times; no NodaTime type is stored, so there is no Npgsql NodaTime plugin.
- **`TimeProvider` stays the clock.** There is no `IClock` bridge: pass the injected `TimeProvider` to `NebaTime.Today`. Tests use `FakeTimeProvider` at an instant where the UTC and Eastern dates differ, such as `2027-01-01T03:00Z`.
- **`ClientTimeZoneService` stays**, for times on the visitor's own clock: an article's publish date and an oil pattern's reveal time.
- **`NebaTime.FromEasternClock`** reads a clock time with no offset (the Software's squad times). A time the clocks skip moves forward by the gap; a time they repeat is the second, standard time one.
- **`ClientTimeZoneService.ToUtcAsync`** differs for a skipped time: it throws, so the form can reject what the person typed.
- `LegacyTimeZones.Eastern` still reads the machine's zone data, because Hangfire schedules need a `TimeZoneInfo`. The default `aspnet` image has it; a chiseled or Alpine image might not.
