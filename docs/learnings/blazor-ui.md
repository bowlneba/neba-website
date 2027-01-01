# Blazor and UI learnings

Moved from CLAUDE.md. Read the relevant section before changing Blazor components, forms, or pages.

### Custom Interactive Blazor Server Inputs — Keyboard Handling Must Live in JS, Not C#

When building a custom input component (`InputBase<T>` subclass) that needs synchronous per-keystroke behavior — auto-advance between segments, filtering keys, navigating on a separator character — **do not** drive that behavior with server-side C# event handlers (`@onkeydown`, `ElementReference.FocusAsync()`), even though it works fine in manual testing.

**Why**: Blazor Server round-trips every event over SignalR. A C#-driven `FocusAsync()` call to move focus to the next segment is asynchronous and network-latency-bound. Real (or automated) typing at normal speed can send the next keystroke before the previous round-trip's focus change has been applied client-side, landing digits in the wrong element. This was found building `NebaDateInput.razor` (see below): typing `9/5/2026` with a fast automated Playwright script scattered digits across the wrong segments (`day` got `20`, `year` got `26`) even though the identical logic worked correctly when each keystroke was typed slowly. It reproduces with real typing speed too, not just fast automation — the race is inherent to the round-trip, not a test artifact.

A second, related trap: even without the focus race, letting the browser's default keydown action fire (e.g. inserting a literal `/` character) while a C# `oninput` handler sanitizes it back to the *same string* as the previous render causes Blazor's virtual-DOM diff to skip updating the real DOM — the stray character stays visibly stuck in the input even though the bound C# state is correct. `preventDefault` can't be applied conditionally per-key via Razor's static `@onkeydown:preventDefault` directive (it's fixed per render, not per keystroke), so this can't be patched from the C# side either.

**Fix — do all interactive keyboard handling in a colocated JS module** (`Component.razor.js`, matching the existing `RichTextEditor.razor`/`.razor.js` pattern): attach native `keydown`/`input` listeners directly in JS, handle digit filtering/auto-advance/segment navigation/backspace synchronously with zero network round-trips, and call `preventDefault()` selectively per key inline (trivial in JS, not expressible in Razor). JS reports the final composed value back to .NET via a single `[JSInvokable]` method (e.g. `NotifySegmentsChanged`) — .NET is a passive listener that only computes/validates the resulting value, never drives focus or interaction itself.

**Testing implication**: bUnit renders the component tree but does not execute real browser JS, so bUnit tests for a component built this way cannot simulate typing via `.Change()`/`.Input()` on the DOM — call the `[JSInvokable]` method directly on the component instance instead (`cut.InvokeAsync(() => dateInput.Instance.NotifySegmentsChanged(...))`), same pattern as `RichTextEditorTests.NotifyContentChanged`. The actual keyboard-interaction logic (auto-advance, `/` navigation, filtering) needs to be covered by Jest tests against the `.razor.js` file directly (jsdom does execute real JS), not by bUnit.

Applied in `NebaDateInput.razor`/`.razor.js` (`src/Neba.Website.Server/Components/`), which replaces `InputDate` for `DateOnly?` fields — see `docs/plans/create-tournament.md`'s Components section for the full story (this started as a Safari-only bug report: WebKit's native `<input type="date">` doesn't reliably auto-advance segments when typing, unlike Chromium/Firefox).

### Dirty Form Guard — Warn Before Losing Unsaved Changes

Every data-entry page (any page with an `EditForm`, file uploads, or similar user input) must warn the user before they lose unsaved changes via Cancel, in-app navigation, or browser refresh/close/address-bar navigation. Use the shared `Components/DirtyFormGuard.razor` component — do not hand-roll this per page.

**How it works**:

