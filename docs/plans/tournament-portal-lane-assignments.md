# Tournament Portal: lane assignments

Shows staff each squad's lane pairs and bowlers in the Tournament Portal (#367). This release is read only. The page is laid out so that checking in, assigning, moving and removing bowlers can be added to it later.

## Implementing this plan

This file is about 2,900 lines. **Do not read it all.** Read, in this order:

1. This section.
2. "Decisions locked in during scoping", with its confirmed flow.
3. "Commit plan".
4. Only the sections the current commit needs (map below).

**When two parts disagree:** decisions, then the commit plan, then the code drafts, then #367 and the design guide. Where the repo's names differ from the plan's, the repo wins: fix the plan when you find one.

**State of the drafts.** Nothing has been compiled or run. Names were checked against the repo at `d58c78cf` on 2026-12-24. Each phase ends with a "To check while building" list. Phase 1's comes up in commit 4, and Phase 2's in commit 10. The test named there with a sign-in that lives a minute needs the full stack (`aspire start`), so do it once, after commit 10. Many tests are given as tables of cases, not code: write each case.

**For each commit:**

1. Read its entry and its sections.
2. Make the changes in this session.
3. Run `dotnet build`, then the tests below. Show failures, not whole logs.
4. Fix failures. Update the plan if the code moved away from it.
5. Stage the files by name, commit with the entry's subject and the session's attribution lines, and tick the box here and in the commit plan.

| Commits | Tests |
| --- | --- |
| 2 | `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Tournaments"`, then the same with `"Component=Api.RateLimiting"` (integration tests need Docker) |
| 3 | `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Security"` |
| 4 | `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Tournaments"` |
| 5, 6 | `dotnet test --project tests/Neba.Website.Tests`; for 5 also `npm run test:e2e -- tests/e2e/LaneAssignments.spec.ts`, which shows the public page still behaves the same |
| 7, 8 | `dotnet test --project tests/Neba.Website.Tests` |
| 9 | `npm run test:e2e -- tests/e2e/LaneAssignments.spec.ts tests/e2e/TournamentPortal.spec.ts` |
| 10 | `dotnet test --project tests/Neba.Website.Tests`, then `npm run test:e2e -- tests/e2e/TournamentPortal.spec.ts tests/e2e/PortalLaneAssignments.spec.ts` |
| 11 | `npm run docs:screenshots -- lane-assignments`, then look at each picture |
| After 13 | Everything once: `dotnet test`, then `npm run test:e2e` |

**Do not:**

