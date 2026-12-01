# Management Portal: layout, navigation and access (#293)

Build the frame that every Management Portal module plugs into: its layout, sidebar, entry point, Home page and access rules. Parent ticket: #291. Base branch: `release/v1.5.0`. Work branch: `293-feature-management-portal-layout-navigation-and-access`.

## Implementing this plan

**Do not read this whole file.** It is about 4,950 lines, nearly all of it code to apply. Read, in order: this section; "Decisions locked in during scoping"; "Phase 2 notes"; the commit plan; then only the section the commit names, and that one only to review what it applied.

**When two parts disagree:** decisions, then notes, then code, then #293 and the docs. The repo wins over the plan on a name that does not match. Fix the plan when you find one.

**State of the code.** All of it was compiled, tested and run in a clone of this branch at `81ffe9d0`, and the commits below were replayed in order in a second clone with a build and the website tests after each. "Phase 2 notes" lists what was not checked. If the branch has moved and a diff does not apply, apply that edit by hand.

### For each commit

1. Read its entry in the commit plan.
2. Apply its section from the repo root with the script below, giving it the section's name after "Code: ".

   Commits 1, 2, 13 and 14 are made by hand from the sections their entries name.
3. Read what it wrote, and check it against the rules in `CLAUDE.md`.
4. Build and test. Show failures, not whole logs.

   | Commits | Commands |
   | --- | --- |
   | 2 | `dotnet test --project tests/Neba.Api.Tests --filter-class "Neba.Api.Tests.Architecture.ManagementPortalPolicyTests" --filter-class "Neba.Api.Tests.Security.PolicyExtensionsTests"` |
   | 3 to 11 | `dotnet test --project tests/Neba.Website.Tests` (about 10 seconds once built) |
   | 8 | also `npx jest management-drawer` |
   | 11 | also `npx playwright test ManagementPortal` (60 tests), then the whole suite once: `npm run test:e2e` (about 8 minutes) |
   | 12 | the screenshot command in its section |
   | Before any push | `dotnet format` (the pre-push hook runs it) |

5. Fix failures. If the code had to change, change the plan's section to match.
6. Stage that commit's files by name, never `git add -A`. Commit with the subject and body from the commit plan and the attribution lines the session gives.
7. Tick the box under "Progress", and commit that with the next commit's files.

### The apply script

