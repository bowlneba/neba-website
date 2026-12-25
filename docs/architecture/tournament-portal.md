# Tournament Portal

Rules for every page and area of the Tournament Portal: the staff pages for running one tournament, at
`/tournaments/{id}/portal`. It uses the same frame as the [Management Portal](management-portal.md). What the portal will
hold, and why, is in the [design guide](../design/tournament-portal/README.md).

## Access

1. The API is the real gate. Hiding something on the website is not protection.
2. One permission opens an area: its view permission. Each action checks its own permission as well. The overview has
   actions of its own (truncate, cancel and delete), and their permissions open it: `TournamentPortal.OverviewPermissions`.
3. A permission covers every tournament.
4. `CanAccessTournamentPortal` passes for a person who may open at least one area or one of the overview's actions. It
   guards the overview and the link on the tournament's page alone. The API never uses it, because it would let one area's
   holder into every other.
   `ManagementPortalPolicyTests` enforces this.
5. Anything not listed is refused. A forbidden area, an address no area owns and a tournament that does not exist all
   answer 403 with the same page.

Opening the portal must never reveal what an area's permission hides. The overview shows a fact only when everyone who
may open the portal may see it, or shows it only to the holders of the permission for it. An unrevealed lane pattern is the
case to remember: the tournament's API response holds it. `PortalTournament` leaves it out, and `OverviewChecklist` asks
for it only for a holder of `Tournaments.SetLanePattern`.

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

An area that team tournaments have no use for sets `TournamentArea.HiddenForTeams`. The sidebar then leaves it out of a
team tournament. It hides the link only, so the page itself says why it has nothing to show.

## Placeholders

An area that only shows sample data sets `TournamentArea.IsPlaceholder`. The sidebar marks it with an asterisk and says
"(placeholder)" to a screen reader. No asterisk may reach production: build the area or remove it first (D-88).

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