- Spawn subagents.
- Add a migration, a feature flag, a domain event, or anything that changes a registration.
- Build the editing view or the side cut counts and colors. The mockups show both for later tickets. Do not fill a row with color: #377 needs the fill.
- Send age, gender, birth date, contact details or how anyone paid.
- Rename `ListSquadsAsync`, `SquadResponse`, `SquadId` or `StartsAt`. Fines (#321) uses them.
- Change what the public lane list shows or does.
- Start the page's reads through `DetachedTask`, or read through the public page's shared feed.
- Delete the other sample areas, or build the real portal overview.
- Push or open a pull request unless asked.

**Before specific commits:**

- **2:** check that the fines branch (#321) has not already added the squads route. If it has, use that one and skip this commit.
- **9:** check that base IDs ending in 8 and 9 are still free in `mock-api-server.ts`.
- **12:** take the next free D- number in the design guide.

**Commit to section map**

| Commit | Sections |
| --- | --- |
| 1 | None |
| 2 | Phase 1: "Contracts" (`SquadResponse`, `ListSquadsAsync`), "ListSquads", "Test factories" and "Tests" (the squads rows) |
| 3 | Phase 1: "Permission" (not the policy row), "Tests" (`SecurityRoleSeederTests` and the mock server's permissions) |
| 4 | Phase 1: "Contracts" (the rest), "ListRegistrations", "Test factories", "Tests", "To check while building"; the policy row in "Permission" |
| 5 | Phase 2: "Reading live"; "Unit and bUnit tests" (its first paragraph, and the `LiveReaderTests` row); "Docs" (`live-updates.md`) |
| 6 | Phase 2: "Shared pieces that change"; "Unit and bUnit tests" (`SquadOrder`, `LaneChanges`, `PortalSquad` and `SquadPicker` rows) |
| 7 | Phase 2: "View models", "Test factories"; "Unit and bUnit tests" (mapping and `RegistrationChanges` rows) |
| 8 | Phase 2: "Mockups", "Components"; "Unit and bUnit tests" (`SquadCounts`, `LanePairBox` and `RegistrationRow` rows) |
| 9 | Phase 2: "Playwright tests" (the mock server) |
| 10 | Phase 2: "Mockups", "The page", "Search", "Sidebar and sample pages", "Unit and bUnit tests" (the page and the sample area), "Playwright tests" (the specs), "To check while building"; "Docs" (`can-access-tournament-portal.md`) |
| 11 | Phase 2: "Docs" (help and `docs/policies/README.md`) |
| 12 | Phase 2: "Docs" (design guide and ubiquitous language) |
| 13 | None |

**Mockups** are in `docs/plans/mockups/tournament-portal-lane-assignments/`. `option-1.html` is the chosen layout; `option-2.html` was not chosen. Commits 8 and 10 use option 1 in its read-only view with "Side cuts" switched off. Compare the built page with it in light, dark and at 390px, 768px and 1280px wide.

**Progress**

- [x] 1. Plan the Lane Assignments page
- [x] 2. List a tournament's squads
- [x] 3. Add the View Registrations permission
- [x] 4. List a squad's registrations and lane pairs
- [x] 5. Move the live reading rules into LiveReader
- [x] 6. Share the current squad rule and the change wording
- [x] 7. Work out what the staff board shows
- [x] 8. Draw the lane pair boxes, counts and No lane yet list
- [x] 9. Give the mock API squads with registrations
- [x] 10. Replace the sample Lane Assignments page with the real one
- [x] 11. Explain the Lane Assignments page in the help
- [x] 12. Record the lane assignment decisions and define Re-entry
- [x] 13. Run dotnet format

## Decisions locked in during scoping

"The Software" is the management software, `nebamgmt-v3`. "PO" is the product owner. All dates are 2026-12-24 unless given.

### Scope

- **Read only.** The Software still assigns lanes. The page says so.
- **Not critical.** It changes no data and handles no money, so there are no separate performance or availability targets.
- **One page for check-in and lanes later** (D-14 in the design guide). The mockups show a read-only state and an editing state. Only the read-only state is built here.
- **Tournament Director is a guide, not a template.** Taken from it: the pair is the unit a bowler is dropped on, bowlers with no lane sit in a list beside the board, and every drag also has a "Move" button for phones and keyboards. Its source is the `bowlingmegabucks/tournament-director` repository, `web/src/features/lanes`.
- **No printing or copying** in this release (#367's Q10).
- **No team grouping.** Team tournaments show the same list as singles.

### Name and access

- **The page is called Lane Assignments** (PO, #367's Q1). It replaces the sample area of the same name and keeps its address, `/tournaments/{id}/portal/squads/{squadId}/lanes`.
- **New permission `Registrations.View`, "View Registrations"** (PO, #367's Q2). It opens the page and its API read, for every tournament. Admin, Webmaster, Manager and Tournament Director hold it. A new one is needed because the page shows who has not paid, which no current permission covers.
- **No new role.** A desk helper role waits for check-in.
- Checking in, assigning lanes and removing a bowler each get their own permission when they are built.

### What the page shows

- **One box for each pair of lanes** (PO), such as "Lanes 1-2", with its bowlers listed by spot. Empty lettered spots are not drawn. Later, staff drop on the pair and the website picks the letter (D-33). *Supersedes* the sample page and the mockup in `docs/plans/mockups/tournament-portal-frame/lane-assignments.html`, which draw every spot.
- **Every pair in the center shows, empty ones too.** They come from the lane ranges the website stores for the bowling center. A pair outside those ranges that holds a bowler still gets a box. With no center on the tournament, only pairs in use show. The most per pair then shows only for trios and Baker, because singles and doubles depend on the size of the center.
- **Each pair shows how full it is, such as "3 of 5"** (PO, #367's Q8). The Software does not store the most per pair. It works it out from the team size and the number of lanes in the center, and the website copies that rule for the number only, not the letters:

  | Team size | Under 32 lanes | 32 lanes or more |
  | --- | --- | --- |
  | 1 | 6 | 5 |
  | 2 | 6 | 4 |
  | 3 | 6 | 6 |
  | 5 (Baker) | 10 | 10 |

  Source: `GenerateLaneAssignments.Execute` in the Software. When the website assigns lanes, a number stored for each squad replaces this rule.
- **Lanes out of play cannot be shown** (#367's Q9). The Software keeps them in a cache, not its database. An empty pair says only that it is empty, never that it is open.
- **Reserved bowlers are marked**, with counts of paid and reserved (PO, #367's Q3).
- **A membership bought with the registration is marked**, with a count (PO).
- **Re-entries are counted** (PO): paid bowlers who also have a paid registration in an earlier squad of the same tournament. Default taken: the Software also counts an earlier reservation nobody paid. The website does not, because it keeps those after the tournament completes and a no-show is not an entry.
- **Side cut counts** (PO): paid bowlers in each of the tournament's side cuts. See below.
- **Hall of Famers are marked** (PO): the Hall of Fame logo sits beside the name, as on the champions page, with a count of paid ones beside the side cuts. Any category of induction counts, as it does on the champions page.
- **A bowler shows with their letter only, such as "C"** (PO), because the box already names the pair. The API still returns the lane number, which decides the pair.
- **Bowlers with no lane** (#367's Q7) are listed beside the board, only when there are any. The Software normally requires a lane, but one the website cannot read comes over blank. Once lanes are assigned here, the list always shows.
- **Bowlers in a side cut are highlighted in its color** (PO, 2026-12-24), as the Software's check-in list does. See below.
- **Memberships are already linked** (#367's Q5 and Q6). #375 did it: the registration points to the membership bought with it, and past check-ins came over with their links too.
- The API never sends a bowler's age, gender or birth date. #377 adds the name of the side cut each bowler falls in, to this staff endpoint only. *Supersedes* "it sends totals" from earlier in this plan's scoping. The public list never gets it.

### Side cut counts and colors

- They come from the tournament's own side cuts, set in the Tournament Portal by #377 (v1.6.0, under #305). *Supersedes* an earlier idea in this plan's scoping to hard-code the groups in the API.
- A bowler counts once, in the first side cut they fit, in the tournament's order: Women, Super Senior, Senior. Age is the age on the squad's date.
- The color fills the bowler's row, and a square of it sits beside that side cut's count, which explains the colors. It comes from the side cut's own record (`SideCut.Indicator`), never from the page's CSS. Stored today: Women `#F9A6D8`, Super Senior `#9298FB`, Senior `#FBF592`.
- A reserved bowler gets the color too, but only paid bowlers are counted. The Software colors every reservation green instead. Here the "Reserved" mark says that.
- Color is never the only sign: the row also names the side cut on hover and to screen readers.
- Default taken: this plan builds the page without the counts and colors, and #377 adds both to the API response and the page, because which side cuts a tournament has decides who is in one. Nothing else here needs #377.
- **This plan must leave the row's fill free for #377.** A search match gets a ring and bold text. A bowler who just moved gets a "Moved" tag. Neither may use a fill, or a Senior and a match would look the same.

### Live updates

- **The page updates by itself** (#367's Q4), using the signal #310 built (`docs/architecture/live-updates.md`). It opens no second connection from the browser.
- **It does not use the public list.** That list leaves out payment and bowler IDs, and returns nothing once a tournament ends. The staff read is its own endpoint.
- After the tournament ends the page still opens, with no live updates.

### Confirmed flow

1. The sidebar link opens the current or next squad, or the last one when every squad is done. The squad is in the address.
2. The top holds the squad picker, the live-update status, and a note that lanes are assigned in the Software.
3. The counts: paid, reserved, re-entries, memberships bought, pairs in use, side cuts (added by #377), and Hall of Famers.
4. The board: one box for each pair.
5. The "No lane yet" list, when someone is in it.
6. Find a bowler: the board stays in place and each match gets a ring. A line above gives the answer ("Dana Abbott, 11-12 C") and jumps to it. The public page hides everyone else, which would not suit a board staff drag onto.
7. When something changes, the page reads the squad again, tags the bowlers who moved, and keeps the search and the reader's place.
8. After the tournament ends, the page still opens.

**What it needs from the API:** the tournament's squads, for the picker, and one squad's bowlers, pairs and counts. It reads both on load, and the squad again after each change.

## Phase 1: API

*(Functional draft confirmed 2026-12-24. Code draft confirmed 2026-12-24. The code has not been compiled or run.)*

Read only: no domain change, no database change, no migration and no change to the Software.

| Route | Who | Gives |
| --- | --- | --- |
| `GET /tournaments/{id}/squads` | Anyone | The tournament's squads in the order they bowl: ID and start time. Works after the tournament ends |
| `GET /tournaments/{id}/squads/{squadId}/registrations` | `Registrations.View` | One squad's registrations, and the lane pairs with the most each can hold |

- The squads route is public because it holds nothing private: the public lane list already gives out squad IDs and times. Fines (#321) and squad scores (#368) need the same list under other permissions.
- **The squads route is its own commit, ahead of the rest** (PO), because fines (#321) uses it too. Its agreed names are `ITournamentsApi.ListSquadsAsync` and `SquadResponse`, with `SquadId` and `StartsAt` (a `DateTimeOffset` in Eastern time). Do not change them without changing #321.
- Registrations are their own resource, so checking in, moving and removing can be added at the same address later (`POST`, `PUT`, `DELETE`).
- A squad that is not in the tournament answers 404, the same as one that does not exist.
- Neither is cached: each copy of the API has its own memory, and another copy would go on giving out old lanes after a change.
- No totals are sent. The page counts from the list, so the counts and the list come from one read. Hall of Famers and side cuts count paid bowlers only, while their marks show on reserved ones too.
- The answer never holds age, gender, birth date, contact details, or how anyone paid.
- **Live updates need no API work.** The save already sends the "lanes changed" signal for any change to a registration, squad or tournament, including paying. A renamed bowler, a deleted membership or a new Hall of Fame induction sends none, so the page also reads again every 60 seconds.

### Permission

`src/Neba.Api.Contracts/Security/Permission.cs`, after `VerifyBowlingCenterAddress`:

```csharp
    /// <summary>
    /// Permission to see a tournament's registrations: who is in each squad, their lanes, and who has not paid.
    /// Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ViewRegistrations = new("Registrations.View", "View Registrations");
```

`src/Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs`: add `Permissions.ViewRegistrations,` after `Permissions.SetLanePattern,` in the Webmaster, Manager and Tournament Director lists. Admin gets it through `Permissions.List`.

`docs/policies/README.md`, a row after `Permission:Memberships.View`:

```markdown
| `Permission:Registrations.View` | Dynamic (single permission) | Caller holds `Registrations.View`; Admin (through `Permissions.List`), Webmaster, Manager and Tournament Director (seeded) | `ListRegistrationsEndpoint` (`GET /tournaments/{id}/squads/{squadId}/registrations`), which shows who has not paid. `ListSquadsEndpoint` (`GET /tournaments/{id}/squads`) is public | — |
```

Phase 2 adds the page and its help link to this row.

`docs/go-live/v1.6.0.md`, a new section:

```markdown
## Lane assignments in the Tournament Portal (#367)

- [ ] After the deploy: tell Admins, Webmasters, Managers and Tournament Directors to sign in again to get
      `Registrations.View`.
```

### Contracts

`src/Neba.Api.Contracts/Tournaments/ListSquads/SquadResponse.cs`:

```csharp
namespace Neba.Api.Contracts.Tournaments.ListSquads;

/// <summary>One of a tournament's squads.</summary>
public sealed record SquadResponse
{
    /// <summary>The squad's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2Y</example>
    public required string SquadId { get; init; }

    /// <summary>When the squad starts, with the offset of Eastern time on that day.</summary>
    /// <example>2027-01-09T09:00:00-05:00</example>
    public required DateTimeOffset StartsAt { get; init; }
}
```

`src/Neba.Api.Contracts/Tournaments/ListRegistrations/SquadRegistrationsResponse.cs`:

```csharp
namespace Neba.Api.Contracts.Tournaments.ListRegistrations;

/// <summary>One squad's registrations and lane pairs.</summary>
public sealed record SquadRegistrationsResponse
{
    /// <summary>The squad's registrations in lane then spot order. Those with no lane come last, by name.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<RegistrationResponse> Registrations { get; init; }

    /// <summary>Every pair of lanes in the center, and any other pair a bowler is on, in lane order.</summary>
    /// <example>[{"firstLane":1,"maxBowlers":5}]</example>
    public required IReadOnlyCollection<LanePairResponse> LanePairs { get; init; }

    /// <summary>False when the center or its lanes are not known. The pairs are then only those with a bowler on them.</summary>
    /// <example>true</example>
    public required bool AllPairsKnown { get; init; }
}
```

`src/Neba.Api.Contracts/Tournaments/ListRegistrations/RegistrationResponse.cs`:

```csharp
namespace Neba.Api.Contracts.Tournaments.ListRegistrations;

/// <summary>One bowler's registration in a squad. For staff only: it says who has not paid.</summary>
public sealed record RegistrationResponse
{
    /// <summary>The registration's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2Z</example>
    public required string RegistrationId { get; init; }

    /// <summary>The bowler's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W30</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's display name.</summary>
    /// <example>Jane Smith</example>
    public required string BowlerName { get; init; }

    /// <summary>"Reserved" (not paid) or "Paid".</summary>
    /// <example>Paid</example>
    public required string Status { get; init; }

    /// <summary>The lane the bowler starts on, or null when none is assigned.</summary>
    /// <example>5</example>
    public required int? LaneNumber { get; init; }

    /// <summary>The spot, one or two capital letters, or null when no lane is assigned.</summary>
    /// <example>A</example>
    public required string? SpotLetter { get; init; }

    /// <summary>Whether the bowler bought a membership with this registration.</summary>
    /// <example>false</example>
    public required bool BoughtMembership { get; init; }

    /// <summary>Whether this is paid and the bowler also paid for an earlier squad of the same tournament.</summary>
    /// <example>false</example>
    public required bool IsReentry { get; init; }

    /// <summary>Whether the bowler is in the NEBA Hall of Fame, in any category.</summary>
    /// <example>false</example>
    public required bool HallOfFame { get; init; }
}
```

`src/Neba.Api.Contracts/Tournaments/ListRegistrations/LanePairResponse.cs`:

```csharp
namespace Neba.Api.Contracts.Tournaments.ListRegistrations;

/// <summary>Two lanes bowled as a pair.</summary>
public sealed record LanePairResponse
{
    /// <summary>The pair's first, odd lane. The other is the next one up.</summary>
    /// <example>1</example>
    public required int FirstLane { get; init; }

    /// <summary>The most bowlers the pair holds, or null when the center's size is not known.</summary>
    /// <example>5</example>
    public required int? MaxBowlers { get; init; }
}
```

`src/Neba.Api.Contracts/Tournaments/ITournamentsApi.cs`, after `ListLaneAssignmentsAsync`, with usings for the two new namespaces:

```csharp
    /// <summary>
    /// Gets the tournament's squads in the order they bowl.
    /// </summary>
    /// <param name="tournamentId">The tournament's ID.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    [Get("/tournaments/{tournamentId}/squads")]
    Task<IApiResponse<CollectionResponse<SquadResponse>>> ListSquadsAsync(
        string tournamentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets one squad's registrations and lane pairs. For staff.
    /// </summary>
    /// <param name="tournamentId">The tournament's ID.</param>
    /// <param name="squadId">The squad's ID.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    [Get("/tournaments/{tournamentId}/squads/{squadId}/registrations")]
    Task<IApiResponse<SquadRegistrationsResponse>> ListRegistrationsAsync(
        string tournamentId,
        string squadId,
        CancellationToken cancellationToken = default);
```

### ListSquads

In `src/Neba.Api/Features/Tournaments/ListSquads/`. One file for each type.

```csharp
// SquadDto.cs
internal sealed record SquadDto
{
    public required SquadId SquadId { get; init; }

    public required DateTimeOffset StartsAt { get; init; }
}

// ListSquadsQuery.cs
/// <summary>
/// Not an <c>ICachedQuery</c>, for the reason on <c>ListLaneAssignmentsQuery</c>: another copy of the API would keep
/// giving out an old start time.
/// </summary>
internal sealed record ListSquadsQuery
    : IQuery<ErrorOr<IReadOnlyCollection<SquadDto>>>
{
    public required TournamentId TournamentId { get; init; }
}

// ListSquadsRequest.cs
internal sealed class ListSquadsRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }
}
```

`ListSquadsRequestValidator.cs` is `ListLaneAssignmentsRequestValidator` with the prefix `ListSquadsRequest` on its three error codes.

`ListSquadsQueryHandler.cs`:

```csharp
internal sealed class ListSquadsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListSquadsQuery, ErrorOr<IReadOnlyCollection<SquadDto>>>
{
    public async Task<ErrorOr<IReadOnlyCollection<SquadDto>>> HandleAsync(
        ListSquadsQuery query, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == query.TournamentId)
            .Select(tournament => new
            {
                Squads = tournament.Squads
                    .Select(squad => new { squad.Id, squad.BowlingDateTimeUtc })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(query.TournamentId);
        }

        // An array, not a collection expression: ErrorOr converts from a class, never from an interface.
        return tournament.Squads
            .OrderBy(squad => squad.BowlingDateTimeUtc)
            .Select(squad => new SquadDto
            {
                SquadId = squad.Id,
                StartsAt = TimeZoneInfo.ConvertTime(squad.BowlingDateTimeUtc, EasternTimeZone.Instance)
            })
            .ToArray();
    }
}
```

`ListSquadsEndpoint.cs`:

```csharp
internal sealed class ListSquadsEndpoint(
    IQueryHandler<ListSquadsQuery, ErrorOr<IReadOnlyCollection<SquadDto>>> queryHandler)
    : Endpoint<ListSquadsRequest, CollectionResponse<SquadResponse>>
{
    public override void Configure()
    {
        Get("{id}/squads");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

        AllowAnonymous();

        Description(description => description
            .WithName("ListSquads")
            .WithTags("Public")
            .Produces<CollectionResponse<SquadResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(ListSquadsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListSquadsQuery { TournamentId = new TournamentId(req.TournamentId) }, ct);

        if (result.IsError)
        {
            foreach (var error in result.Errors)
            {
                AddError(error.Description, error.Code);
            }

            await Send.ErrorsAsync(
                result.FirstError.Type == ErrorType.NotFound
                    ? StatusCodes.Status404NotFound
                    : StatusCodes.Status500InternalServerError,
                ct);

            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new CollectionResponse<SquadResponse>
            {
                Items = [.. result.Value.Select(squad => new SquadResponse
                {
                    SquadId = squad.SquadId.Value.ToString(),
                    StartsAt = squad.StartsAt
                })]
            },
            ct);
    }
}
```

`ListSquadsSummary.cs` follows `ListLaneAssignmentsSummary`: typed responses for 200, 400, 404 and 429, and an example request.

- Summary: "Lists a tournament's squads."
- Description: "Returns the squads in the order they bowl, with Eastern start times. Still answers after the tournament ends."

It joins the `tournament-page` rate limit. In `docs/architecture/live-updates.md`, under "Endpoints", "with the two other routes the tournament page calls" becomes "with the tournament, eligible bowlers and squads routes".

### ListRegistrations

In `src/Neba.Api/Features/Tournaments/ListRegistrations/`. One file for each type.

```csharp
// SquadRegistrationsDto.cs
internal sealed record SquadRegistrationsDto
{
    public required IReadOnlyCollection<RegistrationDto> Registrations { get; init; }

    public required IReadOnlyCollection<LanePairDto> LanePairs { get; init; }

    public required bool AllPairsKnown { get; init; }
}

// RegistrationDto.cs
internal sealed record RegistrationDto
{
    public required RegistrationId Id { get; init; }

    public required BowlerId BowlerId { get; init; }

    public required string BowlerName { get; init; }

    public required string Status { get; init; }

    public required int? LaneNumber { get; init; }

    public required string? SpotLetter { get; init; }

    public required bool BoughtMembership { get; init; }

    public required bool IsReentry { get; init; }

    public required bool HallOfFame { get; init; }
}

// LanePairDto.cs
internal sealed record LanePairDto
{
    public required int FirstLane { get; init; }

    public required int? MaxBowlers { get; init; }
}

// ListRegistrationsQuery.cs
/// <summary>Not an <c>ICachedQuery</c>, for the reason on <c>ListLaneAssignmentsQuery</c>.</summary>
internal sealed record ListRegistrationsQuery
    : IQuery<ErrorOr<SquadRegistrationsDto>>
{
    public required TournamentId TournamentId { get; init; }

    public required SquadId SquadId { get; init; }
}

// ListRegistrationsRequest.cs
internal sealed class ListRegistrationsRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }

    [BindFrom("squadId")]
    public required string SquadId { get; set; }
}
```

`ListRegistrationsRequestValidator.cs` has the same three rules for each ID. Codes: `ListRegistrationsRequest.TournamentIdRequired`, `.TournamentIdInvalidLength`, `.TournamentIdInvalidFormat`, and the same three starting `.SquadId`.

`LanePairCapacity.cs`:

```csharp
/// <summary>
/// The most bowlers a pair of lanes holds, by the management software's rule. The software stores no number, so this
/// copies how it works one out. Remove it when a squad stores its own.
/// </summary>
internal static class LanePairCapacity
{
    private const int LargeCenterLanes = 32;

    /// <param name="teamSize">The tournament type's team size.</param>
    /// <param name="lanesInCenter">The center's lane count, or null when it is not known.</param>
    /// <returns>The most bowlers, or null when it depends on a lane count that is not known.</returns>
    public static int? For(int teamSize, int? lanesInCenter)
        => (teamSize, lanesInCenter) switch
        {
            (5, _) => 10,
            (3, _) => 6,
            (_, null) => null,
            (2, >= LargeCenterLanes) => 4,
            (_, >= LargeCenterLanes) => 5,
            _ => 6
        };
}
```

`ListRegistrationsQueryHandler.cs`:

```csharp
internal sealed class ListRegistrationsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListRegistrationsQuery, ErrorOr<SquadRegistrationsDto>>
{
    public async Task<ErrorOr<SquadRegistrationsDto>> HandleAsync(
        ListRegistrationsQuery query, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == query.TournamentId)
            .Select(tournament => new
            {
                tournament.TournamentType,
                tournament.BowlingCenterId,
                Squads = tournament.Squads
                    .Select(squad => new { squad.Id, squad.BowlingDateTimeUtc })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(query.TournamentId);
        }

        var squad = tournament.Squads.Find(squad => squad.Id == query.SquadId);

        if (squad is null)
        {
            return TournamentErrors.SquadNotFound(query.SquadId);
        }

        var earlierSquadIds = tournament.Squads
            .Where(other => other.BowlingDateTimeUtc < squad.BowlingDateTimeUtc)
            .Select(other => other.Id)
            .ToList();

        var rows = await appDbContext.Registrations
            .AsNoTracking()
            .Where(registration => registration.SquadId == query.SquadId)
            .Select(registration => new
            {
                registration.Id,
                registration.BowlerId,
                registration.Bowler.Name,
                registration.Status,
                LaneNumber = registration.LaneAssignment != null ? (int?)registration.LaneAssignment.LaneNumber : null,
                SpotLetter = registration.LaneAssignment != null ? registration.LaneAssignment.SpotLetter : null,
                BoughtMembership = registration.BowlerMembershipId != null,
                // Paid both times. An earlier reservation nobody paid is a no-show, not an entry.
                IsReentry = registration.Status == RegistrationStatus.Paid
                    && appDbContext.Registrations.Any(earlier =>
                        earlier.BowlerId == registration.BowlerId
                        && earlier.Status == RegistrationStatus.Paid
                        && earlierSquadIds.Contains(earlier.SquadId)),
                HallOfFame = appDbContext.HallOfFameInductions.Any(induction => induction.BowlerId == registration.BowlerId)
            })
            .ToListAsync(cancellationToken);

        var laneRanges = await ListLaneRangesAsync(tournament.BowlingCenterId, cancellationToken);

        int? lanesInCenter = laneRanges.Count == 0 ? null : laneRanges.Sum(range => range.PairCount * 2);
        var maxBowlers = LanePairCapacity.For(tournament.TournamentType.TeamSize, lanesInCenter);

        return new SquadRegistrationsDto
        {
            Registrations =
            [
                // Sorted here, not in SQL, so the order does not depend on the database collation.
                .. rows
                    .OrderBy(row => row.LaneNumber is null)
                    .ThenBy(row => row.LaneNumber)
                    .ThenBy(row => row.SpotLetter?.Length)
                    .ThenBy(row => row.SpotLetter, StringComparer.Ordinal)
                    .ThenBy(row => row.Name.LastName, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(row => row.Name.FirstName, StringComparer.OrdinalIgnoreCase)
                    .Select(row => new RegistrationDto
                    {
                        Id = row.Id,
                        BowlerId = row.BowlerId,
                        BowlerName = row.Name.ToDisplayName(),
                        Status = row.Status.Name,
                        LaneNumber = row.LaneNumber,
                        SpotLetter = row.SpotLetter,
                        BoughtMembership = row.BoughtMembership,
                        IsReentry = row.IsReentry,
                        HallOfFame = row.HallOfFame
                    })
            ],
            LanePairs =
            [
                // A bowler can be on a pair the stored ranges leave out. That pair must still show.
                .. laneRanges
                    .SelectMany(range => range.LanePairs())
                    .Select(pair => pair.OddLane)
                    .Union(rows.Where(row => row.LaneNumber is not null).Select(row => FirstLaneOf(row.LaneNumber!.Value)))
                    .Order()
                    .Select(firstLane => new LanePairDto { FirstLane = firstLane, MaxBowlers = maxBowlers })
            ],
            AllPairsKnown = laneRanges.Count > 0
        };
    }

    private async Task<IReadOnlyCollection<LaneRange>> ListLaneRangesAsync(
        CertificationNumber? bowlingCenterId, CancellationToken cancellationToken)
        => bowlingCenterId is null
            ? []
            : await appDbContext.BowlingCenters
                // A past tournament's center may have closed since.
                .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
                .AsNoTracking()
                .Where(center => center.CertificationNumber == bowlingCenterId)
                .SelectMany(center => center.Lanes.Ranges)
                .ToListAsync(cancellationToken);

    private static int FirstLaneOf(int lane)
        => lane % 2 == 0 ? lane - 1 : lane;
}
```

`ListRegistrationsEndpoint.cs`:

```csharp
internal sealed class ListRegistrationsEndpoint(
    IQueryHandler<ListRegistrationsQuery, ErrorOr<SquadRegistrationsDto>> queryHandler)
    : Endpoint<ListRegistrationsRequest, SquadRegistrationsResponse>
{
    public override void Configure()
    {
        Get("{id}/squads/{squadId}/registrations");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewRegistrations.PolicyName);
        PreProcessor<NoStorePreProcessor<ListRegistrationsRequest>>();

        Description(description => description
            .WithName("ListRegistrations")
            .WithTags("Admin")
            .Produces<SquadRegistrationsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(ListRegistrationsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListRegistrationsQuery
            {
                TournamentId = new TournamentId(req.TournamentId),
                SquadId = new SquadId(req.SquadId)
            },
            ct);

        if (result.IsError)
        {
            foreach (var error in result.Errors)
            {
                AddError(error.Description, error.Code);
            }

            await Send.ErrorsAsync(
                result.FirstError.Type == ErrorType.NotFound
                    ? StatusCodes.Status404NotFound
                    : StatusCodes.Status500InternalServerError,
                ct);

            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new SquadRegistrationsResponse
            {
                Registrations = [.. result.Value.Registrations.Select(registration => new RegistrationResponse
                {
                    RegistrationId = registration.Id.Value.ToString(),
                    BowlerId = registration.BowlerId.Value.ToString(),
                    BowlerName = registration.BowlerName,
                    Status = registration.Status,
                    LaneNumber = registration.LaneNumber,
                    SpotLetter = registration.SpotLetter,
                    BoughtMembership = registration.BoughtMembership,
                    IsReentry = registration.IsReentry,
                    HallOfFame = registration.HallOfFame
                })],
                LanePairs = [.. result.Value.LanePairs.Select(pair => new LanePairResponse
                {
                    FirstLane = pair.FirstLane,
                    MaxBowlers = pair.MaxBowlers
                })],
                AllPairsKnown = result.Value.AllPairsKnown
            },
            ct);
    }
}
```

`PermissionCatalog` is the alias other endpoints use: `using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;`.

`ListRegistrationsSummary.cs` has typed responses for 200, 400, 401, 403 and 404, and an example with one paid bowler on a lane, one reserved bowler with no lane, and two pairs.

- Summary: "Lists a squad's registrations and lane pairs."
- Description: "For staff. Returns every bowler in the squad, reserved or paid, with their lane if they have one, and every pair of lanes with the most it holds. Still answers after the tournament ends."

### Test factories

In `tests/Neba.TestFactory/Tournaments/`, each with `Create()` and `Bogus()`. DTO factories are `internal` on their methods, as `LaneAssignmentDtoFactory` is.

| Factory | Defaults |
| --- | --- |
| `SquadDtoFactory`, `SquadResponseFactory` | A fixed squad ID and 9:00 AM Eastern on 2025-10-04. `Bogus` puts squads 4 hours apart |
| `RegistrationDtoFactory`, `RegistrationResponseFactory` | Paid, lane 12, spot A, no membership, not a re-entry, not in the Hall of Fame. `hasLane: false` clears lane and spot together. `Bogus` gives each bowler their own spot |
| `LanePairDtoFactory`, `LanePairResponseFactory` | First lane 1, 5 bowlers. `Bogus` gives pairs in a row |
| `SquadRegistrationsDtoFactory`, `SquadRegistrationsResponseFactory` | One registration and the pair it is on (lanes 11-12), `AllPairsKnown` true |

`maxBowlers` can be null, so the lane pair factories take `bool hasMax = true`, as `RegistrationFactory` does with `hasLane`.

### Tests

All in `tests/Neba.Api.Tests/`, with the Component trait `Tournaments`.

`Features/Tournaments/ListRegistrations/LanePairCapacityTests.cs`:

```csharp
[UnitTest]
[Component("Tournaments")]
public sealed class LanePairCapacityTests
{
    [Theory(DisplayName = "The most bowlers on a pair should follow the management software's rule")]
    [InlineData(1, 31, 6, TestDisplayName = "Singles, 31 lanes")]
    [InlineData(1, 32, 5, TestDisplayName = "Singles, 32 lanes")]
    [InlineData(2, 31, 6, TestDisplayName = "Doubles, 31 lanes")]
    [InlineData(2, 32, 4, TestDisplayName = "Doubles, 32 lanes")]
    [InlineData(3, 31, 6, TestDisplayName = "Trios, 31 lanes")]
    [InlineData(3, 32, 6, TestDisplayName = "Trios, 32 lanes")]
    [InlineData(5, 31, 10, TestDisplayName = "Baker, 31 lanes")]
    [InlineData(5, 32, 10, TestDisplayName = "Baker, 32 lanes")]
    [InlineData(1, null, null, TestDisplayName = "Singles, lanes not known")]
    [InlineData(2, null, null, TestDisplayName = "Doubles, lanes not known")]
    [InlineData(3, null, 6, TestDisplayName = "Trios, lanes not known")]
    [InlineData(5, null, 10, TestDisplayName = "Baker, lanes not known")]
    public void For_ShouldFollowTheSoftwareRule(int teamSize, int? lanesInCenter, int? expected)
    {
        // Arrange

        // Act
        var result = LanePairCapacity.For(teamSize, lanesInCenter);

        // Assert
        result.ShouldBe(expected);
    }
}
```

`Features/Tournaments/ListRegistrations/ListRegistrationsQueryHandlerTests.cs` is an integration test on `AppDbContextFixture`, set up as `ListLaneAssignmentsQueryHandlerTests` is. The re-entry test and the seeding it needs:

```csharp
    [Theory(DisplayName = "A re-entry should need this squad and an earlier one both paid")]
    [InlineData("Paid", "Paid", true, TestDisplayName = "Both paid")]
    [InlineData("Reserved", "Paid", false, TestDisplayName = "Earlier one not paid")]
    [InlineData("Paid", "Reserved", false, TestDisplayName = "This one not paid")]
    public async Task HandleAsync_ShouldMarkReentry_OnlyWhenBothArePaid(string earlier, string current, bool expected)
    {
        // Arrange
        var tournament = await SeedTournamentAsync([Morning, Morning.AddHours(4)]);
        var squads = tournament.Squads.OrderBy(squad => squad.BowlingDateTimeUtc).ToArray();
        var bowler = await SeedBowlerAsync();
        await SeedRegistrationAsync(squads[0].Id, bowler, RegistrationStatus.FromName(earlier));
        await SeedRegistrationAsync(squads[1].Id, bowler, RegistrationStatus.FromName(current));

        // Act
        var result = await HandleAsync(tournament.Id, squads[1].Id);

        // Assert
        result.Value.Registrations.Single().IsReentry.ShouldBe(expected);
    }

    private async Task<Bowler> SeedBowlerAsync(string? firstName = null, string? lastName = null, bool withMembership = false)
    {
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: firstName, lastName: lastName), legacyId: ++_legacyId);

        if (withMembership)
        {
            bowler.AddMembership(MembershipType.New, new DateOnly(2025, 1, 1)).IsError.ShouldBeFalse();
        }

        _dbContext.Add(bowler);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    private async Task SeedRegistrationAsync(
        SquadId squadId, Bowler bowler, RegistrationStatus? status = null, short? lane = null, string? spot = null,
        BowlerMembershipId? membershipId = null)
    {
        _dbContext.Add(RegistrationFactory.Create(
            squadId,
            bowler.Id,
            status,
            lane is null ? null : LaneAssignmentFactory.Create(lane, spot),
            membershipId,
            legacyId: ++_legacyId,
            hasLane: lane is not null));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
```

`SeedTournamentAsync` also takes a `tournamentType` and a `BowlingCenter?`. It saves the center first and passes its `CertificationNumber` as `bowlingCenterId`. The other cases in this file:

| Case | Expected |
| --- | --- |
| Lanes 10, 2, 1, seeded in that order | 1, 2, 10 |
| Spots EE and AA on lane 6, C and A on lane 5 | A, C, AA, EE |
| Two bowlers on one spot | Both, by last then first name, ignoring case |
| Bowlers with no lane | Last, by last name; lane and spot both null |
| Reserved and paid | Each with its status name |
| Membership bought, and not | True, and false |
| In the Hall of Fame for each category, inducted twice, and not inducted | True, true once with one row, and false |
| Same bowler in a later squad, paid | Not a re-entry |
| Same bowler paid in another tournament that day | Not a re-entry |
| Center with lanes 1-10, bowlers only on 3-4 | Pairs 1, 3, 5, 7, 9, each holding 6 |
| Center with lanes 1-10 and 21-30 | Pairs from both ranges, none between |
| Center with lanes 1-10, a bowler on lane 14 | Pair 13 added after pair 9 |
| Center with lanes 1-32, singles | Each pair holds 5 |
| Closed center with lanes 1-10 | The same pairs as an open one, `AllPairsKnown` true |
| No center, a bowler on lane 4, singles | Pair 3 only, `MaxBowlers` null, `AllPairsKnown` false |
| Center with no stored lanes, a bowler on lane 4, singles | The same as no center |
| No registrations | An empty list, and every pair |
| Another squad's bowlers | Left out |
| Completed, Truncated and Cancelled | The same answer as Scheduled |
| Unknown tournament; unknown squad; another tournament's squad | `ErrorType.NotFound` |

The other test files:

| File | What it covers |
| --- | --- |
| `ListSquads/ListSquadsQueryHandlerTests.cs` (integration) | Order by start; no squads; Completed, Truncated and Cancelled still answer; Eastern offset in January and July; unknown tournament |
| `ListSquads/ListSquadsEndpointTests.cs`, `ListRegistrations/ListRegistrationsEndpointTests.cs` | Verify snapshot with its own seed; route IDs reach the query; 404 on not found; 500 on any other error |
| `ListRegistrations/ListRegistrationsEndpointAuthorizationTests.cs` (integration) | As `GetOilPatternRecordEndpointAuthorizationTests`: 401 with no token, 403 with only `SetLanePattern`, 200 and `no-store` with `ViewRegistrations` |
| `ListSquads/ListSquadsExposureTests.cs`, `ListRegistrations/ListRegistrationsExposureTests.cs` | Each response type holds exactly the properties listed under Contracts |
| `RateLimiting/TournamentPageRateLimitTests.cs` | Add the squads route to both theories, and its handler mock, endpoint and validator to `StartAsync` |
| `ListSquads/` and `ListRegistrations/` request validator tests | Valid; empty; 25 and 27 characters; 26 characters that are not a ULID; for each ID |
| `ListSquads/` and `ListRegistrations/` summary tests | Text, example request, each status code |

`Security/Infrastructure/SecurityRoleSeederTests.cs`: add `Permissions.ViewRegistrations` to every Webmaster, Manager and Tournament Director list and to the display names that spell the lists out. Add it to the Theory `SeedAsync_ShouldAddOilPatternClaimsOnlyToStaffRoles`, which already covers the right four roles, and change its display name to "the oil pattern, lane pattern and registration claims".

`tests/e2e/mock-api/mock-api-server.ts`: add `'Registrations.View'` to `ALL_PERMISSION_VALUES` and to the Manager, Tournament Director and Webmaster roles, in alphabetical order. The two mock routes come with the page in Phase 2.

### To check while building

- EF Core must translate `SelectMany(center => center.Lanes.Ranges)` with no tracking. No current query reads the ranges that way. If it does not, select `center.Lanes.Ranges.ToList()` for the one center, as `GetBowlingCenterRecordQueryHandler` does.
- The lane count comes from the website's stored ranges. The Software uses its own total. If a center's two numbers sit on either side of 32, the website shows a different most per pair.
- Every center's stored lanes are still the import's guess: one range from lane 1. #378 lets staff correct them. It does not hold up this plan.

### Left for later

- Side cut counts and row colors (#377).
- Every action that changes a registration, and each one's permission.
- Lanes out of play, and a number per squad for the most per pair.

## Phase 2: UI

*(Functional draft confirmed 2026-12-24. Layout chosen 2026-12-24. Code draft confirmed 2026-12-24. The code has not been compiled or run.)*

Paths without a root are under `src/Neba.Website.Server/`.

### Mockups

In `docs/plans/mockups/tournament-portal-lane-assignments/`. Open either file in a browser. The purple bar switches the state, squad and theme, and is not part of the page.

- **`option-1.html`: a box for each pair, in columns. Chosen (PO). Build this one.**
- `option-2.html`: a row for each pair, as on a center's overhead screens and the public page. Not chosen.

Both show the read-only page this plan builds and the later editing page, plus a move just made, unusual cases (no lane, over the limit, a pair outside the center's lanes), no center set, nobody registered, reconnecting, ended, and the side cut counts and colors from #377, which start switched on. This plan builds what shows with them switched off. The editing view is a good start for the later work (PO). It is not built here.

In dark mode the side cut's color is mixed into the dark surface, with a strip of the full color at the left. At full strength it would be too bright there. Text on all three colors measured 6.6 to 1 or better in both themes.

Each pair has a small pin for each place: solid is paid, hollow is reserved, faint is open. The words "3 of 5" and "Reserved" say the same, so the pins are hidden from screen readers.

### Reading live

`src/Neba.Website.Server/LiveUpdates/LiveReadResult.cs`:

```csharp
namespace Neba.Website.Server.LiveUpdates;

internal enum LiveReadResult
{
    Worked,

    /// <summary>Try again later.</summary>
    Failed,

    /// <summary>Nothing more will come, so stop.</summary>
    Finished
}
```

`src/Neba.Website.Server/LiveUpdates/LiveReader.cs`. The timing rules move here from `LaneAssignmentsFeed` with no change in what they do:

```csharp
using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

namespace Neba.Website.Server.LiveUpdates;

/// <summary>
/// Reads a list again when its tournament changes, and says how far the list can be trusted. Runs once. Each read runs
/// where <see cref="RunAsync"/> was called: with a person's sign-in on their page, with none in a shared feed.
/// </summary>
internal sealed class LiveReader(ITournamentChangeWatch changes, TimeProvider timeProvider)
{
    internal static readonly TimeSpan CheckWhileUp = TimeSpan.FromSeconds(60);
    internal static readonly TimeSpan CheckWhileDown = TimeSpan.FromSeconds(15);
    internal static readonly TimeSpan BetweenReads = TimeSpan.FromSeconds(1);
    internal static readonly TimeSpan OffAfter = TimeSpan.FromMinutes(5);

    private bool _streamIsUp;
    private bool _lastReadWorked;
    private bool _isFinished;
    private long _lastSuccess;

    // Null until the first read.
    private long? _lastRead;

    private bool IsLive => _streamIsUp && _lastReadWorked;

    private LiveState State => (IsLive, timeProvider.GetElapsedTime(_lastSuccess) >= OffAfter) switch
    {
        (true, _) => LiveState.Live,
        (false, true) => LiveState.Off,
        _ => LiveState.Reconnecting
    };

    public async Task RunAsync(
        Func<CancellationToken, Task<LiveReadResult>> readAsync, Action<LiveState> publish, CancellationToken stop)
    {
        _lastSuccess = timeProvider.GetTimestamp();

        while (!_isFinished)
        {
            var checkEvery = IsLive ? CheckWhileUp : CheckWhileDown;

            await WaitForNextLookAsync(checkEvery, stop);

            var mustRead = TakeSignals();
            mustRead |= _lastRead is { } last && timeProvider.GetElapsedTime(last) >= checkEvery;

            // With no stream at the start, read anyway: a list that is not live is better than none.
            if (mustRead || _lastRead is null)
            {
                await ReadAsync(readAsync, stop);
            }

            publish(State);
        }
    }

    private async Task ReadAsync(Func<CancellationToken, Task<LiveReadResult>> readAsync, CancellationToken stop)
    {
        _lastRead = timeProvider.GetTimestamp();
        var result = await readAsync(stop);
        _lastReadWorked = result != LiveReadResult.Failed;
        _isFinished = result == LiveReadResult.Finished;

        if (_lastReadWorked)
        {
            _lastSuccess = timeProvider.GetTimestamp();
        }
    }

    private async Task WaitForNextLookAsync(TimeSpan checkEvery, CancellationToken stop)
    {
        // Counted from the last read, not from the last signal: a stream that keeps failing sends one each time.
        var untilCheck = _lastRead is { } start ? checkEvery - timeProvider.GetElapsedTime(start) : checkEvery;

        if (untilCheck > TimeSpan.Zero)
        {
            await WaitForSignalAsync(untilCheck, stop);
        }

        // Several messages close together make one read. The first is acted on at once.
        if (_lastRead is { } previous && BetweenReads - timeProvider.GetElapsedTime(previous) is { Ticks: > 0 } wait)
        {
            await Task.Delay(wait, timeProvider, stop);
        }
    }

    // Returns at the first signal, or when the time runs out.
    private async Task WaitForSignalAsync(TimeSpan limit, CancellationToken stop)
    {
        using var timer = new CancellationTokenSource(limit, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(stop, timer.Token);

        try
        {
            await changes.Signals.WaitToReadAsync(linked.Token);
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            // Time for the regular check.
        }
    }

    // Takes every waiting signal, and says whether any of them calls for a read.
    private bool TakeSignals()
    {
        var mustRead = false;

        while (changes.Signals.TryRead(out var signal))
        {
            _streamIsUp = signal.Type switch
            {
                ChangeSignalType.Listening => true,
                ChangeSignalType.Down => false,
                _ => _streamIsUp
            };

            mustRead |= signal is { Type: ChangeSignalType.Listening }
                or { Type: ChangeSignalType.Changed, Kind: TournamentChangeKinds.Lanes };
        }

        return mustRead;
    }
}
```

`src/Neba.Website.Server/Tournaments/Detail/Lanes/LaneAssignmentsFeed.cs`: delete `FollowAsync`, `WaitForNextLookAsync`, `TakeSignals`, `StateOf`, `WaitForSignalAsync`, the `Progress` class, and the four timing values that moved. `KeepAfterLastPage` stays. Remove the using that is no longer needed. Two methods change:

```csharp
    // In RunAsync, in place of the call to FollowAsync:
            using var changes = streams.Watch(watched.TournamentId);
            await new LiveReader(changes, timeProvider)
                .RunAsync(ct => RefreshAsync(watched, ct), state => Publish(watched, state), stop);

    private async Task<LiveReadResult> RefreshAsync(Watched watched, CancellationToken stop)
    {
        var lanes = await ReadAsync(watched.TournamentId, stop);

        if (lanes is null)
        {
            return LiveReadResult.Failed;
        }

        watched.Snapshot = watched.Snapshot with { Lanes = lanes, LastReadAt = timeProvider.GetUtcNow() };

        return lanes.HasEnded ? LiveReadResult.Finished : LiveReadResult.Worked;
    }
```

Rules the page relies on:

- **Each open page reads for itself, under the person's own sign-in.** The public page shares one list among all visitors. That cannot be used here, because the shared feed runs outside any person's session and this read needs one. A few staff pages are open at a time, so the extra reads cost little.
- **Never start the page's reader with `DetachedTask`.** `CircuitServicesAccessor` keeps the circuit's services for work started inside the circuit, and `BearerTokenHandler` uses them to add and renew the token. `DetachedTask` drops both.
- **The "something changed" signal is still shared.** `ITournamentChangeStreams` keeps one stream for each tournament.
- A change to another squad of the tournament also causes a read, because the signal names only the tournament.

### Shared pieces that change

`Tournaments/Detail/Lanes/SquadOrder.cs`. The rule for the current squad takes any type of squad, so both pages share it. *Supersedes* the functional draft, which changed the whole class to start times: this way its tests stay as they are.

```csharp
    /// <summary>
    /// The last squad to start, until an hour before the next one. Before the first squad, the first one.
    /// </summary>
    public static T? Current<T>(IReadOnlyCollection<T> squads, Func<T, DateTimeOffset> startsAt, DateTimeOffset now)
        where T : class
        => squads.OrderBy(startsAt).LastOrDefault(squad => startsAt(squad) - ShowsBeforeStart <= now)
            ?? squads.MinBy(startsAt);

    public static LaneSquadViewModel? Current(IReadOnlyList<LaneSquadViewModel> squads, DateTimeOffset now)
        => Current(squads, squad => squad.StartsAt, now);
```

`Tournaments/Detail/Lanes/LaneChanges.cs`. The wording moves out of `Describe` so both pages say it the same way:

```csharp
    /// <summary>"Updated: lanes 5-6 and 9-10", from the changes the visitor can see; null when there are none.</summary>
    public string? Describe(Func<string, LaneRowViewModel, bool> isVisible)
        => DescribePairs(Added.Concat(Removed)
            .Where(change => isVisible(change.SquadId, change.Row))
            .Select(change => change.Row.PairStart));

    /// <summary>The same text for pairs given by their first lane, in any order.</summary>
    internal static string? DescribePairs(IEnumerable<int> firstLanes)
    {
        var pairs = firstLanes.Distinct().Order().Select(LaneRowViewModel.PairLabel).ToList();

        return pairs.Count switch
        {
            0 => null,
            1 => "Updated: lanes " + pairs[0],
            2 => "Updated: lanes " + pairs[0] + " and " + pairs[1],
            3 => "Updated: lanes " + pairs[0] + ", " + pairs[1] + " and " + pairs[2],
            _ => "Updated: " + pairs.Count.ToString(DisplayCulture.English) + " pairs of lanes"
        };
    }
```

`Tournaments/Portal/PortalSquad.cs`, with a using for `Neba.Api.Contracts.Tournaments.ListSquads`. Fines (#321) can use this too:

```csharp
    /// <summary>A tournament's squads, numbered in the order they bowl.</summary>
    internal static IReadOnlyList<PortalSquad> ListFrom(IEnumerable<SquadResponse> squads)
        => [.. squads.OrderBy(squad => squad.StartsAt).Select((squad, index) => new PortalSquad
        {
            Id = squad.SquadId,
            Number = index + 1,
            // The time on the center's clock. The offset goes.
            StartsAt = squad.StartsAt.DateTime
        })];
```

`Tournaments/Portal/SquadPicker.razor`, first inside the `<select>`. Without it, a phone shows Squad 1 as chosen when the address names no known squad, and choosing Squad 1 does nothing:

```razor
            @if (CurrentId is null)
            {
                <option value="">Choose a squad</option>
            }
```

`Tournaments/Portal/SquadPicker.razor.css`, after `.squad-when`. The row has no dark colors today: the hover fill hides the text, and the current squad's name is too faint.

```css
.dark .squad-row {
    border-bottom-color: #30363d;
}

.dark .squad-row a:hover {
    background: var(--neba-surface-high);
}

.dark .squad-row a:focus-visible {
    outline-color: #a5aeeb;
}

.dark .squad-row a[aria-current] {
    border-bottom-color: #a5aeeb;
}

.dark .squad-row a[aria-current] .squad-name {
    color: #a5aeeb;
}
```

### View models

All in `src/Neba.Website.Server/Tournaments/Portal/Lanes/`, one type per file.

```csharp
// RegistrationViewModel.cs
using Neba.Website.Server.Tournaments.Detail;
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>One bowler in a squad, as staff see them.</summary>
public sealed record RegistrationViewModel
{
    /// <summary>The registration's ID.</summary>
    public required string RegistrationId { get; init; }

    /// <summary>The bowler's display name.</summary>
    public required string BowlerName { get; init; }

    /// <summary>False for a reservation.</summary>
    public required bool IsPaid { get; init; }

    /// <summary>The odd lane of the bowler's pair, or null with no lane.</summary>
    public required int? FirstLane { get; init; }

    /// <summary>The spot letter, or null with no lane.</summary>
    public required string? SpotLetter { get; init; }

    /// <summary>Whether a membership was bought with this registration.</summary>
    public required bool BoughtMembership { get; init; }

    /// <summary>Whether the bowler also paid for an earlier squad.</summary>
    public required bool IsReentry { get; init; }

    /// <summary>Whether the bowler is in the NEBA Hall of Fame.</summary>
    public required bool HallOfFame { get; init; }

    /// <summary>"11-12 C", or "no lane yet".</summary>
    public string Place => FirstLane is { } lane ? LaneRowViewModel.PairLabel(lane) + " " + SpotLetter : "no lane yet";

    internal bool Matches(IReadOnlyList<string> words)
    {
        var name = EligibleBowlerViewModel.NormalizeName(BowlerName);

        return words.Count > 0 && words.All(word => name.Contains(word, StringComparison.Ordinal));
    }
}

// LanePairViewModel.cs
using Humanizer;

using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>Two lanes bowled as a pair, and who is on them.</summary>
public sealed record LanePairViewModel
{
    /// <summary>The odd lane.</summary>
    public required int FirstLane { get; init; }

    /// <summary>The most bowlers the pair holds, or null when that is not known.</summary>
    public required int? MaxBowlers { get; init; }

    /// <summary>The bowlers by spot.</summary>
    public required IReadOnlyList<RegistrationViewModel> Bowlers { get; init; }

    /// <summary>"5-6".</summary>
    public string Label => LaneRowViewModel.PairLabel(FirstLane);

    /// <summary>Whether more bowlers are on the pair than it holds.</summary>
    public bool IsOver => Bowlers.Count > MaxBowlers;

    /// <summary>"3 of 5", "6 of 5, over the limit", or "3 bowlers" when the most is not known.</summary>
    public string CountText => MaxBowlers is { } most
        ? Bowlers.Count.ToString(DisplayCulture.English) + " of " + most.ToString(DisplayCulture.English)
            + (IsOver ? ", over the limit" : string.Empty)
        : "bowler".ToQuantity(Bowlers.Count, formatProvider: DisplayCulture.English);
}

// SquadLanesViewModel.cs
namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>One squad's lane pairs and bowlers.</summary>
public sealed record SquadLanesViewModel
{
    /// <summary>The pairs in lane order, empty ones too.</summary>
    public required IReadOnlyList<LanePairViewModel> Pairs { get; init; }

    /// <summary>False when the only pairs known are those with a bowler on them.</summary>
    public required bool AllPairsKnown { get; init; }

    /// <summary>The bowlers with no lane, by name.</summary>
    public required IReadOnlyList<RegistrationViewModel> NoLane { get; init; }

    /// <summary>Everyone in the squad, in the order the page shows them.</summary>
    public IEnumerable<RegistrationViewModel> Registrations => Pairs.SelectMany(pair => pair.Bowlers).Concat(NoLane);
}

// SquadLanesMappingExtensions.cs
using Neba.Api.Contracts.Tournaments.ListRegistrations;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

internal static class SquadLanesMappingExtensions
{
    // The name of the API's RegistrationStatus.Paid.
    private const string Paid = "Paid";

    extension(SquadRegistrationsResponse response)
    {
        public SquadLanesViewModel ToViewModel()
        {
            var bowlers = response.Registrations.Select(registration => registration.ToViewModel())
                .ToLookup(registration => registration.FirstLane);

            return new SquadLanesViewModel
            {
                Pairs = [.. response.LanePairs.Select(pair => new LanePairViewModel
                {
                    FirstLane = pair.FirstLane,
                    MaxBowlers = pair.MaxBowlers,
                    // The API sorts by lane, then letter. A box shows a pair, so sort its bowlers by letter.
                    Bowlers = [.. bowlers[pair.FirstLane]
                        .OrderBy(bowler => bowler.SpotLetter?.Length)
                        .ThenBy(bowler => bowler.SpotLetter, StringComparer.Ordinal)]
                })],
                AllPairsKnown = response.AllPairsKnown,
                NoLane = [.. bowlers[null]]
            };
        }
    }

    extension(RegistrationResponse response)
    {
        public RegistrationViewModel ToViewModel() => new()
        {
            RegistrationId = response.RegistrationId,
            BowlerName = response.BowlerName,
            IsPaid = response.Status == Paid,
            // Lanes 1 and 2 are a pair, then 3 and 4.
            FirstLane = response.LaneNumber - ((response.LaneNumber - 1) % 2),
            SpotLetter = response.SpotLetter,
            BoughtMembership = response.BoughtMembership,
            IsReentry = response.IsReentry,
            HallOfFame = response.HallOfFame
        };
    }
}

// RegistrationChanges.cs
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>What differs between two reads of a squad.</summary>
internal sealed record RegistrationChanges
{
    public static RegistrationChanges None { get; } = new() { Text = null, MovedIds = new HashSet<string>() };

    /// <summary>"Updated: lanes 5-6 and 9-10", or null when nothing changed.</summary>
    public required string? Text { get; init; }

    /// <summary>The registrations now on another pair or spot.</summary>
    public required IReadOnlySet<string> MovedIds { get; init; }

    public static RegistrationChanges Between(SquadLanesViewModel before, SquadLanesViewModel after)
    {
        var old = before.Registrations.ToHashSet();
        var current = after.Registrations.ToHashSet();
        List<RegistrationViewModel> changed = [.. old.Except(current), .. current.Except(old)];

        if (changed.Count == 0)
        {
            return None;
        }

        var oldPlaces = old.ToDictionary(registration => registration.RegistrationId, registration => registration.Place);

        return new RegistrationChanges
        {
            Text = LaneChanges.DescribePairs(changed.Select(registration => registration.FirstLane).OfType<int>())
                ?? "Updated: No lane yet",
            MovedIds = current
                .Where(registration => oldPlaces.TryGetValue(registration.RegistrationId, out var place)
                    && place != registration.Place)
                .Select(registration => registration.RegistrationId)
                .ToHashSet()
        };
    }
}
```

### Components

In the same folder. The markup and styles follow `option-1.html` with "Side cuts" switched off.

`SquadCounts.razor`:

```razor
<dl class="counts">
    <div><dt>Paid</dt><dd>@_paid</dd></div>
    <div><dt>Reserved</dt><dd>@_reserved</dd></div>
    <div><dt>Re-entries</dt><dd>@_reentries</dd></div>
    <div><dt>Memberships</dt><dd>@_memberships</dd></div>
    <div><dt>Pairs in use</dt><dd>@_pairsInUse@(Lanes.AllPairsKnown ? " of " + Lanes.Pairs.Count : null)</dd></div>
    @* The tournament's side cuts go here, before the Hall of Famers (#377). *@
    <div class="group"><dt>Hall of Fame</dt><dd>@_hallOfFamers</dd></div>
</dl>

@code {
    private int _paid;
    private int _reserved;
    private int _reentries;
    private int _memberships;
    private int _pairsInUse;
    private int _hallOfFamers;

    [Parameter, EditorRequired]
    public SquadLanesViewModel Lanes { get; set; } = default!;

    protected override void OnParametersSet()
    {
        var registrations = Lanes.Registrations.ToList();
        _paid = registrations.Count(registration => registration.IsPaid);
        _reserved = registrations.Count - _paid;
        _reentries = registrations.Count(registration => registration.IsReentry);
        _memberships = registrations.Count(registration => registration.BoughtMembership);
        _pairsInUse = Lanes.Pairs.Count(pair => pair.Bowlers.Count > 0);
        // Paid ones only, as the side cuts will count.
        _hallOfFamers = registrations.Count(registration => registration is { IsPaid: true, HallOfFame: true });
    }
}
```

`RegistrationRow.razor`, one bowler, used by a pair and by the "No lane yet" list. It is new since the functional draft, so that the marks are written once. Razor drops the spaces around an `@if`, so each mark starts with one of its own, or a screen reader would run it into the name:

```razor
<li class="row @(Registration.SpotLetter is null ? "no-spot" : null) @(IsMatch ? "match" : null)">
    @if (Registration.SpotLetter is { } letter)
    {
        <b>@letter</b>
    }
    <span class="who">
        <span>
            @if (IsMatch)
            {
                <mark>@Registration.BowlerName</mark>
            }
            else
            {
                @Registration.BowlerName
            }
            @if (Registration.HallOfFame)
            {
                @(" ")<img src="/images/neba-hof-480.jpg" alt="Hall of Fame" title="Hall of Fame" width="24" height="22" />
            }
        </span>
        @if (IsMoved)
        {
            @(" ")<span class="tag moved">Moved</span>
        }
        @if (!Registration.IsPaid)
        {
            @(" ")<span class="tag reserved">Reserved</span>
        }
        @if (Registration.BoughtMembership)
        {
            @(" ")<span class="tag">Membership</span>
        }
    </span>
</li>

@code {
    [Parameter, EditorRequired]
    public RegistrationViewModel Registration { get; set; } = default!;

    /// <summary>Whether the search found this bowler.</summary>
    [Parameter]
    public bool IsMatch { get; set; }

    /// <summary>Whether the bowler has just changed lanes.</summary>
    [Parameter]
    public bool IsMoved { get; set; }
}
```

`RegistrationRow.razor.css`:

```css
/* The row's fill is kept free for the side cuts' colors (#377). A match gets a ring and a move gets a tag. */
.row {
    --row-link: var(--neba-blue-700);
    --row-wait: #b45309;
    --row-moved: var(--neba-blue-brand);
    display: grid;
    grid-template-columns: 1.375rem minmax(0, 1fr);
    gap: 0.125rem 0.375rem;
    align-items: baseline;
    padding: 0.25rem 0.5rem;
    border-radius: 3px;
    font-size: 0.90625rem;
    line-height: 1.35;
}

.dark .row {
    --row-link: #a5aeeb;
    --row-wait: #fbbf24;
    --row-moved: #a5aeeb;
}

.row + .row {
    margin-top: 2px;
}

.row.no-spot {
    grid-template-columns: minmax(0, 1fr);
    padding-inline: 0.75rem;
}

.row.match {
    outline: 3px solid var(--row-link);
    outline-offset: -1px;
    font-weight: 700;
}

.row b {
    color: var(--row-link);
}

.row mark {
    background: none;
    color: inherit;
}

.who {
    display: flex;
    flex-wrap: wrap;
    gap: 0.125rem 0.375rem;
    align-items: baseline;
    overflow-wrap: anywhere;
}

/* The logo has a white background, so in dark mode it sits on a white tile. */
.who img {
    display: inline-block;
    width: 24px;
    height: 22px;
    padding: 1px;
    border-radius: 3px;
    background: #fff;
    vertical-align: -6px;
}

.tag {
    padding: 0 0.375rem;
    border: 1px solid currentcolor;
    border-radius: 4px;
    color: var(--neba-text-muted);
    font-size: 0.75rem;
    font-weight: 600;
    line-height: 1.45;
    white-space: nowrap;
}

.tag.reserved {
    border-style: dashed;
    color: var(--row-wait);
}

.tag.moved {
    border-color: var(--row-moved);
    background: var(--row-moved);
    color: var(--neba-surface);
}
```

`LanePairBox.razor`:

```razor
<li @ref="_box" class="pair @(Pair.IsOver ? "over" : null)" tabindex="-1">
    <div class="top">
        <h2><span class="sr-only">Lanes </span>@Pair.Label</h2>
        <span class="pins" aria-hidden="true">
            @for (var place = 0; place < Math.Max(Pair.MaxBowlers ?? 0, Pair.Bowlers.Count); place++)
            {
                <i class="@PinClass(place)"></i>
            }
        </span>
        <span class="count">@Pair.CountText</span>
    </div>
    @if (Pair.Bowlers.Count == 0)
    {
        <p>Empty</p>
    }
    else
    {
        <ul>
            @foreach (var bowler in Pair.Bowlers)
            {
                <RegistrationRow @key="bowler.RegistrationId" Registration="@bowler"
                                 IsMatch="@bowler.Matches(SearchWords)" IsMoved="@MovedIds.Contains(bowler.RegistrationId)" />
            }
        </ul>
    }
</li>

@code {
    private ElementReference _box;

    [Parameter, EditorRequired]
    public LanePairViewModel Pair { get; set; } = default!;

    [Parameter, EditorRequired]
    public IReadOnlyList<string> SearchWords { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlySet<string> MovedIds { get; set; } = default!;

    /// <summary>Moves focus here, which also scrolls the page to it.</summary>
    public ValueTask FocusAsync() => _box.FocusAsync();

    private string? PinClass(int place)
    {
        if (place >= Pair.Bowlers.Count)
        {
            return null;
        }

        if (place >= Pair.MaxBowlers)
        {
            return "extra";
        }

        return Pair.Bowlers[place].IsPaid ? "paid" : "reserved";
    }
}
```

`LanePairBox.razor.css`:

```css
.pair {
    --pair-edge: #b98c2d;
    --pair-line: #dfe3ea;
    --pair-pin: var(--neba-blue-brand);
    --pair-open: #c9ced8;
    --pair-over: #b3090b;
    /* Clears the frame's fixed top bar when a search jumps here. */
    scroll-margin-top: 7rem;
    border: 1px solid var(--pair-line);
    border-top: 4px solid var(--pair-edge);
    background: var(--neba-surface);
}

.dark .pair {
    --pair-edge: #e0b454;
    --pair-line: #30363d;
    --pair-pin: #a5aeeb;
    --pair-open: #3a424d;
    --pair-over: #ff9c9c;
}

/* Wraps for a Baker pair, which has ten pins. */
.top {
    display: flex;
    flex-wrap: wrap;
    gap: 0.25rem 0.5rem;
    align-items: center;
    padding: 0.5rem 0.625rem 0.375rem;
}

h2 {
    margin: 0;
    font: 800 1.3125rem/1.2 var(--neba-font-display);
    letter-spacing: -0.02em;
    white-space: nowrap;
}

.count {
    margin-left: auto;
    color: var(--neba-text-muted);
    font-size: 0.84375rem;
}

.over .count {
    color: var(--pair-over);
    font-weight: 700;
}

.pins {
    display: inline-flex;
    gap: 3px;
}

.pins i {
    width: 7px;
    height: 15px;
    border: 2px solid var(--pair-open);
    border-radius: 4px 4px 2px 2px;
}

.pins .paid {
    border-color: var(--pair-pin);
    background: var(--pair-pin);
}

.pins .reserved {
    border-color: var(--pair-pin);
}

.pins .extra {
    border-color: var(--pair-over);
    background: var(--pair-over);
}

ul {
    min-height: 3.875rem;
    margin: 0;
    padding: 0 2px 0.5rem;
    list-style: none;
}

p {
    min-height: 3.875rem;
    margin: 0;
    padding: 0.375rem 0.625rem;
    color: var(--neba-text-muted);
    font-size: 0.875rem;
}
```

`LaneBoard.razor`:

```razor
<ul class="board" aria-label="Lane pairs">
    @foreach (var pair in Pairs)
    {
        <LanePairBox @key="pair.FirstLane" @ref="_boxes[pair.FirstLane]"
                     Pair="@pair" SearchWords="@SearchWords" MovedIds="@MovedIds" />
    }
</ul>

@code {
    private readonly Dictionary<int, LanePairBox> _boxes = [];

    [Parameter, EditorRequired]
    public IReadOnlyList<LanePairViewModel> Pairs { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlyList<string> SearchWords { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlySet<string> MovedIds { get; set; } = default!;

    public ValueTask FocusAsync(int firstLane)
        => _boxes.TryGetValue(firstLane, out var box) ? box.FocusAsync() : ValueTask.CompletedTask;
}
```

`LaneBoard.razor.css`:

```css
.board {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(min(13.875rem, 100%), 1fr));
    gap: 0.75rem;
    margin: 0;
    padding: 0;
    list-style: none;
}
```

`NoLaneList.razor`:

```razor
<section @ref="_list" class="no-lane" aria-labelledby="no-lane-title" tabindex="-1">
    <h2 id="no-lane-title">No lane yet</h2>
    <p>Lanes are assigned in the management software.</p>
    <ul>
        @foreach (var bowler in Bowlers)
        {
            <RegistrationRow @key="bowler.RegistrationId" Registration="@bowler"
                             IsMatch="@bowler.Matches(SearchWords)" IsMoved="@MovedIds.Contains(bowler.RegistrationId)" />
        }
    </ul>
</section>

@code {
    private ElementReference _list;

    [Parameter, EditorRequired]
    public IReadOnlyList<RegistrationViewModel> Bowlers { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlyList<string> SearchWords { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlySet<string> MovedIds { get; set; } = default!;

    public ValueTask FocusAsync() => _list.FocusAsync();
}
```

`NoLaneList.razor.css`:

```css
/* Stays in view beside the board, below the frame's top bar. */
.no-lane {
    --list-edge: var(--neba-blue-700);
    --list-line: #dfe3ea;
    position: sticky;
    top: 6.75rem;
    max-height: calc(100vh - 7.75rem);
    overflow: auto;
    scroll-margin-top: 7rem;
    border: 1px solid var(--list-line);
    border-top: 4px solid var(--list-edge);
    background: var(--neba-surface);
}

.dark .no-lane {
    --list-edge: #a5aeeb;
    --list-line: #30363d;
}

h2 {
    margin: 0;
    padding: 0.625rem 0.75rem 0.125rem;
    font: 700 1rem/1.3 var(--neba-font-display);
}

p {
    margin: 0;
    padding: 0 0.75rem 0.5rem;
    color: var(--neba-text-muted);
    font-size: 0.84375rem;
}

ul {
    margin: 0;
    padding: 0 0 0.5rem;
    list-style: none;
}

@media (max-width: 900px) {
    .no-lane {
        position: static;
        max-height: none;
    }
}
```

`SquadCounts.razor.css`:

```css
.counts {
    display: flex;
    flex-wrap: wrap;
    gap: 0.625rem 1.5rem;
    margin: 0 0 0.875rem;
}

dt {
    color: var(--neba-text-muted);
    font-size: 0.84375rem;
    font-weight: 400;
}

dd {
    margin: 0;
    font-size: 1.1875rem;
    font-weight: 700;
    font-variant-numeric: tabular-nums;
}

/* A line before the counts of who the bowlers are. #377 adds the side cuts to this group. */
.group {
    padding-left: 1.25rem;
    border-left: 1px solid #dfe3ea;
}

.dark .group {
    border-left-color: #30363d;
}

.group ~ .group {
    padding-left: 0;
    border: 0;
}

@media (max-width: 900px) {
    .counts {
        gap: 0.5rem 1.375rem;
    }

    .group {
        padding: 0;
        border: 0;
    }
}
```

### The page

`LaneAssignmentsPage.razor`:

```razor
@page "/tournaments/{Id}/portal/lanes"
@page "/tournaments/{Id}/portal/squads/{SquadId}/lanes"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.LiveUpdates
@using Neba.Website.Server.Management
@attribute [Authorize(Policy = TournamentAreas.LaneAssignmentsPolicy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Lane Assignments - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Lane Assignments" HelpDocName="lane-assignments" />

@if (_squads is { } squads && (_squad is not null || squads.Count > 1))
{
    <SquadPicker Squads="@squads" CurrentId="@_squad?.Id" HrefFor="@HrefFor" />
}

@if (_isRefused)
{
    <NebaAlert Severity="NotifySeverity.Warning" Title="No Access" Dismissible="false"
               Message="You no longer have access to this list. Sign in again, or ask an admin." />
}
else if (_errorMessage is not null)
{
    <NebaAlert Severity="NotifySeverity.Error" Title="Unable to Load" Message="@_errorMessage" Dismissible="false" />
    <button type="button" class="neba-btn neba-btn-secondary" @onclick="OpenAsync">Try again</button>
}
else if (_squads is { Count: 0 })
{
    <p>This tournament has no squads yet.</p>
}
else if (_isUnknownSquad)
{
    <p>That squad is not in this tournament. <a href="@TournamentAreas.LaneAssignments.Href(Id)">Go to the current squad</a></p>
}
else if (_lanes is null)
{
    <NebaSkeletonLoader Type="SkeletonType.Text" Rows="6" />
}
else
{
    <div class="status">
        @if (_hasEnded)
        {
            <p>This tournament has ended.</p>
        }
        else
        {
            <LiveStatus State="@_state" UpdatedText="@_updatedText" LastUpdatedAt="@_lastReadAt"
                        LiveText="Live: changes show here as they happen." />
        }
        <p>Lanes are assigned in the management software and show here.</p>
    </div>

    <SquadCounts Lanes="@_lanes" />

    @if (!_lanes.Registrations.Any())
    {
        <p>Nobody is registered for this squad yet.</p>
    }
    else
    {
        <div class="tools">
            <div class="find">
                <label for="lane-assignments-find">Find a bowler</label>
                <input id="lane-assignments-find" type="search" class="neba-input" autocomplete="off"
                       @bind="_term" @bind:event="oninput" @bind:after="Search" />
            </div>
            <div class="found">
                <p role="status">@FoundText</p>
                @foreach (var match in Matches.Take(MostAnswers))
                {
                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @key="match.RegistrationId"
                            @onclick="@(() => JumpToAsync(match))">@match.BowlerName, @match.Place</button>
                }
            </div>
        </div>
    }

    <div class="@(_lanes.NoLane.Count > 0 ? "with-list" : null)">
        @if (_lanes.NoLane.Count > 0)
        {
            <NoLaneList @ref="_noLane" Bowlers="@_lanes.NoLane" SearchWords="@_words" MovedIds="@_movedIds" />
        }
        <LaneBoard @ref="_board" Pairs="@_lanes.Pairs" SearchWords="@_words" MovedIds="@_movedIds" />
    </div>
}
```

`LaneAssignmentsPage.razor.css`:

```css
.status {
    display: flex;
    flex-wrap: wrap;
    gap: 0.25rem 1.25rem;
    margin-bottom: 1rem;
    color: var(--neba-text-muted);
    font-size: 0.875rem;
}

.status p {
    margin: 0;
}

.tools {
    display: grid;
    grid-template-columns: 18.75rem minmax(0, 1fr);
    gap: 0.5rem 1rem;
    align-items: end;
    margin-bottom: 1rem;
}

.find label {
    color: var(--neba-text-muted);
    font-size: 0.84375rem;
}

.find input {
    width: 100%;
    min-height: 2.5rem;
}

.found {
    display: flex;
    flex-wrap: wrap;
    gap: 0.375rem 0.625rem;
    align-items: center;
    min-height: 2.5rem;
    font-size: 0.90625rem;
}

.found p {
    margin: 0;
}

.with-list {
    display: grid;
    grid-template-columns: 14.75rem minmax(0, 1fr);
    gap: 1.25rem;
    align-items: start;
}

/* The width at which the portal's sidebar becomes a drawer. The "No lane yet" list goes above the board. */
@media (max-width: 900px) {
    .tools,
    .with-list {
        grid-template-columns: minmax(0, 1fr);
    }

    .found {
        min-height: 0;
    }

    .found button {
        min-height: 2.5rem;
    }
}
```

`LaneAssignmentsPage.razor.cs`:

```csharp
using ErrorOr;

using Humanizer;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.ListSquads;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Detail;
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>One squad's lane pairs and bowlers, for staff. It keeps itself up to date.</summary>
public sealed partial class LaneAssignmentsPage : ComponentBase, IDisposable
{
    internal static readonly TimeSpan ShowMovesFor = TimeSpan.FromSeconds(6);

    private const string ScheduledStatus = "Scheduled";
    private const int MostAnswers = 8;

    // Ends when the squad changes or the page closes, and with it every read and the live updates.
    private CancellationTokenSource? _visit;
    private CancellationTokenSource? _moves;

    private string? _openTournamentId;
    private string? _openSquadId;

    private IReadOnlyList<PortalSquad>? _squads;
    private string? _currentSquadId;
    private bool _hasEnded;

    private PortalSquad? _squad;
    private bool _isUnknownSquad;
    private bool _isRefused;
    private string? _errorMessage;

    private SquadLanesViewModel? _lanes;
    private DateTimeOffset? _lastReadAt;
    private LiveState _state;
    private string? _updatedText;
    private IReadOnlySet<string> _movedIds = RegistrationChanges.None.MovedIds;

    private string _term = string.Empty;
    private IReadOnlyList<string> _words = [];

    private LaneBoard? _board;
    private NoLaneList? _noLane;

    [Inject] private ApiExecutor ApiExecutor { get; set; } = default!;

    [Inject] private ITournamentsApi TournamentsApi { get; set; } = default!;

    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;

    [Inject] private ITournamentChangeStreams ChangeStreams { get; set; } = default!;

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Inject] private TimeProvider TimeProvider { get; set; } = default!;

    [Inject] private ILogger<LaneAssignmentsPage> Logger { get; set; } = default!;

    /// <summary>The tournament's ID.</summary>
    [Parameter]
    public string Id { get; set; } = string.Empty;

    /// <summary>The squad's ID, or null to go on to the current squad.</summary>
    [Parameter]
    public string? SquadId { get; set; }

    private IReadOnlyList<RegistrationViewModel> Matches
        => _lanes is null || _words.Count == 0
            ? []
            : [.. _lanes.Registrations.Where(registration => registration.Matches(_words))];

    private string FoundText
    {
        get
        {
            if (_words.Count == 0)
            {
                return string.Empty;
            }

            var count = Matches.Count;

            if (count == 0)
            {
                return "No bowlers match “" + _term.Trim() + "”.";
            }

            var text = "bowler".ToQuantity(count, formatProvider: DisplayCulture.English) + (count == 1 ? " matches." : " match.");

            return count > MostAnswers
                ? text + " The first " + MostAnswers.ToString(DisplayCulture.English) + " are here, and all are marked below."
                : text;
        }
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
        => Id == _openTournamentId && SquadId == _openSquadId ? Task.CompletedTask : OpenAsync();

    /// <inheritdoc />
    public void Dispose()
    {
        Cancel(ref _visit);
        Cancel(ref _moves);
    }

    private string HrefFor(string squadId) => TournamentAreas.LaneAssignments.Href(Id, squadId);

    // A newer visit cancels this one. Blazor ignores the cancellation that then comes out of here.
    private async Task OpenAsync()
    {
        var visit = StartVisit();

        if (_squads is null && !await LoadTournamentAsync(visit))
        {
            return;
        }

        if (SquadId is null)
        {
            if (_currentSquadId is not null)
            {
                // The squad belongs in the address, so that a refresh or a shared link keeps it.
                Navigation.NavigateTo(HrefFor(_currentSquadId), replace: true);
            }

            return;
        }

        _squad = _squads!.FirstOrDefault(squad => string.Equals(squad.Id, SquadId, StringComparison.OrdinalIgnoreCase));
        _isUnknownSquad = _squad is null;

        if (_squad is not null && await ReadAsync(visit) == LiveReadResult.Worked && !_hasEnded)
        {
            // Not through DetachedTask: these reads need this person's sign-in.
            _ = FollowAsync(visit);
        }
    }

    private CancellationToken StartVisit()
    {
        Cancel(ref _visit);
        Cancel(ref _moves);
        _visit = new CancellationTokenSource();

        if (Id != _openTournamentId)
        {
            _squads = null;
            _currentSquadId = null;
        }

        _openTournamentId = Id;
        _openSquadId = SquadId;
        _squad = null;
        _isUnknownSquad = false;
        _isRefused = false;
        _errorMessage = null;
        _lanes = null;
        _lastReadAt = null;
        _state = LiveState.Connecting;
        _updatedText = null;
        _movedIds = RegistrationChanges.None.MovedIds;
        _term = string.Empty;
        _words = [];

        return _visit.Token;
    }

    private async Task<bool> LoadTournamentAsync(CancellationToken visit)
    {
        // Neither call needs the other, so both run at once.
        var tournamentTask = TournamentLoader.LoadAsync(Id, visit);
        var squadsTask = ApiExecutor.ExecuteAsync(
            "TournamentsApi", "ListSquads", ct => TournamentsApi.ListSquadsAsync(Id, ct), visit);
        await Task.WhenAll(tournamentTask, squadsTask);
        visit.ThrowIfCancellationRequested();

        var tournament = await tournamentTask;
        var squads = await squadsTask;

        if (tournament.IsError || squads.IsError)
        {
            _errorMessage = (tournament.IsError ? tournament.FirstError : squads.FirstError).Description;
            return false;
        }

        _hasEnded = tournament.Value.Status != ScheduledStatus;
        _squads = PortalSquad.ListFrom(squads.Value.Items);
        _currentSquadId = SquadOrder.Current(squads.Value.Items, squad => squad.StartsAt, TimeProvider.GetUtcNow())?.SquadId;

        return true;
    }

    private async Task<LiveReadResult> ReadAsync(CancellationToken visit)
    {
        var result = await ApiExecutor.ExecuteAsync(
            "TournamentsApi", "ListRegistrations", ct => TournamentsApi.ListRegistrationsAsync(Id, _squad!.Id, ct), visit);

        // The answer to an earlier visit must not show on this one.
        visit.ThrowIfCancellationRequested();

        if (!result.IsError)
        {
            Show(result.Value.ToViewModel());
            return LiveReadResult.Worked;
        }

        var error = result.FirstError;
        _isRefused = error.Type == ErrorType.Unauthorized || error.IsPermissionRefusal;
        _isUnknownSquad = error.Type == ErrorType.NotFound;

        if (_isRefused || _isUnknownSquad)
        {
            // Names, and who has not paid, must not stay on the screen.
            _lanes = null;
            return LiveReadResult.Finished;
        }

        if (_lanes is null)
        {
            _errorMessage = error.Description;
        }

        return LiveReadResult.Failed;
    }

    private void Show(SquadLanesViewModel lanes)
    {
        var changes = _lanes is { } before ? RegistrationChanges.Between(before, lanes) : RegistrationChanges.None;

        _lanes = lanes;
        _lastReadAt = TimeProvider.GetUtcNow();

        if (changes.Text is not null)
        {
            _updatedText = changes.Text;
            _movedIds = changes.MovedIds;
            _ = EndMovesLaterAsync();
        }
    }

    // Every step runs in this page's circuit, which is what lets it change the page.
    private async Task FollowAsync(CancellationToken visit)
    {
        try
        {
            using var changes = ChangeStreams.Watch(Id);
            await new LiveReader(changes, TimeProvider).RunAsync(ReadAsync, ShowState, visit);
        }
        catch (OperationCanceledException) when (visit.IsCancellationRequested)
        {
            // The person moved on.
        }
#pragma warning disable CA1031 // Nothing waits for this task, so a failure would go unseen.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            Logger.LogLaneUpdatesStopped(Id, ex);
            ShowState(LiveState.Off);
        }
    }

    private void ShowState(LiveState state)
    {
        _state = state;
        StateHasChanged();
    }

    private async Task EndMovesLaterAsync()
    {
        Cancel(ref _moves);
        var moves = _moves = new CancellationTokenSource();

        try
        {
            await Task.Delay(ShowMovesFor, TimeProvider, moves.Token);
        }
        catch (OperationCanceledException)
        {
            return; // A newer change took over, or the person moved on.
        }

        // The wait can finish just before a newer change cancels it. The newer marks are not this one's to clear.
        if (_moves != moves)
        {
            return;
        }

        _updatedText = null;
        _movedIds = RegistrationChanges.None.MovedIds;
        StateHasChanged();
    }

    private void Search() => _words = EligibleBowlerSearchTerm.From(_term).Words;

    private async Task JumpToAsync(RegistrationViewModel registration)
    {
        if (registration.FirstLane is { } firstLane && _board is not null)
        {
            await _board.FocusAsync(firstLane);
        }
        else if (_noLane is not null)
        {
            await _noLane.FocusAsync();
        }
    }

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }
}

internal static partial class LaneAssignmentsPageLogMessages
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Live lane updates for tournament {TournamentId} stopped on a staff page.")]
    public static partial void LogLaneUpdatesStopped(this ILogger<LaneAssignmentsPage> logger, string tournamentId, Exception exception);
}
```

It has no form, so it needs no `DirtyFormGuard`. It has no Create button.

| When | The page shows |
| --- | --- |
| Loading | A skeleton |
| The tournament has no squads | "This tournament has no squads yet." |
| The squad in the address is not in the tournament | "That squad is not in this tournament.", with a link to the current one, and the picker when there are several |
| The squad has nobody in it | The empty pairs, and "Nobody is registered for this squad yet." |
| The first read fails | An error with a "Try again" button |
| A later read fails | The last good list stays, and the status says "Reconnecting…" |
| A later read answers 401 | The list goes away. `ApiExecutor` signs the person out and sends them to log in |
| A later read answers 403 | The list goes away, with "You no longer have access to this list." |
| The tournament has ended | The list, with "This tournament has ended." and no live updates |

A tournament that ends while the page is open keeps its live note until the page is opened again. The answer staff get does not say that it ended, and a list that keeps updating does no harm.

### Search

- It matches names as the public page does, through `EligibleBowlerSearchTerm`. Unlike there, typing has no delay: marking a row costs little, and no row comes or goes.
- The wording here wins over the mockup's, which leaves out "1 bowler matches."
- The board stays whole. Up to eight answers show as buttons, such as "Dana Abbott, 11-12 C". Each moves focus to that bowler's pair with Blazor's `FocusAsync`, so it needs no script.
- The search stays when the list updates. It clears when the squad changes.

### Sidebar and sample pages

`Tournaments/Portal/TournamentAreas.cs`:

```csharp
    /// <summary>The value of <c>Permissions.ViewRegistrations.PolicyName</c>, which an attribute cannot read.</summary>
    public const string LaneAssignmentsPolicy = "Permission:Registrations.View";

    public static readonly TournamentArea LaneAssignments = new()
    {
        Name = "Lane Assignments",
        Group = TournamentAreaGroups.Competition,
        Path = "lanes",
        IsPerSquad = true,
        Icon = "view_column",
        Permission = Permissions.ViewRegistrations
    };
```

`Tournaments/Portal/TournamentAreaCatalog.cs`:

```csharp
    private static readonly IReadOnlyCollection<TournamentArea> Registered =
        [TournamentAreas.LanePattern, TournamentAreas.LaneAssignments, .. SampleAreas.All];
```

In `Tournaments/Portal/Samples/`:

- Delete `LaneAssignmentsSample.razor` and its `.css`.
- `SampleAreas.cs`: delete `LaneAssignments`, and take it out of `All`.
- `SampleSquads.cs`: delete `PairsIn`, `FirstNames` and `LastNames`. `All` and `BowlersIn` stay for the overview.
- `OverviewSample.razor`: the squad's name becomes `<strong>@squad.Name</strong>`, as Finals is. Its squads are made up, so a link would open a squad that does not exist. The real overview brings links back. `TournamentId` then has no use: delete it here and in `TournamentPortalHome.razor`, whose comment above the sample becomes "It shows only to someone who may open the sample areas."
- `OverviewSample.razor.css`: delete the three `.lanes a` rules, and keep `.lanes strong`.

### API client

Nothing new: `ListSquadsAsync` and `ListRegistrationsAsync` from Phase 1.

### Docs

- `docs/help/lane-assignments.md`: what the marks and counts mean, that the Hall of Fame count leaves out reserved bowlers, finding a bowler, what "3 of 5" is and when it is missing, and that lanes are still assigned in the management software. Screenshots from `tests/e2e/docs-screenshots/lane-assignments.spec.ts`.
- `docs/policies/README.md`: add the page and its help link to the `Registrations.View` row.
- `docs/policies/can-access-tournament-portal.md`: a row in "Who satisfies it", `| Lane Assignments | `Registrations.View` |`.
- `docs/architecture/live-updates.md`: add `LiveReader` to the table of parts and say it holds the timing values. Under "Adding the next live page", add that a page that needs a sign-in uses `LiveReader` itself, never a shared feed and never `DetachedTask`.
- `docs/design/tournament-portal/README.md`: three decisions, numbered from the next free one (D-94 on 2026-12-24): one box per pair with how full it is; the letter only, the Hall of Fame logo and the counts; the page's name.
- `docs/ubiquitous-language.md`: a "Re-entry" entry. It has none today.

### Test factories

In `tests/Neba.TestFactory/Tournaments/`, each with `Create()` and `Bogus()`:

| Factory | Defaults |
| --- | --- |
| `RegistrationResponseFactory` (Phase 1) | Needs a public `ValidBowlerName`, which the page's tests read |
| `RegistrationViewModelFactory` | Paid, lanes 11-12, spot A, no membership, not a re-entry, not in the Hall of Fame. `hasLane: false` clears lane and spot |
| `LanePairViewModelFactory` | Lanes 11-12, 5 bowlers at most, one bowler. `hasMax: false` clears the most |
| `SquadLanesViewModelFactory` | One pair, every pair known, nobody without a lane |

### Unit and bUnit tests

In `tests/Neba.Website.Tests/`. First move `FakeStreams` and `FakeWatch` out of `LaneAssignmentsFeedTests` into `TestSupport/FakeTournamentChangeStreams.cs`, as `internal` classes, so three test classes can use them. The only other change to that file is that `CheckWhileUp`, `CheckWhileDown` and `BetweenReads` now come from `LiveReader`. *Supersedes* the functional draft's "must pass unchanged". No assertion changes, and that is the proof that the public page behaves as before.

`Tournaments/Portal/Lanes/LaneAssignmentsPageTests.cs`, set up as `LanePatternTests` is, with `ApiResponses`, a `FakeTimeProvider` and the fake streams:

```csharp
[UnitTest]
[Component("Website.Tournaments.Portal.LaneAssignmentsPage")]
public sealed class LaneAssignmentsPageTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;
    private const string First = "01JX0000000000000000000811";
    private const string Second = "01JX0000000000000000000812";
    private static readonly DateTimeOffset Nine = new(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5));

    // _ctx, _api (strict), _responses, _timeProvider set to Nine, _streams, and the services, in the constructor.

    private Func<IApiResponse<SquadRegistrationsResponse>> _answer;

    [Fact(DisplayName = "A bowler who changes lanes should be marked, and the mark should go away")]
    public async Task Update_ShouldMarkTheMove_WhenABowlerChangesLanes()
    {
        // Arrange
        _answer = () => _responses.Ok(OnLane(5, "A"));
        var cut = Render(First);
        _streams.Watches.Single().Listen();
        _answer = () => _responses.Ok(OnLane(9, "B"));

        // Act
        _timeProvider.Advance(LiveReader.BetweenReads);
        _streams.Watches.Single().Change();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".live-status [role=status]").TextContent.ShouldBe("Updated: lanes 5-6 and 9-10"));
        cut.Find(".tag.moved").TextContent.ShouldBe("Moved");

        _timeProvider.Advance(LaneAssignmentsPage.ShowMovesFor);
        await cut.WaitForAssertionAsync(() => cut.FindAll(".tag.moved").ShouldBeEmpty());
    }

    [Fact(DisplayName = "Losing access should take the names off the screen")]
    public async Task Update_ShouldClearTheList_WhenAccessIsRefused()
    {
        // Arrange
        _answer = () => _responses.Ok(OnLane(5, "A"));
        var cut = Render(First);
        cut.Markup.ShouldContain(RegistrationResponseFactory.ValidBowlerName);
        _answer = () => _responses.Failed<SquadRegistrationsResponse>(HttpStatusCode.Forbidden);

        // Act
        _streams.Watches.Single().Listen();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("You no longer have access to this list."));
        cut.Markup.ShouldNotContain(RegistrationResponseFactory.ValidBowlerName);
        // The page lets go of the stream just after it draws the message, and that draws nothing for bUnit to wait on.
        SpinWait.SpinUntil(() => _streams.Watches.Single().IsDisposed, TimeSpan.FromSeconds(5)).ShouldBeTrue();
    }

    [Fact(DisplayName = "Another squad should clear the search and stop the first squad's updates")]
    public async Task ChangeSquad_ShouldStartAfresh_WhenTheAddressChanges()
    {
        // Arrange
        var cut = Render(First);
        cut.Find("input[type=search]").Input("smith");

        // Act
        cut.Render(parameters => parameters.Add(page => page.SquadId, Second));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("a[aria-current=page]").GetAttribute("href")!.ShouldEndWith(Second + "/lanes"));
        cut.Find("input[type=search]").GetAttribute("value").ShouldBeNullOrEmpty();
        SpinWait.SpinUntil(() => _streams.Watches.Count == 2 && _streams.Watches[0].IsDisposed, TimeSpan.FromSeconds(5)).ShouldBeTrue();
        _streams.Watches[1].IsDisposed.ShouldBeFalse();
    }

    private static SquadRegistrationsResponse OnLane(int lane, string spot) => SquadRegistrationsResponseFactory.Create(
        registrations: [RegistrationResponseFactory.Create(laneNumber: lane, spotLetter: spot)],
        lanePairs: [LanePairResponseFactory.Create(firstLane: 5), LanePairResponseFactory.Create(firstLane: 9)]);
}
```

The other cases:

| Where | Cases |
| --- | --- |
| `LaneAssignmentsPageTests` | Every row of the table under "The page"; the title; `/lanes` goes on to the current squad and replaces the address; the squad ID in another letter case; "Try again" reads again; an ended tournament opens no stream; one search answer, several, more than eight and none; an answer moves focus to its pair, and to the "No lane yet" list; the search survives an update; an answer that comes back after the squad changed is not shown |
| `SquadCountsTests` | Each count; an unpaid Hall of Famer is not counted; "14 of 20", and "14" when not every pair is known |
| `LanePairBoxTests` | "3 of 5"; "3 bowlers" and pins for those three only when the most is not known; over the limit; empty; the letter with no lane number; pins for paid, reserved, open and extra |
| `RegistrationRowTests` | Each mark on and off; the logo's alt text; a match; no letter with no lane |
| `SquadLanesMappingExtensionsTests` | Lanes 5 and 6 both give pair 5; no lane gives null; order A, C, AA; Reserved and Paid |
| `RegistrationChangesTests` | Moved pair; moved spot on the same pair; added; removed; paid; given a lane; change among those with no lane; no change; four pairs |
| `LiveReaderTests` | Finished publishes once and stops; another kind makes no read; a failed read says Reconnecting; a good read after Off says Live; stopping throws `OperationCanceledException`. The feed's tests cover the rest |
| `SquadOrderTests`, `LaneChangesTests` | Unchanged, and must pass as they are |
| `PortalSquadTests` | `ListFrom` numbers squads by start whatever their order, and keeps the Eastern clock time in January and July |
| `SquadPickerTests` | "Choose a squad" only when no squad is current |

Tests that name the sample area:

- Delete `LaneAssignmentsSampleTests.cs`.
- `SampleAreasTests`: also check that `TournamentAreas.LaneAssignments` is not a placeholder.
- `TournamentPortalHomeTests.Render_ShouldShowSample_WhenPersonMayOpenSampleAreas`: the sample holds no link to a squad.
- `TournamentPortalPolicyTests`: a person with only `ViewRegistrations` may open the portal.
- Add a test that `TournamentAreas.LaneAssignmentsPolicy` equals `Permissions.ViewRegistrations.PolicyName`, beside the one for the lane pattern if there is one.

`TournamentPortalSidebarTests`, `TournamentPortalLockTests` and `TournamentAreaCatalogTests` use areas of their own and do not change.

### Playwright tests

`tests/e2e/mock-api/mock-api-server.ts`, after `lanesTournaments`:

```ts
// TournamentPortal.spec.ts reads the first and never changes it. PortalLaneAssignments.spec.ts moves a bowler in the second.
export const MOCK_TOURNAMENT_PORTAL_LANES_ID = '01JX0000000000000000000078';
export const MOCK_TOURNAMENT_PORTAL_LANES_LIVE_ID = '01JX0000000000000000000079';
export const MOCK_PORTAL_SQUAD_IDS = [
  '01JX0000000000000000000811', '01JX0000000000000000000812', '01JX0000000000000000000813',
] as const;

const PORTAL_SQUAD_STARTS = ['2099-01-10T10:00:00-05:00', '2099-01-10T14:00:00-05:00', '2099-01-11T09:00:00-05:00'];

type MockRegistration = {
  registrationId: string;
  bowlerId: string;
  bowlerName: string;
  status: 'Paid' | 'Reserved';
  laneNumber: number | null;
  spotLetter: string | null;
  boughtMembership: boolean;
  isReentry: boolean;
  hallOfFame: boolean;
};

const registration = (
  key: number, bowlerName: string, lane: [number, string] | null, marks: Partial<MockRegistration> = {},
): MockRegistration => ({
  registrationId: `01JX00000000000000000009${key}`,
  bowlerId: `01JX0000000000000000000A${key}`,
  bowlerName,
  status: 'Paid',
  laneNumber: lane?.[0] ?? null,
  spotLetter: lane?.[1] ?? null,
  boughtMembership: false,
  isReentry: false,
  hallOfFame: false,
  ...marks,
});

// One list for each squad. Lanes 3-4 stay empty.
const freshRegistrations = (): MockRegistration[][] => [
  [
    registration(11, 'John Smith', [1, 'A'], { hallOfFame: true }),
    registration(12, 'Jane Doe', [5, 'A']),
    registration(13, 'Chris Baxter', [6, 'C'], { status: 'Reserved' }),
    registration(14, 'Pat Smith', [7, 'A'], { boughtMembership: true }),
    registration(15, 'Lee Wong', null),
  ],
  [registration(21, 'John Smith', [1, 'A'], { hallOfFame: true, isReentry: true })],
  [],
];

const portalRegistrations = new Map<string, MockRegistration[][]>();

const portalLanesTournaments: [string, object][] = E2E_PROJECT_NAMES.flatMap((projectName) =>
  [MOCK_TOURNAMENT_PORTAL_LANES_ID, MOCK_TOURNAMENT_PORTAL_LANES_LIVE_ID].map((baseId): [string, object] => {
    const id = perProjectTournamentId(baseId, projectName);
    portalRegistrations.set(id, freshRegistrations());
    return [id, {
      ...MOCK_TOURNAMENT_STATUS_ACTIONS,
      id,
      name: 'NEBA Portal Lanes Open',
      startDate: '2099-01-10',
      endDate: '2099-01-11',
      status: 'Scheduled',
    }];
  }));

function resolvePortalSquadRoutes(pathname: string): object | null {
  const match = /^\/tournaments\/([^/]+)\/squads(?:\/([^/]+)\/registrations)?$/.exec(pathname);
  const squads = match && portalRegistrations.get(match[1]);
  if (!match || !squads) return null;

  if (!match[2]) {
    const items = MOCK_PORTAL_SQUAD_IDS.map((squadId, index) => ({ squadId, startsAt: PORTAL_SQUAD_STARTS[index] }));
    return { items, totalItems: items.length };
  }

  const registrations = squads[MOCK_PORTAL_SQUAD_IDS.findIndex((squadId) => squadId === match[2])];
  return registrations
    ? { registrations, lanePairs: [1, 3, 5, 7, 9].map((firstLane) => ({ firstLane, maxBowlers: 5 })), allPairsKnown: true }
    : null;
}
```

- Add `...portalLanesTournaments` to `EXTRA_TOURNAMENT_DETAILS`.
- Add `resolvePortalSquadRoutes(pathname) ??` beside `resolveLaneAssignmentsRoute` in the GET routes. The `/changes` stream already answers for any tournament.
- In `changeLanes`, the staff list follows the public one. Replace the `reset` and `move` branches:

  ```ts
    if (action === 'reset') {
      if (portalRegistrations.has(tournamentId)) portalRegistrations.set(tournamentId, freshRegistrations());
      else laneSquads.set(tournamentId, freshLanes());
    } else if (action === 'move') {
      const jane = laneSquads.get(tournamentId)?.[0].bowlers.find((bowler) => bowler.bowlerName === 'Jane Doe')
        ?? portalRegistrations.get(tournamentId)?.[0].find((bowler) => bowler.bowlerName === 'Jane Doe');
      if (jane) Object.assign(jane, { laneNumber: 9, spotLetter: 'B' });
    }
  ```

- Check that `perProjectTournamentId` gives an ID no other fixture has. It keeps only the last character of the base ID. 0 to 6 are taken, so these two use 8 and 9.

`tests/e2e/TournamentPortal.spec.ts`. These replace the "Pages about one squad" tests, which use the sample page:

```ts
test.describe('Lane Assignments', () => {
  const VIEW = 'Registrations.View';
  const [first, second, third] = MOCK_PORTAL_SQUAD_IDS;
  const portal = () =>
    `/tournaments/${perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_ID, test.info().project.name)}/portal`;
  const lanes = (squadId: string) => `${portal()}/squads/${squadId}/lanes`;
  const pair = (page: Page, label: string) =>
    page.getByRole('list', { name: 'Lane pairs' }).locator('> li')
      .filter({ has: page.getByRole('heading', { name: `Lanes ${label}`, exact: true }) });

  test('the sidebar opens the current squad, and the squad stays in the address', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, portal());

    await showMenu(page);
    await menu(page).getByRole('link', { name: 'Lane Assignments' }).click();

    await expect(page).toHaveURL(lanes(first));
    await expect(page).toHaveTitle('Lane Assignments - BowlNEBA');
    await expect(pair(page, '5-6')).toContainText('Jane Doe');
  });

  test('wide screen: a squad link changes the squad, and Back returns to the one before', async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 860 });
    await signIn(page, VIEW);
    await gotoInteractive(page, lanes(first));
    await expect(pair(page, '5-6')).toContainText('Jane Doe');

    await page.getByRole('navigation', { name: 'Squads' }).getByRole('link', { name: 'Squad 2' }).click();
    await expect(page).toHaveURL(lanes(second));
    await expect(pair(page, '5-6')).toContainText('Empty');

    await page.goBack();
    await expect(page).toHaveURL(lanes(first));
    await expect(pair(page, '5-6')).toContainText('Jane Doe');
  });

  test('phone: the dropdown changes the squad, and nothing scrolls sideways', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await signIn(page, VIEW);
    await gotoInteractive(page, lanes(first));
    await expect(pair(page, '5-6')).toContainText('Jane Doe');
    expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBe(0);

    await page.getByLabel('Squad', { exact: true }).selectOption({ label: 'Squad 3, Sunday, 9:00 AM' });

    await expect(page).toHaveURL(lanes(third));
    await expect(page.getByText('Nobody is registered for this squad yet.')).toBeVisible();
  });

  test('finding a bowler lists each match and jumps to the lane', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, lanes(first));
    const find = page.getByRole('searchbox', { name: 'Find a bowler' });
    await expect(find).toBeVisible();

    await find.pressSequentially('smith');
    await expect(page.getByText('2 bowlers match.')).toBeVisible();
    await page.getByRole('button', { name: 'Pat Smith, 7-8 A' }).click();

    await expect(pair(page, '7-8')).toBeFocused();
    await expect(pair(page, '7-8')).toBeInViewport();
  });

  test('without the permission the page is refused and the sidebar leaves it out', async ({ page }) => {
    await signIn(page, LANE_PATTERN);

    const response = await page.goto(lanes(first));

    expect(response?.status()).toBe(403);
    await expectNoAccess(page, lanes(first));
  });
});
```

The test that moves a bowler gets its own file and tournament, so that no test above reads the list while Jane Doe is on another lane. `tests/e2e/PortalLaneAssignments.spec.ts`, with `signIn` copied from `TournamentPortal.spec.ts`:

```ts
useMockLock('portal-lanes');

test('shows a lane move with no reload and tags the bowler', async ({ page }) => {
  const id = perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_LIVE_ID, test.info().project.name);
  const changeLanes = (action: 'move' | 'reset') =>
    page.request.post(`http://localhost:5151/__mock/lanes?id=${id}&action=${action}`);
  const status = page.locator('.live-status [role="status"]');
  const pair = (label: string) =>
    page.getByRole('list', { name: 'Lane pairs' }).locator('> li')
      .filter({ has: page.getByRole('heading', { name: `Lanes ${label}`, exact: true }) });

  await changeLanes('reset');
  await signIn(page, 'Registrations.View');
  await gotoInteractive(page, `/tournaments/${id}/portal/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/lanes`);
  await expect(pair('5-6')).toContainText('Jane Doe');
  // The reset can reach the page as a change, whose note lasts six seconds.
  await expect(status).toHaveText('Live: changes show here as they happen.', { timeout: 10_000 });

  await changeLanes('move');

  await expect(status).toHaveText('Updated: lanes 5-6 and 9-10');
  await expect(pair('9-10')).toContainText('Jane Doe');
  await expect(pair('9-10')).toContainText('Moved');
  await expect(pair('5-6')).not.toContainText('Jane Doe');
});
```

In `TournamentPortal.spec.ts`, "never scrolls sideways" opens `${PORTAL}/squads/1/lanes`: change it to this tournament's first squad, signed in with both permissions.

### To check while building

- **The sign-in after hours.** A read started by the live signal must still carry the person's sign-in when their first token has run out. The code says it will: `CircuitServicesActivityHandler` notes that work started during an activity keeps the circuit's services. Test it with the real stack and a token that lives a minute.
- **The first read runs twice.** The page reads at once, so it never waits for the stream, and again when the stream says it is listening. That is meant: a change between the two would otherwise be missed.
- **A squad link may keep the page or replace it.** The router is static, so Blazor decides. The code handles both. The "Back" test proves it.
- **A Baker pair** has ten pins. Look at one at 390px wide.
- `scroll-margin-top` must clear the frame's top bar on a phone and on a desktop.

Nothing in this draft has been compiled or run.

## Commit plan

Work in this order. Each commit builds and passes its own tests before the next one starts. Stage files by name. The factories and tests named with each piece go in the same commit as that piece.

- [x] **1. Plan the Lane Assignments page**
  - Files: this plan, and `docs/plans/mockups/tournament-portal-lane-assignments/`.
  - Why: the reasons and the chosen layout travel with the code.

- [x] **2. List a tournament's squads**
  - Files: `ListSquads/` in `Neba.Api.Contracts` and `Neba.Api`; `ITournamentsApi.ListSquadsAsync`; `SquadDtoFactory` and `SquadResponseFactory`; the `ListSquads` tests; `TournamentPageRateLimitTests.cs`; the rate limit sentence in `docs/architecture/live-updates.md`.
  - Why: fines (#321) needs this route too, so it stands alone and can be taken without the rest.
  - Built from the fines branch's commit `3e9482f7`, which had the route first. Its internal query and DTO use `Id`, not the `TournamentId` and `SquadId` in the drafts. A test line changed to pass the analyzers, so fines takes this branch's copy.

- [x] **3. Add the View Registrations permission**
  - Files: `Permission.cs`, `SecurityRoleSeeder.cs`, `SecurityRoleSeederTests.cs`, the permission lists in `mock-api-server.ts`, the section in `docs/go-live/v1.6.0.md`.
  - Why: who has not paid is private, and no current permission covers it.

- [x] **4. List a squad's registrations and lane pairs**
  - Files: `ListRegistrations/` in `Neba.Api.Contracts` and `Neba.Api`, with `LanePairCapacity`; `ITournamentsApi.ListRegistrationsAsync`; the registration, lane pair and squad registrations factories; the `ListRegistrations` tests; the `Registrations.View` row in `docs/policies/README.md`.
  - Why: the public list leaves out payment and goes empty when a tournament ends, so staff need their own.

- [x] **5. Move the live reading rules into LiveReader**
  - Files: `LiveUpdates/LiveReader.cs` and `LiveReadResult.cs`; `LaneAssignmentsFeed.cs`; `TestSupport/FakeTournamentChangeStreams.cs`; `LaneAssignmentsFeedTests.cs`; `LiveReaderTests.cs`; `docs/architecture/live-updates.md`.
  - Why: a page that reads under a person's sign-in cannot use the shared feed, and a second copy of the timing rules would drift. The public page must not change.

- [x] **6. Share the current squad rule and the change wording**
  - Files: `SquadOrder.cs`, `LaneChanges.cs`, `PortalSquad.cs`, `SquadPicker.razor` and its `.razor.css`; `PortalSquadTests.cs`, `SquadPickerTests.cs`. `SquadOrderTests` and `LaneChangesTests` pass with no edit.
  - Why: the staff page and the public page must choose the same squad and describe a change the same way.

- [x] **7. Work out what the staff board shows**
  - Files: the view models, `SquadLanesMappingExtensions.cs` and `RegistrationChanges.cs` in `Tournaments/Portal/Lanes/`; the three view model factories; the mapping, `RegistrationChanges` and view model tests.
  - Why: pairs, counts and moves are plain functions, so they are tested without a page.

- [x] **8. Draw the lane pair boxes, counts and No lane yet list**
  - Files: `RegistrationRow`, `LanePairBox`, `LaneBoard`, `NoLaneList` and `SquadCounts`, each with its `.razor.css`, and their bUnit tests.
  - Why: the same parts take the editing controls later. Nothing shows them yet.

- [x] **9. Give the mock API squads with registrations**
  - Files: `mock-api-server.ts`: the two routes, the data and `changeLanes`, for both tournaments (base IDs ending 78 and 79).
  - Why: the page's browser tests need it, so it lands before the page.

- [x] **10. Replace the sample Lane Assignments page with the real one**
  - Files: `LaneAssignmentsPage` (`.razor`, `.razor.cs`, `.razor.css`); `TournamentAreas.cs`, `TournamentAreaCatalog.cs`; everything under "Sidebar and sample pages"; `LaneAssignmentsPageTests.cs` and the tests that name the sample area; `TournamentPortal.spec.ts`, `PortalLaneAssignments.spec.ts`; `docs/policies/can-access-tournament-portal.md`.
  - Why: both pages own the same address, so they swap in one commit. Leave `HelpDocName` off the page header until commit 11, because the help page does not exist yet.
  - Changed while building: `Matches` is a method, not a property (analyzer S2365). The mock's registrations answer also sends `allPairsKnown`. bUnit leaves element IDs blank, so the focus test counts the call and Playwright checks the target.
  - Changed in review: an address with no squad reads the squads again, so "Go to the current squad" cannot return to a removed one. The box a search jumps to has an outline.

- [x] **11. Explain the Lane Assignments page in the help**
  - Files: `docs/help/lane-assignments.md` and its images; `docs-screenshots/lane-assignments.spec.ts`; `HelpDocName` on the page; the page and help link in the `Registrations.View` row of `docs/policies/README.md`.
  - Why: the pictures need the finished page.

- [x] **12. Record the lane assignment decisions and define Re-entry**
  - Files: `docs/design/tournament-portal/README.md`, `docs/ubiquitous-language.md`.
  - Why: the editing work starts from these decisions.

- [x] **13. Run dotnet format**
  - Run `dotnet format` at the repo root and commit the files it changed, by name. If nothing changed, tick the box without a commit. CI fails a pull request that is not formatted.