```bash
python3 - "gutter ball" <<'SCRIPT'
import pathlib, re, subprocess, sys
text = pathlib.Path("docs/plans/management-portal.md").read_text()
section = re.search(rf"^### Code: {re.escape(sys.argv[1])}\n(.*?)(?=^### Code: |^## Commit plan)", text, re.S | re.M).group(1)
for path, kind, _, body in re.findall(r"^`([^`\n]+)` \((new|edit)\)\n\n(`{3,4})\w+\n(.*?)\n\3$", section, re.S | re.M):
    if kind == "new":
        pathlib.Path(path).parent.mkdir(parents=True, exist_ok=True)
        # .editorconfig: C# files end without a newline, and dotnet format enforces it.
        pathlib.Path(path).write_text(body + ("" if path.endswith(".cs") else "\n"))
    else:
        subprocess.run(["git", "apply", "--whitespace=nowarn", "-"], input=(body + "\n").encode(), check=True)
    print(kind, path)
SCRIPT
```

### Do not

- Spawn subagents. Do the work in this session.
- Push, open a pull request, or edit a ticket without being asked.
- Add a permission, a role grant, an endpoint or a migration. #293 has none.
- Register `CanAccessManagementPortal` in `AddNebaPolicies()` or use it in the API.
- Add a real module, or rename the groups "People" and "Tax". The product owner settles the names before #303.
- Use `FabCreateButton` under `/management`.
- Build any dashboard from `docs/design/management-portal/`, or delete that folder.
- Move existing screens. #303 does that.
- Refresh the sign-in on every portal page, cache a count, or add a name or amount to `WaitingWork`.
- Chase the three mobile-safari tests that "Phase 2 notes" names. They fail without these changes too.

### Before specific commits

- **9:** this adds an explicit `UseRouting()` to the whole site. If anything outside the portal fails after it, stop and say so.
- **11:** ports 5151 and 5200 must be free, or hold this branch's site and mock API.
- **No secrets, data checks or migrations are needed.** A Release build needs the ImageSharp license, as it does today.

### Mockups

`docs/design/management-portal/` (open `index.html`). Its README lists what was chosen. Commits 3, 6, 7, 8 and 10 use them. The code here already matches, so look at them only if something seems off.

### Progress

- [x] 1. Set version to 1.5.0
- [x] 2. Keep the portal policy out of the API
- [x] 3. Show a gutter ball on error pages
- [x] 4. Add the Management Portal's modules
- [x] 5. Make login's Cancel a link
- [x] 6. Load and list waiting work
- [x] 7. Add the portal's page parts
- [x] 8. Add the portal's frame
- [x] 9. Open the portal and refuse by default
- [x] 10. Add the sample module pages
- [x] 11. Link to the portal from the site
- [x] 12. Add the portal's help page
- [x] 13. Document the portal's rules
- [x] 14. Teach the page skills the portal's Create button

## Decisions locked in during scoping

All dated 2026-11-30 unless noted. The product owner confirmed each group.

### Scope

- **Critical feature.** Every later module (addresses, SSN matching, 1099 filing) relies on these access rules, so the targets below are part of the work.
- **No real module ships in #293.** All modules arrive within v1.5.0, so production never sees an empty portal. Until then the real module list is empty.
- **Two sample modules, Development only**, let bUnit and Playwright prove the rules and show later tickets what a module looks like. **#303 removes them** (user management, background jobs and clear cache move into the portal right after #293, and are its first real modules). *Supersedes* the earlier choice of #295.
- **Group names "People" and "Tax" are placeholders.** The product owner wants to discuss the top-level names before the first real module is added. Keep each group name in one place so a rename is one edit. *Supersedes #293's naming of the groups.* **Decision still owed before #303, the first module ticket, not before #293.**
- **In the portal, Create goes in the page header and never floats** (product owner, 2026-11-30). `FabCreateButton` stays the rule for lists on the public site. *Supersedes* the "Admin list pages add items through `FabCreateButton`" rule for pages under `/management`.
- **Mockups are light mode only.** Nothing in the site turns dark mode on today. Still use the theme tokens, so dark mode can work later.
- **Tournament functionality: portal of its own, or inside this one? Open, not decided.** When tournament work (check-in, scoring, running an event) is planned, discuss whether it gets its own portal built on this pattern or lives in the Management Portal. The product owner leans toward the Management Portal. Nothing is built for it now. #293 documents the frame as a pattern (layout, sidebar, module list, access lock, refusal, Home lines) in `docs/architecture/management-portal.md` so that talk starts from what exists.
- **Moving existing admin screens in: decided 2026-11-30, in #303, not in #293.** The test is "is there a public page where the result shows?" If yes, the edit stays there (news, sponsors, logos, Hall of Fame photos, documents, creating and editing a tournament or Series). User management, background jobs and clear cache have no public page and move in #303, right after #293. Series override, payout and Official steps may follow later; running a tournament goes with the open question above. The portal may point at work on the public site with a Home line that links to its edit page, but the same action never lives in both places. #291 now says so. *Supersedes* #293's "Not in scope" line about these three tools: they still do not move in #293, and #303 moves them.
- Mockups also explore future home pages and dashboards (work queue and tax season, season and tournament day, role-based home, member and system health). They are ideas only: **not built in #293 and not part of v1.5.0.**

### Targets (NFR checkpoint)

- **Performance:** fewer than 20 staff and about 8 modules. The frame and sidebar draw with no API call. Home asks for its counts in parallel, shows each as it arrives, and gives up on one after 10 seconds. Counts are never cached.
- **Concurrency:** #293 writes nothing. Rule for later modules: an edit two people could make at once uses optimistic concurrency.
- **Refuse by default:** a page under `/management` with no authorize attribute is still refused. A test fails on the missing attribute, and at run time every `/management` page also gets the policy of the module that owns its address; a page that belongs to no module is refused. Home gets the portal policy. Only the no-access page is exempt, and it needs sign-in. (Confirmed at the Phase 2 draft; *supersedes* the checkpoint wording, which gave every page only the portal policy.)
- **The API is the real gate.** Hiding something on the website never counts as protection.
- **Lost permission:** access ends when the sign-in next refreshes (15-minute access token; an API call triggers it). No forced refresh on each page: it would replace the refresh token each time and could sign people out of other tabs. The sidebar is drawn from the current cookie on each page load.
- **Nothing leaks:** `noindex` tag, `X-Robots-Tag` header, `Cache-Control: no-store` on every `/management` response, and `Disallow: /management` in `robots.txt`. An unknown portal address gets the same response as a forbidden one.
- **Record of refusals:** one Warning log per refusal with the user ID and path. No email, no query string. No audit table.
- **Personal data:** the signed-in person's own email only. The Home item type has no field that could hold a name or an amount.
- **Outages:** a failed count shows "Could not check {module}" with **Try again**, and the rest still work. "Nothing is waiting" shows only when every count loaded as zero. A 403 counts as a failed count. An expired sign-in does what it does on the rest of the site: `ApiExecutor` signs the person out and sends them to the public home page. (*Supersedes* the checkpoint wording, which had a sign-in link on Home; there is no such state.)
- **Retention:** none; #293 stores nothing.

### Permissions

- **No new permission, no role change, no seeding.** One new policy: `CanAccessManagementPortal`. It passes for a signed-in person who holds the permission of at least one registered module. With no modules it refuses everyone, Admin included.
- The policy is registered **in the website only**, built from the module list. *Supersedes the #293 tech lead note that puts it in `AddNebaPolicies()`.* Reason: an API endpoint guarded by "any module" would let one module's holder into another; if the API does not know the name, it cannot be used there. It also lets the sample modules count, and the list and policy cannot disagree.
- One permission opens a module: its view permission. Actions inside check their own permission as well.
- Each page checks its module's permission, not the portal policy. The portal policy alone guards only Home.
- The no-access page needs sign-in and nothing else.
- The sample modules borrow existing permissions: People uses `System.GetUsers`, Tax uses `BackgroundJobs.ViewDashboard`. Admin and Webmaster hold both, so a normal local sign-in opens the portal.
- Later modules grant their permissions to Admin, Webmaster and Manager (#291).

### Refusal at a direct address

- *Supersedes the #293 tech lead note that only `<NotAuthorized>` in `Routes.razor` is needed.* Routes render on the server, so the authorization middleware refuses before the Router runs, and today sends people to `/account/access-denied`, which does not exist. The refusal is handled in the cookie events for `/management`; `Routes.razor` is a second guard.
- The response is a 403 that shows the no-access page in place: the address stays, so a reload works after access is granted.

### Confirmed UI flow

1. **Getting in.** The account menu shows **Management**, above Create User, to anyone with at least one module. On a phone, where the site hides that menu, the link is in the navigation menu. Signed out at a portal address: login, then back to that address.
2. **Frame.** Top bar names the portal and holds **Back to BowlNEBA** and the account menu. Sidebar: Home, then modules by group; a group with no visible module does not appear; the current page is marked. On a phone the sidebar is a drawer: focus moves in and stays, Escape, the backdrop or choosing a link closes it, focus returns to the menu button. Skip link, toasts, slim footer with the version. No banner, no public nav. Data: the cookie's permissions only.
3. **Home (`/management`).** One line per waiting item: count, what it is, link to that work already filtered. **A module may supply several lines, or none.** Zero lines do not show. States: loading, loaded, failed (per module), nothing waiting. Data: one call per module the person can open; samples answer from memory.
4. **Module page (samples).** Compact header: title, one line of context, help button, actions at the right. No permission to act: data without the action. Blocked by the data: disabled, with the reason beside it, readable by keyboard and screen reader.
5. **No access.** "You don't have access to this page", ask `website@bowlneba.com`, and a way back. Same page for an unknown portal address. Someone with no modules sees the frame with an empty sidebar.
6. **Getting out.** Back to BowlNEBA goes to `/`. Signing out ends on the public home page, and the Back button does not bring the portal page back.

### Side findings included in this work

- **Login's Cancel does nothing today:** the page renders with no interactive mode, so `@onclick` never runs. It becomes a link: to the return address for public pages, and to `/` for `/management` and `/account` addresses (which would otherwise return to login). Own commit.
- **`docs/architecture/blazor.md` says admin routes start with `/admin/`.** Correct it to `/management` for portal pages. *Supersedes that section.*

## Phase 1: API

**No endpoint, handler, domain type, table or migration.** #293 has no data of its own. This phase locks the API side of the access rules and writes down the contract that later modules' count endpoints follow. `Permission.cs`, `PolicyExtensions.cs`, `SecurityRoleSeeder.cs` and the Refit interfaces do not change, and no test factory is needed.

### Build

`Directory.Build.props` (line 27). A PR into `release/v1.5.0` fails its version check otherwise.

```xml
<Version>1.5.0</Version>
```

### API tests

`tests/Neba.Api.Tests/Security/PolicyExtensionsTests.cs`: add this case. `BuildAuthorizationServiceProvider()` already exists in the class.

```csharp
    // The portal policy passes for a holder of any one module's permission, so an endpoint guarded by it would let
    // that person into every module. Only the website registers it. Do not "fix" this test by registering it here.
    [Fact(DisplayName = "AddNebaPolicies should not register the Management Portal policy")]
    public async Task AddNebaPolicies_ShouldNotRegisterManagementPortalPolicy()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var policyProvider = provider.GetRequiredService<IAuthorizationPolicyProvider>();

        // Act
        var policy = await policyProvider.GetPolicyAsync("CanAccessManagementPortal");

        // Assert
        policy.ShouldBeNull();
    }
```

`tests/Neba.Api.Tests/Architecture/ManagementPortalPolicyTests.cs` (new). It reads the compiled string literals, so it covers every endpoint, handler and `AuthorizeAsync` call without a host.

```csharp
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

using Neba.Api.Contracts;
using Neba.Api.Database;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

/// <summary>
/// The API must never use the Management Portal policy. It passes for a holder of any one module's permission, so an
/// endpoint guarded by it would let that person into every module.
/// </summary>
[UnitTest]
[Component("Architecture")]
public sealed class ManagementPortalPolicyTests
{
    private const string PortalPolicyName = "CanAccessManagementPortal";

    private static List<string> CompiledStrings(System.Reflection.Assembly assembly)
    {
        using var stream = File.OpenRead(assembly.Location);
        using var executable = new PEReader(stream);
        var metadata = executable.GetMetadataReader();

        var strings = new List<string>();
        for (var handle = MetadataTokens.UserStringHandle(1); !handle.IsNil; handle = metadata.GetNextHandle(handle))
        {
            strings.Add(metadata.GetUserString(handle));
        }

        return strings;
    }

    [Fact(DisplayName = "The API and its contracts should never name the Management Portal policy")]
    public void ApiAssemblies_ShouldNotNamePortalPolicy()
    {
        // Arrange
        var strings = CompiledStrings(typeof(AppDbContext).Assembly)
            .Concat(CompiledStrings(typeof(CollectionResponse<>).Assembly));

        // Act
        var uses = strings.Where(value => value.Contains(PortalPolicyName, StringComparison.Ordinal)).ToList();

        // Assert
        uses.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The check should find a policy name the code does use")]
    public void CompiledStrings_ShouldFindUsedPolicyName()
    {
        // Arrange
        var apiAssembly = typeof(AppDbContext).Assembly;
        var contractsAssembly = typeof(CollectionResponse<>).Assembly;

        // Act
        var apiStrings = CompiledStrings(apiAssembly);
        var contractsStrings = CompiledStrings(contractsAssembly);

        // Assert
        apiStrings.ShouldContain("CanViewSeriesAdvancement");
        contractsStrings.ShouldContain("CanViewSeriesAdvancement");
    }
}
```

### Docs

`docs/architecture/management-portal.md` (new). The website half is in "Code: docs"; both go in the same commit.

```markdown
# Management Portal

Rules for every portal page, module and endpoint. The frame came with #293; modules come with their own tickets.

## What belongs here

A module belongs in the portal when only staff use it, it covers records or compliance work across many items, and it
has an owner and its own permissions. Editing something on the page where people see it stays on that page.

## Access

1. The API is the real gate. Hiding something on the website is not protection.
2. One permission opens a module: its view permission. Each action checks its own permission as well.
3. Each page checks its module's permission. `CanAccessManagementPortal` guards Home alone.
4. The API never uses `CanAccessManagementPortal`. It passes for a holder of any one module's permission, so an
   endpoint guarded by it would let that person into every module. `ManagementPortalPolicyTests` enforces this.
5. Anything not listed is refused.

## Adding a module

1. Add its permissions to `Permissions`, and grant them to Admin (automatic), Webmaster and Manager in
   `SecurityRoleSeeder`. Any other grant is the product owner's decision.
2. Build its endpoints. Each one names its own permission policy.
3. Add its entry to the module list. Ask the product owner for the group's name first.
4. Add its pages, its Home lines, its help page and its row in `docs/policies/README.md`.
5. Add its tests: opens with the permission, refused without it, refused by the API without it.

## Count endpoints

Home shows waiting work from one endpoint per module.

- A resource the module owns, on a standard REST route. It is not shaped for Home, and never combines two modules.
- Guarded by the module's view permission.
- Returns numbers only: no names, amounts or lists. It may return several counts.
- Never an `ICachedQuery`. The response is `no-store`.
- Returns 200 with zeros when nothing waits.

## Editing

- An edit two people could make at once uses optimistic concurrency.
- Data-entry pages use `DirtyFormGuard`.
- An action blocked by the state of the data shows disabled, with the reason beside it. The API refuses it too.
- Someone who may view but not act sees the data without the action.

## Lists

- Paged from day one.
- Create goes in the page header and never floats: `ManagementPageHeader`'s `Actions`, inside the `AuthorizeView` for its permission. Do not use `FabCreateButton` here.
- Filter and page live in the address, so Home can link to the filtered list.

## Personal data

- No caching and `no-store` on anything personal or private.
- Home lines carry a number and a label, never a name or an amount.
```

`docs/architecture/backend.md`: add under `## API Design`.

```markdown
> **Management Portal:** endpoints that serve portal pages also follow [management-portal.md](management-portal.md).
```

`docs/architecture/permission-based-security.md`: add at the end of section 6.

```markdown
**Exception:** `CanAccessManagementPortal` is registered by the website only, outside `AddNebaPolicies()`. See
[management-portal.md](management-portal.md).
```

`docs/policies/README.md`: add a row after `CanViewSeriesAdvancement`.

```markdown
| `CanAccessManagementPortal` | Static, OR-of-many, **website only** | A signed-in user who holds the view permission of at least one registered portal module. With no modules registered, nobody passes | Registered in `ManagementPortalConfiguration.cs` from the module list, not in `AddNebaPolicies()`; guards the portal's Home and the Management link in the account menu and the phone's navigation menu. The API never uses it. Each module's pages and endpoints gate on that module's own `Permission:{value}` policy | [can-access-management-portal.md](can-access-management-portal.md) |
```

`docs/policies/can-access-management-portal.md` (new).

```markdown
# CanAccessManagementPortal

**Status: registered and enforced in the website only.** `ManagementPortalConfiguration.cs` builds it from the module list.

## What it means

Succeeds when the caller is signed in and holds the view permission of at least one registered portal module. With no
modules registered, nobody passes, Admin included.

## Why it is not in `AddNebaPolicies()`

The API registers everything in `AddNebaPolicies()`. An endpoint guarded by "any module" would let someone with
Addresses into Tax. The API does not know the name, so it cannot be used there; `PolicyExtensionsTests` and
`ManagementPortalPolicyTests` keep it that way.

## Who satisfies it

Whoever holds a module's view permission. No role is granted the policy itself. In Development, two sample modules use
`System.GetUsers` and `BackgroundJobs.ViewDashboard`, so Admin and Webmaster pass locally.

## Where it's enforced

- The portal's Home (`/management`).
- The **Management** link in the account menu, and in the navigation menu on a phone.

It does not open any module. Every other `/management` page is locked to the policy of the module that owns its address, and a page that no module owns is refused.

## Related

- [management-portal.md](../architecture/management-portal.md): the rules for portal pages and endpoints.
- [ADR-0008](../adr/0008-policy-documentation-structure.md): why this file exists.
```

### Phase 1 notes

- **Checked:** the compiled-string check was run against the built assemblies on 2026-11-30. Both `Neba.Api` and `Neba.Api.Contracts` contain `CanViewSeriesAdvancement`, and neither contains the portal policy name. (`CanManageArticles` is in the contracts only, so it does not serve as the positive case.)
- **Checked:** both tests compile and pass, and the second fails when an endpoint is changed to use the portal policy.

## Phase 2: UI

No Refit method is added: #293 calls no API. Nothing here is guessed: every file below was compiled, tested and run in a clone of this branch at `81ffe9d0`. Copy it as it is. Edits are shown as diffs against that commit.

### Mockups

In `docs/design/management-portal/`, with a README. Open `index.html` first. **Keep this folder when the release merges to `main`:** the product owner wants the dashboards as the idea list for later modules, so the set lives outside `docs/plans` (2026-11-30; *supersedes* the usual `docs/plans/mockups` location, the one #293 names). The bar at the bottom of each page switches the frame, who is signed in and the state shown. `portal.css` and `portal.js` are mockup scaffolding: the CSS is a source for layout and values, the script is throwaway. Every person and number is made up. **Chosen 2026-11-30:** frame A (navy sidebar); Home 1 (ledger); list 1 as the standard and list 2 for work-through lists; Create in the page header (an exception to the site's floating-button rule, portal only); record 1 as the standard and record 2 for work with steps; a blocked action's reason beside the button for one reason and in a bar above for several; no-access option 2 (gutter ball), whose image also goes on the site's other error pages (404 and 500).

| File | Shows |
| --- | --- |
| any page with `?shell=a`, `b`, `c` or `d` | Four frames: navy sidebar, site-blue bar, icon rail, gold line |
| `home-1.html` to `home-4.html` | Home for v1.5.0: ledger, score sheet, plain sentences, lanes. Each with work waiting, loading, one count failed and nothing waiting |
| `list-1.html` to `list-3.html` | List page: dense table, list beside the work, tabs and roomy rows |
| `create-button.html` | Create in the page header (chosen), with the floating button to compare |
| `detail-1.html`, `detail-2.html` | Record page: facts beside the work, stages across the top. Each with can act, view only and blocked |
| `blocked-actions.html` | Three places to put the reason an action is off |
| `entry.html` | The account menu with and without a module |
| `no-access.html` | No access, with the gutter ball (chosen) or plain |
| `error-pages.html` | The gutter ball on the public 404 and 500 pages |
| `dash-*.html` (ten files) | Later home pages and dashboards. **Ideas only: not built in #293 and not part of v1.5.0** |

### Phase 2 notes

Proved in a throwaway Blazor app on .NET 10, 2026-11-30:

1. **Two status-page branches alone give a blank 404**, for the portal and for the public not-found page. Implicit routing runs first, so the re-run never reaches a new endpoint. An explicit `UseRouting()` after the status pages fixes both.
2. A forbidden page, an unknown address, an unregistered page and an address that looks like a file all answer 403 with the no-access page in the portal layout, whatever the letter case.
3. A refused link inside the portal shows the same page with no full load, and the address is kept.
4. Back after sign-out goes to login.
5. A refused POST answers 400 with an empty body: still refused, only without the page.
6. `HeadContent` in a layout is not safe for `noindex`: a page's own `HeadContent` replaces it, and the interactive `HeadOutlet` can drop static content. So the tag goes in `App.razor` and the header does the real work.
7. The drawer must become visible at once when it opens. A `visibility` transition on the way in leaves it hidden when the script moves focus, so focus stays on the menu button (found in the mockup). Transition `visibility` only on the way out.

Found while proving the code in a clone of this branch, 2026-11-30:

8. `Program.cs` calls one method, `MapManagementPortal(pages)`, for both the lock and the refusal of unknown addresses. Apart, losing the lock would go unnoticed, since every page also declares its own policy. Together, losing it fails Playwright, and does not compile (`pages` goes unused).
9. The public site hides the account menu on a phone, so #293's entry point would not exist there. The link is also in the phone's navigation menu. **Departure from #293's "the account menu shows Management", for phones only.**
10. `ApiExecutor` gives a 403 and a 5xx the same generic error, so Home shows both as "Could not check".

11. The pipeline test builds its host with `CreateEmptyBuilder`. `Neba.Website.Tests` builds against the website and the API, so either one's `appsettings` can land in its output folder, by build order. The API's Development file allows only `localhost`, and a host that read it answered 400 to `127.0.0.1`. The test passes with either file.

State of the proof:

- Website unit, bUnit and pipeline tests: 3,148 pass. Jest: 602 pass. Phase 1 tests pass. Debug and Release build with no warning of ours.
- Playwright, whole suite, three browsers: 1,500 pass, 18 skipped, 3 fail, all on mobile-safari: `CreateUser.spec.ts` "shows an error alert and stays on the page when creation fails", `HallOfFame.spec.ts` "filters inductees by name", `HallOfFamePoints.spec.ts` "filters by name without a round trip". **They fail on the unchanged branch too** (the two Hall of Fame tests, 40 runs each: 35 of 80 fail there, 37 of 80 with the changes). Retry them; do not chase them in #293. The whole suite ran before the lock and the refusal became one call; the portal's 60 tests ran again after.
- Found while implementing, 2026-12-01: the whole suite at commit 11 failed one `Users` test and one `TournamentDetail` sponsor test instead of the three above. The sponsor test then passed 10 of 10 fresh runs. `Users` tests also fail on the branch as it was before this work (2 of 3 runs of the two files).
- Fixed after commit 14: the three mobile-safari tests above. The Hall of Fame tests typed before the search box showed; Create User shared a mock failure override with other tests. Then fixed the rest of the same kind across the suite, mostly with `useMockLock` (`tests/e2e/mock-lock.ts`).
- Each lock was removed on purpose and a test failed: `UseRouting`, `MapManagementPortal`, `UseManagementPortalStatusPages`, the lock itself, and an API endpoint using the portal policy.
- Checked by eye at 1280, 820 and 390 px. **Not checked:** a screen reader, Firefox, and the portal with a real sign-in and token refresh (the tests use the Development sign-in).
- `dotnet format` finds nothing to change. The mutation tools were not run.


### Code: gutter ball

The shared image for error pages.

`src/Neba.Website.Server/Components/GutterBall.razor` (new)

```razor
@* Drawn above the message on error pages. It carries no information, so screen readers skip it. *@
<svg class="gutter-ball" viewBox="0 0 560 104" aria-hidden="true" focusable="false">
    <rect class="lane" width="560" height="60" y="10" />
    <path class="boards" d="M0 22H560M0 34H560M0 46H560M0 58H560" />
    <path class="arrows" d="M190 18l12 3.5-12 3.5zM212 29l12 3.5-12 3.5zM234 40l12 3.5-12 3.5zM212 51l12 3.5-12 3.5zM190 62l12 3.5-12 3.5z" />
    <rect class="gutter" width="560" height="22" y="74" />
    <circle class="ball" cx="372" cy="85" r="11" />
    <g class="pins">
        <circle cx="500" cy="40" r="4.5" />
        <circle cx="514" cy="32" r="4.5" />
        <circle cx="514" cy="48" r="4.5" />
        <circle cx="528" cy="24" r="4.5" />
        <circle cx="528" cy="40" r="4.5" />
        <circle cx="528" cy="56" r="4.5" />
        <circle cx="542" cy="17" r="4.5" />
        <circle cx="542" cy="32" r="4.5" />
        <circle cx="542" cy="48" r="4.5" />
        <circle cx="542" cy="63" r="4.5" />
    </g>
</svg>
```

`src/Neba.Website.Server/Components/GutterBall.razor.css` (new)

```css
.gutter-ball {
    display: block;
    width: 100%;
    max-width: 560px;
    height: auto;
}

.lane {
    fill: #f3e6c8;
}

.boards {
    stroke: #e3d0a0;
}

.arrows {
    fill: var(--neba-gold-deep);
}

.gutter {
    fill: #cfd5e1;
}

.ball {
    fill: var(--neba-blue-brand);
}

.pins circle {
    fill: #fff;
    stroke: var(--neba-accent-red);
    stroke-width: 1.5;
}
```

`src/Neba.Website.Server/Pages/NotFound.razor` (edit)

```diff
diff --git a/src/Neba.Website.Server/Pages/NotFound.razor b/src/Neba.Website.Server/Pages/NotFound.razor
index 62713585..9a7220aa 100644
--- a/src/Neba.Website.Server/Pages/NotFound.razor
+++ b/src/Neba.Website.Server/Pages/NotFound.razor
@@ -9,15 +9,9 @@
 
 <div class="flex flex-col items-center justify-center py-16 px-4">
     <div class="text-center max-w-2xl">
-        <!-- 404 Icon/Illustration -->
+        <!-- 404 Illustration -->
         <div class="mb-8">
-            <div class="inline-flex items-center justify-center w-32 h-32 rounded-full bg-[var(--neba-blue-100)] mb-4">
-                <svg class="w-16 h-16 text-[var(--neba-blue-700)]" fill="none" stroke="currentColor"
-                     viewBox="0 0 24 24">
-                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
-                          d="M9.172 16.172a4 4 0 015.656 0M9 10h.01M15 10h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
-                </svg>
-            </div>
+            <div class="flex justify-center mb-4"><GutterBall /></div>
             <div class="text-8xl font-bold text-[var(--neba-blue-300)] mb-2">404</div>
         </div>
 
```

`src/Neba.Website.Server/Pages/Error.razor` (edit)

```diff
diff --git a/src/Neba.Website.Server/Pages/Error.razor b/src/Neba.Website.Server/Pages/Error.razor
index ce551364..415c4f7b 100644
--- a/src/Neba.Website.Server/Pages/Error.razor
+++ b/src/Neba.Website.Server/Pages/Error.razor
@@ -9,13 +9,9 @@
 
 <div class="flex flex-col items-center justify-center py-16 px-4">
     <div class="text-center max-w-2xl">
-        <!-- Error Icon -->
+        <!-- Error Illustration -->
         <div class="mb-8">
-            <div class="inline-flex items-center justify-center w-32 h-32 rounded-full bg-[rgba(204,8,10,0.1)] mb-4">
-                <svg class="w-16 h-16 text-[var(--neba-accent-red)]" fill="none" stroke="currentColor" viewBox="0 0 24 24">
-                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z"/>
-                </svg>
-            </div>
+            <div class="flex justify-center mb-4"><GutterBall /></div>
             @if (Code.HasValue)
             {
                 <div class="text-8xl font-bold text-[rgba(204,8,10,0.3)] mb-2">@Code</div>
```


### Code: modules

The list, its groups, the names the parts share, and the types a module needs to fill a line on Home. The sample modules come along because the catalog names them; their pages come in "Code: samples". The interface member is `Owner` because CA1716 refuses `Module`. `WaitingWork` is public because a component parameter cannot use an internal type.

`src/Neba.Website.Server/Management/ManagementGroups.cs` (new)

```csharp
namespace Neba.Website.Server.Management;

/// <summary>
/// The sidebar's group names. Placeholders: ask the product owner for the names before adding the first real module.
/// </summary>
internal static class ManagementGroups
{
    public const string People = "People";

    public const string Tax = "Tax";
}
```

`src/Neba.Website.Server/Management/ManagementModule.cs` (new)

```csharp
using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management;

/// <summary>
/// One module of the Management Portal: its place in the sidebar, the addresses it owns and the permission that opens it.
/// </summary>
internal sealed record ManagementModule
{
    public required string Name { get; init; }

    /// <summary>One of <see cref="ManagementGroups"/>.</summary>
    public required string Group { get; init; }

    /// <summary>The module's first page. It owns this address and every address below it.</summary>
    public required string Route { get; init; }

    /// <summary>A Material Symbols name.</summary>
    public required string Icon { get; init; }

    /// <summary>The module's view permission. Actions inside the module check their own permission as well.</summary>
    public required Permissions Permission { get; init; }

    public bool Owns(string route)
        => route.Equals(Route, StringComparison.OrdinalIgnoreCase)
            || route.StartsWith(Route + "/", StringComparison.OrdinalIgnoreCase);
}
```

`src/Neba.Website.Server/Management/ManagementModuleCatalog.cs` (new)

```csharp
using System.Security.Claims;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management.Samples;

namespace Neba.Website.Server.Management;

/// <summary>
/// The registered modules. The sidebar, Home, the portal policy and the lock on every portal page all read this list.
/// </summary>
internal sealed class ManagementModuleCatalog(IReadOnlyCollection<ManagementModule> modules)
{
    // Every real module goes here. Anything under /management that no module owns is refused.
    private static readonly IReadOnlyCollection<ManagementModule> Registered = [];

    public IReadOnlyCollection<ManagementModule> Modules => modules;

    public static ManagementModuleCatalog For(IHostEnvironment environment)
        => new(environment.IsDevelopment() ? [.. Registered, .. SampleModules.All] : Registered);

    public IReadOnlyCollection<ManagementModule> VisibleTo(ClaimsPrincipal user)
        => [.. modules.Where(module => user.HasAnyPermission([module.Permission]))];

    /// <summary>The module that owns <paramref name="route"/>, or null. The longest match wins.</summary>
    public ManagementModule? FindOwner(string route)
        => modules.Where(module => module.Owns(route)).MaxBy(module => module.Route.Length);
}
```

`src/Neba.Website.Server/Management/ManagementPortal.cs` (new)

```csharp
namespace Neba.Website.Server.Management;

/// <summary>
/// The names the portal's parts share.
/// </summary>
internal static class ManagementPortal
{
    public const string HomeRoute = "/management";

    public const string NoAccessRoute = "/management/no-access";

    public const string ContactEmail = "website@bowlneba.com";

    /// <summary>
    /// Passes for a signed-in person who may open at least one module. Guards Home and the account menu link alone, and
    /// only on the website: an API endpoint guarded by it would let one module's holder into every other.
    /// </summary>
    public const string AccessPolicy = "CanAccessManagementPortal";

    /// <summary>Passes for nobody. Guards every portal address that no module owns.</summary>
    public const string RefuseAllPolicy = "ManagementPortalRefuseAll";

    public static bool Contains(PathString path) => path.StartsWithSegments(HomeRoute, StringComparison.OrdinalIgnoreCase);
}
```

`src/Neba.Website.Server/Management/WaitingWork.cs` (new)

```csharp
namespace Neba.Website.Server.Management;

/// <summary>
/// One line on Home: how many, of what, and where to do it. It never carries a name or an amount.
/// </summary>
/// <param name="Count">How many are waiting. Home hides a line whose count is zero.</param>
/// <param name="Singular">The text for one, after the count: "address needs verification".</param>
/// <param name="Plural">The text for the rest. Both are written out because the verb changes with the noun, which
/// Humanizer does not do.</param>
/// <param name="Href">The list that shows these items, already filtered.</param>
public sealed record WaitingWork(int Count, string Singular, string Plural, string Href)
{
    /// <summary>The text that goes with the count.</summary>
    public string Text => Count == 1 ? Singular : Plural;
}
```

`src/Neba.Website.Server/Management/IWaitingWorkSource.cs` (new)

```csharp
using ErrorOr;

namespace Neba.Website.Server.Management;

/// <summary>
/// A module's lines on Home. One per module at most, registered as a scoped service.
/// </summary>
internal interface IWaitingWorkSource
{
    /// <summary>The module these lines belong to. Home asks only when the person may open it.</summary>
    ManagementModule Owner { get; }

    Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken);
}
```

`src/Neba.Website.Server/Management/Samples/SampleModules.cs` (new)

```csharp
using ErrorOr;

using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Samples;

/// <summary>
/// Development-only modules that stand in until the first real one. They borrow existing permissions, so a local Admin
/// or Webmaster can open the portal. #303 removes this folder.
/// </summary>
internal static class SampleModules
{
    public const string PeopleRoute = "/management/samples/people";

    public const string TaxRoute = "/management/samples/tax";

    public const string PeoplePolicy = "Permission:System.GetUsers";

    public const string TaxPolicy = "Permission:BackgroundJobs.ViewDashboard";

    public static readonly ManagementModule People = new()
    {
        Name = "Sample people",
        Group = ManagementGroups.People,
        Route = PeopleRoute,
        Icon = "home_pin",
        Permission = Permissions.GetUsers,
    };

    public static readonly ManagementModule Tax = new()
    {
        Name = "Sample tax",
        Group = ManagementGroups.Tax,
        Route = TaxRoute,
        Icon = "receipt_long",
        Permission = Permissions.ViewBackgroundJobsDashboard,
    };

    public static readonly IReadOnlyCollection<ManagementModule> All = [People, Tax];
}

/// <summary>One invented person.</summary>
internal sealed record SamplePerson(int Id, string Name, string City, string State, bool IsVerified, string Note)
{
    public static readonly IReadOnlyList<SamplePerson> All =
    [
        new(1, "Pell, Marcus", "Woburn", "MA", false, "Never checked"),
        new(2, "Ruiz, Dana", "Pawtucket", "RI", false, "Partial match"),
        new(3, "Okafor, Ben", "Groton", "CT", true, "Checked November 3"),
        new(4, "Lindqvist, Sara", "Nashua", "NH", false, "Never checked"),
        new(5, "Tran, Kevin", "Saco", "ME", true, "Checked November 9"),
        new(6, "Haddad, Nora", "Worcester", "MA", true, "Checked November 12"),
    ];
}

internal sealed class SamplePeopleWork : IWaitingWorkSource
{
    public ManagementModule Owner => SampleModules.People;

    public Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        IReadOnlyCollection<WaitingWork> lines =
        [
            new(
                SamplePerson.All.Count(person => !person.IsVerified),
                "sample person needs verification",
                "sample people need verification",
                SampleModules.PeopleRoute + "?status=unverified"),
        ];

        return Task.FromResult(lines.ToErrorOr());
    }
}

internal sealed class SampleTaxWork : IWaitingWorkSource
{
    public ManagementModule Owner => SampleModules.Tax;

    public Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        IReadOnlyCollection<WaitingWork> lines =
        [
            new(1, "sample thing keeps the year from being ready", "sample things keep the year from being ready", SampleModules.TaxRoute),
            new(0, "sample match failed", "sample matches failed", SampleModules.TaxRoute),
        ];

        return Task.FromResult(lines.ToErrorOr());
    }
}
```

`tests/Neba.TestFactory/Management/ManagementModuleFactory.cs` (new)

```csharp
using Bogus;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management;

namespace Neba.TestFactory.Management;

internal static class ManagementModuleFactory
{
    public const string ValidName = "Addresses";
    public const string ValidGroup = "People";
    public const string ValidRoute = "/management/addresses";
    public const string ValidIcon = "home_pin";
    public static readonly Permissions ValidPermission = Permissions.GetUsers;

    public static ManagementModule Create(
        string? name = null,
        string? group = null,
        string? route = null,
        string? icon = null,
        Permissions? permission = null)
        => new()
        {
            Name = name ?? ValidName,
            Group = group ?? ValidGroup,
            Route = route ?? ValidRoute,
            Icon = icon ?? ValidIcon,
            Permission = permission ?? ValidPermission,
        };

    public static IReadOnlyCollection<ManagementModule> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<ManagementModule>()
            .CustomInstantiator(f => Create(
                name: f.Commerce.Department(1),
                route: $"/management/{f.Lorem.Slug()}-{f.UniqueIndex}",
                permission: f.PickRandom<Permissions>(Permissions.List)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
```

`tests/Neba.TestFactory/Management/WaitingWorkFactory.cs` (new)

```csharp
using Bogus;

using Neba.Website.Server.Management;

namespace Neba.TestFactory.Management;

internal static class WaitingWorkFactory
{
    public const int ValidCount = 12;
    public const string ValidSingular = "address needs verification";
    public const string ValidPlural = "addresses need verification";
    public const string ValidHref = "/management/addresses?status=unverified";

    public static WaitingWork Create(int? count = null, string? singular = null, string? plural = null, string? href = null)
        => new(count ?? ValidCount, singular ?? ValidSingular, plural ?? ValidPlural, href ?? ValidHref);

    public static IReadOnlyCollection<WaitingWork> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<WaitingWork>()
            .CustomInstantiator(f => Create(
                count: f.Random.Int(1, 99),
                singular: $"{f.Lorem.Word()} is waiting",
                plural: $"{f.Lorem.Word()} are waiting",
                href: $"/management/{f.Lorem.Slug()}"));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
```

`tests/Neba.Website.Tests/Management/ManagementModuleCatalogTests.cs` (new)

```csharp
using System.Security.Claims;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.ManagementModuleCatalog")]
public sealed class ManagementModuleCatalogTests
{
    private static readonly ManagementModule People = ManagementModuleFactory.Create(
        name: "People", route: "/management/people", permission: Permissions.GetUsers);

    private static readonly ManagementModule Tax = ManagementModuleFactory.Create(
        name: "Tax", route: "/management/tax", permission: Permissions.ViewBackgroundJobsDashboard);

    private static readonly ManagementModuleCatalog Catalog = new([People, Tax]);

    private static ClaimsPrincipal User(params Permissions[] permissions)
        => new(new ClaimsIdentity(permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)), "Test"));

    [Fact(DisplayName = "A person with no module permission should see no module")]
    public void VisibleTo_ShouldReturnNothing_WhenPersonHasNoModulePermission()
    {
        // Arrange
        var user = User(Permissions.CreateArticle, Permissions.EditTournament);

        // Act
        var modules = Catalog.VisibleTo(user);

        // Assert
        modules.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A person with one module's permission should see that module only")]
    public void VisibleTo_ShouldReturnOneModule_WhenPersonHasOnePermission()
    {
        // Arrange
        var user = User(Permissions.ViewBackgroundJobsDashboard);

        // Act
        var modules = Catalog.VisibleTo(user);

        // Assert
        modules.ShouldBe([Tax]);
    }

    [Fact(DisplayName = "A person with every module's permission should see every module")]
    public void VisibleTo_ShouldReturnEveryModule_WhenPersonHasEveryPermission()
    {
        // Arrange
        var user = User(Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);

        // Act
        var modules = Catalog.VisibleTo(user);

        // Assert
        modules.ShouldBe([People, Tax]);
    }

    [Theory(DisplayName = "A module should own its address and every address below it")]
    [InlineData("/management/tax", true, TestDisplayName = "Its own address")]
    [InlineData("/Management/Tax", true, TestDisplayName = "Another letter case")]
    [InlineData("/management/tax/{Id}", true, TestDisplayName = "An address below it")]
    [InlineData("/management/taxes", false, TestDisplayName = "An address that only starts with the same letters")]
    [InlineData("/management", false, TestDisplayName = "The address above it")]
    public void Owns_ShouldMatchAddressAndBelow(string route, bool expected)
    {
        // Arrange
        // Act
        var owns = Tax.Owns(route);

        // Assert
        owns.ShouldBe(expected);
    }

    [Fact(DisplayName = "FindOwner should choose the longest match")]
    public void FindOwner_ShouldChooseLongestMatch()
    {
        // Arrange
        var filing = ManagementModuleFactory.Create(name: "Filing", route: "/management/tax/filing");
        var catalog = new ManagementModuleCatalog([Tax, filing]);

        // Act
        var owner = catalog.FindOwner("/management/tax/filing/{Year}");

        // Assert
        owner.ShouldBe(filing);
    }

    [Fact(DisplayName = "FindOwner should return null for an address no module owns")]
    public void FindOwner_ShouldReturnNull_WhenNoModuleOwnsAddress()
    {
        // Arrange
        // Act
        var owner = Catalog.FindOwner("/management/other");

        // Assert
        owner.ShouldBeNull();
    }

    [Theory(DisplayName = "The sample modules should exist in Development only")]
    [InlineData("Development", true)]
    [InlineData("Staging", false)]
    [InlineData("Production", false)]
    [InlineData("Testing", false)]
    public void For_ShouldIncludeSamples_InDevelopmentOnly(string environmentName, bool expected)
    {
        // Arrange
        IHostEnvironment environment = new HostingEnvironment { EnvironmentName = environmentName };

        // Act
        var catalog = ManagementModuleCatalog.For(environment);

        // Assert
        catalog.Modules.Any(module => module.Route.Contains("/samples/", StringComparison.Ordinal)).ShouldBe(expected);
    }

    [Fact(DisplayName = "Every module should live under /management and have a name, a group and an icon of its own address")]
    public void Modules_ShouldBeComplete()
    {
        // Arrange
        var modules = ManagementModuleCatalog.For(new HostingEnvironment { EnvironmentName = Environments.Development }).Modules;

        // Act
        var incomplete = modules.Where(module =>
            !module.Route.StartsWith(ManagementPortal.HomeRoute + "/", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(module.Name)
            || string.IsNullOrWhiteSpace(module.Group)
            || string.IsNullOrWhiteSpace(module.Icon));

        // Assert
        incomplete.ShouldBeEmpty();
        modules.Select(module => module.Route).ShouldBeUnique();
    }
}
```


### Code: login cancel



`src/Neba.Website.Server/Account/Login/Login.razor` (edit)

```diff
diff --git a/src/Neba.Website.Server/Account/Login/Login.razor b/src/Neba.Website.Server/Account/Login/Login.razor
index 7dbb6587..b880e38a 100644
--- a/src/Neba.Website.Server/Account/Login/Login.razor
+++ b/src/Neba.Website.Server/Account/Login/Login.razor
@@ -56,9 +56,9 @@
                     <button type="submit" class="neba-btn neba-btn-primary w-full justify-center" disabled="@_isSubmitting">
                         @(_isSubmitting ? "Logging in…" : "Log in")
                     </button>
-                    <button type="button" class="neba-btn neba-btn-secondary w-full justify-center" @onclick="HandleCancel" disabled="@_isSubmitting">
+                    <a href="@ReturnUrlValidator.GetCancelUrl(ReturnUrl)" class="neba-btn neba-btn-secondary w-full justify-center" data-enhance-nav="false">
                         Cancel
-                    </button>
+                    </a>
                 </div>
             </EditForm>
         </div>
@@ -136,9 +136,4 @@
 
         Nav.NavigateTo(ReturnUrlValidator.GetSafeReturnUrl(ReturnUrl), forceLoad: true);
     }
-
-    private void HandleCancel()
-    {
-        Nav.NavigateTo(ReturnUrlValidator.GetSafeReturnUrl(ReturnUrl), forceLoad: true);
-    }
 }
```

`src/Neba.Website.Server/Account/ReturnUrlValidator.cs` (edit)

```diff
diff --git a/src/Neba.Website.Server/Account/ReturnUrlValidator.cs b/src/Neba.Website.Server/Account/ReturnUrlValidator.cs
index 98708939..96827f2e 100644
--- a/src/Neba.Website.Server/Account/ReturnUrlValidator.cs
+++ b/src/Neba.Website.Server/Account/ReturnUrlValidator.cs
@@ -1,3 +1,5 @@
+using Neba.Website.Server.Management;
+
 namespace Neba.Website.Server.Account;
 
 internal static class ReturnUrlValidator
@@ -14,4 +16,16 @@ internal static class ReturnUrlValidator
             ? returnUrl
             : "/";
     }
+
+    // Where Cancel on the login page goes. An address that needs sign-in would send the person straight back to login.
+    public static string GetCancelUrl(string? returnUrl)
+    {
+        var safeUrl = GetSafeReturnUrl(returnUrl);
+        var pathEnd = safeUrl.IndexOfAny(['?', '#']);
+        var path = new PathString(pathEnd < 0 ? safeUrl : safeUrl[..pathEnd]);
+
+        return ManagementPortal.Contains(path) || path.StartsWithSegments("/account", StringComparison.OrdinalIgnoreCase)
+            ? "/"
+            : safeUrl;
+    }
 }
\ No newline at end of file
```

`tests/Neba.Website.Tests/Account/Login/LoginTests.cs` (edit)

```diff
diff --git a/tests/Neba.Website.Tests/Account/Login/LoginTests.cs b/tests/Neba.Website.Tests/Account/Login/LoginTests.cs
index 561e92a2..a8bbbdf1 100644
--- a/tests/Neba.Website.Tests/Account/Login/LoginTests.cs
+++ b/tests/Neba.Website.Tests/Account/Login/LoginTests.cs
@@ -151,18 +151,18 @@ public sealed class LoginTests : IDisposable
         nav.Uri.ShouldEndWith("/");
     }
 
-    [Fact(DisplayName = "Should navigate to the safe return URL when Cancel is clicked")]
-    public void Click_ShouldNavigateToSafeReturnUrl_WhenCancelIsClicked()
+    [Theory(DisplayName = "Cancel should be a link, since the page has no circuit to handle a click")]
+    [InlineData("", "/")]
+    [InlineData("?ReturnUrl=%2Ftournaments", "/tournaments")]
+    [InlineData("?ReturnUrl=%2Fmanagement", "/")]
+    public void Render_ShouldLinkCancel(string queryString, string expected)
     {
         // Arrange
-        var cut = RenderLogin();
-
         // Act
-        cut.Find("button.neba-btn-secondary").Click();
+        var cut = RenderLogin(queryString: queryString);
 
         // Assert
-        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
-        nav.Uri.ShouldEndWith("/");
+        cut.Find("a.neba-btn-secondary").GetAttribute("href").ShouldBe(expected);
     }
 
     [Fact(DisplayName = "Should show the password-set confirmation when passwordSet=1 is present")]
```

`tests/Neba.Website.Tests/Account/ReturnUrlValidatorTests.cs` (edit)

```diff
diff --git a/tests/Neba.Website.Tests/Account/ReturnUrlValidatorTests.cs b/tests/Neba.Website.Tests/Account/ReturnUrlValidatorTests.cs
index 8f3b87a7..949589f6 100644
--- a/tests/Neba.Website.Tests/Account/ReturnUrlValidatorTests.cs
+++ b/tests/Neba.Website.Tests/Account/ReturnUrlValidatorTests.cs
@@ -40,4 +40,25 @@ public sealed class ReturnUrlValidatorTests
         // Assert
         result.ShouldBe(input);
     }
+
+    [Theory(DisplayName = "Cancel should keep a public address, and leave one that needs sign-in")]
+    [InlineData("/tournaments", "/tournaments")]
+    [InlineData("/tournaments/2026?season=1", "/tournaments/2026?season=1")]
+    [InlineData("/management", "/")]
+    [InlineData("/management/filing?year=2026", "/")]
+    [InlineData("/management?x=1", "/")]
+    [InlineData("/Management/filing", "/")]
+    [InlineData("/account/change-password", "/")]
+    [InlineData("/management-team", "/management-team")]
+    [InlineData("https://evil.com", "/")]
+    [InlineData(null, "/")]
+    public void GetCancelUrl_ShouldLeaveAddressThatNeedsSignIn(string? input, string expected)
+    {
+        // Arrange
+        // Act
+        var result = ReturnUrlValidator.GetCancelUrl(input);
+
+        // Assert
+        result.ShouldBe(expected);
+    }
 }
\ No newline at end of file
```


### Code: waiting work

Loads one module's lines with a limit of 10 seconds, and shows them.

`src/Neba.Website.Server/Management/WaitingWorkGroup.cs` (new)

```csharp
namespace Neba.Website.Server.Management;

/// <summary>How far Home has got with one module's waiting work.</summary>
public enum WaitingWorkStatus
{
    /// <summary>Asked, with no answer yet.</summary>
    Loading,

    /// <summary>Answered. There may be no lines.</summary>
    Loaded,

    /// <summary>Could not be checked. Work may be waiting.</summary>
    Failed,
}

/// <summary>
/// What Home knows about one module's waiting work. Public because it is a component parameter.
/// </summary>
public sealed class WaitingWorkGroup
{
    internal WaitingWorkGroup(IWaitingWorkSource source) => Source = source;

    internal IWaitingWorkSource Source { get; }

    /// <summary>The module's name, for its heading.</summary>
    public string ModuleName => Source.Owner.Name;

    /// <summary>Whether the lines can be trusted.</summary>
    public WaitingWorkStatus Status { get; private set; }

    /// <summary>The lines that have something waiting.</summary>
    public IReadOnlyCollection<WaitingWork> Lines { get; private set; } = [];

    internal void MarkLoading() => Set(WaitingWorkStatus.Loading, []);

    internal void MarkLoaded(IReadOnlyCollection<WaitingWork> lines)
        => Set(WaitingWorkStatus.Loaded, [.. lines.Where(line => line.Count > 0)]);

    internal void MarkFailed() => Set(WaitingWorkStatus.Failed, []);

    private void Set(WaitingWorkStatus status, IReadOnlyCollection<WaitingWork> lines)
    {
        Status = status;
        Lines = lines;
    }
}
```

`src/Neba.Website.Server/Management/WaitingWorkLoader.cs` (new)

```csharp
namespace Neba.Website.Server.Management;

/// <summary>
/// Asks one module for its waiting work, and gives up after <see cref="Limit"/>.
/// </summary>
internal sealed class WaitingWorkLoader(TimeProvider timeProvider, ILogger<WaitingWorkLoader> logger)
{
    internal static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    public async Task LoadAsync(WaitingWorkGroup group, CancellationToken cancellationToken)
    {
        group.MarkLoading();

        using var timeout = new CancellationTokenSource(Limit, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        try
        {
            // WaitAsync as well as the token: a source that ignores the token must not hold up Home.
            var result = await group.Source.GetAsync(linked.Token).WaitAsync(linked.Token);

            if (result.IsError)
            {
                logger.LogWaitingWorkFailed(group.ModuleName, result.FirstError.Code);
                group.MarkFailed();
                return;
            }

            group.MarkLoaded(result.Value);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException ex)
        {
            logger.LogWaitingWorkTimedOut(ex, group.ModuleName);
            group.MarkFailed();
        }
#pragma warning disable CA1031 // One module's failure must not break Home for the others.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogWaitingWorkThrew(ex, group.ModuleName);
            group.MarkFailed();
        }
    }
}

internal static partial class WaitingWorkLoaderLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not check the waiting work of {ModuleName}: {ErrorCode}")]
    public static partial void LogWaitingWorkFailed(this ILogger<WaitingWorkLoader> logger, string moduleName, string errorCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Checking the waiting work of {ModuleName} took too long.")]
    public static partial void LogWaitingWorkTimedOut(this ILogger<WaitingWorkLoader> logger, Exception exception, string moduleName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Checking the waiting work of {ModuleName} failed unexpectedly.")]
    public static partial void LogWaitingWorkThrew(this ILogger<WaitingWorkLoader> logger, Exception exception, string moduleName);
}
```

`src/Neba.Website.Server/Management/WaitingWorkList.razor` (new)

```razor
@if (NothingWaiting)
{
    <div class="neba-card work-empty">
        <h2>Nothing is waiting</h2>
        <p>New work shows here when there is some.</p>
    </div>
}
else
{
    <div class="work" aria-live="polite" aria-busy="@(IsLoading ? "true" : "false")">
        @foreach (var group in Groups.Where(HasSomethingToShow))
        {
            <section class="work-module" @key="group">
                <h2>@group.ModuleName</h2>
                <div>
                    @if (group.Status == WaitingWorkStatus.Loading)
                    {
                        <div class="work-line" role="status" aria-label="@($"Checking {group.ModuleName}")">
                            <span class="neba-skeleton work-skeleton-count"></span>
                            <span class="neba-skeleton work-skeleton-text"></span>
                        </div>
                    }
                    else if (group.Status == WaitingWorkStatus.Failed)
                    {
                        <div class="work-failed">
                            <span class="material-symbols-outlined" aria-hidden="true">warning</span>
                            <span>Could not check @group.ModuleName</span>
                            <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="() => OnRetry.InvokeAsync(group)">
                                Try again
                            </button>
                        </div>
                    }
                    else
                    {
                        @foreach (var line in group.Lines)
                        {
                            <a class="work-line" href="@line.Href">
                                <span class="work-count">@line.Count</span>
                                <span>@line.Text</span>
                                <span class="material-symbols-outlined" aria-hidden="true">chevron_right</span>
                            </a>
                        }
                    }
                </div>
            </section>
        }
    </div>
}

@code {
    /// <summary>One group for each module the person may open.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyCollection<WaitingWorkGroup> Groups { get; set; } = [];

    /// <summary>Raised with the group whose count should be asked for again.</summary>
    [Parameter]
    public EventCallback<WaitingWorkGroup> OnRetry { get; set; }

    private bool IsLoading => Groups.Any(group => group.Status == WaitingWorkStatus.Loading);

    // Only when every count arrived. A failed or pending count may still hold work.
    private bool NothingWaiting => !Groups.Any(HasSomethingToShow);

    private static bool HasSomethingToShow(WaitingWorkGroup group)
        => group.Status != WaitingWorkStatus.Loaded || group.Lines.Count > 0;
}
```

`src/Neba.Website.Server/Management/WaitingWorkList.razor.css` (new)

```css
.work-module {
    display: grid;
    grid-template-columns: 220px 1fr;
    padding: 0.25rem 0;
    border-top: 1px solid var(--neba-border);
}

/* The page header's own line is right above. */
.work-module:first-child {
    border-top: 0;
}

.work-module:last-child {
    border-bottom: 1px solid var(--neba-border);
}

.work-module h2 {
    margin: 0;
    padding: 0.7rem 0;
    font: 700 0.9375rem/1.2 var(--neba-font-display);
}

.work-line {
    display: grid;
    grid-template-columns: 4rem 1fr 1.5rem;
    gap: 0.875rem;
    align-items: center;
    padding: 0.5625rem 0.75rem;
    border-radius: var(--neba-radius);
    color: inherit;
    text-decoration: none;
}

a.work-line:hover {
    background: var(--neba-surface-high);
}

a.work-line:focus-visible {
    outline: 2px solid var(--neba-blue-500);
    outline-offset: 2px;
}

.work-count {
    text-align: right;
    font: 800 1.25rem/1 var(--neba-font-display);
    font-variant-numeric: tabular-nums;
}

.work-line .material-symbols-outlined {
    font-size: 1.25rem;
    color: var(--neba-text-muted);
}

.work-failed {
    display: flex;
    flex-wrap: wrap;
    gap: 0.75rem;
    align-items: center;
    padding: 0.5625rem 0.75rem;
}

.work-failed .material-symbols-outlined {
    font-size: 1.25rem;
    color: var(--neba-warning);
}

.work-skeleton-count {
    width: 2.25rem;
    height: 1rem;
    margin-left: auto;
}

.work-skeleton-text {
    width: 60%;
    height: 1rem;
}

.work-empty {
    padding: 2.75rem 1rem;
    text-align: center;
}

.work-empty h2 {
    margin: 0 0 0.375rem;
    font: 700 1.0625rem/1.2 var(--neba-font-display);
}

.work-empty p {
    margin: 0;
    color: var(--neba-text-muted);
}

@media (max-width: 700px) {
    .work-module {
        grid-template-columns: 1fr;
    }

    .work-module h2 {
        padding: 0.75rem 0 0;
    }

    .work-line {
        grid-template-columns: 2.5rem 1fr 1.25rem;
        padding: 0.5625rem 0;
    }
}
```

`tests/Neba.TestFactory/Management/WaitingWorkGroupFactory.cs` (new)

```csharp
using ErrorOr;

using Neba.Website.Server.Management;

namespace Neba.TestFactory.Management;

internal static class WaitingWorkGroupFactory
{
    public const WaitingWorkStatus ValidStatus = WaitingWorkStatus.Loaded;

    public static WaitingWorkGroup Create(
        string? moduleName = null,
        WaitingWorkStatus? status = null,
        IReadOnlyCollection<WaitingWork>? lines = null)
    {
        var group = new WaitingWorkGroup(CreateSource(
            module: ManagementModuleFactory.Create(name: moduleName),
            lines: lines));

        switch (status ?? ValidStatus)
        {
            case WaitingWorkStatus.Loaded:
                group.MarkLoaded(lines ?? [WaitingWorkFactory.Create()]);
                break;
            case WaitingWorkStatus.Failed:
                group.MarkFailed();
                break;
            default:
                group.MarkLoading();
                break;
        }

        return group;
    }

    /// <summary>A source that answers with <paramref name="lines"/>, or does what <paramref name="answer"/> does.</summary>
    public static IWaitingWorkSource CreateSource(
        ManagementModule? module = null,
        IReadOnlyCollection<WaitingWork>? lines = null,
        Func<CancellationToken, Task<ErrorOr<IReadOnlyCollection<WaitingWork>>>>? answer = null)
        => new StubSource(
            module ?? ManagementModuleFactory.Create(),
            answer ?? (_ => Task.FromResult((lines ?? [WaitingWorkFactory.Create()]).ToErrorOr())));

    /// <summary>A source that ignores the token and answers only once <paramref name="gate"/> is released.</summary>
    public static IWaitingWorkSource CreateGatedSource(
        SemaphoreSlim gate,
        ManagementModule? module = null,
        IReadOnlyCollection<WaitingWork>? lines = null)
        => CreateSource(module, answer: async _ =>
        {
            await gate.WaitAsync(CancellationToken.None);

            return (lines ?? [WaitingWorkFactory.Create()]).ToErrorOr();
        });

    private sealed class StubSource(
        ManagementModule module,
        Func<CancellationToken, Task<ErrorOr<IReadOnlyCollection<WaitingWork>>>> answer)
        : IWaitingWorkSource
    {
        public ManagementModule Owner => module;

        public Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken) => answer(cancellationToken);
    }
}
```

`tests/Neba.Website.Tests/Management/WaitingWorkLoaderTests.cs` (new)

```csharp
using ErrorOr;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.WaitingWorkLoader")]
public sealed class WaitingWorkLoaderTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly FakeLogger<WaitingWorkLoader> _logger = new();

    private WaitingWorkLoader Loader => new(_time, _logger);

    [Fact(DisplayName = "Should keep the lines that have something waiting")]
    public async Task LoadAsync_ShouldKeepLinesWithWork()
    {
        // Arrange
        var waiting = WaitingWorkFactory.Create(count: 3);
        var group = new WaitingWorkGroup(WaitingWorkGroupFactory.CreateSource(lines: [waiting, WaitingWorkFactory.Create(count: 0)]));

        // Act
        await Loader.LoadAsync(group, TestContext.Current.CancellationToken);

        // Assert
        group.Status.ShouldBe(WaitingWorkStatus.Loaded);
        group.Lines.ShouldBe([waiting]);
    }

    [Fact(DisplayName = "Should mark the group failed when the source returns an error, and log its code only")]
    public async Task LoadAsync_ShouldMarkFailed_WhenSourceReturnsError()
    {
        // Arrange
        var group = new WaitingWorkGroup(WaitingWorkGroupFactory.CreateSource(
            answer: _ => Task.FromResult<ErrorOr<IReadOnlyCollection<WaitingWork>>>(Error.Failure("Addresses.Http", "Secret detail"))));

        // Act
        await Loader.LoadAsync(group, TestContext.Current.CancellationToken);

        // Assert
        group.Status.ShouldBe(WaitingWorkStatus.Failed);
        _logger.LatestRecord.Level.ShouldBe(LogLevel.Warning);
        _logger.LatestRecord.Message.ShouldContain("Addresses.Http");
        _logger.LatestRecord.Message.ShouldNotContain("Secret detail");
    }

    [Fact(DisplayName = "Should mark the group failed and log the exception when the source throws")]
    public async Task LoadAsync_ShouldMarkFailed_WhenSourceThrows()
    {
        // Arrange
        var exception = new InvalidOperationException("boom");
        var group = new WaitingWorkGroup(WaitingWorkGroupFactory.CreateSource(answer: _ => throw exception));

        // Act
        await Loader.LoadAsync(group, TestContext.Current.CancellationToken);

        // Assert
        group.Status.ShouldBe(WaitingWorkStatus.Failed);
        _logger.LatestRecord.Level.ShouldBe(LogLevel.Error);
        _logger.LatestRecord.Exception.ShouldBe(exception);
    }

    [Fact(DisplayName = "Should give up after ten seconds, even on a source that ignores the token")]
    public async Task LoadAsync_ShouldGiveUp_WhenSourceIsTooSlow()
    {
        // Arrange
        using var gate = new SemaphoreSlim(0);
        var group = new WaitingWorkGroup(WaitingWorkGroupFactory.CreateGatedSource(gate));

        // Act
        var loading = Loader.LoadAsync(group, TestContext.Current.CancellationToken);
        _time.Advance(TimeSpan.FromSeconds(9));
        var statusBeforeLimit = group.Status;
        _time.Advance(TimeSpan.FromSeconds(1));
        await loading;

        // Assert
        statusBeforeLimit.ShouldBe(WaitingWorkStatus.Loading);
        group.Status.ShouldBe(WaitingWorkStatus.Failed);
        _logger.LatestRecord.Level.ShouldBe(LogLevel.Warning);
    }

    [Fact(DisplayName = "Should pass cancellation on when the person leaves the page")]
    public async Task LoadAsync_ShouldThrow_WhenCallerCancels()
    {
        // Arrange
        using var left = new CancellationTokenSource();
        using var gate = new SemaphoreSlim(0);
        var group = new WaitingWorkGroup(WaitingWorkGroupFactory.CreateGatedSource(gate));

        // Act
        var load = async () =>
        {
            var loading = Loader.LoadAsync(group, left.Token);
            await left.CancelAsync();
            await loading;
        };

        // Assert
        await load.ShouldThrowAsync<OperationCanceledException>();
        _logger.Collector.Count.ShouldBe(0);
    }

    [Fact(DisplayName = "Should clear the old lines while it asks again")]
    public async Task LoadAsync_ShouldClearOldLines_WhenAskingAgain()
    {
        // Arrange
        using var gate = new SemaphoreSlim(0);
        var group = new WaitingWorkGroup(WaitingWorkGroupFactory.CreateGatedSource(gate, lines: []));
        group.MarkLoaded([WaitingWorkFactory.Create()]);

        // Act
        var loading = Loader.LoadAsync(group, TestContext.Current.CancellationToken);
        var linesWhileLoading = group.Lines;
        gate.Release();
        await loading;

        // Assert
        linesWhileLoading.ShouldBeEmpty();
        group.Status.ShouldBe(WaitingWorkStatus.Loaded);
    }
}
```

`tests/Neba.Website.Tests/Management/WaitingWorkListTests.cs` (new)

```csharp
using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.WaitingWorkList")]
public sealed class WaitingWorkListTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<WaitingWorkList> Render(params WaitingWorkGroup[] groups)
        => _ctx.Render<WaitingWorkList>(parameters => parameters.Add(p => p.Groups, groups));

    [Fact(DisplayName = "Should show each line's count and text, linked to the work")]
    public void Render_ShouldShowLine()
    {
        // Arrange
        var group = WaitingWorkGroupFactory.Create(moduleName: "Addresses", lines:
            [WaitingWorkFactory.Create(count: 12, plural: "addresses need verification", href: "/management/addresses?status=unverified")]);

        // Act
        var cut = Render(group);

        // Assert
        cut.Find("h2").TextContent.ShouldBe("Addresses");
        var link = cut.Find("a.work-line");
        link.GetAttribute("href").ShouldBe("/management/addresses?status=unverified");
        link.TextContent.ShouldContain("12");
        link.TextContent.ShouldContain("addresses need verification");
    }

    [Fact(DisplayName = "Should use the singular text for a count of one")]
    public void Render_ShouldUseSingular_WhenCountIsOne()
    {
        // Arrange
        var group = WaitingWorkGroupFactory.Create(lines: [WaitingWorkFactory.Create(count: 1)]);

        // Act
        var cut = Render(group);

        // Assert
        cut.Find("a.work-line").TextContent.ShouldContain(WaitingWorkFactory.ValidSingular);
    }

    [Fact(DisplayName = "Should hide a module with nothing waiting")]
    public void Render_ShouldHideModule_WhenNothingIsWaitingInIt()
    {
        // Arrange
        var busy = WaitingWorkGroupFactory.Create(moduleName: "Busy");
        var clear = WaitingWorkGroupFactory.Create(moduleName: "Clear", lines: []);

        // Act
        var cut = Render(busy, clear);

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Busy"]);
    }

    [Fact(DisplayName = "Should say nothing is waiting when every count arrived and none has work")]
    public void Render_ShouldSayNothingIsWaiting_WhenEveryCountIsZero()
    {
        // Arrange
        var first = WaitingWorkGroupFactory.Create(lines: []);
        var second = WaitingWorkGroupFactory.Create(lines: []);

        // Act
        var cut = Render(first, second);

        // Assert
        cut.Markup.ShouldContain("Nothing is waiting");
    }

    [Theory(DisplayName = "Should never say nothing is waiting while a count is missing")]
    [InlineData(WaitingWorkStatus.Loading)]
    [InlineData(WaitingWorkStatus.Failed)]
    public void Render_ShouldNotSayNothingIsWaiting_WhenACountIsMissing(WaitingWorkStatus status)
    {
        // Arrange
        var clear = WaitingWorkGroupFactory.Create(lines: []);
        var missing = WaitingWorkGroupFactory.Create(status: status);

        // Act
        var cut = Render(clear, missing);

        // Assert
        cut.Markup.ShouldNotContain("Nothing is waiting");
    }

    [Fact(DisplayName = "Should show a failed count beside the ones that loaded, and ask again on request")]
    public async Task Click_ShouldRaiseRetry_WhenCountFailed()
    {
        // Arrange
        WaitingWorkGroup? retried = null;
        var failed = WaitingWorkGroupFactory.Create(moduleName: "Addresses", status: WaitingWorkStatus.Failed);
        var loaded = WaitingWorkGroupFactory.Create(moduleName: "Pay for work");
        var cut = _ctx.Render<WaitingWorkList>(parameters => parameters
            .Add(p => p.Groups, [failed, loaded])
            .Add(p => p.OnRetry, group => retried = group));

        // Act
        await cut.Find(".work-failed button").ClickAsync(new());

        // Assert
        cut.Markup.ShouldContain("Could not check Addresses");
        cut.FindAll("a.work-line").Count.ShouldBe(1);
        retried.ShouldBe(failed);
    }

    [Theory(DisplayName = "Should mark the list busy only while a count is loading")]
    [InlineData(WaitingWorkStatus.Loading, "true")]
    [InlineData(WaitingWorkStatus.Loaded, "false")]
    [InlineData(WaitingWorkStatus.Failed, "false")]
    public void Render_ShouldMarkBusy_WhileLoading(WaitingWorkStatus status, string expected)
    {
        // Arrange
        var group = WaitingWorkGroupFactory.Create(status: status);

        // Act
        var cut = Render(group);

        // Assert
        cut.Find(".work").GetAttribute("aria-busy").ShouldBe(expected);
    }
}
```


### Code: page parts

Used by every portal page.

`src/Neba.Website.Server/Management/ManagementPageHeader.razor` (new)

```razor
<div class="page-head">
    <div>
        <h1>@Title</h1>
        @if (Description is not null)
        {
            <p>@Description</p>
        }
    </div>
    <div class="page-head-actions">
        @Actions
        @if (HelpDocName is not null)
        {
            <HelpButton DocName="@HelpDocName" />
        }
    </div>
</div>

@code {
    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    /// <summary>One line of context under the title.</summary>
    [Parameter]
    public string? Description { get; set; }

    /// <summary>The help doc to open, or null for no help button. See <see cref="HelpButton.DocName"/>.</summary>
    [Parameter]
    public string? HelpDocName { get; set; }

    /// <summary>The page's actions, Create included: portal lists put it here and not in <see cref="FabCreateButton"/>.</summary>
    [Parameter]
    public RenderFragment? Actions { get; set; }
}
```

`src/Neba.Website.Server/Management/ManagementPageHeader.razor.css` (new)

```css
.page-head {
    display: flex;
    flex-wrap: wrap;
    gap: 0.75rem 1rem;
    align-items: flex-start;
    margin-bottom: 1.125rem;
    padding-bottom: 0.875rem;
    border-bottom: 1px solid var(--neba-border);
}

.page-head h1 {
    margin: 0;
    font: 800 1.375rem/1.2 var(--neba-font-display);
}

.page-head p {
    margin: 0.1875rem 0 0;
    font-size: 0.875rem;
    color: var(--neba-text-muted);
}

.page-head-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5rem;
    align-items: center;
    margin-left: auto;
}
```

`src/Neba.Website.Server/Management/BlockableButton.razor` (new)

```razor
<span class="blockable">
    @if (IsBlocked)
    {
        <span id="@_reasonId" class="blockable-reason">@BlockedReason</span>
    }
    <button type="button" class="neba-btn neba-btn-primary @(IsBlocked ? "blockable-off" : null)"
            aria-disabled="@(IsBlocked ? "true" : null)" aria-describedby="@(IsBlocked ? _reasonId : null)"
            @onclick="ClickAsync">
        @ChildContent
    </button>
</span>

@code {
    private readonly string _reasonId = $"blocked-{Guid.NewGuid():N}";

    /// <summary>
    /// Why the state of the data blocks this action, or null when it does not. Someone without the permission to act
    /// does not get this button at all.
    /// </summary>
    [Parameter]
    public string? BlockedReason { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnClick { get; set; }

    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    private bool IsBlocked => !string.IsNullOrWhiteSpace(BlockedReason);

    // aria-disabled and not disabled: a disabled button takes no focus, so keyboard and screen reader users would never
    // reach it or hear the reason. That leaves the click to be ignored here.
    private Task ClickAsync() => IsBlocked ? Task.CompletedTask : OnClick.InvokeAsync();
}
```

`src/Neba.Website.Server/Management/BlockableButton.razor.css` (new)

```css
.blockable {
    display: inline-flex;
    flex-wrap: wrap;
    gap: 0.5rem 0.75rem;
    align-items: center;
}

.blockable-reason {
    max-width: 34ch;
    font-size: 0.8125rem;
    color: #b45309;
}

/* Three classes, to win over .neba-btn-primary's :hover rule in neba_theme.css. */
.blockable .neba-btn.blockable-off,
.blockable .neba-btn.blockable-off:hover {
    background: var(--neba-surface-highest);
    border-color: var(--neba-border);
    color: var(--neba-gray-600);
    box-shadow: none;
    transform: none;
    cursor: not-allowed;
}
```

`src/Neba.Website.Server/Management/NoAccessMessage.razor` (new)

```razor
<div class="no-access">
    <GutterBall />
    <h1>You don't have access to this page</h1>
    <p>
        If you need it for your work at NEBA, email
        <a class="neba-link" href="@($"mailto:{ManagementPortal.ContactEmail}")">@ManagementPortal.ContactEmail</a>
        and say which page you were opening.
    </p>
    <p class="no-access-hint">If someone just gave you access, sign out and back in.</p>
    <div class="no-access-actions">
        <AuthorizeView Policy="@ManagementPortal.AccessPolicy">
            <Authorized>
                <a class="neba-btn neba-btn-primary" href="@ManagementPortal.HomeRoute">Go to Management home</a>
            </Authorized>
        </AuthorizeView>
        <a class="neba-btn neba-btn-secondary" href="/" data-enhance-nav="false">Back to BowlNEBA</a>
    </div>
</div>
```

`src/Neba.Website.Server/Management/NoAccessMessage.razor.css` (new)

```css
.no-access {
    max-width: 560px;
    padding: 2rem 0;
}

.no-access h1 {
    margin: 1.625rem 0 0.625rem;
    font: 800 1.75rem/1.2 var(--neba-font-display);
}

.no-access p {
    margin: 0 0 0.75rem;
}

.no-access .no-access-hint {
    color: var(--neba-text-muted);
}

.no-access-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0.625rem;
    margin-top: 1.125rem;
}
```

`tests/Neba.Website.Tests/Management/ManagementComponentTests.cs` (new)

```csharp
using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.Components")]
public sealed class ManagementComponentTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;

    public ManagementComponentTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        _ctx.Services.AddSingleton<HelpDocumentService>();
    }

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "BlockableButton should act when nothing blocks it")]
    public async Task BlockableButton_ShouldAct_WhenNotBlocked()
    {
        // Arrange
        var clicks = 0;
        var cut = _ctx.Render<BlockableButton>(parameters => parameters
            .Add(p => p.OnClick, () => clicks++)
            .AddChildContent("Prepare"));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        clicks.ShouldBe(1);
        cut.Find("button").HasAttribute("aria-disabled").ShouldBeFalse();
        cut.FindAll(".blockable-reason").ShouldBeEmpty();
    }

    [Fact(DisplayName = "BlockableButton should do nothing while blocked, and stay reachable with its reason")]
    public async Task BlockableButton_ShouldNotAct_WhenBlocked()
    {
        // Arrange
        var clicks = 0;
        var cut = _ctx.Render<BlockableButton>(parameters => parameters
            .Add(p => p.BlockedReason, "2026 is not ready.")
            .Add(p => p.OnClick, () => clicks++)
            .AddChildContent("Prepare"));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        var button = cut.Find("button");
        clicks.ShouldBe(0);
        button.HasAttribute("disabled").ShouldBeFalse();
        button.GetAttribute("aria-disabled").ShouldBe("true");
        cut.Find($"#{button.GetAttribute("aria-describedby")}").TextContent.ShouldBe("2026 is not ready.");
    }

    [Fact(DisplayName = "BlockableButton should give each button its own reason id")]
    public void BlockableButton_ShouldHaveUniqueReasonId()
    {
        // Arrange
        IRenderedComponent<BlockableButton> RenderBlocked() => _ctx.Render<BlockableButton>(parameters => parameters
            .Add(p => p.BlockedReason, "No.").Add(p => p.OnClick, () => { }).AddChildContent("Act"));

        // Act
        var first = RenderBlocked().Find(".blockable-reason").Id;
        var second = RenderBlocked().Find(".blockable-reason").Id;

        // Assert
        first.ShouldNotBe(second);
    }

    [Fact(DisplayName = "ManagementPageHeader should show the title, the context and the actions")]
    public void ManagementPageHeader_ShouldShowItsParts()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<ManagementPageHeader>(parameters => parameters
            .Add(p => p.Title, "Addresses")
            .Add(p => p.Description, "12 are not verified")
            .Add(p => p.HelpDocName, "management-portal")
            .Add(p => p.Actions, "<a href=\"/x\">Create</a>"));

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Addresses");
        cut.Find("p").TextContent.ShouldBe("12 are not verified");
        cut.Find(".page-head-actions a").TextContent.ShouldBe("Create");
        cut.FindAll("button[aria-label=Help]").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "ManagementPageHeader should leave out what it was not given")]
    public void ManagementPageHeader_ShouldLeaveOutMissingParts()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<ManagementPageHeader>(parameters => parameters.Add(p => p.Title, "Addresses"));

        // Assert
        cut.FindAll("p").ShouldBeEmpty();
        cut.FindAll("button[aria-label=Help]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "NoAccessMessage should say whom to ask")]
    public void NoAccessMessage_ShouldSayWhomToAsk()
    {
        // Arrange
        _auth.SetAuthorized("staff@example.com");

        // Act
        var cut = _ctx.Render<NoAccessMessage>();

        // Assert
        cut.Find("a[href^=mailto]").GetAttribute("href").ShouldBe("mailto:website@bowlneba.com");
        cut.Find("a[href='/']").TextContent.ShouldBe("Back to BowlNEBA");
        cut.FindAll("svg.gutter-ball[aria-hidden=true]").Count.ShouldBe(1);
    }

    [Theory(DisplayName = "NoAccessMessage should offer Home only to someone who may open it")]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void NoAccessMessage_ShouldOfferHome_OnlyWhenPersonMayOpenIt(bool hasAccess, int expected)
    {
        // Arrange
        _auth.SetAuthorized("staff@example.com");
        _auth.SetPolicies(hasAccess ? [ManagementPortal.AccessPolicy] : []);

        // Act
        var cut = _ctx.Render<NoAccessMessage>();

        // Assert
        cut.FindAll("a[href='/management']").Count.ShouldBe(expected);
    }
}
```


### Code: frame

`ManagementLayout` must stay in `Layout/`. `WebsiteVersion` comes out of `MainLayout`, so both footers share it.

`src/Neba.Website.Server/Layout/ManagementLayout.razor` (new)

```razor
@inherits LayoutComponentBase
@using Neba.Website.Server.Management

@* This lives in Layout and not in Management: that folder's _Imports.razor sets this layout, and a layout that has
   itself as its layout never finishes rendering. *@

<a href="#main-content" class="skip-link"
   onclick="setTimeout(() => document.getElementById('main-content')?.focus(), 0)">
    Skip to main content
</a>

<div class="portal" data-management-portal>
    <header class="portal-bar" role="banner" data-management-behind>
        <button type="button" class="portal-menu-button" data-management-menu-open aria-label="Open menu"
                aria-expanded="false" aria-controls="management-menu">
            <span class="material-symbols-outlined" aria-hidden="true">menu</span>
        </button>
        <span class="portal-name">Management</span>
        <a class="portal-back" href="/" data-enhance-nav="false">
            <span class="material-symbols-outlined" aria-hidden="true">arrow_back</span>
            Back to BowlNEBA
        </a>
        <AccountMenu @rendermode="InteractiveServer" />
    </header>

    <div class="portal-backdrop" data-management-menu-close></div>

    <div class="portal-side" id="management-menu" data-management-menu tabindex="-1">
        <ManagementSidebar />
    </div>

    <main class="portal-main" role="main" id="main-content" tabindex="-1" data-management-behind>
        @Body
    </main>

    <footer class="portal-foot" role="contentinfo" data-management-behind>v@(WebsiteVersion.Current)</footer>
</div>

<ToastHost @rendermode="InteractiveServer" />
```

`src/Neba.Website.Server/Layout/ManagementLayout.razor.css` (new)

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
    display: grid;
    grid-template: 52px 1fr auto / 232px minmax(0, 1fr);
    grid-template-areas: "side bar" "side main" "side foot";
    min-height: 100vh;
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
    border-bottom: 1px solid var(--neba-border);
    background: var(--neba-surface);
}

/* The navy sidebar names the portal on a wide screen; the bar does on a narrow one. */
.portal-name,
.portal-menu-button {
    display: none;
}

.portal-name {
    font: 800 1.0625rem/1 var(--neba-font-display);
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
    color: var(--neba-blue-700);
    text-decoration: none;
    white-space: nowrap;
}

.portal-back .material-symbols-outlined {
    font-size: 1.25rem;
}

.portal-menu-button:focus-visible,
.portal-back:focus-visible {
    outline: 2px solid var(--neba-blue-500);
    outline-offset: 2px;
}

/* The account button is drawn for the blue public banner: a white circle, invisible on this white bar. */
.portal-bar ::deep .account-trigger {
    border-color: var(--neba-border);
}

.portal-side {
    grid-area: side;
    position: sticky;
    top: 0;
    align-self: start;
    height: 100vh;
    overflow: auto;
    background: var(--neba-blue-brand);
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
}

.portal-backdrop {
    display: none;
}

/* Keep this width in step with WIDE_SCREEN in management-drawer.js. */
@media (max-width: 900px) {
    .portal {
        grid-template: 52px 1fr auto / minmax(0, 1fr);
        grid-template-areas: "bar" "main" "foot";
    }

    .portal-bar {
        gap: 0.625rem;
        padding: 0 0.75rem;
    }

    .portal-name {
        display: block;
    }

    .portal-menu-button {
        display: flex;
    }

    .portal-side {
        position: fixed;
        inset: 0 auto 0 0;
        z-index: 40;
        width: min(300px, 86vw);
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

`src/Neba.Website.Server/Layout/ManagementSidebar.razor` (new)

```razor
@using Neba.Website.Server.Management
@inject ManagementModuleCatalog Catalog

@* Drawn on the server on each page load, from the cookie as it is now. It has no circuit, so it can never keep showing
   a module the person has lost. *@

<nav class="side" aria-label="Management">
    <div class="side-brand">
        <img src="images/neba-logo.png" alt="" />
        Management
    </div>

    @if (_groups.Count > 0)
    {
        <NavLink class="side-link" href="management" Match="NavLinkMatch.All">
            <span class="material-symbols-outlined" aria-hidden="true">home</span>
            Home
        </NavLink>

        @foreach (var group in _groups)
        {
            <h2 class="side-group">@group.Key</h2>

            @foreach (var module in group)
            {
                <NavLink class="side-link" href="@module.Route.TrimStart('/')" Match="NavLinkMatch.Prefix">
                    <span class="material-symbols-outlined" aria-hidden="true">@module.Icon</span>
                    @module.Name
                </NavLink>
            }
        }
    }
</nav>

@code {
    private IReadOnlyCollection<IGrouping<string, ManagementModule>> _groups = [];

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationState { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        if (AuthenticationState is not null)
        {
            var state = await AuthenticationState;
            _groups = [.. Catalog.VisibleTo(state.User).GroupBy(module => module.Group)];
        }
    }
}
```

`src/Neba.Website.Server/Layout/ManagementSidebar.razor.css` (new)

```css
.side {
    padding: 0 0.75rem 1rem;
    color: #dfe4f7;
}

.side-brand {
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

.side-brand img {
    height: 2rem;
}

.side-group {
    margin: 0;
    padding: 1.125rem 0.625rem 0.375rem;
    font: 600 0.8125rem/1.2 var(--neba-font-base);
    color: #a9b4dc;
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
    background: rgba(255, 255, 255, 0.08);
}

.side ::deep .side-link.active {
    background: #fff;
    font-weight: 600;
    color: var(--neba-blue-brand);
}

.side ::deep .side-link:focus-visible {
    outline: 2px solid var(--neba-gold);
    outline-offset: 2px;
}
```

`src/Neba.Website.Server/Layout/WebsiteVersion.cs` (new)

```csharp
using System.Reflection;

namespace Neba.Website.Server.Layout;

/// <summary>
/// The version both layouts show in their footer.
/// </summary>
internal static class WebsiteVersion
{
    // Strips the "+commit" build metadata the SDK appends.
    public static string Current { get; } = typeof(WebsiteVersion).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "unknown";
}
```

`src/Neba.Website.Server/wwwroot/js/management-drawer.js` (new)

```js
// The Management Portal's drawer on a narrow screen. It listens on the document and looks elements up as it needs them,
// so it keeps working after Blazor swaps the page in place.

// Keep in step with the max-width in ManagementLayout.razor.css.
export const WIDE_SCREEN = '(min-width: 901px)';

const portal = () => document.querySelector('[data-management-portal]');
const isOpen = () => portal()?.hasAttribute('data-menu-open') ?? false;

export function open() {
    const root = portal();
    if (!root) {
        return;
    }

    root.setAttribute('data-menu-open', '');
    setBehind(root, true);

    const menu = root.querySelector('[data-management-menu]');
    (menu?.querySelector('a, button') ?? menu)?.focus();
}

export function close({ returnFocus = true } = {}) {
    const root = portal();
    if (!root || !isOpen()) {
        return;
    }

    root.removeAttribute('data-menu-open');
    setBehind(root, false);

    if (returnFocus) {
        root.querySelector('[data-management-menu-open]')?.focus();
    }
}

// Everything outside the drawer becomes inert, which keeps focus and screen readers inside it.
function setBehind(root, inert) {
    root.querySelectorAll('[data-management-behind]').forEach((element) => element.toggleAttribute('inert', inert));
    root.querySelector('[data-management-menu-open]')?.setAttribute('aria-expanded', String(inert));
}

function onClick(event) {
    if (event.target.closest('[data-management-menu-open]')) {
        open();
    } else if (event.target.closest('[data-management-menu-close]')) {
        close();
    } else if (event.target.closest('[data-management-menu] a')) {
        close({ returnFocus: false });
    }
}

function onKeyDown(event) {
    if (event.key === 'Escape') {
        close();
    }
}

export function init() {
    document.addEventListener('click', onClick);
    document.addEventListener('keydown', onKeyDown);

    // A drawer left open while the screen widens would leave the page inert behind a sidebar that is always there.
    globalThis.matchMedia(WIDE_SCREEN).addEventListener('change', (query) => {
        if (query.matches) {
            close({ returnFocus: false });
        }
    });
}
```

`src/Neba.Website.Server/wwwroot/js/management-drawer.start.js` (new)

```js
// Loaded once from App.razor. It does nothing on pages outside the Management Portal.
import { init } from './management-drawer.js';

init();
```

`src/Neba.Website.Server/Layout/MainLayout.razor` (edit)

```diff
diff --git a/src/Neba.Website.Server/Layout/MainLayout.razor b/src/Neba.Website.Server/Layout/MainLayout.razor
index 0679155d..ed11c369 100644
--- a/src/Neba.Website.Server/Layout/MainLayout.razor
+++ b/src/Neba.Website.Server/Layout/MainLayout.razor
@@ -55,7 +55,7 @@
                         <a href="/terms">Terms of Service</a>
                         <a href="/contact">Contact</a>
                     </nav>
-                    <p class="footer-version">v@(WebsiteVersion)</p>
+                    <p class="footer-version">v@(WebsiteVersion.Current)</p>
                 </div>
             </div>
         </div>
@@ -75,18 +75,6 @@
         }
     }
 
-    private static string WebsiteVersion { get; } = GetWebsiteVersion();
-
-    private static string GetWebsiteVersion()
-    {
-        var version = typeof(MainLayout).Assembly
-            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
-            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion;
-
-        // Strip the "+commit" build metadata the SDK appends.
-        return version?.Split('+')[0] ?? "unknown";
-    }
-
     private static string DotNetFrameworkDescription =>
 System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
 }
```

`src/Neba.Website.Server/App.razor` (edit)

```diff
diff --git a/src/Neba.Website.Server/App.razor b/src/Neba.Website.Server/App.razor
index 67f1d1d4..cb6fd7e0 100644
--- a/src/Neba.Website.Server/App.razor
+++ b/src/Neba.Website.Server/App.razor
@@ -1,3 +1,5 @@
+@using Neba.Website.Server.Management
+
 <!DOCTYPE html>
 <html lang="en">
 
@@ -6,6 +8,11 @@
     <meta name="viewport" content="width=device-width, initial-scale=1.0" />
     <base href="/" />
 
+    @if (HttpContext is not null && ManagementPortal.Contains(HttpContext.Request.Path))
+    {
+        <meta name="robots" content="noindex, nofollow" />
+    }
+
     <!-- Google Fonts: Display (Manrope) + UI (Inter) -->
     <link rel="preconnect" href="https://fonts.googleapis.com" />
     <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin />
@@ -44,6 +51,7 @@
     <Routes />
     <script src="@Assets["_framework/blazor.web.js"]"></script>
     <script type="module" src="@Assets["js/neba-data-table.start.js"]"></script>
+    <script type="module" src="@Assets["js/management-drawer.start.js"]"></script>
 
     <div id="blazor-error-ui" data-nosnippet role="alert" aria-live="assertive">
         <div class="error-content">
@@ -65,3 +73,8 @@
 </body>
 
 </html>
+
+@code {
+    [CascadingParameter]
+    private HttpContext? HttpContext { get; set; }
+}
```

`tests/Neba.Website.Tests/Layout/ManagementSidebarTests.cs` (new)

```csharp
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Layout;

[UnitTest]
[Component("Website.Layout.ManagementSidebar")]
public sealed class ManagementSidebarTests : IDisposable
{
    private static readonly ManagementModule Addresses = ManagementModuleFactory.Create(
        name: "Addresses", group: "People", route: "/management/addresses", permission: Permissions.GetUsers);

    private static readonly ManagementModule Filing = ManagementModuleFactory.Create(
        name: "Filing", group: "Tax", route: "/management/filing", permission: Permissions.ViewBackgroundJobsDashboard);

    private static readonly ManagementModule Pay = ManagementModuleFactory.Create(
        name: "Pay", group: "Tax", route: "/management/pay", permission: Permissions.ViewBackgroundJobsDashboard);

    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;

    public ManagementSidebarTests()
    {
        _auth = _ctx.AddAuthorization();
        _ctx.Services.AddSingleton(new ManagementModuleCatalog([Addresses, Filing, Pay]));
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<ManagementSidebar> Render(params Permissions[] permissions)
    {
        _auth.SetAuthorized("staff@example.com");
        _auth.SetClaims([.. permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value))]);

        return _ctx.Render<ManagementSidebar>();
    }

    [Fact(DisplayName = "Should show Home, and the modules the person may open under their groups")]
    public void Render_ShouldShowModulesByGroup()
    {
        // Arrange
        // Act
        var cut = Render(Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["People", "Tax"]);
        cut.FindAll("a").Select(link => link.GetAttribute("href"))
            .ShouldBe(["management", "management/addresses", "management/filing", "management/pay"]);
    }

    [Fact(DisplayName = "Should leave out a group with no module the person may open")]
    public void Render_ShouldLeaveOutEmptyGroup()
    {
        // Arrange
        // Act
        var cut = Render(Permissions.GetUsers);

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["People"]);
        cut.Markup.ShouldNotContain("Filing");
    }

    [Fact(DisplayName = "Should show no link, Home included, to someone with no module")]
    public void Render_ShouldShowNoLink_WhenPersonHasNoModule()
    {
        // Arrange
        // Act
        var cut = Render(Permissions.CreateArticle);

        // Assert
        cut.FindAll("a").ShouldBeEmpty();
        cut.Markup.ShouldContain("Management");
    }

    [Theory(DisplayName = "Should mark the current page, and Home only on Home itself")]
    [InlineData("management", "management")]
    [InlineData("management/filing", "management/filing")]
    [InlineData("management/filing/2026", "management/filing")]
    public void Render_ShouldMarkCurrentPage(string address, string expected)
    {
        // Arrange
        _ctx.Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        // Act
        var cut = Render(Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);

        // Assert
        cut.FindAll("a[aria-current=page]").ShouldHaveSingleItem().GetAttribute("href").ShouldBe(expected);
    }
}
```

`tests/Neba.Website.Tests/Layout/ManagementLayoutTests.cs` (new)

```csharp
using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Cache;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Management;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Layout;

[UnitTest]
[Component("Website.Layout.ManagementLayout")]
public sealed class ManagementLayoutTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly ToastService _toastService = new();

    public ManagementLayoutTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.AddAuthorization().SetAuthorized("staff@example.com");
        _ctx.Services.AddSingleton(new ManagementModuleCatalog([]));
        _ctx.Services.AddScoped<SessionTokenCache>();
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton(new NebaApiConfiguration { BaseUrl = new Uri("https://api.bowlneba.com") });
        _ctx.Services.AddSingleton(new Mock<ICacheApi>(MockBehavior.Strict).Object);

        var httpContextAccessor = new Mock<IHttpContextAccessor>(MockBehavior.Strict);
        httpContextAccessor.SetupGet(accessor => accessor.HttpContext).Returns((HttpContext?)null);
        _ctx.Services.AddSingleton(httpContextAccessor.Object);

        var environment = new Mock<IWebHostEnvironment>(MockBehavior.Strict);
        environment.Setup(host => host.EnvironmentName).Returns("Production");
        _ctx.Services.AddSingleton(environment.Object);
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    private IRenderedComponent<ManagementLayout> Render()
    {
        // ToastHost reads it.
        _ctx.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        return _ctx.Render<ManagementLayout>(parameters => parameters.Add(layout => layout.Body, "<h1>Addresses</h1>"));
    }

    [Fact(DisplayName = "Should show the page between the bar and the footer, and no public navigation")]
    public void Render_ShouldShowFrame()
    {
        // Arrange
        // Act
        var cut = Render();

        // Assert
        cut.Find("main#main-content h1").TextContent.ShouldBe("Addresses");
        cut.Find("footer").TextContent.ShouldBe($"v{WebsiteVersion.Current}");
        cut.FindAll(".neba-navbar").ShouldBeEmpty();
        cut.FindAll(".neba-top-banner").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Back to BowlNEBA should leave with a full page load")]
    public void Render_ShouldLinkBackToPublicSite()
    {
        // Arrange
        // Act
        var link = Render().Find("a.portal-back");

        // Assert
        link.GetAttribute("href").ShouldBe("/");
        link.GetAttribute("data-enhance-nav").ShouldBe("false");
    }

    [Fact(DisplayName = "Should mark the parts that management-drawer.js looks for")]
    public void Render_ShouldMarkDrawerParts()
    {
        // Arrange
        // Act
        var cut = Render();

        // Assert
        cut.FindAll("[data-management-portal]").Count.ShouldBe(1);
        cut.FindAll("[data-management-menu-close]").Count.ShouldBe(1);
        cut.FindAll("[data-management-behind]").Count.ShouldBe(3);
        var menu = cut.Find("[data-management-menu]");
        var button = cut.Find("button[data-management-menu-open]");
        button.GetAttribute("aria-controls").ShouldBe(menu.Id);
        button.GetAttribute("aria-expanded").ShouldBe("false");
        menu.Closest("[data-management-behind]").ShouldBeNull();
    }

    [Fact(DisplayName = "Should start with a skip link to the main content")]
    public void Render_ShouldStartWithSkipLink()
    {
        // Arrange
        // Act
        var cut = Render();

        // Assert
        cut.Find("a").GetAttribute("href").ShouldBe("#main-content");
    }
}
```

`src/Neba.Website.Server/wwwroot/js/management-drawer.tests.js` (new)

```js
import { WIDE_SCREEN, init } from './management-drawer.js';

const markup = `
    <div data-management-portal>
        <header data-management-behind>
            <button data-management-menu-open aria-expanded="false"><span id="icon"></span></button>
        </header>
        <div data-management-menu-close></div>
        <div data-management-menu tabindex="-1"><a id="first" href="#a">A</a><a id="second" href="#b">B</a></div>
        <main data-management-behind><a id="page" href="#c">C</a></main>
    </div>`;

const $ = (selector) => document.querySelector(selector);
const isOpen = () => $('[data-management-portal]').hasAttribute('data-menu-open');
const openMenu = () => $('#icon').click();
let onWidthChange;

beforeAll(() => {
    globalThis.matchMedia = jest.fn(() => ({ addEventListener: (_, listener) => { onWidthChange = listener; } }));
    init();
});

beforeEach(() => {
    document.body.innerHTML = markup;
});

describe('management-drawer', () => {
    it('opens, moves focus to the first link and makes the rest inert', () => {
        openMenu();

        expect(isOpen()).toBe(true);
        expect(document.activeElement.id).toBe('first');
        expect([...document.querySelectorAll('[data-management-behind]')].every((e) => e.hasAttribute('inert'))).toBe(true);
        expect($('[data-management-menu]').hasAttribute('inert')).toBe(false);
        expect($('[data-management-menu-open]').getAttribute('aria-expanded')).toBe('true');
    });

    it('focuses the drawer itself when it has no link', () => {
        $('[data-management-menu]').innerHTML = '';

        openMenu();

        expect(document.activeElement).toBe($('[data-management-menu]'));
    });

    it.each([
        ['Escape', () => document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }))],
        ['the backdrop', () => $('[data-management-menu-close]').click()],
    ])('closes on %s and returns focus to the menu button', (_, act) => {
        openMenu();

        act();

        expect(isOpen()).toBe(false);
        expect(document.activeElement).toBe($('[data-management-menu-open]'));
        expect(document.querySelectorAll('[inert]')).toHaveLength(0);
        expect($('[data-management-menu-open]').getAttribute('aria-expanded')).toBe('false');
    });

    it('closes on choosing a link, and leaves focus to the new page', () => {
        openMenu();

        $('#second').click();

        expect(isOpen()).toBe(false);
        expect(document.activeElement).not.toBe($('[data-management-menu-open]'));
    });

    it('ignores other keys and links outside the drawer', () => {
        openMenu();

        document.dispatchEvent(new KeyboardEvent('keydown', { key: 'a' }));
        $('#page').click();

        expect(isOpen()).toBe(true);
    });

    it('closes when the screen widens, and not when it narrows', () => {
        openMenu();

        onWidthChange({ matches: false });
        const openAfterNarrowing = isOpen();
        onWidthChange({ matches: true });

        expect(globalThis.matchMedia).toHaveBeenCalledWith(WIDE_SCREEN);
        expect(openAfterNarrowing).toBe(true);
        expect(isOpen()).toBe(false);
        expect(document.querySelectorAll('[inert]')).toHaveLength(0);
    });

    it('keeps working after the page is swapped in place', () => {
        document.body.innerHTML = markup;

        openMenu();

        expect(isOpen()).toBe(true);
    });

    it('does nothing outside the portal', () => {
        document.body.innerHTML = '<button data-management-menu-open></button>';

        $('[data-management-menu-open]').click();
        document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));

        expect($('button').hasAttribute('aria-expanded')).toBe(false);
    });
});
```

`src/Neba.Website.Server/wwwroot/js/management-drawer.start.tests.js` (new)

```js
import { init } from './management-drawer.js';

jest.mock('./management-drawer.js', () => ({ init: jest.fn() }));

describe('management-drawer.start', () => {
    it('starts the drawer behavior when loaded', async () => {
        await import('./management-drawer.start.js');

        expect(init).toHaveBeenCalledTimes(1);
    });
});
```


### Code: access

The policies, the refusal, the headers and the lock, with the two pages they serve. They land together so that no portal page ever exists without its lock.

`src/Neba.Website.Server/Management/ManagementPortalConfiguration.cs` (new)

```csharp
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

using Neba.Website.Server.Management.Samples;

namespace Neba.Website.Server.Management;

#pragma warning disable CA1708 // Identifiers should differ by more than case

/// <summary>
/// Wires the Management Portal: its modules, its policies, and the refusal of every address a person may not open.
/// </summary>
internal static class ManagementPortalConfiguration
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Call after <c>AddAccountServices</c>, which sets up the cookie.
        /// </summary>
        public IServiceCollection AddManagementPortal(IHostEnvironment environment)
        {
            var catalog = ManagementModuleCatalog.For(environment);

            services.AddSingleton(catalog);
            services.AddScoped<WaitingWorkLoader>();

            services.AddAuthorizationBuilder()
                .AddPolicy(ManagementPortal.AccessPolicy, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireAssertion(context => catalog.VisibleTo(context.User).Count > 0))
                .AddPolicy(ManagementPortal.RefuseAllPolicy, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireAssertion(_ => false));

            services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
            {
                var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;

                options.Events.OnRedirectToAccessDenied = context => ManagementPortal.Contains(context.Request.Path)
                    ? RefuseAsync(context.HttpContext)
                    : redirectToAccessDenied(context);
            });

            if (environment.IsDevelopment())
            {
                services.AddScoped<IWaitingWorkSource, SamplePeopleWork>();
                services.AddScoped<IWaitingWorkSource, SampleTaxWork>();
            }

            return services;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// Sets the portal's response headers, and gives portal addresses the no-access page and every other address
        /// the not-found page. <c>UseRouting</c> must come after this: a page shown in place of another has to be
        /// routed again, and with the routing that <see cref="WebApplication"/> adds on its own, at the start of the
        /// pipeline, the response would be a blank 404.
        /// </summary>
        public WebApplication UseManagementPortalStatusPages()
        {
            app.Use((context, next) =>
            {
                if (ManagementPortal.Contains(context.Request.Path))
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

            app.UseWhen(
                context => ManagementPortal.Contains(context.Request.Path),
                branch => branch.UseStatusCodePagesWithReExecute(ManagementPortal.NoAccessRoute, createScopeForStatusCodePages: true));

            app.UseWhen(
                context => !ManagementPortal.Contains(context.Request.Path),
                branch => branch.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));

            return app;
        }

        /// <summary>
        /// Gives each portal page the policy of the module that owns its address, whatever the page itself declares,
        /// and refuses a page that no module owns. Then refuses every portal address that has no page, so it answers
        /// as a forbidden one does. One call, so that losing the lock also loses the refusal, which Playwright checks.
        /// </summary>
        public void MapManagementPortal(RazorComponentsEndpointConventionBuilder pages)
        {
            var catalog = app.Services.GetRequiredService<ManagementModuleCatalog>();

            pages.Add(endpoint => Lock(endpoint, catalog));

            app.MapManagementPortalFallback();
        }

        internal void MapManagementPortalFallback()
            => app.Map(ManagementPortal.HomeRoute + "/{**path}", () => Results.StatusCode(StatusCodes.Status403Forbidden))
                .RequireAuthorization(ManagementPortal.RefuseAllPolicy);
    }

    internal static void Lock(EndpointBuilder endpoint, ManagementModuleCatalog catalog)
    {
        var route = "/" + (endpoint as RouteEndpointBuilder)?.RoutePattern.RawText?.TrimStart('/');

        if (!ManagementPortal.Contains(route))
        {
            return;
        }

        endpoint.Metadata.Add(PolicyFor(route, catalog));
    }

    private static AuthorizeAttribute PolicyFor(string route, ManagementModuleCatalog catalog)
    {
        if (route.Equals(ManagementPortal.NoAccessRoute, StringComparison.OrdinalIgnoreCase))
        {
            return new AuthorizeAttribute();
        }

        if (route.Equals(ManagementPortal.HomeRoute, StringComparison.OrdinalIgnoreCase))
        {
            return new AuthorizeAttribute(ManagementPortal.AccessPolicy);
        }

        return new AuthorizeAttribute(catalog.FindOwner(route)?.Permission.PolicyName ?? ManagementPortal.RefuseAllPolicy);
    }

    internal static Task RefuseAsync(HttpContext context)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<ManagementModuleCatalog>>();
        logger.LogManagementPortalRefused(context.User.FindFirstValue(ClaimTypes.NameIdentifier), context.Request.Path);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;

        return Task.CompletedTask;
    }
}

internal static partial class ManagementPortalLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "The Management Portal refused user {UserId} at {Path}")]
    public static partial void LogManagementPortalRefused(
        this ILogger<ManagementModuleCatalog> logger, string? userId, PathString path);
}
```

`src/Neba.Website.Server/Management/_Imports.razor` (new)

```razor
@layout Neba.Website.Server.Layout.ManagementLayout
```

`src/Neba.Website.Server/Management/ManagementNoAccess.razor` (new)

```razor
@page "/management/no-access"
@using Microsoft.AspNetCore.Authorization
@attribute [Authorize]

@* Static, like NotFound: the server renders it in place of a page it refused, under that page's address. *@

<PageTitle>No Access - BowlNEBA</PageTitle>

<NoAccessMessage />
```

`src/Neba.Website.Server/Management/ManagementHome.razor` (new)

```razor
@page "/management"
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.Security
@attribute [Authorize(Policy = ManagementPortal.AccessPolicy)]
@rendermode InteractiveServer
@implements IDisposable

@inject AuthenticationStateProvider AuthenticationStateProvider
@inject IEnumerable<IWaitingWorkSource> Sources
@inject ManagementModuleCatalog Catalog
@inject WaitingWorkLoader Loader

<PageTitle>Management - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Home" Description="Work waiting for you" HelpDocName="management-portal" />

<WaitingWorkList Groups="@_groups" OnRetry="RetryAsync" />

@code {
    private readonly CancellationTokenSource _disposed = new();
    private IReadOnlyList<WaitingWorkGroup> _groups = [];

    protected override async Task OnInitializedAsync()
    {
        var state = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        var visible = Catalog.VisibleTo(state.User);

        _groups = [.. Sources.Where(source => visible.Contains(source.Owner)).Select(source => new WaitingWorkGroup(source))];
    }

    // After the first render, so the frame shows at once and the prerender does not ask for every count a second time.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await Task.WhenAll(_groups.Select(LoadAsync));
        }
    }

    private Task RetryAsync(WaitingWorkGroup group) => LoadAsync(group);

    private async Task LoadAsync(WaitingWorkGroup group)
    {
        try
        {
            var loading = Loader.LoadAsync(group, _disposed.Token);
            StateHasChanged();
            await loading;
            StateHasChanged();
        }
        catch (OperationCanceledException) when (_disposed.IsCancellationRequested)
        {
            // The person left the page; there is nothing to show the result on.
        }
    }

    public void Dispose()
    {
        _disposed.Cancel();
        _disposed.Dispose();
    }
}
```

`src/Neba.Website.Server/Program.cs` (edit)

```diff
diff --git a/src/Neba.Website.Server/Program.cs b/src/Neba.Website.Server/Program.cs
index de762ee4..e5ac87a3 100644
--- a/src/Neba.Website.Server/Program.cs
+++ b/src/Neba.Website.Server/Program.cs
@@ -7,6 +7,7 @@ using Neba.Website.Server.Clock;
 using Neba.Website.Server.Documents;
 using Neba.Website.Server.FeatureManagement;
 using Neba.Website.Server.Help;
+using Neba.Website.Server.Management;
 using Neba.Website.Server.Maps;
 using Neba.Website.Server.ReferenceData;
 using Neba.Website.Server.Services;
@@ -29,6 +30,7 @@ builder.Services.AddApexCharts();
 builder.Services.AddScoped<IStatsApiService, StatsApiService>();
 
 builder.Services.AddAccountServices(builder.Configuration, builder.Environment);
+builder.Services.AddManagementPortal(builder.Environment);
 
 // Add services to the container.
 builder.Services.AddRazorComponents()
@@ -59,7 +61,10 @@ if (!app.Environment.IsDevelopment())
     app.UseExceptionHandler("/error", createScopeForErrors: true);
 }
 
-app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
+app.UseManagementPortalStatusPages();
+
+// After the status pages, so a page shown in place of another is routed again.
+app.UseRouting();
 
 app.UseAuthentication();
 app.UseAuthorization();
@@ -77,11 +82,13 @@ app.MapStaticAssets();
 app.MapHelpImageEndpoints();
 app.MapSessionTokenEndpoints();
 
-app.MapRazorComponents<App>()
+var pages = app.MapRazorComponents<App>()
     .AddInteractiveServerRenderMode()
     .AddInteractiveWebAssemblyRenderMode()
     .AddAdditionalAssemblies(typeof(Neba.Website.Client._Imports).Assembly);
 
+app.MapManagementPortal(pages);
+
 app.MapDefaultEndpoints();
 
 await app.RunAsync();
\ No newline at end of file
```

`src/Neba.Website.Server/Routes.razor` (edit)

```diff
diff --git a/src/Neba.Website.Server/Routes.razor b/src/Neba.Website.Server/Routes.razor
index 1fe53eba..9f93edd0 100644
--- a/src/Neba.Website.Server/Routes.razor
+++ b/src/Neba.Website.Server/Routes.razor
@@ -1,9 +1,15 @@
-﻿@using Neba.Website.Server.Pages
+﻿@using Neba.Website.Server.Management
+@using Neba.Website.Server.Pages
 
 <CascadingAuthenticationState>
     <Router AppAssembly="typeof(Program).Assembly" NotFoundPage="typeof(NotFound)">
         <Found Context="routeData">
-            <AuthorizeRouteView RouteData="routeData" DefaultLayout="typeof(Layout.MainLayout)" />
+            <AuthorizeRouteView RouteData="routeData" DefaultLayout="typeof(Layout.MainLayout)">
+                <NotAuthorized>
+                    @* A second guard. The server refuses before the router runs. *@
+                    <NoAccessMessage />
+                </NotAuthorized>
+            </AuthorizeRouteView>
             <FocusOnNavigate RouteData="routeData" Selector="h1" />
         </Found>
     </Router>
```

`src/Neba.Website.Server/wwwroot/robots.txt` (edit)

```diff
diff --git a/src/Neba.Website.Server/wwwroot/robots.txt b/src/Neba.Website.Server/wwwroot/robots.txt
index 9413b81e..a5a5ff89 100644
--- a/src/Neba.Website.Server/wwwroot/robots.txt
+++ b/src/Neba.Website.Server/wwwroot/robots.txt
@@ -1,3 +1,4 @@
 User-agent: *
 Allow: /
+Disallow: /management
 Sitemap: https://www.bowlneba.com/sitemap.xml
```

`tests/Neba.Website.Tests/Management/ManagementPortalPolicyTests.cs` (new)

```csharp
using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.ManagementPortalPolicy")]
public sealed class ManagementPortalPolicyTests
{
    private static async Task<bool> AuthorizeAsync(string policy, ClaimsPrincipal user, string environmentName)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddManagementPortal(new HostingEnvironment { EnvironmentName = environmentName });
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, policy);

        return result.Succeeded;
    }

    private static ClaimsPrincipal User(IEnumerable<Permissions> permissions, bool signedIn = true)
        => new(new ClaimsIdentity(
            permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)),
            signedIn ? "Test" : null));

    [Fact(DisplayName = "A person with one module's permission should pass")]
    public async Task AccessPolicy_ShouldPass_WhenPersonHasOneModule()
    {
        // Arrange
        var user = User([Permissions.GetUsers]);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user, Environments.Development);

        // Assert
        passed.ShouldBeTrue();
    }

    [Fact(DisplayName = "A person with permissions that open no module should be refused")]
    public async Task AccessPolicy_ShouldRefuse_WhenPermissionsOpenNoModule()
    {
        // Arrange
        var user = User([Permissions.CreateArticle, Permissions.EditTournament]);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user, Environments.Development);

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "A person who is not signed in should be refused whatever claims they carry")]
    public async Task AccessPolicy_ShouldRefuse_WhenNotSignedIn()
    {
        // Arrange
        var user = User(Permissions.List, signedIn: false);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user, Environments.Development);

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "With no modules the policy should refuse everyone, even a holder of every permission")]
    public async Task AccessPolicy_ShouldRefuseEveryone_WhenThereAreNoModules()
    {
        // Arrange
        var user = User(Permissions.List);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user, Environments.Production);

        // Assert
        passed.ShouldBe(ManagementModuleCatalog.For(new HostingEnvironment { EnvironmentName = Environments.Production }).Modules.Count > 0);
    }

    [Fact(DisplayName = "The refuse-all policy should refuse a holder of every permission")]
    public async Task RefuseAllPolicy_ShouldRefuseEveryone()
    {
        // Arrange
        var user = User(Permissions.List);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.RefuseAllPolicy, user, Environments.Development);

        // Assert
        passed.ShouldBeFalse();
    }
}
```

`tests/Neba.Website.Tests/Management/ManagementPortalLockTests.cs` (new)

```csharp
using System.Reflection;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.ManagementPortalLock")]
public sealed class ManagementPortalLockTests
{
    private static readonly ManagementModuleCatalog Catalog = new(
        [ManagementModuleFactory.Create(route: "/management/addresses", permission: Permissions.GetUsers)]);

    private static readonly ManagementModuleCatalog DevelopmentCatalog =
        ManagementModuleCatalog.For(new HostingEnvironment { EnvironmentName = Environments.Development });

    private static IReadOnlyList<(Type Page, string Route)> PortalPages()
        => [.. typeof(ManagementHome).Assembly.GetTypes()
            .SelectMany(page => page.GetCustomAttributes<RouteAttribute>().Select(route => (Page: page, Route: route.Template)))
            .Where(entry => ManagementPortal.Contains(entry.Route))];

    private static List<AuthorizeAttribute> Lock(string route, ManagementModuleCatalog? catalog = null)
    {
        var endpoint = new RouteEndpointBuilder(_ => Task.CompletedTask, RoutePatternFactory.Parse(route), order: 0);

        ManagementPortalConfiguration.Lock(endpoint, catalog ?? Catalog);

        return [.. endpoint.Metadata.OfType<AuthorizeAttribute>()];
    }

    [Theory(DisplayName = "A portal page should get the policy of the module that owns its address")]
    [InlineData("/management/addresses")]
    [InlineData("/management/addresses/{Id}")]
    [InlineData("/Management/Addresses")]
    [InlineData("management/addresses")]
    public void Lock_ShouldAddModulePolicy_WhenModuleOwnsPage(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(Permissions.GetUsers.PolicyName);
    }

    [Theory(DisplayName = "A portal page that no module owns should be refused to everyone")]
    [InlineData("/management/other")]
    [InlineData("/management/addresses-export")]
    [InlineData("/management/no-access/extra")]
    public void Lock_ShouldRefuseAll_WhenNoModuleOwnsPage(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(ManagementPortal.RefuseAllPolicy);
    }

    [Fact(DisplayName = "Home should get the portal policy")]
    public void Lock_ShouldAddPortalPolicy_WhenPageIsHome()
    {
        // Arrange
        // Act
        var attributes = Lock(ManagementPortal.HomeRoute);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(ManagementPortal.AccessPolicy);
    }

    [Fact(DisplayName = "The no-access page should ask for sign-in and nothing else")]
    public void Lock_ShouldAskForSignInOnly_WhenPageIsNoAccess()
    {
        // Arrange
        // Act
        var attributes = Lock(ManagementPortal.NoAccessRoute);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBeNull();
    }

    [Theory(DisplayName = "A page outside the portal should be left alone")]
    [InlineData("/")]
    [InlineData("/tournaments/{Id}")]
    [InlineData("/management-team")]
    public void Lock_ShouldLeavePageAlone_WhenOutsidePortal(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Every portal page should declare the policy the lock would give it")]
    public void PortalPages_ShouldDeclareTheirPolicy()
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
                ManagementPortal.HomeRoute => ManagementPortal.AccessPolicy,
                ManagementPortal.NoAccessRoute => null,
                _ => DevelopmentCatalog.FindOwner(entry.Route)?.Permission.PolicyName ?? "a registered module",
            };

            return attribute.Policy != expected;
        }).Select(entry => $"{entry.Page.Name} ({entry.Route})");

        // Assert
        pages.Count.ShouldBeGreaterThanOrEqualTo(2);
        wrong.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Every portal page should use the portal's layout")]
    public void PortalPages_ShouldUsePortalLayout()
    {
        // Arrange
        var pages = PortalPages();

        // Act
        var wrong = pages
            .Where(entry => entry.Page.GetCustomAttribute<LayoutAttribute>()?.LayoutType != typeof(ManagementLayout))
            .Select(entry => entry.Page.Name);

        // Assert
        wrong.ShouldBeEmpty();
    }
}
```

`tests/Neba.Website.Tests/Management/ManagementPortalPipelineTests.cs` (new)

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
using Neba.Api.Contracts.Security.Authorization;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

/// <summary>
/// The portal's middleware in the order <c>Program.cs</c> uses, with stub pages in place of the real ones. The Playwright
/// suite covers <c>Program.cs</c> itself.
/// </summary>
[IntegrationTest]
[Component("Website.Management.Pipeline")]
public sealed class ManagementPortalPipelineTests : IAsyncLifetime
{
    private readonly FakeLogCollector _logs = new();
    private readonly SocketsHttpHandler _handler = new() { AllowAutoRedirect = false };
    private readonly FakeLoggerProvider _loggerProvider;
#pragma warning disable CA2213 // Stopped, never disposed: see docs/learnings/testing.md.
    private WebApplication _app = null!;
#pragma warning restore CA2213
    private HttpClient _client = null!;

    public ManagementPortalPipelineTests() => _loggerProvider = new FakeLoggerProvider(_logs);

    public async ValueTask InitializeAsync()
    {
        // An empty builder reads no settings files. This project builds against the website and the API, and either one's
        // appsettings can end up in its output folder; the API's Development file refuses every host but localhost.
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders().AddProvider(_loggerProvider);
        builder.Services.AddRoutingCore();
        builder.Services.AddAccountServices(new ConfigurationBuilder().Build(), builder.Environment);
        builder.Services.AddManagementPortal(builder.Environment);

        _app = builder.Build();
        _app.UseManagementPortalStatusPages();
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
        _app.MapGet("/public", () => "public page");
        _app.MapGet(ManagementPortal.NoAccessRoute, () => "no-access page").RequireAuthorization();
        _app.MapGet(ManagementPortal.HomeRoute, () => "home page").RequireAuthorization(ManagementPortal.AccessPolicy);
        _app.MapManagementPortalFallback();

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

    [Theory(DisplayName = "A signed-out person should go to login, with the address to return to")]
    [InlineData("/management", "%2Fmanagement")]
    [InlineData("/management/nothing", "%2Fmanagement%2Fnothing")]
    public async Task Get_ShouldGoToLogin_WhenSignedOut(string path, string encodedPath)
    {
        // Arrange
        // Act
        using var response = await GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        response.Headers.Location!.PathAndQuery.ShouldBe($"/account/login?ReturnUrl={encodedPath}");
    }

    [Theory(DisplayName = "A forbidden address and an unknown one should give the same 403 page")]
    [InlineData("/management")]
    [InlineData("/Management")]
    [InlineData("/management/nothing")]
    [InlineData("/management/nothing/deeper.css")]
    public async Task Get_ShouldShowNoAccessPage_WhenPersonHasNoModule(string path)
    {
        // Arrange
        await SignInAsync("News.CreateArticle");

        // Act
        using var response = await GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await BodyAsync(response)).ShouldBe("no-access page");
    }

    [Fact(DisplayName = "Home should open for a person with one module")]
    public async Task Get_ShouldOpenHome_WhenPersonHasOneModule()
    {
        // Arrange
        await SignInAsync("System.GetUsers");

        // Act
        using var response = await GetAsync("/management");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await BodyAsync(response)).ShouldBe("home page");
    }

    [Theory(DisplayName = "Every portal response should stay out of caches and search engines, redirects and refusals included")]
    [InlineData("/management", null)]
    [InlineData("/management", "System.GetUsers")]
    [InlineData("/management", "News.CreateArticle")]
    [InlineData("/management/nothing", "System.GetUsers")]
    public async Task Get_ShouldSetPortalHeaders(string path, string? permission)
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
    [InlineData("/public", HttpStatusCode.OK, "public page")]
    [InlineData("/nothing", HttpStatusCode.NotFound, "public not-found page")]
    [InlineData("/management-team", HttpStatusCode.NotFound, "public not-found page")]
    public async Task Get_ShouldLeavePublicAddressesAlone(string path, HttpStatusCode status, string body)
    {
        // Arrange
        // Act
        using var response = await GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(status);
        (await BodyAsync(response)).ShouldBe(body);
        response.Headers.Contains("X-Robots-Tag").ShouldBeFalse();
    }

    [Fact(DisplayName = "A refusal should log the user ID and the path, and neither the email nor the query string")]
    public async Task Get_ShouldLogRefusal()
    {
        // Arrange
        await SignInAsync("News.CreateArticle");
        _logs.Clear();

        // Act
        using var response = await GetAsync("/management/nothing?name=Pell");

        // Assert
        var record = _logs.GetSnapshot()
            .Where(entry => entry.Category == typeof(ManagementModuleCatalog).FullName)
            .ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe("The Management Portal refused user user-1 at /management/nothing");
        record.StructuredState!.ShouldNotContain(pair => pair.Value != null
            && (pair.Value.Contains("staff@", StringComparison.Ordinal) || pair.Value.Contains("Pell", StringComparison.Ordinal)));
    }
}
```

`tests/Neba.Website.Tests/Management/ManagementHomeTests.cs` (new)

```csharp
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using ErrorOr;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.ManagementHome")]
public sealed class ManagementHomeTests : IDisposable
{
    private static readonly ManagementModule People = ManagementModuleFactory.Create(
        name: "People", route: "/management/people", permission: Permissions.GetUsers);

    private static readonly ManagementModule Tax = ManagementModuleFactory.Create(
        name: "Tax", route: "/management/tax", permission: Permissions.ViewBackgroundJobsDashboard);

    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;

    public ManagementHomeTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        _ctx.Services.AddSingleton(new ManagementModuleCatalog([People, Tax]));
        _ctx.Services.AddSingleton(new WaitingWorkLoader(new FakeTimeProvider(), NullLogger<WaitingWorkLoader>.Instance));
        _ctx.Services.AddSingleton<HelpDocumentService>();
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<ManagementHome> Render(IEnumerable<IWaitingWorkSource> sources, params Permissions[] permissions)
    {
        _auth.SetAuthorized("staff@example.com");
        _auth.SetClaims([.. permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value))]);

        foreach (var source in sources)
        {
            _ctx.Services.AddSingleton(source);
        }

        return _ctx.Render<ManagementHome>();
    }

    [Fact(DisplayName = "Should ask only the modules the person may open")]
    public void Render_ShouldAskPermittedModulesOnly()
    {
        // Arrange
        var asked = new List<string>();
        IWaitingWorkSource Source(ManagementModule module) => WaitingWorkGroupFactory.CreateSource(module, answer: _ =>
        {
            asked.Add(module.Name);
            return Task.FromResult<ErrorOr<IReadOnlyCollection<WaitingWork>>>(new[] { WaitingWorkFactory.Create() });
        });

        // Act
        var cut = Render([Source(People), Source(Tax)], Permissions.GetUsers);

        // Assert
        cut.WaitForAssertion(() => cut.FindAll("a.work-line").Count.ShouldBe(1));
        asked.ShouldBe(["People"]);
        cut.Markup.ShouldNotContain("Tax");
    }

    [Fact(DisplayName = "Should show one module's lines while another is still loading")]
    public void Render_ShouldShowLines_WhileAnotherModuleLoads()
    {
        // Arrange
        using var gate = new SemaphoreSlim(0);

        // Act
        var cut = Render(
            [WaitingWorkGroupFactory.CreateSource(People), WaitingWorkGroupFactory.CreateGatedSource(gate, Tax)],
            Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);

        // Assert
        cut.WaitForAssertion(() =>
        {
            cut.FindAll("a.work-line").Count.ShouldBe(1);
            cut.FindAll("[role=status]").Count.ShouldBe(1);
        });
    }

    [Fact(DisplayName = "A failed module should not break the others, and Try again should recover it")]
    public async Task Retry_ShouldRecoverFailedModule()
    {
        // Arrange
        var fail = true;
        var flaky = WaitingWorkGroupFactory.CreateSource(Tax, answer: _ => fail
            ? throw new InvalidOperationException("boom")
            : Task.FromResult<ErrorOr<IReadOnlyCollection<WaitingWork>>>(new[] { WaitingWorkFactory.Create() }));
        var cut = Render(
            [WaitingWorkGroupFactory.CreateSource(People), flaky], Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("Could not check Tax"));
        var linesWhileFailed = cut.FindAll("a.work-line").Count;

        // Act
        fail = false;
        await cut.Find(".work-failed button").ClickAsync(new());

        // Assert
        linesWhileFailed.ShouldBe(1);
        await cut.WaitForAssertionAsync(() => cut.FindAll("a.work-line").Count.ShouldBe(2));
        cut.Markup.ShouldNotContain("Could not check");
    }

    [Fact(DisplayName = "Should say nothing is waiting when every module is clear")]
    public void Render_ShouldSayNothingIsWaiting_WhenEveryModuleIsClear()
    {
        // Arrange
        var sources = new[] { WaitingWorkGroupFactory.CreateSource(People, lines: []) };

        // Act
        var cut = Render(sources, Permissions.GetUsers);

        // Assert
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Nothing is waiting"));
    }

    [Fact(DisplayName = "Should stop asking when the person leaves the page")]
    public async Task Dispose_ShouldCancelTheCounts()
    {
        // Arrange
        var token = CancellationToken.None;
        Render(
            [WaitingWorkGroupFactory.CreateSource(People, answer: async given =>
            {
                token = given;
                await Task.Delay(Timeout.InfiniteTimeSpan, given);
                return Array.Empty<WaitingWork>();
            })],
            Permissions.GetUsers);

        // Act
        await _ctx.DisposeComponentsAsync();

        // Assert
        token.IsCancellationRequested.ShouldBeTrue();
    }
}
```


### Code: samples

Development only. #303 removes this folder. Acting on the tax page borrows `Cache.Clear`, which Webmaster lacks, so a local Webmaster shows the view-only state.

`src/Neba.Website.Server/Management/Samples/SamplePeople.razor` (new)

```razor
@page "/management/samples/people"
@using Microsoft.AspNetCore.Authorization
@attribute [Authorize(Policy = SampleModules.PeoplePolicy)]
@rendermode InteractiveServer

<PageTitle>Sample People - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Sample people" Description="Invented rows. This page exists in Development only." />

@* A filter is a link, and lives in the address, so Home can open the list already filtered. *@
<nav class="sample-filters" aria-label="Filter">
    <a href="@SampleModules.PeopleRoute" aria-current="@(OnlyUnverified ? null : "true")">All</a>
    <a href="@(SampleModules.PeopleRoute + "?status=unverified")" aria-current="@(OnlyUnverified ? "true" : null)">Not verified</a>
</nav>

<table class="neba-table neba-data-table">
    <thead>
        <tr>
            <th scope="col">No.</th>
            <th scope="col">Name</th>
            <th scope="col">Status</th>
            <th scope="col">City</th>
            <th scope="col">Note</th>
        </tr>
    </thead>
    <tbody>
        @foreach (var person in People)
        {
            <tr>
                <td>@person.Id</td>
                <td><a class="neba-link" href="@(SampleModules.PeopleRoute + "/" + person.Id)">@person.Name</a></td>
                <td>
                    <span class="neba-badge @(person.IsVerified ? "neba-badge-success" : "neba-badge-neutral")">
                        @(person.IsVerified ? "Verified" : "Not verified")
                    </span>
                </td>
                <td>@person.City, @person.State</td>
                <td>@person.Note</td>
            </tr>
        }
    </tbody>
</table>

@code {
    [SupplyParameterFromQuery(Name = "status")]
    private string? Status { get; set; }

    private bool OnlyUnverified => Status == "unverified";

    private IEnumerable<SamplePerson> People => SamplePerson.All.Where(person => !OnlyUnverified || !person.IsVerified);
}
```

`src/Neba.Website.Server/Management/Samples/SamplePeople.razor.css` (new)

```css
.sample-filters {
    display: flex;
    gap: 1rem;
    margin-bottom: 0.75rem;
    font-size: 0.875rem;
}

.sample-filters a {
    color: var(--neba-blue-700);
}

.sample-filters a[aria-current] {
    font-weight: 600;
    color: var(--neba-text);
    text-decoration: none;
}
```

`src/Neba.Website.Server/Management/Samples/SamplePersonDetail.razor` (new)

```razor
@page "/management/samples/people/{Id:int}"
@using Microsoft.AspNetCore.Authorization
@attribute [Authorize(Policy = SampleModules.PeoplePolicy)]
@rendermode InteractiveServer

<PageTitle>@(Person?.Name ?? "Sample Person") - BowlNEBA</PageTitle>

@if (Person is null)
{
    <ManagementPageHeader Title="Sample person" Description="There is no sample person with this number." />
}
else
{
    <ManagementPageHeader Title="@Person.Name" Description="Sample people" />

    <div class="sample-record">
        <section class="neba-card">
            <h2>Note</h2>
            <p>@Person.Note</p>
        </section>
        <aside class="neba-card" aria-label="Facts">
            <h2>Facts</h2>
            <dl>
                <dt>Status</dt>
                <dd>@(Person.IsVerified ? "Verified" : "Not verified")</dd>
                <dt>City</dt>
                <dd>@Person.City</dd>
                <dt>State</dt>
                <dd>@Person.State</dd>
            </dl>
        </aside>
    </div>
}

<a class="neba-link" href="@SampleModules.PeopleRoute">Back to the list</a>

@code {
    [Parameter]
    public int Id { get; set; }

    private SamplePerson? Person => SamplePerson.All.FirstOrDefault(person => person.Id == Id);
}
```

`src/Neba.Website.Server/Management/Samples/SamplePersonDetail.razor.css` (new)

```css
.sample-record {
    display: grid;
    grid-template-columns: minmax(0, 2fr) minmax(0, 1fr);
    gap: 1.125rem;
    margin-bottom: 1rem;
}

.sample-record h2 {
    margin: 0 0 0.5rem;
    font: 700 1.0625rem/1.2 var(--neba-font-display);
}

.sample-record dl {
    display: grid;
    grid-template-columns: 1fr auto;
    gap: 0.5rem 0.75rem;
    margin: 0;
}

.sample-record dt {
    color: var(--neba-text-muted);
}

.sample-record dd {
    margin: 0;
    text-align: right;
}

@media (max-width: 900px) {
    .sample-record {
        grid-template-columns: minmax(0, 1fr);
    }
}
```

`src/Neba.Website.Server/Management/Samples/SampleTax.razor` (new)

```razor
@page "/management/samples/tax"
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.Security
@attribute [Authorize(Policy = SampleModules.TaxPolicy)]
@rendermode InteractiveServer

<PageTitle>Sample Tax - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Sample tax" Description="Invented data. This page exists in Development only.">
    <Actions>
        @* Acting takes its own permission. Someone without it sees the data and no button. Webmaster has none here. *@
        <AuthorizeView Policy="@Permissions.ClearCache.PolicyName">
            <Authorized>
                <BlockableButton BlockedReason="@BlockedReason" OnClick="Complete">Mark the year complete</BlockableButton>
            </Authorized>
        </AuthorizeView>
    </Actions>
</ManagementPageHeader>

<p>@(_isComplete ? "The sample year is complete." : "The sample year is open.")</p>

@if (!_isSettled)
{
    <button type="button" class="neba-btn neba-btn-secondary" @onclick="() => _isSettled = true">Settle the payouts</button>
}

@code {
    private bool _isSettled;
    private bool _isComplete;

    private string? BlockedReason => _isSettled ? null : "The sample payouts are not settled.";

    private void Complete() => _isComplete = true;
}
```

`tests/Neba.Website.Tests/Management/ManagementPortalLockTests.cs` (edit)

```diff
diff --git a/tests/Neba.Website.Tests/Management/ManagementPortalLockTests.cs b/tests/Neba.Website.Tests/Management/ManagementPortalLockTests.cs
--- a/tests/Neba.Website.Tests/Management/ManagementPortalLockTests.cs
+++ b/tests/Neba.Website.Tests/Management/ManagementPortalLockTests.cs
@@ -106,6 +106,21 @@ public sealed class ManagementPortalLockTests
         attributes.ShouldBeEmpty();
     }
 
+    [Fact(DisplayName = "The sample pages should be refused outside Development, where no module owns them")]
+    public void Lock_ShouldRefuseSamplePages_OutsideDevelopment()
+    {
+        // Arrange
+        var catalog = ManagementModuleCatalog.For(new HostingEnvironment { EnvironmentName = Environments.Production });
+        var routes = PortalPages().Select(entry => entry.Route).Where(route => route.Contains("/samples/", StringComparison.Ordinal)).ToList();
+
+        // Act
+        var policies = routes.SelectMany(route => Lock(route, catalog)).Select(attribute => attribute.Policy);
+
+        // Assert
+        routes.ShouldNotBeEmpty();
+        policies.ShouldAllBe(policy => policy == ManagementPortal.RefuseAllPolicy);
+    }
+
     [Fact(DisplayName = "Every portal page should declare the policy the lock would give it")]
     public void PortalPages_ShouldDeclareTheirPolicy()
     {
```


### Code: entry

The account menu on a wide screen. The phone layout hides the banner, and the account menu with it, so the link is also in the phone's navigation menu (confirmed by the product owner). No mock API change is needed.

`src/Neba.Website.Server/Layout/AccountMenu.razor` (edit)

```diff
diff --git a/src/Neba.Website.Server/Layout/AccountMenu.razor b/src/Neba.Website.Server/Layout/AccountMenu.razor
index f04067a0..c2ba9238 100644
--- a/src/Neba.Website.Server/Layout/AccountMenu.razor
+++ b/src/Neba.Website.Server/Layout/AccountMenu.razor
@@ -4,6 +4,7 @@
 @using Neba.Api.Contracts.Cache
 @using Neba.Api.Contracts.Security
 @using Neba.Website.Server.Account
+@using Neba.Website.Server.Management
 @using Neba.Website.Server.Services
 @implements IAsyncDisposable
 @inject IHttpContextAccessor HttpContextAccessor
@@ -25,6 +26,12 @@
             <nav class="account-dropdown" aria-label="Account">
                 <span class="account-email">@context.User.FindFirst(ClaimTypes.Email)?.Value</span>
                 <div class="account-divider"></div>
+                <AuthorizeView Policy="@ManagementPortal.AccessPolicy" Context="managementContext">
+                    <Authorized>
+                        <a class="account-dropdown-link" href="@ManagementPortal.HomeRoute" data-enhance-nav="false">Management</a>
+                        <div class="account-divider"></div>
+                    </Authorized>
+                </AuthorizeView>
                 <AuthorizeView Policy="@Permissions.CreateUser.PolicyName" Context="createUserContext">
                     <Authorized>
                         <a class="account-dropdown-link" href="/account/create-user" data-enhance-nav="false">Create User</a>
```

`src/Neba.Website.Server/Layout/NavMenu.razor` (edit)

```diff
diff --git a/src/Neba.Website.Server/Layout/NavMenu.razor b/src/Neba.Website.Server/Layout/NavMenu.razor
index b4822930..7cfeac40 100644
--- a/src/Neba.Website.Server/Layout/NavMenu.razor
+++ b/src/Neba.Website.Server/Layout/NavMenu.razor
@@ -1,5 +1,6 @@
 @rendermode InteractiveServer
 @implements IAsyncDisposable
+@using Neba.Website.Server.Management
 
 @inject NavigationManager Nav
 @inject IJSRuntime JS
@@ -86,6 +87,14 @@
                                     Centers
                                 </NavLink>
                             </li>
+                            @* The phone layout hides the banner, and the account menu with it, so this is the way in there. *@
+                            <AuthorizeView Policy="@ManagementPortal.AccessPolicy">
+                                <Authorized>
+                                    <li class="neba-nav-item nav-phone-only">
+                                        <a class="neba-nav-link" href="@ManagementPortal.HomeRoute" data-enhance-nav="false">Management</a>
+                                    </li>
+                                </Authorized>
+                            </AuthorizeView>
                         </ul>
                     </div>
                 </div>
```

`src/Neba.Website.Server/Layout/NavMenu.razor.css` (edit)

```diff
diff --git a/src/Neba.Website.Server/Layout/NavMenu.razor.css b/src/Neba.Website.Server/Layout/NavMenu.razor.css
index b6d18545..4e41972d 100644
--- a/src/Neba.Website.Server/Layout/NavMenu.razor.css
+++ b/src/Neba.Website.Server/Layout/NavMenu.razor.css
@@ -102,3 +102,10 @@
 .neba-nav-link[aria-haspopup] {
     cursor: pointer;
 }
+
+/* A wider screen has this link in the account menu. */
+@media (min-width: 768px) {
+    .nav-phone-only {
+        display: none;
+    }
+}
```

`tests/Neba.Website.Tests/Layout/AccountMenuTests.cs` (edit)

```diff
diff --git a/tests/Neba.Website.Tests/Layout/AccountMenuTests.cs b/tests/Neba.Website.Tests/Layout/AccountMenuTests.cs
index 696e86e6..804abc5e 100644
--- a/tests/Neba.Website.Tests/Layout/AccountMenuTests.cs
+++ b/tests/Neba.Website.Tests/Layout/AccountMenuTests.cs
@@ -13,6 +13,7 @@ using Neba.Api.Contracts.Security;
 using Neba.TestFactory.Attributes;
 using Neba.Website.Server.Account.Session;
 using Neba.Website.Server.Layout;
+using Neba.Website.Server.Management;
 using Neba.Website.Server.Notifications;
 using Neba.Website.Server.Services;
 
@@ -374,4 +375,35 @@ public sealed class AccountMenuTests : IDisposable
         _toastService.Current.Title.ShouldBe("Cache Clear Failed");
         _toastService.Current.Message.ShouldBe("Connection refused");
     }
+
+    [Fact(DisplayName = "Should show the Management link above the admin links to someone who may open the portal")]
+    public void Render_ShouldShowManagementLink_WhenPersonMayOpenPortal()
+    {
+        // Arrange
+        _authContext.SetAuthorized("staff@example.com");
+        _authContext.SetPolicies(ManagementPortal.AccessPolicy, Permissions.CreateUser.PolicyName);
+
+        // Act
+        var cut = _ctx.Render<AccountMenu>();
+
+        // Assert
+        var link = cut.Find("a[href='/management']");
+        link.TextContent.ShouldBe("Management");
+        link.GetAttribute("data-enhance-nav").ShouldBe("false");
+        cut.FindAll("a.account-dropdown-link")[0].ShouldBe(link);
+    }
+
+    [Fact(DisplayName = "Should not show the Management link to anyone else")]
+    public void Render_ShouldNotShowManagementLink_WhenPersonMayNotOpenPortal()
+    {
+        // Arrange
+        _authContext.SetAuthorized("staff@example.com");
+        _authContext.SetPolicies(Permissions.CreateUser.PolicyName);
+
+        // Act
+        var cut = _ctx.Render<AccountMenu>();
+
+        // Assert
+        cut.FindAll("a[href='/management']").ShouldBeEmpty();
+    }
 }
\ No newline at end of file
```

`tests/Neba.Website.Tests/Layout/NavMenuTests.cs` (edit)

```diff
diff --git a/tests/Neba.Website.Tests/Layout/NavMenuTests.cs b/tests/Neba.Website.Tests/Layout/NavMenuTests.cs
index 44ce2ca9..50101d03 100644
--- a/tests/Neba.Website.Tests/Layout/NavMenuTests.cs
+++ b/tests/Neba.Website.Tests/Layout/NavMenuTests.cs
@@ -1,4 +1,5 @@
 using Bunit;
+using Bunit.TestDoubles;
 
 using Microsoft.AspNetCore.Components;
 using Microsoft.AspNetCore.Hosting;
@@ -10,6 +11,7 @@ using Microsoft.JSInterop;
 
 using Neba.TestFactory.Attributes;
 using Neba.Website.Server.Layout;
+using Neba.Website.Server.Management;
 
 namespace Neba.Website.Tests.Layout;
 
@@ -19,13 +21,14 @@ public sealed class NavMenuTests : IDisposable
 {
     private readonly BunitContext _ctx;
     private readonly BunitJSModuleInterop _navMenuModule;
+    private readonly BunitAuthorizationContext _authContext;
 
     public NavMenuTests()
     {
         _ctx = new BunitContext();
         _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
         _navMenuModule = _ctx.JSInterop.SetupModule("./Layout/NavMenu.razor.js");
-        _ctx.AddAuthorization();
+        _authContext = _ctx.AddAuthorization();
 
         var mockWebHostEnvironment = new Mock<IWebHostEnvironment>(MockBehavior.Strict);
         mockWebHostEnvironment.Setup(x => x.EnvironmentName).Returns("Development");
@@ -294,4 +297,20 @@ public sealed class NavMenuTests : IDisposable
         // Assert
         logger.Collector.GetSnapshot().ShouldContain(r => r.Level == LogLevel.Warning);
     }
+
+    [Theory(DisplayName = "Should show the Management link, for the phone layout, only to someone who may open the portal")]
+    [InlineData(true, 1)]
+    [InlineData(false, 0)]
+    public void Render_ShouldShowManagementLink_OnlyWhenPersonMayOpenPortal(bool hasAccess, int expected)
+    {
+        // Arrange
+        _authContext.SetAuthorized("staff@example.com");
+        _authContext.SetPolicies(hasAccess ? [ManagementPortal.AccessPolicy] : []);
+
+        // Act
+        var cut = _ctx.Render<NavMenu>();
+
+        // Assert
+        cut.FindAll(".nav-phone-only a[href='/management'][data-enhance-nav=false]").Count.ShouldBe(expected);
+    }
 }
\ No newline at end of file
```

`tests/e2e/ManagementPortal.spec.ts` (new)

```ts
import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';

// The two sample modules, which exist in Development only, stand in for real ones until #303.
const PEOPLE = 'System.GetUsers';
const TAX = 'BackgroundJobs.ViewDashboard';

async function signIn(page: Page, ...permissions: string[]): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions.join(',')}`);
}

const menu = (page: Page) => page.getByRole('navigation', { name: 'Management' });
const isDrawer = (page: Page) => (page.viewportSize()?.width ?? 0) <= 900;

async function showMenu(page: Page): Promise<void> {
  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
}

async function expectNoAccess(page: Page, address: string): Promise<void> {
  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
  await expect(page.getByRole('link', { name: 'website@bowlneba.com' })).toBeVisible();
  expect(new URL(page.url()).pathname).toBe(address);
}

test.describe('Management Portal entry', () => {
  test.describe('on a wide screen', () => {
    test.use({ viewport: { width: 1200, height: 800 } });

    test('the account menu links to the portal for someone with a module', async ({ page }) => {
      await signIn(page, PEOPLE);
      await page.goto('/');

      await page.getByRole('button', { name: 'Account menu' }).hover();
      await page.locator('.account-dropdown').getByRole('link', { name: 'Management' }).click();

      await expect(page).toHaveURL('/management');
      await expect(page.getByRole('heading', { name: 'Home', level: 1 })).toBeVisible();
      await expect(menu(page)).toBeVisible();
    });

    test('there is no link for someone with no module', async ({ page }) => {
      await signIn(page, 'News.CreateArticle');
      await page.goto('/');
      await page.waitForSelector('.account-menu');

      await expect(page.locator('a[href="/management"]')).toHaveCount(0);
    });
  });

  test.describe('on a phone', () => {
    test.use({ viewport: { width: 390, height: 844 } });

    test('the navigation menu links to the portal for someone with a module', async ({ page }) => {
      await signIn(page, PEOPLE);
      await gotoInteractive(page, '/about');

      await page.getByRole('button', { name: 'Toggle navigation menu' }).click();
      await page.locator('.neba-nav-menu').getByRole('link', { name: 'Management' }).click();

      await expect(page).toHaveURL('/management');
      await expect(page.getByRole('button', { name: 'Open menu' })).toBeVisible();
      await expect(page.getByRole('button', { name: 'Account menu' })).toBeVisible();
    });

    test('there is no link for someone with no module', async ({ page }) => {
      await signIn(page, 'News.CreateArticle');
      await gotoInteractive(page, '/about');

      await page.getByRole('button', { name: 'Toggle navigation menu' }).click();

      await expect(page.locator('a[href="/management"]')).toHaveCount(0);
    });
  });

  test('a signed-out person goes to login, and Cancel there leaves for the public home page', async ({ page }) => {
    await page.goto('/management/samples/people');

    await expect(page).toHaveURL('/account/login?ReturnUrl=%2Fmanagement%2Fsamples%2Fpeople');
    await page.getByRole('link', { name: 'Cancel' }).click();
    await expect(page).toHaveURL('/');
  });

  test('Back to BowlNEBA returns to the public site', async ({ page }) => {
    await signIn(page, PEOPLE);
    await page.goto('/management');

    await page.getByRole('link', { name: 'Back to BowlNEBA' }).click();

    await expect(page).toHaveURL('/');
    await expect(page.locator('.neba-navbar')).toBeAttached();
  });

  test('the browser Back button does not bring the portal back after sign-out', async ({ page }) => {
    await signIn(page, PEOPLE);
    await page.goto('/management');
    await expect(page.getByRole('heading', { name: 'Home', level: 1 })).toBeVisible();
    await page.goto('/about');
    await page.context().clearCookies();

    await page.goBack();

    await expect(page).toHaveURL('/account/login?ReturnUrl=%2Fmanagement');
  });
});

test.describe('Management Portal access', () => {
  test('someone with one module sees that module only', async ({ page }) => {
    await signIn(page, PEOPLE);
    await gotoInteractive(page, '/management');

    await expect(page.getByRole('link', { name: /3\s*sample people need verification/ })).toBeVisible();
    await expect(page.getByText('sample thing keeps')).toHaveCount(0);
    await showMenu(page);
    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Sample people/]);
  });

  test('someone with both modules sees both, and Home opens the filtered list', async ({ page }) => {
    await signIn(page, PEOPLE, TAX);
    await gotoInteractive(page, '/management');

    await expect(page.getByRole('link', { name: /1\s*sample thing keeps the year from being ready/ })).toBeVisible();
    await expect(page.getByText('sample matches failed')).toHaveCount(0);
    await page.getByRole('link', { name: /sample people need verification/ }).click();

    await expect(page).toHaveURL('/management/samples/people?status=unverified');
    await expect(page.locator('table tbody tr')).toHaveCount(3);
  });

  for (const address of ['/management', '/management/samples/people', '/management/nothing-here']) {
    test(`someone with no module is refused at ${address}`, async ({ page }) => {
      await signIn(page, 'News.CreateArticle');

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      expect(response?.headers()['cache-control']).toBe('no-store');
      expect(response?.headers()['x-robots-tag']).toBe('noindex, nofollow');
      await expectNoAccess(page, address);
      await expect(page.getByRole('link', { name: 'Go to Management home' })).toHaveCount(0);
    });
  }

  for (const address of ['/management/samples/tax', '/management/nothing-here']) {
    test(`someone with another module is refused at ${address} and keeps their menu`, async ({ page }) => {
      await signIn(page, PEOPLE);

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      await expectNoAccess(page, address);
      await expect(page.getByRole('link', { name: 'Go to Management home' })).toBeVisible();
    });
  }

  test('a link inside the portal to a refused page shows the no-access page', async ({ page }) => {
    await signIn(page, PEOPLE, TAX);
    await gotoInteractive(page, '/management/samples/people');
    await signIn(page, PEOPLE);

    await showMenu(page);
    await menu(page).getByRole('link', { name: 'Sample tax' }).click();

    await expectNoAccess(page, '/management/samples/tax');
    await showMenu(page);
    await expect(menu(page).getByRole('link', { name: 'Sample tax' })).toHaveCount(0);
  });

  test('a person who may view but not act sees the data and no action', async ({ page }) => {
    await signIn(page, TAX);
    await page.goto('/management/samples/tax');

    await expect(page.getByText('The sample year is open.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Mark the year complete' })).toHaveCount(0);
  });

  test('a blocked action can be reached, says why, and works once nothing blocks it', async ({ page }) => {
    await signIn(page, TAX, 'Cache.Clear');
    await gotoInteractive(page, '/management/samples/tax');
    const action = page.getByRole('button', { name: 'Mark the year complete' });

    await action.focus();
    await expect(action).toBeFocused();
    await expect(action).toHaveAccessibleDescription('The sample payouts are not settled.');
    await page.keyboard.press('Enter');
    await expect(page.getByText('The sample year is open.')).toBeVisible();

    await page.getByRole('button', { name: 'Settle the payouts' }).click();
    await expect(action).not.toHaveAttribute('aria-disabled', 'true');
    await action.click();
    await expect(page.getByText('The sample year is complete.')).toBeVisible();
  });
});

test.describe('Management Portal drawer', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test.beforeEach(async ({ page }) => {
    await signIn(page, PEOPLE, TAX);
    await gotoInteractive(page, '/management');
  });

  test('keyboard: opens, holds focus, and gives it back on Escape', async ({ page }) => {
    const button = page.getByRole('button', { name: 'Open menu' });

    await button.focus();
    await page.keyboard.press('Enter');
    await expect(menu(page).getByRole('link', { name: 'Home' })).toBeFocused();
    await expect(page.locator('main')).toHaveAttribute('inert', '');

    await page.keyboard.press('Escape');
    await expect(button).toBeFocused();
    await expect(page.locator('main')).not.toHaveAttribute('inert');
  });

  test('closes after choosing a page', async ({ page }) => {
    await page.getByRole('button', { name: 'Open menu' }).click();
    await menu(page).getByRole('link', { name: 'Sample people' }).click();

    await expect(page.getByRole('heading', { name: 'Sample people', level: 1 })).toBeVisible();
    await expect(page.locator('#management-menu')).not.toBeInViewport();
    await expect(page.locator('main')).not.toHaveAttribute('inert');
  });

  test('closes on the backdrop', async ({ page }) => {
    await page.getByRole('button', { name: 'Open menu' }).click();
    await page.locator('[data-management-menu-close]').click({ position: { x: 380, y: 400 } });

    await expect(page.locator('#management-menu')).not.toBeInViewport();
  });
});
```


