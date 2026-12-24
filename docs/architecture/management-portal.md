# Management Portal

Rules for every portal page, module and endpoint. The frame came with #293; modules come with their own tickets.

## What belongs here

A module belongs in the portal when only staff use it, it covers records or compliance work across many items, and it
has an owner and its own permissions. Editing something on the page where people see it stays on that page. Running one
tournament belongs in the Tournament Portal.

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
3. Add its entry to the module list. A module may be a link of its own with no group; when it has a group, ask the
   product owner for the name first.
4. Add its pages, its Home lines, its help page and its row in `docs/policies/README.md`.
5. Add its tests: opens with the permission, refused without it, refused by the API without it.

## Count endpoints

Home shows waiting work from one endpoint per module.

Exceptions: Earnings and 1099 Filing first list the tax years, because the API owns which year is current. Earnings then reads that year's counts; Filing reads the current and previous year's, for each form (1099-MISC and 1099-NEC). Pay has no Home line.

- A resource the module owns, on a standard REST route. It is not shaped for Home, and never combines two modules.
- Guarded by the module's view permission.
- Returns numbers only: no names, amounts or lists. It may return several counts.
- Never an `ICachedQuery`. The response is `no-store`.
- Returns 200 with zeros when nothing waits.

## The Pay module

Pay (`/management/tax/pay`, #301) sits in the **Tax Reporting** group between Earnings and 1099 Filing. `Tax.ViewReadiness` opens it; `Tax.EnterPay` adds the writes. Its year comes from the address. It is not paged: a year has a handful of payees, which is an accepted exception to the list rule below.

A module's page that needs more than the view permission, such as an add page, checks it inside the page with
`AuthorizeView`: the lock replaces whatever policy the page declares.

## Editing

- An edit two people could make at once uses optimistic concurrency.
- Data-entry pages use `DirtyFormGuard`.
- An action blocked by the state of the data shows disabled, with the reason beside it. The API refuses it too.
- Someone who may view but not act sees the data without the action.

## Lists

- Paged from day one. The list of fines (`/management/fines/list`) is an accepted exception: it has a handful of rows.
- Create goes in the page header and never floats: `ManagementPageHeader`'s `Actions`, inside the `AuthorizeView` for its permission. Do not use `FabCreateButton` here.
- Filter and page live in the address, so Home can link to the filtered list.

## Personal data

- No caching and `no-store` on anything personal or private.
- Home lines carry a number and a label, never a name or an amount.

## The website

Everything is in `src/Neba.Website.Server/Management/`, apart from the layout and sidebar in `Layout/` and `wwwroot/js/management-drawer.js`.

- **Module list** (`ManagementModuleCatalog`): drives the sidebar, Home, the portal policy and the lock. A module owns its route and every address below it.
- **System tools** (`Management/Tools/SystemTools.razor`): Background Jobs and Clear Cache are not pages. The catalog holds their permissions, so holding one opens the portal, and the sidebar draws them at the end of **System**. The component is interactive, unlike the rest of the sidebar.
- **The lock** (`MapManagementPortal`): each page under `/management` gets the policy of the module that owns its address, whatever the page declares. A page no module owns is refused. Declare `[Authorize(Policy = ...)]` on the page as well; `ManagementPortalLockTests` fails without it.
- **Refusal:** a 403 that shows the no-access page under the refused address, the same for a forbidden page and an unknown one. It needs `UseRouting()` after `UseManagementPortalStatusPages()`.
- **Headers:** every `/management` response carries `Cache-Control: no-store` and `X-Robots-Tag: noindex, nofollow`.
- **Layout:** `Management/_Imports.razor` sets it. The layout itself stays in `Layout/`: one that has itself as its layout never finishes rendering.
- **Home lines:** implement `IWaitingWorkSource` and register it as scoped. `WaitingWork` holds a count, a label and a link, and nothing else. Pass the cancellation token on: Home asks one source at a time, so a source that ignores it makes later modules show "Could not check" until it ends.
- **Parts for pages:** `ManagementPageHeader` (Create goes in its actions, not in `FabCreateButton`), `BlockableButton` and `ManagementPager`.
- **Page layouts:** a dense table for lists, or the list beside the work for lists people go through one by one. Facts beside the work for records, or stages across the top for work with steps. One reason a button is blocked goes beside it; several go in a bar above the work. Pictures: `docs/design/management-portal/`.

## The frame as a pattern

The [Tournament Portal](tournament-portal.md) uses the same frame. A change to a shared part changes both portals.

| Shared part | What it holds | What each portal passes |
| --- | --- | --- |
| `PortalFrame`, `management-drawer.js` | The bar, the drawer, the main area and the footer | The name, the sidebar, the way back, and its look |
| `PortalSidebar` | The look of the groups and links | The links |
| `PortalPipeline` | The response headers, and the no-access page in place of a refusal | Which addresses are its own, and its no-access route |
| `NoAccessMessage` | The no-access text | Its buttons, when Management's do not fit |
| `ManagementPageHeader` | The page title, help link and actions | Nothing |

Each portal keeps its own list of modules or areas, its own policies and its own lock on each page. `PortalFrame` reads
its colors from `--portal-*` custom properties, with Management's as the defaults.

## What does not belong here

Ask in order and stop at the first yes:

1. Does it cover many tournaments, or people outside a tournament? It belongs here.
2. Is it part of running one tournament: its setup, check-in, lanes, scores, finals, closing out? It belongs in the Tournament Portal.
3. Does it describe something to the people who read the site? The edit stays on the public page where it shows: news, sponsors, logos, documents, and creating or editing a tournament. A Home line may link to such a page.

Editing Hall of Fame photos stays on its page. Creating and editing a Series stays on its page too, and may move here later.

Public pages show a tournament's running data and never change it. The same action never lives in two places.

One exception: a pattern is added in **Oil Patterns** and by the quick add on the Tournament Portal's Lane Pattern
page, so a director is not sent away in the middle of setting a pattern. Both use the same fields
(`OilPatternFields`), endpoint and permission (`OilPatterns.Create`).

A second: a fine's payment made at a tournament is recorded in the Tournament Portal, and one made between tournaments in
**Fines**. Both use the same dialog, endpoint and permission (`Fines.RecordPayment`).
