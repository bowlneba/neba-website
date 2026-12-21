# Tournament Portal: layout, navigation and access (#306)

Build the Tournament Portal's frame on the Management Portal's: its layout, sidebar, way in, overview and access rules. A few dummy pages show the look and the grouping until real areas arrive. Parent ticket: #305. Design guide: `docs/design/tournament-portal/README.md`.

## Implementing this plan

### Read first

1. This section.
2. "Decisions locked in during scoping".
3. "Phase 1 notes" and "Phase 2 notes".
4. "Commit plan".
5. For each commit, only the sections the map below names.

**Do not read the whole file.** It is about 4,800 lines, and most of it is code to copy. Find a block by searching for its file name.

### Before the first commit

- **Check the branch.** Work on a branch cut from `release/v1.6.0`, never from `release/v1.5.0`. The commit plan says why. If that release branch does not exist, stop and ask the product owner.
- **Check what moved.** The code was written against commit `3a718d9c`. Run this to see which of the edited files have changed since:

  ```bash
  git diff --stat 3a718d9c HEAD -- src/Neba.Website.Server/Layout src/Neba.Website.Server/Management src/Neba.Website.Server/Program.cs src/Neba.Website.Server/App.razor src/Neba.Website.Server/Tournaments/Detail src/Neba.Website.Server/wwwroot tests/Neba.Website.Tests tests/Neba.Api.Tests/Architecture docs CLAUDE.md
  ```

  Where one has, make the same change to the new version and keep what the release added.
- **Run the website tests once** and note the total. The commit plan's totals are from `3a718d9c`.

No migration, secret, license, package or setting is needed.

### When two parts disagree

The decisions win, then the phase notes, then the code drafts, then #306, #305 and the design guide. When a name in the plan does not match the repository, the repository wins: fix the plan in the same commit.

### State of the code

All of the code was compiled and tested, and each code commit passed the website tests on its own. "Code draft" lists the results, and "Phase 2 notes" lists what nobody has checked. The docs text was never reviewed on its own, so read it against the code in commit 10.

### For each commit

1. Read its entry in the commit plan and the sections in the map.
2. Make the changes in this session. Use `git mv` where a block says so.
3. Build and test:

   ```bash
   dotnet test --project tests/Neba.Website.Tests
   ```

   Then run what "Also run" names. Playwright starts the site and the mock API by itself:

   ```bash
   npx playwright test TournamentPortal ManagementPortal SystemTools --project=chrome --project=mobile-chrome --project=mobile-safari
   ```

   Show failures, not whole logs. Fix them before going on.
4. If the code had to differ from the plan, update the plan.
5. Tick the commit's box under "Progress".
6. Stage the files by name, with this plan, and commit. Use the subject from the commit plan and end the message with the attribution line the session gives.

After commit 9, run the full Playwright suite (`npm run test:e2e`) and the API unit tests (`dotnet test --project tests/Neba.Api.Tests --filter-trait "Category=Unit"`). Neither was run on the draft. Then start the stack with `aspire start` and open the portal for a real tournament, because every check so far used the mock API. Look at one whose logo comes from a title sponsor, if there is one.

### Do not

- Do not use subagents. The plan holds what is needed.
- Do not edit a Management Portal test to make it pass. A failure there means the frame changed, and the frame must not change.
- Do not add a feature flag, a permission, a role, an endpoint or a migration.
- Do not name `CanAccessTournamentPortal` in the API or the contracts.
- Do not show the lane pattern or `Reservations` on the overview.
- Do not put the group names in the design guide or the ubiquitous language. They are placeholders.
- Do not put the dummy pages in a release. #307 removes them first.
- Do not build the "Editing, later" state of the Lane Assignments mockup, or any real lane or score data. Those are #367 and #368.
- Do not rename `ManagementPageHeader` or the `data-management-*` attributes here.

### Which sections each commit needs

Section names are headings under "Code draft" unless the cell says otherwise. Tests and factories are under "bUnit, unit and pipeline tests" and "Test factories".

| Commit | Sections |
| --- | --- |
| 1 | "How the frame becomes shared"; "Shared frame", except the three files of commit 2 |
| 2 | "How a request is handled"; `PortalPipeline.cs`, `ManagementPortalConfiguration.cs` and `NoAccessMessage.razor` in "Shared frame" |
| 3 | "Portal names, areas and access", except `TournamentPortalConfiguration.cs`; `SampleAreas.cs` in "Samples"; its factory and tests |
| 4 | "Loading the tournament"; its factory and tests |
| 5 | "Tests" in Phase 1; `TournamentPortalConfiguration.cs` in "Portal names, areas and access"; its tests |
| 6 | "Layout and pages", except the overview, `PortalSquad.cs` and `SquadPicker`; `Program.cs`, `App.razor` and `robots.txt` in "Wiring"; its tests |
| 7 | `PortalSquad.cs` and `SquadPicker` in "Layout and pages"; its factory and tests |
| 8 | "Page rules that apply"; "Samples"; `TournamentPortalHome.razor` in "Layout and pages"; its tests |
| 9 | `TournamentDetail` in "Wiring"; its tests; "Playwright" |
| 10 | "Docs" in the code draft |

### Mockups

In `docs/plans/mockups/tournament-portal-frame/`. Look B with overview 2 is the chosen design. Commit 6 matches the frame, commit 7 the squad picker in `lane-assignments.html`, and commit 8 `overview-2.html`, `lane-assignments.html` (read only) and `lane-pattern.html`. Where a mockup and the code differ by a few pixels, the code wins: it uses the shared frame's sizes.

### After the last commit

Ask the product owner before opening the pull request. Its base is `release/v1.6.0`.

### Progress

- [x] 1. Move the Management Portal's frame into shared parts
- [x] 2. Share the portal's response headers and no-access page
- [x] 3. Add the Tournament Portal's areas and addresses
- [x] 4. Load the tournament for its portal
- [x] 5. Add the Tournament Portal's access rules
- [ ] 6. Add the Tournament Portal's layout and refusals
- [ ] 7. Add the squad picker
- [ ] 8. Add the overview and sample pages
- [ ] 9. Open the Tournament Portal from the tournament page
- [ ] 10. Document the Tournament Portal's frame and access

## Decisions locked in during scoping

All made on 2026-12-20 unless a line says otherwise. "D-n" is a row in the design guide's decision log.

**Scope**

- **Not critical.** The work is layout and access, with no money or new personal data, so there are no separate performance, concurrency or retention targets.
- **Dummy pages, no feature flag.** The portal does not go to production until it has a real module. The first module's ticket (#307, lane pattern) removes every dummy page as part of its work. *Supersedes* #305's "everything is behind a feature flag" for this ticket, and #306's "areas that do not exist yet do not appear" until #307 lands.
- **Real and sample data.** The tournament's name, dates, center, status and logo are real. Everything else is sample content, and each place that shows it says so.

**Access**

- **`Permissions.ManageTournamentStatus` opens every dummy area.** It is an existing permission held by Admin, Webmaster, Manager and Tournament Director. No new permission, role or seeding change. Each real area brings its own permission with its ticket (D-53). Settles #306's Q1 for this ticket only.
- **A permission covers every tournament.** Settles #306's Q2 and Q-17. Giving a helper one tournament can be looked at again when the desk or score helper role arrives.
- **`CanAccessTournamentPortal`** is the name of the new website-only policy. It passes for a signed-in person who may open at least one area. It guards the overview and the link on the tournament's page. The API never uses it, for the reason `CanAccessManagementPortal` has the same rule: it would let one area's holder into every other.

**Layout**