### Code: help page

After applying, run `npx playwright test --config=playwright.docs.config.ts management-portal` with nothing on ports 5151 and 5200. It writes `docs/help/images/management-portal/account-menu.png` and `home.png`; commit both.

`docs/help/management-portal.md` (new)

````markdown
# Management Portal

The Management Portal holds the staff work that bowlers never see. You see only the parts you have permission to use.

## Prerequisites

You need permission for at least one part of the portal. Without one, there is no **Management** link. See [`CanAccessManagementPortal`](../policies/can-access-management-portal.md).

## Getting there and back

1. Click the account icon at the top right, then click **Management**. On a phone, open the site's menu and tap **Management**.

   ![Account menu open with the Management link visible](images/management-portal/account-menu.png)

2. The portal opens on **Home**. The menu on the left lists the parts you may use. On a phone, tap the menu button at the top left to open it.

   ![Management home with work waiting](images/management-portal/home.png)

3. Click **Back to BowlNEBA** to return to the public site.

## Home

Home lists the work waiting for you, such as "12 addresses need verification". Click a line to open that work. When there is none, Home says **Nothing is waiting**.

## Buttons that are grayed out

A grayed-out button shows why beside it, and works once that is fixed. If you may look at something but not change it, the button is not there at all.

## Troubleshooting