- `<DirtyFormGuard IsDirty="@_isDirty" />` wraps Blazor's built-in `<NavigationLock>`:
  - `ConfirmExternalNavigation="@IsDirty"` triggers the browser's **native** "leave site?" dialog for refresh, close, address-bar navigation and full page loads — this is built into Blazor and cannot be customized (no custom JS/`beforeunload` interop needed or possible).
  - `OnBeforeInternalNavigation` intercepts navigation the page itself starts (a Cancel button's `NavigationManager.NavigateTo(...)`), calls `context.PreventNavigation()`, and shows a custom `ConfirmActionModal` ("Discard unsaved changes?" / Leave / Stay). Confirming re-issues the navigation and lets that target pass, even if the check runs for it more than once. The next navigation to any other target is guarded again, so a page that stays open across navigations (a list beside a form) keeps its guard.
  - `KeepsForm` names the navigations that keep the form and its input on screen, such as paging that list; they pass with no prompt.
  - **`NavigationLock` alone misses link clicks and browser Back.** `Routes.razor` renders statically, so a click on a link (and Back or Forward) is the router script's own affair and no `OnBeforeInternalNavigation` runs. `NavigationLock` hears only `NavigationManager.NavigateTo` from the page. `DirtyFormGuard.razor.js` covers the rest: it holds the click or the step and asks the guard (`MayFollow`).
    - Chrome runs window `popstate` listeners in the order they were added, capture or not. The hook is therefore `wwwroot/js/navigation-hold.js`, a classic script that `App.razor` loads before `blazor.web.js`. Keep that order.
    - Chrome raises the native prompt for a link that only opens another app (`otpauth:`, `mailto:`, `tel:`). The script quiets it for a moment on such a click.
    - A held click is only marked handled (`preventDefault`), not stopped, so other listeners such as the portal's drawer still hear it.
    - A bUnit test cannot show any of this: its navigation fake is not a browser. Prove a guard change in Playwright (`UnsavedChangesGuard.spec.ts`).
- The **page** owns dirty-tracking and passes the result in — the guard has no opinion on how dirty state is computed. Pattern (see `CreateArticle.razor`):
  - Create the `EditContext` explicitly in the constructor (`EditForm EditContext="_editContext"` instead of `Model="_model"`) and subscribe `_editContext.OnFieldChanged += (_, _) => MarkDirty();` — this covers any field bound through an `InputBase` descendant (`InputText`, `InputSelect`, `InputDate`, etc.) for free.
  - Anything **not** wired through `EditContext` needs an explicit `MarkDirty()` call: components that aren't `InputBase` (e.g. a custom `RichTextEditor` using plain `Value`/`ValueChanged`, not `@bind-Value` through an Input component), raw `<select>`/`@onchange` bindings, file upload add/remove callbacks, etc.
  - Reset `_isDirty = false` right before navigating away after a **successful** save — otherwise the guard fires again on the post-save `NavigateTo`.
  - Unsubscribe `_editContext.OnFieldChanged` in `DisposeAsync`.
- **Clearing the flag and navigating in one step**: Blazor holds the render until the event handler first yields, and `StateHasChanged()` inside it does not change that, so the guard's `IsDirty` is still true when `NavigationLock` runs. Pass `KeepsForm` a method that reads the page's state when asked (see `BowlerAddresses.razor.cs`).
- **A page with query parameters hears the next page's address before it is removed.** The parameters arrive empty. A page that navigates on its own (opening the first row of a list) must first check that the path is still its own, or it pulls the person back after **Leave**.
- Login/credential-only forms are excluded — losing a half-typed password isn't the kind of "lost work" this guards against.

Enforced going forward via `.github/instructions/pull-request-review.instructions.md` (Blazor section + Review Checklist).

### Required-Field Indicator — Mark Required, Not Optional

A bare asterisk next to a label is no longer the right pattern: it isn't reliably announced by screen readers, and its meaning ("required"? "important"? a footnote?) isn't self-evident without a legend. Current guidance (WCAG, GOV.UK, USWDS) is to mark the *minority* case in visible text, not a symbol.

**Decision for this app: always mark required fields with the text "(required)"**, never optional fields. This was chosen over "mark optional fields" (the more common guideline when a form is mostly required) because an audit of the app's five real forms showed the opposite is true here — Sponsor forms are ~87% optional (3 of ~23 fields required), so marking optional fields there would tag most of the form instead of the few fields that actually matter. Marking required fields instead stays cheap on every form regardless of its required/optional ratio (3–4 tags at most).

**How it works**: use the shared `Components/FormLabel.razor` component instead of a bare `<label>` — do not hand-roll labels on new form fields.

```razor
<FormLabel TargetId="name" For="@(() => _model.Name)">Name</FormLabel>
<InputText id="name" @bind-Value="_model.Name" class="neba-input" placeholder="Sponsor name" />
```

- `TargetId` renders the label's `for` attribute, same as a plain `<label>`.
- `For` is an expression identifying the bound model property (same pattern as `ValidationMessage`'s `For`). `FormLabel` reflects on it via `FieldIdentifier.Create(For)` to check for a `[Required]` `DataAnnotation`, and renders "(required)" automatically when present — there is no manual `IsRequired`/`IsOptional` parameter to set, so the label can never drift out of sync with the model's actual validation attribute.
- Labels for fields that aren't bound to a `[Required]`-annotated model property (file uploads, custom pickers with a plain `<select>`, checkboxes) stay as plain `<label>` — `FormLabel` only applies where there's a real `For` expression to reflect on.
- **Login/credential-only forms are excluded**, same rationale as the Dirty Form Guard exception above: when every field on a form is required (e.g. `Login.razor`), tagging all of them adds no information, so those forms keep plain `<label>` elements with no indicator at all.

Applied to `CreateSponsor.razor`, `EditSponsor.razor`, `CreateArticle.razor`, `EditArticle.razor`, `CreateTournament.razor`. `Login.razor` intentionally left unmarked (see exclusion above).

### Razor @code Block — Parser Limitations

Two patterns that break Razor's lexer even inside `@code { }` blocks:

1. **Relational patterns `< N =>` in switch expressions** — `<` followed by a space then a digit is misread as an HTML tag start, causing the brace tracker to prematurely close the `@code` block. Use `if`/`else` with `>=` instead (e.g., `if (pct >= 90) return "full";`). `<=` (less-than-or-equal) is NOT affected — only bare `<` followed by a space.

2. **String interpolation with `{}` inside @code** — `$"prefix:{expr}suffix"` braces inside string interpolations in `@code` can confuse the Razor brace counter. Use string concatenation instead: `"prefix:" + expr + "suffix"`.

3. **Component attribute values always need `@` for C# expressions** — `Foo="fieldName"` passes the literal string `"fieldName"`, not the field's value. Always write `Foo="@fieldName"` for fields/properties, `Foo="@(expr)"` for expressions with operators (e.g. null-forgiving `!`, null-coalescing `??`).

4. **Blazor parameters use `[EditorRequired]` not C# `required`** — the `required` keyword on Blazor `[Parameter]` properties causes compile errors (CS0246/CS7014). Always use `[Parameter, EditorRequired]` with a default initializer (`= default!;`, `= string.Empty;`, `= [];`).

### List Page "Add New" Pattern — Floating Action Button

Any admin-gated list page on the public site (News, and future Sponsors/Bowling Centers/etc. admin views) uses the shared `FabCreateButton` component (`Neba.Website.Server/Components/FabCreateButton.razor`) as its "create new" entry point — a circular button fixed to the bottom-right of the viewport (`.neba-fab` in `wwwroot/neba_theme.css`), not a button embedded in the page's gradient title bar. Usage:

```razor
<AuthorizeView Policy="@Permissions.CreateArticle.PolicyName">
    <Authorized>
        <FabCreateButton Href="/news/new" Label="Create Article" />
    </Authorized>
</AuthorizeView>
```

`Href` is the create-page route; `Label` is both the accessible name and hover tooltip (e.g. "Create Article", "Add Sponsor"). This was chosen over embedding the button in the gradient `page-title-bar` because a solid/glass button there had low, position-dependent contrast against the gradient and competed visually with the hero content below it — the FAB sits outside page content entirely, at a fixed screen position, so it doesn't fight the header for attention and its position/behavior is identical across every list page it's added to.

**Not in the Management Portal.** A list under `/management` puts Create in the page header, through `ManagementPageHeader`'s `Actions`, gated by the same `AuthorizeView`. There the header is plain and dense, so the contrast problem above does not arise, and a floating button would cover the last rows of the list.

### Long-List Picker Pattern — `NebaAutocomplete` vs. `InputSelect`

`InputSelect` (a native `<select>`) is fine for a short, fixed list (tournament type, U.S. state) where the whole list fits on screen and scanning it is fast. It stops working once the list grows past roughly 15–20 items — a Bowling Center picker with 80+ centers turns into either scrolling a long native dropdown or typing letters to jump-search it, both of which are slow and don't let the user search by anything other than the first letter of the display text.

**Decision: use the shared `Components/NebaAutocomplete.razor` component for any picker backed by a list that can grow past ~20 items or where the natural search key isn't the start of the display string** (e.g. searching a bowling center by city, not just name). It renders a single text `<input>` that filters an in-memory `Items` collection as the user types (substring match anywhere in the display text, not just prefix), with arrow-key navigation, a "no matches" state, and a clear (×) button for optional selections. First applied to `CreateTournament.razor`'s Bowling Center field, replacing an `InputSelect` over 80+ centers.

**Usage**:

```razor
<NebaAutocomplete Id="bowling-center" TValue="string" TItem="BowlingCenterSummaryResponse"
                   Value="@_model.BowlingCenterCertificationNumber"
                   ValueChanged="HandleBowlingCenterChanged"
                   Items="@_bowlingCenters"
                   DisplayText="@(center => center.Name + " — " + center.City + ", " + center.State)"
                   ItemValue="@(center => center.CertificationNumber)"
                   Placeholder="Search bowling centers..."
                   EmptyLabel="Not yet assigned" />
```

- `TValue`/`TItem` generics mirror the existing `NebaDropdown` design sketch in `reference/components/` (never implemented, kept as a design reference only — this component is the production version, built narrower: free-text filtering rather than that sketch's toggle-to-search combobox).
- Not an `InputBase<T>` — it's a plain `Value`/`ValueChanged` component like `OilPatternPicker`/`FileUpload`, so the hosting page must call `MarkDirty()` itself from the `ValueChanged` handler (the shared `EditContext.OnFieldChanged` hook only fires for `InputBase` descendants).
- **Keyboard nav (arrow keys/Enter/Escape) is handled server-side in C#** via `@onkeydown`, unlike `NebaDateInput`'s per-keystroke JS-only handling — the race condition documented under NebaDateInput's Learnings entry is specific to multiple segment elements fighting over focus mid-type; a single text input filtering a list has no such race, so keeping this in C# (consistent with how the rest of the app's server-rendered forms already work) is fine.
- **Click-outside-to-close still needs JS** (no Blazor-native equivalent) — colocated `NebaAutocomplete.razor.js`, same `initialize(containerId, dotNetHelper)`/`dispose(containerId)` shape as `NebaDateInput.razor.js`, using a capturing `click` listener on `document`. Not `mousedown`: closing then collapses an in-flow list (modal dialogs set the panel to `position: static`) mid-press, the button below moves, and the click is lost.

### Page Titles (`<PageTitle>`)

Every routable page must have a `<PageTitle>` component. Sub-components (cards, modals, skeletons) do not.

**Format**: `{Page Name} - BowlNEBA` (dash separator, BowlNEBA suffix). For dynamic detail pages: `@model.Name - BowlNEBA`.

**`<HeadOutlet>` must use `@rendermode="InteractiveServer"`** in `App.razor` — without it, Safari does not update the tab title on client-side navigation (Chrome is more lenient). Static render mode means `<PageTitle>` updates never reach the browser's `document.title` in Safari.

**Every routable page must also declare `@rendermode InteractiveServer`** — if a page is static SSR (no `@rendermode`), the interactive `HeadOutlet` circuit boots with no `<PageTitle>` registered and clears the title (visible as a flash then blank tab). Pages with no async data loading use `@rendermode InteractiveServer` (prerender: true default); data-loading pages use `@rendermode @(new InteractiveServerRenderMode(prerender: false))` to avoid a flash of empty content.

**Exception — auth pages that call `SignInAsync`/`SignOutAsync` (`Login.razor`, `Logout.razor`) intentionally omit `@rendermode`.** The auth cookie write must happen in the static-SSR pipeline; inside an established `InteractiveServer` circuit, the response has already started and `SignInAsync`/`SignOutAsync` cannot write the `Set-Cookie` header. These pages accept the title-flash tradeoff in exchange for a working cookie write.

**Exception — `ManagementHome.razor` keeps prerender on.** It loads its counts after the first render (`OnAfterRenderAsync`), so the prerender shows the frame and skeletons, never an empty page, and does not ask for any count twice.

**Exception — `TournamentPortalHome.razor` keeps prerender on.** The layout has already loaded the tournament, so the prerender shows it at once, and `[PersistentState]` keeps the circuit from asking for it again.

### Display text: ordinals and plurals (Humanizer)

See [ADR-0010](../adr/0010-humanizer-for-ui-display-formatting.md). Use `ToOrdinal()` (wraps `Ordinalize(DisplayCulture.English)`) for places and ranks, and `ToQuantity` for counts, instead of hand-written ternaries. `ToQuantity(n, ShowQuantityAs.None)` returns only the noun, for markup where the number sits in its own element. Do not use Humanizer for dates or currency. CA1304 fails the build on culture-less calls.

### Auth tokens inside a Blazor circuit

Three framework facts drive how `BearerTokenHandler` gets its tokens. Getting any of them wrong logs active users out about 15 minutes after a page opens (the access-token lifetime).

1. **`IHttpClientFactory` builds `DelegatingHandler`s in its own DI scope and shares one handler across every user for about 2 minutes.** A scoped service injected into a handler is not the circuit's instance, and any state it holds leaks between users. Reach circuit services through `CircuitServicesAccessor` (set by `CircuitServicesActivityHandler`, the pattern from the ASP.NET Core docs). Inbound activity covers circuit start, `UpdateRootComponents`, events, JS calls and navigation, so every component data load sees it.
2. **Inside a circuit, `IHttpContextAccessor.HttpContext` is the request that opened the SignalR connection.** Its cookie never changes for the life of the connection. Use it only to fill an empty circuit cache, never as the source of the current token.
3. **A circuit can't write cookies** (its response started long ago). After an in-circuit refresh, `SessionCookieSync` hands an encrypted blob to `wwwroot/js/session-tokens.js`, which posts it to `/account/session-tokens` to rewrite the cookie. Without this, the next page load uses a refresh token the API has already rotated (30-second grace window) and the user is signed out. The same endpoint's GET lets a circuit pick up a refresh another tab already made.

`Routes.razor` renders statically, so anything it puts in a scoped service reaches only the request's scope, never the circuit's.

Cache a JWT's expiry time, not a yes/no "is it expiring" answer: the handler lives across calls, and the answer changes as time passes.

### Responsive data tables — `neba-data-table`

Any table with more than three columns gets a phone layout (<= 767px) by adding `class="neba-data-table"` to the `<table>`. Nothing else is needed: no per-cell attributes and no page script.

- **Convention:** column 1 is a short identifier (rank, year), column 2 is the name, column 3 is the key value. Columns 4+ are secondary: hidden on phones until the row is tapped, then shown as label/value pairs. Wider screens render the table unchanged.
- **How it works:** `wwwroot/neba-data-table.css` holds the layout. `wwwroot/js/neba-data-table.js` (started once by `neba-data-table.start.js`, loaded from `App.razor`) copies each header's text onto its secondary cells as `data-label`, marks rows `data-expandable`, and toggles `data-open` on tap or Enter/Space. A `MutationObserver` re-applies it after Blazor renders, so tables built in `RenderFragment`s and modals work too.
- **Collapsible sections:** a container with `class="neba-collapsible"` whose first child has `class="neba-collapsible-header"` folds everything after the header when the header is tapped on a phone (a chevron appears). Buttons and links inside the header still work. Used for each stats section so long pages need less scrolling.
- **Rows that do not match the header** (group rows, `colspan` empty states) are skipped and render as normal rows.
- **Open rows stay open** until tapped again; Blazor never rewrites `data-open`, so re-renders keep them open.
- **Not yet adopted, and why** (this keeps the PR to the stats pages; convert a table by adding the class and removing its own mobile handling):
  - `YearView` and `BowlerTitlesModal` (Champions) have their own phone card layouts from earlier commits on this branch. Using both would conflict.
  - The Awards tables (`HighAverage`, `HighBlock`) hide columns with Tailwind `hidden sm:table-cell`, so the helper would see a different column count than the header.
  - `ResultsTable` (tournament detail) has podium row styling and multi-bowler cells that need their own design pass.
  - The side prize fund portal tables (`SidePrizeFundsPage`, `SidePrizeFundWinnersPage`) keep their own phone layout: the helper would hide Winners, Amount and SMART until a row is tapped.
  - `PermissionOverridesSection` is desktop-first and uses `colspan` group rows.
  - `SquadStandings` (squad scores) has its own phone list: the helper keeps columns 1 to 3, which would be name, +/- and game 1.

### Photo framing: `FocalPoint` and `FocalPointPicker`

A photo shown in a shape (round avatar, later news headers) is framed by three whole numbers: X and Y (0 to 100, the CSS `object-position` percents) and a Zoom (100 to 300). `FocalPoint.ToImageStyle()` is the one place that turns them into `object-position`, `transform-origin`, and `transform: scale()`; every `<img>` that shows a framed photo uses it.

- **`object-position` does not center a point.** It lines the photo's p% mark up with the shape's p% mark, so storing the click position would leave a face off-center. `FocalPointPicker` converts each click into the percent that puts the clicked point at the shape's center, as near as the photo allows. Zoom shrinks the visible window so a point near the photo's edge can reach the center.
- **The `.razor.js` module owns the geometry** (it needs the image's natural size) and sets `style` on the crop outline and marker. Razor never renders `style` on those elements, so a re-render cannot overwrite them. Pointer and key handling live there too, and it sends at most one update to .NET per animation frame.
- **Reuse it** for another shape by passing `Shape` and `Aspect`; the math takes the shape's aspect ratio.

### Tournament rules anchors

- A new special tournament type with its own rule section needs an entry in `TournamentRulesAnchors` (`Documents/TournamentRulesAnchors.cs`). It drives both the `#slug` scroll on `/tournaments/rules` and the rules slide-out on the tournament detail page.

### Scoped CSS (`::deep`) on a component whose root is another component

- Blazor scoped CSS adds the scope attribute only to elements your own markup renders. If the component's root is a child component (for example `NebaModal`), none of the elements it renders carry your scope, so a bare `::deep .x` rule matches nothing.
- Wrap the child in a `<div class="ip-root">` and write the rules as `.ip-root ::deep .x`. `HallOfFameInducteeModal.razor` is the reference.

### Refit 17 reflection support

- Refit 17 no longer falls back to reflection JSON. `AddApiServices` calls `ReflectionSupport.EnsureRegistered()` (package `Refit.Reflection`) once at startup because `RefitSettings` uses serializer options with no source-generated context. Remove either and every Refit call in the Website fails at run time; the bUnit Series tests catch it. No unit test targets the call itself.

### Gated actions: ask for a recent two-factor code with `RecentCodeGate`

- A page that runs an action behind `MfaPermission:{value}` holds a `RecentCodeGate` (`@ref`) and wraps the call: `await _gate.RunAsync(ct => Api.DoItAsync(...))`. When the API refuses with `Security.RecentTwoFactorCodeRequired`, the gate opens a prompt over the page, takes a code, swaps the session with `SessionReplacement`, runs the call again and returns that answer. The person never leaves the page. A cancel returns the first refusal.
- The API decides what is recent. A page must not read the `two_factor_at` claim or use `MfaPolicyName` to judge recency: the website's cookie claims do not change after a code, so they lie. Show the action to anyone who holds the permission and let the API refuse it.
- A plain 403 (no permission) never opens the prompt. `ApiExecutor` returns the coded `Error.Forbidden` only for the problem code; `error.IsRecentCodeRequired` (in `RecentCodeErrorExtensions`) tests for it.
- The code field is `TwoFactorCodeField`, shared with `TwoFactorProofForm`. A first page that adopts the gate adds a Playwright spec; the e2e mock already has `POST /security/me/two-factor/verifications`.
- Never log, store or echo the code: the gate clears it after each call and on close.

### Free-text boxes that count keystrokes

- A textarea whose Save button and character count follow every keystroke may use `@oninput` with a `value=` binding, as long as the C# handler only stores the text and updates display state (no filtering, no auto-advance; those belong in a `.razor.js` module). `StageOverrideModal` is the reference. A blur-bound `InputTextArea` cannot show a live count.

### Refusing a page, and showing another in its place

- **`<NotAuthorized>` in `Routes.razor` does not catch a direct address.** Routes render on the server, so the authorization middleware refuses first and the Router never runs. Handle the refusal in the cookie events (`ManagementPortalConfiguration`).
- **`UseStatusCodePagesWithReExecute` inside `UseWhen` needs an explicit `UseRouting()` after it.** With the routing that `WebApplication` adds on its own, at the start of the pipeline, the second run reaches no endpoint and the response is a blank 404.
- **`HeadContent` in a layout is not safe for `noindex`:** a page's own `HeadContent` replaces it, and the interactive `HeadOutlet` can drop static content. Put the tag in `App.razor` and send the `X-Robots-Tag` header.
- **A layout must not sit in a folder whose `_Imports.razor` sets it as the layout.** It never finishes rendering.
- **The phone layout hides the banner and the account menu with it.** A link that staff need on a phone goes in `NavMenu` too.
- **A drawer must be visible before the script moves focus into it.** Transition `visibility` only on the way out.
- **A component parameter cannot use an internal type** (CS0053), since Razor components are public.

## Validation messages and client validation (.NET 11)

On a page with no render mode (`Login`), `ValidationMessage` renders a hidden, empty element while the field is valid, so client validation has somewhere to write. `app.css` keeps `hidden` winning over `display` classes. Interactive pages still render nothing.

bUnit renders as a static page unless the test calls `SetRendererInfo` and `SetAssignedRenderMode`.

A static form with `DataAnnotationsValidator` also validates in the browser. We keep that on for `Login`: an empty or badly formed email or password is caught without a post. The server still validates. Opt out per form with `DisableClientValidation="true"`.

## Charts (Blazor-ApexCharts)

- A grid or flex column that holds a chart needs `minmax(0, 1fr)` (or `min-width: 0`). With a plain `1fr`, a chart drawn for a wide window keeps the column wide after the window narrows, and the page scrolls sideways.
- Series colors set in C# also color the legend dots and tooltip dots. A theme override must target all three (`MembershipChart.razor.css`); the tooltip keeps its white light theme in `.dark` unless overridden.
- In bUnit, a page that renders a chart can have a busy renderer, so `Change(...)` returns before the handler runs. `await` `ChangeAsync(...)`.

## Text inputs: bind, never `value` with `@oninput`

An `<input>` with `value="@text"` and its own `@oninput` handler can lose keystrokes in Blazor Server: a late render writes an older value over newer typing. Use `@bind:get`, `@bind:set` and `@bind:event="oninput"`. `NebaAutocomplete` had this: mobile Safari turned "Unlisted" into "Unlted" (`TinMatching.spec.ts`).

## Work started from a page carries that visitor

A task started while handling a visitor's click or page load carries their ambient context: every HTTP call it makes, for as long as it runs, sends their address and sign-in token. Work that belongs to the whole server (a stream or a list shared by every visitor) starts through `DetachedTask.StartAsync`, and its HTTP client has no `ClientIpForwardingHandler` or `BearerTokenHandler`.