- **Address:** `/tournaments/{id}/portal` (D-20), reached from the tournament's page (D-4).
- **Groups are placeholders, not decided.** This ticket uses Setup, Competition, Money and Wrap-up to show how grouping looks, with Overview alone at the top. The product owner may change the names. Keep each name in one place in the code so a rename is one edit, do not add them to the design guide's decision log or the ubiquitous language, and ask the product owner for the final names when the first real area (#307) lands.
- **Dummy areas:** Lane Pattern (Setup); Lane Assignments and Finals (Competition); Fines (Money); Reports (Wrap-up).
- **Pages about one squad** (mockup approved by the product owner, 2026-12-20). The sidebar lists the work, such as Lane Assignments, and not the squads. The squad is part of the address (`/tournaments/{id}/portal/squads/{squadId}/lanes`), so a refresh, Back and shared links keep it. A picker at the top of the page changes it: a row of squads with day and time, or a dropdown on a phone. Opening the area from the sidebar shows the current or next squad, or the last one when all are done. The sample always opens the first squad; #367 builds the real choice. Moving between two areas about a squad keeps the squad. This replaces the management software's squad dropdown in the menu bar, which would do nothing on tournament-level pages. Lane Pattern, Finals, Fines and Reports stay at the tournament level.
- **Staff pages are working pages.** A portal page about a squad is the view staff will later edit from, and read only is its first step. The public page for the same data is for bowlers: easy to take in at a glance, with a search. The two are designed apart.
- **A tournament with one squad has no picker** (product owner, 2026-12-20). The squad's day and time show as plain text in the same place, on every screen size, with no "Squad 1" label. The address still holds the squad, so adding a second squad later makes the picker appear and breaks no links. A tournament with no squads says so and shows no picker.
- **Real squad pages are not part of this ticket.** Lane assignments are #367 and squad scores are #368.
- **The tournament's logo and name** sit at the top of the sidebar, where the Management Portal shows the NEBA logo.
- **Looks different from the Management Portal**, while sharing its frame. The look is B and the overview is 2, from the Phase 2 mockups.
- **The Management Portal looks and behaves exactly as before**, and its tests pass unchanged (#306).

**Defaults taken**, which the product owner can still change:

- A missing tournament answers 403 and not 404, so it looks the same as a forbidden page.
- A tournament that fails to load answers 503.
- The portal has no help button until #307, because a help page would describe samples.
- The link on the tournament's page shows for every status, Completed and Cancelled included.
- Finals, Fines and Reports are one line of text each.

**Screen flow**

1. **Tournament page:** "Open in Tournament Portal" joins the staff buttons, shown only to people `CanAccessTournamentPortal` passes.
2. **Every portal page:** the frame, with the logo and name, the areas the person may open, and "Back to tournament". On a phone the sidebar opens as a drawer.
3. **Overview:** the real tournament facts, then sample "set up", "missing" and "next squad" parts.
4. **Dummy pages:** one for each dummy area, each labeled as a sample.
5. **No access:** a forbidden area, an unknown portal address and a tournament that does not exist all show the same no-access page.
6. **The tournament fails to load:** the frame still shows, with a plain heading and a "Try again" button.

## Phase 1: API

**No production API code changes.** The portal reads one endpoint that exists, and this ticket adds no writes.

### What already covers the portal

| The portal needs | Where it comes from |
| --- | --- |
| Name, dates, center, status, type | `GET /tournaments/{id}`, through `ITournamentsApi.GetTournamentAsync` |
| Logo | `LogoUrl` on the same response. `TournamentLogoResolver` picks the tournament's own logo, then its title sponsor's. With neither it is null, and the website shows the type's default image (`TournamentDetailViewModel.DisplayLogoSrc`) |
| A tournament that does not exist | The same endpoint answers 404, or 400 when the ID is not 26 characters. The website treats both as no access |
| Permission | `Permissions.ManageTournamentStatus`, already seeded |

### Contracts, domain, handlers, database

Nothing to add or change. No migration, test factory, cache descriptor or e2e mock route is needed for the API.

### Tests

Edit `tests/Neba.Api.Tests/Architecture/ManagementPortalPolicyTests.cs`. The existing tests stay unchanged.

Replace the class summary:

```csharp
/// <summary>
/// The API must never use a portal's access policy. Each passes for a holder of any one module's or area's permission,
/// so an endpoint guarded by it would let that person into every other.
/// </summary>
```

Add below `PortalPolicyName`:

```csharp
    private const string TournamentPortalPolicyName = "CanAccessTournamentPortal";
```

Add after `ApiAssemblies_ShouldNotNamePortalPolicy_WhenCompiled`:

```csharp
    [Fact(DisplayName = "The API and its contracts should never name the Tournament Portal policy")]
    public void ApiAssemblies_ShouldNotNameTournamentPortalPolicy_WhenCompiled()
    {
        // Arrange
        var strings = CompiledStrings(typeof(AppDbContext).Assembly)
            .Concat(CompiledStrings(typeof(CollectionResponse<>).Assembly));

        // Act
        var uses = strings
            .Where(value => value.Contains(TournamentPortalPolicyName, StringComparison.Ordinal))
            .ToList();

        // Assert
        uses.ShouldBeEmpty();
    }
```

The test was compiled and passes as soon as it is added, since nothing uses the name yet. `CompiledStrings_ShouldFindPolicyName_WhenCodeUsesIt` already proves that the search finds a name the code does use.

The website defines the policy name in Phase 2. The two projects share no constant on purpose: putting the name in the contracts would fail this test. If the name changes, change it in both places.

Run: `dotnet test --project tests/Neba.Api.Tests --filter-class "Neba.Api.Tests.Architecture.ManagementPortalPolicyTests"`

### Phase 1 notes

- **Squads are not in the API.** The `Squad` domain type and table exist, but no tournament response carries squads, so "which squad is next" stays sample content. The tickets that bring registrations and lanes (#309) and show them in the portal (#367) are the likely places to add them.
- **Do not show the lane pattern on the overview.** `GET /tournaments/{id}` returns an unrevealed pattern to anyone in `TournamentManagementPermissions`, which includes `ManageTournamentStatus`. #306 says that opening the portal must not reveal what is hidden, and #307 gives the pattern its own permission.
- **`Reservations` is a placeholder.** The handler always returns 999. Do not show it.
- **One endpoint, reused.** The response holds more than the frame needs (results, sponsors, articles). It is cached for five days and evicted on change, so a smaller endpoint for the frame is not worth adding.

## Phase 2: UI

All paths are under `src/Neba.Website.Server/` unless they start with another folder.

### How the frame becomes shared

The Management Portal's tests must pass unchanged, so its public names, CSS classes, `data-management-*` attributes, policies and log message all stay. Shared parts come out from under it, and the Management files become thin users of them.

| Part | Change |
| --- | --- |
| Frame | New `Layout/PortalFrame.razor` and `.razor.css` take the markup and CSS of `ManagementLayout`: skip link, top bar, drawer, main, footer. Parameters: the name in the bar, the back link's address and text, the sidebar, the body and a look. `ManagementLayout` keeps its place and passes its own values |
| Sidebar | New `Layout/PortalSidebar.razor` and `.razor.css` take the `nav` element and the look of everything in it. Parameters: the label and the content. Each portal draws its own links, because only Management has tools and links outside a group, and only tournaments have squads |
| Look | `PortalFrame` sets a class for the portal, and the CSS reads its colors from custom properties. The defaults are today's Management colors |
| Drawer script | No change but a comment. `management-drawer.js` works on attributes, not on a portal. Its names stay because its tests use them |
| Response headers and the no-access page | New `Layout/PortalPipeline.cs` holds the two pieces of middleware `UseManagementPortalStatusPages` has inside it: `no-store` and `noindex` headers, and showing the no-access page in place of a refused one. Both portals call it |
| No-access message | `Management/NoAccessMessage.razor` gets an optional slot for its buttons. With nothing in it, it shows today's Management buttons |

`ManagementPageHeader` is used as it is. Its name is wrong for a second portal, but a rename would change the Management tests. Rename it in its own change later.

### How a request is handled

1. **Signed out:** goes to login and comes back to the same address.
2. **No permission, or an unknown portal address:** a 403 with the no-access page, under the address that was asked for.
3. **The tournament does not exist:** only the layout can find this out, after access is granted. It sets the response to 403 and shows the same no-access message, with no areas in the sidebar.
4. **The API fails:** a 503. The frame shows "Tournament Portal" in place of the name, the areas the person may open, and the failed message.
5. **Everything else:** the page, in the frame.

The public "not found" page still answers every other address. The Tournament Portal's middleware sits inside Management's, so it handles its own refusals first and Management's code needs no knowledge of it.

### Page rules that apply

- Every page has a `<PageTitle>` (`Lane Pattern - BowlNEBA`) and `@rendermode InteractiveServer`, and declares the policy the lock gives it.
- No `DirtyFormGuard`: nothing is entered. Controls on a dummy page are disabled.
- No Create button, so neither `FabCreateButton` nor a header action.
- No help button until #307, because the help page would describe samples.

### Tests

The Management Portal's tests pass with no edits. Run `Neba.Website.Tests`, `management-drawer.tests.js` and `ManagementPortal.spec.ts` after each commit that touches the frame. The new tests are in the code draft.

### Docs

The text is under "Docs" at the end of the code draft. No help page, policy file of its own or ubiquitous-language entry: the pages are samples, and the group names are not decided.

### Mockups

In `docs/plans/mockups/tournament-portal-frame/`. Open any page in a browser. The purple bar, which is not part of the design, switches the look and the page, so every look can be seen with every overview. The tournament, center and numbers are made up.

**Chosen: look B** (product owner, 2026-12-20). A and C stay for reference.

| Look | Sidebar | Where the logo sits |
| --- | --- | --- |
| A | White, royal blue for the current page | Full width at the top of the sidebar, with the name below |
| B | Pale blue, under a royal blue band across the page | A tile hanging from the band, with the name beside it. Stays in the bar on a phone |
| C | Black, gold for the current page | A small tile at the top of the sidebar |

**Chosen: overview 2** (product owner, 2026-12-20). 1 and 3 stay for reference.

| Page | Leads with |
| --- | --- |
| `overview-1.html` | The next squad, then what is missing and what is set up |
| `overview-2.html` | Every squad and the finals in running order, then missing beside set up |
| `overview-3.html` | A table of every area and its state |

`lane-assignments.html` is a page about one squad. It shows the read-only state this ticket builds as a sample, and an "Editing, later" state that shows how check-in and assigning lanes can fit on the same page. Only the read-only state is in scope. The bar also switches between three squads and one. Overview 2's squads link to it.

`lane-pattern.html` is a dummy page, and `no-access.html` is the refusal. `portal.js` is scaffolding for the mockups and not how the portal is built.

The logo is fitted inside its space and never cropped, because the title sponsor's logo can stand in for it and may be wide.

### Phase 2 notes

Settled by running the code:

- **The layout can set the status.** A missing tournament answers 403 in all three browsers.
- **The tab titles survive** on the no-access page, the missing tournament and the overview once they are interactive.
- **The two portals do not mix.** With both registered, each shows its own no-access page, and public addresses keep theirs.

Not checked:

- The site against the real API and database. Every browser check used the mock API.
- A title sponsor's wide logo in the running page. The style fits it without cropping, as in the mockup.
- Dark mode, which nothing on the site turns on.
- The "could not load" page in a browser. `TournamentPortalLayoutTests` covers it.

### Code draft

Every block below was built and run together in a scratch copy of the repository at commit `3a718d9c`, on 2026-12-20. Copy it as it is. Nothing from that copy was committed.

| Check | Result |
| --- | --- |
| Website build | No warnings |
| `Neba.Website.Tests` | 4,629 pass, 104 of them new. No Management test was edited |
| `ManagementPortalPolicyTests` in `Neba.Api.Tests` | 3 pass. The rest of the API tests were not run |
| `TournamentPortal`, `ManagementPortal`, `ManagementPortalHome` and `SystemTools` specs | 207 pass on Chrome, mobile Chrome and mobile Safari. The rest of the Playwright suite was not run |
| Management Portal screenshots, before and after | Same pixels on Home, Addresses and no-access, with the drawer open and closed |

Two things to know when copying:

- A C# file ends with no final newline in this repository, and `dotnet format` checks it.
- The edits are shown as diffs against `3a718d9c`. If the release has changed one of those files since, make the same change by hand.

#### Shared frame

**New `src/Neba.Website.Server/Layout/PortalFrame.razor`.** The markup of today's `ManagementLayout`. The skip link, drawer and `data-management-*` attributes stay as they are, because `management-drawer.js` and its tests use them.

```razor
@* The frame both portals share: the bar, the sidebar that opens as a drawer on a narrow screen, the page and the footer.
   wwwroot/js/management-drawer.js finds its parts by the data-management-* attributes, whichever portal it is. *@

<div class="portal @(Band ? "portal--band" : null)" data-management-portal>
    <a href="#main-content" class="skip-link" data-management-behind
       onclick="event.preventDefault(); document.getElementById('main-content')?.focus()">
        Skip to main content
    </a>

    <header class="portal-bar" role="banner" data-management-behind>
        <button type="button" class="portal-menu-button" data-management-menu-open aria-label="Open menu"
                aria-expanded="false" aria-controls="management-menu">
            <span class="material-symbols-outlined" aria-hidden="true">menu</span>
        </button>
        @Name
        <a class="portal-back" href="@BackHref" data-enhance-nav="false">
            <span class="material-symbols-outlined" aria-hidden="true">arrow_back</span>
            <span class="portal-back-text">@BackText</span>
        </a>
        <AccountMenu @rendermode="InteractiveServer" />
    </header>

    <div class="portal-backdrop" data-management-menu-close></div>

    <div class="portal-side" id="management-menu" data-management-menu tabindex="-1">
        @Sidebar
        <button type="button" class="portal-menu-close" data-management-menu-close aria-label="Close menu">
            <span class="material-symbols-outlined" aria-hidden="true">close</span>
        </button>
    </div>

    <main class="portal-main" role="main" id="main-content" tabindex="-1" data-management-behind>
        @ChildContent
    </main>

    <footer class="portal-foot" role="contentinfo" data-management-behind>v@(WebsiteVersion.Current)</footer>
</div>

<ToastHost @rendermode="InteractiveServer" />

@code {
    /// <summary>What the bar shows beside the menu button.</summary>
    [Parameter, EditorRequired]
    public RenderFragment Name { get; set; } = default!;

    [Parameter, EditorRequired]
    public RenderFragment Sidebar { get; set; } = default!;

    [Parameter, EditorRequired]
    public string BackHref { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string BackText { get; set; } = string.Empty;

    /// <summary>A blue bar across the page with a pale sidebar below it, instead of a navy sidebar beside a white bar.</summary>
    [Parameter]
    public bool Band { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
```

**New `src/Neba.Website.Server/Layout/PortalFrame.razor.css`.** Move it with `git mv` from `ManagementLayout.razor.css` so its history follows. Each color that differs between portals is a custom property. The defaults are Management's.

```css
.skip-link {
    position: absolute;
    top: -40px;
    left: 0;
    z-index: 100;
    padding: 0.5rem 1rem;
    border-radius: var(--neba-radius);
    background-color: var(--neba-blue-700);
    color: white;
    text-decoration: none;
}

.skip-link:focus {
    top: 1rem;
    left: 1rem;
    outline: 2px solid white;
    outline-offset: 2px;
}

.portal {
    --portal-bar-height: 52px;
    --portal-bar-background: var(--neba-surface);
    --portal-bar-border: var(--neba-border);
    --portal-bar-ink: inherit;
    --portal-link-ink: var(--neba-blue-700);
    --portal-bar-focus: var(--neba-blue-500);
    --portal-account-border: var(--neba-border);
    --portal-side-background: var(--neba-blue-brand);
    --portal-side-ink: #dfe4f7;
    --portal-side-heading: #a9b4dc;
    --portal-side-divider: rgba(255, 255, 255, 0.24);
    --portal-side-hover: rgba(255, 255, 255, 0.08);
    --portal-side-active-mark: none;
    --portal-side-focus: var(--neba-gold);
    --portal-side-close: #fff;

    display: grid;
    grid-template: var(--portal-bar-height) 1fr auto / 232px minmax(0, 1fr);
    grid-template-areas: "side bar" "side main" "side foot";
    min-height: 100vh;
}

/* The bar runs across the page, above a pale sidebar. */
.portal--band {
    --portal-bar-height: 92px;
    --portal-bar-background: var(--neba-blue-700);
    --portal-bar-border: transparent;
    --portal-bar-ink: #fff;
    --portal-link-ink: #fff;
    --portal-bar-focus: #fff;
    --portal-account-border: #fff;
    --portal-side-background: #f4f5fc;
    --portal-side-ink: #2b3446;
    --portal-side-heading: #5b6472;
    --portal-side-divider: var(--neba-blue-100);
    --portal-side-hover: #e3e6f8;
    --portal-side-active-mark: inset 4px 0 0 var(--neba-blue-700);
    --portal-side-focus: var(--neba-blue-700);
    --portal-side-close: #2b3446;

    grid-template-areas: "bar bar" "side main" "side foot";
}

.portal-bar {
    grid-area: bar;
    position: sticky;
    top: 0;
    z-index: 20;
    display: flex;
    gap: 0.875rem;
    align-items: center;
    padding: 0 1.25rem;
    border-bottom: 1px solid var(--portal-bar-border);
    background: var(--portal-bar-background);
    color: var(--portal-bar-ink);
}

.portal-menu-button {
    display: none;
}

.portal-menu-close {
    position: absolute;
    top: 0.5rem;
    right: 0.5rem;
    display: none;
    padding: 0.375rem;
    border: 0;
    border-radius: var(--neba-radius);
    background: none;
    color: var(--portal-side-close);
    cursor: pointer;
}

.portal-menu-close:focus-visible {
    outline: 2px solid var(--portal-side-focus);
    outline-offset: 2px;
}

.portal-menu-button {
    padding: 0.375rem;
    border: 0;
    border-radius: var(--neba-radius);
    background: none;
    color: inherit;
    cursor: pointer;
}

.portal-back {
    display: inline-flex;
    gap: 0.375rem;
    align-items: center;
    margin-left: auto;
    font-size: 0.875rem;
    font-weight: 500;
    color: var(--portal-link-ink);
    text-decoration: none;
    white-space: nowrap;
}

.portal-back .material-symbols-outlined {
    font-size: 1.25rem;
}

.portal-menu-button:focus-visible,
.portal-back:focus-visible {
    outline: 2px solid var(--portal-bar-focus);
    outline-offset: 2px;
}

/* The account button is drawn for the blue public banner: a white circle, invisible on a white bar. */
.portal-bar ::deep .account-trigger {
    border-color: var(--portal-account-border);
}

.portal-side {
    grid-area: side;
    position: sticky;
    top: 0;
    align-self: start;
    height: 100vh;
    overflow: auto;
    background: var(--portal-side-background);
}

/* The sidebar starts below the bar, which stays in view. The space at its top is for the logo, which hangs from the bar. */
.portal--band .portal-side {
    top: var(--portal-bar-height);
    height: calc(100vh - var(--portal-bar-height));
    padding-top: 3.875rem;
    border-right: 1px solid var(--neba-blue-100);
}

/* A dialog opened from the sidebar has to cover the top bar too. */
.portal-side:has(.neba-modal-backdrop) {
    z-index: 50;
}

.portal-main {
    grid-area: main;
    width: 100%;
    min-width: 0;
    max-width: 1320px;
    padding: 1.375rem 1.75rem 2.25rem;
}

.portal-main:focus {
    outline: none;
}

.portal-foot {
    grid-area: foot;
    padding: 0.625rem 1.75rem;
    border-top: 1px solid var(--neba-border);
    font-size: 0.8125rem;
    color: var(--neba-text-muted);
    text-align: right;
}

.portal-backdrop {
    display: none;
}

/* Keep this width in step with WIDE_SCREEN in management-drawer.js. */
@media (max-width: 900px) {
    .portal {
        grid-template: var(--portal-bar-height) 1fr auto / minmax(0, 1fr);
        grid-template-areas: "bar" "main" "foot";
    }

    .portal--band {
        --portal-bar-height: 60px;
    }

    /* The tournament's name needs the room; the arrow keeps its text for a screen reader. */
    .portal--band .portal-back-text {
        position: absolute;
        width: 1px;
        height: 1px;
        overflow: hidden;
        clip-path: inset(50%);
    }

    .portal-bar {
        gap: 0.625rem;
        padding: 0 0.75rem;
    }

    .portal-menu-button,
    .portal-menu-close {
        display: flex;
    }

    .portal-side,
    .portal--band .portal-side {
        position: fixed;
        inset: 0 auto 0 0;
        z-index: 40;
        width: min(300px, 86vw);
        height: 100vh;
        visibility: hidden;
        transform: translateX(-102%);
        transition: transform 0.18s ease, visibility 0.18s;
    }

    /* No visibility transition on the way in: the drawer must be visible when the script moves focus into it. */
    .portal[data-menu-open] .portal-side {
        visibility: visible;
        transform: none;
        transition: transform 0.18s ease;
    }

    /* Room for the close button. */
    .portal--band .portal-side {
        padding-top: 3rem;
    }

    .portal[data-menu-open] .portal-backdrop {
        position: fixed;
        inset: 0;
        z-index: 30;
        display: block;
        background: rgba(0, 0, 0, 0.45);
    }

    .portal-main {
        padding: 1rem 1rem 1.75rem;
    }

    .portal-foot {
        padding: 0.625rem 1rem;
    }
}

@media (prefers-reduced-motion: reduce) {
    .portal-side,
    .portal[data-menu-open] .portal-side {
        transition: none;
    }
}
```

**New `src/Neba.Website.Server/Layout/PortalSidebar.razor`.** The sidebar's look, with the links left to each portal.

```razor
@* The sidebar's look for both portals. Each portal draws its own links inside it, with the side-link, side-group and
   side-divider classes. *@

<nav class="side" aria-label="@Label">
    @ChildContent
</nav>

@code {
    /// <summary>What a screen reader calls this menu.</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public RenderFragment ChildContent { get; set; } = default!;
}
```

**New `src/Neba.Website.Server/Layout/PortalSidebar.razor.css`.** Move it with `git mv` from `ManagementSidebar.razor.css`, which then no longer exists. `::deep` reaches the links, which each portal's own component draws.

```css
.side {
    padding: 0 0.75rem 1rem;
    color: var(--portal-side-ink);
}

.side ::deep .side-brand {
    display: flex;
    gap: 0.625rem;
    align-items: center;
    height: 52px;
    margin-bottom: 0.75rem;
    padding: 0 0.5rem;
    border-bottom: 1px solid rgba(255, 255, 255, 0.15);
    font: 800 1.0625rem/1 var(--neba-font-display);
    color: #fff;
}

.side ::deep .side-brand img {
    height: 2rem;
}

.side ::deep .side-group {
    margin: 0;
    padding: 1.125rem 0.625rem 0.375rem;
    font: 600 0.8125rem/1.2 var(--neba-font-base);
    color: var(--portal-side-heading);
}

.side ::deep .side-link {
    display: flex;
    gap: 0.625rem;
    align-items: center;
    padding: 0.5rem 0.625rem;
    border-radius: var(--neba-radius);
    font-size: 0.90625rem;
    line-height: 1.25;
    color: inherit;
    text-decoration: none;
}

.side ::deep .side-link .material-symbols-outlined {
    font-size: 1.25rem;
}

.side ::deep .side-link:hover {
    background: var(--portal-side-hover);
}

.side ::deep .side-link.active {
    background: #fff;
    box-shadow: var(--portal-side-active-mark);
    font-weight: 600;
    color: var(--neba-blue-brand);
}

.side ::deep .side-link:focus-visible {
    outline: 2px solid var(--portal-side-focus);
    outline-offset: 2px;
}

.side ::deep .side-divider {
    margin: 0.875rem 0.625rem;
    border: 0;
    border-top: 1px solid var(--portal-side-divider);
}

.side ::deep button.side-link {
    width: 100%;
    border: 0;
    background: none;
    font-family: inherit;
    text-align: left;
    cursor: pointer;
}

.side ::deep .system-tools-external {
    margin-left: auto;
    font-size: 1rem;
}

/* The confirmation opens from inside the sidebar, and would take its pale text. */
.side ::deep .neba-modal-content {
    color: var(--neba-text);
}
```

**New `src/Neba.Website.Server/Layout/PortalPipeline.cs`.** The middleware both portals call.

```csharp
namespace Neba.Website.Server.Layout;

#pragma warning disable CA1708 // Identifiers should differ by more than case

/// <summary>
/// The middleware both portals share. Each takes the portal's own test for which addresses it covers.
/// </summary>
internal static class PortalPipeline
{
    extension(WebApplication app)
    {
        /// <summary>Keeps every response of a portal out of caches and search engines, redirects and refusals included.</summary>
        public void UsePortalHeaders(Func<PathString, bool> contains)
            => app.Use((context, next) =>
            {
                if (contains(context.Request.Path))
                {
                    context.Response.OnStarting(() =>
                    {
                        context.Response.Headers.CacheControl = "no-store";
                        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";

                        return Task.CompletedTask;
                    });
                }

                return next(context);
            });

        /// <summary>
        /// Shows <paramref name="noAccessRoute"/> in place of a portal page that was refused, under the refused address.
        /// <c>UseRouting</c> must come after this.
        /// </summary>
        public void UsePortalNoAccessPage(Func<PathString, bool> contains, string noAccessRoute)
            => app.UseWhen(
                context => contains(context.Request.Path),
                branch => branch.UseStatusCodePagesWithReExecute(noAccessRoute, createScopeForStatusCodePages: true));
    }
}
```

**Replace `src/Neba.Website.Server/Layout/ManagementLayout.razor`.** Now a thin user of the frame.

```razor
@inherits LayoutComponentBase

@* This lives in Layout and not in Management: that folder's _Imports.razor sets this layout, and a layout that has
   itself as its layout never finishes rendering. *@

<PortalFrame BackHref="/" BackText="Back to BowlNEBA">
    <Name><span class="portal-name">Management</span></Name>
    <Sidebar><ManagementSidebar /></Sidebar>
    <ChildContent>@Body</ChildContent>
</PortalFrame>
```

**Replace `src/Neba.Website.Server/Layout/ManagementLayout.razor.css`.** Only the name in the bar is left.

```css
/* The navy sidebar names the portal on a wide screen; the bar does on a narrow one. */
.portal-name {
    display: none;
    font: 800 1.0625rem/1 var(--neba-font-display);
}

@media (max-width: 900px) {
    .portal-name {
        display: block;
    }
}
```

**Edit `src/Neba.Website.Server/Layout/ManagementSidebar.razor`.** Only the outer element changes.

```diff
@@ -6,5 +6,5 @@
    a module the person has lost. SystemTools is the exception: it is interactive, as the account menu is. *@
 
-<nav class="side" aria-label="Management">
+<PortalSidebar Label="Management">
     <div class="side-brand">
         <img src="images/neba-logo.png" alt="" />
@@ -51,5 +51,5 @@
         }
     }
-</nav>
+</PortalSidebar>
 
 @code {
```

**Edit `src/Neba.Website.Server/Management/ManagementPortalConfiguration.cs`.** Same behavior, through `PortalPipeline`.

```diff
@@ -4,4 +4,5 @@ using Microsoft.AspNetCore.Authentication.Cookies;
 using Microsoft.AspNetCore.Authorization;
 
+using Neba.Website.Server.Layout;
 using Neba.Website.Server.Management.Bowlers.Addresses;
 using Neba.Website.Server.Management.TaxReporting.Earnings;
@@ -66,23 +67,6 @@ internal static class ManagementPortalConfiguration
         public WebApplication UseManagementPortalStatusPages()
         {
-            app.Use((context, next) =>
-            {
-                if (ManagementPortal.Contains(context.Request.Path))
-                {
-                    context.Response.OnStarting(() =>
-                    {
-                        context.Response.Headers.CacheControl = "no-store";
-                        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
-
-                        return Task.CompletedTask;
-                    });
-                }
-
-                return next(context);
-            });
-
-            app.UseWhen(
-                context => ManagementPortal.Contains(context.Request.Path),
-                branch => branch.UseStatusCodePagesWithReExecute(ManagementPortal.NoAccessRoute, createScopeForStatusCodePages: true));
+            app.UsePortalHeaders(ManagementPortal.Contains);
+            app.UsePortalNoAccessPage(ManagementPortal.Contains, ManagementPortal.NoAccessRoute);
 
             app.UseWhen(
```

**Edit `src/Neba.Website.Server/Management/NoAccessMessage.razor`.** A slot for the buttons.

```diff
@@ -9,10 +9,23 @@
     <p class="no-access-hint">If someone just gave you access, sign out and back in.</p>
     <div class="no-access-actions">
-        <AuthorizeView Policy="@ManagementPortal.AccessPolicy">
-            <Authorized>
-                <a class="neba-btn neba-btn-primary" href="@ManagementPortal.HomeRoute">Go to Management home</a>
-            </Authorized>
-        </AuthorizeView>
-        <a class="neba-btn neba-btn-secondary" href="/" data-enhance-nav="false">Back to BowlNEBA</a>
+        @if (Actions is not null)
+        {
+            @Actions
+        }
+        else
+        {
+            <AuthorizeView Policy="@ManagementPortal.AccessPolicy">
+                <Authorized>
+                    <a class="neba-btn neba-btn-primary" href="@ManagementPortal.HomeRoute">Go to Management home</a>
+                </Authorized>
+            </AuthorizeView>
+            <a class="neba-btn neba-btn-secondary" href="/" data-enhance-nav="false">Back to BowlNEBA</a>
+        }
     </div>
 </div>
+
+@code {
+    /// <summary>The buttons, or null for the Management Portal's.</summary>
+    [Parameter]
+    public RenderFragment? Actions { get; set; }
+}
```

**Edit `src/Neba.Website.Server/wwwroot/js/management-drawer.js`.** The comment names the file the width now lives in.

```diff
@@ -2,5 +2,5 @@
 // so it keeps working after Blazor swaps the page in place.
 
-// Keep in step with the max-width in ManagementLayout.razor.css.
+// Keep in step with the max-width in PortalFrame.razor.css.
 export const WIDE_SCREEN = '(min-width: 901px)';
```

#### Portal names, areas and access

**New `src/Neba.Website.Server/Tournaments/Portal/TournamentPortal.cs`.** The shared names, and how an address is read. The no-access page sits outside `/tournaments/{id}`, because it stands in for pages of any tournament.

```csharp
namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// The names the Tournament Portal's parts share, and how its addresses are read.
/// </summary>
internal static class TournamentPortal
{
    public const string HomeRoute = "/tournaments/{Id}/portal";

    /// <summary>Outside every tournament's address, because it stands in for pages of any of them.</summary>
    public const string NoAccessRoute = "/tournament-portal/no-access";

    /// <summary>
    /// Passes for a signed-in person who may open at least one area. Guards the overview and the link on the tournament's
    /// page alone, and only on the website: an API endpoint guarded by it would let one area's holder into every other.
    /// </summary>
    public const string AccessPolicy = "CanAccessTournamentPortal";

    /// <summary>Passes for nobody. Guards every portal address that no area owns.</summary>
    public const string RefuseAllPolicy = "TournamentPortalRefuseAll";

    public const string SquadsSegment = "squads";

    private const string TournamentsSegment = "tournaments";
    private const string PortalSegment = "portal";

    public static bool Contains(PathString path)
        => path.StartsWithSegments(NoAccessRoute, StringComparison.OrdinalIgnoreCase) || TryRead(path, out _, out _);

    public static string HomeHref(string tournamentId) => $"{TournamentHref(tournamentId)}/{PortalSegment}";

    public static string TournamentHref(string tournamentId)
        => $"/{TournamentsSegment}/{Uri.EscapeDataString(tournamentId)}";

    /// <summary>
    /// Splits a portal address, or a page's route, into the tournament and what follows <c>/portal/</c>, which is empty
    /// for the overview.
    /// </summary>
    public static bool TryRead(PathString path, out string tournamentId, out string areaPath)
    {
        tournamentId = areaPath = string.Empty;

        if (path.Value?.Split('/') is not ["", var first, { Length: > 0 } id, var third, .. var rest]
            || !first.Equals(TournamentsSegment, StringComparison.OrdinalIgnoreCase)
            || !third.Equals(PortalSegment, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        tournamentId = id;
        areaPath = string.Join('/', rest).TrimEnd('/');

        return true;
    }

    /// <summary>The squad in an area path, or null when the page is not about one squad.</summary>
    public static string? SquadIn(string areaPath)
        => areaPath.Split('/') is [var first, { Length: > 0 } squadId, _, ..]
            && first.Equals(SquadsSegment, StringComparison.OrdinalIgnoreCase)
                ? squadId
                : null;
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/TournamentArea.cs`.** One area. `IsPerSquad` lets two areas under one squad have different permissions.

```csharp
using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// One area of the Tournament Portal: its place in the sidebar, the addresses it owns and the permission that opens it.
/// </summary>
internal sealed record TournamentArea
{
    public required string Name { get; init; }

    /// <summary>One of <see cref="TournamentAreaGroups"/>.</summary>
    public required string Group { get; init; }

    /// <summary>The area's address after <c>/portal/</c>. It owns this address and every address below it.</summary>
    public required string Path { get; init; }

    /// <summary>
    /// True when the area is about one squad. It then also owns <c>squads/{squad}/{Path}</c>, and <see cref="Path"/> on
    /// its own leads to the squad to show first.
    /// </summary>
    public bool IsPerSquad { get; init; }

    /// <summary>A Material Symbols name.</summary>
    public required string Icon { get; init; }

    /// <summary>The area's view permission. Actions inside the area check their own permission as well.</summary>
    public required Permissions Permission { get; init; }

    /// <summary>The area's address, for <paramref name="squadId"/> when the area is about one squad and one is known.</summary>
    public string Href(string tournamentId, string? squadId = null)
        => IsPerSquad && squadId is not null
            ? $"{TournamentPortal.HomeHref(tournamentId)}/{TournamentPortal.SquadsSegment}/{Uri.EscapeDataString(squadId)}/{Path}"
            : $"{TournamentPortal.HomeHref(tournamentId)}/{Path}";

    public bool Owns(string areaPath)
    {
        if (IsPerSquad && TournamentPortal.SquadIn(areaPath) is not null)
        {
            // What follows "squads/{squad}/".
            return IsAtOrBelow(areaPath.Split('/', 3)[2]);
        }

        return IsAtOrBelow(areaPath);
    }

    private bool IsAtOrBelow(string path)
        => path.Equals(Path, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(Path + "/", StringComparison.OrdinalIgnoreCase);
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/TournamentAreaGroups.cs`.** The placeholder group names.

```csharp
namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// The sidebar's group names. Placeholders: ask the product owner for the final ones before the first real area ships.
/// </summary>
internal static class TournamentAreaGroups
{
    public const string Setup = "Setup";

    public const string Competition = "Competition";

    public const string Money = "Money";

    public const string WrapUp = "Wrap-up";
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/TournamentAreaCatalog.cs`.** The registered areas.

```csharp
using System.Security.Claims;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Tournaments.Portal.Samples;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// The registered areas. The sidebar, the portal policy and the lock on every portal page all read them.
/// </summary>
internal sealed class TournamentAreaCatalog(IReadOnlyCollection<TournamentArea> areas)
{
    // Every area goes here, in sidebar order. A portal address that no area owns is refused.
    private static readonly IReadOnlyCollection<TournamentArea> Registered = SampleAreas.All;

    public static TournamentAreaCatalog Create() => new(Registered);

    public IReadOnlyCollection<TournamentArea> VisibleTo(ClaimsPrincipal user)
        => [.. areas.Where(area => user.HasAnyPermission([area.Permission]))];

    /// <summary>True when <paramref name="user"/> may open at least one area.</summary>
    public bool AnyVisibleTo(ClaimsPrincipal user) => areas.Any(area => user.HasAnyPermission([area.Permission]));

    /// <summary>The area that owns <paramref name="areaPath"/>, or null. The longest match wins.</summary>
    public TournamentArea? FindOwner(string areaPath)
        => areas.Where(area => area.Owns(areaPath)).MaxBy(area => area.Path.Length);
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/TournamentPortalConfiguration.cs`.** The policies, the refusal and the lock on each page.

```csharp
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

using Neba.Website.Server.Layout;

namespace Neba.Website.Server.Tournaments.Portal;

#pragma warning disable CA1708 // Identifiers should differ by more than case

/// <summary>
/// Wires the Tournament Portal: its areas, its policies, and the refusal of every address a person may not open.
/// </summary>
internal static class TournamentPortalConfiguration
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Call after <c>AddAccountServices</c>, which sets up the cookie. Only tests pass <paramref name="catalog"/>.
        /// </summary>
        public IServiceCollection AddTournamentPortal(TournamentAreaCatalog? catalog = null)
        {
            catalog ??= TournamentAreaCatalog.Create();

            services.AddSingleton(catalog);
            services.AddScoped<PortalTournamentLoader>();

            services.AddAuthorizationBuilder()
                .AddPolicy(TournamentPortal.AccessPolicy, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireAssertion(context => catalog.AnyVisibleTo(context.User)))
                .AddPolicy(TournamentPortal.RefuseAllPolicy, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireAssertion(_ => false));

            services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
            {
                var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;

                options.Events.OnRedirectToAccessDenied = context => TournamentPortal.Contains(context.Request.Path)
                    ? RefuseAsync(context.HttpContext)
                    : redirectToAccessDenied(context);
            });

            return services;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// Sets the portal's response headers, and gives its addresses the no-access page. Call after
        /// <c>UseManagementPortalStatusPages</c>, whose not-found page then never sees a refusal that this one has
        /// answered, and before <c>UseRouting</c>.
        /// </summary>
        public WebApplication UseTournamentPortalStatusPages()
        {
            app.UsePortalHeaders(TournamentPortal.Contains);
            app.UsePortalNoAccessPage(TournamentPortal.Contains, TournamentPortal.NoAccessRoute);

            return app;
        }

        /// <summary>
        /// Gives each portal page the policy of the area that owns its address, whatever the page itself declares, and
        /// refuses a page that no area owns. Then refuses every portal address that has no page.
        /// </summary>
        public void MapTournamentPortal(RazorComponentsEndpointConventionBuilder pages)
        {
            var catalog = app.Services.GetRequiredService<TournamentAreaCatalog>();

            pages.Add(endpoint => Lock(endpoint, catalog));

            app.MapTournamentPortalFallback();
        }

        internal void MapTournamentPortalFallback()
            => app.Map(TournamentPortal.HomeRoute + "/{**path}", () => Results.StatusCode(StatusCodes.Status403Forbidden))
                .RequireAuthorization(TournamentPortal.RefuseAllPolicy);
    }

    internal static void Lock(EndpointBuilder endpoint, TournamentAreaCatalog catalog)
    {
        var route = "/" + (endpoint as RouteEndpointBuilder)?.RoutePattern.RawText?.TrimStart('/');

        if (!TournamentPortal.Contains(route))
        {
            return;
        }

        endpoint.Metadata.Add(PolicyFor(route, catalog));
    }

    private static AuthorizeAttribute PolicyFor(string route, TournamentAreaCatalog catalog)
    {
        if (route.Equals(TournamentPortal.NoAccessRoute, StringComparison.OrdinalIgnoreCase))
        {
            return new AuthorizeAttribute();
        }

        // False for an address below the no-access page, which nothing owns.
        if (!TournamentPortal.TryRead(route, out _, out var areaPath))
        {
            return new AuthorizeAttribute(TournamentPortal.RefuseAllPolicy);
        }

        return areaPath.Length == 0
            ? new AuthorizeAttribute(TournamentPortal.AccessPolicy)
            : new AuthorizeAttribute(catalog.FindOwner(areaPath)?.Permission.PolicyName ?? TournamentPortal.RefuseAllPolicy);
    }

    internal static Task RefuseAsync(HttpContext context)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<TournamentAreaCatalog>>();
        logger.LogTournamentPortalRefused(context.User.FindFirstValue(ClaimTypes.NameIdentifier), context.Request.Path);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;

        return Task.CompletedTask;
    }
}

internal static partial class TournamentPortalLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "The Tournament Portal refused user {UserId} at {Path}")]
    public static partial void LogTournamentPortalRefused(
        this ILogger<TournamentAreaCatalog> logger, string? userId, PathString path);
}
```

#### Loading the tournament

**New `src/Neba.Website.Server/Tournaments/Portal/PortalTournament.cs`.** Public because `[PersistentState]` needs a public property.

```csharp
using System.Globalization;

using Neba.Website.Server.Tournaments.Detail;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// What the portal's frame and overview show of a tournament. It leaves out the lane pattern, which the API returns to
/// staff before bowlers may see it and which needs its own permission, and the reservations, which are a placeholder.
/// </summary>
public sealed record PortalTournament
{
    /// <summary>The tournament's ID.</summary>
    public required string Id { get; init; }

    /// <summary>The tournament's public name.</summary>
    public required string Name { get; init; }

    /// <summary>The first day.</summary>
    public required DateOnly StartDate { get; init; }

    /// <summary>The last day, which is the first day for a one-day tournament.</summary>
    public required DateOnly EndDate { get; init; }

    /// <summary>The format's name, for example "Singles".</summary>
    public required string TournamentType { get; init; }

    /// <summary>Scheduled, Completed, Truncated or Cancelled.</summary>
    public required string Status { get; init; }

    /// <summary>The tournament's own logo, then its title sponsor's, then the image for its type.</summary>
    public required string LogoSrc { get; init; }

    /// <summary>The host's name, or null while there is no host.</summary>
    public string? BowlingCenterName { get; init; }

    /// <summary>The host's city.</summary>
    public string? BowlingCenterCity { get; init; }

    /// <summary>The host's state or province.</summary>
    public string? BowlingCenterState { get; init; }

    /// <summary>For example "January 16 to 17, 2027".</summary>
    public string FormatDates()
    {
        var end = EndDate.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);

        if (StartDate == EndDate)
        {
            return end;
        }

        if (StartDate.Year != EndDate.Year)
        {
            return $"{StartDate.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)} to {end}";
        }

        var start = StartDate.ToString("MMMM d", CultureInfo.InvariantCulture);

        return StartDate.Month == EndDate.Month
            ? $"{start} to {EndDate.ToString("d, yyyy", CultureInfo.InvariantCulture)}"
            : $"{start} to {end}";
    }

    internal static PortalTournament From(TournamentDetailViewModel tournament)
        => new()
        {
            Id = tournament.Id,
            Name = tournament.Name,
            StartDate = tournament.StartDate,
            EndDate = tournament.EndDate,
            TournamentType = tournament.TournamentType,
            Status = tournament.Status,
            LogoSrc = tournament.DisplayLogoSrc,
            BowlingCenterName = tournament.BowlingCenterName,
            BowlingCenterCity = tournament.BowlingCenterCity,
            BowlingCenterState = tournament.BowlingCenterState,
        };
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/PortalTournamentLoader.cs`.** The layout and the overview share one call. A circuit asks again, because it can stay open for hours.

```csharp
using ErrorOr;

using Neba.Api.Contracts.Tournaments;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Detail;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// Loads the portal's tournament. Scoped, so the layout and the page it holds share one call to the API.
/// </summary>
internal sealed class PortalTournamentLoader(ApiExecutor apiExecutor, ITournamentsApi tournamentsApi)
{
    private PortalTournament? _loaded;

    /// <summary>
    /// The tournament, from memory when this request has loaded it. The error is <see cref="ErrorType.NotFound"/> when there
    /// is no such tournament.
    /// </summary>
    public async Task<ErrorOr<PortalTournament>> GetAsync(string tournamentId, CancellationToken cancellationToken = default)
        => _loaded is { } loaded && loaded.Id.Equals(tournamentId, StringComparison.OrdinalIgnoreCase)
            ? loaded
            : await LoadAsync(tournamentId, cancellationToken);

    /// <summary>The tournament as it is now. For a circuit, which can outlive many changes to the tournament.</summary>
    public async Task<ErrorOr<PortalTournament>> LoadAsync(string tournamentId, CancellationToken cancellationToken = default)
    {
        var result = await apiExecutor.ExecuteAsync(
            "TournamentsApi",
            "GetTournamentDetail",
            ct => tournamentsApi.GetTournamentAsync(tournamentId, ct),
            cancellationToken);

        if (result.IsError)
        {
            // The API answers 400 to an ID that is not one, which is no different to the person from one that is not used.
            return result.FirstError.Type == ErrorType.Validation
                ? Error.NotFound(result.FirstError.Code, result.FirstError.Description)
                : result.FirstError;
        }

        _loaded = PortalTournament.From(result.Value.ToViewModel());

        return _loaded;
    }
}
```

#### Layout and pages

**New `src/Neba.Website.Server/Layout/TournamentPortalLayout.razor`.** A missing tournament answers 403, as a forbidden page does. A failed load answers 503. A person with no area causes no API call.

```razor
@inherits LayoutComponentBase
@using ErrorOr
@using Microsoft.AspNetCore.Diagnostics
@using Neba.Website.Server.Tournaments.Portal
@inject PortalTournamentLoader Loader
@inject TournamentAreaCatalog Catalog

@* This lives in Layout and not in Tournaments/Portal: that folder's _Imports.razor sets this layout, and a layout that has
   itself as its layout never finishes rendering. *@

<PortalFrame Band="true"
             BackHref="@(_isMissing || _tournamentId is null ? "/tournaments" : TournamentPortal.TournamentHref(_tournamentId))"
             BackText="@(_isMissing || _tournamentId is null ? "Back to tournaments" : "Back to tournament")">
    <Name>
        <div class="tournament">
            <img src="@(_tournament?.LogoSrc ?? "/images/neba-logo.png")" alt="" />
            <div class="tournament-text">
                <strong>@(_tournament?.Name ?? "Tournament Portal")</strong>
                @if (_tournament is not null)
                {
                    <span>@_tournament.FormatDates()@(_tournament.BowlingCenterName is { } center ? $", at {center}" : null)</span>
                }
            </div>
        </div>
    </Name>
    <Sidebar>
        <TournamentPortalSidebar TournamentId="@(_isMissing ? null : _tournamentId)" AreaPath="@_areaPath" />
    </Sidebar>
    <ChildContent>
        @if (_isMissing)
        {
            <TournamentPortalNoAccess />
        }
        else if (_hasFailed)
        {
            <TournamentPortalUnavailable />
        }
        else
        {
            @Body
        }
    </ChildContent>
</PortalFrame>

@code {
    private PortalTournament? _tournament;
    private string? _tournamentId;
    private string _areaPath = string.Empty;
    private bool _isMissing;
    private bool _hasFailed;

    [CascadingParameter]
    private HttpContext? HttpContext { get; set; }

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationState { get; set; }

    protected override async Task OnInitializedAsync()
    {
        // A refused page is drawn at the no-access page's address, so the tournament is in the address that was asked for.
        var path = HttpContext?.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath ?? HttpContext?.Request.Path;

        if (path is null || !TournamentPortal.TryRead(path, out var id, out _areaPath))
        {
            return;
        }

        _tournamentId = id;

        // A person with no area is always refused, whether or not the tournament exists.
        if (AuthenticationState is null || !Catalog.AnyVisibleTo((await AuthenticationState).User))
        {
            return;
        }

        var result = await Loader.GetAsync(id);

        if (!result.IsError)
        {
            _tournament = result.Value;
            return;
        }

        _isMissing = result.FirstError.Type == ErrorType.NotFound;
        _hasFailed = !_isMissing;
        HttpContext!.Response.StatusCode = _isMissing ? StatusCodes.Status403Forbidden : StatusCodes.Status503ServiceUnavailable;
    }
}
```

**New `src/Neba.Website.Server/Layout/TournamentPortalLayout.razor.css`.** The hanging logo tile.

```css
.tournament {
    display: flex;
    align-items: center;
    min-width: 0;
}

/* Hangs from the bar over the sidebar. Fitted and never cropped: a title sponsor's logo can stand in, and may be wide. */
.tournament img {
    position: absolute;
    top: 14px;
    left: 24px;
    width: 120px;
    height: 120px;
    border: 4px solid #fff;
    border-radius: 12px;
    background: #fff;
    box-shadow: 0 2px 8px rgba(5, 39, 103, 0.3);
    object-fit: contain;
}

/* Lines up with the page, past the 232px sidebar. The bar already has 1.25rem of the page's 1.75rem. */
.tournament-text {
    min-width: 0;
    margin-left: calc(232px + 0.5rem);
}

.tournament strong,
.tournament span {
    display: block;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
}

.tournament strong {
    font: 800 1.5rem/1.2 var(--neba-font-display);
}

.tournament span {
    font-size: 0.90625rem;
}

@media (max-width: 900px) {
    .tournament {
        gap: 0.625rem;
    }

    .tournament img {
        position: static;
        flex: none;
        width: 44px;
        height: 44px;
        border-width: 2px;
        border-radius: 6px;
    }

    .tournament-text {
        margin-left: 0;
    }

    .tournament strong {
        font-size: 1rem;
    }

    .tournament span {
        display: none;
    }
}
```

**New `src/Neba.Website.Server/Layout/TournamentPortalSidebar.razor`.** Marks the current area from the catalog, not with `NavLink`, because a squad area has an address for each squad.

```razor
@using Neba.Website.Server.Tournaments.Portal
@inject TournamentAreaCatalog Catalog

@* Drawn on the server on each page load, from the cookie as it is now. It has no circuit, so it can never keep showing an
   area the person has lost. *@

<PortalSidebar Label="Tournament Portal">
    @if (TournamentId is { } id && _groups.Count > 0)
    {
        @Link(TournamentPortal.HomeHref(id), "home", "Overview", AreaPath.Length == 0)

        @foreach (var group in _groups)
        {
            <h2 class="side-group">@group.Key</h2>

            @foreach (var area in group)
            {
                @Link(area.Href(id, TournamentPortal.SquadIn(AreaPath)), area.Icon, area.Name, area == _current)
            }
        }
    }
</PortalSidebar>

@code {
    private IReadOnlyCollection<IGrouping<string, TournamentArea>> _groups = [];
    private TournamentArea? _current;

    /// <summary>Null when there is no tournament to link to, which leaves the menu empty.</summary>
    [Parameter, EditorRequired]
    public string? TournamentId { get; set; }

    /// <summary>What follows <c>/portal/</c> in the address, which marks the current link and carries its squad to the others.</summary>
    [Parameter, EditorRequired]
    public string AreaPath { get; set; } = string.Empty;

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationState { get; set; }

    // Not NavLink: it compares addresses, and an area about a squad has one for each squad.
    private static RenderFragment Link(string href, string icon, string name, bool isCurrent)
        => @<a class="side-link @(isCurrent ? "active" : null)" href="@href" aria-current="@(isCurrent ? "page" : null)">
            <span class="material-symbols-outlined" aria-hidden="true">@icon</span>
            @name
        </a>;

    protected override async Task OnParametersSetAsync()
    {
        if (AuthenticationState is not null)
        {
            _groups = [.. Catalog.VisibleTo((await AuthenticationState).User).GroupBy(area => area.Group)];
            _current = Catalog.FindOwner(AreaPath);
        }
    }
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/_Imports.razor`.** Sets the layout.

```razor
@layout Neba.Website.Server.Layout.TournamentPortalLayout
```

**New `src/Neba.Website.Server/Tournaments/Portal/TournamentPortalNoAccess.razor`.** The refusal.

```razor
@page "/tournament-portal/no-access"
@using Microsoft.AspNetCore.Authorization
@using Microsoft.AspNetCore.Diagnostics
@using Neba.Website.Server.Management
@attribute [Authorize]
@rendermode InteractiveServer

@* The server renders this in place of a page it refused, under that page's address. The layout shows it for a tournament
   that does not exist. It also stands in for any other error status with no body, which must not read as a refusal. It has
   a render mode because without one the interactive HeadOutlet clears the tab title. *@

<PageTitle>@(IsRefusal ? "No Access" : "Something Went Wrong") - BowlNEBA</PageTitle>

@if (IsRefusal)
{
    <NoAccessMessage>
        <Actions>@Links</Actions>
    </NoAccessMessage>
}
else
{
    <div class="max-w-xl py-8">
        <h1 class="text-2xl font-bold mb-3">Something went wrong</h1>
        <p class="mb-4">Go back and try again.</p>
        @Links
    </div>
}

@code {
    [CascadingParameter]
    private HttpContext? HttpContext { get; set; }

    /// <summary>The status the server is answering, kept for the circuit, which has no request to read it from.</summary>
    [PersistentState]
    public int? OriginalStatusCode { get; set; }

    /// <summary>The tournament in the refused address, kept for the circuit. Null when there is none to go back to.</summary>
    [PersistentState]
    public string? TournamentId { get; set; }

    private bool IsRefusal
        => OriginalStatusCode is null or StatusCodes.Status403Forbidden or StatusCodes.Status404NotFound;

    private RenderFragment Links => @<text>
        @if (TournamentId is { } id)
        {
            <AuthorizeView Policy="@TournamentPortal.AccessPolicy">
                <Authorized>
                    <a class="neba-btn neba-btn-primary" href="@TournamentPortal.HomeHref(id)">Go to Overview</a>
                </Authorized>
            </AuthorizeView>
            <a class="neba-btn neba-btn-secondary" href="@TournamentPortal.TournamentHref(id)" data-enhance-nav="false">Back to tournament</a>
        }
        else
        {
            <a class="neba-btn neba-btn-secondary" href="/tournaments" data-enhance-nav="false">Back to tournaments</a>
        }
    </text>;

    protected override void OnInitialized()
    {
        if (HttpContext?.Features.Get<IStatusCodeReExecuteFeature>() is { } refused)
        {
            OriginalStatusCode ??= refused.OriginalStatusCode;

            if (TournamentPortal.TryRead(refused.OriginalPath, out var id, out _))
            {
                TournamentId ??= id;
            }
        }
    }
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/TournamentPortalUnavailable.razor`.** The failed load.

```razor
@rendermode InteractiveServer
@inject NavigationManager Navigation

@* It has a render mode because without one the interactive HeadOutlet clears the tab title. *@

<PageTitle>Something Went Wrong - BowlNEBA</PageTitle>

<div class="max-w-xl py-8">
    <h1 class="text-2xl font-bold mb-3">We could not load this tournament</h1>
    <p class="mb-4">Nothing was changed. Wait a moment and try again.</p>
    <a class="neba-btn neba-btn-primary" href="@Navigation.Uri" data-enhance-nav="false">Try again</a>
</div>
```

**New `src/Neba.Website.Server/Tournaments/Portal/TournamentPortalHome.razor`.** The overview. Its first line is real; the rest is `OverviewSample`.

```razor
@page "/tournaments/{Id}/portal"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management
@using Neba.Website.Server.Tournaments.Portal.Samples
@attribute [Authorize(Policy = TournamentPortal.AccessPolicy)]
@rendermode InteractiveServer

@inject PortalTournamentLoader Loader

<PageTitle>Tournament Overview - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Overview" Description="@Description" />

<SampleNotice>The name, dates, center and status are real. Everything else on this page is a sample.</SampleNotice>

<OverviewSample TournamentId="@Id" />

@code {
    [Parameter]
    public string Id { get; set; } = string.Empty;

    /// <summary>Kept for the circuit, so the page does not ask for the tournament a second time as it starts.</summary>
    [PersistentState]
    public PortalTournament? Tournament { get; set; }

    private string? Description
    {
        get
        {
            if (Tournament is null)
            {
                return null;
            }

            string?[] place = [Tournament.BowlingCenterName, Tournament.BowlingCenterCity, Tournament.BowlingCenterState];
            var center = string.Join(", ", place.Where(part => part is not null));

            return center.Length == 0
                ? $"{Tournament.TournamentType}. {Tournament.Status}."
                : $"{Tournament.TournamentType} at {center}. {Tournament.Status}.";
        }
    }

    // The layout shows the page only for a tournament it could load, so a failure here means a second call failed. The line
    // under the title is then left out; the frame still names the tournament.
    protected override async Task OnParametersSetAsync()
    {
        if (Tournament is null || !Tournament.Id.Equals(Id, StringComparison.OrdinalIgnoreCase))
        {
            var result = RendererInfo.IsInteractive ? await Loader.LoadAsync(Id) : await Loader.GetAsync(Id);
            Tournament = result.IsError ? null : result.Value;
        }
    }
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/PortalSquad.cs`.** Public because `SquadPicker` is.

```csharp
using System.Globalization;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>One squad to choose on a page about a squad.</summary>
public sealed record PortalSquad
{
    /// <summary>The squad's ID, which goes in the page's address.</summary>
    public required string Id { get; init; }

    /// <summary>The squad's place in the tournament's running order, from 1.</summary>
    public required int Number { get; init; }

    /// <summary>In the bowling center's own time.</summary>
    public required DateTime StartsAt { get; init; }

    /// <summary>For example "Squad 1".</summary>
    public string Name => $"Squad {Number}";

    /// <summary>For example "Saturday, 10:00 AM".</summary>
    public string When => StartsAt.ToString("dddd, h:mm tt", CultureInfo.InvariantCulture);
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/SquadPicker.razor`.** Stays after the samples go: #367 and #368 use it.

```razor
@inject NavigationManager Navigation

@* Chooses the squad a page is about, which is part of the page's address. A row of links, or a dropdown on a phone; CSS
   shows one of them. With one squad there is nothing to choose, so its day and time are plain text. *@

@if (Squads is [var only])
{
    <p class="squad-only">@only.When</p>
}
else if (Squads.Count > 1)
{
    <nav class="squad-row" aria-label="Squads">
        @foreach (var squad in Squads)
        {
            <a @key="squad.Id" href="@HrefFor(squad.Id)" aria-current="@(squad.Id == CurrentId ? "page" : null)">
                <span class="squad-name">@squad.Name</span>
                <span class="squad-when">@squad.When</span>
            </a>
        }
    </nav>

    <div class="squad-select">
        <label for="squad-picker">Squad</label>
        <select id="squad-picker" class="neba-input" value="@CurrentId" @onchange="Choose">
            @foreach (var squad in Squads)
            {
                <option @key="squad.Id" value="@squad.Id">@squad.Name, @squad.When</option>
            }
        </select>
    </div>
}

@code {
    [Parameter, EditorRequired]
    public IReadOnlyList<PortalSquad> Squads { get; set; } = [];

    [Parameter, EditorRequired]
    public string? CurrentId { get; set; }

    /// <summary>The page's address for a squad.</summary>
    [Parameter, EditorRequired]
    public Func<string, string> HrefFor { get; set; } = default!;

    private void Choose(ChangeEventArgs change)
    {
        if (change.Value is string { Length: > 0 } squadId)
        {
            Navigation.NavigateTo(HrefFor(squadId));
        }
    }
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/SquadPicker.razor.css`.** Shows the row or the dropdown.

```css
.squad-only {
    margin: 0 0 1.125rem;
    font: 700 1.0625rem/1.3 var(--neba-font-display);
}

.squad-row {
    display: flex;
    flex-wrap: wrap;
    gap: 0.375rem;
    margin-bottom: 1.125rem;
    border-bottom: 2px solid var(--neba-blue-100);
}

.squad-row a {
    margin-bottom: -2px;
    padding: 0.5625rem 1rem 0.625rem;
    border-bottom: 4px solid transparent;
    color: var(--neba-text);
    text-decoration: none;
}

.squad-row a:hover {
    background: #eef0fb;
}

.squad-row a:focus-visible {
    outline: 2px solid var(--neba-blue-700);
    outline-offset: 2px;
}

.squad-row a[aria-current] {
    border-bottom-color: var(--neba-blue-700);
}

.squad-name {
    display: block;
    font: 700 1rem/1.3 var(--neba-font-display);
}

.squad-row a[aria-current] .squad-name {
    color: var(--neba-blue-700);
}

.squad-when {
    font-size: 0.84375rem;
    color: var(--neba-text-muted);
}

.squad-select {
    display: none;
    margin-bottom: 1rem;
}

.squad-select label {
    font-weight: 600;
}

/* The width at which the portal's sidebar becomes a drawer. */
@media (max-width: 900px) {
    .squad-row {
        display: none;
    }

    .squad-select {
        display: block;
    }
}
```

#### Samples

#307 deletes this folder, the line in `TournamentAreaCatalog` that reads it, and the notice and `OverviewSample` in `TournamentPortalHome`.

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/SampleAreas.cs`.** The five areas.

```csharp
using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Tournaments.Portal.Samples;

/// <summary>
/// Areas that show how the sidebar is grouped until real ones arrive. The first real area removes this whole folder.
/// </summary>
internal static class SampleAreas
{
    /// <summary>The value of <c>Permissions.ManageTournamentStatus.PolicyName</c>, which an attribute cannot read.</summary>
    public const string Policy = "Permission:Tournaments.ManageTournamentStatus";

    public static readonly TournamentArea LanePattern = Create("Lane Pattern", TournamentAreaGroups.Setup, "lane-pattern", "water_drop");

    public static readonly TournamentArea LaneAssignments =
        Create("Lane Assignments", TournamentAreaGroups.Competition, "lanes", "view_column") with { IsPerSquad = true };

    public static readonly TournamentArea Finals = Create("Finals", TournamentAreaGroups.Competition, "finals", "emoji_events");

    public static readonly TournamentArea Fines = Create("Fines", TournamentAreaGroups.Money, "fines", "receipt_long");

    public static readonly TournamentArea Reports = Create("Reports", TournamentAreaGroups.WrapUp, "reports", "description");

    public static IReadOnlyCollection<TournamentArea> All { get; } = [LanePattern, LaneAssignments, Finals, Fines, Reports];

    private static TournamentArea Create(string name, string group, string path, string icon)
        => new() { Name = name, Group = group, Path = path, Icon = icon, Permission = Permissions.ManageTournamentStatus };
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/SampleSquads.cs`.** Made-up squads and bowlers.

```csharp
namespace Neba.Website.Server.Tournaments.Portal.Samples;

/// <summary>Made-up squads and bowlers.</summary>
internal static class SampleSquads
{
    private static readonly string[] FirstNames =
        ["Dana", "Lee", "Morgan", "Chris", "Pat", "Alex", "Jamie", "Robin", "Casey", "Terry", "Jordan"];

    private static readonly string[] LastNames =
        ["Abbott", "Burke", "Costa", "Dunn", "Ellis", "Foley", "Grant", "Hale", "Irving", "Joyce", "Keane", "Lowell", "Marsh"];

    private static readonly int[] BowlerCounts = [42, 58, 31];

    public static IReadOnlyList<PortalSquad> All { get; } =
        [
            new() { Id = "1", Number = 1, StartsAt = new DateTime(2027, 1, 16, 10, 0, 0, DateTimeKind.Unspecified) },
            new() { Id = "2", Number = 2, StartsAt = new DateTime(2027, 1, 16, 14, 0, 0, DateTimeKind.Unspecified) },
            new() { Id = "3", Number = 3, StartsAt = new DateTime(2027, 1, 17, 9, 0, 0, DateTimeKind.Unspecified) },
        ];

    public static int BowlersIn(PortalSquad squad) => BowlerCounts[squad.Number - 1];

    /// <summary>The squad's lane pairs: spots A and B on the odd lane, C and D on the even one. Null is an open spot.</summary>
    public static IReadOnlyList<IReadOnlyDictionary<char, string?>> PairsIn(PortalSquad squad)
    {
        var bowlers = BowlersIn(squad);
        var pairs = (bowlers + 3) / 4;

        // One bowler on every lane before a second on any, so a short squad leaves B and D open.
        return [.. Enumerable.Range(0, pairs).Select(pair => new Dictionary<char, string?>
        {
            ['A'] = NameOf(pair),
            ['C'] = NameOf(pairs + pair),
            ['B'] = NameOf((pairs * 2) + pair),
            ['D'] = NameOf((pairs * 3) + pair),
        })];

        string? NameOf(int bowler) => bowler < bowlers
            ? $"{FirstNames[((bowler * 7) + squad.Number) % FirstNames.Length]} {LastNames[((bowler * 5) + (squad.Number * 3)) % LastNames.Length]}"
            : null;
    }
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/SampleNotice.razor`.** The label on every sample.

```razor
<p class="sample-notice">
    <span class="material-symbols-outlined" aria-hidden="true">science</span>
    <span>@ChildContent</span>
</p>

@code {
    [Parameter, EditorRequired]
    public RenderFragment ChildContent { get; set; } = default!;
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/SampleNotice.razor.css`.** Its look.

```css
.sample-notice {
    display: flex;
    gap: 0.5rem;
    align-items: center;
    margin-bottom: 1.125rem;
    padding: 0.5625rem 0.75rem;
    border: 1px dashed #b98c2d;
    border-radius: var(--neba-radius);
    background: #fdf6e3;
    font-size: 0.875rem;
    color: #4d3800;
}

.sample-notice .material-symbols-outlined {
    font-size: 1.25rem;
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/OverviewSample.razor`.** Overview 2 from the mockups.

```razor
<h2>Running order</h2>
<ol class="lanes">
    @foreach (var squad in SampleSquads.All)
    {
        <li class="@(squad.Number == 1 ? "now" : null)">
            <a href="@SampleAreas.LaneAssignments.Href(TournamentId, squad.Id)">@squad.Name</a>
            @squad.When
            <p>@(squad.Number == 1 ? "Next. " : null)@SampleSquads.BowlersIn(squad) of 60 bowlers.</p>
        </li>
    }
    <li>
        <strong>Finals</strong>
        Sunday, 1:30 PM
        <p>Waits for the cut.</p>
    </li>
</ol>

<div class="halves">
    <section>
        <h2>Still missing</h2>
        <ul>
            <li>
                <span class="material-symbols-outlined todo" aria-hidden="true">error</span>
                <div><strong>Lane pattern</strong><small>None chosen yet</small></div>
                <a class="neba-btn neba-btn-secondary" href="@SampleAreas.LanePattern.Href(TournamentId)">Choose pattern</a>
            </li>
            <li>
                <span class="material-symbols-outlined todo" aria-hidden="true">error</span>
                <div><strong>Cut ratio for finals</strong><small>Not set</small></div>
            </li>
        </ul>
    </section>
    <section>
        <h2>Set up</h2>
        <ul>
            <li>
                <span class="material-symbols-outlined done" aria-hidden="true">check_circle</span>
                <div><strong>Three squads scheduled</strong><small>Two on Saturday, one on Sunday</small></div>
            </li>
            <li>
                <span class="material-symbols-outlined done" aria-hidden="true">check_circle</span>
                <div><strong>Entry fee</strong><small>$90</small></div>
            </li>
        </ul>
    </section>
</div>

@code {
    [Parameter, EditorRequired]
    public string TournamentId { get; set; } = string.Empty;
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/OverviewSample.razor.css`.** Its look.

```css
h2 {
    margin: 0 0 0.5rem;
    font: 700 1.0625rem/1.2 var(--neba-font-display);
}

/* Each squad is a strip of lane, with the arrows at its end. */
.lanes {
    display: grid;
    grid-template-columns: repeat(4, minmax(0, 1fr));
    gap: 0.375rem;
    margin: 0 0 1.875rem;
    padding: 0;
    list-style: none;
}

.lanes li {
    position: relative;
    padding: 1rem 1rem 2.5rem;
    background: #f3dfb5;
    color: #2b1d00;
}

.lanes li::after {
    content: "";
    position: absolute;
    inset: auto 0 0.75rem;
    height: 12px;
    background: conic-gradient(from 150deg at 50% 0, #8a6212 60deg, transparent 0) center / 22px 12px repeat-x;
}

.lanes a,
.lanes strong {
    display: block;
    width: fit-content;
    font: 800 1.1875rem/1.2 var(--neba-font-display);
    color: inherit;
}

.lanes a {
    text-decoration: underline;
}

.lanes a:focus-visible {
    outline: 2px solid currentcolor;
    outline-offset: 2px;
}

.lanes p {
    margin: 0.5rem 0 0;
    font-size: 0.875rem;
}

.lanes .now {
    background: var(--neba-blue-brand);
    color: #fff;
}

.lanes .now::after {
    background-image: conic-gradient(from 150deg at 50% 0, var(--neba-gold) 60deg, transparent 0);
}

.halves {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 2.25rem;
}

.halves ul {
    margin: 0;
    padding: 0;
    list-style: none;
}

.halves li {
    display: flex;
    gap: 0.75rem;
    align-items: center;
    padding: 0.75rem 0;
    border-top: 1px solid var(--neba-border);
}

.halves li > div {
    flex: 1;
    min-width: 0;
}

.halves strong,
.halves small {
    display: block;
}

.halves small {
    font-size: 0.84375rem;
    color: var(--neba-text-muted);
}

.todo {
    color: #9a4407;
}

.done {
    color: #15803d;
}

@media (max-width: 900px) {
    .lanes,
    .halves {
        grid-template-columns: minmax(0, 1fr);
    }

    .halves {
        gap: 1.5rem;
    }

    .lanes li {
        padding: 0.75rem 0.875rem;
    }

    .lanes li::after {
        display: none;
    }
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/LaneAssignmentsSample.razor`.** With no squad, or one it does not know, it goes to the first squad. Choosing the current or next squad is #367's work, because it needs real times.

```razor
@page "/tournaments/{Id}/portal/lanes"
@page "/tournaments/{Id}/portal/squads/{SquadId}/lanes"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management
@attribute [Authorize(Policy = SampleAreas.Policy)]
@rendermode InteractiveServer

@inject NavigationManager Navigation

<PageTitle>Lane Assignments - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Lane Assignments" />

@if (_squad is { } squad)
{
    <SquadPicker Squads="@SampleSquads.All" CurrentId="@squad.Id" HrefFor="@HrefFor" />

    <SampleNotice>Sample page. The squads and bowlers are made up.</SampleNotice>

    <div class="tools">
        <dl>
            <div><dt>Bowlers</dt><dd>@SampleSquads.BowlersIn(squad)</dd></div>
            <div><dt>Lanes</dt><dd>1 to @(_pairs.Count * 2)</dd></div>
        </dl>
        <label class="find">
            Find a bowler
            <input class="neba-input" type="search" autocomplete="off" @bind="_search" @bind:event="oninput" />
        </label>
    </div>

    <p class="source">Read only. Lanes are assigned in the management software and show here.</p>

    <ul class="board" aria-label="Lane pairs">
        @for (var pair = 0; pair < _pairs.Count; pair++)
        {
            <li class="pair">
                @Lane((pair * 2) + 1, _pairs[pair], 'A', 'B')
                @Lane((pair * 2) + 2, _pairs[pair], 'C', 'D')
            </li>
        }
    </ul>
}

@code {
    private PortalSquad? _squad;
    private IReadOnlyList<IReadOnlyDictionary<char, string?>> _pairs = [];
    private string _search = string.Empty;

    [Parameter]
    public string Id { get; set; } = string.Empty;

    [Parameter]
    public string? SquadId { get; set; }

    private string HrefFor(string squadId) => SampleAreas.LaneAssignments.Href(Id, squadId);

    protected override void OnParametersSet()
    {
        _squad = SampleSquads.All.FirstOrDefault(squad => squad.Id == SquadId);

        if (_squad is null)
        {
            // The squad belongs in the address, so that a refresh or a shared link keeps it.
            Navigation.NavigateTo(HrefFor(SampleSquads.All[0].Id), replace: true);
            return;
        }

        _pairs = SampleSquads.PairsIn(_squad);
    }

    private bool IsFound(string bowler)
        => !string.IsNullOrWhiteSpace(_search) && bowler.Contains(_search.Trim(), StringComparison.OrdinalIgnoreCase);

    private RenderFragment Lane(int number, IReadOnlyDictionary<char, string?> pair, params char[] spots) => @<section>
        <h2>Lane @number</h2>
        <ul>
            @foreach (var spot in spots)
            {
                <li>
                    <span class="spot">@spot</span>
                    @if (pair[spot] is not { } bowler)
                    {
                        <span class="open">Open</span>
                    }
                    else if (IsFound(bowler))
                    {
                        <mark>@bowler</mark>
                    }
                    else
                    {
                        <span>@bowler</span>
                    }
                </li>
            }
        </ul>
    </section>;
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/LaneAssignmentsSample.razor.css`.** Its look.

```css
.tools {
    display: flex;
    flex-wrap: wrap;
    gap: 0.75rem 2rem;
    align-items: end;
    margin-bottom: 1rem;
}

.tools dl {
    display: flex;
    gap: 1.75rem;
    margin: 0;
}

.tools dt {
    font-size: 0.84375rem;
    color: var(--neba-text-muted);
}

.tools dd {
    margin: 0;
    font-size: 1.1875rem;
    font-weight: 700;
}

.find {
    flex: 1;
    min-width: 200px;
    max-width: 320px;
    margin-left: auto;
    font-size: 0.84375rem;
    color: var(--neba-text-muted);
}

.source {
    margin: 0 0 1rem;
    font-size: 0.875rem;
    color: var(--neba-text-muted);
}

.board {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(310px, 1fr));
    gap: 0.875rem;
    margin: 0;
    padding: 0;
    list-style: none;
}

.pair {
    display: grid;
    grid-template-columns: 1fr 1fr;
    border: 1px solid var(--neba-border);
    border-top: 4px solid #b98c2d;
    background: var(--neba-surface);
}

.pair section + section {
    border-left: 1px solid var(--neba-border);
}

.pair h2 {
    margin: 0;
    padding: 0.4375rem 0.625rem;
    background: #fbf3df;
    font: 700 0.875rem/1.2 var(--neba-font-display);
    color: #2b1d00;
}

.pair ul {
    margin: 0;
    padding: 0.25rem 0;
    list-style: none;
}

.pair ul li {
    display: flex;
    gap: 0.5rem;
    align-items: center;
    min-height: 36px;
    padding: 0.25rem 0.625rem;
    font-size: 0.875rem;
    line-height: 1.25;
}

.spot {
    width: 14px;
    font-weight: 700;
    color: var(--neba-text-muted);
}

.open {
    color: var(--neba-text-muted);
}

.pair mark {
    padding: 0.125rem 0.25rem;
    background: var(--neba-gold);
    font-weight: 600;
    color: #2b1d00;
}

@media (max-width: 900px) {
    .find {
        flex-basis: 100%;
        order: -1;
        max-width: none;
    }

    .board {
        grid-template-columns: minmax(0, 1fr);
    }
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/LanePatternSample.razor`.** Every control is disabled.

```razor
@page "/tournaments/{Id}/portal/lane-pattern"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management
@attribute [Authorize(Policy = SampleAreas.Policy)]
@rendermode InteractiveServer

<PageTitle>Lane Pattern - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Lane Pattern" />

<SampleNotice>Sample page. It shows the layout only, and nothing here can be saved.</SampleNotice>

<div class="grid gap-4 max-w-md">
    <label>
        Pattern
        <select class="neba-input" disabled>
            <option>Choose a pattern</option>
        </select>
    </label>
    <label>
        Show to bowlers from
        <input class="neba-input" value="January 15, 2027, 6:00 PM" disabled />
    </label>
    <div>
        <button type="button" class="neba-btn neba-btn-primary" disabled>Save pattern</button>
    </div>
</div>

@code {
    [Parameter]
    public string Id { get; set; } = string.Empty;
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/FinalsSample.razor`.** One line of text.

```razor
@page "/tournaments/{Id}/portal/finals"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management
@attribute [Authorize(Policy = SampleAreas.Policy)]
@rendermode InteractiveServer

<PageTitle>Finals - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Finals" />

<SampleNotice>Sample page. It shows the layout only, and nothing here can be saved.</SampleNotice>

<p>The bowlers who make the cut, and their matches, would show here.</p>

@code {
    [Parameter]
    public string Id { get; set; } = string.Empty;
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/FinesSample.razor`.** One line of text.

```razor
@page "/tournaments/{Id}/portal/fines"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management
@attribute [Authorize(Policy = SampleAreas.Policy)]
@rendermode InteractiveServer

<PageTitle>Fines - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Fines" />

<SampleNotice>Sample page. It shows the layout only, and nothing here can be saved.</SampleNotice>

<p>The fines given at this tournament, and who still owes one, would show here.</p>

@code {
    [Parameter]
    public string Id { get; set; } = string.Empty;
}
```

**New `src/Neba.Website.Server/Tournaments/Portal/Samples/ReportsSample.razor`.** One line of text.

```razor
@page "/tournaments/{Id}/portal/reports"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management
@attribute [Authorize(Policy = SampleAreas.Policy)]
@rendermode InteractiveServer

<PageTitle>Reports - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Reports" />

<SampleNotice>Sample page. It shows the layout only, and nothing here can be saved.</SampleNotice>

<p>The reports to print or download when the tournament ends would show here.</p>

@code {
    [Parameter]
    public string Id { get; set; } = string.Empty;
}
```

#### Wiring

**Edit `src/Neba.Website.Server/Program.cs`.** The order matters: see the comments in `TournamentPortalConfiguration`.

```diff
@@ -16,4 +16,5 @@ using Neba.Website.Server.Stats;
 using Neba.Website.Server.Time;
 using Neba.Website.Server.Tournaments;
+using Neba.Website.Server.Tournaments.Portal;
 using Neba.Website.Server.Tournaments.TeamEligibility;
 
@@ -33,4 +34,5 @@ builder.Services.AddScoped<IStatsApiService, StatsApiService>();
 builder.Services.AddAccountServices(builder.Configuration, builder.Environment);
 builder.Services.AddManagementPortal();
+builder.Services.AddTournamentPortal();
 
 // Add services to the container.
@@ -64,4 +66,5 @@ if (!app.Environment.IsDevelopment())
 
 app.UseManagementPortalStatusPages();
+app.UseTournamentPortalStatusPages();
 
 // After the status pages, so a page shown in place of another is routed again.
@@ -91,4 +94,5 @@ var pages = app.MapRazorComponents<App>()
 
 app.MapManagementPortal(pages);
+app.MapTournamentPortal(pages);
 
 app.MapDefaultEndpoints();
```

**Edit `src/Neba.Website.Server/App.razor`.** The `noindex` tag covers both portals.

```diff
@@ -1,3 +1,4 @@
 @using Neba.Website.Server.Management
+@using Neba.Website.Server.Tournaments.Portal
 
 <!DOCTYPE html>
@@ -9,5 +10,5 @@
     <base href="/" />
 
-    @if (HttpContext is not null && ManagementPortal.Contains(HttpContext.Request.Path))
+    @if (HttpContext is not null && (ManagementPortal.Contains(HttpContext.Request.Path) || TournamentPortal.Contains(HttpContext.Request.Path)))
     {
         <meta name="robots" content="noindex, nofollow" />
```

**Edit `src/Neba.Website.Server/wwwroot/robots.txt`.** Search engines stay out.

```diff
@@ -2,3 +2,4 @@ User-agent: *
 Allow: /
 Disallow: /management
+Disallow: /tournaments/*/portal
 Sitemap: https://www.bowlneba.com/sitemap.xml
```

**Edit `src/Neba.Website.Server/Tournaments/Detail/TournamentDetail.razor`.** The way in, for every tournament status.

```diff
@@ -10,4 +10,5 @@
 @using Neba.Website.Server.Services
 @using Neba.Website.Server.Time
+@using Neba.Website.Server.Tournaments.Portal
 @using System.Globalization
 @rendermode @(new InteractiveServerRenderMode(prerender: false))
@@ -103,4 +104,13 @@ else
 
                     <div class="td-hero__admin-actions">
+                        <AuthorizeView Policy="@TournamentPortal.AccessPolicy">
+                            <Authorized>
+                                <a href="@TournamentPortal.HomeHref(_model.Id)" class="neba-btn neba-btn-secondary td-hero__portal-btn" data-enhance-nav="false">
+                                    <span class="material-symbols-outlined">meeting_room</span>
+                                    Open in Tournament Portal
+                                </a>
+                            </Authorized>
+                        </AuthorizeView>
+
                         <AuthorizeView Policy="@Permissions.EditTournament.PolicyName">
                             <Authorized>
```

**Edit `src/Neba.Website.Server/Tournaments/Detail/TournamentDetail.razor.css`.** The button looks like its neighbors.

```diff
@@ -100,4 +100,5 @@
 }
 
+.td-hero__portal-btn,
 .td-hero__edit-btn,
 .td-hero__delete-btn,
```

#### Test factories

**New `tests/Neba.TestFactory/Tournaments/TournamentAreaFactory.cs`.** Internal, as the area is.

```csharp
using Bogus;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.TestFactory.Tournaments;

internal static class TournamentAreaFactory
{
    public const string ValidName = "Lane Pattern";
    public const string ValidGroup = TournamentAreaGroups.Setup;
    public const string ValidPath = "lane-pattern";
    public const string ValidIcon = "water_drop";
    public static readonly Permissions ValidPermission = Permissions.ManageTournamentStatus;

    public static TournamentArea Create(
        string? name = null,
        string? group = null,
        string? path = null,
        bool? isPerSquad = null,
        string? icon = null,
        Permissions? permission = null)
        => new()
        {
            Name = name ?? ValidName,
            Group = group ?? ValidGroup,
            Path = path ?? ValidPath,
            IsPerSquad = isPerSquad ?? false,
            Icon = icon ?? ValidIcon,
            Permission = permission ?? ValidPermission,
        };

    public static IReadOnlyCollection<TournamentArea> Bogus(int count, int? seed = null)
    {
        // Counted per call, not with Faker.UniqueIndex, which is shared by the process and would change a seed's output.
        var index = 0;
        var faker = new Faker<TournamentArea>()
            .CustomInstantiator(f => Create(
                name: f.Commerce.Department(1),
                path: $"{f.Lorem.Slug()}-{index++}",
                isPerSquad: f.Random.Bool(),
                permission: f.PickRandom<Permissions>(Permissions.List)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
```

**New `tests/Neba.TestFactory/Tournaments/PortalTournamentFactory.cs`.** A two-day singles tournament by default.

```csharp
using Bogus;

using Neba.Website.Server.Tournaments.Portal;

namespace Neba.TestFactory.Tournaments;

public static class PortalTournamentFactory
{
    public const string ValidId = "01JSTX1234567890ABCDEFGHIJ";
    public const string ValidName = "Winter Singles";
    public const string ValidTournamentType = "Singles";
    public const string ValidStatus = "Scheduled";
    public const string ValidLogoSrc = "/images/neba-singles.jpg";
    public static readonly DateOnly ValidStartDate = new(2027, 1, 16);
    public static readonly DateOnly ValidEndDate = new(2027, 1, 17);

    public static PortalTournament Create(
        string? id = null,
        string? name = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        string? tournamentType = null,
        string? status = null,
        string? logoSrc = null,
        string? bowlingCenterName = null,
        string? bowlingCenterCity = null,
        string? bowlingCenterState = null)
        => new()
        {
            Id = id ?? ValidId,
            Name = name ?? ValidName,
            StartDate = startDate ?? ValidStartDate,
            EndDate = endDate ?? ValidEndDate,
            TournamentType = tournamentType ?? ValidTournamentType,
            Status = status ?? ValidStatus,
            LogoSrc = logoSrc ?? ValidLogoSrc,
            BowlingCenterName = bowlingCenterName,
            BowlingCenterCity = bowlingCenterCity,
            BowlingCenterState = bowlingCenterState,
        };

    public static IReadOnlyCollection<PortalTournament> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<PortalTournament>()
            .CustomInstantiator(f =>
            {
                var start = f.Date.SoonDateOnly(365, ValidStartDate);

                return Create(
                    id: f.Random.String2(26, "0123456789ABCDEFGHJKMNPQRSTVWXYZ"),
                    name: f.Company.CompanyName(),
                    startDate: start,
                    endDate: start.AddDays(f.Random.Int(0, 2)),
                    bowlingCenterName: f.Company.CompanyName(),
                    bowlingCenterCity: f.Address.City(),
                    bowlingCenterState: f.Address.StateAbbr());
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
```

**New `tests/Neba.TestFactory/Tournaments/PortalSquadFactory.cs`.** `Bogus` returns squads in running order.

```csharp
using Bogus;

using Neba.Website.Server.Tournaments.Portal;

namespace Neba.TestFactory.Tournaments;

public static class PortalSquadFactory
{
    public const string ValidId = "01JSQD1234567890ABCDEFGHIJ";
    public const int ValidNumber = 1;
    public static readonly DateTime ValidStartsAt = new(2027, 1, 16, 10, 0, 0, DateTimeKind.Unspecified);

    public static PortalSquad Create(string? id = null, int? number = null, DateTime? startsAt = null)
        => new()
        {
            Id = id ?? ValidId,
            Number = number ?? ValidNumber,
            StartsAt = startsAt ?? ValidStartsAt,
        };

    /// <summary>Squads in running order, four hours apart.</summary>
    public static IReadOnlyCollection<PortalSquad> Bogus(int count, int? seed = null)
    {
        var index = 0;
        var faker = new Faker<PortalSquad>()
            .CustomInstantiator(f =>
            {
                var position = index++;

                return Create(
                    id: f.Random.String2(26, "0123456789ABCDEFGHJKMNPQRSTVWXYZ"),
                    number: position + 1,
                    startsAt: ValidStartsAt.AddHours(position * 4));
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
```

#### bUnit, unit and pipeline tests

**New `tests/Neba.Website.Tests/Tournaments/Portal/TournamentPortalTests.cs`.** Which addresses are the portal's.

```csharp
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortal")]
public sealed class TournamentPortalTests
{
    [Theory(DisplayName = "Only a tournament's portal and the no-access page should be portal addresses")]
    [InlineData("/tournaments/abc/portal", true, TestDisplayName = "The overview")]
    [InlineData("/tournaments/abc/portal/", true, TestDisplayName = "A trailing slash")]
    [InlineData("/Tournaments/abc/Portal/Fines", true, TestDisplayName = "Another letter case")]
    [InlineData("/tournaments/{Id}/portal/squads/{SquadId}/lanes", true, TestDisplayName = "A page's route")]
    [InlineData("/tournament-portal/no-access", true, TestDisplayName = "The no-access page")]
    [InlineData("/tournaments/abc", false, TestDisplayName = "The public page")]
    [InlineData("/tournaments/abc/edit", false, TestDisplayName = "The edit page")]
    [InlineData("/tournaments/abc/portal-x", false, TestDisplayName = "An address that only starts like the portal")]
    [InlineData("/tournaments/portal", false, TestDisplayName = "A tournament called portal")]
    [InlineData("/tournaments//portal", false, TestDisplayName = "No tournament")]
    [InlineData("/series/abc/portal", false, TestDisplayName = "Another resource")]
    [InlineData("/", false, TestDisplayName = "The public home page")]
    public void Contains_ShouldMatchPortalAddressesOnly_WhenGivenPath(string path, bool expected)
    {
        // Arrange
        // Act
        var contains = TournamentPortal.Contains(path);

        // Assert
        contains.ShouldBe(expected);
    }

    [Theory(DisplayName = "A portal address should split into the tournament and the area path")]
    [InlineData("/tournaments/abc/portal", "", TestDisplayName = "The overview")]
    [InlineData("/tournaments/abc/portal/fines/", "fines", TestDisplayName = "An area with a trailing slash")]
    [InlineData("/tournaments/abc/portal/squads/7/lanes", "squads/7/lanes", TestDisplayName = "A squad's page")]
    public void TryRead_ShouldSplitAddress_WhenInPortal(string path, string expectedAreaPath)
    {
        // Arrange
        // Act
        var read = TournamentPortal.TryRead(path, out var tournamentId, out var areaPath);

        // Assert
        read.ShouldBeTrue();
        tournamentId.ShouldBe("abc");
        areaPath.ShouldBe(expectedAreaPath);
    }

    [Theory(DisplayName = "The squad should come from an area path that has one")]
    [InlineData("squads/7/lanes", "7", TestDisplayName = "A squad's page")]
    [InlineData("Squads/7/lanes/edit", "7", TestDisplayName = "A page below it, in another letter case")]
    [InlineData("squads/7", null, TestDisplayName = "A squad with no area")]
    [InlineData("squads//lanes", null, TestDisplayName = "An empty squad")]
    [InlineData("lanes", null, TestDisplayName = "An area with no squad")]
    [InlineData("", null, TestDisplayName = "The overview")]
    public void SquadIn_ShouldReadSquad_WhenPathHasOne(string areaPath, string? expected)
    {
        // Arrange
        // Act
        var squadId = TournamentPortal.SquadIn(areaPath);

        // Assert
        squadId.ShouldBe(expected);
    }
}
```

**New `tests/Neba.Website.Tests/Tournaments/Portal/TournamentAreaCatalogTests.cs`.** Who sees which area, and which area owns an address.

```csharp
using System.Security.Claims;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentAreaCatalog")]
public sealed class TournamentAreaCatalogTests
{
    private static readonly TournamentArea Pattern = TournamentAreaFactory.Create(
        name: "Pattern", path: "lane-pattern", permission: Permissions.EditTournament);

    private static readonly TournamentArea Lanes = TournamentAreaFactory.Create(
        name: "Lanes", path: "lanes", isPerSquad: true, permission: Permissions.ManageTournamentStatus);

    private static readonly TournamentArea Scores = TournamentAreaFactory.Create(
        name: "Scores", path: "scores", isPerSquad: true, permission: Permissions.CreateArticle);

    private static readonly TournamentAreaCatalog Catalog = new([Pattern, Lanes, Scores]);

    private static ClaimsPrincipal User(params Permissions[] permissions)
        => new(new ClaimsIdentity(permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)), "Test"));

    [Fact(DisplayName = "A person should see the areas their permissions open, in catalog order")]
    public void VisibleTo_ShouldReturnOpenAreas_WhenPersonHasSomePermissions()
    {
        // Arrange
        var user = User(Permissions.CreateArticle, Permissions.EditTournament);

        // Act
        var visible = Catalog.VisibleTo(user);

        // Assert
        visible.ShouldBe([Pattern, Scores]);
        Catalog.AnyVisibleTo(user).ShouldBeTrue();
    }

    [Fact(DisplayName = "A person whose permissions open no area should see none")]
    public void VisibleTo_ShouldReturnNothing_WhenPermissionsOpenNoArea()
    {
        // Arrange
        var user = User(Permissions.GetUsers);

        // Act
        var visible = Catalog.VisibleTo(user);

        // Assert
        visible.ShouldBeEmpty();
        Catalog.AnyVisibleTo(user).ShouldBeFalse();
    }

    [Theory(DisplayName = "An address should belong to the area that owns it")]
    [InlineData("lane-pattern", "Pattern", TestDisplayName = "An area's address")]
    [InlineData("Lane-Pattern/edit", "Pattern", TestDisplayName = "A page below it, in another letter case")]
    [InlineData("lanes", "Lanes", TestDisplayName = "A squad area with no squad yet")]
    [InlineData("squads/7/lanes", "Lanes", TestDisplayName = "One squad's lanes")]
    [InlineData("squads/{SquadId}/scores/edit", "Scores", TestDisplayName = "The same squad's scores, which another permission opens")]
    [InlineData("lane-pattern-export", null, TestDisplayName = "An address that only starts like an area")]
    [InlineData("squads/7", null, TestDisplayName = "A squad with no area")]
    [InlineData("squads/7/lane-pattern", null, TestDisplayName = "An area that is not about a squad")]
    [InlineData("squads/7/squads/7/lanes", null, TestDisplayName = "A squad inside a squad")]
    [InlineData("", null, TestDisplayName = "The overview")]
    public void FindOwner_ShouldReturnOwningArea_WhenGivenAreaPath(string areaPath, string? expected)
    {
        // Arrange
        // Act
        var owner = Catalog.FindOwner(areaPath);

        // Assert
        owner?.Name.ShouldBe(expected);
        (owner is null).ShouldBe(expected is null);
    }

    [Fact(DisplayName = "The longest match should win when one area's address is below another's")]
    public void FindOwner_ShouldReturnLongestMatch_WhenAreasNest()
    {
        // Arrange
        var fines = TournamentAreaFactory.Create(name: "Fines", path: "fines");
        var unpaid = TournamentAreaFactory.Create(name: "Unpaid", path: "fines/unpaid");
        var catalog = new TournamentAreaCatalog([fines, unpaid]);

        // Act
        var owner = catalog.FindOwner("fines/unpaid/7");

        // Assert
        owner.ShouldBe(unpaid);
    }

    [Fact(DisplayName = "Only an area about a squad should put the squad in its address")]
    public void Href_ShouldHoldSquad_WhenAreaIsPerSquad()
    {
        // Arrange
        // Act
        // Assert
        Lanes.Href("abc", "7").ShouldBe("/tournaments/abc/portal/squads/7/lanes");
        Lanes.Href("abc").ShouldBe("/tournaments/abc/portal/lanes");
        Pattern.Href("abc", "7").ShouldBe("/tournaments/abc/portal/lane-pattern");
    }

    [Fact(DisplayName = "The registered areas should each have their own address")]
    public void Create_ShouldRegisterAreasWithOwnAddresses_WhenCalled()
    {
        // Arrange
        var user = User([.. Permissions.List]);

        // Act
        var areas = TournamentAreaCatalog.Create().VisibleTo(user);

        // Assert
        areas.ShouldNotBeEmpty();
        areas.Select(area => area.Path).ShouldBeUnique();
    }
}
```

**New `tests/Neba.Website.Tests/Tournaments/Portal/TournamentPortalPolicyTests.cs`.** Who may enter.

```csharp
using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortalPolicy")]
public sealed class TournamentPortalPolicyTests
{
    private static async Task<bool> AuthorizeAsync(string policy, ClaimsPrincipal user, TournamentAreaCatalog? catalog = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTournamentPortal(catalog);
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, policy);

        return result.Succeeded;
    }

    private static ClaimsPrincipal User(IEnumerable<Permissions> permissions, bool signedIn = true)
        => new(new ClaimsIdentity(
            permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)),
            signedIn ? "Test" : null));

    [Fact(DisplayName = "A person with one area's permission should pass")]
    public async Task AccessPolicy_ShouldPass_WhenPersonHasOneArea()
    {
        // Arrange
        var user = User([Permissions.ManageTournamentStatus]);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeTrue();
    }

    [Fact(DisplayName = "A person with permissions that open no area should be refused")]
    public async Task AccessPolicy_ShouldRefuse_WhenPermissionsOpenNoArea()
    {
        // Arrange
        var user = User([Permissions.CreateArticle, Permissions.EditTournament]);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "A person who is not signed in should be refused whatever claims they carry")]
    public async Task AccessPolicy_ShouldRefuse_WhenNotSignedIn()
    {
        // Arrange
        var user = User(Permissions.List, signedIn: false);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "With no areas the policy should refuse everyone, even a holder of every permission")]
    public async Task AccessPolicy_ShouldRefuse_WhenThereAreNoAreas()
    {
        // Arrange
        var user = User(Permissions.List);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.AccessPolicy, user, new TournamentAreaCatalog([]));

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "The refuse-all policy should refuse a holder of every permission")]
    public async Task RefuseAllPolicy_ShouldRefuse_WhenPersonHasEveryPermission()
    {
        // Arrange
        var user = User(Permissions.List);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.RefuseAllPolicy, user);

        // Assert
        passed.ShouldBeFalse();
    }
}
```

**New `tests/Neba.Website.Tests/Tournaments/Portal/TournamentPortalLockTests.cs`.** Every page is locked to its area's policy.

```csharp
using System.Reflection;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortalLock")]
public sealed class TournamentPortalLockTests
{
    private static readonly TournamentAreaCatalog Catalog = new(
    [
        TournamentAreaFactory.Create(path: "lanes", isPerSquad: true, permission: Permissions.ManageTournamentStatus),
        TournamentAreaFactory.Create(path: "scores", isPerSquad: true, permission: Permissions.EditTournament),
    ]);

    private static readonly TournamentAreaCatalog RealCatalog = TournamentAreaCatalog.Create();

    private static IReadOnlyList<(Type Page, string Route)> PortalPages()
        => [.. typeof(TournamentPortalHome).Assembly.GetTypes()
            .SelectMany(page => page.GetCustomAttributes<RouteAttribute>().Select(route => (Page: page, Route: route.Template)))
            .Where(entry => TournamentPortal.Contains(entry.Route))];

    private static List<AuthorizeAttribute> Lock(string route)
    {
        var endpoint = new RouteEndpointBuilder(_ => Task.CompletedTask, RoutePatternFactory.Parse(route), order: 0);

        TournamentPortalConfiguration.Lock(endpoint, Catalog);

        return [.. endpoint.Metadata.OfType<AuthorizeAttribute>()];
    }

    [Theory(DisplayName = "A portal page should get the policy of the area that owns its address")]
    [InlineData("/tournaments/{Id}/portal/lanes", "Tournaments.ManageTournamentStatus", TestDisplayName = "The area's address")]
    [InlineData("tournaments/{Id}/Portal/Lanes", "Tournaments.ManageTournamentStatus", TestDisplayName = "No leading slash, another letter case")]
    [InlineData("/tournaments/{Id}/portal/squads/{SquadId}/lanes", "Tournaments.ManageTournamentStatus", TestDisplayName = "One squad's lanes")]
    [InlineData("/tournaments/{Id}/portal/squads/{SquadId}/scores", "Tournaments.EditTournament", TestDisplayName = "One squad's scores, with their own permission")]
    public void Lock_ShouldAddAreaPolicy_WhenAreaOwnsPage(string route, string permission)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(Permissions.FromValue(permission).PolicyName);
    }

    [Theory(DisplayName = "A portal page that no area owns should be refused to everyone")]
    [InlineData("/tournaments/{Id}/portal/other", TestDisplayName = "An unknown portal address")]
    [InlineData("/tournaments/{Id}/portal/lanes-export", TestDisplayName = "An address that only starts like an area")]
    [InlineData("/tournaments/{Id}/portal/squads/{SquadId}", TestDisplayName = "A squad with no area")]
    [InlineData("/tournament-portal/no-access/extra", TestDisplayName = "A page below no-access")]
    public void Lock_ShouldRefuseAll_WhenNoAreaOwnsPage(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(TournamentPortal.RefuseAllPolicy);
    }

    [Fact(DisplayName = "The overview should get the portal policy")]
    public void Lock_ShouldAddPortalPolicy_WhenPageIsOverview()
    {
        // Arrange
        // Act
        var attributes = Lock(TournamentPortal.HomeRoute);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(TournamentPortal.AccessPolicy);
    }

    [Fact(DisplayName = "The no-access page should ask for sign-in and nothing else")]
    public void Lock_ShouldAskForSignInOnly_WhenPageIsNoAccess()
    {
        // Arrange
        // Act
        var attributes = Lock(TournamentPortal.NoAccessRoute);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBeNull();
    }

    [Theory(DisplayName = "A page outside the portal should be left alone")]
    [InlineData("/tournaments/{Id}", TestDisplayName = "The public tournament page")]
    [InlineData("/tournaments/{Id}/edit", TestDisplayName = "The edit page")]
    [InlineData("/management", TestDisplayName = "The Management Portal")]
    public void Lock_ShouldLeavePageAlone_WhenOutsidePortal(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Every portal page should declare the policy the lock would give it")]
    public void PortalPages_ShouldDeclareTheirPolicy_WhenUnderPortal()
    {
        // Arrange
        var pages = PortalPages();

        // Act
        var wrong = pages.Where(entry =>
        {
            var attribute = entry.Page.GetCustomAttribute<AuthorizeAttribute>();

            if (attribute is null)
            {
                return true;
            }

            var expected = entry.Route switch
            {
                TournamentPortal.HomeRoute => TournamentPortal.AccessPolicy,
                TournamentPortal.NoAccessRoute => null,
                _ => TournamentPortal.TryRead(entry.Route, out _, out var areaPath)
                    && RealCatalog.FindOwner(areaPath) is { } owner ? owner.Permission.PolicyName : "a registered area",
            };

            return attribute.Policy != expected;
        }).Select(entry => $"{entry.Page.Name} ({entry.Route})");

        // Assert
        pages.Count.ShouldBeGreaterThanOrEqualTo(2);
        wrong.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Every portal page should use the portal's layout")]
    public void PortalPages_ShouldUsePortalLayout_WhenUnderPortal()
    {
        // Arrange
        var pages = PortalPages();

        // Act
        var wrong = pages
            .Where(entry => entry.Page.GetCustomAttribute<LayoutAttribute>()?.LayoutType != typeof(TournamentPortalLayout))
            .Select(entry => entry.Page.Name);

        // Assert
        wrong.ShouldBeEmpty();
    }
}
```

**New `tests/Neba.Website.Tests/Tournaments/Portal/TournamentPortalPipelineTests.cs`.** Both portals registered together, over real HTTP.

```csharp
using System.Net;
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account;
using Neba.Website.Server.Management;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

/// <summary>
/// Both portals' middleware in the order <c>Program.cs</c> uses, with stub pages in place of the real ones. The Playwright
/// suite covers <c>Program.cs</c> itself.
/// </summary>
[IntegrationTest]
[Component("Website.Tournaments.Portal.Pipeline")]
public sealed class TournamentPortalPipelineTests : IAsyncLifetime
{
    private const string AreaPermission = "Tournaments.ManageTournamentStatus";
    private const string OtherPermission = "News.CreateArticle";

    private readonly FakeLogCollector _logs = new();
    private readonly SocketsHttpHandler _handler = new() { AllowAutoRedirect = false };
    private readonly FakeLoggerProvider _loggerProvider;
#pragma warning disable CA2213 // Stopped, never disposed: see docs/learnings/testing.md.
    private WebApplication _app = null!;
#pragma warning restore CA2213
    private HttpClient _client = null!;

    public TournamentPortalPipelineTests() => _loggerProvider = new FakeLoggerProvider(_logs);

    public async ValueTask InitializeAsync()
    {
        // An empty builder reads no settings files: see ManagementPortalPipelineTests.
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders().AddProvider(_loggerProvider);
        builder.Services.AddRoutingCore();
        builder.Services.AddAccountServices(new ConfigurationBuilder().Build(), builder.Environment);
        builder.Services.AddManagementPortal();
        builder.Services.AddTournamentPortal();

        _app = builder.Build();
        _app.UseManagementPortalStatusPages();
        _app.UseTournamentPortalStatusPages();
        _app.UseRouting();
        _app.UseAuthentication();
        _app.UseAuthorization();

        _app.MapGet("/sign-in", async (HttpContext context, string permission) =>
            await context.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, "user-1"),
                        new Claim(ClaimTypes.Email, "staff@example.com"),
                        new Claim(Permissions.ClaimType, permission),
                    ],
                    CookieAuthenticationDefaults.AuthenticationScheme))));
        _app.MapGet("/not-found", () => "public not-found page");
        _app.MapGet("/tournaments/{id}", () => "public tournament page");
        _app.MapGet("/public-refused", () => "never shown").RequireAuthorization(TournamentPortal.RefuseAllPolicy);
        _app.MapGet(ManagementPortal.NoAccessRoute, () => "management no-access page").RequireAuthorization();
        _app.MapManagementPortalFallback();
        _app.MapGet(TournamentPortal.NoAccessRoute, () => "tournament no-access page").RequireAuthorization();
        _app.MapGet(TournamentPortal.HomeRoute, () => "overview").RequireAuthorization(TournamentPortal.AccessPolicy);
        _app.MapTournamentPortalFallback();

        await _app.StartAsync(TestContext.Current.CancellationToken);

        _client = new HttpClient(_handler) { BaseAddress = new Uri(_app.Urls.Single()) };
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        _handler.Dispose();
        await _app.StopAsync(CancellationToken.None);
        _loggerProvider.Dispose();
    }

    private Task<HttpResponseMessage> GetAsync(string path)
        => _client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

    private async Task SignInAsync(string permission)
    {
        using var response = await GetAsync($"/sign-in?permission={permission}");
        response.EnsureSuccessStatusCode();
    }

    private static Task<string> BodyAsync(HttpResponseMessage response)
        => response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    [Fact(DisplayName = "A signed-out person should go to login, with the address to return to")]
    public async Task Get_ShouldGoToLogin_WhenSignedOut()
    {
        // Arrange
        // Act
        using var response = await GetAsync("/tournaments/abc/portal/fines");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        response.Headers.Location!.PathAndQuery.ShouldBe("/account/login?ReturnUrl=%2Ftournaments%2Fabc%2Fportal%2Ffines");
    }

    [Theory(DisplayName = "Each portal should show its own no-access page for a refused address")]
    [InlineData("/tournaments/abc/portal", OtherPermission, "tournament no-access page", TestDisplayName = "The overview, with no area")]
    [InlineData("/Tournaments/abc/Portal", OtherPermission, "tournament no-access page", TestDisplayName = "Another letter case")]
    [InlineData("/tournaments/abc/portal/nothing", AreaPermission, "tournament no-access page", TestDisplayName = "An unknown address, with an area")]
    [InlineData("/tournaments/abc/portal/nothing/deeper.css", AreaPermission, "tournament no-access page", TestDisplayName = "An unknown file address")]
    [InlineData("/management/nothing", AreaPermission, "management no-access page", TestDisplayName = "A Management address")]
    public async Task Get_ShouldShowOwnNoAccessPage_WhenRefused(string path, string permission, string body)
    {
        // Arrange
        await SignInAsync(permission);

        // Act
        using var response = await GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await BodyAsync(response)).ShouldBe(body);
    }

    [Fact(DisplayName = "The overview should open for a person with one area")]
    public async Task Get_ShouldOpenOverview_WhenPersonHasOneArea()
    {
        // Arrange
        await SignInAsync(AreaPermission);

        // Act
        using var response = await GetAsync("/tournaments/abc/portal");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await BodyAsync(response)).ShouldBe("overview");
    }

    [Theory(DisplayName = "Every portal response should stay out of caches and search engines, redirects and refusals included")]
    [InlineData("/tournaments/abc/portal", null, TestDisplayName = "A login redirect")]
    [InlineData("/tournaments/abc/portal", AreaPermission, TestDisplayName = "An opened page")]
    [InlineData("/tournaments/abc/portal", OtherPermission, TestDisplayName = "A refused page")]
    public async Task Get_ShouldSetPortalHeaders_WhenAddressIsInPortal(string path, string? permission)
    {
        // Arrange
        if (permission is not null)
        {
            await SignInAsync(permission);
        }

        // Act
        using var response = await GetAsync(path);

        // Assert
        response.Headers.CacheControl!.ToString().ShouldBe("no-store");
        response.Headers.GetValues("X-Robots-Tag").ShouldBe(["noindex, nofollow"]);
    }

    [Theory(DisplayName = "Public addresses should keep their own pages and headers")]
    [InlineData("/tournaments/abc", HttpStatusCode.OK, "public tournament page", TestDisplayName = "The tournament's public page")]
    [InlineData("/tournaments/abc/portal-x", HttpStatusCode.NotFound, "public not-found page", TestDisplayName = "An address that starts like the portal")]
    public async Task Get_ShouldLeaveAddressAlone_WhenOutsidePortal(string path, HttpStatusCode status, string body)
    {
        // Arrange
        // Act
        using var response = await GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(status);
        (await BodyAsync(response)).ShouldBe(body);
        response.Headers.Contains("X-Robots-Tag").ShouldBeFalse();
    }

    [Fact(DisplayName = "A refusal outside both portals should still go to the site's access-denied address")]
    public async Task Get_ShouldRedirectToAccessDenied_WhenRefusedOutsidePortals()
    {
        // Arrange
        await SignInAsync(OtherPermission);

        // Act
        using var response = await GetAsync("/public-refused");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        response.Headers.Location!.AbsolutePath.ShouldBe("/account/access-denied");
    }

    [Fact(DisplayName = "A refusal should log the user ID and the path, and neither the email nor the query string")]
    public async Task Get_ShouldLogRefusal_WhenPersonIsRefused()
    {
        // Arrange
        await SignInAsync(OtherPermission);
        _logs.Clear();

        // Act
        using var response = await GetAsync("/tournaments/abc/portal/fines?name=Pell");

        // Assert
        var record = _logs.GetSnapshot()
            .Where(entry => entry.Category == typeof(TournamentAreaCatalog).FullName)
            .ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe("The Tournament Portal refused user user-1 at /tournaments/abc/portal/fines");
        record.StructuredState!.ShouldNotContain(pair => pair.Value != null
            && (pair.Value.Contains("staff@", StringComparison.Ordinal) || pair.Value.Contains("Pell", StringComparison.Ordinal)));
    }
}
```

**New `tests/Neba.Website.Tests/Tournaments/Portal/PortalTournamentTests.cs`.** The dates.

```csharp
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.PortalTournament")]
public sealed class PortalTournamentTests
{
    [Theory(DisplayName = "The dates should leave out what both days share")]
    [InlineData("2027-01-16", "2027-01-16", "January 16, 2027", TestDisplayName = "One day")]
    [InlineData("2027-01-16", "2027-01-17", "January 16 to 17, 2027", TestDisplayName = "The same month")]
    [InlineData("2027-01-31", "2027-02-01", "January 31 to February 1, 2027", TestDisplayName = "Two months")]
    [InlineData("2026-12-31", "2027-01-01", "December 31, 2026 to January 1, 2027", TestDisplayName = "Two years")]
    public void FormatDates_ShouldLeaveOutSharedParts_WhenFormatted(string start, string end, string expected)
    {
        // Arrange
        var tournament = PortalTournamentFactory.Create(
            startDate: DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
            endDate: DateOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture));

        // Act
        var dates = tournament.FormatDates();

        // Assert
        dates.ShouldBe(expected);
    }
}
```

**New `tests/Neba.Website.Tests/Tournaments/Portal/PortalTournamentLoaderTests.cs`.** Found, missing, a bad ID, a failure, and one call for two reads.

```csharp
using System.Net;

using Bunit;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;

using Refit;
using Refit.Testing;

using TestContext = Xunit.TestContext;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.PortalTournamentLoader")]
public sealed class PortalTournamentLoaderTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly PortalTournamentLoader _loader;

    public PortalTournamentLoaderTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(provider => provider.GetTimestamp()).Returns(0L);
        stopwatch.Setup(provider => provider.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _loader = new PortalTournamentLoader(
            new ApiExecutor(stopwatch.Object, _ctx.Services.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance),
            _api.Object);
    }

    public void Dispose() => _ctx.Dispose();

    private void Answer(HttpStatusCode status, TournamentDetailResponse? tournament = null, ApiException? error = null)
        => _api
            .Setup(api => api.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<TournamentDetailResponse>
            {
                IsSuccessStatusCode = status == HttpStatusCode.OK,
                StatusCode = status,
                Content = tournament,
                Error = error,
            });

    [Fact(DisplayName = "Should give the tournament's facts, with its own logo")]
    public async Task GetAsync_ShouldReturnTournament_WhenFound()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create(
            name: "Winter Singles",
            startDate: new DateOnly(2027, 1, 16),
            endDate: new DateOnly(2027, 1, 17),
            logoUrl: new Uri("https://example.com/logo.png"),
            bowlingCenter: TournamentDetailBowlingCenterResponseFactory.Create()));

        // Act
        var result = await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        result.Value.ShouldBe(PortalTournamentFactory.Create(
            id: Id,
            name: "Winter Singles",
            logoSrc: "https://example.com/logo.png",
            bowlingCenterName: TournamentDetailBowlingCenterResponseFactory.ValidName,
            bowlingCenterCity: TournamentDetailBowlingCenterResponseFactory.ValidCity,
            bowlingCenterState: TournamentDetailBowlingCenterResponseFactory.ValidState));
    }

    [Fact(DisplayName = "Should use the image for its type when the tournament has no logo")]
    public async Task GetAsync_ShouldUseTypeImage_WhenThereIsNoLogo()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create(tournamentType: TournamentType.Doubles));

        // Act
        var result = await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        result.Value.LogoSrc.ShouldBe("/images/neba-doubles.jpg");
    }

    [Fact(DisplayName = "Two reads of one tournament should make one call, and another tournament a second")]
    public async Task GetAsync_ShouldCallOnce_WhenReadTwice()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create());

        // Act
        await _loader.GetAsync(Id, TestContext.Current.CancellationToken);
        await _loader.GetAsync(Id, TestContext.Current.CancellationToken);
        await _loader.GetAsync("another", TestContext.Current.CancellationToken);

        // Assert
        _api.Verify(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(api => api.GetTournamentAsync("another", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "A fresh load should call again")]
    public async Task LoadAsync_ShouldCallAgain_WhenAlreadyLoaded()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create());
        await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Act
        await _loader.LoadAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        _api.Verify(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact(DisplayName = "Should say not found when there is no such tournament")]
    public async Task GetAsync_ShouldReturnNotFound_WhenApiAnswers404()
    {
        // Arrange
        Answer(HttpStatusCode.NotFound);

        // Act
        var result = await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "Should say not found when the ID is not one")]
    public async Task GetAsync_ShouldReturnNotFound_WhenApiRefusesId()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("https://api.example.com/tournaments/abc"));
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("""{"detail":"Tournament ID must be 26 characters."}""", System.Text.Encoding.UTF8, "application/problem+json"),
        };
        Answer(HttpStatusCode.BadRequest, error: await ApiException.Create(request, HttpMethod.Get, response, new RefitSettings()));

        // Act
        var result = await _loader.GetAsync("abc", TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "Should fail, and not say not found, when the API is down")]
    public async Task GetAsync_ShouldReturnFailure_WhenApiFails()
    {
        // Arrange
        Answer(HttpStatusCode.InternalServerError);

        // Act
        var result = await _loader.GetAsync(Id, TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.Failure);
    }
}
```

**New `tests/Neba.Website.Tests/Tournaments/Portal/SquadPickerTests.cs`.** Several squads, one and none.

```csharp
using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.SquadPicker")]
public sealed class SquadPickerTests : IDisposable
{
    private static readonly PortalSquad First = PortalSquadFactory.Create(id: "a", number: 1);
    private static readonly PortalSquad Second = PortalSquadFactory.Create(
        id: "b", number: 2, startsAt: new DateTime(2027, 1, 16, 14, 30, 0, DateTimeKind.Unspecified));

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<SquadPicker> Render(IReadOnlyList<PortalSquad> squads, string? currentId = null)
        => _ctx.Render<SquadPicker>(parameters => parameters
            .Add(picker => picker.Squads, squads)
            .Add(picker => picker.CurrentId, currentId)
            .Add(picker => picker.HrefFor, squadId => $"/squads/{squadId}/lanes"));

    [Fact(DisplayName = "Should link to every squad and mark the current one")]
    public void Render_ShouldLinkToSquads_WhenThereAreSeveral()
    {
        // Arrange
        // Act
        var cut = Render([First, Second], "b");

        // Assert
        var links = cut.FindAll(".squad-row a");
        links.Select(link => link.GetAttribute("href")).ShouldBe(["/squads/a/lanes", "/squads/b/lanes"]);
        links.Select(link => link.GetAttribute("aria-current")).ShouldBe([null, "page"]);
        links[1].QuerySelector(".squad-name")!.TextContent.ShouldBe("Squad 2");
        links[1].QuerySelector(".squad-when")!.TextContent.ShouldBe("Saturday, 2:30 PM");
    }

    [Fact(DisplayName = "The dropdown should offer the same squads and open the chosen one")]
    public void Choose_ShouldOpenSquad_WhenPickedInDropdown()
    {
        // Arrange
        var cut = Render([First, Second], "a");

        // Act
        cut.Find("select").Change("b");

        // Assert
        cut.FindAll("option").Select(option => option.TextContent)
            .ShouldBe(["Squad 1, Saturday, 10:00 AM", "Squad 2, Saturday, 2:30 PM"]);
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/squads/b/lanes");
    }

    [Fact(DisplayName = "One squad should show its day and time, with nothing to choose and no number")]
    public void Render_ShouldShowPlainText_WhenThereIsOneSquad()
    {
        // Arrange
        // Act
        var cut = Render([First], "a");

        // Assert
        cut.MarkupMatches("""<p class="squad-only">Saturday, 10:00 AM</p>""");
    }

    [Fact(DisplayName = "No squads should show nothing")]
    public void Render_ShouldShowNothing_WhenThereAreNoSquads()
    {
        // Arrange
        // Act
        var cut = Render([]);

        // Assert
        cut.Markup.Trim().ShouldBeEmpty();
    }
}
```

**New `tests/Neba.Website.Tests/Tournaments/Portal/TournamentPortalNoAccessTests.cs`.** Which ways back it offers.

```csharp
using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortalNoAccess")]
public sealed class TournamentPortalNoAccessTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;

    public TournamentPortalNoAccessTests()
    {
        _auth = _ctx.AddAuthorization();
        _auth.SetAuthorized("staff@example.com");
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TournamentPortalNoAccess> Render(int originalStatusCode)
    {
        var context = new DefaultHttpContext();
        context.Features.Set<IStatusCodeReExecuteFeature>(new StubReExecuteFeature(originalStatusCode));

        return _ctx.Render<TournamentPortalNoAccess>(parameters => parameters.AddCascadingValue<HttpContext>(context));
    }

    private static IEnumerable<string?> Buttons(IRenderedComponent<TournamentPortalNoAccess> cut)
        => cut.FindAll("a.neba-btn").Select(link => link.GetAttribute("href"));

    [Fact(DisplayName = "A person with another area should be offered the overview and the tournament's page")]
    public void Render_ShouldOfferOverview_WhenPersonMayOpenPortal()
    {
        // Arrange
        _auth.SetPolicies(TournamentPortal.AccessPolicy);

        // Act
        var cut = Render(StatusCodes.Status403Forbidden);

        // Assert
        cut.FindAll(".no-access").Count.ShouldBe(1);
        Buttons(cut).ShouldBe(["/tournaments/abc/portal", "/tournaments/abc"]);
    }

    [Fact(DisplayName = "A person with no area should be offered the tournament's page alone")]
    public void Render_ShouldOfferTournamentOnly_WhenPersonMayNotOpenPortal()
    {
        // Arrange
        // Act
        var cut = Render(StatusCodes.Status403Forbidden);

        // Assert
        Buttons(cut).ShouldBe(["/tournaments/abc"]);
    }

    [Fact(DisplayName = "With no tournament to go back to, it should offer the list")]
    public void Render_ShouldOfferTournaments_WhenThereIsNoTournament()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<TournamentPortalNoAccess>();

        // Assert
        cut.FindAll(".no-access").Count.ShouldBe(1);
        Buttons(cut).ShouldBe(["/tournaments"]);
    }

    [Fact(DisplayName = "Should not read as a refusal for any other error status")]
    public void Render_ShouldSaySomethingWentWrong_WhenStatusIsAnotherError()
    {
        // Arrange
        // Act
        var cut = Render(StatusCodes.Status500InternalServerError);

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Something went wrong");
        cut.FindAll(".no-access").ShouldBeEmpty();
    }

    private sealed class StubReExecuteFeature(int originalStatusCode) : IStatusCodeReExecuteFeature
    {
        public int OriginalStatusCode => originalStatusCode;

        public string OriginalPathBase { get; set; } = string.Empty;

        public string OriginalPath { get; set; } = "/tournaments/abc/portal/fines";

        public string? OriginalQueryString { get; set; }
    }
}
```

**New `tests/Neba.Website.Tests/Tournaments/Portal/TournamentPortalHomeTests.cs`.** Real facts show. The lane pattern and the reservations never do.

```csharp
using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;

using Refit.Testing;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortalHome")]
public sealed class TournamentPortalHomeTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);

    public TournamentPortalHomeTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(provider => provider.GetTimestamp()).Returns(0L);
        stopwatch.Setup(provider => provider.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddScoped<PortalTournamentLoader>();
        _ctx.Services.AddSingleton(sp =>
            new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TournamentPortalHome> Render(TournamentDetailResponse tournament)
    {
        _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<TournamentDetailResponse>
            {
                IsSuccessStatusCode = true,
                StatusCode = HttpStatusCode.OK,
                Content = tournament,
            });
        _ctx.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        return _ctx.Render<TournamentPortalHome>(parameters => parameters.Add(page => page.Id, Id));
    }

    [Fact(DisplayName = "Should show the tournament's real type, center and status")]
    public void Render_ShouldShowFacts_WhenTournamentHasCenter()
    {
        // Arrange
        // Act
        var cut = Render(TournamentDetailResponseFactory.Create(bowlingCenter: TournamentDetailBowlingCenterResponseFactory.Create()));

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Overview");
        cut.Find(".page-head p").TextContent.ShouldBe("Singles at Acme Lanes, Springfield, MA. Scheduled.");
    }

    [Fact(DisplayName = "Should leave the center out while the tournament has none")]
    public void Render_ShouldLeaveOutCenter_WhenThereIsNone()
    {
        // Arrange
        // Act
        var cut = Render(TournamentDetailResponseFactory.Create());

        // Assert
        cut.Find(".page-head p").TextContent.ShouldBe("Singles. Scheduled.");
    }

    [Fact(DisplayName = "Should never show the lane pattern, which bowlers may not see yet, or the placeholder reservations")]
    public void Render_ShouldHidePatternAndReservations_WhenApiReturnsThem()
    {
        // Arrange
        // Act
        var cut = Render(TournamentDetailResponseFactory.Create(
            reservations: 999, patternLengthCategory: "SecretLength", patternRatioCategory: "SecretRatio"));

        // Assert
        cut.Markup.ShouldNotContain("999");
        cut.Markup.ShouldNotContain("Secret");
    }
}
```

**New `tests/Neba.Website.Tests/Layout/TournamentPortalSidebarTests.cs`.** Groups, the current link, and keeping the squad.

```csharp
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Layout;

[UnitTest]
[Component("Website.Layout.TournamentPortalSidebar")]
public sealed class TournamentPortalSidebarTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;

    public TournamentPortalSidebarTests()
    {
        _auth = _ctx.AddAuthorization();
        _ctx.Services.AddSingleton(new TournamentAreaCatalog(
        [
            TournamentAreaFactory.Create(name: "Pattern", group: "Before", path: "pattern", permission: Permissions.EditTournament),
            TournamentAreaFactory.Create(name: "Lanes", group: "During", path: "lanes", isPerSquad: true, permission: Permissions.ManageTournamentStatus),
            TournamentAreaFactory.Create(name: "Scores", group: "During", path: "scores", isPerSquad: true, permission: Permissions.ManageTournamentStatus),
        ]));
    }

    public void Dispose() => _ctx.Dispose();

    private void SignIn(params Permissions[] permissions)
    {
        _auth.SetAuthorized("staff@example.com");
        _auth.SetClaims([.. permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value))]);
    }

    private IRenderedComponent<TournamentPortalSidebar> Render(string areaPath = "", string? tournamentId = "abc")
        => _ctx.Render<TournamentPortalSidebar>(parameters => parameters
            .Add(sidebar => sidebar.TournamentId, tournamentId)
            .Add(sidebar => sidebar.AreaPath, areaPath));

    private static string[] Links(IRenderedComponent<TournamentPortalSidebar> cut)
        => [.. cut.FindAll("a").Select(link => link.GetAttribute("href")!)];

    [Fact(DisplayName = "Should group the areas in catalog order, below the overview")]
    public void Render_ShouldGroupAreas_WhenPersonHasAll()
    {
        // Arrange
        SignIn(Permissions.EditTournament, Permissions.ManageTournamentStatus);

        // Act
        var cut = Render();

        // Assert
        cut.Find("nav").GetAttribute("aria-label").ShouldBe("Tournament Portal");
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Before", "During"]);
        Links(cut).ShouldBe(
        [
            "/tournaments/abc/portal",
            "/tournaments/abc/portal/pattern",
            "/tournaments/abc/portal/lanes",
            "/tournaments/abc/portal/scores",
        ]);
        cut.Find("a[aria-current]").GetAttribute("href").ShouldBe("/tournaments/abc/portal");
    }

    [Fact(DisplayName = "A person with one area should see that area and its group only")]
    public void Render_ShouldShowOneArea_WhenPersonHasOne()
    {
        // Arrange
        SignIn(Permissions.EditTournament);

        // Act
        var cut = Render();

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Before"]);
        Links(cut).ShouldBe(["/tournaments/abc/portal", "/tournaments/abc/portal/pattern"]);
    }

    [Fact(DisplayName = "On a squad's page, the area should be marked and the other squad areas should keep the squad")]
    public void Render_ShouldKeepSquad_WhenPageIsAboutOne()
    {
        // Arrange
        SignIn(Permissions.EditTournament, Permissions.ManageTournamentStatus);

        // Act
        var cut = Render("squads/7/lanes");

        // Assert
        cut.FindAll("a[aria-current]").ShouldHaveSingleItem().GetAttribute("href").ShouldBe("/tournaments/abc/portal/squads/7/lanes");
        Links(cut).ShouldContain("/tournaments/abc/portal/squads/7/scores");
        Links(cut).ShouldContain("/tournaments/abc/portal/pattern");
    }

    [Theory(DisplayName = "Should be empty when there is nothing to open")]
    [InlineData("abc", false, TestDisplayName = "A person with no area")]
    [InlineData(null, true, TestDisplayName = "No tournament")]
    public void Render_ShouldBeEmpty_WhenNothingCanBeOpened(string? tournamentId, bool hasArea)
    {
        // Arrange
        SignIn(hasArea ? Permissions.EditTournament : Permissions.CreateArticle);

        // Act
        var cut = Render(tournamentId: tournamentId);

        // Assert
        cut.FindAll("a").ShouldBeEmpty();
        cut.FindAll("h2").ShouldBeEmpty();
    }
}
```

**New `tests/Neba.Website.Tests/Layout/TournamentPortalLayoutTests.cs`.** Found, missing, failed, refused, and no area.

```csharp
using System.Net;
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;

using Refit.Testing;

namespace Neba.Website.Tests.Layout;

[UnitTest]
[Component("Website.Layout.TournamentPortalLayout")]
public sealed class TournamentPortalLayoutTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly ToastService _toastService = new();
    private readonly DefaultHttpContext _http = new();

    public TournamentPortalLayoutTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        SignIn(Permissions.ManageTournamentStatus);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(provider => provider.GetTimestamp()).Returns(0L);
        stopwatch.Setup(provider => provider.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        var httpContextAccessor = new Mock<IHttpContextAccessor>(MockBehavior.Strict);
        httpContextAccessor.SetupGet(accessor => accessor.HttpContext).Returns((HttpContext?)null);

        _ctx.Services.AddSingleton(httpContextAccessor.Object);
        _ctx.Services.AddScoped<SessionTokenCache>();
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(TournamentAreaCatalog.Create());
        _ctx.Services.AddScoped<PortalTournamentLoader>();
        _ctx.Services.AddSingleton(sp =>
            new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    private void SignIn(Permissions permission)
    {
        _auth.SetAuthorized("staff@example.com");
        _auth.SetClaims(new Claim(Permissions.ClaimType, permission.Value));
    }

    private void Answer(HttpStatusCode status, TournamentDetailResponse? tournament = null)
        => _api
            .Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new StubApiResponse<TournamentDetailResponse>
            {
                IsSuccessStatusCode = status == HttpStatusCode.OK,
                StatusCode = status,
                Content = tournament,
            });

    private IRenderedComponent<TournamentPortalLayout> Render(string path = $"/tournaments/{Id}/portal")
    {
        _http.Request.Path = path;

        // ToastHost reads it.
        _ctx.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        return _ctx.Render<TournamentPortalLayout>(parameters => parameters
            .AddCascadingValue<HttpContext>(_http)
            .Add(layout => layout.Body, "<h1>The page</h1>"));
    }

    [Fact(DisplayName = "Should name the tournament, show its logo and hold the page")]
    public void Render_ShouldShowTournament_WhenFound()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create(
            name: "Winter Singles",
            startDate: new DateOnly(2027, 1, 16),
            endDate: new DateOnly(2027, 1, 17),
            logoUrl: new Uri("https://example.com/logo.png"),
            bowlingCenter: TournamentDetailBowlingCenterResponseFactory.Create(name: "Riverside Lanes")));

        // Act
        var cut = Render();

        // Assert
        cut.Find("header strong").TextContent.ShouldBe("Winter Singles");
        cut.Find(".tournament-text span").TextContent.ShouldBe("January 16 to 17, 2027, at Riverside Lanes");
        cut.Find("header img").GetAttribute("src").ShouldBe("https://example.com/logo.png");
        cut.Find("main h1").TextContent.ShouldBe("The page");
        cut.Find(".portal-back").GetAttribute("href").ShouldBe($"/tournaments/{Id}");
        cut.Find("nav[aria-label='Tournament Portal'] a[aria-current]").GetAttribute("href").ShouldBe($"/tournaments/{Id}/portal");
        _http.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    [Fact(DisplayName = "A tournament that does not exist should be refused, with no areas to open")]
    public void Render_ShouldRefuse_WhenTournamentDoesNotExist()
    {
        // Arrange
        Answer(HttpStatusCode.NotFound);

        // Act
        var cut = Render();

        // Assert
        _http.Response.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        cut.FindAll(".no-access").Count.ShouldBe(1);
        cut.Markup.ShouldNotContain("The page");
        cut.FindAll("nav[aria-label='Tournament Portal'] a").ShouldBeEmpty();
        cut.Find(".portal-back").GetAttribute("href").ShouldBe("/tournaments");
    }

    [Fact(DisplayName = "When the tournament cannot be loaded, the frame should stay and offer another try")]
    public void Render_ShouldOfferRetry_WhenLoadFails()
    {
        // Arrange
        Answer(HttpStatusCode.InternalServerError);

        // Act
        var cut = Render();

        // Assert
        _http.Response.StatusCode.ShouldBe(StatusCodes.Status503ServiceUnavailable);
        cut.Find("header strong").TextContent.ShouldBe("Tournament Portal");
        cut.Find("main h1").TextContent.ShouldBe("We could not load this tournament");
        cut.Find("main a").TextContent.ShouldBe("Try again");
        cut.FindAll("nav[aria-label='Tournament Portal'] a").ShouldNotBeEmpty();
    }

    [Fact(DisplayName = "A refused page should keep the tournament of the address that was asked for")]
    public void Render_ShouldShowTournament_WhenPageStandsInForRefusedOne()
    {
        // Arrange
        Answer(HttpStatusCode.OK, TournamentDetailResponseFactory.Create(name: "Winter Singles"));
        _http.Features.Set<IStatusCodeReExecuteFeature>(new StatusCodeReExecuteFeature
        {
            OriginalPath = $"/tournaments/{Id}/portal/nothing",
            OriginalPathBase = string.Empty,
        });

        // Act
        var cut = Render(TournamentPortal.NoAccessRoute);

        // Assert
        cut.Find("header strong").TextContent.ShouldBe("Winter Singles");
        cut.Find("main h1").TextContent.ShouldBe("The page");
        cut.FindAll("nav a[aria-current]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A person with no area should get the frame without a call for the tournament")]
    public void Render_ShouldNotLoadTournament_WhenPersonHasNoArea()
    {
        // Arrange
        SignIn(Permissions.CreateArticle);

        // Act
        var cut = Render();

        // Assert
        cut.Find("header strong").TextContent.ShouldBe("Tournament Portal");
        _api.Verify(api => api.GetTournamentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
```

**Edit `tests/Neba.Website.Tests/Tournaments/Detail/TournamentDetailTests.cs`.** The link, with and without access.

```diff
@@ -24,4 +24,5 @@ using Neba.Website.Server.Time;
 using Neba.Website.Server.Tournaments;
 using Neba.Website.Server.Tournaments.Detail;
+using Neba.Website.Server.Tournaments.Portal;
 
 using Refit;
@@ -1509,4 +1510,36 @@ tournamentType: TournamentType.Doubles, logoUrl: null));
     // ── Helpers ──────────────────────────────────────────────────────────────
 
+    [Fact(DisplayName = "Should link to the Tournament Portal, with a full page load, for someone who may open it")]
+    public void Render_ShouldLinkToPortal_WhenPersonMayOpenIt()
+    {
+        // Arrange
+        _authContext.SetAuthorized("test-user");
+        _authContext.SetPolicies(TournamentPortal.AccessPolicy);
+        SetupSuccessResponse(TournamentDetailResponseFactory.Create(status: TournamentStatus.Completed));
+
+        // Act
+        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
+
+        // Assert
+        var link = cut.Find(".td-hero__portal-btn");
+        link.GetAttribute("href").ShouldBe($"/tournaments/{TournamentDetailResponseFactory.ValidId}/portal");
+        link.GetAttribute("data-enhance-nav").ShouldBe("false");
+    }
+
+    [Fact(DisplayName = "Should not link to the Tournament Portal for someone who may not open it")]
+    public void Render_ShouldNotLinkToPortal_WhenPersonMayNotOpenIt()
+    {
+        // Arrange
+        _authContext.SetAuthorized("test-user");
+        _authContext.SetPolicies(Permissions.EditTournament.PolicyName);
+        SetupSuccessResponse(TournamentDetailResponseFactory.Create());
+
+        // Act
+        var cut = _ctx.Render<TournamentDetail>(p => p.Add(x => x.Id, TournamentDetailResponseFactory.ValidId));
+
+        // Assert
+        cut.FindAll(".td-hero__portal-btn").ShouldBeEmpty();
+    }
+
     private void SetupSuccessResponse(TournamentDetailResponse tournament)
     {
```

#### Playwright

**New `tests/e2e/TournamentPortal.spec.ts`.** The mock API needs no change.

```typescript
import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_TOURNAMENT_ID } from './mock-api/mock-api-server';

const STATUS = 'Tournaments.ManageTournamentStatus';
const OTHER = 'News.CreateArticle';
const TOURNAMENT_PAGE = `/tournaments/${MOCK_TOURNAMENT_ID}`;
const PORTAL = `${TOURNAMENT_PAGE}/portal`;
const MISSING_PORTAL = '/tournaments/01JZZZZZZZZZZZZZZZZZZZZZZZ/portal';

async function signIn(page: Page, permission: string): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permission}`);
}

const menu = (page: Page) => page.getByRole('navigation', { name: 'Tournament Portal' });
const isDrawer = (page: Page) => (page.viewportSize()?.width ?? 0) <= 900;

async function showMenu(page: Page): Promise<void> {
  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
}

async function expectNoAccess(page: Page, address: string): Promise<void> {
  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
  expect(new URL(page.url()).pathname).toBe(address);
}

for (const [size, viewport] of Object.entries({
  phone: { width: 390, height: 844 },
  tablet: { width: 820, height: 1180 },
  desktop: { width: 1280, height: 860 },
})) {
  test.describe(`Tournament Portal on a ${size}`, () => {
    test.use({ viewport });

    test('opens from the tournament page, moves between areas and goes back', async ({ page }) => {
      await signIn(page, STATUS);
      await gotoInteractive(page, TOURNAMENT_PAGE);

      await page.getByRole('link', { name: 'Open in Tournament Portal' }).click();
      await expect(page).toHaveURL(PORTAL);
      await expect(page.getByRole('heading', { name: 'Overview', level: 1 })).toBeVisible();

      await showMenu(page);
      await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Setup', 'Competition', 'Money', 'Wrap-up']);
      await menu(page).getByRole('link', { name: 'Fines' }).click();
      await expect(page).toHaveURL(`${PORTAL}/fines`);
      await expect(page.getByRole('heading', { name: 'Fines', level: 1 })).toBeVisible();

      await page.getByRole('link', { name: 'Back to tournament' }).click();
      await expect(page).toHaveURL(TOURNAMENT_PAGE);
    });

    test('never scrolls sideways', async ({ page }) => {
      await signIn(page, STATUS);

      for (const address of [PORTAL, `${PORTAL}/squads/1/lanes`]) {
        await page.goto(address);
        await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
        expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBe(0);
      }
    });
  });
}

test.describe('Tournament Portal access', () => {
  test('a signed-out person goes to login and can come back', async ({ page }) => {
    await page.goto(PORTAL);

    await expect(page).toHaveURL(`/account/login?ReturnUrl=${encodeURIComponent(PORTAL)}`);
  });

  for (const address of [PORTAL, `${PORTAL}/fines`, `${PORTAL}/nothing-here`, MISSING_PORTAL]) {
    test(`someone with no area is refused at ${address}`, async ({ page }) => {
      await signIn(page, OTHER);

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      expect(response?.headers()['cache-control']).toBe('no-store');
      expect(response?.headers()['x-robots-tag']).toBe('noindex, nofollow');
      await expectNoAccess(page, address);
      await expect(page.getByRole('link', { name: 'Go to Overview' })).toHaveCount(0);
      await expect(menu(page).getByRole('link')).toHaveCount(0);
    });
  }

  for (const address of [`${PORTAL}/nothing-here`, MISSING_PORTAL, `${MISSING_PORTAL}/fines`]) {
    test(`someone with an area is refused at ${address}`, async ({ page }) => {
      await signIn(page, STATUS);

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      await expectNoAccess(page, address);
    });
  }

  test('the refusal of a missing tournament keeps its title once its interactive parts have started', async ({ page }) => {
    await signIn(page, STATUS);

    await gotoInteractive(page, MISSING_PORTAL);

    await expect(page).toHaveTitle('No Access - BowlNEBA');
    await expect(page.getByRole('link', { name: 'Back to tournaments' }).first()).toBeVisible();
  });

  test('the refusal of an unknown area keeps the tournament and its way back', async ({ page }) => {
    await signIn(page, STATUS);
    await gotoInteractive(page, `${PORTAL}/nothing-here`);

    await expect(page).toHaveTitle('No Access - BowlNEBA');
    await page.getByRole('link', { name: 'Go to Overview' }).click();

    await expect(page).toHaveURL(PORTAL);
  });

  test('the tournament page offers no way in to someone with no area', async ({ page }) => {
    await signIn(page, 'Tournaments.EditTournament');
    await gotoInteractive(page, TOURNAMENT_PAGE);

    await expect(page.getByRole('link', { name: 'Edit Tournament' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Open in Tournament Portal' })).toHaveCount(0);
  });
});

test('the skip link moves focus to the main content and stays on the page', async ({ page }) => {
  await signIn(page, STATUS);
  await gotoInteractive(page, PORTAL);

  await page.locator('a.skip-link').focus();
  await page.keyboard.press('Enter');

  await expect(page.locator('#main-content')).toBeFocused();
  await expect(page).toHaveURL(PORTAL);
});

test('the overview keeps its title once it is interactive', async ({ page }) => {
  await signIn(page, STATUS);
  await gotoInteractive(page, PORTAL);

  await expect(page).toHaveTitle('Tournament Overview - BowlNEBA');
});

test.describe('Tournament Portal drawer', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('keyboard: opens, holds focus, and gives it back on Escape', async ({ page }) => {
    await signIn(page, STATUS);
    await gotoInteractive(page, PORTAL);
    const button = page.getByRole('button', { name: 'Open menu' });

    await button.focus();
    await page.keyboard.press('Enter');
    await expect(menu(page).getByRole('link', { name: 'Overview' })).toBeFocused();
    await expect(page.locator('main')).toHaveAttribute('inert', '');

    await page.keyboard.press('Escape');
    await expect(button).toBeFocused();
    await expect(page.locator('main')).not.toHaveAttribute('inert');
  });
});

test.describe('Pages about one squad', () => {
  test('the sidebar opens the first squad, and the squad stays in the address', async ({ page }) => {
    await signIn(page, STATUS);
    await gotoInteractive(page, PORTAL);

    await showMenu(page);
    await menu(page).getByRole('link', { name: 'Lane Assignments' }).click();

    await expect(page).toHaveURL(`${PORTAL}/squads/1/lanes`);
    await expect(page).toHaveTitle('Lane Assignments - BowlNEBA');
  });

  test('wide screen: a squad link changes the squad, and Back returns to the one before', async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 860 });
    await signIn(page, STATUS);
    await gotoInteractive(page, `${PORTAL}/squads/1/lanes`);
    const squads = page.getByRole('navigation', { name: 'Squads' });

    await squads.getByRole('link', { name: 'Squad 2' }).click();

    await expect(page).toHaveURL(`${PORTAL}/squads/2/lanes`);
    await expect(squads.getByRole('link', { name: 'Squad 2' })).toHaveAttribute('aria-current', 'page');
    await expect(page.getByText('1 to 30')).toBeVisible();
    await page.goBack();
    await expect(squads.getByRole('link', { name: 'Squad 1' })).toHaveAttribute('aria-current', 'page');
    await expect(page.getByText('1 to 22')).toBeVisible();
  });

  test('phone: the dropdown changes the squad', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await signIn(page, STATUS);
    await gotoInteractive(page, `${PORTAL}/squads/1/lanes`);

    await page.getByLabel('Squad', { exact: true }).selectOption({ label: 'Squad 3, Sunday, 9:00 AM' });

    await expect(page).toHaveURL(`${PORTAL}/squads/3/lanes`);
    await expect(page.getByText('1 to 16')).toBeVisible();
    await expect(page.getByLabel('Squad', { exact: true })).toHaveValue('3');
  });

  test('finding a bowler marks them', async ({ page }) => {
    await signIn(page, STATUS);
    await gotoInteractive(page, `${PORTAL}/squads/1/lanes`);

    const find = page.getByRole('searchbox', { name: 'Find a bowler' });
    await expect(find).toBeVisible();
    await find.pressSequentially('burke');

    await expect(page.locator('mark').first()).toContainText('Burke');
  });
});
```

#### Docs

**New `docs/architecture/tournament-portal.md`.** The access rules, and how to add an area.

```markdown
# Tournament Portal

Rules for every page and area of the Tournament Portal: the staff pages for running one tournament, at
`/tournaments/{id}/portal`. It uses the same frame as the [Management Portal](management-portal.md). What the portal will
hold, and why, is in the [design guide](../design/tournament-portal/README.md).

## Access

1. The API is the real gate. Hiding something on the website is not protection.
2. One permission opens an area: its view permission. Each action checks its own permission as well.
3. A permission covers every tournament.
4. `CanAccessTournamentPortal` passes for a person who may open at least one area. It guards the overview and the link on
   the tournament's page alone. The API never uses it, because it would let one area's holder into every other.
   `ManagementPortalPolicyTests` enforces this.
5. Anything not listed is refused. A forbidden area, an address no area owns and a tournament that does not exist all
   answer 403 with the same page.

Opening the portal must never reveal what an area's permission hides. The overview shows a fact only when everyone who
may open the portal may see it. An unrevealed lane pattern is the case to remember: the tournament's API response holds it.

## Adding an area

1. Add its permissions to `Permissions`, and grant them to Admin (automatic) and Webmaster in `SecurityRoleSeeder`. Any
   other grant is the product owner's decision.
2. Build its endpoints. Each one names its own permission policy.
3. Add its `TournamentArea` to `TournamentAreaCatalog`, in sidebar order. Use a group from `TournamentAreaGroups`, and ask
   the product owner before adding or renaming one.
4. Add its pages under `Tournaments/Portal/`. The folder sets the layout. Each page declares its area's policy, and the
   catalog's lock adds the same policy whatever the page says.
5. Add its help page and its rows in `docs/policies/README.md`.
6. Add its tests: opens with the permission, refused without it, refused by the API without it.

## Pages about one squad

Set `IsPerSquad` on the area. Its pages sit at `/tournaments/{id}/portal/squads/{squadId}/{path}`, and `{path}` on its own
leads to the squad to show first. Put `SquadPicker` at the top of the page. It shows nothing to choose when the tournament
has one squad. The sidebar keeps the squad when a person moves between two areas about a squad.

These are working pages: the view staff edit from. A public page for the same data is designed apart.

## The website

- Every page renders with `InteractiveServer` and sets a `<PageTitle>`. The layout is static.
- `PortalTournamentLoader` loads the tournament. The layout and the page share one call while the page is first rendered.
  A circuit can stay open for hours, so it asks again with `LoadAsync`.
- When the tournament cannot be loaded, the layout answers 503 and keeps the sidebar.
- `UseTournamentPortalStatusPages` comes after `UseManagementPortalStatusPages` and before `UseRouting`.
```

**Edit `docs/architecture/management-portal.md`.** What the two portals share, as built.

```diff
@@ -78,15 +78,16 @@ Everything is in `src/Neba.Website.Server/Management/`, apart from the layout an
 ## The frame as a pattern
 
-The Tournament Portal uses the frame again. What it builds on:
+The [Tournament Portal](tournament-portal.md) uses the same frame. A change to a shared part changes both portals.
 
-| Part | Depends on | Specific to Management |
+| Shared part | What it holds | What each portal passes |
 | --- | --- | --- |
-| `ManagementLayout`, drawer script | Theme tokens, `AccountMenu`, `ToastHost` | The name in the bar |
-| `ManagementSidebar` | The catalog and the cookie's permissions | The home link |
-| `ManagementModuleCatalog`, `ManagementModule` | `Permissions` | The list itself |
-| `ManagementPortalConfiguration` | Cookie events, status pages, endpoint conventions | The `/management` prefix and the policy names |
-| Home, `IWaitingWorkSource`, `WaitingWorkLoader` | The catalog | Nothing |
-
-The Tournament Portal makes the name and the policy names into parameters, and the prefix into a route pattern, since its addresses start with the tournament.
+| `PortalFrame`, `management-drawer.js` | The bar, the drawer, the main area and the footer | The name, the sidebar, the way back, and its look |
+| `PortalSidebar` | The look of the groups and links | The links |
+| `PortalPipeline` | The response headers, and the no-access page in place of a refusal | Which addresses are its own, and its no-access route |
+| `NoAccessMessage` | The no-access text | Its buttons, when Management's do not fit |
+| `ManagementPageHeader` | The page title, help link and actions | Nothing |
+
+Each portal keeps its own list of modules or areas, its own policies and its own lock on each page. `PortalFrame` reads
+its colors from `--portal-*` custom properties, with Management's as the defaults.
 
 ## What does not belong here
```

**Edit `docs/architecture/blazor.md`.** Points to the new rules.

```diff
@@ -332,2 +332,6 @@ Editing something on the page where people see it keeps that page's route, such
 
+### Tournament Portal routes
+
+Staff pages for running one tournament live under `/tournaments/{id}/portal`. Their rules are in [tournament-portal.md](tournament-portal.md).
+
 ---
```

**Edit `docs/architecture/permission-based-security.md`.** The second website-only policy.

```diff
@@ -310,6 +310,6 @@ Register in `Neba.Website.Server`'s auth setup (wherever `AccountConfiguration.c
 auth) the same way as §3.
 
-**Exception:** `CanAccessManagementPortal` is registered by the website only, outside `AddNebaPolicies()`. See
-[management-portal.md](management-portal.md).
+**Exception:** `CanAccessManagementPortal` and `CanAccessTournamentPortal` are registered by the website only, outside
+`AddNebaPolicies()`. See [management-portal.md](management-portal.md) and [tournament-portal.md](tournament-portal.md).
 
 ## 7. Migration / rollout notes
```

**Edit `docs/policies/README.md`.** A row for each new policy.

```diff
@@ -27,2 +27,4 @@ Source of truth is code — this table describes it for reviewers and help-doc a
 | `ManagementPortalRefuseAll` | Static, **website only** | Nobody | Registered in `ManagementPortalConfiguration.cs`; guards every `/management` address that no module owns, so an unknown address answers as a forbidden one does | [can-access-management-portal.md](can-access-management-portal.md) |
+| `CanAccessTournamentPortal` | Static, OR-of-many, **website only** | A signed-in user who holds the view permission of at least one registered Tournament Portal area. With nothing registered, nobody passes | Registered in `TournamentPortalConfiguration.cs` from the area list, not in `AddNebaPolicies()`; guards the portal's overview and the link on the tournament's page. The API never uses it. Each area's pages and endpoints gate on that area's own `Permission:{value}` policy | [tournament-portal.md](../architecture/tournament-portal.md) |
+| `TournamentPortalRefuseAll` | Static, **website only** | Nobody | Registered in `TournamentPortalConfiguration.cs`; guards every `/tournaments/{id}/portal` address that no area owns, so an unknown address answers as a forbidden one does | [tournament-portal.md](../architecture/tournament-portal.md) |
 | `Permission:Series.CreateSeries` | Dynamic (single permission) | Caller holds `Series.CreateSeries`; seeded to Admin (through `Permissions.List`) and Manager | `CreateSeriesEndpoint` (`POST /series`); the Series list shows the create button only when the user holds it | [create-series.md](../help/create-series.md) |
```

**Edit `docs/design/tournament-portal/README.md`.** Settles Q-17. If D-84 has been used by then, take the next number and change it in both places.

```diff
@@ -249,3 +249,3 @@ Proposed: each area has one permission that opens it, each action checks its own
 - A desk helper takes the entry fee, so "no finance" cannot mean no money. It can mean no reversals and no financial reports.
-- Whether a helper's permission covers every tournament or one is open (Q-17, #306's Q2).
+- A permission covers every tournament (decided, D-84).
 
@@ -337,3 +337,3 @@ Each is an unchecked box in its ticket.
 
-Three more are only in the tickets: the names of the areas and permissions and who holds them (#306's Q1), whether a permission covers one tournament (#306's Q2, also Q-17), and whether past tournaments' registrations come over (#309's Q4).
+Two more are only in the tickets: the names of the areas and permissions and who holds them (#306's Q1), and whether past tournaments' registrations come over (#309's Q4).
 
@@ -358,3 +358,2 @@ Three more are only in the tickets: the names of the areas and permissions and w
 | Q-16 | May Invitational bowlers with fewer than three results be checked in? |
-| Q-17 | Does a helper's permission cover every tournament or one? |
 | Q-18 | Write changes back to the management software, or move check-in through completion together? |
@@ -479 +478,2 @@ PO = product owner. *Proposed* decisions are recommendations nobody has confirme
 | D-83 | 2026-12-18 | From the first tournament of 2027, finalists are entries ÷ 5, rounded down. Squad cuts take 1 in 6 of each squad and at large fills the rest. Each tournament side cut stores its own ratio, 1 in 7 today, with spots rounded down. A side-cut bowler who advances another way still takes a side cut spot; one who did not otherwise qualify is added on top. At most 64 make the bracket, and seeds 65 and lower are paid a cash spot, however they qualified. The bracket is the largest power of two that fits: the lowest seeds bowl a play-in, the first round, and the top seeds get byes. The Tournament of Champions keeps at least 16 finalists | PO, 2026 Annual Meeting (#358). Replaces D-64 and the tier example in D-57. Settles part of Q-24 |
+| D-84 | 2026-12-20 | A permission covers every tournament. Giving a helper one tournament can be looked at again when the desk or score helper role arrives | PO. Settles Q-17 and #306's Q2 |
```

**Edit `CLAUDE.md`.** One line. The file has to stay at about 200 lines.

```diff
@@ -153,2 +153,3 @@ Detailed write-ups live in `docs/learnings/`. Read the matching file before work
 - `HttpClient` handlers never inject scoped services; reach circuit state through `CircuitServicesAccessor`. In a circuit, `HttpContext` holds the cookie from when the connection opened.
+- Pages under `/tournaments/{id}/portal` follow `docs/architecture/tournament-portal.md`.
 - Pages under `/management` follow `docs/architecture/management-portal.md`: one permission opens a module, and every page belongs to a registered module. Login's `Cancel`, and anything else on a page with no render mode, must be a link: `@onclick` never runs there.
```

## Commit plan

Ten commits, in this order. Each one builds and passes `Neba.Website.Tests` without the ones after it: commits 1 to 9 were replayed one at a time in a scratch copy, and commit 9 ended at exactly the code in this plan. The totals are for that project at commit `3a718d9c` plus this work, and will differ if the release has gained tests since.

Paths are under `src/Neba.Website.Server/` unless they start with `tests/` or `docs/`. `Portal/` is `Tournaments/Portal/`. Website tests are under `tests/Neba.Website.Tests/`, in the folder that matches the code, and factories are in `tests/Neba.TestFactory/Tournaments/`.

The plan and the mockups are not in the list. They were committed on the branch `tournamentPortalPlan` and reach the working branch when that branch is merged into it.

**Before the first commit:** this work must not go into `release/v1.5.0`, because its sample pages would ship with that release. It needs a `release/v1.6.0` branch to target, with `<Version>` at `1.6.0` in `Directory.Build.props`, since the version check fails a PR whose version does not match its release branch. On 2026-12-20 neither existed. If there is still no such branch, stop and ask the product owner.

1. **Move the Management Portal's frame into shared parts** (4,525 tests)
   - Files: `Layout/PortalFrame.razor` and `.razor.css`, `Layout/PortalSidebar.razor` and `.razor.css`, `Layout/ManagementLayout.razor` and `.razor.css`, `Layout/ManagementSidebar.razor`, `wwwroot/js/management-drawer.js`. `Layout/ManagementSidebar.razor.css` goes
   - Why: a second portal needs the same frame. Management must look and act as it did, so no test changes.
   - Also run: `npx jest management-drawer` and the `ManagementPortal` Playwright specs
2. **Share the portal's response headers and no-access page** (4,525)
   - Files: `Layout/PortalPipeline.cs`, `Management/ManagementPortalConfiguration.cs`, `Management/NoAccessMessage.razor`
   - Why: both portals must stay out of caches and search engines, and answer a refusal in the same way.
   - Also run: the `ManagementPortal` Playwright specs
3. **Add the Tournament Portal's areas and addresses** (4,561)
   - Files: `Portal/TournamentPortal.cs`, `TournamentArea.cs`, `TournamentAreaGroups.cs`, `TournamentAreaCatalog.cs`, `Samples/SampleAreas.cs`; `TournamentAreaFactory.cs`; `TournamentPortalTests.cs`, `TournamentAreaCatalogTests.cs`
   - Why: one list decides what the sidebar shows and which permission opens each address. Nothing uses it yet.
4. **Load the tournament for its portal** (4,572)
   - Files: `Portal/PortalTournament.cs`, `PortalTournamentLoader.cs`; `PortalTournamentFactory.cs`; `PortalTournamentTests.cs`, `PortalTournamentLoaderTests.cs`
   - Why: the frame and the overview share one call, and the lane pattern never reaches either.
5. **Add the Tournament Portal's access rules** (4,591)
   - Files: `Portal/TournamentPortalConfiguration.cs`; `TournamentPortalPolicyTests.cs`, `TournamentPortalPipelineTests.cs`; `tests/Neba.Api.Tests/Architecture/ManagementPortalPolicyTests.cs`
   - Why: the rules are tested beside Management's before any page depends on them.
   - Also run: the Phase 1 test command
6. **Add the Tournament Portal's layout and refusals** (4,605)
   - Files: `Layout/TournamentPortalLayout.razor` and `.razor.css`, `Layout/TournamentPortalSidebar.razor`, `Portal/_Imports.razor`, `Portal/TournamentPortalNoAccess.razor`, `Portal/TournamentPortalUnavailable.razor`, `Program.cs`, `App.razor`, `wwwroot/robots.txt`; `Layout/TournamentPortalLayoutTests.cs`, `Layout/TournamentPortalSidebarTests.cs`, `TournamentPortalNoAccessTests.cs`
   - Why: the portal is switched on while it has no pages, so every address is refused until a page exists to open.
7. **Add the squad picker** (4,609)
   - Files: `Portal/PortalSquad.cs`, `SquadPicker.razor` and `.razor.css`; `PortalSquadFactory.cs`; `SquadPickerTests.cs`
   - Why: it outlives the samples, because #367 and #368 use it.
8. **Add the overview and sample pages** (4,627)
   - Files: `Portal/TournamentPortalHome.razor`, the rest of `Portal/Samples/`; `TournamentPortalHomeTests.cs`, `TournamentPortalLockTests.cs`
   - Why: the pages show the look and the grouping until #307 replaces them. The lock tests check every page that now exists.
9. **Open the Tournament Portal from the tournament page** (4,629)
   - Files: `Tournaments/Detail/TournamentDetail.razor` and `.razor.css`; `Detail/TournamentDetailTests.cs`; `tests/e2e/TournamentPortal.spec.ts`
   - Why: the link comes last, so it never leads to a page that is missing.
   - Also run: the `TournamentPortal`, `ManagementPortal`, `TournamentDetail` and `SystemTools` Playwright specs
10. **Document the Tournament Portal's frame and access**
    - Files: `docs/architecture/tournament-portal.md`, `management-portal.md`, `blazor.md` and `permission-based-security.md`; `docs/policies/README.md`; `docs/design/tournament-portal/README.md`; `CLAUDE.md`
    - Why: the next ticket adds an area, and has to know how.