| What you see | What it means |
| --- | --- |
| No **Management** link | You have no permission for any part of the portal. Email website@bowlneba.com if you need it. |
| "You don't have access to this page" | Your permissions do not cover that page, or it does not exist. If someone just gave you access, sign out and back in. |
| "Could not check …" on Home | That count did not load. Work may still be waiting. Click **Try again**. |

## Related

- [`docs/policies/README.md`](../policies/README.md): the permissions that open each part.
````

`tests/e2e/docs-screenshots/management-portal.spec.ts` (new)

```ts
import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';

/**
 * Generates the screenshots embedded in docs/help/management-portal.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const outDir = path.join('docs', 'help', 'images', 'management-portal');

async function waitForDropdownAnimation(page: Page): Promise<void> {
  await page.locator('.account-dropdown').evaluate(async (el) => {
    await Promise.all(el.getAnimations().map((animation) => animation.finished));
  });
}

test.describe('management-portal help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,BackgroundJobs.ViewDashboard');
  });

  test('account menu + home', async ({ page }) => {
    await page.goto('/');
    await page.waitForSelector('.account-menu');

    await page.getByRole('button', { name: 'Account menu' }).hover();
    const link = page.locator('.account-dropdown').getByRole('link', { name: 'Management' });
    await expect(link).toBeVisible();
    await waitForDropdownAnimation(page);

    await page.screenshot({ path: path.join(outDir, 'account-menu.png') });

    await link.click();
    await expect(page.getByText('sample people need verification')).toBeVisible();

    await page.screenshot({ path: path.join(outDir, 'home.png') });
  });
});
```


### Code: docs

`docs/architecture/management-portal.md` (from Phase 1), add at the end:

````markdown
## The website

Everything is in `src/Neba.Website.Server/Management/`, apart from the layout and sidebar in `Layout/` and `wwwroot/js/management-drawer.js`.

- **Module list** (`ManagementModuleCatalog`): drives the sidebar, Home, the portal policy and the lock. A module owns its route and every address below it.
- **The lock** (`MapManagementPortal`): each page under `/management` gets the policy of the module that owns its address, whatever the page declares. A page no module owns is refused. Declare `[Authorize(Policy = ...)]` on the page as well; `ManagementPortalLockTests` fails without it.
- **Refusal:** a 403 that shows the no-access page under the refused address, the same for a forbidden page and an unknown one. It needs `UseRouting()` after `UseManagementPortalStatusPages()`.
- **Headers:** every `/management` response carries `Cache-Control: no-store` and `X-Robots-Tag: noindex, nofollow`.
- **Layout:** `Management/_Imports.razor` sets it. The layout itself stays in `Layout/`: one that has itself as its layout never finishes rendering.
- **Home lines:** implement `IWaitingWorkSource` and register it as scoped. `WaitingWork` holds a count, a label and a link, and nothing else.
- **Parts for pages:** `ManagementPageHeader` (Create goes in its actions, not in `FabCreateButton`) and `BlockableButton`.
- **Page layouts:** a dense table for lists, or the list beside the work for lists people go through one by one. Facts beside the work for records, or stages across the top for work with steps. One reason a button is blocked goes beside it; several go in a bar above the work. Pictures: `docs/design/management-portal/`.

## The frame as a pattern

The frame may be used again. When tournament functionality is planned, settle whether it gets a portal of its own or lives in this one (the product owner leans toward this one). What exists to build on:

| Part | Depends on | Specific to Management |
| --- | --- | --- |
| `ManagementLayout`, drawer script | Theme tokens, `AccountMenu`, `ToastHost` | The name in the bar |
| `ManagementSidebar` | The catalog and the cookie's permissions | The home link |
| `ManagementModuleCatalog`, `ManagementModule` | `Permissions` | The list itself |
| `ManagementPortalConfiguration` | Cookie events, status pages, endpoint conventions | The `/management` prefix and the policy names |
| Home, `IWaitingWorkSource`, `WaitingWorkLoader` | The catalog | Nothing |

A second portal would make the prefix, the name and the policy names into parameters. Do not do that before there is one.

## What does not belong here

If there is a public page where the result shows, the edit stays on that page: news, sponsors, logos, Hall of Fame photos, documents, and creating or editing a tournament or Series. A Home line may link to such a page. The same action never lives in both places.
````

`docs/architecture/blazor.md`, replace the "Admin Routes" section:

````markdown
### Management Portal routes

Staff pages that bowlers never see live under `/management`. Their rules are in [management-portal.md](management-portal.md). The folder sets the layout and never the access: each page still declares its own `[Authorize(Policy = ...)]`.

Editing something on the page where people see it keeps that page's route, such as `/tournaments/{id}/edit`.
````

In the same file, change the two `/admin/tournaments` examples in "Project Structure" and "Naming Conventions" to the routes that exist (`/tournaments/new`, `/tournaments/{id}/edit`), and `AdminLayout` to `ManagementLayout`.

`docs/learnings/blazor-ui.md`, add at the end:

````markdown
### Refusing a page, and showing another in its place

- **`<NotAuthorized>` in `Routes.razor` does not catch a direct address.** Routes render on the server, so the authorization middleware refuses first and the Router never runs. Handle the refusal in the cookie events (`ManagementPortalConfiguration`).
- **`UseStatusCodePagesWithReExecute` inside `UseWhen` needs an explicit `UseRouting()` after it.** With the routing that `WebApplication` adds on its own, at the start of the pipeline, the second run reaches no endpoint and the response is a blank 404.
- **`HeadContent` in a layout is not safe for `noindex`:** a page's own `HeadContent` replaces it, and the interactive `HeadOutlet` can drop static content. Put the tag in `App.razor` and send the `X-Robots-Tag` header.
- **A layout must not sit in a folder whose `_Imports.razor` sets it as the layout.** It never finishes rendering.
- **The phone layout hides the banner and the account menu with it.** A link that staff need on a phone goes in `NavMenu` too.
- **A drawer must be visible before the script moves focus into it.** Transition `visibility` only on the way out.
- **A component parameter cannot use an internal type** (CS0053), since Razor components are public.
````

`docs/learnings/blazor-ui.md`, under "List Page "Add New" Pattern — Floating Action Button", change the first sentence's "Any admin-gated list page" to "Any admin-gated list page on the public site", and add at the end of that section:

````markdown
**Not in the Management Portal.** A list under `/management` puts Create in the page header, through `ManagementPageHeader`'s `Actions`, gated by the same `AuthorizeView`. There the header is plain and dense, so the contrast problem above does not arise, and a floating button would cover the last rows of the list.
````

`docs/learnings/testing.md`, add at the end:

````markdown
### A test host in `Neba.Website.Tests` must read no settings files

The project builds against the website and the API, so either one's `appsettings` files can land in its output folder, by build order. The API's Development file allows only the host `localhost`, so a host built with `CreateBuilder` or `CreateSlimBuilder` can answer 400 to `127.0.0.1` on one machine and work on another. Use `WebApplication.CreateEmptyBuilder` with `UseKestrelCore()` (see `ManagementPortalPipelineTests`).
````

`CLAUDE.md`, under "Blazor and UI", replace "Admin list pages add items through `FabCreateButton`." with:

````markdown
- Admin list pages on the public site add items through `FabCreateButton`. Lists under `/management` put Create in the page header (`ManagementPageHeader`), never floating.
````

`CLAUDE.md`, add under "Blazor and UI":

````markdown
- Pages under `/management` follow `docs/architecture/management-portal.md`: one permission opens a module, and every page belongs to a registered module. Login's `Cancel`, and anything else on a page with no render mode, must be a link: `@onclick` never runs there.
````

### Code: skills

Both copies of `new-blazor-page` (`.claude/skills/new-blazor-page/SKILL.md` and `.github/skills/new-blazor-page/SKILL.md`), by hand:

- Row "List page with a "add" button": add "(public site). Under `/management`, `ManagementPageHeader` with Create in `Actions`".
- Step 5, "Display": after the `FabCreateButton` sentence, add "Under `/management`, Create goes in the page header instead (`ManagementPageHeader`), never floating. Read `docs/architecture/management-portal.md` first."
- The checklist line that names `FabCreateButton`: make it "`neba-data-table` where it applies; `FabCreateButton` on the public site, header Create under `/management`".

`.claude/skills/feature-plan/SKILL.md`, the line that starts "Any FAB / list-page entry point needed": add "For a page under `/management`, Create goes in the page header instead (`docs/architecture/management-portal.md`)."

## Commit plan

Each commit builds and passes its own tests. The plan file and the design folder are committed already. Every code commit is one "Code:" section, applied with the script in "Implementing this plan". Every message ends with the attribution lines the session gives for commits.

1. **Set version to 1.5.0**
   - `Directory.Build.props`
   - Body: A pull request into release/v1.5.0 fails its version check otherwise.
   - Section: "Build". By hand.

2. **Keep the portal policy out of the API**
   - `tests/Neba.Api.Tests/Security/PolicyExtensionsTests.cs`, `tests/Neba.Api.Tests/Architecture/ManagementPortalPolicyTests.cs`
   - Body: An endpoint guarded by "any module" would let one module's holder into every other, so the API must never know the name.
   - Section: "API tests". By hand.

3. **Show a gutter ball on error pages**
   - `GutterBall`, `NotFound`, `Error`
   - Body: The portal's no-access page shares the image, so every error page looks alike.
   - Section: "Code: gutter ball"

4. **Add the Management Portal's modules**
   - `Management/` types, `Samples/SampleModules.cs`, two factories, catalog tests
   - Body: One list will drive the sidebar, Home, the policy and the lock, so they cannot disagree.
   - Section: "Code: modules"

5. **Make login's Cancel a link**
   - `Login.razor`, `ReturnUrlValidator.cs` and their tests
   - Body: The page has no circuit, so the button's click never ran.
   - Section: "Code: login cancel"

6. **Load and list waiting work**
   - `WaitingWorkGroup`, `WaitingWorkLoader`, `WaitingWorkList`, a factory and tests
   - Body: One slow or failed module must not break Home for the others, or read as nothing waiting.
   - Section: "Code: waiting work"

7. **Add the portal's page parts**
   - `ManagementPageHeader`, `BlockableButton`, `NoAccessMessage` and tests
   - Body: Every module page shares them.
   - Section: "Code: page parts"

8. **Add the portal's frame**
   - `ManagementLayout`, `ManagementSidebar`, `WebsiteVersion`, the drawer script, `MainLayout`, `App.razor` and tests
   - Body: The sidebar is drawn on the server on each load, so it never shows a module the person has lost.
   - Section: "Code: frame"

9. **Open the portal and refuse by default**
   - `ManagementPortalConfiguration`, Home, the no-access page, `Program.cs`, `Routes.razor`, `robots.txt` and tests
   - Body: The pages land with their lock, so no portal page ever exists without it.
   - Section: "Code: access"

10. **Add the sample module pages**
    - `Management/Samples/` pages and one lock test
    - Body: They stand in for real modules, in Development only, until #303.
    - Section: "Code: samples"

11. **Link to the portal from the site**
    - `AccountMenu`, `NavMenu`, their tests, `tests/e2e/ManagementPortal.spec.ts`
    - Body: Last of the code, so nothing links to the portal before it works. A phone hides the account menu, so its navigation menu has the link too.
    - Section: "Code: entry"

12. **Add the portal's help page**
    - `docs/help/management-portal.md`, two screenshots, the screenshot spec
    - Body: Home's help button opens it.
    - Section: "Code: help page"

13. **Document the portal's rules**
    - `docs/architecture/management-portal.md` (both halves in one file), `blazor.md`, `backend.md`, `permission-based-security.md`, `docs/policies/README.md`, `docs/policies/can-access-management-portal.md`, `docs/learnings/blazor-ui.md`, `docs/learnings/testing.md`, `CLAUDE.md`
    - Body: Every later module ticket follows them.
    - Sections: "Docs" in Phase 1 and "Code: docs". By hand.

14. **Teach the page skills the portal's Create button**
    - `.claude/skills/new-blazor-page/SKILL.md`, `.github/skills/new-blazor-page/SKILL.md`, `.claude/skills/feature-plan/SKILL.md`
    - Body: They tell every new list page to use the floating button, which the portal does not.
    - Section: "Code: skills". By hand.
